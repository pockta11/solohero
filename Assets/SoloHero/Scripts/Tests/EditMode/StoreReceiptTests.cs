using System;
using System.Text;
using NUnit.Framework;
using SoloHero.Core.Economy;

namespace SoloHero.Tests.EditMode
{
    /// <summary>
    /// D-187: ONE store's purchase signature (SHA512withRSA) and the rules a signed purchase must meet. The keys were made
    /// with openssl for this file and thrown away; the text has the fields of a ONE store purchase.
    /// </summary>
    public sealed class StoreReceiptTests
    {
        private const string App = "com.example.game";
        private const string Product = "solohero_gem_300";

        private const string Text =
            "{\"orderId\":\"TEST0000000000000001\",\"packageName\":\"com.example.game\",\"productId\":\"solohero_gem_300\",\"p" +
            "urchaseTime\":1766700000000,\"purchaseId\":\"TEST-1\",\"purchaseToken\":\"test-token-0001\",\"developerPayload" +
            "\":\"\uD55C\uAE00 \\/ \\\"q\\\"\",\"purchaseState\":0,\"recurringState\":-1,\"acknowledgeState\":0,\"quantity\":1}";

        // openssl genpkey RSA 1024 (the size ONE store issues), dgst -sha512 -sign
        private const string Key =
            "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQCvuyn7Ppu/7gFh6dokrTtBaRPZpIZQ2FFnERcaLS++lu0ee4WuaoIH7TVEg2Nd" +
            "1BeqJiM4F6ZxXrwQEwV63snQQFsLrVSGR7et2MAWdDYJUyanZjpHj1nSjtSJYIr2h3Rq2qt54OXLmPqagf/veJXOqBMXE7QpNEDZ" +
            "q6/f4ruY6QIDAQAB";
        private const string Signature =
            "P6v0qviS7b4LjyvySU9jdBn/FJp3KLKnwVopHrd833YcgAyYGvj9lLaH/BwOJ0+Ug9O6acmscoqiVycwvDsXl7hSxWSIrofCaONO" +
            "XY69f3VOj6tL7TKXKHujsMN0WiZZu+EKIif6L6U1CIy4Y6RuDfYp19kqOLA2Bc/OzlKfVC4=";

        // The same key and text with another hash, and with another padding (PSS)
        private const string Sha256Signature =
            "GPz2CYPDNigK3Y0BZrvkJ62H39Y8dVrx5nxzoYNJSRlOXY0pUcEP1CznWxk9Dx7STtL8vui1gqq1shYXBOwdT2VkGp8oW7RTdA56" +
            "ozcTGOiSal62Cl3h1cl8A2B7oSixCAQGGjVqH8hnHzsFziOmZV3Rcjq9GDfzlzeVhy58xvc=";
        private const string PssSignature =
            "DwuSLerkwCdr5j1ssUvv1oFAFSvOKvZ+xmF/XcHNp3go33GlmKH5h4SHsRfnW/qi+Hph8rLJjlbNmAWOYvfuvo8DSR6vMBHHe8u8" +
            "V5iQwrJOO4XS1ya2+ggAhRbL5yaGjjxaLmRWCyKMzxACeIbsAGxgfbZrjgDab7Wy3XUJtSQ=";

        // Another 1024 bit key, and a 2048 bit one
        private const string OtherKey =
            "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQCdW+V3j1vewrHoYDUlQmxlK962rK/nawvWwGbmFDfnqtAQx8inE0PsJDG/77J4" +
            "7umEicHH+mrBt/v2Jn4/aD3jxohjtscAhRrRGteczn8NlwMRzQivBMzbL4vcSmmBTceK74b52Erq4IjzSnqH1gsJCNYHj/eDhEjs" +
            "7/HtBgzkJQIDAQAB";
        private const string OtherSignature =
            "DjtxyAGuanoWRL4hSJhJObgTfN9afBsnkjI6HHEpi7Q4vKsbSotFZyiPzHyun98lxWIaA9xJGOy5T9F8Jo2B27vV+C6kKx2S9fmF" +
            "MmTKeAKBCG0SZpxsHtLXhkcArPCBgHYATl1c0N2CRPTG9zARvaMtRbF8poLEZxhqgBq4x0U=";
        private const string LongKey =
            "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAu1jWz0bO4TYizjzVpPwABcgatPbz36U7R4AN+Ok9rBmDqoENwea3HPPE" +
            "3o0FcjKLivgImiQRhGpt5lxNBqGanuZhg2oLjk781NZ6kMfgzMiuZeB6kGE+xvmazYI+yZ6332BqVB7dIodzbRhjzTP4QLppojS4" +
            "VXRHlSPhYaGjAeR+5DrLLirfGzb8bISfgUtILCXQieGP5jBMsEGx0wHQ4pKtM8SqVgImS0DD+sy9TMZNpFuY5MLuLvN08y4gPa8x" +
            "Ygryf5EcQLx/MQZz8NLDHKSu5JG1XvlJKOmMV9OAB/Sy3DJcRwUjeyDCsqWtyesx6EWaD4sjBhTZNsrQbTjltwIDAQAB";
        private const string LongSignature =
            "Dp0seIZJX7Xt7Ev+IcUZ01Mtt81YCdVqsIXkzFEIev9RCQj9GLdSLm8+HQnwLrUAAE2PGbl3q8lm2nQp8DqTm2oZ6dzZljH00xZu" +
            "azEkVIq0jX7ccjgFpDNe0TJ1okXKRju1iAMx1LF+iyTJrD3v31iClA+jQBlY3HLErnsZ3DoXuUZ9h0OTMsgwkx1BHkqwrxqY5BvV" +
            "tufSwCnQT4oksf2GULiNjKZpJVG9fY3ogM1q51yfDYROxaTkthSK6UxojVPe7GP9DyRahVr6Tziut8oDam5aZJ/kk0cSURkrct4f" +
            "lXqTdB8trqdu0NKtFsWWkBy9bzhuOYzDWM5p4sUX7A==";

