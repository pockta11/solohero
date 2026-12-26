#if UNITY_ANDROID && !SOLOHERO_GOOGLE_PLAY
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OneStore.Auth;
using OneStore.Purchasing;
using SoloHero.Core.Common;
using SoloHero.Core.Economy;
using UnityEngine;
using PurchaseCode = OneStore.Purchasing.ResponseCode;
using SignInCode = OneStore.Auth.ResponseCode;

namespace SoloHero.Game.Infrastructure
{
    /// <summary>
    /// D-187: the shop on ONE store (in-app purchase SDK V21). The decisions are in <see cref="StoreSession"/>; this
    /// component gives it frames and app focus, on the Boot object for as long as the game runs. Release builds only -
    /// development, editor and QA builds use <see cref="FakePurchaseGateway"/>, and the Google Play build has neither
    /// this file nor the plugin (D-189).
    /// </summary>
    public sealed class OneStorePurchaseGateway : MonoBehaviour, IPurchaseGateway
    {
        private StoreSession _session;

        public bool IsReady => _session != null && _session.IsReady;

        private void Awake()
        {
            if (!ReceiptCheck.HasKey)
            {
                Log.Error(LogTag.Boot, "store: no ONE store license key in this build, purchases stay closed");
                return;
            }

            // The plugin prints every purchase with its token and signature at Log level, whatever its own log level is.
            // The game's own Info lines are compiled out of release builds already, so nothing else is lost.
            Debug.unityLogger.filterLogType = LogType.Warning;
            _session = new StoreSession(new OneStoreClient(), ReceiptCheck.TryVerify, PurchaseGateways.ReportCheck);
        }

        public string PriceLabel(IapProduct product) => _session?.PriceLabel(product);

        public void Attach(PurchaseDelivery deliver) => _session?.Attach(deliver);

        public void Buy(IapProduct product, Action<PurchaseOutcome> onDone)
        {
            if (_session != null) _session.Buy(product, onDone);
            else onDone?.Invoke(PurchaseOutcome.Failed);
        }

        private void Update() => _session?.Tick(Time.realtimeSinceStartupAsDouble);

        private void OnApplicationFocus(bool focused) => OnScreen(focused);

        private void OnApplicationPause(bool paused) => OnScreen(!paused);

        private void OnScreen(bool ours)
        {
            if (_session == null) return;
            if (ours) _session.Returned(Time.realtimeSinceStartupAsDouble);
            else _session.Left();
        }

        private void OnDestroy() => _session?.Stop();
    }

    /// <summary>
    /// D-187: the calls to ONE store's Unity plugin (Assets/OneStoreCorpPlugins). Its callbacks already arrive on the main
    /// thread, through a queue that runs the same callbacks again every frame when one of them throws - so nothing thrown
    /// here may leave a callback (<see cref="Guard"/>).
    /// </summary>
    internal sealed class OneStoreClient : IStoreClient
    {
        private readonly string _licenseKey = Convert.ToBase64String(OneStoreLicenseKey.Get());
        private PurchaseClientImpl _client;
        private OneStoreAuthClientImpl _signIn;

        public void Open(IStoreListener listener)
        {
            Close();
            _client = new PurchaseClientImpl(_licenseKey);
            _client.Initialize(new Callback(listener));
        }

        public void Close()
        {
            PurchaseClientImpl client = _client;
            _client = null;
            if (client == null) return;
            try
            {
                client.EndConnection();
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "store connection not ended: " + e.Message);
            }
        }

        public void QueryPurchases() => Client.QueryPurchases(ProductType.INAPP);

        public void QueryProducts(IReadOnlyList<string> storeIds) =>
            Client.QueryProductDetails(new ReadOnlyCollection<string>(new List<string>(storeIds)), ProductType.INAPP);

        public void Buy(string storeId) => Client.Purchase(new PurchaseFlowParams.Builder()
            .SetProductId(storeId)
            .SetProductType(ProductType.INAPP)
            .SetQuantity(1)
            .Build());

        public void Consume(StorePurchase purchase) => Client.ConsumePurchase((PurchaseData)purchase.Native);

        public void SignIn(bool silent, Action<StoreAnswer> onDone)
        {
            // Kept in a field: the plugin's Java side holds the listener, nothing holds this object while it waits.
            _signIn = new OneStoreAuthClientImpl();
            Action<SignInResult> done = result => Guard(() => onDone(FromSignIn(result.Code)));
            if (silent) _signIn.SilentSignIn(done);
            else _signIn.LaunchSignInFlow(done);
        }

