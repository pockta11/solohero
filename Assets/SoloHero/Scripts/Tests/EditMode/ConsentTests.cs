using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using SoloHero.Core.Boot;
using SoloHero.Core.Common;
using SoloHero.Core.Config;
using SoloHero.Core.Economy;
using SoloHero.Core.Privacy;
using SoloHero.Core.Save;

namespace SoloHero.Tests.EditMode
{
    /// <summary>
    /// D-188: nothing about the player is collected before the consent screen is agreed to, the optional items stay off
    /// unless ticked, and the screen, the public privacy policy and the manifest say the same.
    /// </summary>
    public sealed class ConsentTests
    {
        private const string TablePath = "Assets/SoloHero/Data/Strings/strings_ko.txt";
        private const string ManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";
        private const string GameRoot = "Assets/SoloHero/Scripts/Game/";
        private const long Now = 1798243200L;

        // ---- The kept line ----

        [Test]
        public void Record_RoundTrips()
        {
            foreach (bool analytics in new[] { false, true })
            foreach (bool ads in new[] { false, true })
            {
                ConsentRecord read = ConsentRecord.Parse(new ConsentRecord(3, Now, analytics, ads).ToText());
                Assert.AreEqual(3, read.Terms);
                Assert.AreEqual(Now, read.AgreedUtc);
                Assert.AreEqual(analytics, read.Analytics);
                Assert.AreEqual(ads, read.Ads);
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("C1")]
        [TestCase("C2|1|5|1|0")]
        [TestCase("C1|1|5|1")]
        [TestCase("C1|1|5|1|0|0")]
        [TestCase("C1|x|5|1|0")]
        [TestCase("C1|1|-5|1|0")]
        [TestCase("C1|1|5|2|0")]
        [TestCase("C1|1|5|1|true")]
        public void Record_Unreadable_IsNoConsent(string text)
        {
            Assert.IsNull(ConsentRecord.Parse(text));
            Assert.IsTrue(new ConsentService(new Store { Text = text }, new Clock()).IsNeeded);
        }

        // ---- The check boxes ----

        [Test]
        public void Form_FirstRun_NothingIsTickedInAdvance()
        {
            ConsentForm form = ConsentForm.FirstRun();
            foreach (ConsentItem item in Items) Assert.IsFalse(form.IsOn(item), item.ToString());
            Assert.IsFalse(form.CanAgree);
        }

        [Test]
        public void Form_CanAgree_NeedsBothRequiredItemsAndNothingElse()
        {
            foreach (bool age in new[] { false, true })
            foreach (bool game in new[] { false, true })
            foreach (bool optional in new[] { false, true })
            {
                ConsentForm form = Ticked(age, game, optional, optional);
                Assert.AreEqual(age && game, form.CanAgree, age + " " + game + " " + optional);
            }
        }

        [Test]
        public void Form_ToggleAll_TicksTheRestThenClears()
        {
            ConsentForm form = Ticked(true, false, false, true);
            form.ToggleAll();
            Assert.IsTrue(form.AllOn);
            Assert.IsTrue(Items.All(form.IsOn));
            form.ToggleAll();
            Assert.IsFalse(Items.Any(form.IsOn));
        }

        [Test]
        public void Form_Settings_RequiredItemsCannotBeUnticked()
        {
            ConsentService consent = Agreed(true, false);
            ConsentForm form = ConsentForm.ForSettings(consent);
            foreach (ConsentItem item in Items) form.Toggle(item);
            Assert.IsTrue(form.IsOn(ConsentItem.Age));
            Assert.IsTrue(form.IsOn(ConsentItem.Game));
            Assert.IsFalse(form.IsOn(ConsentItem.Analytics));
            Assert.IsTrue(form.IsOn(ConsentItem.Ads));
            form.ToggleAll();
            form.ToggleAll();
            Assert.IsTrue(form.CanAgree);
            Assert.IsFalse(form.IsOn(ConsentItem.Ads));
        }

        // ---- The consent ----

        [Test]
        public void Agree_RequiredMissing_KeepsNothing()
        {
            var store = new Store();
            var consent = new ConsentService(store, new Clock());
            int changes = 0;
            consent.Changed += () => changes++;

            Result result = consent.Agree(Ticked(true, false, true, true));

            Assert.AreEqual(FailReason.ConsentMissing, result.Reason);
            Assert.IsTrue(consent.IsNeeded);
            Assert.IsFalse(consent.Analytics || consent.Ads);
            Assert.IsNull(store.Text);
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void Agree_RequiredOnly_OptionalItemsStayOff_AndTheNextStartDoesNotAsk()
        {
            var store = new Store();
            var consent = new ConsentService(store, new Clock());
            int changes = 0;
            consent.Changed += () => changes++;

            Assert.IsTrue(consent.Agree(Ticked(true, true, false, false)).Ok);

            Assert.AreEqual(1, changes);
            foreach (ConsentService start in new[] { consent, new ConsentService(store, new Clock()) })
            {
                Assert.IsFalse(start.IsNeeded);
                Assert.IsFalse(start.Analytics || start.Ads);
                Assert.AreEqual(Now, start.AgreedUtc);
            }
        }

        [Test]
        public void Agree_Again_TellsOnlyWhenAnOptionalItemChanged()
        {
            ConsentService consent = Agreed(false, false);
            int changes = 0;
            consent.Changed += () => changes++;

            consent.Agree(Ticked(true, true, false, false));
            Assert.AreEqual(0, changes);
            consent.Agree(Ticked(true, true, true, false));
            Assert.AreEqual(1, changes);
            Assert.IsTrue(consent.Analytics);
            consent.Agree(Ticked(true, true, false, true));
            Assert.AreEqual(2, changes);
            Assert.IsFalse(consent.Analytics);
            Assert.IsTrue(consent.Ads);
        }

        [Test]
        public void ChangedTerms_AskAgain_AndSwitchTheOptionalItemsOff()
        {
            foreach (int terms in new[] { ConsentService.TermsVersion - 1, ConsentService.TermsVersion + 1 })
            {
                var consent = new ConsentService(new Store { Text = new ConsentRecord(terms, 5L, true, true).ToText() }, new Clock());
                Assert.IsTrue(consent.IsNeeded);
                Assert.IsTrue(consent.TermsChanged);
                Assert.IsFalse(consent.Analytics || consent.Ads);
                Assert.AreEqual(0L, consent.AgreedUtc);
            }

            Assert.IsFalse(new ConsentService(new Store(), new Clock()).TermsChanged);
        }

        [Test]
        public void AgreeToAds_ChangesOnlyTheAds_AndNeedsTheRequiredConsentFirst()
        {
            var none = new ConsentService(new Store(), new Clock());
            Assert.AreEqual(FailReason.ConsentMissing, none.AgreeToAds().Reason);
            Assert.IsTrue(none.IsNeeded);

            foreach (bool analytics in new[] { false, true })
            {
                ConsentService consent = Agreed(analytics, false);
                Assert.IsTrue(consent.AgreeToAds().Ok);
                Assert.IsTrue(consent.Ads);
                Assert.AreEqual(analytics, consent.Analytics);
            }
        }

        // ---- The boot ----

        [Test]
        public void Gate_AgreedBefore_SignsInWithoutAsking()
        {
            var prompt = new Prompt();
            Assert.AreEqual("online", Pass(Agreed(false, false), prompt));
            Assert.AreEqual(0, prompt.Asked);
        }

        [Test]
        public void Gate_FirstRun_AsksAndThenSignsIn()
        {
            var prompt = new Prompt { Answer = c => c.Agree(Ticked(true, true, false, false)) };
            Assert.AreEqual("online", Pass(new ConsentService(new Store(), new Clock()), prompt));
            Assert.AreEqual(1, prompt.Asked);
        }

        [Test]
        public void Gate_NoAnswerNoScreenOrBrokenScreen_StaysOnTheDevice()
        {
            Assert.AreEqual(BootFlow.LocalUserId, Pass(new ConsentService(new Store(), new Clock()), new Prompt()));
            Assert.AreEqual(BootFlow.LocalUserId, Pass(new ConsentService(new Store(), new Clock()), null));
            Assert.AreEqual(BootFlow.LocalUserId, Pass(new ConsentService(new Store(), new Clock()),
                new Prompt { Answer = c => throw new InvalidOperationException("broken") }));
        }

        /// <summary>
        /// The order the boot really has: the gate, then the sign-in with what it returned; and no other class starts an
        /// SDK by itself (AdService used to, in its own Start).
        /// </summary>
        [Test]
        public void Code_NothingStartsBeforeTheConsent()
        {
            string boot = File.ReadAllText(GameRoot + "Boot/BootSequence.cs");
            int gate = boot.IndexOf("IAuthGateway signIn = await ConsentGate.PassAsync(", StringComparison.Ordinal);
            int signIn = boot.IndexOf("BootFlow.RunAsync(signIn,", StringComparison.Ordinal);
            Assert.Greater(gate, 0);
            Assert.Greater(signIn, gate);
            string before = boot.Substring(0, gate);
            foreach (string call in new[] { "SignInAsync", "CheckAndFixDependenciesAsync", "new AnalyticsService", ".Begin(" })
                StringAssert.DoesNotContain(call, before.Substring(before.IndexOf("public async Task RunAsync()", StringComparison.Ordinal)));

            string ads = File.ReadAllText(GameRoot + "Infrastructure/AdService.cs");
            StringAssert.DoesNotMatch(@"void (Start|Awake|OnEnable)\(\)", ads);
            foreach (string file in Directory.GetFiles(GameRoot, "*.cs", SearchOption.AllDirectories))
            {
                string name = Path.GetFileName(file);
                string code = File.ReadAllText(file);
                StringAssert.DoesNotContain("SetAnalyticsCollectionEnabled(true)", code, name);
                // The E1-09 build spike is not in any scene (GameUiBuilder removes it).
                if (name == "BuildSpikeProbe.cs") continue;
                if (name != "AdService.cs") StringAssert.DoesNotContain("MobileAds.Initialize", code, name);
                if (name != "AuthService.cs") StringAssert.DoesNotContain("SignInAnonymouslyAsync", code, name);
            }
        }

        [Test]
        public void Manifest_AnalyticsIsOffUntilTheGameSwitchesItOn()
        {
            string manifest = Regex.Replace(File.ReadAllText(ManifestPath), "<!--.*?-->", "", RegexOptions.Singleline);
            string application = Regex.Match(manifest, "<application.*</application>", RegexOptions.Singleline).Value;
            application = Regex.Replace(application, "<activity.*?</activity>", "", RegexOptions.Singleline);
            foreach (string name in new[]
                     {
                         "firebase_analytics_collection_enabled", "google_analytics_adid_collection_enabled",
                         "google_analytics_default_allow_ad_personalization_signals"
                     })
                StringAssert.IsMatch("<meta-data\\s+android:name=\"" + name + "\"\\s+android:value=\"false\"\\s*/>", application, name);
        }

        // ---- Ads without consent ----

        [Test]
        public void AdSlot_WithoutConsent_CostsNothingAndSaysWhy()
        {
            var data = new SaveDataV2();
            var policy = new AdSlotPolicy(new BalanceValues(), data, new Clock());
            int left = policy.Remaining(AdSlot.Gem);

            Assert.AreEqual(FailReason.AdConsentNeeded, policy.Complete(AdSlot.Gem, AdOutcome.NoConsent).Reason);
            Assert.AreEqual(FailReason.AdPreparing, policy.Complete(AdSlot.Gem, AdOutcome.Preparing).Reason);
            Assert.AreEqual(left, policy.Remaining(AdSlot.Gem));
            Assert.AreEqual(0d, (double)data.gem);
        }

        // ---- What the screen says ----

        [Test]
        public void Terms_EveryItemHasItsTexts_AndSaysWhetherItIsRequired()
        {
            Dictionary<string, string> table = Table();
            foreach (ConsentItem item in Items)
            {
                string title = table[ConsentTerms.TitleKey(item)];
                // "[required]" / "[optional]" in Korean.
                StringAssert.StartsWith(ConsentForm.IsRequired(item) ? "[\uD544\uC218]" : "[\uC120\uD0DD]", title);
                IReadOnlyList<ConsentFact> facts = ConsentTerms.FactsOf(item);
                Assert.AreEqual(item == ConsentItem.Age ? 0 : 5, facts.Count, item.ToString());
                foreach (ConsentFact fact in facts)
                {
                    Assert.IsTrue(table.ContainsKey(fact.LabelKey), fact.LabelKey);
                    Assert.IsTrue(table.TryGetValue(fact.TextKey, out string text) && text.Length > 0, fact.TextKey);
                }

                // The law asks for the recipient and the period to stand out from the rest.
                CollectionAssert.AreEqual(facts.Where(f => f.StandsOut).Select(f => f.LabelKey),
                    facts.Count == 0 ? new string[0] : new[] { "consent.fact.recipient", "consent.fact.period" });
            }

            foreach (string key in new[]
                     {
                         "consent.title", "consent.all", "consent.policy", "consent.intro.first", "consent.intro.again", "consent.intro.settings",
                         "consent.intro.ads", "consent.agree.first", "consent.agree.settings", "consent.agree.ads", "consent.leave.first",
                         "consent.leave.close", "account.consent"
                     })
                Assert.IsTrue(table.ContainsKey(key), key);
        }

        /// <summary>The public policy describes the same items in the same words, and names the version of the terms.</summary>
        [Test]
        public void PrivacyPolicy_SaysWhatTheScreenSays()
        {
            string html = File.ReadAllText(ConsentTerms.PolicyPath);
            Assert.IsTrue(html.Contains("data-consent-terms=\"" + ConsentService.TermsVersion + "\""), "the policy describes other terms");
            string page = Plain(html);
            Dictionary<string, string> table = Table();
            foreach (ConsentItem item in Items)
            {
                Assert.IsTrue(page.Contains(Plain(table[ConsentTerms.TitleKey(item)])), ConsentTerms.TitleKey(item) + " is not in the policy");
                foreach (ConsentFact fact in ConsentTerms.FactsOf(item))
                    Assert.IsTrue(page.Contains(Plain(table[fact.TextKey])), fact.TextKey + " is not in the policy");
            }
        }

        /// <summary>
        /// Players agreed to these exact texts. When an item, purpose, recipient or period changes, raise
        /// ConsentService.TermsVersion (everyone is asked again) and put the new pair here; for a typo, only the new hash.
        /// </summary>
        [Test]
        public void Terms_ChangeOnlyTogetherWithTheirVersion()
        {
            Dictionary<string, string> table = Table();
            var all = new StringBuilder();
            foreach (ConsentItem item in Items)
            {
                all.Append(table[ConsentTerms.TitleKey(item)]).Append('\n');
                foreach (ConsentFact fact in ConsentTerms.FactsOf(item)) all.Append(table[fact.TextKey]).Append('\n');
            }

            string hash;
            using (SHA256 sha = SHA256.Create())
                hash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(all.ToString())).Take(8).Select(b => b.ToString("x2")));
            Assert.AreEqual("1:34a3255f95a3f6ea", ConsentService.TermsVersion + ":" + hash);
        }

