using System;

namespace SoloHero.Core.Economy
{
    /// <summary>D-187: one purchase as ONE store reports it - the signed text, its signature and the SDK's own object.</summary>
    public sealed class StorePurchase
    {
        public StorePurchase(string productId, string signedJson, string signature, object native)
        {
            ProductId = productId ?? "";
            SignedJson = signedJson ?? "";
            Signature = signature ?? "";
            Native = native;
        }

        /// <summary>What the SDK says was bought: it routes the purchase, but only the signed text is believed.</summary>
        public string ProductId { get; }

        public string SignedJson { get; }

        public string Signature { get; }

        /// <summary>Handed back to the client that reported it, to close (consume) the purchase.</summary>
        public object Native { get; }
    }

    /// <summary>
    /// D-187: the fields of a purchase whose signature was checked, and the rules it must meet to be paid: this product,
    /// this app, bought (not cancelled or refunded), one piece, with a token to remember it by.
    /// </summary>
    public readonly struct StoreReceipt
    {
        /// <summary>ONE store's purchaseState: 0 bought, 1 cancelled, 2 refunded.</summary>
        public const int StateBought = 0;

        public readonly string ProductId;
        public readonly string PackageName;
        public readonly string Token;
        public readonly int State;
        public readonly int Quantity;

        public StoreReceipt(string productId, string packageName, string token, int state, int quantity)
        {
            ProductId = productId;
            PackageName = packageName;
            Token = token;
            State = state;
            Quantity = quantity;
        }

        /// <summary>Why this purchase is not paid, or null when it is good.</summary>
        public string Refusal(string storeId, string packageName)
        {
            if (string.IsNullOrEmpty(storeId) || !string.Equals(ProductId, storeId, StringComparison.Ordinal)) return "no_match";
            if (string.IsNullOrEmpty(packageName) || !string.Equals(PackageName, packageName, StringComparison.Ordinal)) return "package";
            if (State != StateBought) return "state_" + State;

            // The game always asks for one. A larger purchase would be paid once and closed, so it is left to the
            // store's refund instead of shorting the player.
            if (Quantity > 1) return "quantity";
            return string.IsNullOrEmpty(Token) ? "no_token" : null;
        }
    }

    /// <summary>D-187: a product as the store sells it, and its price as the shop's label shows it.</summary>
    public sealed class StoreProduct
    {
        private const string Won = "KRW";
        private const long MicrosPerUnit = 1_000_000L;

        public StoreProduct(string storeId, string price, string currency, long priceMicros)
        {
            StoreId = storeId ?? "";
            PriceLabel = Label(price, currency, priceMicros);
        }

        public string StoreId { get; }

        /// <summary>Digits and commas only for won (the shop adds its won sign), else the amount and its currency code.</summary>
        public string PriceLabel { get; }

        private static string Label(string price, string currency, long micros)
        {
            string text = (price ?? "").Trim();
            string code = (currency ?? "").Trim();
            if (!string.Equals(code, Won, StringComparison.OrdinalIgnoreCase))
                return text.Length == 0 ? null : code.Length == 0 ? text : text + " " + code;

            long won = micros / MicrosPerUnit;
            if (won <= 0L) long.TryParse(DigitsOf(text), out won);
            return won > 0L ? won.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : null;
        }

        /// <summary>The whole-number part of a price text ("5,900.00" is 5900).</summary>
        private static string DigitsOf(string text)
        {
            var digits = new System.Text.StringBuilder();
            foreach (char c in text)
            {
                if (c == '.') break;
                if (c >= '0' && c <= '9') digits.Append(c);
            }

            return digits.ToString();
        }
    }
}
