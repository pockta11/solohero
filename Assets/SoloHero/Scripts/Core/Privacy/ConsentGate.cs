using System;
using System.Threading.Tasks;
using SoloHero.Core.Boot;
using SoloHero.Core.Common;

namespace SoloHero.Core.Privacy
{
    /// <summary>D-188: the consent screen, as the rest of the game sees it.</summary>
    public interface IConsentPrompt
    {
        /// <summary>
        /// First run or changed terms. Ends only once the player agreed: one who does not leaves the app from the screen.
        /// </summary>
        Task AskAsync(ConsentService consent);

        /// <summary>An ad reward was tapped without consent to ads: asks for that one item; true when the player agreed.</summary>
        void AskAds(Action<bool> onDone);
    }

    /// <summary>
    /// D-188: the first step of the boot. No account is made, no server is asked and no SDK is started before it.
    /// </summary>
    public static class ConsentGate
    {
        /// <summary>
        /// The sign-in the boot may use: <paramref name="online"/> once the player has agreed, else a local session that
        /// collects nothing (a build whose scene has no consent screen, or a screen that failed).
        /// </summary>
        public static async Task<IAuthGateway> PassAsync(ConsentService consent, IConsentPrompt prompt, IAuthGateway online)
        {
            if (consent.IsNeeded)
            {
                try
                {
                    if (prompt == null) Log.Error(LogTag.Boot, "no consent screen in the boot scene (Tools > Setup > Build Growth UI)");
                    else await prompt.AskAsync(consent);
                }
                catch (Exception e)
                {
                    Log.Error(LogTag.Boot, "consent screen failed: " + e.Message);
                }
            }

            if (!consent.IsNeeded) return online;
            Log.Warn(LogTag.Boot, "no consent: playing locally, nothing is collected");
            return new LocalAuthGateway();
        }

        private sealed class LocalAuthGateway : IAuthGateway
        {
            public Task<string> SignInAsync() => Task.FromResult(BootFlow.LocalUserId);
        }
    }
}
