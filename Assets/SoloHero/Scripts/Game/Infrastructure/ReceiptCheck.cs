using System;
using SoloHero.Core.Common;
using SoloHero.Core.Economy;
using UnityEngine;

namespace SoloHero.Game.Infrastructure
{
    /// <summary>
    /// D-183 / D-187: a purchase is accepted only with ONE store's RSA signature made for this app's license key
    /// (<see cref="OneStoreLicenseKey"/>), and only if the signed text names this app, the product asked about, the bought
    /// state and a purchase token. Fake billing apps (purchase "bypass") cannot sign, so their purchases fail here and
    /// nothing is paid. The SDK checks the signature as well; this check does not depend on it.
    /// </summary>
    internal static class ReceiptCheck
    {
        public static bool HasKey => OneStoreLicenseKey.Present;

        public static bool TryVerify(StorePurchase purchase, IapProductDef def, out string token, out string reason)
        {
            token = null;
            reason = Check(purchase, def, out StoreReceipt receipt);
            if (reason != null) return false;
            token = receipt.Token;
            return true;
        }

        /// <summary>Why the purchase is not good, or null.</summary>
        private static string Check(StorePurchase purchase, IapProductDef def, out StoreReceipt receipt)
        {
            receipt = default;
            if (purchase == null || def == null || purchase.SignedJson.Length == 0 || purchase.Signature.Length == 0) return "missing";
            if (!HasKey) return "no_key";
            if (!StoreSignature.Verify(OneStoreLicenseKey.Get(), purchase.SignedJson, purchase.Signature)) return "signature";
            try
            {
                var signed = JsonUtility.FromJson<Signed>(purchase.SignedJson);
                receipt = new StoreReceipt(signed.productId, signed.packageName, signed.purchaseToken, signed.purchaseState, signed.quantity);
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Boot, "purchase unreadable: " + e.Message);
                return "unreadable";
            }

            return receipt.Refusal(def.StoreId, Application.identifier);
        }

        /// <summary>The fields read from the signed text (ONE store's names).</summary>
        [Serializable]
        private sealed class Signed
        {
#pragma warning disable 649
            public string productId;
            public string packageName;
            public string purchaseToken;
            public int purchaseState;
            public int quantity;
#pragma warning restore 649
        }
    }
}