        [Test]
        public void BuildConfig_PolicyAddress_IsEmptyOrHttps()
        {
            Match m = Regex.Match(File.ReadAllText("Assets/SoloHero/Data/Config/BuildConfig.asset"), @"^  privacyPolicyUrl: ?(.*?)\r?$", RegexOptions.Multiline);
            Assert.IsTrue(m.Success, "BuildConfig.asset has no privacyPolicyUrl");
            string url = m.Groups[1].Value.Trim('\'', '"');
            Assert.IsTrue(url.Length == 0 || url.StartsWith("https://", StringComparison.Ordinal), url);
        }

        // ---- Helpers ----

        private static readonly ConsentItem[] Items = { ConsentItem.Age, ConsentItem.Game, ConsentItem.Analytics, ConsentItem.Ads };

        private static Dictionary<string, string> Table() => Strings.ParseTsv(File.ReadAllText(TablePath));

        private static string Plain(string html) =>
            Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")), @"\s+", " ").Trim();

        private static ConsentForm Ticked(bool age, bool game, bool analytics, bool ads)
        {
            ConsentForm form = ConsentForm.FirstRun();
            if (age) form.Toggle(ConsentItem.Age);
            if (game) form.Toggle(ConsentItem.Game);
            if (analytics) form.Toggle(ConsentItem.Analytics);
            if (ads) form.Toggle(ConsentItem.Ads);
            return form;
        }

