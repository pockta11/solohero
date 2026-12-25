namespace SoloHero.Core.Privacy
{
    /// <summary>D-188: the items of the consent screen, in the order they are shown.</summary>
    public enum ConsentItem
    {
        /// <summary>Required: 14 or older. Younger players would need a parent's consent, which the game cannot check.</summary>
        Age = 0,

        /// <summary>Required: the account, the progress and the purchase records. The game cannot save or pay without them.</summary>
        Game = 1,

        /// <summary>Optional: play and error statistics (Firebase Analytics).</summary>
        Analytics = 2,

        /// <summary>Optional: rewarded ads (AdMob).</summary>
        Ads = 3
    }

    /// <summary>
    /// D-188: the check boxes of the consent screen. On the first run none is checked in advance - a box the player did
    /// not touch is not consent. In the settings the required boxes stay checked: taking those back means deleting the
    /// account and its data (settings, account).
    /// </summary>
    public sealed class ConsentForm
    {
        public const int ItemCount = 4;

        private readonly bool[] _on = new bool[ItemCount];
        private readonly bool _requiredLocked;

        private ConsentForm(bool requiredLocked)
        {
            _requiredLocked = requiredLocked;
        }

        public static ConsentForm FirstRun() => new ConsentForm(false);

        public static ConsentForm ForSettings(ConsentService consent)
        {
            var form = new ConsentForm(true);
            form._on[(int)ConsentItem.Age] = true;
            form._on[(int)ConsentItem.Game] = true;
            form._on[(int)ConsentItem.Analytics] = consent.Analytics;
            form._on[(int)ConsentItem.Ads] = consent.Ads;
            return form;
        }

        public static bool IsRequired(ConsentItem item) => item == ConsentItem.Age || item == ConsentItem.Game;

        public bool IsOn(ConsentItem item) => _on[(int)item];

        public bool IsLocked(ConsentItem item) => _requiredLocked && IsRequired(item);

        /// <summary>Everything the game cannot do without is agreed to; the optional items never hold it back.</summary>
        public bool CanAgree => IsOn(ConsentItem.Age) && IsOn(ConsentItem.Game);

        public bool AllOn
        {
            get
            {
                foreach (bool on in _on)
                    if (!on) return false;
                return true;
            }
        }

        public void Toggle(ConsentItem item)
        {
            if (!IsLocked(item)) _on[(int)item] = !_on[(int)item];
        }

        /// <summary>The "agree to all" row: checks everything, or clears it when everything is checked.</summary>
        public void ToggleAll()
        {
            bool on = !AllOn;
            for (int i = 0; i < ItemCount; i++)
                if (!IsLocked((ConsentItem)i)) _on[i] = on;
        }
    }
}
