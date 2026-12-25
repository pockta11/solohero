using System.Globalization;

namespace SoloHero.Core.Privacy
{
    /// <summary>
    /// D-188: what the player agreed to on the consent screen, and when. Kept on the device as one short line: it is asked
    /// before there is an account to keep it with. Both required items are part of having a record at all.
    /// </summary>
    public sealed class ConsentRecord
    {
        private const string Format = "C1";
        private const char Separator = '|';

        public ConsentRecord(int terms, long agreedUtc, bool analytics, bool ads)
        {
            Terms = terms;
            AgreedUtc = agreedUtc;
            Analytics = analytics;
            Ads = ads;
        }

        /// <summary><see cref="ConsentService.TermsVersion"/> of the screen the player saw.</summary>
        public int Terms { get; }

        public long AgreedUtc { get; }

        public bool Analytics { get; }

        public bool Ads { get; }

        public string ToText() => string.Join(Separator.ToString(), Format, Terms.ToString(CultureInfo.InvariantCulture),
            AgreedUtc.ToString(CultureInfo.InvariantCulture), Analytics ? "1" : "0", Ads ? "1" : "0");

        /// <summary>The record in <paramref name="text"/>, or null when there is none to read (the player is asked again).</summary>
        public static ConsentRecord Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] parts = text.Split(Separator);
            if (parts.Length != 5 || parts[0] != Format) return null;
            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int terms)) return null;
            if (!long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out long utc)) return null;
            if (!TryFlag(parts[3], out bool analytics) || !TryFlag(parts[4], out bool ads)) return null;
            return new ConsentRecord(terms, utc, analytics, ads);
        }

        private static bool TryFlag(string text, out bool on)
        {
            on = text == "1";
            return on || text == "0";
        }
    }
}
