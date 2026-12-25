using System;
using System.Collections.Generic;

namespace SoloHero.Core.Privacy
{
    /// <summary>D-188: one line of an item on the consent screen: a label and what it says, both Strings keys.</summary>
    public readonly struct ConsentFact
    {
        public readonly string LabelKey;
        public readonly string TextKey;

        /// <summary>
        /// Who receives the data and how long it is kept: the law asks for these to stand out from the rest (Personal
        /// Information Protection Act art. 22(2), enforcement decree art. 17(3)).
        /// </summary>
        public readonly bool StandsOut;

        public ConsentFact(string labelKey, string textKey, bool standsOut)
        {
            LabelKey = labelKey;
            TextKey = textKey;
            StandsOut = standsOut;
        }
    }

    /// <summary>
    /// D-188: what the consent screen says about each item - purpose, items, recipient, period and what refusing means
    /// (Personal Information Protection Act art. 15(2) and 17(2)). The scene builder draws it, and a test holds the public
    /// privacy policy to the same words.
    /// </summary>
    public static class ConsentTerms
    {
        public const string PolicyPath = "_bmad-output/implementation-artifacts/store/privacy-policy.html";

        private static readonly string[] Names = { "age", "game", "analytics", "ads" };
        private static readonly string[] FactNames = { "purpose", "items", "recipient", "period", "refuse" };

        public static string TitleKey(ConsentItem item) => "consent." + Names[(int)item] + ".title";

        /// <summary>The lines under the item's title; the age item is its title alone.</summary>
        public static IReadOnlyList<ConsentFact> FactsOf(ConsentItem item)
        {
            if (item == ConsentItem.Age) return Array.Empty<ConsentFact>();
            var facts = new ConsentFact[FactNames.Length];
            for (int i = 0; i < facts.Length; i++)
            {
                string name = FactNames[i];
                facts[i] = new ConsentFact("consent.fact." + name, "consent." + Names[(int)item] + "." + name,
                    name == "recipient" || name == "period");
            }

            return facts;
        }
    }
}
