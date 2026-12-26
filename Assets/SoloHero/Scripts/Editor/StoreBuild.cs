using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace SoloHero.Editor
{
    /// <summary>D-189: the store a build is made for.</summary>
    public enum StoreTarget
    {
        /// <summary>The default: sells through ONE store's purchase SDK (D-187).</summary>
        OneStore = 0,

        /// <summary>
        /// The same game under the same package name with nothing to buy: no purchase SDK, no paid rows in the shop.
        /// AdMob limits the ads of an app it cannot find in a store it knows, and it does not know ONE store.
        /// </summary>
        GooglePlay = 1
    }

    /// <summary>
    /// D-189: what sets the two stores' builds apart. The code differs by one define; ONE store's SDK is taken out of the
    /// Gradle project Unity generated, so the templates in Assets/Plugins/Android stay one set (EDM4U rewrites them).
    /// </summary>
    public static class StoreBuild
    {
        /// <summary>Leaves out the purchase gateway and, through its define constraint, the OneStoreCorp.Plugins assembly.</summary>
        public const string GooglePlayDefine = "SOLOHERO_GOOGLE_PLAY";

        private const string OneStoreMaven = "com.onestorecorp.";
        private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
        private const string GeneratedProjects = "Library/Bee/Android/Prj";
        private const string GradleFile = "build.gradle";
        private const string ManifestFile = "src/main/AndroidManifest.xml";

        /// <summary>The store of the build that is running. A build started from Unity's own window is a ONE store build.</summary>
        public static StoreTarget Target { get; internal set; } = StoreTarget.OneStore;

        public static string OutputPath(StoreTarget store) =>
            store == StoreTarget.GooglePlay ? "Builds/game-googleplay.aab" : "Builds/game.aab";

        public static string[] ExtraDefines(StoreTarget store) =>
            store == StoreTarget.GooglePlay ? new[] { GooglePlayDefine } : new string[0];

        /// <summary>SOLOHERO_STORE: "onestore" (also when empty) or "googleplay"; false for anything else.</summary>
        public static bool TryParse(string name, out StoreTarget store)
        {
            store = string.Equals(name, "googleplay", StringComparison.OrdinalIgnoreCase) ? StoreTarget.GooglePlay : StoreTarget.OneStore;
            return string.IsNullOrEmpty(name) || store == StoreTarget.GooglePlay
                   || string.Equals(name, "onestore", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Before a ONE store build: Unity reuses the Gradle project of the build before it, and a Google Play build left
        /// that one without the SDK. Unity writes a generated file again when it is gone.
        /// </summary>
        internal static void DropGooglePlayProject()
        {
            if (!Directory.Exists(GeneratedProjects)) return;
            foreach (string project in Directory.GetDirectories(GeneratedProjects))
            {
                string library = Path.Combine(project, "Gradle", "unityLibrary");
                string gradle = Path.Combine(library, GradleFile);
                if (!File.Exists(gradle) || File.ReadAllText(gradle).Contains(OneStoreMaven)) continue;
                File.Delete(gradle);
                File.Delete(Path.Combine(library, ManifestFile));
                Debug.Log("[Build] dropped the Gradle files of the last Google Play build: " + library);
            }
        }

        /// <summary>Takes ONE store's SDK out of the generated unityLibrary project: its dependency and its queries.</summary>
        internal static void RemoveOneStore(string library)
        {
            var utf8 = new UTF8Encoding(false);
            string gradle = Path.Combine(library, GradleFile);
            File.WriteAllText(gradle, WithoutOneStoreDependency(File.ReadAllText(gradle)), utf8);
            string manifest = Path.Combine(library, ManifestFile);
            File.WriteAllText(manifest, WithoutOneStoreQueries(File.ReadAllText(manifest)), utf8);
            Debug.Log("[Build] Google Play: ONE store SDK left out of " + library);
        }

        private static string WithoutOneStoreDependency(string gradle) =>
            string.Join("\n", gradle.Replace("\r\n", "\n").Split('\n').Where(line => !line.Contains(OneStoreMaven)));

        private static string WithoutOneStoreQueries(string manifest)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(manifest);
            foreach (XmlElement queries in Elements(doc, "queries"))
            {
                foreach (XmlElement intent in Elements(queries, "intent"))
                {
                    bool oneStore = Elements(intent, "action").Any(a => a.GetAttribute("name", AndroidNamespace).StartsWith("com.onestore.", StringComparison.Ordinal))
                                    || Elements(intent, "data").Any(d => d.GetAttribute("scheme", AndroidNamespace) == "onestore");
                    if (oneStore) queries.RemoveChild(intent);
                }

                if (!queries.ChildNodes.OfType<XmlElement>().Any()) queries.ParentNode.RemoveChild(queries);
            }

            return doc.OuterXml;
        }

        /// <summary>A copy of the list: the loops above take elements out of the document while they run.</summary>
        private static List<XmlElement> Elements(XmlNode parent, string name) =>
            parent.SelectNodes(".//" + name).OfType<XmlElement>().ToList();
    }

    /// <summary>Runs on the Gradle project of every Android build, after Unity generated it and before Gradle reads it.</summary>
    internal sealed class StoreGradleProject : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (StoreBuild.Target == StoreTarget.GooglePlay) StoreBuild.RemoveOneStore(path);
        }
    }
}