        public void InstallStore(Action<StoreAnswer> onDone) =>
            Client.LaunchUpdateOrInstallFlow(result => Guard(() => onDone(FromPurchase(result.Code))));

        private PurchaseClientImpl Client => _client ?? throw new InvalidOperationException("store client is closed");

        private static StoreAnswer FromPurchase(int code)
        {
            switch ((PurchaseCode)code)
            {
                case PurchaseCode.RESULT_OK: return StoreAnswer.Ok;
                case PurchaseCode.RESULT_USER_CANCELED: return StoreAnswer.Cancelled;
                case PurchaseCode.RESULT_ITEM_ALREADY_OWNED: return StoreAnswer.AlreadyOwned;
                case PurchaseCode.RESULT_NEED_LOGIN: return StoreAnswer.NeedLogin;
                case PurchaseCode.RESULT_NEED_UPDATE: return StoreAnswer.NeedUpdate;
                default: return StoreAnswer.Failed;
            }
        }

        private static StoreAnswer FromSignIn(int code)
        {
            switch ((SignInCode)code)
            {
                case SignInCode.RESULT_OK: return StoreAnswer.Ok;
                case SignInCode.SIGN_IN_CANCELED: return StoreAnswer.Cancelled;
                case SignInCode.RESULT_NEED_UPDATE: return StoreAnswer.NeedUpdate;
                default: return StoreAnswer.Failed;
            }
        }

        private static void Guard(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "store callback failed: " + e.Message);
            }
        }

        /// <summary>The signed text and its signature, as the plugin packs them into JsonReceipt.</summary>
        [Serializable]
        private sealed class Envelope
        {
#pragma warning disable 649
            public string json;
            public string signature;
#pragma warning restore 649
        }

        private sealed class Callback : IPurchaseCallback
        {
            private readonly IStoreListener _listener;

            public Callback(IStoreListener listener)
            {
                _listener = listener;
            }

            public void OnSetupFailed(IapResult result) => Fail(StoreRequest.Open, result);

            public void OnProductDetailsSucceeded(List<ProductDetail> details) => Guard(() =>
            {
                var products = new List<StoreProduct>();
                foreach (ProductDetail detail in details)
                    products.Add(new StoreProduct(detail.productId, detail.price, detail.priceCurrencyCode, detail.priceAmountMicros));
                _listener.OnProducts(products);
            });

            public void OnProductDetailsFailed(IapResult result) => Fail(StoreRequest.Products, result);

            public void OnPurchaseSucceeded(List<PurchaseData> purchases) => Guard(() =>
            {
                var list = new List<StorePurchase>();
                foreach (PurchaseData purchase in purchases)
                {
                    var envelope = JsonUtility.FromJson<Envelope>(purchase.JsonReceipt);
                    list.Add(new StorePurchase(purchase.ProductId, envelope.json, envelope.signature, purchase));
                }

                _listener.OnPurchases(list);
            });

            public void OnPurchaseFailed(IapResult result)
            {
                // The SDK checks the signature too. Players who paid end up here if the build carries a wrong license key.
                var code = (PurchaseCode)result.Code;
                if (code == PurchaseCode.ERROR_SIGNATURE_VERIFICATION || code == PurchaseCode.ERROR_SIGNATURE_NOT_VALIDATION)
                    Guard(() => PurchaseGateways.ReportCheck("", "store_" + result.Code));
                Fail(StoreRequest.Purchases, result);
            }

            public void OnConsumeSucceeded(PurchaseData purchase) => Guard(() => _listener.OnConsumed());

            public void OnConsumeFailed(IapResult result) => Fail(StoreRequest.Consume, result);

            public void OnNeedUpdate() => Guard(() => _listener.OnFailed(StoreRequest.None, StoreAnswer.NeedUpdate));

            public void OnNeedLogin() => Guard(() => _listener.OnFailed(StoreRequest.None, StoreAnswer.NeedLogin));

            // Every product is consumable: nothing is acknowledged, and nothing recurs.
            public void OnAcknowledgeSucceeded(PurchaseData purchase, ProductType type)
            {
            }

            public void OnAcknowledgeFailed(IapResult result)
            {
            }

            public void OnManageRecurringProduct(IapResult result, PurchaseData purchase, RecurringAction action)
            {
            }

            private void Fail(StoreRequest request, IapResult result) => Guard(() => _listener.OnFailed(request, FromPurchase(result.Code)));
        }
    }
}
#endif
