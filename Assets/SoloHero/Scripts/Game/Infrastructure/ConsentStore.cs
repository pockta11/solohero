using SoloHero.Core.Privacy;
using UnityEngine;

namespace SoloHero.Game.Infrastructure
{
    /// <summary>
    /// D-188: the consent line in the device's preferences, written at once so it survives a crash of the first session.
    /// Deleting all data clears the preferences, and with them this: the player is then asked again.
    /// </summary>
    public sealed class ConsentStore : IConsentStore
    {
        public const string Key = "privacy_consent";

        public string Load() => PlayerPrefs.GetString(Key, "");

        public void Save(string text)
        {
            PlayerPrefs.SetString(Key, text);
            PlayerPrefs.Save();
        }
    }
}
