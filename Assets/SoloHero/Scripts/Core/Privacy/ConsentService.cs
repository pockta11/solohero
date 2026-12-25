using System;
using SoloHero.Core.Common;

namespace SoloHero.Core.Privacy
{
    /// <summary>D-188: where the consent line is kept on the device.</summary>
    public interface IConsentStore
    {
        /// <summary>The kept line, or null / empty when there is none.</summary>
        string Load();

        void Save(string text);
    }

    /// <summary>
    /// D-188: the player's consent to the collection of personal data. While <see cref="IsNeeded"/> nothing may be
    /// collected: no account, no server save, no analytics, no ad SDK (<see cref="ConsentGate"/> runs before all of them).
    /// The two optional items follow <see cref="Changed"/>: analytics and ads start and stop with it.
    /// </summary>
    public sealed class ConsentService
    {
        /// <summary>
        /// The version of what the consent screen says. Raise it whenever an item, its purpose, its recipient or how long
        /// it is kept changes (screen, strings and store/privacy-policy.html together): every player is then asked again.
        /// </summary>
        public const int TermsVersion = 1;

        private readonly IConsentStore _store;
        private readonly IClock _clock;
        private ConsentRecord _record;

        public ConsentService(IConsentStore store, IClock clock)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _record = ConsentRecord.Parse(store.Load());
        }

        /// <summary>An optional item was switched on or off, or the player agreed for the first time.</summary>
        public event Action Changed;

        /// <summary>The player has not agreed to the current terms (first run, changed terms, all data deleted).</summary>
        public bool IsNeeded => _record == null || _record.Terms != TermsVersion;

        /// <summary>Asked again because the terms changed, not because the player is new.</summary>
        public bool TermsChanged => _record != null && IsNeeded;

        public bool Analytics => !IsNeeded && _record.Analytics;

        public bool Ads => !IsNeeded && _record.Ads;

        /// <summary>When the player last confirmed the choices (0 while consent is needed).</summary>
        public long AgreedUtc => IsNeeded ? 0L : _record.AgreedUtc;

        /// <summary>Keeps the choices of <paramref name="form"/>; fails while a required item is not agreed to.</summary>
        public Result Agree(ConsentForm form)
        {
            if (form == null || !form.CanAgree) return Result.Fail(FailReason.ConsentMissing);
            Keep(form.IsOn(ConsentItem.Analytics), form.IsOn(ConsentItem.Ads));
            return Result.Success;
        }

        /// <summary>The player tapped an ad reward and agreed to ads there; the other choices stay as they are.</summary>
        public Result AgreeToAds()
        {
            if (IsNeeded) return Result.Fail(FailReason.ConsentMissing);
            Keep(_record.Analytics, true);
            return Result.Success;
        }

        private void Keep(bool analytics, bool ads)
        {
            bool changed = IsNeeded || analytics != _record.Analytics || ads != _record.Ads;
            _record = new ConsentRecord(TermsVersion, _clock.UtcNowSeconds, analytics, ads);
            _store.Save(_record.ToText());
            if (changed) Changed?.Invoke();
        }
    }
}