        // A signature whose first byte is zero, and a key that is not RSA
        private const string ZeroText = "n231";
        private const string ZeroSignature =
            "AN05VyNRToV3loHWgONZiaFJZJGoHSh2VRguiv1P8tuMCd+71LtzpE8sYgQex7+4CsCxd7INBDJDMI/3GpZWK3Z6TNslqT7/4Aq2" +
            "wWzFP2hmJU7HkaxwTNFrnd3Qya4tClgema+KKUXro21t0FAGRl8+jppJ4NCz30VLguxFC6g=";
        private const string Ed25519Key = "MCowBQYDK2VwAyEA4vDS8IaBFBj+ixor/3vE+lGZQZQKidnyJQyC0Wi16xY=";

        // Made with the right key and the right hash of Text, but in a wrong block: the hash at the end of nothing (what a
        // careless check lets through), the padding of encryption, a hash name without its NULL. And a 512 bit key.
        private const string CraftedKey =
            "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQC5o/+waIhQ225XvjJBcDYKSc89O+p+iybnprqsdDYl+vTkAjSSdYJVtYhHymxt" +
            "B+yGx43HEjV/p90khV4ROUFAV3ZKkjp8XGESgo7fBkDaMUUHu/p0ap8I/VL+K4KBjnzj3Z3OuoO/7w2XHlZz9VLkNqZhQCdS7co2" +
            "/E5lCSaWdQIDAQAB";
        private const string CraftedGood =
            "bpi6UsV719pPahB2/kkBVscAfMsm9gL8k2Ad/Wx0uWPlsqQpjSBUPPLAHKGEDZNkFnNYftVhQZRJIkHAmgJmNJAUszbgqbRWgIa1" +
            "iM2M1MAZGPVbxXNKm0Cr+pZkf7BQywIx/Zg9BOptWKMLiWBAJmM29WSjUjJtHDXgiJcEgF8=";
        private const string CraftedShortPadding =
            "rgRMv1sjYyi3QqTJdKdH1fVAqCsH39XJ/p84kacVgmYZ1Z6iLdv8qcJsKpgjKCL/JE3qp7mMbjBwqNICLtAXqFXDb/4AnwUWMVpF" +
            "/oDoK+SPZGlEa3M5epHPTvjyAaOz6JLNaejHqqJXTupluvlDl5lGFqedVYQlgSbMUYM63EY=";
        private const string CraftedEncryptionPadding =
            "j7uZKgOuZwp9ln+hlz6lIuM721KTiDRi2LFigi8lLp7uIToGNlHe8VefTa7yrcqD2V9iXZPYHCD1s4saAsAcJwRbJGxDMoetIy7M" +
            "4M+9LVY9nyJ/AY6wNx6roDMshOWRoeiwKwsOfTyVBJtCVtR3AA/FTS/OfqLbOAWQIVHSQHs=";
        private const string CraftedHashName =
            "CUrbj6cKsK1xa7dJsv7reZ8OlEp8zlR3mMGWHUdZzH05s9Brb+SjEziYXJRp8Hix150uHtbQMD8mZEq5hZ2fR2e6JvCiBlW3Wan9" +
            "kIdDxgLgHaaf6UEF1r+kUa6RGjltt9FsDPhL/wCdYqm8dUX61/2ox32d0A8VLuv+ZjZ94As=";
        private const string ShortKey =
            "MFwwDQYJKoZIhvcNAQEBBQADSwAwSAJBAO3rFvNiucI8vqfBc3HtZUHzwald00bbcahuP9zlj/xgN6lHY1T4wlc3ZsfSLaIGpmTx" +
            "QnOJb8Fp4xdFdzK6BgsCAwEAAQ==";

