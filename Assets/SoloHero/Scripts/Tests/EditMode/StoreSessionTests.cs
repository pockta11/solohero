using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using SoloHero.Core;
using SoloHero.Core.Common;
using SoloHero.Core.Config;
using SoloHero.Core.Economy;
using SoloHero.Core.Growth;
using SoloHero.Core.Save;

namespace SoloHero.Tests.EditMode
{
    /// <summary>
    /// D-187: the ONE store shop flow - what is asked when, what is paid and closed, and what happens when the SDK's
    /// plugin gets stuck or says nothing. The last tests run a whole made-up store against it, with the plugin's habits.
    /// </summary>
    public sealed class StoreSessionTests
    {
        private const string Small = "solohero_gem_300";
        private const string Large = "solohero_gem_3300";

        /// <summary>Notes every call and answers only when the test says so. One request at a time, always.</summary>
        private sealed class FakeStore : IStoreClient
        {
            public readonly List<string> Calls = new List<string>();
            public readonly List<IStoreListener> Listeners = new List<IStoreListener>();
            public Action<StoreAnswer> ScreenDone;
            public string ThrowOn;
            private string _waiting;

            public IStoreListener Now => Listeners[Listeners.Count - 1];

            public string Last => Calls.Count > 0 ? Calls[Calls.Count - 1] : "";

            public int Count(string call) => Calls.FindAll(c => c == call).Count;

            public void Open(IStoreListener listener)
            {
                Listeners.Add(listener);
                _waiting = null;
                Note("open");
            }

            public void Close() => Note("close");

            public void QueryPurchases() => Ask("purchases");

            public void QueryProducts(IReadOnlyList<string> storeIds)
            {
                Assert.AreEqual(IapCatalog.Count, storeIds.Count);
                Ask("products");
            }

            public void Buy(string storeId) => Ask("buy " + storeId);

            public void Consume(StorePurchase purchase) => Ask("consume " + purchase.SignedJson);

            public void SignIn(bool silent, Action<StoreAnswer> onDone)
            {
                Note(silent ? "silent" : "signin");
                ScreenDone = onDone;
            }

            public void InstallStore(Action<StoreAnswer> onDone)
            {
                Note("install");
                ScreenDone = onDone;
            }

            private void Ask(string call)
            {
                Assert.IsNull(_waiting, call + " while waiting for " + _waiting);
                _waiting = call;
                Note(call);
            }

            private void Note(string call)
            {
                Calls.Add(call);
                if (call == ThrowOn) throw new InvalidOperationException("the plugin threw");
            }

            // ---- answers ----

            public void Purchases(params StorePurchase[] purchases)
            {
                _waiting = null;
                Now.OnPurchases(purchases);
            }

            public void Products(params string[] storeIds)
            {
                _waiting = null;
                var products = new List<StoreProduct>();
                foreach (string id in storeIds) products.Add(new StoreProduct(id, "1100", "KRW", 1_100_000_000L));
                Now.OnProducts(products);
            }

            public void AllProducts()
            {
                var ids = new List<string>();
                foreach (IapProductDef def in IapCatalog.All) ids.Add(def.StoreId);
                Products(ids.ToArray());
            }

            public void Consumed()
            {
                _waiting = null;
                Now.OnConsumed();
            }

            public void Fail(StoreRequest request, StoreAnswer answer = StoreAnswer.Failed)
            {
                _waiting = null;
                Now.OnFailed(request, answer);
            }
        }

        private sealed class Rig
        {
            public readonly FakeStore Store = new FakeStore();
            public readonly StoreSession Session;
            public readonly List<string> Delivered = new List<string>();
            public readonly List<string> Reports = new List<string>();
            public readonly List<PurchaseOutcome> Ended = new List<PurchaseOutcome>();
            public DeliveryResult Result = DeliveryResult.Granted;
            public TaskCompletionSource<DeliveryResult> Held;
            public string BadReceipt;
            public double Now = 100d;

            public Rig()
            {
                Session = new StoreSession(Store, Verify, (product, reason) => Reports.Add(product + ":" + reason));
                Session.Attach((product, token) =>
                {
                    Delivered.Add(token);
                    return Held != null ? Held.Task : Task.FromResult(Result);
                });
            }

            private bool Verify(StorePurchase purchase, IapProductDef def, out string token, out string reason)
            {
                token = BadReceipt == null ? purchase.SignedJson : null;
                reason = BadReceipt;
                return BadReceipt == null;
            }

            /// <summary>The game runs for a while, twenty frames a second.</summary>
            public Rig Run(double seconds)
            {
                double end = Now + seconds;
                while (Now < end)
                {
                    Now = Math.Min(end, Now + 0.05d);
                    Session.Tick(Now);
                }

                return this;
            }

            public void Away(double seconds)
            {
                Session.Left();
                Now += seconds;
                Session.Returned(Now);
            }

            public void Buy(IapProduct product) => Session.Buy(product, Ended.Add);

            /// <summary>Connected, nothing left open, prices known, nothing to do.</summary>
            public Rig Ready()
            {
                Run(0.1d);
                Store.Purchases();
                Store.AllProducts();
                Assert.IsTrue(Session.IsReady);
                Store.Calls.Clear();
                return this;
            }
        }

        private static StorePurchase Bought(string storeId, string token) => new StorePurchase(storeId, token, "signature", null);

