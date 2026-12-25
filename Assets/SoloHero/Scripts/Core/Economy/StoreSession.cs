using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SoloHero.Core.Common;

namespace SoloHero.Core.Economy
{
    /// <summary>
    /// D-187: the ONE store shop behind <see cref="IPurchaseGateway"/> - when to connect, ask, sign in, pay, retry and
    /// close; the SDK calls themselves are in <see cref="IStoreClient"/>. For every purchase the store reports - the one
    /// bought now, or one left open by a crash or a lost network - in this order:
    /// (1) its signature and fields are checked (<see cref="PurchaseVerifier"/>);
    /// (2) the attached delivery records it in the purchase ledger, pays it and saves (D-183);
    /// (3) only then it is closed (consumed). A purchase that is not paid stays open: without a network it is tried again,
    ///     and one that is not ours to pay is refunded by the store after three days.
    ///
    /// The SDK's Unity plugin (1.3.4) shapes the rest:
    /// - a client whose connection failed stays "connecting" for good, and one made before the player signed in keeps
    ///   asking for a sign-in after it: such a client is replaced, never reused (<see cref="Lost"/>, <see cref="Blocked"/>);
    /// - some requests get no answer at all (service gone, an empty purchase list): each one has a time limit;
    /// - the payment sheet and the purchase query share one callback and disturb each other: one request at a time;
    /// - the plugin forgets a product once it is closed and throws when it is told to close one it does not know: such a
    ///   purchase is asked for again first (<see cref="_known"/>).
    /// Main thread only. <see cref="Tick"/> takes a clock that keeps running while the app is in the background.
    /// </summary>
    public sealed class StoreSession : IPurchaseGateway
    {
        /// <summary>A request with no screen of its own is answered within this time, or its client is replaced.</summary>
        public const double AnswerSeconds = 20d;

        /// <summary>The payment, sign-in or install screen covers the game within this time, or it is not coming.</summary>
        public const double ScreenSeconds = 20d;

        /// <summary>Back in the game from such a screen, its answer comes within this time, or it is not coming.</summary>
        public const double AfterScreenSeconds = 20d;

        /// <summary>No screen is waited for longer than this, counted while the game itself is running.</summary>
        public const double ScreenCapSeconds = 600d;

        /// <summary>A purchase that could not be recorded (no network) is delivered again after this long.</summary>
        public const double DeliverySeconds = 30d;

        /// <summary>Coming back to the app looks for open purchases again, at most this often.</summary>
        public const double RecheckSeconds = 30d;

        /// <summary>One frame never counts for more: time spent in the background is not time without an answer.</summary>
        private const double MaxTickSeconds = 1d;

        private const double Never = double.PositiveInfinity;

        /// <summary>Waits before the next try, growing while nothing works.</summary>
        private static readonly double[] WaitSeconds = { 30d, 60d, 120d, 240d, 300d };

        private readonly IStoreClient _client;
        private readonly PurchaseVerifier _verify;
        private readonly Action<string, string> _report;
        private PurchaseDelivery _deliver;

        private double _now;
        private bool _ticked;

        // The client.
        private Listener _live;
        private double _reopenAt;
        private int _failures;
        private bool _answered;
        private StoreAnswer _block = StoreAnswer.Ok;
        private bool _silentTried;

        // The one request under way.
        private StoreRequest _request;
        private int _ticket;
        private double _age;
        private bool _left;
        private bool _back;
        private double _sinceBack;
        private bool _pumping;

        // What to ask next.
        private Flow _flow;
        private bool _wantPurchases;
        private double _requeryAt = Never;
        private double _checkedAt = double.NegativeInfinity;
        private bool _recheck;
        private int _closeFailures;
        private int _productFailures;
        private double _productsAt;
        private Dictionary<string, string> _prices;

        // Purchases.
        private readonly Queue<StorePurchase> _close = new Queue<StorePurchase>();