        private static byte[] Der(string base64) => Convert.FromBase64String(base64);

        [Test]
        public void Signature_OfTheStoresKey_IsAccepted()
        {
            Assert.IsTrue(StoreSignature.Verify(Der(Key), Text, Signature));
            Assert.IsTrue(StoreSignature.Verify(Der(OtherKey), Text, OtherSignature));
            Assert.IsTrue(StoreSignature.Verify(Der(LongKey), Text, LongSignature), "2048 bit");
            Assert.AreEqual(0, Der(ZeroSignature)[0], "the case this vector is for");
            Assert.IsTrue(StoreSignature.Verify(Der(Key), ZeroText, ZeroSignature), "a leading zero byte");
            Assert.IsTrue(StoreSignature.Verify(Der(Key), Text, Signature.Insert(76, "\n")), "line breaks as in PEM");
        }

        [Test]
        public void Signature_AnyChangeToTheText_IsRefused()
        {
            byte[] key = Der(Key);
            Assert.IsFalse(StoreSignature.Verify(key, Text.Replace("solohero_gem_300", "solohero_gem_3300"), Signature));
            Assert.IsFalse(StoreSignature.Verify(key, Text.Replace("test-token-0001", "test-token-0002"), Signature));
            Assert.IsFalse(StoreSignature.Verify(key, Text + " ", Signature));
            byte[] data = Encoding.UTF8.GetBytes(Text);
            byte[] signature = Der(Signature);
            for (int i = 0; i < data.Length; i += 7)
            {
                data[i] ^= 1;
                Assert.IsFalse(StoreSignature.Verify(key, data, signature), "byte " + i);
                data[i] ^= 1;
            }

            Assert.IsTrue(StoreSignature.Verify(key, data, signature), "back to the signed text");
        }

        [Test]
        public void Signature_AnyChangeToTheSignature_IsRefused()
        {
            byte[] key = Der(Key);
            byte[] data = Encoding.UTF8.GetBytes(Text);
            byte[] signature = Der(Signature);
            for (int bit = 0; bit < signature.Length * 8; bit += 13)
            {
                signature[bit / 8] ^= (byte)(1 << (bit % 8));
                Assert.IsFalse(StoreSignature.Verify(key, data, signature), "bit " + bit);
                signature[bit / 8] ^= (byte)(1 << (bit % 8));
            }

            Assert.IsFalse(StoreSignature.Verify(key, Text, Sha256Signature), "another hash");
            Assert.IsFalse(StoreSignature.Verify(key, Text, PssSignature), "another padding");
            Assert.IsFalse(StoreSignature.Verify(key, Text, OtherSignature), "another key's signature");
            Assert.IsFalse(StoreSignature.Verify(Der(OtherKey), Text, Signature), "another app's key");
        }

        [Test]
        public void Signature_TheRightHashInAWrongBlock_IsRefused()
        {
            byte[] key = Der(CraftedKey);
            Assert.IsTrue(StoreSignature.Verify(key, Text, CraftedGood), "the block as the standard has it");
            Assert.IsFalse(StoreSignature.Verify(key, Text, CraftedShortPadding));
            Assert.IsFalse(StoreSignature.Verify(key, Text, CraftedEncryptionPadding));
            Assert.IsFalse(StoreSignature.Verify(key, Text, CraftedHashName));
        }

        [Test]
        public void Signature_WrongLengthsAndTrivialNumbers_AreRefused()
        {
            byte[] key = Der(Key);
            byte[] data = Encoding.UTF8.GetBytes(Text);
            byte[] signature = Der(Signature);
            var longer = new byte[signature.Length + 1];
            Array.Copy(signature, 0, longer, 1, signature.Length);
            var shorter = new byte[signature.Length - 1];
            Array.Copy(signature, shorter, shorter.Length);
            var one = new byte[signature.Length];
            one[one.Length - 1] = 1;
            var huge = new byte[signature.Length];
            for (int i = 0; i < huge.Length; i++) huge[i] = 0xFF;

            Assert.IsFalse(StoreSignature.Verify(key, data, longer), "the same number with a byte in front");
            Assert.IsFalse(StoreSignature.Verify(key, data, shorter));
            Assert.IsFalse(StoreSignature.Verify(key, data, new byte[0]));
            Assert.IsFalse(StoreSignature.Verify(key, data, new byte[signature.Length]), "zero");
            Assert.IsFalse(StoreSignature.Verify(key, data, one), "one");
            Assert.IsFalse(StoreSignature.Verify(key, data, huge), "not below the modulus");
            Assert.IsFalse(StoreSignature.Verify(key, data, null));
            Assert.IsFalse(StoreSignature.Verify(key, null, signature));
            Assert.IsFalse(StoreSignature.Verify(key, Text, ""));
            Assert.IsFalse(StoreSignature.Verify(key, "", Signature));
            Assert.IsFalse(StoreSignature.Verify(key, Text, "not base64!"));
        }