        private static ConsentService Agreed(bool analytics, bool ads)
        {
            var consent = new ConsentService(new Store(), new Clock());
            Assert.IsTrue(consent.Agree(Ticked(true, true, analytics, ads)).Ok);
            return consent;
        }

        private static string Pass(ConsentService consent, IConsentPrompt prompt) =>
            Task.Run(async () => await (await ConsentGate.PassAsync(consent, prompt, new Online())).SignInAsync()).GetAwaiter().GetResult();

        private sealed class Online : IAuthGateway
        {
            public Task<string> SignInAsync() => Task.FromResult("online");
        }

        private sealed class Prompt : IConsentPrompt
        {
            public int Asked;
            public Action<ConsentService> Answer;

            public Task AskAsync(ConsentService consent)
            {
                Asked++;
                Answer?.Invoke(consent);
                return Task.CompletedTask;
            }

            public void AskAds(Action<bool> onDone) => onDone(false);
        }

        private sealed class Store : IConsentStore
        {
            public string Text;

            public string Load() => Text;

            public void Save(string text) => Text = text;
        }

        private sealed class Clock : IClock
        {
            public long UtcNowSeconds => Now;

            public DateTime LocalNow => DateTimeOffset.FromUnixTimeSeconds(Now).UtcDateTime;
        }
    }
}