        /// <summary>The products this client reported and has not closed: what the plugin can close.</summary>
        private readonly HashSet<string> _known = new HashSet<string>();

        /// <summary>Purchases being delivered, and those whose delivery is tried again, by token.</summary>
        private readonly Dictionary<string, IapProductDef> _working = new Dictionary<string, IapProductDef>();
        private readonly Dictionary<string, StorePurchase> _retry = new Dictionary<string, StorePurchase>();
        private double _retryAt;
        private readonly HashSet<string> _reported = new HashSet<string>();

        /// <summary>The purchase the player started from the shop.</summary>
        private sealed class Flow
        {
            public IapProductDef Def;
            public Action<PurchaseOutcome> Done;

            /// <summary>The payment sheet was asked for.</summary>
            public bool Sent;

            /// <summary>The store says the product is owned already: the next purchase list settles it.</summary>
            public bool Owned;
            public bool Resent;
            public bool Reopened;
            public bool SignInTried;
            public bool InstallTried;
        }

        /// <param name="report">Analytics line for a purchase that was not paid: product, reason.</param>
        public StoreSession(IStoreClient client, PurchaseVerifier verify, Action<string, string> report)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _verify = verify ?? throw new ArgumentNullException(nameof(verify));
            _report = report;
        }

        /// <summary>
        /// The store answered at least once - with purchases or prices, or with "sign in" / "update the store app", which
        /// the next purchase takes the player to.
        /// </summary>
        public bool IsReady => _answered;

        public string PriceLabel(IapProduct product)
        {
            IapProductDef def = IapCatalog.Find(product);
            return def != null && _prices != null && _prices.TryGetValue(def.StoreId, out string label) ? label : null;
        }

        public void Attach(PurchaseDelivery deliver) => _deliver = deliver;

        public void Buy(IapProduct product, Action<PurchaseOutcome> onDone)
        {
            IapProductDef def = IapCatalog.Find(product);
            bool sold = def != null && (_prices == null || _prices.ContainsKey(def.StoreId));
            if (!sold || !IsReady || _flow != null)
            {
                onDone?.Invoke(PurchaseOutcome.Failed);
                return;
            }

            _flow = new Flow { Def = def, Done = onDone };
            if (_live == null) _reopenAt = _now;
            Pump();
        }

        // ---- Clock and app focus ----

        /// <summary>Every frame; <paramref name="now"/> in seconds.</summary>
        public void Tick(double now)
        {
            double step = _ticked ? Math.Max(0d, Math.Min(now - _now, MaxTickSeconds)) : 0d;
            _ticked = true;
            _now = now;
            if (_request != StoreRequest.None)
            {
                _age += step;
                if (_back) _sinceBack += step;
                if (IsSilent()) GiveUp();
            }

            if (_now >= _requeryAt)
            {
                _requeryAt = Never;
                _wantPurchases = true;
            }

            if (_retry.Count > 0 && _now >= _retryAt) RetryDeliveries();
            Pump();
        }

        /// <summary>The game lost the screen: the payment, sign-in or install screen, or another app.</summary>
        public void Left()
        {
            if (!HasScreen(_request)) return;
            _left = true;
            _back = false;
            _sinceBack = 0d;
        }

        /// <summary>
        /// The game has the screen again. From the store's own screen its answer is on the way; otherwise purchases left
        /// open are looked for, and a sign-in or an update done outside the game is noticed.
        /// </summary>
        public void Returned(double now)
        {
            _now = Math.Max(_now, now);
            if (HasScreen(_request))
            {
                if (!_left) return;
                _back = true;
                _sinceBack = 0d;
                return;
            }

            if (!_recheck && _now - _checkedAt < RecheckSeconds) return;
            _recheck = false;
            _checkedAt = _now;
            if (_block == StoreAnswer.NeedLogin) _silentTried = false;
            else
            {
                _block = StoreAnswer.Ok;
                _wantPurchases = true;
                if (_live == null) _reopenAt = _now;
            }

            Pump();
        }