        [Test]
        public void Key_OnlyAWholeRsaPublicKey_IsUsable()
        {
            Assert.IsTrue(StoreSignature.IsUsableKey(Der(Key)));
            Assert.AreEqual(162, Der(Key).Length, "the size of the key ONEconsole shows");
            Assert.IsTrue(StoreSignature.IsUsableKey(Der(LongKey)));
            Assert.IsFalse(StoreSignature.IsUsableKey(null));
            Assert.IsFalse(StoreSignature.IsUsableKey(new byte[0]), "a build before the key was set");
            Assert.IsFalse(StoreSignature.IsUsableKey(Der(Ed25519Key)));
            Assert.IsFalse(StoreSignature.IsUsableKey(Der(ShortKey)), "512 bit: not a key a store would use");
            byte[] key = Der(Key);
            Assert.AreEqual(0x01, key[15], "the last byte of the name rsaEncryption");
            key[15] = 0x0A;
            Assert.IsFalse(StoreSignature.IsUsableKey(key), "an RSA key for another scheme (PSS)");
            key[15] = 0x01;
            for (int length = 0; length < key.Length; length++)
            {
                var cut = new byte[length];
                Array.Copy(key, cut, length);
                Assert.IsFalse(StoreSignature.IsUsableKey(cut), "cut to " + length);
            }

            var padded = new byte[key.Length + 1];
            Array.Copy(key, padded, key.Length);
            Assert.IsFalse(StoreSignature.IsUsableKey(padded), "a byte too many");
        }

        [Test]
        public void Receipt_OnlyThisProductOfThisApp_BoughtOnce_IsPaid()
        {
            Assert.IsNull(new StoreReceipt(Product, App, "t", 0, 1).Refusal(Product, App));
            Assert.IsNull(new StoreReceipt(Product, App, "t", 0, 0).Refusal(Product, App), "an older purchase without a quantity");
            Assert.AreEqual("no_match", new StoreReceipt("solohero_gem_3300", App, "t", 0, 1).Refusal(Product, App));
            Assert.AreEqual("no_match", new StoreReceipt(null, App, "t", 0, 1).Refusal(Product, App));
            Assert.AreEqual("no_match", new StoreReceipt("", App, "t", 0, 1).Refusal("", App));
            Assert.AreEqual("package", new StoreReceipt(Product, "com.example.other", "t", 0, 1).Refusal(Product, App));
            Assert.AreEqual("package", new StoreReceipt(Product, null, "t", 0, 1).Refusal(Product, null));
            Assert.AreEqual("state_1", new StoreReceipt(Product, App, "t", 1, 1).Refusal(Product, App), "cancelled");
            Assert.AreEqual("state_2", new StoreReceipt(Product, App, "t", 2, 1).Refusal(Product, App), "refunded");
            Assert.AreEqual("quantity", new StoreReceipt(Product, App, "t", 0, 2).Refusal(Product, App));
            Assert.AreEqual("no_token", new StoreReceipt(Product, App, "", 0, 1).Refusal(Product, App));
        }

        [Test]
        public void Price_WonIsDigitsForTheShopsWonSign_OthersKeepTheirCurrency()
        {
            Assert.AreEqual("5,900", new StoreProduct("a", "5900", "KRW", 5_900_000_000L).PriceLabel);
            Assert.AreEqual("12,000", new StoreProduct("a", "12000", "krw", 12_000_000_000L).PriceLabel);
            Assert.AreEqual("5,900", new StoreProduct("a", "5,900.00", "KRW", 0L).PriceLabel, "the amount only as text");
            Assert.AreEqual("550", new StoreProduct("a", "\u20A9550", "KRW", 0L).PriceLabel);
            Assert.AreEqual("3.99 USD", new StoreProduct("a", "3.99", "USD", 3_990_000L).PriceLabel);
            Assert.IsNull(new StoreProduct("a", "", "KRW", 0L).PriceLabel, "no price: the shop shows its own");
            Assert.IsNull(new StoreProduct("a", null, null, 0L).PriceLabel);
        }
    }
}
