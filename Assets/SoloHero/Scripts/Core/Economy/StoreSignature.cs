using System;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace SoloHero.Core.Economy
{
    /// <summary>
    /// D-187: checks the signature ONE store puts on a purchase (SHA512withRSA = RSASSA-PKCS1-v1_5 with SHA-512) against
    /// the app's license key. Written out with BigInteger instead of the platform's RSA classes: Unity's class library has
    /// no ImportSubjectPublicKeyInfo, and the providers are looked up by name, which IL2CPP code stripping can break
    /// without a build error. The whole padded block is compared, so nothing but the exact hash passes.
    /// </summary>
    public static class StoreSignature
    {
        /// <summary>ONE store issues 1024 bit keys; anything shorter is not a key of theirs.</summary>
        public const int MinKeyBits = 1024;

        private const int HashBytes = 64;
        private const byte TagInteger = 0x02;
        private const byte TagBitString = 0x03;
        private const byte TagObjectId = 0x06;
        private const byte TagSequence = 0x30;

        /// <summary>1.2.840.113549.1.1.1 (rsaEncryption).</summary>
        private static readonly byte[] RsaObjectId = { 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01 };

        /// <summary>DER of DigestInfo for SHA-512, without the hash itself (RFC 8017, 9.2 note 1).</summary>
        private static readonly byte[] Sha512DigestInfo =
        {
            0x30, 0x51, 0x30, 0x0D, 0x06, 0x09, 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x02, 0x03, 0x05, 0x00, 0x04, 0x40
        };

        /// <summary>
        /// True when <paramref name="signature"/> (Base64) is the signature of <paramref name="signedText"/> (as UTF-8)
        /// under the public key (DER, X.509 SubjectPublicKeyInfo). Anything malformed is simply false.
        /// </summary>
        public static bool Verify(byte[] publicKeyDer, string signedText, string signature)
        {
            if (string.IsNullOrEmpty(signedText) || string.IsNullOrEmpty(signature)) return false;
            byte[] raw;
            try
            {
                raw = Convert.FromBase64String(signature);
            }
            catch (FormatException)
            {
                return false;
            }

            return Verify(publicKeyDer, Encoding.UTF8.GetBytes(signedText), raw);
        }

        public static bool Verify(byte[] publicKeyDer, byte[] data, byte[] signature)
        {
            if (data == null || signature == null || !TryReadKey(publicKeyDer, out byte[] modulus, out byte[] exponent)) return false;
            if (signature.Length != modulus.Length) return false;
            BigInteger n = FromBigEndian(modulus);
            BigInteger s = FromBigEndian(signature);
            if (s >= n) return false;

            byte[] block = ToBigEndian(BigInteger.ModPow(s, FromBigEndian(exponent), n), modulus.Length);
            byte[] expected = ExpectedBlock(data, modulus.Length);
            if (block == null || expected == null) return false;
            int difference = 0;
            for (int i = 0; i < expected.Length; i++) difference |= block[i] ^ expected[i];
            return difference == 0;
        }

        /// <summary>True when the bytes are an RSA public key this class can use (the release build checks its key).</summary>
        public static bool IsUsableKey(byte[] publicKeyDer) => TryReadKey(publicKeyDer, out _, out _);

        /// <summary>00 01 FF..FF 00 DigestInfo hash, as long as the modulus (EMSA-PKCS1-v1_5).</summary>
        private static byte[] ExpectedBlock(byte[] data, int length)
        {
            int tail = Sha512DigestInfo.Length + HashBytes;
            if (length < tail + 11) return null;
            byte[] hash;
            using (var sha = new SHA512Managed()) hash = sha.ComputeHash(data);
            var block = new byte[length];
            block[1] = 0x01;
            int separator = length - tail - 1;
            for (int i = 2; i < separator; i++) block[i] = 0xFF;
            Array.Copy(Sha512DigestInfo, 0, block, separator + 1, Sha512DigestInfo.Length);
            Array.Copy(hash, 0, block, length - HashBytes, HashBytes);
            return block;
        }

        /// <summary>SEQUENCE { SEQUENCE { rsaEncryption, NULL }, BIT STRING { SEQUENCE { modulus, exponent } } }.</summary>
        private static bool TryReadKey(byte[] der, out byte[] modulus, out byte[] exponent)
        {
            modulus = null;
            exponent = null;
            if (der == null) return false;
            int at = 0;
            if (!TryEnter(der, ref at, der.Length, TagSequence, out int outerEnd) || outerEnd != der.Length) return false;
            if (!TryEnter(der, ref at, outerEnd, TagSequence, out int algorithmEnd)) return false;
            if (!TryEnter(der, ref at, algorithmEnd, TagObjectId, out int idEnd) || !Matches(der, at, idEnd, RsaObjectId)) return false;
            at = algorithmEnd;
            if (!TryEnter(der, ref at, outerEnd, TagBitString, out int bitsEnd) || bitsEnd != outerEnd) return false;
            if (at >= bitsEnd || der[at++] != 0) return false;
            if (!TryEnter(der, ref at, bitsEnd, TagSequence, out int keyEnd) || keyEnd != bitsEnd) return false;
            if (!TryReadInteger(der, ref at, keyEnd, out modulus) || !TryReadInteger(der, ref at, keyEnd, out exponent)) return false;
            return at == keyEnd && modulus.Length * 8 >= MinKeyBits && (modulus[modulus.Length - 1] & 1) == 1;
        }

        /// <summary>A positive INTEGER as big-endian bytes without leading zeros.</summary>
        private static bool TryReadInteger(byte[] der, ref int at, int end, out byte[] value)
        {
            value = null;
            if (!TryEnter(der, ref at, end, TagInteger, out int valueEnd)) return false;
            int from = at;
            while (from < valueEnd && der[from] == 0) from++;
            if (from == valueEnd) return false;
            value = new byte[valueEnd - from];
            Array.Copy(der, from, value, 0, value.Length);
            at = valueEnd;
            return true;
        }

        /// <summary>Steps over a tag and its length; <paramref name="at"/> is then the first content byte.</summary>
        private static bool TryEnter(byte[] der, ref int at, int end, byte tag, out int contentEnd)
        {
            contentEnd = 0;
            if (at + 2 > end || der[at] != tag) return false;
            int length = der[at + 1];
            at += 2;
            if (length >= 0x80)
            {
                int count = length - 0x80;
                if (count < 1 || count > 2 || at + count > end) return false;
                length = 0;
                for (int i = 0; i < count; i++) length = (length << 8) | der[at++];
            }

            contentEnd = at + length;
            return contentEnd <= end;
        }

        private static bool Matches(byte[] der, int from, int to, byte[] expected)
        {
            if (to - from != expected.Length) return false;
            for (int i = 0; i < expected.Length; i++)
                if (der[from + i] != expected[i]) return false;
            return true;
        }

        private static BigInteger FromBigEndian(byte[] bytes)
        {
            // BigInteger reads little-endian two's complement: reverse, with a zero on top so the value stays positive.
            var little = new byte[bytes.Length + 1];
            for (int i = 0; i < bytes.Length; i++) little[i] = bytes[bytes.Length - 1 - i];
            return new BigInteger(little);
        }

        private static byte[] ToBigEndian(BigInteger value, int length)
        {
            byte[] little = value.ToByteArray();
            var big = new byte[length];
            for (int i = 0; i < little.Length; i++)
            {
                if (i < length) big[length - 1 - i] = little[i];
                else if (little[i] != 0) return null;
            }

            return big;
        }
    }
}
