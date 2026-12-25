namespace SoloHero.Core.Common
{
    public enum FailReason
    {
        None,
        NotEnoughGold,
        NotEnoughGem,
        MaxLevel,
        OnCooldown,
        Locked,
        Busy,
        DailyLimit,
        AdUnavailable,
        SlotsFull,
        NoTalentPoints,
        JobLocked,
        NotEnoughTicket,
        NetworkUnavailable,
        CodeInvalid,
        CodeNotFound,
        NoApPoints,
        LimitReached,
        NotEnoughStones,
        NotEnoughTokens,
        EventEnded,
        NotEnoughAwakenStones,

        /// <summary>D-174 / D-177: awakening needs the skill or pet at its max level.</summary>
        NeedMaxLevel,

        /// <summary>D-175: not enough raid medals.</summary>
        NotEnoughMedals,

        /// <summary>D-181: the store is not reachable or not set up (no license key, no connection to it).</summary>
        StoreUnavailable,

        /// <summary>D-188: a required item of the consent screen is not agreed to.</summary>
        ConsentMissing,

        /// <summary>D-188: ad rewards need the player's consent to ads.</summary>
        AdConsentNeeded,

        /// <summary>D-188: the player just agreed to ads and the first one is still loading.</summary>
        AdPreparing
    }
}
