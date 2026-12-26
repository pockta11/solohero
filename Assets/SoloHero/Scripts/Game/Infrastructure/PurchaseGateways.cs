using System;
using System.Collections.Generic;
using SoloHero.Core.Analytics;
using SoloHero.Core.Common;
using SoloHero.Core.Economy;
using UnityEngine;

namespace SoloHero.Game.Infrastructure
{
    /// <summary>D-181 / D-183 / D-187 / D-189: picks the store adapter and the purchase ledger for this build.</summary>
    public static class PurchaseGateways
    {
        /// <summary>
        /// The fake store in the editor, development builds and QA builds without the ad SDK (<paramref name="qaBuild"/>,
        /// never shipped - the emulator has no ONE store app); ONE store in Android release builds; else none. A Google
        /// Play build sells nothing, its development builds included - they show the shop its players get (D-189).
        /// </summary>
        public static IPurchaseGateway Create(GameObject host, bool qaBuild)
        {
#if SOLOHERO_GOOGLE_PLAY
            return new NoPurchaseGateway();
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            return new FakePurchaseGateway();
#else
            if (qaBuild) return new FakePurchaseGateway();
#if UNITY_ANDROID
            return host != null ? host.AddComponent<OneStorePurchaseGateway>() : (IPurchaseGateway)new NoPurchaseGateway();
#else
            return new NoPurchaseGateway();
#endif
#endif
        }

        /// <summary>
        /// D-183: the server's purchase records for the real store; the fake store's receipts are made up, so a memory
        /// ledger stands in for it, and for a build that sells nothing.
        /// </summary>
        public static IPurchaseLedger CreateLedger(string userId, bool qaBuild)
        {
#if SOLOHERO_GOOGLE_PLAY || UNITY_EDITOR || DEVELOPMENT_BUILD
            return new LocalPurchaseLedger();
#else
            if (qaBuild) return new LocalPurchaseLedger();
            return new FirebasePurchaseLedger(userId);
#endif
        }

        /// <summary>D-183: one analytics line for a purchase the store reported but the game did not pay (reason).</summary>
        internal static void ReportCheck(string product, string reason)
        {
            Log.Warn(LogTag.Boot, "purchase not delivered: " + product + " " + reason);
            try
            {
                SoloHero.Game.UI.Common.GameAnalytics.Log(AnalyticsEvents.PurchaseCheck,
                    AnalyticsParam.Of(AnalyticsEvents.PProduct, product ?? ""),
                    AnalyticsParam.Of(AnalyticsEvents.PReason, reason ?? ""));
            }
            catch (Exception)
            {
                // Analytics never stands in the way of a purchase.
            }
        }
    }

    /// <summary>
    /// Development builds and the editor: every purchase succeeds at once with a unique token and goes through the same
    /// delivery as a real one, so the shop flow, the grants and the VIP perks can be checked on the emulator (which has
    /// no ONE store app). Never in a release build.
    /// </summary>
    public sealed class FakePurchaseGateway : IPurchaseGateway
    {
        private PurchaseDelivery _deliver;

        public bool IsReady => true;

        public string PriceLabel(IapProduct product) => null;

        public void Attach(PurchaseDelivery deliver) => _deliver = deliver;

        public async void Buy(IapProduct product, Action<PurchaseOutcome> onDone)
        {
            PurchaseOutcome outcome = PurchaseOutcome.Failed;
            try
            {
                if (_deliver != null)
                {
                    DeliveryResult result = await _deliver(product, "fake-" + Guid.NewGuid().ToString("N"));
                    outcome = result == DeliveryResult.Granted || result == DeliveryResult.AlreadyGranted ? PurchaseOutcome.Success
                        : result == DeliveryResult.RetryLater ? PurchaseOutcome.Pending : PurchaseOutcome.Failed;
                }
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "fake purchase failed: " + e.Message);
            }

            onDone?.Invoke(outcome);
        }
    }
}