        /// <summary>The app is closing the store for good.</summary>
        public void Stop()
        {
            _live = null;
            _reopenAt = Never;
            ClearRequest();
            try
            {
                _client.Close();
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "store not closed: " + e.Message);
            }
        }

        private static bool HasScreen(StoreRequest request) =>
            request == StoreRequest.Buy || request == StoreRequest.SignIn || request == StoreRequest.Install;

        private bool IsSilent()
        {
            if (!HasScreen(_request)) return _age > AnswerSeconds;
            if (_back) return _sinceBack > AfterScreenSeconds;
            return _age > (_left ? ScreenCapSeconds : ScreenSeconds);
        }

        /// <summary>The request under way will not be answered: end what waits for it and start over with a new client.</summary>
        private void GiveUp()
        {
            StoreRequest silent = _request;
            bool shown = _left;
            Log.Warn(LogTag.Boot, "store gave no answer: " + silent);
            switch (silent)
            {
                case StoreRequest.Buy:
                    // Perhaps paid: the purchase list knows. Asked at once, and again when the player comes back.
                    ClearRequest();
                    _recheck = true;
                    EndFlow(shown ? PurchaseOutcome.Pending : PurchaseOutcome.Failed);
                    Lost(true);
                    break;
                case StoreRequest.SignIn:
                case StoreRequest.Install:
                    ClearRequest();
                    EndFlow(PurchaseOutcome.Failed);
                    break;
                case StoreRequest.SilentSignIn:
                    ClearRequest();
                    break;
                default:
                    Lost(false);
                    break;
            }
        }

        // ---- The client ----

        private void Open()
        {
            _live = new Listener(this);
            _known.Clear();
            _close.Clear();
            _wantPurchases = true;
            try
            {
                _client.Open(_live);
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "store not opened: " + e.Message);
                Lost(false);
            }
        }

        /// <summary>This client is of no more use. A player who is waiting gets a new one at once, but only one.</summary>
        private void Lost(bool atOnce)
        {
            DropClient();
            double wait = atOnce ? 0d : Wait(_failures);
            _failures++;
            if (_flow != null && !atOnce)
            {
                if (_flow.Sent) EndFlow(PurchaseOutcome.Pending);
                else if (_flow.Reopened) EndFlow(PurchaseOutcome.Failed);
                else
                {
                    _flow.Reopened = true;
                    wait = 0d;
                }
            }

            _reopenAt = _now + wait;
        }

        /// <summary>The store wants a sign-in or an update first. Nothing more is asked of this client.</summary>
        private void Blocked(StoreAnswer answer)
        {
            DropClient();
            _block = answer;
            _answered = true;
            if (_flow == null) return;
            // Once that is done the purchase starts over, from the purchase list on.
            _flow.Sent = false;
            _flow.Owned = false;
        }

        private void DropClient()
        {
            ClearRequest();
            _live = null;
            _close.Clear();
            _requeryAt = Never;
        }

        private static double Wait(int failures) => WaitSeconds[Math.Min(Math.Max(failures, 0), WaitSeconds.Length - 1)];

        // ---- Requests, one at a time ----

        private void Pump()
        {
            if (_pumping || !_ticked) return;
            _pumping = true;
            try
            {
                while (_request == StoreRequest.None && AskNext())
                {
                }
            }
            finally
            {
                _pumping = false;
            }
        }

        /// <summary>Sends the next request; false when there is nothing to do now.</summary>
        private bool AskNext()
        {
            if (_block != StoreAnswer.Ok) return AskUnblock();
            if (_live == null)
            {
                if (_now < _reopenAt) return false;
                Open();
                return true;
            }

            if (_close.Count > 0)
            {
                StorePurchase paid = _close.Dequeue();
                if (_known.Remove(paid.ProductId)) Ask(StoreRequest.Consume, () => _client.Consume(paid));
                else _wantPurchases = true;
                return true;
            }

            if (_wantPurchases)
            {
                _wantPurchases = false;
                _requeryAt = Never;
                _checkedAt = _now;
                Ask(StoreRequest.Purchases, () => _client.QueryPurchases());
                return true;
            }

            // An older purchase of the same product is being delivered: it may be all the player needs.
            if (_flow != null && !_flow.Sent && !_working.ContainsValue(_flow.Def))
            {
                string storeId = _flow.Def.StoreId;
                _flow.Sent = true;
                Ask(StoreRequest.Buy, () => _client.Buy(storeId));
                return true;
            }

            if (_prices == null && _now >= _productsAt)
            {
                var ids = new List<string>(IapCatalog.Count);
                foreach (IapProductDef def in IapCatalog.All) ids.Add(def.StoreId);
                Ask(StoreRequest.Products, () => _client.QueryProducts(ids));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Signed out or without a usable store app: only a player who is buying sees a screen for it, once per purchase.
        /// Otherwise a sign-in without a screen is tried once, and coming back to the app tries again.
        /// </summary>
        private bool AskUnblock()
        {
            bool login = _block == StoreAnswer.NeedLogin;
            if (_flow != null)
            {
                if (login ? _flow.SignInTried : _flow.InstallTried)
                {
                    EndFlow(PurchaseOutcome.Failed);
                    return true;
                }

                if (login)
                {
                    _flow.SignInTried = true;
                    Ask(StoreRequest.SignIn, () => _client.SignIn(false, Once(OnUnblocked)));
                }
                else
                {
                    _flow.InstallTried = true;
                    Ask(StoreRequest.Install, () => _client.InstallStore(Once(OnUnblocked)));
                }

                return true;
            }

            if (!login || _silentTried) return false;
            _silentTried = true;
            Ask(StoreRequest.SilentSignIn, () => _client.SignIn(true, Once(OnUnblocked)));
            return true;
        }

        private void OnUnblocked(StoreAnswer answer)
        {
            bool shown = _request != StoreRequest.SilentSignIn;
            ClearRequest();
            switch (answer)
            {
                case StoreAnswer.Ok:
                    _block = StoreAnswer.Ok;
                    _reopenAt = _now;
                    break;
                case StoreAnswer.NeedUpdate when _block == StoreAnswer.NeedLogin:
                    // Signing in needs a newer store app: a waiting purchase goes on to the update screen.
                    _block = StoreAnswer.NeedUpdate;
                    break;
                default:
                    if (shown) EndFlow(answer == StoreAnswer.Cancelled ? PurchaseOutcome.Cancelled : PurchaseOutcome.Failed);
                    break;
            }
        }

        private void Ask(StoreRequest request, Action send)
        {
            ClearRequest();
            _request = request;
            int ticket = _ticket;
            try
            {
                send();
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "store request failed: " + request + " " + e.Message);
                if (ticket != _ticket) return;
                if (HasScreen(request)) EndFlow(PurchaseOutcome.Failed);
                if (_block != StoreAnswer.Ok) ClearRequest();
                else Lost(false);
            }
        }

        private void ClearRequest()
        {
            _request = StoreRequest.None;
            _ticket++;
            _age = 0d;
            _left = false;
            _back = false;
            _sinceBack = 0d;
        }

        /// <summary>An answer that counts only while its request is still the one under way.</summary>
        private Action<StoreAnswer> Once(Action<StoreAnswer> then)
        {
            int ticket = _ticket;
            return answer =>
            {
                if (ticket != _ticket) return;
                then(answer);
                Pump();
            };
        }

        // ---- Answers ----

        private void Worked()
        {
            _answered = true;
            _failures = 0;
        }

        private void OnPurchases(IReadOnlyList<StorePurchase> purchases)
        {
            bool bought = _request == StoreRequest.Buy;
            bool asked = _request == StoreRequest.Purchases;
            if (bought || asked) ClearRequest();
            Worked();
            int count = purchases != null ? purchases.Count : 0;
            bool wanted = false;
            for (int i = 0; i < count; i++)
            {
                _known.Add(purchases[i].ProductId);
                wanted |= _flow != null && purchases[i].ProductId == _flow.Def.StoreId;
            }

            if (!wanted && bought)
            {
                _wantPurchases = true;
                EndFlow(PurchaseOutcome.Pending);
            }
            else if (!wanted && asked && _flow != null && _flow.Owned) EndFlow(PurchaseOutcome.Failed);

            for (int i = 0; i < count; i++) _ = HandleAsync(purchases[i]);
        }

        private void OnProducts(IReadOnlyList<StoreProduct> products)
        {
            if (_request == StoreRequest.Products) ClearRequest();
            Worked();
            if (products == null || products.Count == 0)
            {
                // Says nothing about what is sold: purchases stay possible, the store itself refuses what it does not have.
                _productsAt = _now + Wait(_productFailures++);
                return;
            }

            _prices = new Dictionary<string, string>();
            foreach (StoreProduct product in products) _prices[product.StoreId] = product.PriceLabel;
            foreach (IapProductDef def in IapCatalog.All)
            {
                if (!_prices.ContainsKey(def.StoreId)) Log.Warn(LogTag.Boot, "store does not sell " + def.StoreId);
            }
        }

        private void OnConsumed()
        {
            if (_request == StoreRequest.Consume) ClearRequest();
            _closeFailures = 0;
        }

        private void OnFailed(StoreRequest request, StoreAnswer answer)
        {
            if (answer == StoreAnswer.NeedLogin || answer == StoreAnswer.NeedUpdate)
            {
                Blocked(answer);
                return;
            }

            if (request == StoreRequest.Open)
            {
                Lost(false);
                return;
            }

            // The payment sheet fails through the purchase query's callback.
            StoreRequest pending = _request;
            bool same = pending == request || (pending == StoreRequest.Buy && request == StoreRequest.Purchases);
            if (!same) return;
            ClearRequest();
            switch (pending)
            {
                case StoreRequest.Buy:
                    OnBuyFailed(answer);
                    break;
                case StoreRequest.Purchases:
                    _requeryAt = _now + Wait(_failures++);
                    if (_flow != null && _flow.Owned) EndFlow(PurchaseOutcome.Pending);
                    break;
                case StoreRequest.Products:
                    _productsAt = _now + Wait(_productFailures++);
                    break;
                case StoreRequest.Consume:
                    // Paid and saved already: the store reports it again and it is closed then, without paying.
                    _requeryAt = _now + Wait(_closeFailures++);
                    break;
            }
        }

        private void OnBuyFailed(StoreAnswer answer)
        {
            if (answer == StoreAnswer.Cancelled)
            {
                EndFlow(PurchaseOutcome.Cancelled);
                return;
            }

            // Whatever failed, a payment may have gone through: look before saying more about it.
            _wantPurchases = true;
            if (answer == StoreAnswer.AlreadyOwned && _flow != null) _flow.Owned = true;
            else EndFlow(PurchaseOutcome.Failed);
        }

        // ---- Purchases ----

        private async Task HandleAsync(StorePurchase purchase)
        {
            IapProductDef def = IapCatalog.FindByStoreId(purchase.ProductId);
            if (def == null)
            {
                Report(purchase, purchase.ProductId, "unknown_product");
                return;
            }

            string token = null;
            bool working = false;
            try
            {
                if (!_verify(purchase, def, out token, out string reason))
                {
                    Report(purchase, def.Id, "receipt_" + reason);
                    Finish(def, PurchaseOutcome.Failed);
                    return;
                }

                // Reported again while it is being delivered: that delivery ends the flow and closes the purchase.
                if (_working.ContainsKey(token)) return;
                _working[token] = def;
                working = true;
                _retry.Remove(token);
                DeliveryResult result = _deliver != null ? await _deliver(def.Product, token) : DeliveryResult.RetryLater;
                switch (result)
                {
                    case DeliveryResult.Granted:
                        Close(purchase);
                        Finish(def, PurchaseOutcome.Success);
                        break;
                    case DeliveryResult.AlreadyGranted:
                        Close(purchase);
                        OnPaidBefore(def);
                        break;
                    case DeliveryResult.Rejected:
                        Report(purchase, def.Id, "rejected");
                        Finish(def, PurchaseOutcome.Failed);
                        break;
                    default:
                        Retry(token, purchase);
                        Finish(def, PurchaseOutcome.Pending);
                        break;
                }
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "purchase delivery failed, retrying: " + e.Message);
                if (token != null) Retry(token, purchase);
                Finish(def, PurchaseOutcome.Pending);
            }
            finally
            {
                if (working) _working.Remove(token);
                Pump();
            }
        }

        /// <summary>
        /// The player is buying a product whose last purchase was paid but never closed. Closing it frees the product, so
        /// the new purchase goes on - asked for again, once, if the store had refused it for the old one.
        /// </summary>
        private void OnPaidBefore(IapProductDef def)
        {
            if (_flow == null || _flow.Def != def || !_flow.Sent) return;
            if (_flow.Owned && !_flow.Resent)
            {
                _flow.Resent = true;
                _flow.Owned = false;
                _flow.Sent = false;
                return;
            }

            EndFlow(_flow.Owned ? PurchaseOutcome.Failed : PurchaseOutcome.Success);
        }

        /// <summary>
        /// Closes a paid purchase. Without a client there is nothing to do: the next one asks for the open purchases
        /// first, the token history then pays nothing, and it is closed after all.
        /// </summary>
        private void Close(StorePurchase purchase)
        {
            if (_live != null) _close.Enqueue(purchase);
        }

        private void Retry(string token, StorePurchase purchase)
        {
            if (_retry.Count == 0) _retryAt = _now + DeliverySeconds;
            _retry[token] = purchase;
        }

        private void RetryDeliveries()
        {
            var batch = new List<StorePurchase>(_retry.Values);
            _retry.Clear();
            foreach (StorePurchase purchase in batch) _ = HandleAsync(purchase);
        }

        /// <summary>One line per purchase and reason: the store reports an open purchase again on every look.</summary>
        private void Report(StorePurchase purchase, string product, string reason)
        {
            if (!_reported.Add(reason + "|" + purchase.SignedJson)) return;
            try
            {
                _report?.Invoke(product, reason);
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "purchase report failed: " + e.Message);
            }
        }

        // ---- The shop's flow ----

        private void Finish(IapProductDef def, PurchaseOutcome outcome)
        {
            if (_flow != null && _flow.Def == def) EndFlow(outcome);
        }

        private void EndFlow(PurchaseOutcome outcome)
        {
            Flow flow = _flow;
            if (flow == null) return;
            _flow = null;
            try
            {
                flow.Done?.Invoke(outcome);
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "purchase end not shown: " + e.Message);
            }
        }

        /// <summary>One per client: once the client is replaced, whatever it still says is ignored.</summary>
        private sealed class Listener : IStoreListener
        {
            private readonly StoreSession _session;

            public Listener(StoreSession session)
            {
                _session = session;
            }

            private bool Live => ReferenceEquals(_session._live, this);

            public void OnPurchases(IReadOnlyList<StorePurchase> purchases)
            {
                if (!Live) return;
                _session.OnPurchases(purchases);
                _session.Pump();
            }

            public void OnProducts(IReadOnlyList<StoreProduct> products)
            {
                if (!Live) return;
                _session.OnProducts(products);
                _session.Pump();
            }

            public void OnConsumed()
            {
                if (!Live) return;
                _session.OnConsumed();
                _session.Pump();
            }

            public void OnFailed(StoreRequest request, StoreAnswer answer)
            {
                if (!Live) return;
                _session.OnFailed(request, answer);
                _session.Pump();
            }
        }
    }
}