        // ---- Start ----

        [Test]
        public void Start_LooksForOpenPurchasesFirst_ThenPrices()
        {
            var rig = new Rig();
            Assert.IsFalse(rig.Session.IsReady);
            Assert.IsEmpty(rig.Store.Calls, "nothing before the first frame");
            rig.Run(0.1d);
            CollectionAssert.AreEqual(new[] { "open", "purchases" }, rig.Store.Calls);
            Assert.IsFalse(rig.Session.IsReady, "no answer yet");
            Assert.IsNull(rig.Session.PriceLabel(IapProduct.GemSmall));
            rig.Buy(IapProduct.GemSmall);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended, "no shop before the store answered");

            rig.Store.Purchases();
            Assert.IsTrue(rig.Session.IsReady);
            Assert.AreEqual("products", rig.Store.Last);
            rig.Store.AllProducts();
            Assert.AreEqual("1,100", rig.Session.PriceLabel(IapProduct.GemSmall));
            rig.Run(300d);
            Assert.AreEqual(3, rig.Store.Calls.Count, "nothing is asked while there is nothing to do");
        }

        [Test]
        public void Start_APurchaseLeftOpen_IsPaidAndClosed()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Purchases(Bought(Small, "t1"));
            CollectionAssert.AreEqual(new[] { "t1" }, rig.Delivered);
            Assert.AreEqual("consume t1", rig.Store.Last);
            rig.Store.Consumed();
            Assert.AreEqual("products", rig.Store.Last);
        }

        [Test]
        public void Start_BeforeADeliveryIsAttached_ThePurchaseWaits()
        {
            var store = new FakeStore();
            var session = new StoreSession(store, (StorePurchase p, IapProductDef d, out string token, out string reason) =>
            {
                token = p.SignedJson;
                reason = null;
                return true;
            }, null);
            session.Tick(1d);
            store.Purchases(Bought(Small, "early"));
            Assert.AreEqual(0, store.Count("consume early"));
            store.AllProducts();
            session.Attach((product, token) => Task.FromResult(DeliveryResult.Granted));
            session.Tick(2d);
            Assert.AreEqual(0, store.Count("consume early"));
            session.Tick(32d);
            Assert.AreEqual(1, store.Count("consume early"));
        }

        [Test]
        public void Start_AFailedQuestion_IsAskedAgain_LaterEachTime()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.Purchases);
            Assert.AreEqual("products", rig.Store.Last, "the prices need not wait");
            rig.Store.Fail(StoreRequest.Products);
            Assert.IsFalse(rig.Session.IsReady);
            rig.Run(29d);
            Assert.AreEqual(3, rig.Store.Calls.Count);
            rig.Run(2d);
            Assert.AreEqual(2, rig.Store.Count("purchases"));
            rig.Store.Fail(StoreRequest.Purchases);
            Assert.AreEqual(2, rig.Store.Count("products"));
            rig.Store.Fail(StoreRequest.Products);
            rig.Run(58d);
            Assert.AreEqual(2, rig.Store.Count("purchases"));
            Assert.AreEqual(2, rig.Store.Count("products"));
            rig.Run(3d);
            rig.Store.Purchases(Bought(Small, "found"));
            CollectionAssert.AreEqual(new[] { "found" }, rig.Delivered);
            rig.Store.Consumed();
            rig.Store.AllProducts();
            Assert.AreEqual("1,100", rig.Session.PriceLabel(IapProduct.GemSmall));
            Assert.AreEqual(1, rig.Store.Count("open"), "all through the one client that works");
        }

        [Test]
        public void Products_NotSold_FailAtOnce_AnEmptyListSaysNothing()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Purchases();
            rig.Store.Products();
            Assert.IsNull(rig.Session.PriceLabel(IapProduct.GemSmall));
            rig.Run(31d);
            Assert.AreEqual(2, rig.Store.Count("products"), "asked again later");
            rig.Store.Products(Small);
            rig.Store.Calls.Clear();

            rig.Buy(IapProduct.GemLarge);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
            Assert.IsEmpty(rig.Store.Calls);
            rig.Buy(IapProduct.GemSmall);
            Assert.AreEqual("buy " + Small, rig.Store.Last);
        }

        // ---- Buying ----

        [Test]
        public void Buy_ClosesThePurchaseOnlyAfterItWasDelivered()
        {
            Rig rig = new Rig().Ready();
            rig.Held = new TaskCompletionSource<DeliveryResult>();
            rig.Buy(IapProduct.GemSmall);
            CollectionAssert.AreEqual(new[] { "buy " + Small }, rig.Store.Calls);
            rig.Away(40d);
            rig.Store.Purchases(Bought(Small, "t1"));
            rig.Run(5d);
            CollectionAssert.AreEqual(new[] { "t1" }, rig.Delivered);
            Assert.AreEqual(0, rig.Store.Count("consume t1"), "not before it is paid and saved");
            Assert.IsEmpty(rig.Ended);

            rig.Held.SetResult(DeliveryResult.Granted);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Success }, rig.Ended);
            Assert.AreEqual("consume t1", rig.Store.Last);
        }

        [Test]
        public void Buy_CancelledOrFailed_EndsTheFlow_AFailureLooksForThePayment()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Away(5d);
            rig.Store.Fail(StoreRequest.Purchases, StoreAnswer.Cancelled);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Cancelled }, rig.Ended);
            CollectionAssert.AreEqual(new[] { "buy " + Small }, rig.Store.Calls);

            rig.Buy(IapProduct.GemSmall);
            rig.Away(5d);
            rig.Store.Fail(StoreRequest.Purchases);
            Assert.AreEqual(PurchaseOutcome.Failed, rig.Ended[1]);
            Assert.AreEqual("purchases", rig.Store.Last, "an error after the payment would leave it open");
            rig.Store.Purchases(Bought(Small, "paid-anyway"));
            CollectionAssert.AreEqual(new[] { "paid-anyway" }, rig.Delivered);
        }

        [Test]
        public void Buy_OneAtATime()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Buy(IapProduct.GemLarge);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
            CollectionAssert.AreEqual(new[] { "buy " + Small }, rig.Store.Calls);
        }

        [Test]
        public void Deliver_Unreachable_StaysOpen_AndIsTriedAgain()
        {
            Rig rig = new Rig().Ready();
            rig.Result = DeliveryResult.RetryLater;
            rig.Buy(IapProduct.GemSmall);
            rig.Away(5d);
            rig.Store.Purchases(Bought(Small, "t1"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Pending }, rig.Ended);
            rig.Run(29d);
            Assert.AreEqual(1, rig.Delivered.Count);
            rig.Run(2d);
            Assert.AreEqual(2, rig.Delivered.Count);
            Assert.AreEqual(0, rig.Store.Count("consume t1"));

            rig.Result = DeliveryResult.Granted;
            rig.Run(31d);
            Assert.AreEqual(3, rig.Delivered.Count);
            Assert.AreEqual(1, rig.Store.Count("consume t1"));
            Assert.AreEqual(1, rig.Ended.Count, "the shop heard once");
        }

        [Test]
        public void Deliver_ReportedAgainMeanwhile_IsOneDelivery()
        {
            Rig rig = new Rig().Ready();
            rig.Held = new TaskCompletionSource<DeliveryResult>();
            rig.Buy(IapProduct.GemSmall);
            rig.Away(5d);
            rig.Store.Purchases(Bought(Small, "t1"));
            rig.Away(60d);
            rig.Store.Purchases(Bought(Small, "t1"));
            CollectionAssert.AreEqual(new[] { "t1" }, rig.Delivered);
            Assert.IsEmpty(rig.Ended);
            rig.Held.SetResult(DeliveryResult.Granted);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Success }, rig.Ended);
            Assert.AreEqual(1, rig.Store.Count("consume t1"));
        }

        [Test]
        public void Deliver_AnOlderPurchaseOfTheProduct_IsNotPaidForAgain()
        {
            Rig rig = new Rig().Ready();
            rig.Held = new TaskCompletionSource<DeliveryResult>();
            rig.Away(60d);
            rig.Store.Purchases(Bought(Small, "older"));
            rig.Buy(IapProduct.GemSmall);
            rig.Run(5d);
            Assert.AreEqual(0, rig.Store.Count("buy " + Small), "it is being delivered right now");
            rig.Held.SetResult(DeliveryResult.Granted);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Success }, rig.Ended);
            rig.Store.Consumed();
            Assert.AreEqual(0, rig.Store.Count("buy " + Small));

            rig.Held = null;
            rig.Buy(IapProduct.GemSmall);
            Assert.AreEqual("buy " + Small, rig.Store.Last, "the next one is a purchase of its own");
        }

        [Test]
        public void Deliver_Throws_IsTriedAgain()
        {
            var store = new FakeStore();
            int calls = 0;
            var session = new StoreSession(store, (StorePurchase p, IapProductDef d, out string token, out string reason) =>
            {
                token = p.SignedJson;
                reason = null;
                return true;
            }, null);
            session.Attach((product, token) => ++calls == 1 ? throw new InvalidOperationException("broken") : Task.FromResult(DeliveryResult.Granted));
            session.Tick(1d);
            store.Purchases(Bought(Small, "t1"));
            Assert.AreEqual(1, calls);
            store.AllProducts();
            session.Tick(32d);
            Assert.AreEqual(2, calls);
            Assert.AreEqual("consume t1", store.Last);
        }

        [Test]
        public void NotOurs_IsNeverClosed_AndReportedOnce()
        {
            Rig rig = new Rig().Ready();
            rig.Result = DeliveryResult.Rejected;
            for (int i = 0; i < 3; i++)
            {
                rig.Run(31d);
                rig.Away(60d);
                rig.Store.Purchases(Bought(Small, "theirs"), Bought("somebody_elses_product", "x"));
            }

            rig.BadReceipt = "signature";
            rig.Buy(IapProduct.GemLarge);
            rig.Away(5d);
            rig.Store.Purchases(Bought(Large, "forged"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
            rig.Run(120d);
            Assert.IsFalse(rig.Store.Calls.Exists(c => c.StartsWith("consume", StringComparison.Ordinal)), string.Join(", ", rig.Store.Calls));
            CollectionAssert.AreEqual(new[] { "gemsmall:rejected", "somebody_elses_product:unknown_product", "gemlarge:receipt_signature" }, rig.Reports);
            CollectionAssert.DoesNotContain(rig.Delivered, "forged");
        }

        [Test]
        public void AlreadyOwned_TheOldPurchaseIsDelivered_WithoutASecondPayment()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Store.Fail(StoreRequest.Purchases, StoreAnswer.AlreadyOwned);
            Assert.IsEmpty(rig.Ended, "the list decides");
            Assert.AreEqual("purchases", rig.Store.Last);
            rig.Store.Purchases(Bought(Small, "old"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Success }, rig.Ended);
            Assert.AreEqual("consume old", rig.Store.Last);
            Assert.AreEqual(1, rig.Store.Count("buy " + Small));
        }

        [Test]
        public void AlreadyOwned_ButPaidBefore_IsClosedAndBoughtAgain_Once()
        {
            Rig rig = new Rig().Ready();
            rig.Result = DeliveryResult.AlreadyGranted;
            rig.Buy(IapProduct.GemSmall);
            rig.Store.Fail(StoreRequest.Purchases, StoreAnswer.AlreadyOwned);
            rig.Store.Purchases(Bought(Small, "old"));
            Assert.IsEmpty(rig.Ended, "nothing was paid for this tap yet");
            Assert.AreEqual("consume old", rig.Store.Last);
            rig.Store.Consumed();
            Assert.AreEqual("buy " + Small, rig.Store.Last, "free again: the purchase goes on");

            rig.Store.Fail(StoreRequest.Purchases, StoreAnswer.AlreadyOwned);
            rig.Store.Purchases(Bought(Small, "old"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended, "but never in circles");
            Assert.AreEqual(2, rig.Store.Count("buy " + Small));
        }

        [Test]
        public void AlreadyOwned_ButNotInTheList_Fails()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Store.Fail(StoreRequest.Purchases, StoreAnswer.AlreadyOwned);
            rig.Store.Purchases(Bought(Large, "another"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
        }

        // ---- Closing ----

        [Test]
        public void Close_AClientThatDidNotReportIt_AsksForItFirst()
        {
            var rig = new Rig { Held = new TaskCompletionSource<DeliveryResult>() };
            rig.Run(0.1d);
            rig.Store.Purchases(Bought(Small, "t1"));
            Assert.AreEqual("products", rig.Store.Last);
            rig.Run(21d);
            rig.Run(31d);
            Assert.AreEqual(2, rig.Store.Count("open"), "no answer about the prices: another client");
            rig.Store.Purchases();
            rig.Store.AllProducts();

            rig.Held.SetResult(DeliveryResult.Granted);
            Assert.AreEqual(0, rig.Store.Count("consume t1"), "this client never saw it - the plugin would throw");
            Assert.AreEqual("purchases", rig.Store.Last);
            rig.Held = null;
            rig.Result = DeliveryResult.AlreadyGranted;
            rig.Store.Purchases(Bought(Small, "t1"));
            Assert.AreEqual("consume t1", rig.Store.Last);
        }

        [Test]
        public void Close_TwoPurchasesOfOneProduct_TheSecondIsAskedForAgain()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Purchases(Bought(Small, "t1"), Bought(Small, "t2"));
            CollectionAssert.AreEqual(new[] { "t1", "t2" }, rig.Delivered);
            Assert.AreEqual("consume t1", rig.Store.Last);
            rig.Store.Consumed();
            Assert.AreEqual("purchases", rig.Store.Last, "the plugin forgot the product with the first one");
            rig.Result = DeliveryResult.AlreadyGranted;
            rig.Store.Purchases(Bought(Small, "t2"));
            Assert.AreEqual("consume t2", rig.Store.Last);
        }

        [Test]
        public void Close_Fails_IsTriedAgainLater_WithoutPayingTwice()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Purchases(Bought(Small, "t1"));
            rig.Store.Fail(StoreRequest.Consume);
            rig.Store.AllProducts();
            rig.Result = DeliveryResult.AlreadyGranted;
            rig.Run(29d);
            Assert.AreEqual(1, rig.Store.Count("purchases"));
            rig.Run(2d);
            rig.Store.Purchases(Bought(Small, "t1"));
            Assert.AreEqual(2, rig.Store.Count("consume t1"));
            rig.Store.Fail(StoreRequest.Consume);
            rig.Run(59d);
            Assert.AreEqual(2, rig.Store.Count("purchases"), "the waits grow");
            rig.Run(2d);
            Assert.AreEqual(3, rig.Store.Count("purchases"));
        }

        // ---- A client that is stuck ----

        [Test]
        public void ConnectionFails_ANewClientAfterAWaitThatGrows()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            double[] waits = { 30d, 60d, 120d, 240d, 300d, 300d };
            for (int i = 0; i < waits.Length; i++)
            {
                rig.Store.Fail(StoreRequest.Open);
                rig.Run(waits[i] - 1d);
                Assert.AreEqual(i + 1, rig.Store.Count("open"), "wait " + i);
                rig.Run(2d);
                Assert.AreEqual(i + 2, rig.Store.Count("open"), "wait " + i);
            }

            Assert.IsFalse(rig.Session.IsReady);
            rig.Store.Purchases();
            rig.Store.AllProducts();
            Assert.IsTrue(rig.Session.IsReady);
        }

        [Test]
        public void NoAnswer_TheClientIsReplaced_AndItsLateAnswersAreIgnored()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            IStoreListener first = rig.Store.Now;
            rig.Run(19d);
            Assert.AreEqual(1, rig.Store.Count("open"));
            rig.Run(32d);
            Assert.AreEqual(2, rig.Store.Count("open"));

            first.OnPurchases(new[] { Bought(Small, "late") });
            first.OnFailed(StoreRequest.None, StoreAnswer.NeedLogin);
            Assert.IsEmpty(rig.Delivered);
            Assert.AreEqual("purchases", rig.Store.Last, "still waiting for the new client");
            rig.Store.Purchases(Bought(Small, "late"));
            CollectionAssert.AreEqual(new[] { "late" }, rig.Delivered);
        }

        [Test]
        public void APlayerWaiting_GetsANewClientAtOnce_ButOnlyOne()
        {
            Rig rig = new Rig().Ready();
            rig.Away(60d);
            Assert.AreEqual("purchases", rig.Store.Last);
            rig.Store.Fail(StoreRequest.Open);
            rig.Buy(IapProduct.GemSmall);
            CollectionAssert.AreEqual(new[] { "purchases", "open", "purchases" }, rig.Store.Calls, "no wait for the player");
            rig.Store.Fail(StoreRequest.Open);
            rig.Run(0.1d);
            Assert.AreEqual(2, rig.Store.Count("open"));
            Assert.IsEmpty(rig.Ended);
            rig.Store.Fail(StoreRequest.Open);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
            rig.Run(20d);
            Assert.AreEqual(2, rig.Store.Count("open"));
        }

        [Test]
        public void ThePluginThrows_NothingEscapes_AndTheShopGoesOn()
        {
            var rig = new Rig { Store = { ThrowOn = "open" } };
            Assert.DoesNotThrow(() => rig.Run(1d));
            rig.Store.ThrowOn = null;
            rig.Run(31d);
            rig.Store.Purchases();
            rig.Store.AllProducts();
            Assert.IsTrue(rig.Session.IsReady);

            rig.Store.ThrowOn = "buy " + Small;
            Assert.DoesNotThrow(() => rig.Buy(IapProduct.GemSmall));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
            rig.Store.ThrowOn = null;
            rig.Run(31d);
            rig.Store.Purchases();
            rig.Buy(IapProduct.GemSmall);
            Assert.AreEqual("buy " + Small, rig.Store.Last);
        }

        // ---- The payment sheet ----

        [Test]
        public void Sheet_BackInTheGameWithoutAnAnswer_EndsPending_AndLooksForThePurchase()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Away(300d);
            rig.Run(19d);
            Assert.IsEmpty(rig.Ended, "a slow answer is still one");
            rig.Run(2d);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Pending }, rig.Ended);
            CollectionAssert.AreEqual(new[] { "buy " + Small, "open", "purchases" }, rig.Store.Calls);
            rig.Store.Purchases(Bought(Small, "t1"));
            CollectionAssert.AreEqual(new[] { "t1" }, rig.Delivered);
            Assert.AreEqual("consume t1", rig.Store.Last);
        }

        [Test]
        public void Sheet_NeverAppears_EndsFailed()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Run(19d);
            Assert.IsEmpty(rig.Ended);
            rig.Run(2d);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);

            // It was there after all: coming back looks again at once.
            rig.Store.Purchases();
            rig.Session.Left();
            rig.Session.Returned(rig.Now += 5d);
            Assert.AreEqual("purchases", rig.Store.Last);
            Assert.AreEqual(2, rig.Store.Count("purchases"));
        }

        [Test]
        public void Sheet_TimeInTheBackground_IsNotSilence()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Session.Left();
            rig.Now += 3600d;
            rig.Session.Tick(rig.Now);
            Assert.IsEmpty(rig.Ended, "an hour on the payment screen counts as one frame");
            rig.Session.Returned(rig.Now);
            rig.Store.Purchases(Bought(Small, "t1"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Success }, rig.Ended);
        }

        [Test]
        public void Sheet_AnswersWithoutThePurchase_EndsPending_AndLooks()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Away(10d);
            rig.Store.Purchases();
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Pending }, rig.Ended);
            Assert.AreEqual("purchases", rig.Store.Last);
        }

        // ---- Sign-in and the store app ----

        [Test]
        public void SignedOut_NoScreenAtStart_ASilentSignInOnce()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedLogin);
            CollectionAssert.AreEqual(new[] { "open", "purchases", "silent" }, rig.Store.Calls);
            Assert.IsTrue(rig.Session.IsReady, "the shop opens: buying asks for the sign-in");
            rig.Store.ScreenDone(StoreAnswer.Failed);
            rig.Run(600d);
            Assert.AreEqual(3, rig.Store.Calls.Count, "and then leaves the player alone");

            // Signed in in the store app meanwhile.
            rig.Away(60d);
            Assert.AreEqual("silent", rig.Store.Last);
            rig.Store.ScreenDone(StoreAnswer.Ok);
            CollectionAssert.AreEqual(new[] { "open", "purchases" }, rig.Store.Calls.GetRange(4, 2), "with a new client");
        }

        [Test]
        public void SignedOut_BuyingSignsIn_AndGoesOn()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedLogin);
            rig.Store.ScreenDone(StoreAnswer.Failed);
            rig.Store.Calls.Clear();

            rig.Buy(IapProduct.GemSmall);
            CollectionAssert.AreEqual(new[] { "signin" }, rig.Store.Calls);
            rig.Away(40d);
            rig.Store.ScreenDone(StoreAnswer.Ok);
            CollectionAssert.AreEqual(new[] { "signin", "open", "purchases" }, rig.Store.Calls);
            rig.Store.Purchases();
            Assert.AreEqual("buy " + Small, rig.Store.Last);
            rig.Away(20d);
            rig.Store.Purchases(Bought(Small, "t1"));
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Success }, rig.Ended);
        }

        [Test]
        public void SignedOut_OnlyWhenPaying_SignsInAndAsksAgain()
        {
            Rig rig = new Rig().Ready();
            rig.Buy(IapProduct.GemSmall);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedLogin);
            CollectionAssert.AreEqual(new[] { "buy " + Small, "signin" }, rig.Store.Calls);
            rig.Store.ScreenDone(StoreAnswer.Ok);
            rig.Store.Purchases();
            CollectionAssert.AreEqual(new[] { "buy " + Small, "signin", "open", "purchases", "buy " + Small }, rig.Store.Calls);
        }

        [Test]
        public void SignIn_CancelledFailedOrUseless_EndsTheFlow()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedLogin);
            rig.Store.ScreenDone(StoreAnswer.Failed);

            rig.Buy(IapProduct.GemSmall);
            rig.Store.ScreenDone(StoreAnswer.Cancelled);
            rig.Buy(IapProduct.GemSmall);
            rig.Store.ScreenDone(StoreAnswer.Failed);
            rig.Buy(IapProduct.GemSmall);
            rig.Store.ScreenDone(StoreAnswer.Ok);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedLogin);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Cancelled, PurchaseOutcome.Failed, PurchaseOutcome.Failed }, rig.Ended);
            Assert.AreEqual(3, rig.Store.Count("signin"), "one screen per tap, never a loop");

            // The sign-in screen never answers.
            rig.Buy(IapProduct.GemSmall);
            Action<StoreAnswer> late = rig.Store.ScreenDone;
            rig.Away(30d);
            rig.Run(21d);
            Assert.AreEqual(4, rig.Ended.Count);
            int calls = rig.Store.Calls.Count;
            late(StoreAnswer.Ok);
            Assert.AreEqual(calls, rig.Store.Calls.Count, "too late");
        }

        [Test]
        public void StoreAppMissing_BuyingOpensItsInstallScreen_AndGoesOn()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedUpdate);
            rig.Run(100d);
            CollectionAssert.AreEqual(new[] { "open", "purchases" }, rig.Store.Calls, "no screen before the player wants one");
            Assert.IsTrue(rig.Session.IsReady);

            rig.Buy(IapProduct.GemSmall);
            Assert.AreEqual("install", rig.Store.Last);
            rig.Away(90d);
            rig.Store.ScreenDone(StoreAnswer.Ok);
            Assert.AreEqual("purchases", rig.Store.Last);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedLogin);
            Assert.AreEqual("signin", rig.Store.Last, "a fresh store app has nobody signed in");
            rig.Store.ScreenDone(StoreAnswer.Ok);
            rig.Store.Purchases();
            Assert.AreEqual("buy " + Small, rig.Store.Last);
        }

        [Test]
        public void StoreAppStillTooOld_AfterItsInstallScreen_EndsTheFlow()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedUpdate);
            rig.Buy(IapProduct.GemSmall);
            rig.Store.ScreenDone(StoreAnswer.Ok);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedUpdate);
            CollectionAssert.AreEqual(new[] { PurchaseOutcome.Failed }, rig.Ended);
            Assert.AreEqual(1, rig.Store.Count("install"), "one screen per tap, never a loop");
        }

        [Test]
        public void StoreAppUpdatedOutsideTheGame_IsNoticedOnReturn()
        {
            var rig = new Rig();
            rig.Run(0.1d);
            rig.Store.Fail(StoreRequest.None, StoreAnswer.NeedUpdate);
            rig.Away(60d);
            CollectionAssert.AreEqual(new[] { "open", "purchases", "open", "purchases" }, rig.Store.Calls);
        }

        // ---- Coming back, stopping ----

        [Test]
        public void Return_LooksForOpenPurchases_NotOnEveryGlance()
        {
            Rig rig = new Rig().Ready();
            rig.Away(5d);
            Assert.IsEmpty(rig.Store.Calls, "looked a few seconds ago");
            rig.Away(60d);
            rig.Session.Returned(rig.Now);
            CollectionAssert.AreEqual(new[] { "purchases" }, rig.Store.Calls, "focus and pause both report the return");
            rig.Store.Purchases(Bought(Large, "promo"));
            CollectionAssert.AreEqual(new[] { "promo" }, rig.Delivered);
        }

        [Test]
        public void Stop_ClosesTheClient_AndIgnoresTheRest()
        {
            Rig rig = new Rig().Ready();
            IStoreListener last = rig.Store.Now;
            rig.Session.Stop();
            Assert.AreEqual("close", rig.Store.Last);
            last.OnPurchases(new[] { Bought(Small, "t1") });
            rig.Run(400d);
            Assert.IsEmpty(rig.Delivered);
            Assert.AreEqual("close", rig.Store.Last);
        }

        // ---- A whole store, badly behaved ----

        /// <summary>
        /// A made-up ONE store with the habits of the real plugin (1.3.4): a client that failed to connect or was made
        /// while signed out never works again; answers get lost; the sheet may fail after the payment went through; one
        /// open purchase per product; closing a purchase this client did not report is a crash.
        /// </summary>
        private sealed class BadStore : IStoreClient
        {
            private sealed class Event
            {
                public double At;
                public Action Run;
            }

            private sealed class Connection
            {
                public IStoreListener Listener;
                public bool Broken;
                public bool SignedOut;
                public readonly HashSet<string> Inventory = new HashSet<string>();
            }

            private readonly Random _random;
            private readonly List<Event> _events = new List<Event>();
            private readonly Dictionary<string, StorePurchase> _open = new Dictionary<string, StorePurchase>();
            private Connection _connection;
            private int _tokens;

            public StoreSession Session;
            public double Now;
            public bool SignedIn = true;
            public bool AppInstalled = true;

            /// <summary>How often something goes wrong; 0 once the world has calmed down.</summary>
            public double Trouble = 0.25d;
            public readonly List<string> Payments = new List<string>();

            public BadStore(int seed)
            {
                _random = new Random(seed);
            }

            public int OpenPurchases => _open.Count;

            private bool Bad() => _random.NextDouble() < Trouble;

            private void Later(Action run) => _events.Add(new Event { At = Now + 0.05d + _random.NextDouble() * 3d, Run = run });

            public void Advance(double now)
            {
                Now = now;
                for (int i = 0; i < _events.Count; i++)
                {
                    Event e = _events[i];
                    if (e.At > now) continue;
                    _events.RemoveAt(i--);
                    e.Run();
                }
            }

            /// <summary>The app died: nothing it waited for will arrive.</summary>
            public void Crash()
            {
                _events.Clear();
                _connection = null;
            }

            public void Open(IStoreListener listener)
            {
                var connection = new Connection { Listener = listener, SignedOut = !SignedIn };
                _connection = connection;
                if (!AppInstalled)
                {
                    connection.Broken = true;
                    Later(() => listener.OnFailed(StoreRequest.None, StoreAnswer.NeedUpdate));
                }
                else if (Bad())
                {
                    connection.Broken = true;
                    if (!Bad()) Later(() => listener.OnFailed(StoreRequest.Open, StoreAnswer.Failed));
                }
            }

            public void Close() => _connection = null;

            /// <summary>Runs the request if the client works; otherwise there is an error, or nothing at all.</summary>
            private void Request(StoreRequest request, Action<Connection> work)
            {
                Connection connection = _connection;
                if (connection == null || connection.Broken) return;
                if (connection.SignedOut) Later(() => connection.Listener.OnFailed(StoreRequest.None, StoreAnswer.NeedLogin));
                else if (!Bad()) Later(() => work(connection));
                else if (!Bad()) Later(() => connection.Listener.OnFailed(request, StoreAnswer.Failed));
            }

            public void QueryPurchases() => Request(StoreRequest.Purchases, Report);

            private void Report(Connection connection)
            {
                foreach (string product in _open.Keys) connection.Inventory.Add(product);
                connection.Listener.OnPurchases(new List<StorePurchase>(_open.Values));
            }

            public void QueryProducts(IReadOnlyList<string> storeIds) => Request(StoreRequest.Products, connection =>
            {
                var products = new List<StoreProduct>();
                foreach (string id in storeIds) products.Add(new StoreProduct(id, "1000", "KRW", 0L));
                connection.Listener.OnProducts(products);
            });

            public void Consume(StorePurchase purchase)
            {
                if (_connection != null)
                    Assert.IsTrue(_connection.Inventory.Contains(purchase.ProductId), "the plugin would throw on its Java thread");
                Request(StoreRequest.Consume, connection =>
                {
                    connection.Inventory.Remove(purchase.ProductId);
                    if (_open.TryGetValue(purchase.ProductId, out StorePurchase open) && open.SignedJson == purchase.SignedJson)
                        _open.Remove(purchase.ProductId);
                    if (!Bad()) connection.Listener.OnConsumed();
                });
            }

            public void Buy(string storeId) => Request(StoreRequest.Purchases, connection =>
            {
                if (_open.ContainsKey(storeId))
                {
                    connection.Listener.OnFailed(StoreRequest.Purchases, StoreAnswer.AlreadyOwned);
                    return;
                }

                Session.Left();
                Later(() =>
                {
                    bool cancelled = _random.NextDouble() < 0.2d;
                    if (!cancelled)
                    {
                        string token = "token-" + ++_tokens;
                        _open[storeId] = new StorePurchase(storeId, token, "signature", null);
                        Payments.Add(token);
                    }

                    Session.Returned(Now);
                    if (Bad()) return;
                    if (cancelled) connection.Listener.OnFailed(StoreRequest.Purchases, StoreAnswer.Cancelled);
                    else if (Bad()) connection.Listener.OnFailed(StoreRequest.Purchases, StoreAnswer.Failed);
                    else
                    {
                        connection.Inventory.Add(storeId);
                        connection.Listener.OnPurchases(new[] { _open[storeId] });
                    }
                });
            });

            public void SignIn(bool silent, Action<StoreAnswer> onDone)
            {
                if (!silent) Session.Left();
                Later(() =>
                {
                    if (!silent) Session.Returned(Now);
                    if (Bad()) return;
                    if (!silent && !Bad()) SignedIn = true;
                    onDone(SignedIn ? StoreAnswer.Ok : StoreAnswer.Failed);
                });
            }

            public void InstallStore(Action<StoreAnswer> onDone)
            {
                Session.Left();
                Later(() =>
                {
                    Session.Returned(Now);
                    if (Bad()) return;
                    AppInstalled = true;
                    onDone(StoreAnswer.Ok);
                });
            }
        }

        /// <summary>A ledger that is sometimes out of reach and sometimes slow.</summary>
        private sealed class BadLedger : IPurchaseLedger
        {
            private readonly LocalPurchaseLedger _inner = new LocalPurchaseLedger();
            private readonly BadStore _store;
            private readonly Random _random;
            private readonly List<TaskCompletionSource<bool>> _slow = new List<TaskCompletionSource<bool>>();

            public BadLedger(BadStore store, int seed)
            {
                _store = store;
                _random = new Random(seed);
            }

            public bool Online => true;

            public async Task<LedgerClaim> ClaimAsync(string key, string productId)
            {
                if (_random.NextDouble() < 0.5d)
                {
                    var wait = new TaskCompletionSource<bool>();
                    _slow.Add(wait);
                    await wait.Task;
                }

                return _random.NextDouble() < _store.Trouble ? LedgerClaim.Unavailable : await _inner.ClaimAsync(key, productId);
            }

            public Task MarkGrantedAsync(string key) => _inner.MarkGrantedAsync(key);

            public void Answer()
            {
                var waiting = new List<TaskCompletionSource<bool>>(_slow);
                _slow.Clear();
                foreach (TaskCompletionSource<bool> wait in waiting) wait.SetResult(true);
            }

            public void Forget() => _slow.Clear();
        }

        private sealed class FixedClock : IClock
        {
            public long UtcNowSeconds => 1_800_000_000L;

            public DateTime LocalNow => new DateTime(2027, 1, 15);
        }

        private sealed class NoSave : ISaveRequester
        {
            public void RequestSave()
            {
            }
        }

        [Test]
        public void BadStore_EveryPaymentIsPaidExactlyOnce_AndClosed_WhateverGoesWrong()
        {
            var balance = new BalanceValues { IAP_GRANT_HISTORY = 100_000 };
            int payments = 0, outcomes = 0;
            for (int seed = 1; seed <= 250; seed++)
            {
                var random = new Random(seed * 7919);
                var store = new BadStore(seed) { SignedIn = seed % 3 != 0, AppInstalled = seed % 5 != 0 };
                var ledger = new BadLedger(store, seed * 31);
                SaveDataV2 save = SaveDataV2.CreateNew();
                var paid = new List<IapProduct>();
                PurchaseService shop = null;
                int started = 0, ended = 0;

                void Launch()
                {
                    store.Session = new StoreSession(store, (StorePurchase p, IapProductDef d, out string token, out string reason) =>
                    {
                        token = p.SignedJson;
                        reason = null;
                        return true;
                    }, (product, reason) => Assert.Fail("not paid: " + product + " " + reason));
                    shop = new PurchaseService(balance, save, new FixedClock(), store.Session, new NoSave(), ledger);
                    shop.Purchased += grant => paid.Add(grant.Product);
                    started = 0;
                    ended = 0;
                }

                Launch();
                double now = 0d;
                for (int frame = 0; frame < 6000; frame++)
                {
                    now += 0.1d;
                    if (frame == 4500)
                    {
                        // The world calms down: from here on everything must settle by itself.
                        store.Trouble = 0d;
                    }

                    store.Advance(now);
                    store.Session.Tick(now);
                    if (random.NextDouble() < 0.1d) ledger.Answer();
                    if (frame < 4500)
                    {
                        if (random.NextDouble() < 0.02d)
                        {
                            IapProductDef def = IapCatalog.All[random.Next(IapCatalog.Count)];
                            if (def.Product != IapProduct.Vip && shop.TryBuy(def.Product).Ok) started++;
                        }

                        if (random.NextDouble() < 0.002d) store.SignedIn = false;
                        if (random.NextDouble() < 0.005d)
                        {
                            store.Session.Left();
                            store.Session.Returned(now);
                        }

                        if (random.NextDouble() < 0.001d)
                        {
                            store.Crash();
                            ledger.Forget();
                            Launch();
                        }
                    }
                    else if (frame % 400 == 0)
                    {
                        // The player looks in now and then, and is signed in.
                        store.SignedIn = true;
                        store.Session.Left();
                        now += 60d;
                        store.Session.Returned(now);
                    }

                    ended = started - (shop.Busy ? 1 : 0);
                }

                string at = "seed " + seed;
                Assert.IsFalse(shop.Busy, at + ": the shop is stuck");
                Assert.AreEqual(started, ended, at);
                Assert.AreEqual(0, store.OpenPurchases, at + ": a paid purchase was left open");
                Assert.AreEqual(store.Payments.Count, paid.Count, at + ": payments and grants");
                Assert.AreEqual(store.Payments.Count, save.iapCount, at);
                foreach (string token in store.Payments) CollectionAssert.Contains(save.iapGrantedTokens, token, at);
                payments += store.Payments.Count;
                outcomes += started;
            }

            Assert.Greater(payments, 500, "the made-up store did sell something");
            Assert.Greater(outcomes, 500);
        }
    }
}
