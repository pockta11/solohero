using SoloHero.Game.Boot;
using SoloHero.Game.Combat;
using SoloHero.Game.Config;
using SoloHero.Game.Infrastructure;
using SoloHero.Game.Pooling;
using SoloHero.Game.UI;
using SoloHero.Core.Privacy;
using SoloHero.Core.Progression;
using SoloHero.Core.Talents;
using SoloHero.Game.UI.Common;
using SoloHero.Game.UI.Panels;
using SoloHero.Game.View;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoloHero.Editor
{
    /// <summary>
    /// Tools > Setup > Build Growth UI. Rebuilds the "GrowthUI" branch under the BattleHud canvas in Game.unity:
    /// bottom tab bar, Character / Equipment / Gacha / Skill / Talent panels, HUD, rails, popups and toast. Safe to
    /// run again (it replaces the branch). Fixed labels carry LocalizedText keys from the Strings table (E7-17).
    /// D-108: the smooth casual skin (UiSkin / Art/UI/Hd): cream panels and windows with brown lettering, candy
    /// buttons, a navy HUD and tab bar with outlined white lettering, grade slots, popup ribbons and close buttons.
    /// Batch: Unity.exe -batchmode -quit -projectPath . -executeMethod SoloHero.Editor.GameUiBuilder.BuildBatch
    /// </summary>
    public static class GameUiBuilder
    {
        private const string ScenePath = "Assets/SoloHero/Scenes/Game.unity";
        private const string RootName = "GrowthUI";
        private const string DamageLayerName = "DamageTextLayer";
        private const string RevealName = "GachaReveal";
        private const string SettingsButtonName = "SettingsButton";
        private const string SettingsPopupName = "SettingsPopup";
        private const string DailyName = "DailyPopup";
        private const string DungeonName = "DungeonPopup";
        private const string PetName = "PetPopup";
        private const string AchievementName = "AchievementPopup";
        private const string TowerName = "TowerPopup";
        private const string RaidName = "RaidPopup";
        private const string ShopName = "ShopPopup";
        private const string EventName = "EventPopup";
        private const string PassName = "PassPopup";
        private const string CollectionName = "CollectionPopup";
        private const string JobName = "JobPopup";
        private const string SettingsWindowName = "SettingsWindow";
        private const string AccountPopupName = "AccountPopup";
        private const string QuitPopupName = "QuitConfirm";
        private const string SafeAreaName = "SafeArea";
        private const string StageSelectName = "StageSelect";
        private const string BossIntroName = "BossIntro";
        private const string FlashName = "ScreenFlash";
        private const string CutInName = "SkillCutIn";
        private const string JobPreviewName = "JobPreview";
        private const string JobFxName = "JobAdvanceFx";
        private const string RewardFxName = "RewardFx";
        private const string SkillBarName = "SkillBar";
        private const string SkillAutoName = "SkillAuto";
        private const string BasicSkillName = "BasicSkill";
        private const string UltimateSkillName = "UltimateSkill";
        private const string SkillIconsPath = "Assets/SoloHero/Data/Art/SkillIcons.asset";
        private const string GradeFramesPath = "Assets/SoloHero/Data/Art/GradeFrames.asset";
        private const string HeroArtPath = "Assets/SoloHero/Data/Art/Hero_Knight.asset";
        private const string EquipmentIconsPath = "Assets/SoloHero/Data/Art/EquipmentIcons.asset";
        private const int BurstParticles = 24;

        // Layout in canvas units (1080 wide reference; the height is 1920 on 16:9 and up to 2400 on 20:9).
        // The growth panel spans PanelTop - TabTop of the height: 634 units on 16:9, so fixed bands must fit that.
        private const float TabTop = 0.07f;
        private const float PanelTop = 0.40f;
        /// <summary>Content inset inside the cream panel (its rim is 10 units).</summary>
        private const float PanelPad = 26f;
        /// <summary>D-106 / D-108 top bar height in canvas units.</summary>
        private const float TopBarHeight = 132f;
        private const float RailTop = TopBarHeight + 18f;
        private const float RailInset = 14f;
        private const float RailItem = 108f;
        private const float RailStep = 168f;
        private const float RailMenuButton = 104f;
        private const float RailMenuStep = 120f;
        private const float SkillSlot = 100f;
        private const float SkillSlotStep = 112f;
        private const float SkillGridCell = 132f;
        private const float SkillGridIcon = 104f;
        private const int SkillGridColumns = 5;
        private const float SkillDetailHeight = 172f;
        private const float TalentCell = 64f;
        private const float TalentDetailHeight = 134f;

        private static readonly string[] TabIcons = { "crown", "helm", "portal", "book", "burst" };
        private static readonly string[] TabKeys = { "tab.hero", "tab.gear", "tab.summon", "tab.skill", "tab.talent" };
        // D-142: six gold lanes (index = UpgradeLane); CharacterPanelPresenter.LaneKeys names them the same way.
        private static readonly string[] LaneIcons = { "heart", "atk", "def", "spd", "crit", "burst" };
        private static readonly string[] LaneKeys = CharacterPanelPresenter.LaneKeys;
        private static readonly Tone[] LaneTones = { Tone.Red, Tone.Orange, Tone.Blue, Tone.Gold, Tone.Purple, Tone.Green };
        private static readonly string[] StatKeys = { "stat.hp", "stat.atk", "stat.def", "stat.atkspd", "stat.crit", "stat.critdmg" };
        private static readonly string[] StatIcons = { "heart", "atk", "def", "spd", "crit", "burst" };
        private static readonly string[] SettingKeys = { "settings.bgm", "settings.sfx", "settings.low_effect", "settings.fps30", "settings.notify" };
        private const string StringsPath = "Assets/SoloHero/Data/Strings/strings_ko.txt";
        private const string CreditsPath = "Assets/SoloHero/Data/Strings/credits_ko.txt";

        private static readonly Color DimColor = new Color(0.06f, 0.04f, 0.12f, 0.74f);

        private static Font _font;
        private static GradeFrameSet _gradeFrames;

        [MenuItem("Tools/Setup/Build Growth UI")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UiSkin.Reload();
            BuildInScene();
        }

        public static void BuildBatch()
        {
            UiSkin.Reload();
            BuildInScene();
            BuildBootScene();
        }

        private const string BootScenePath = "Assets/SoloHero/Scenes/Boot.unity";
        private const string BuildConfigPath = "Assets/SoloHero/Data/Config/BuildConfig.asset";

        [MenuItem("Tools/Setup/Build Boot Ads")]
        public static void BuildBootMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UiSkin.Reload();
            BuildBootScene();
        }

        /// <summary>
        /// Boot scene: BuildConfig asset, AdService + MainThreadDispatcher on the Boot object, and the offline reward
        /// popup (E6-09): a dimmed full-screen "Panel" holding a window box with the title ribbon, coin and amount,
        /// the time against the cap, and claim / ad x2 buttons. The popup finds its gold text as the first non-button
        /// text under it, so "Amount" stays the first text in the box. Safe to run again.
        /// </summary>
        private static void BuildBootScene()
        {
            BuildConfig config = AssetDatabase.LoadAssetAtPath<BuildConfig>(BuildConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BuildConfig>();
                AssetDatabase.CreateAsset(config, BuildConfigPath);
                AssetDatabase.SaveAssets();
            }

            var scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            _font = LoadFont();
            foreach (CanvasScaler scaler in Object.FindObjectsOfType<CanvasScaler>(true)) MatchWidth(scaler.gameObject);
            BootSequence boot = Object.FindObjectOfType<BootSequence>();
            if (boot == null)
            {
                Debug.LogError("[UI] BootSequence not found in " + BootScenePath);
                return;
            }

            // The E1-09 build spike probe initialises Firebase and AdMob on its own; running it next to the real
            // boot makes auth fail ("CheckDependencies is running") and forces local mode. Remove it.
            BuildSpikeProbe probe = Object.FindObjectOfType<BuildSpikeProbe>(true);
            if (probe != null) Object.DestroyImmediate(probe.gameObject);

            if (boot.GetComponent<MainThreadDispatcher>() == null) boot.gameObject.AddComponent<MainThreadDispatcher>();
            AdService ads = boot.GetComponent<AdService>();
            if (ads == null) ads = boot.gameObject.AddComponent<AdService>();
            var adsSo = new SerializedObject(ads);
            adsSo.FindProperty("_build").objectReferenceValue = config;
            adsSo.ApplyModifiedPropertiesWithoutUndo();

            var bootSo = new SerializedObject(boot);
            bootSo.FindProperty("_strings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(StringsPath);
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            LoadFailBanner banner = Object.FindObjectOfType<LoadFailBanner>(true);
            if (banner != null)
            {
                Text bannerText = banner.GetComponentInChildren<Text>(true);
                if (bannerText != null) bannerText.text = "";
            }

            OfflineRewardPopup popup = Object.FindObjectOfType<OfflineRewardPopup>(true);
            Transform panel = popup != null ? popup.transform.Find("Panel") : null;
            if (panel != null) BuildOfflinePopup(popup, (RectTransform)panel);
            else Debug.LogWarning("[UI] OfflineRewardPopup/Panel not found; offline popup skipped");
            BuildLoadingScreen(boot);
            BuildConsentScreen(boot, config);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UI] Boot scene set up in " + BootScenePath);
        }

        private const string LoadingName = "LoadingScreen";
        private const string LoadingBackdropPath = "Assets/SoloHero/Art/UI/Hd/Screens/hd_loading_bg.png";
        private const string PetSlimePath = "Assets/SoloHero/Data/Art/Pet_Slime.asset";

        /// <summary>
        /// D-108 loading screen (Boot scene, its own overlay canvas at order 60: over the battle HUD at 40, under the offline
        /// popup at 80 and the load-fail banner at 100): the meadow backdrop bottom-aligned (taller screens show more
        /// sky), the title logo, the knight and the slime idling on the grass, and a bar with a status line and a tip.
        /// </summary>
        private static void BuildLoadingScreen(BootSequence boot)
        {
            GameObject old = GameObject.Find(LoadingName);
            if (old != null) Object.DestroyImmediate(old);
            var go = new GameObject(LoadingName, typeof(RectTransform));
            go.layer = 5;
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            go.AddComponent<CanvasScaler>();
            MatchWidth(go);
            go.AddComponent<GraphicRaycaster>();
            CanvasGroup group = go.AddComponent<CanvasGroup>();
            LoadingScreen screen = go.AddComponent<LoadingScreen>();
            var root = (RectTransform)go.transform;

            RectTransform backdrop = Rect("Backdrop", root, 0f, 0f, 1f, 1f);
            backdrop.pivot = new Vector2(0.5f, 0f);
            Image back = backdrop.gameObject.AddComponent<Image>();
            back.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LoadingBackdropPath);
            back.color = Color.white;
            AspectRatioFitter fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 270f / 600f;

            // The grass starts 170 / 600 of the backdrop height above the bottom: 680 units on the 1080-wide layout.
            CharacterArt heroArt = AssetDatabase.LoadAssetAtPath<CharacterArt>(HeroArtPath);
            RectTransform hero = Box("Hero", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(60f, 640f), new Vector2(96f, 96f));
            Plain(hero, heroArt != null && heroArt.idle.Length > 0 ? heroArt.idle[0] : null).preserveAspect = false;
            UiFlipbook heroBook = hero.gameObject.AddComponent<UiFlipbook>();
            var heroSo = new SerializedObject(heroBook);
            heroSo.FindProperty("_art").objectReferenceValue = heroArt;
            heroSo.FindProperty("_scale").floatValue = 6f;
            heroSo.ApplyModifiedPropertiesWithoutUndo();
            PixelOutline(hero.GetComponent<Image>(), 6f);
            CharacterArt slimeArt = AssetDatabase.LoadAssetAtPath<CharacterArt>(PetSlimePath);
            RectTransform pet = Box("Pet", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 650f), new Vector2(48f, 48f));
            Plain(pet, slimeArt != null && slimeArt.idle.Length > 0 ? slimeArt.idle[0] : null).preserveAspect = false;
            UiFlipbook petBook = pet.gameObject.AddComponent<UiFlipbook>();
            var petSo = new SerializedObject(petBook);
            petSo.FindProperty("_art").objectReferenceValue = slimeArt;
            petSo.FindProperty("_scale").floatValue = 5f;
            petSo.ApplyModifiedPropertiesWithoutUndo();
            PixelOutline(pet.GetComponent<Image>(), 5f);

            RectTransform logo = Box("Logo", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -430f), new Vector2(805f, 268f));
            Plain(logo, UiSkin.Hd("hd_logo"));
            UiPulse bob = logo.gameObject.AddComponent<UiPulse>();
            var bobSo = new SerializedObject(bob);
            bobSo.FindProperty("_scale").floatValue = 1.025f;
            bobSo.FindProperty("_speed").floatValue = 2.2f;
            bobSo.ApplyModifiedPropertiesWithoutUndo();

            Text status = AddText(Box("Status", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(940f, 56f)), 36, TextAnchor.MiddleCenter);
            RectTransform well = Box("Bar", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 228f), new Vector2(780f, 40f));
            RectTransform fill = Gauge(well, UiSkin.FillGold);
            fill.anchorMax = new Vector2(0.04f, 1f);
            Text tip = AddText(Box("Tip", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1000f, 48f)), 28, TextAnchor.MiddleCenter);
            tip.color = UiPalette.HudMuted;
            tip.horizontalOverflow = HorizontalWrapMode.Overflow;

            var so = new SerializedObject(screen);
            so.FindProperty("_group").objectReferenceValue = group;
            so.FindProperty("_fill").objectReferenceValue = fill;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_tip").objectReferenceValue = tip;
            SetArray(so, "_tipKeys", new[] { "loading.tip.0", "loading.tip.1", "loading.tip.2", "loading.tip.3", "loading.tip.4", "loading.tip.5", "loading.tip.6" });
            so.ApplyModifiedPropertiesWithoutUndo();

            var bootSo = new SerializedObject(boot);
            bootSo.FindProperty("_loading").objectReferenceValue = screen;
            bootSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private const string ConsentName = "ConsentScreen";
        private const string BootEventsName = "BootEvents";

        /// <summary>
        /// D-188 consent screen (Boot scene, its own overlay canvas at order 90: over the loading screen at 60 and the
        /// offline popup at 80, because ad buttons and the settings open it during the game too). A window with an
        /// introduction, a scrolling list with one card per item (<see cref="ConsentTerms"/>), the "agree to all" row and
        /// two buttons. ConsentScreen fits the window's height to its text and the screen.
        /// </summary>
        private static void BuildConsentScreen(BootSequence boot, BuildConfig config)
        {
            foreach (string stale in new[] { ConsentName, BootEventsName })
            {
                GameObject old = GameObject.Find(stale);
                if (old != null) Object.DestroyImmediate(old);
            }

            // Nothing in the boot scene took taps before. The game scene brings its own event system; this one goes away
            // with the boot scene.
            new GameObject(BootEventsName, typeof(EventSystem), typeof(StandaloneInputModule));

            var go = new GameObject(ConsentName, typeof(RectTransform));
            go.layer = 5;
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            go.AddComponent<CanvasScaler>();
            MatchWidth(go);
            go.AddComponent<GraphicRaycaster>();
            ConsentScreen screen = go.AddComponent<ConsentScreen>();

            RectTransform popup = Rect("Popup", go.transform, 0f, 0f, 1f, 1f);
            popup.gameObject.AddComponent<Image>().color = DimColor;
            RectTransform safe = Rect("Safe", popup, 0f, 0f, 1f, 1f);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            // 30 units below the middle: the ribbon needs 90 over the window, and 30 are kept free under it.
            RectTransform box = Box("Box", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(1000f, 1700f));
            UiSkin.Sliced(box.gameObject.AddComponent<Image>(), UiSkin.Window);
            box.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.AddComponent<PopupIntro>();
            Ribbon(box, "consent.title", 640f);
            Text intro = InkText(TopBand("Intro", box, 78f, 92f, 44f, 44f), 29, TextAnchor.MiddleCenter, UiPalette.Ink);
            intro.verticalOverflow = VerticalWrapMode.Overflow;

            // The list: everything about each item is on the screen without a further tap.
            RectTransform viewport = Inset("Viewport", box, 34f, 298f, 34f, 184f);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = Rect("Content", viewport, 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            Column(content, new RectOffset(0, 18, 0, 4), 12f);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cards = new GameObject[ConsentForm.ItemCount];
            var checkBoxes = new Image[ConsentForm.ItemCount];
            var checkMarks = new GameObject[ConsentForm.ItemCount];
            for (int i = 0; i < ConsentForm.ItemCount; i++)
                cards[i] = ConsentCard(content, (ConsentItem)i, screen, out checkBoxes[i], out checkMarks[i]);
            Button policy = MakeButton("Policy", content, 0f, 1f, 1f, 1f, "", 30, out Text policyLabel, Tone.Blue);
            FixedHeight(policy.gameObject, 84f);
            Localize(policyLabel, "consent.policy");
            UnityEventTools.AddPersistentListener(policy.onClick, screen.OpenPolicy);

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RectTransform track = Rect("Scrollbar", viewport, 1f, 0f, 1f, 1f);
            track.offsetMin = new Vector2(-10f, 6f);
            track.offsetMax = new Vector2(0f, -6f);
            UiSkin.Sliced(track.gameObject.AddComponent<Image>(), UiSkin.GaugeLight);
            RectTransform thumb = Rect("Thumb", track, 0f, 0f, 1f, 1f);
            Image thumbImage = thumb.gameObject.AddComponent<Image>();
            UiSkin.Sliced(thumbImage, UiSkin.FillGold);
            Scrollbar bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb;
            bar.targetGraphic = thumbImage;
            bar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            RectTransform all = BottomBand("All", box, 178f, 106f, 40f, 40f);
            UiSkin.Sliced(all.gameObject.AddComponent<Image>(), UiSkin.CardLilac);
            Button allButton = all.gameObject.AddComponent<Button>();
            allButton.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(allButton.onClick, screen.ToggleAll);
            CheckBox(all, 22f, out Image allBox, out GameObject allMark);
            Text allLabel = InkText(Inset("Label", all, 108f, 0f, 20f, 0f), 36, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            allLabel.verticalOverflow = VerticalWrapMode.Overflow;
            Localize(allLabel, "consent.all");

            Button leave = MakeButton("Leave", box, 0f, 0f, 0.4f, 0f, "", 30, out Text leaveLabel, Tone.Gray);
            var leaveRect = (RectTransform)leave.transform;
            leaveRect.offsetMin = new Vector2(40f, 44f);
            leaveRect.offsetMax = new Vector2(-8f, 164f);
            UnityEventTools.AddPersistentListener(leave.onClick, screen.Leave);
            Button agree = MakeButton("Agree", box, 0.4f, 0f, 1f, 0f, "", 42, out Text agreeLabel, Tone.Green);
            var agreeRect = (RectTransform)agree.transform;
            agreeRect.offsetMin = new Vector2(8f, 44f);
            agreeRect.offsetMax = new Vector2(-40f, 164f);
            UnityEventTools.AddPersistentListener(agree.onClick, screen.Agree);

            var so = new SerializedObject(screen);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_box").objectReferenceValue = box;
            so.FindProperty("_viewport").objectReferenceValue = viewport;
            so.FindProperty("_content").objectReferenceValue = content;
            so.FindProperty("_intro").objectReferenceValue = intro;
            SetArray(so, "_cards", cards);
            SetArray(so, "_checkBoxes", checkBoxes);
            SetArray(so, "_checkMarks", checkMarks);
            so.FindProperty("_onSprite").objectReferenceValue = UiSkin.PlateSprite(Tone.Green);
            so.FindProperty("_offSprite").objectReferenceValue = UiSkin.Inset;
            so.FindProperty("_lockedSprite").objectReferenceValue = UiSkin.PlateSprite(Tone.Gray);
            so.FindProperty("_allRow").objectReferenceValue = all.gameObject;
            so.FindProperty("_allBox").objectReferenceValue = allBox;
            so.FindProperty("_allMark").objectReferenceValue = allMark;
            so.FindProperty("_agreeButton").objectReferenceValue = agree;
            so.FindProperty("_agreeLabel").objectReferenceValue = agreeLabel;
            so.FindProperty("_leaveLabel").objectReferenceValue = leaveLabel;
            so.FindProperty("_policyButton").objectReferenceValue = policy.gameObject;
            so.FindProperty("_build").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);

            var bootSo = new SerializedObject(boot);
            bootSo.FindProperty("_consentScreen").objectReferenceValue = screen;
            bootSo.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// One item: a header that toggles its check box, then a line per fact. The recipient and the period are larger and
        /// blue, as the law asks for them to stand out (bold would clog this rounded font).
        /// </summary>
        private static GameObject ConsentCard(RectTransform content, ConsentItem item, ConsentScreen screen, out Image checkBox, out GameObject checkMark)
        {
            RectTransform card = Rect("Card" + item, content, 0f, 1f, 1f, 1f);
            UiSkin.Sliced(card.gameObject.AddComponent<Image>(), UiSkin.Card);
            Column(card, new RectOffset(20, 20, 14, 18), 6f);

            RectTransform head = Rect("Head", card, 0f, 1f, 1f, 1f);
            FixedHeight(head.gameObject, 76f);
            head.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Button toggle = head.gameObject.AddComponent<Button>();
            toggle.transition = Selectable.Transition.None;
            UnityEventTools.AddIntPersistentListener(toggle.onClick, screen.Toggle, (int)item);
            CheckBox(head, 0f, out checkBox, out checkMark);
            Text title = InkText(Inset("Title", head, 84f, 0f, 0f, 0f), 35, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            title.verticalOverflow = VerticalWrapMode.Overflow;
            Localize(title, ConsentTerms.TitleKey(item));

            foreach (ConsentFact fact in ConsentTerms.FactsOf(item))
            {
                RectTransform row = Rect("Row", card, 0f, 1f, 1f, 1f);
                HorizontalLayoutGroup line = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                line.spacing = 12f;
                line.childControlWidth = line.childControlHeight = true;
                line.childForceExpandWidth = line.childForceExpandHeight = false;
                int size = fact.StandsOut ? 32 : 28;
                Text label = InkText(Rect("Label", row, 0f, 1f, 0f, 1f), size, TextAnchor.UpperLeft, fact.StandsOut ? UiPalette.InkBlue : UiPalette.InkMuted);
                LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
                labelSize.minWidth = labelSize.preferredWidth = 140f;
                Localize(label, fact.LabelKey);
                Text value = InkText(Rect("Value", row, 0f, 1f, 0f, 1f), size, TextAnchor.UpperLeft, fact.StandsOut ? UiPalette.InkBlue : UiPalette.Ink);
                value.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                Localize(value, fact.TextKey);
            }

            return card.gameObject;
        }

        /// <summary>A 64 unit check box at the left edge; ConsentScreen swaps its sprite and shows the mark.</summary>
        private static void CheckBox(RectTransform parent, float left, out Image box, out GameObject mark)
        {
            RectTransform rect = Box("Check", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(left, 0f), new Vector2(64f, 64f));
            box = rect.gameObject.AddComponent<Image>();
            UiSkin.Sliced(box, UiSkin.Inset);
            box.raycastTarget = false;
            Image icon = FixedIcon(rect, "check", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 50f);
            icon.name = "Mark";
            mark = icon.gameObject;
            mark.SetActive(false);
        }

        /// <summary>Stacks the children top down at their own height.</summary>
        private static void Column(RectTransform rect, RectOffset padding, float spacing)
        {
            VerticalLayoutGroup column = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = padding;
            column.spacing = spacing;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
        }

        private static void FixedHeight(GameObject go, float height)
        {
            LayoutElement size = go.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
        }

        private static void BuildOfflinePopup(OfflineRewardPopup popup, RectTransform panel)
        {
            // The panel becomes the full-screen dim; the window is a fixed-size box in its middle.
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            Image dim = panel.GetComponent<Image>();
            if (dim == null) dim = panel.gameObject.AddComponent<Image>();
            dim.sprite = null;
            dim.type = Image.Type.Simple;
            dim.color = DimColor;

            Transform box = panel.Find("Box");
            if (box == null)
            {
                RectTransform made = Box("Box", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(920f, 660f));
                made.SetAsFirstSibling();
                box = made;
            }

            var boxRect = (RectTransform)box;
            Place(boxRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(920f, 660f));
            box.SetAsFirstSibling();
            Image window = box.GetComponent<Image>();
            if (window == null) window = box.gameObject.AddComponent<Image>();
            UiSkin.Sliced(window, UiSkin.Window);
            if (box.GetComponent<CanvasGroup>() == null) box.gameObject.AddComponent<CanvasGroup>();
            if (box.GetComponent<PopupIntro>() == null) box.gameObject.AddComponent<PopupIntro>();

            foreach (string child in new[] { "Amount", "Claim", "ClaimDouble", "OfflineTime", "OfflineCap", "Coin", "Ribbon", "Icon" })
            {
                Transform t = panel.Find(child);
                if (t == null) continue;
                if (child == "Amount" || child == "Claim") t.SetParent(box, false);
                else Object.DestroyImmediate(t.gameObject);
            }

            foreach (string stale in new[] { "ClaimDouble", "OfflineTime", "OfflineCap", "Coin", "Ribbon" })
            {
                Transform t = box.Find(stale);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            var amount = (RectTransform)box.Find("Amount");
            Text amountText = amount != null ? amount.GetComponent<Text>() : null;
            if (amount != null)
            {
                amount.SetAsFirstSibling();
                amount.anchorMin = new Vector2(0f, 1f);
                amount.anchorMax = new Vector2(1f, 1f);
                amount.pivot = new Vector2(0.5f, 1f);
                amount.offsetMin = new Vector2(150f, -260f);
                amount.offsetMax = new Vector2(-60f, -120f);
            }

            if (amountText != null)
            {
                amountText.font = _font;
                amountText.fontSize = 84;
                amountText.alignment = TextAnchor.MiddleCenter;
                amountText.horizontalOverflow = HorizontalWrapMode.Overflow;
                amountText.verticalOverflow = VerticalWrapMode.Overflow;
                UiSkin.Ink(amountText, UiPalette.InkGold);
            }

            Image coin = FixedIcon(box, "coin", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(84f, -190f), 96f);
            coin.name = "Coin";
            Text timeText = AddText(TopBand("OfflineTime", box, 270f, 44f, 60f, 60f), 32, TextAnchor.MiddleCenter);
            UiSkin.Ink(timeText, UiPalette.Ink);
            RectTransform cap = TopBand("OfflineCap", box, 322f, 34f, 110f, 110f);
            RectTransform capFill = Gauge(cap, UiSkin.FillGold, UiSkin.GaugeLight);

            var claim = (RectTransform)box.Find("Claim");
            Button claimButton = claim != null ? claim.GetComponent<Button>() : null;
            if (claim != null)
            {
                claim.anchorMin = new Vector2(0f, 0f);
                claim.anchorMax = new Vector2(0.5f, 0f);
                claim.pivot = new Vector2(0.5f, 0f);
                claim.offsetMin = new Vector2(52f, 54f);
                claim.offsetMax = new Vector2(-12f, 166f);
            }

            if (claimButton != null)
            {
                UiSkin.Button(claimButton, Tone.Green);
                Text claimLabel = claimButton.GetComponentInChildren<Text>(true);
                if (claimLabel != null)
                {
                    claimLabel.font = _font;
                    claimLabel.fontSize = 44;
                    UiSkin.ButtonText(claimLabel, Tone.Green);
                    Localize(claimLabel, "offline.claim");
                }
            }

            Button doubleButton = MakeButton("ClaimDouble", box, 0.5f, 0f, 1f, 0f, "", 34, out Text doubleLabel, Tone.Gold);
            var doubleRect = (RectTransform)doubleButton.transform;
            doubleRect.pivot = new Vector2(0.5f, 0f);
            doubleRect.offsetMin = new Vector2(12f, 54f);
            doubleRect.offsetMax = new Vector2(-52f, 166f);
            IconButton(doubleButton, doubleLabel, "tv", 48f);
            Ribbon(box, "offline.title", 520f);

            UnityEventTools.AddPersistentListener(doubleButton.onClick, popup.ClaimDoubled);
            var popupSo = new SerializedObject(popup);
            popupSo.FindProperty("_doubleButton").objectReferenceValue = doubleButton;
            popupSo.FindProperty("_doubleLabel").objectReferenceValue = doubleLabel;
            popupSo.FindProperty("_timeText").objectReferenceValue = timeText;
            popupSo.FindProperty("_capFill").objectReferenceValue = capFill;
            popupSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildInScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject hud = GameObject.Find("BattleHud");
            if (hud == null)
            {
                Debug.LogError("[UI] BattleHud canvas not found in " + ScenePath);
                return;
            }

            _font = LoadFont();
            _gradeFrames = BuildGradeFrames();
            MatchWidth(hud);
            UnwrapSafeArea(hud.transform);
            Transform old = hud.transform.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (string name in new[] { DamageLayerName, RevealName, SettingsButtonName, SettingsPopupName, SettingsWindowName, AccountPopupName, QuitPopupName, StageSelectName, DailyName, DungeonName, PetName, AchievementName, TowerName, RaidName, ShopName, EventName, PassName, CollectionName, JobName, JobPreviewName, JobFxName, BossIntroName, FlashName, CutInName, RewardFxName })
            {
                Transform stale = hud.transform.Find(name);
                if (stale != null) Object.DestroyImmediate(stale.gameObject);
            }

            CombatSession session = Object.FindObjectOfType<CombatSession>();
            RectTransform root = Rect(RootName, hud.transform, 0f, 0f, 1f, 1f);
            root.SetAsFirstSibling();
            SubCanvas(root.gameObject, true);
            MoveChallengeButton(hud.transform);

            ToastQueue toast = BuildToast(root);
            // D-108: a panel is always open; a navy band under it fills the strip its rounded bottom leaves.
            RectTransform backdrop = Rect("PanelBackdrop", root, 0f, TabTop, 1f, TabTop);
            backdrop.offsetMax = new Vector2(0f, 60f);
            Image backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.sprite = UiSkin.White;
            backdropImage.color = new Color32(0x1C, 0x1E, 0x42, 0xFF);
            backdropImage.raycastTarget = false;
            RectTransform panelArea = Rect("Panels", root, 0f, TabTop, 1f, PanelTop);

            JobPresenter jobPopup = BuildJobPopup(hud.transform, session, toast);
            GameObject character = BuildCharacter(panelArea, session, toast, jobPopup);
            GameObject equipment = BuildEquipment(panelArea, session, toast);
            GameObject gacha = BuildGacha(panelArea, session, toast);
            GameObject skill = BuildSkill(panelArea, session, toast, jobPopup);
            GameObject talent = BuildTalentPanel(panelArea, session, toast);
            SettingsPresenter settings = BuildSettings(hud.transform, toast);

            BuildTabs(root, new[] { character, equipment, gacha, skill, talent });
            BattleHud hudView = Object.FindObjectOfType<BattleHud>();
            if (hudView != null)
            {
                var hudSo = new SerializedObject(hudView);
                hudSo.FindProperty("_panels").objectReferenceValue = root.GetComponent<PanelHost>();
                // D-178: a tapped locked slot says what opens it.
                hudSo.FindProperty("_toast").objectReferenceValue = toast;
                hudSo.ApplyModifiedPropertiesWithoutUndo();
            }
            BuildTutorial(root, session, toast, character, gacha.GetComponent<GachaPanelPresenter>());
            WireGuideQuest(hud.transform, root.GetComponent<PanelHost>(), gacha.GetComponent<GachaPanelPresenter>(), toast);
            BuildDamageText(hud.transform, session);
            GachaRevealView reveal = BuildGachaReveal(hud.transform, gacha.GetComponent<GachaPanelPresenter>());
            StageSelectPresenter stageSelect = BuildStageSelect(hud.transform, session);
            DailyPresenter daily = BuildDaily(hud.transform, session, toast);
            DungeonPresenter dungeon = BuildDungeon(hud.transform, session, toast);
            PetPresenter pet = BuildPet(hud.transform, session, toast, root.GetComponent<PanelHost>(), gacha.GetComponent<GachaPanelPresenter>());
            AchievementPresenter achievements = BuildAchievements(hud.transform, toast);
            TowerPresenter tower = BuildTower(hud.transform, session, toast);
            RaidPresenter raid = BuildRaid(hud.transform, session, toast);
            ShopPresenter shop = BuildShop(hud.transform, toast);
            EventPresenter events = BuildEvent(hud.transform, toast);
            PassPresenter pass = BuildPass(hud.transform, toast);
            CollectionPresenter collection = BuildCollection(hud.transform);
            BuildRails(root, toast, settings, stageSelect, daily, dungeon, pet, achievements, tower, raid, shop, events, pass, collection);
            // Built early (the character panel and the rails need them); lift them over the damage numbers like the
            // other popups. The quit confirm (BuildBackKey) stays the very last layer.
            jobPopup.transform.SetAsLastSibling();
            // D-179: the line preview opens over the job popup, so it follows it.
            Transform jobPreview = hud.transform.Find(JobPreviewName);
            if (jobPreview != null) jobPreview.SetAsLastSibling();
            settings.transform.SetAsLastSibling();
            Transform creditsLayer = hud.transform.Find(SettingsPopupName);
            if (creditsLayer != null) creditsLayer.SetAsLastSibling();
            Transform accountLayer = hud.transform.Find(AccountPopupName);
            if (accountLayer != null) accountLayer.SetAsLastSibling();
            BuildBackKey(hud.transform, reveal, settings, stageSelect, root.GetComponent<PanelHost>(), daily, dungeon, pet, achievements, tower, raid, shop, jobPopup, events, pass, collection);
            BuildBossIntro(hud.transform, session);
            ScreenFlash flash = BuildFlash(hud.transform);
            BuildSkillCutIn(hud.transform);
            // D-179: the job advancement ceremony, over every popup (a later sibling), under the reward layer and toasts.
            BuildJobAdvanceFx(hud.transform, flash);
            WrapSafeArea(hud.transform);
            // The boss banner sits right above the HUD controls and under numbers and popups.
            Transform bossIntro = hud.transform.Find(BossIntroName);
            if (bossIntro != null) bossIntro.SetSiblingIndex(1);
            // D-078 skill flash: over the battle and the HUD, under the damage numbers and popups.
            Transform damageLayer = hud.transform.Find(DamageLayerName);
            if (damageLayer != null) flash.transform.SetSiblingIndex(damageLayer.GetSiblingIndex());
            // D-146 cut-in band: over the damage numbers, under every popup.
            Transform cutIn = hud.transform.Find(CutInName);
            if (cutIn != null && damageLayer != null) cutIn.SetSiblingIndex(damageLayer.GetSiblingIndex() + 1);
            WireJuice(hud, toast, flash);
            BuildRewardFx(hud, root, flash);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UI] Growth UI rebuilt in " + ScenePath);
        }

        /// <summary>
        /// D-108 tab bar: a navy bar; each tab is a transparent hit area with a gold plate behind the active tab, an icon
        /// that grows and lifts when active, and a label. A red dot sits at the icon's corner.
        /// </summary>
        private static void BuildTabs(RectTransform root, GameObject[] panels)
        {
            RectTransform bar = Rect("TabBar", root, 0f, 0f, 1f, TabTop);
            Image barImage = bar.gameObject.AddComponent<Image>();
            UiSkin.Sliced(barImage, UiSkin.TabBar);
            PanelHost host = root.gameObject.AddComponent<PanelHost>();
            var plates = new Image[TabKeys.Length];
            var icons = new RectTransform[TabKeys.Length];
            var labels = new Text[TabKeys.Length];
            var badges = new GameObject[TabKeys.Length];
            float width = 1f / TabKeys.Length;
            for (int i = 0; i < TabKeys.Length; i++)
            {
                RectTransform cell = Rect("Tab" + i, bar, i * width, 0f, (i + 1) * width, 1f);
                Image hit = cell.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                Button button = cell.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;

                RectTransform plate = Inset("Plate", cell, 10f, 10f, 10f, 14f);
                plates[i] = plate.gameObject.AddComponent<Image>();
                UiSkin.Sliced(plates[i], UiSkin.TabActive);
                plates[i].raycastTarget = false;
                plates[i].enabled = false;

                RectTransform icon = Box("Icon", cell, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
                Plain(icon, UiSkin.Icon(TabIcons[i]));
                icon.gameObject.AddComponent<UiPunch>();
                icons[i] = icon;

                labels[i] = AddText(BottomBand("Label", cell, 12f, 40f, 0f, 0f), 30, TextAnchor.MiddleCenter);
                labels[i].verticalOverflow = VerticalWrapMode.Overflow;
                Localize(labels[i], TabKeys[i]);
                UnityEventTools.AddIntPersistentListener(button.onClick, host.Toggle, i);
                badges[i] = Badge(cell, new Vector2(0.5f, 0.62f), new Vector2(40f, 36f));
            }

            // D-103: red dots on the character tab (job advancement ready) and the talent tab (points to spend).
            TabBadges tabBadges = bar.gameObject.AddComponent<TabBadges>();
            var badgeSo = new SerializedObject(tabBadges);
            badgeSo.FindProperty("_heroBadge").objectReferenceValue = badges[0];
            badgeSo.FindProperty("_talentBadge").objectReferenceValue = badges[TabKeys.Length - 1];
            badgeSo.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(host);
            SetArray(so, "_panels", panels);
            SetArray(so, "_tabBackgrounds", plates);
            SetArray(so, "_tabIcons", icons);
            SetArray(so, "_tabLabels", labels);
            so.FindProperty("_tabIdleSprite").objectReferenceValue = null;
            so.FindProperty("_tabActiveSprite").objectReferenceValue = UiSkin.TabActive;
            so.FindProperty("_alwaysOpen").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// D-106 / D-108 character panel: a blue name plate (job and level) with the job button, six stats in a cream well,
        /// then D-141 page tabs with the D-143 stone count: the six gold lanes as a 2 x 3 grid of row cards (coloured icon
        /// tile with the level under it, name, current -> next value, green cost button that repeats while held, or the
        /// orange limit break), and the AP page (auto / manual, main stat and vitality with +1 / +10, gem reset).
        /// </summary>
        private static GameObject BuildCharacter(RectTransform area, CombatSession session, ToastQueue toast, JobPresenter jobPopup)
        {
            RectTransform panel = Panel("CharacterPanel", area);
            var presenter = panel.gameObject.AddComponent<CharacterPanelPresenter>();

            RectTransform header = TopBand("Header", panel, 22f, 72f, PanelPad, PanelPad);
            RectTransform plate = Inset("Plate", header, 0f, 0f, 300f, 0f);
            Image plateImage = plate.gameObject.AddComponent<Image>();
            UiSkin.Sliced(plateImage, UiSkin.PlateSprite(Tone.Blue));
            plateImage.raycastTarget = false;
            FixedIcon(plate, "crown", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 2f), 48f);
            Text heroName = AddText(Inset("Name", plate, 76f, 4f, 180f, 0f), 38, TextAnchor.MiddleLeft);
            heroName.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiSkin.ButtonText(heroName, Tone.Blue);
            Text heroLevel = AddText(Inset("Level", plate, 0f, 4f, 22f, 0f), 34, TextAnchor.MiddleRight);
            UiSkin.ButtonText(heroLevel, Tone.Blue);
            heroLevel.color = UiPalette.HudGold;
            UiPunch levelPunch = plate.gameObject.AddComponent<UiPunch>();
            Button jobButton = MakeButton("Job", header, 1f, 0f, 1f, 1f, "", 32, out Text jobLabel, Tone.Orange);
            RectTransform jobRect = (RectTransform)jobButton.transform;
            jobRect.offsetMin = new Vector2(-286f, -2f);
            jobRect.offsetMax = new Vector2(0f, 4f);
            TapGuardButton jobGuard = jobButton.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(jobGuard.OnTap, presenter.OpenJobs);

            // Six stats, three columns by two rows, in a cream well. D-140: the ATK chip names and draws the job's attack.
            RectTransform statArea = TopBand("Stats", panel, 106f, 104f, PanelPad, PanelPad);
            UiSkin.Sliced(statArea.gameObject.AddComponent<Image>(), UiSkin.Inset);
            statArea.GetComponent<Image>().raycastTarget = false;
            var stats = new Text[StatKeys.Length];
            Image atkChipIcon = null;
            for (int i = 0; i < StatKeys.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                RectTransform chip = Rect("Stat" + i, statArea, col / 3f, 1f - (row + 1) * 0.5f, (col + 1) / 3f, 1f - row * 0.5f);
                chip.offsetMin = new Vector2(col == 0 ? 14f : 8f, row == 1 ? 6f : 0f);
                chip.offsetMax = new Vector2(col == 2 ? -16f : -8f, row == 0 ? -6f : 0f);
                Image chipIcon = FixedIcon(chip, StatIcons[i], new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, 40f);
                if (i == 1) atkChipIcon = chipIcon;
                Text label = InkText(Inset("Label", chip, 48f, 0f, 90f, 0f), 26, TextAnchor.MiddleLeft, UiPalette.InkMuted);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                Localize(label, StatKeys[i]);
                stats[i] = InkText(Inset("Value", chip, 120f, 0f, 0f, 0f), 30, TextAnchor.MiddleRight, UiPalette.InkTitle);
                stats[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // D-141 page tabs (gold lanes / AP stats) and the D-143 breakthrough stones on the right of the row.
            RectTransform tabRow = TopBand("PageTabs", panel, 220f, 60f, PanelPad, PanelPad);
            string[] pageKeys = { "char.tab_lanes", "char.tab_ap" };
            string[] pageIcons = { "coin", "star" };
            var pageTabs = new Image[pageKeys.Length];
            GameObject apBadge = null;
            for (int i = 0; i < pageKeys.Length; i++)
            {
                Button tab = MakeButton("Page" + i, tabRow, i * 0.36f, 0f, i * 0.36f + 0.34f, 1f, "", 30, out Text tabLabel, Tone.Gold);
                tab.transition = Selectable.Transition.None;
                pageTabs[i] = tab.GetComponent<Image>();
                UiSkin.Sliced(pageTabs[i], UiSkin.PlateSprite(Tone.Gold));
                tabLabel.rectTransform.offsetMin = new Vector2(8f, 4f);
                IconButton(tab, tabLabel, pageIcons[i], 44f);
                Localize(tabLabel, pageKeys[i]);
                UnityEventTools.AddIntPersistentListener(tab.onClick, presenter.ShowPage, i);
                if (i == 1) apBadge = Badge(tab.transform, new Vector2(1f, 1f), new Vector2(-12f, -8f));
            }

            RectTransform stoneWell = Rect("Stones", tabRow, 0.74f, 0f, 1f, 1f);
            UiSkin.Sliced(Plain(stoneWell, null), UiSkin.Inset);
            FixedIcon(stoneWell, "stone", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), 46f);
            Text stoneText = InkText(Inset("Count", stoneWell, 60f, 0f, 16f, 0f), 30, TextAnchor.MiddleRight, UiPalette.InkTitle);
            stoneText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // D-142 lanes: a 2 x 3 grid of row cards (icon tile with the level under it, name, current -> next value, and
            // the gold button on the right; D-143: an orange limit-break button takes its place at a limit).
            RectTransform lanesPage = Inset("LanesPage", panel, PanelPad, 22f, PanelPad, 290f);
            int laneCount = LaneKeys.Length;
            var groups = new CanvasGroup[laneCount];
            var levels = new Text[laneCount];
            var values = new Text[laneCount];
            var costs = new Text[laneCount];
            var buttons = new TapGuardButton[laneCount];
            var breakCosts = new Text[laneCount];
            var breakButtons = new TapGuardButton[laneCount];
            var punches = new UiPunch[laneCount];
            Image atkLaneIcon = null;
            for (int i = 0; i < laneCount; i++)
            {
                int col = i % 2;
                int row = i / 2;
                RectTransform card = Rect("Lane" + i, lanesPage, col * 0.5f, 1f - (row + 1) / 3f, (col + 1) * 0.5f, 1f - row / 3f);
                card.offsetMin = new Vector2(col == 0 ? 0f : 6f, row == 2 ? 0f : 6f);
                card.offsetMax = new Vector2(col == 0 ? -6f : 0f, row == 0 ? 0f : -6f);
                UiSkin.Sliced(card.gameObject.AddComponent<Image>(), UiSkin.Card);
                groups[i] = card.gameObject.AddComponent<CanvasGroup>();
                punches[i] = card.gameObject.AddComponent<UiPunch>();

                RectTransform tile = Box("IconTile", card, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 8f), new Vector2(64f, 64f));
                UiSkin.Sliced(Plain(tile, null), UiSkin.PlateSprite(LaneTones[i]));
                Image laneIcon = FixedIcon(tile, LaneIcons[i], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), 46f);
                if (i == 1) atkLaneIcon = laneIcon;
                RectTransform badge = Box("Level", card, new Vector2(0f, 0.5f), new Vector2(0.5f, 1f), new Vector2(44f, -14f), new Vector2(86f, 30f));
                UiSkin.Sliced(Plain(badge, null), UiSkin.LevelBadge);
                levels[i] = AddText(Inset("Label", badge, 2f, 1f, 2f, 0f), 20, TextAnchor.MiddleCenter);
                levels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                UiSkin.ButtonText(levels[i], Tone.Blue);

                RectTransform nameRect = Rect("Name", card, 0f, 0.5f, 1f, 1f);
                nameRect.offsetMin = new Vector2(92f, -2f);
                nameRect.offsetMax = new Vector2(-196f, -6f);
                Text name = InkText(nameRect, 28, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                Localize(name, LaneKeys[i]);
                RectTransform valueRect = Rect("Value", card, 0f, 0f, 1f, 0.5f);
                valueRect.offsetMin = new Vector2(92f, 6f);
                valueRect.offsetMax = new Vector2(-196f, 2f);
                values[i] = InkText(valueRect, 24, TextAnchor.MiddleLeft, UiPalette.Ink);
                values[i].supportRichText = true;
                values[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                values[i].verticalOverflow = VerticalWrapMode.Overflow;

                Button buy = LaneButton(card, "Buy", Tone.Green, "coin", out costs[i]);
                buttons[i] = buy.gameObject.AddComponent<TapGuardButton>();
                buy.gameObject.AddComponent<HoldRepeat>();
                UnityEventTools.AddIntPersistentListener(buttons[i].OnTap, presenter.Upgrade, i);

                Button limit = LaneButton(card, "Break", Tone.Orange, "stone", out breakCosts[i]);
                breakButtons[i] = limit.gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(breakButtons[i].OnTap, presenter.Break, i);
                limit.gameObject.SetActive(false);
            }

            // D-141 AP page: points left and the auto / manual switch, a card per stat with +1 / +10, the rule and a reset.
            RectTransform apPage = Inset("ApPage", panel, PanelPad, 22f, PanelPad, 290f);
            RectTransform apTop = TopBand("ApTop", apPage, 0f, 58f, 0f, 0f);
            RectTransform apLeftRect = Rect("Left", apTop, 0f, 0f, 0.5f, 1f);
            apLeftRect.offsetMin = new Vector2(12f, 0f);
            Text apLeft = InkText(apLeftRect, 32, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            apLeft.horizontalOverflow = HorizontalWrapMode.Overflow;
            Button mode = MakeButton("Mode", apTop, 0.52f, 0f, 1f, 1f, "", 28, out Text modeLabel, Tone.Green);
            IconButton(mode, modeLabel, "auto", 40f);
            modeLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            TapGuardButton modeGuard = mode.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(modeGuard.OnTap, presenter.ToggleApMode);

            string[] apKeys = { "stat.main", "stat.vit" };
            string[] apIcons = { "str", "vit" };
            Tone[] apTones = { Tone.Orange, Tone.Green };
            var apPoints = new Text[2];
            var apEffects = new Text[2];
            var apOne = new TapGuardButton[2];
            var apTen = new TapGuardButton[2];
            var apOneLabels = new Text[2];
            var apTenLabels = new Text[2];
            Image apMainIcon = null;
            for (int s = 0; s < 2; s++)
            {
                RectTransform card = TopBand("Ap" + s, apPage, 66f + s * 96f, 88f, 0f, 0f);
                UiSkin.Sliced(card.gameObject.AddComponent<Image>(), UiSkin.Card);
                RectTransform tile = Box("IconTile", card, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(64f, 64f));
                UiSkin.Sliced(Plain(tile, null), UiSkin.PlateSprite(apTones[s]));
                Image icon = FixedIcon(tile, apIcons[s], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), 46f);
                if (s == 0) apMainIcon = icon;

                RectTransform nameRect = Rect("Name", card, 0f, 0.5f, 1f, 1f);
                nameRect.offsetMin = new Vector2(92f, -2f);
                nameRect.offsetMax = new Vector2(-250f, -6f);
                Text name = InkText(nameRect, 28, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                Localize(name, apKeys[s]);
                RectTransform pointsRect = Rect("Points", card, 0f, 0.5f, 1f, 1f);
                pointsRect.offsetMin = new Vector2(92f, -2f);
                pointsRect.offsetMax = new Vector2(-250f, -6f);
                apPoints[s] = InkText(pointsRect, 32, TextAnchor.MiddleRight, UiPalette.InkTitle);
                RectTransform effectRect = Rect("Effect", card, 0f, 0f, 1f, 0.5f);
                effectRect.offsetMin = new Vector2(92f, 6f);
                effectRect.offsetMax = new Vector2(-250f, 2f);
                apEffects[s] = InkText(effectRect, 24, TextAnchor.MiddleLeft, UiPalette.InkGood);
                apEffects[s].horizontalOverflow = HorizontalWrapMode.Overflow;

                Button one = ApButton(card, "PlusOne", -128f, out apOneLabels[s]);
                apOne[s] = one.gameObject.AddComponent<TapGuardButton>();
                one.gameObject.AddComponent<HoldRepeat>();
                UnityEventTools.AddIntPersistentListener(apOne[s].OnTap, presenter.AddAp, s);
                Button ten = ApButton(card, "PlusTen", -10f, out apTenLabels[s]);
                apTen[s] = ten.gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(apTen[s].OnTap, presenter.AddApTen, s);
            }

            RectTransform apBottom = BottomBand("ApBottom", apPage, 0f, 58f, 0f, 0f);
            RectTransform ruleRect = Rect("Rule", apBottom, 0f, 0f, 0.62f, 1f);
            ruleRect.offsetMin = new Vector2(12f, 0f);
            Text rule = InkText(ruleRect, 22, TextAnchor.MiddleLeft, UiPalette.InkMuted);
            rule.verticalOverflow = VerticalWrapMode.Overflow;
            Button reset = MakeButton("Reset", apBottom, 0.64f, 0f, 1f, 1f, "", 26, out Text resetLabel, Tone.Purple);
            IconButton(reset, resetLabel, "gem", 36f);
            resetLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            TapGuardButton resetGuard = reset.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(resetGuard.OnTap, presenter.ResetAp);
            apPage.gameObject.SetActive(false);

            var so = new SerializedObject(presenter);
            SetArray(so, "_laneGroups", groups);
            SetArray(so, "_punches", punches);
            SetArray(so, "_levelTexts", levels);
            SetArray(so, "_valueTexts", values);
            SetArray(so, "_costTexts", costs);
            SetArray(so, "_buttons", buttons);
            SetArray(so, "_breakCostTexts", breakCosts);
            SetArray(so, "_breakButtons", breakButtons);
            SetArray(so, "_statTexts", stats);
            SetArray(so, "_atkIcons", new[] { atkLaneIcon, atkChipIcon });
            so.FindProperty("_atkSprite").objectReferenceValue = UiSkin.Icon("atk");
            so.FindProperty("_spellSprite").objectReferenceValue = UiSkin.Icon("spell");
            SetArray(so, "_mainSprites", new[] { UiSkin.Icon("str"), UiSkin.Icon("int"), UiSkin.Icon("dex") });
            SetArray(so, "_pages", new[] { lanesPage.gameObject, apPage.gameObject });
            SetArray(so, "_pageTabs", pageTabs);
            so.FindProperty("_tabIdle").objectReferenceValue = UiSkin.PlateSprite(Tone.Gray);
            so.FindProperty("_tabActive").objectReferenceValue = UiSkin.PlateSprite(Tone.Gold);
            so.FindProperty("_apBadge").objectReferenceValue = apBadge;
            so.FindProperty("_stoneText").objectReferenceValue = stoneText;
            so.FindProperty("_apLeftText").objectReferenceValue = apLeft;
            so.FindProperty("_apModeLabel").objectReferenceValue = modeLabel;
            so.FindProperty("_apModeImage").objectReferenceValue = mode.GetComponent<Image>();
            so.FindProperty("_apModeButton").objectReferenceValue = mode;
            SetArray(so, "_apModeSprites", new[]
            {
                UiSkin.ButtonSprite(Tone.Green), UiSkin.PressedSprite(Tone.Green), UiSkin.ButtonSprite(Tone.Blue), UiSkin.PressedSprite(Tone.Blue)
            });
            so.FindProperty("_apMainIcon").objectReferenceValue = apMainIcon;
            SetArray(so, "_apPointTexts", apPoints);
            SetArray(so, "_apEffectTexts", apEffects);
            SetArray(so, "_apOneButtons", apOne);
            SetArray(so, "_apTenButtons", apTen);
            SetArray(so, "_apOneLabels", apOneLabels);
            SetArray(so, "_apTenLabels", apTenLabels);
            so.FindProperty("_apResetButton").objectReferenceValue = resetGuard;
            so.FindProperty("_apResetLabel").objectReferenceValue = resetLabel;
            so.FindProperty("_apRuleText").objectReferenceValue = rule;
            so.FindProperty("_heroLevelText").objectReferenceValue = heroLevel;
            so.FindProperty("_heroNameText").objectReferenceValue = heroName;
            so.FindProperty("_jobButton").objectReferenceValue = jobGuard;
            so.FindProperty("_jobLabel").objectReferenceValue = jobLabel;
            so.FindProperty("_jobPopup").objectReferenceValue = jobPopup;
            so.FindProperty("_levelPunch").objectReferenceValue = levelPunch;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel.gameObject;
        }

        /// <summary>A lane card's right-hand button (gold upgrade or limit break): icon and amount on one face.</summary>
        private static Button LaneButton(RectTransform card, string name, Tone tone, string icon, out Text label)
        {
            Button button = MakeButton(name, card, 1f, 0.5f, 1f, 0.5f, "", 30, out label, tone);
            var rect = (RectTransform)button.transform;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(178f, 76f);
            rect.anchoredPosition = new Vector2(-10f, 0f);
            IconButton(button, label, icon, 36f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }

        /// <summary>D-141: a +1 / +10 button on the right of an AP card.</summary>
        private static Button ApButton(RectTransform card, string name, float x, out Text label)
        {
            Button button = MakeButton(name, card, 1f, 0.5f, 1f, 0.5f, "", 30, out label, Tone.Green);
            var rect = (RectTransform)button.transform;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(110f, 72f);
            rect.anchoredPosition = new Vector2(x, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }

        /// <summary>
        /// D-078 skill book: 6 loadout slots + auto-equip, the owned bonus line, a 5-column collection in a cream well
        /// (the rest scrolls), and a detail card: icon, grade chip, name, info and description, with level-up and
        /// equip stacked on the right.
        /// </summary>
        private static GameObject BuildSkill(RectTransform area, CombatSession session, ToastQueue toast, JobPresenter jobPopup)
        {
            RectTransform panel = Panel("SkillPanel", area);
            var presenter = panel.gameObject.AddComponent<SkillPanelPresenter>();
            var icons = AssetDatabase.LoadAssetAtPath<SkillIconSet>(SkillIconsPath);
            int slotCount = new SoloHero.Core.Config.BalanceValues().SKILL_SLOT_COUNT;

            RectTransform strip = TopBand("Slots", panel, 20f, SkillSlot + 8f, PanelPad, PanelPad);
            var slotCells = new SkillCell[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                RectTransform slot = Box("Slot" + i, strip, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * SkillSlotStep, 0f), new Vector2(SkillSlot, SkillSlot));
                slotCells[i] = BuildSkillCell(slot, true, 80f);
                Button tap = slot.gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.TapSlot, i);
            }

            Button auto = MakeButton("AutoEquip", strip, 0f, 0f, 1f, 1f, "", 32, out Text autoLabel, Tone.Purple);
            var autoRect = (RectTransform)auto.transform;
            autoRect.offsetMin = new Vector2(slotCount * SkillSlotStep + 4f, 10f);
            autoRect.offsetMax = new Vector2(0f, -8f);
            IconButton(auto, autoLabel, "star", 40f);
            Localize(autoLabel, "skill.auto_equip");
            UnityEventTools.AddPersistentListener(auto.onClick, presenter.AutoEquip);

            RectTransform ownedRow = TopBand("Owned", panel, 20f + SkillSlot + 14f, 40f, PanelPad + 4f, PanelPad + 4f);
            FixedIcon(ownedRow, "book", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, 40f);
            Text bonus = InkText(Inset("Bonus", ownedRow, 50f, 0f, 260f, 0f), 28, TextAnchor.MiddleLeft, UiPalette.InkGold);
            bonus.horizontalOverflow = HorizontalWrapMode.Overflow;
            bonus.verticalOverflow = VerticalWrapMode.Overflow;
            Text ownedCount = InkText(Inset("Count", ownedRow, 600f, 0f, 0f, 0f), 28, TextAnchor.MiddleRight, UiPalette.InkMuted);
            ownedCount.verticalOverflow = VerticalWrapMode.Overflow;

            float gridTop = 20f + SkillSlot + 14f + 40f + 10f;
            RectTransform well = Inset("GridWell", panel, PanelPad, 20f + SkillDetailHeight + 10f, PanelPad, gridTop);
            UiSkin.Sliced(well.gameObject.AddComponent<Image>(), UiSkin.Inset);
            well.GetComponent<Image>().raycastTarget = false;
            RectTransform viewport = Inset("Grid", well, 6f, 6f, 6f, 6f);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = Rect("Content", viewport, 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(SkillGridCell, SkillGridCell);
            grid.spacing = new Vector2(48f, 14f);
            grid.padding = new RectOffset(10, 10, 12, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = SkillGridColumns;
            grid.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            int count = SoloHero.Core.Skills.SkillCatalog.Count;
            var cells = new SkillCell[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform cell = Rect("Cell" + i, content, 0f, 0f, 1f, 1f);
                cells[i] = BuildSkillCell(cell, false, SkillGridIcon);
                Button tap = cell.gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.SelectCell, i);
            }

            // D-178: before the first job the grid holds only the three starters; a card under them says what opens the
            // rest (friend feedback: "three skills and an empty window"), with a shortcut to the job popup.
            RectTransform hint = TopBand("LineHint", well, 6f + 12f + SkillGridCell + 14f + 14f, 200f, 28f, 28f);
            UiSkin.Sliced(hint.gameObject.AddComponent<Image>(), UiSkin.Card);
            hint.GetComponent<Image>().raycastTarget = false;
            FixedIcon(hint, "lock", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), 64f);
            Text hintText = InkText(Inset("Text", hint, 110f, 100f, 300f, 20f), 28, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            hintText.horizontalOverflow = HorizontalWrapMode.Wrap;
            hintText.verticalOverflow = VerticalWrapMode.Overflow;
            Text hintSub = InkText(Inset("Sub", hint, 110f, 20f, 300f, 100f), 24, TextAnchor.MiddleLeft, UiPalette.InkMuted);
            hintSub.horizontalOverflow = HorizontalWrapMode.Wrap;
            hintSub.verticalOverflow = VerticalWrapMode.Overflow;
            Localize(hintSub, "skill.line_hint_sub");
            Button job = MakeButton("Job", hint, 1f, 0.5f, 1f, 0.5f, "", 30, out Text jobLabel, Tone.Orange);
            Place((RectTransform)job.transform, new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(256f, 84f));
            IconButton(job, jobLabel, "crown", 40f);
            UnityEventTools.AddPersistentListener(job.onClick, presenter.OpenJob);
            hint.gameObject.SetActive(false);

            RectTransform selection = Rect("Selection", content, 0f, 0f, 1f, 1f);
            selection.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiSkin.Sliced(selection.gameObject.AddComponent<Image>(), UiSkin.Selection);
            selection.GetComponent<Image>().raycastTarget = false;
            selection.gameObject.AddComponent<UiPulse>();
            SubCanvas(selection.gameObject, false);

            RectTransform detail = BottomBand("Detail", panel, 20f, SkillDetailHeight, PanelPad, PanelPad);
            UiSkin.Sliced(detail.gameObject.AddComponent<Image>(), UiSkin.Card);
            UiPunch punch = detail.gameObject.AddComponent<UiPunch>();
            RectTransform detailFrameRect = Box("IconFrame", detail, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 2f), new Vector2(120f, 120f));
            Image detailFrame = Plain(detailFrameRect, UiSkin.SlotEmpty);
            detailFrame.type = Image.Type.Sliced;
            Image detailIcon = Plain(Box("Icon", detailFrameRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(98f, 98f)), null);
            RectTransform chip = Box("Grade", detail, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -14f), new Vector2(92f, 40f));
            Image gradeChip = Plain(chip, UiSkin.PlateSprite(Tone.Gray));
            gradeChip.type = Image.Type.Sliced;
            Text gradeText = AddText(Inset("Label", chip, 0f, 2f, 0f, 0f), 24, TextAnchor.MiddleCenter);
            Text name = InkText(TopBand("Name", detail, 12f, 44f, 252f, 300f), 36, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            Text info = InkText(TopBand("Info", detail, 58f, 30f, 150f, 300f), 24, TextAnchor.MiddleLeft, UiPalette.InkMuted);
            info.horizontalOverflow = HorizontalWrapMode.Overflow;
            info.verticalOverflow = VerticalWrapMode.Overflow;
            info.supportRichText = true;
            Text desc = InkText(Inset("Desc", detail, 150f, 14f, 300f, 92f), 25, TextAnchor.UpperLeft, UiPalette.Ink);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Overflow;
            desc.lineSpacing = 0.95f;

            RectTransform actions = Rect("Actions", detail, 1f, 0f, 1f, 1f);
            actions.offsetMin = new Vector2(-288f, 14f);
            actions.offsetMax = new Vector2(-14f, -14f);
            Button level = MakeButton("LevelUp", actions, 0f, 0.5f, 1f, 1f, "", 32, out Text levelCost, Tone.Gold);
            var levelRect = (RectTransform)level.transform;
            levelRect.offsetMin = new Vector2(0f, 4f);
            IconButton(level, levelCost, "coin", 40f);
            TapGuardButton levelGuard = level.gameObject.AddComponent<TapGuardButton>();
            level.gameObject.AddComponent<HoldRepeat>();
            UnityEventTools.AddPersistentListener(levelGuard.OnTap, presenter.LevelUp);
            Button equip = MakeButton("Equip", actions, 0f, 0f, 1f, 0.5f, "", 32, out Text equipLabel, Tone.Blue);
            var equipRect = (RectTransform)equip.transform;
            equipRect.offsetMax = new Vector2(0f, -4f);
            TapGuardButton equipGuard = equip.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(equipGuard.OnTap, presenter.ToggleEquip);

            var so = new SerializedObject(presenter);
            SetArray(so, "_slotFrames", System.Array.ConvertAll(slotCells, c => c.Frame));
            SetArray(so, "_slotIcons", System.Array.ConvertAll(slotCells, c => c.Icon));
            SetArray(so, "_slotLevels", System.Array.ConvertAll(slotCells, c => c.Level));
            SetArray(so, "_slotBadges", System.Array.ConvertAll(slotCells, c => c.Badge));
            SetArray(so, "_slotLocks", System.Array.ConvertAll(slotCells, c => c.Lock));
            SetArray(so, "_slotLockTexts", System.Array.ConvertAll(slotCells, c => c.LockText));
            SetArray(so, "_cellFrames", System.Array.ConvertAll(cells, c => c.Frame));
            SetArray(so, "_cellIcons", System.Array.ConvertAll(cells, c => c.Icon));
            SetArray(so, "_cellLevels", System.Array.ConvertAll(cells, c => c.Level));
            SetArray(so, "_cellBadges", System.Array.ConvertAll(cells, c => c.Badge));
            SetArray(so, "_cellMarks", System.Array.ConvertAll(cells, c => c.Tag));
            SetArray(so, "_cellMarkTexts", System.Array.ConvertAll(cells, c => c.TagText));
            SetArray(so, "_cellLocks", System.Array.ConvertAll(cells, c => c.Lock));
            so.FindProperty("_selection").objectReferenceValue = selection;
            so.FindProperty("_detailIcon").objectReferenceValue = detailIcon;
            so.FindProperty("_detailFrame").objectReferenceValue = detailFrame;
            so.FindProperty("_detailGradeChip").objectReferenceValue = gradeChip;
            so.FindProperty("_detailGrade").objectReferenceValue = gradeText;
            so.FindProperty("_detailName").objectReferenceValue = name;
            so.FindProperty("_detailInfo").objectReferenceValue = info;
            so.FindProperty("_detailDesc").objectReferenceValue = desc;
            so.FindProperty("_ownedBonus").objectReferenceValue = bonus;
            so.FindProperty("_ownedCount").objectReferenceValue = ownedCount;
            so.FindProperty("_levelButton").objectReferenceValue = levelGuard;
            so.FindProperty("_levelCost").objectReferenceValue = levelCost;
            so.FindProperty("_levelIcon").objectReferenceValue = level.transform.Find("Icon").GetComponent<Image>();
            so.FindProperty("_goldIcon").objectReferenceValue = UiSkin.Icon("coin");
            so.FindProperty("_awakenIcon").objectReferenceValue = UiSkin.Icon("awaken");
            so.FindProperty("_equipButton").objectReferenceValue = equipGuard;
            so.FindProperty("_equipLabel").objectReferenceValue = equipLabel;
            so.FindProperty("_detailPunch").objectReferenceValue = punch;
            so.FindProperty("_lineHint").objectReferenceValue = hint.gameObject;
            so.FindProperty("_lineHintText").objectReferenceValue = hintText;
            so.FindProperty("_lineHintButton").objectReferenceValue = jobLabel;
            so.FindProperty("_jobPopup").objectReferenceValue = jobPopup;
            so.FindProperty("_icons").objectReferenceValue = icons;
            so.FindProperty("_frames").objectReferenceValue = _gradeFrames;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel.gameObject;
        }

        /// <summary>D-087 / D-089: the talent tree as its own bottom tab.</summary>
        private static GameObject BuildTalentPanel(RectTransform area, CombatSession session, ToastQueue toast)
        {
            RectTransform panel = Panel("TalentPanel", area);
            BuildTalentPage(panel, session, toast);
            return panel.gameObject;
        }

        /// <summary>
        /// Talent page: free points and a gem reset on top, three branch columns in cream wells (a spine behind four
        /// tiers of nodes; two nodes per tier, one for the lower tiers), and a detail card with the learn button.
        /// </summary>
        private static void BuildTalentPage(RectTransform page, CombatSession session, ToastQueue toast)
        {
            var presenter = page.gameObject.AddComponent<TalentPanelPresenter>();

            RectTransform header = TopBand("Header", page, 18f, 60f, PanelPad, PanelPad);
            FixedIcon(header, "star", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, 0f), 48f);
            Text points = InkText(Inset("Points", header, 60f, 0f, 708f, 0f), 36, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            points.horizontalOverflow = HorizontalWrapMode.Overflow;
            // D-158: the shared tree and the job talent page share the area below; two tabs between points and reset.
            Button treeTab = MakeButton("TreeTab", header, 0f, 0.5f, 0f, 0.5f, "", 28, out Text treeTabLabel, Tone.Gold);
            Place((RectTransform)treeTab.transform, new Vector2(0f, 0.5f), new Vector2(330f, 0f), new Vector2(190f, 58f));
            Localize(treeTabLabel, "talent.tab_tree");
            UnityEventTools.AddPersistentListener(treeTab.onClick, presenter.ShowTree);
            Button jobTab = MakeButton("JobTab", header, 0f, 0.5f, 0f, 0.5f, "", 28, out Text jobTabLabel, Tone.Gold);
            Place((RectTransform)jobTab.transform, new Vector2(0f, 0.5f), new Vector2(528f, 0f), new Vector2(190f, 58f));
            Localize(jobTabLabel, "talent.tab_job");
            UnityEventTools.AddPersistentListener(jobTab.onClick, presenter.ShowJob);
            Button reset = MakeButton("Reset", header, 1f, 0f, 1f, 1f, "", 30, out Text resetLabel, Tone.Purple);
            Place((RectTransform)reset.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(290f, 64f));
            IconButton(reset, resetLabel, "gem", 40f);
            resetLabel.verticalOverflow = VerticalWrapMode.Overflow;
            TapGuardButton resetGuard = reset.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(resetGuard.OnTap, presenter.ResetTree);

            float treeTop = 18f + 60f + 8f;
            float treeBottom = 18f + TalentDetailHeight + 8f;
            RectTransform tree = Inset("Tree", page, PanelPad, treeBottom, PanelPad, treeTop);
            var frames = new Image[TalentCatalog.All.Length];
            var icons = new Image[TalentCatalog.All.Length];
            var ranks = new Text[TalentCatalog.All.Length];
            var sprites = new Sprite[TalentCatalog.All.Length];
            var branchTexts = new Text[TalentCatalog.BranchCount];
            for (int b = 0; b < TalentCatalog.BranchCount; b++)
            {
                RectTransform column = Rect("Branch" + b, tree, b / 3f, 0f, (b + 1) / 3f, 1f);
                column.offsetMin = new Vector2(b == 0 ? 0f : 6f, 0f);
                column.offsetMax = new Vector2(b == 2 ? 0f : -6f, 0f);
                UiSkin.Sliced(column.gameObject.AddComponent<Image>(), UiSkin.Inset);
                column.GetComponent<Image>().raycastTarget = false;
                branchTexts[b] = InkText(TopBand("Title", column, 4f, 34f, 4f, 4f), 28, TextAnchor.MiddleCenter, UiPalette.InkTitle);

                RectTransform tiers = Inset("Tiers", column, 0f, 10f, 0f, 38f);
                RectTransform spine = Rect("Spine", tiers, 0.5f, 0.1f, 0.5f, 0.9f);
                spine.offsetMin = new Vector2(-4f, 0f);
                spine.offsetMax = new Vector2(4f, 0f);
                Image spineImage = spine.gameObject.AddComponent<Image>();
                spineImage.sprite = UiSkin.White;
                spineImage.color = new Color32(0xD4, 0xBC, 0x92, 0xFF);
                spineImage.raycastTarget = false;

                for (int i = 0; i < TalentCatalog.All.Length; i++)
                {
                    TalentDef def = TalentCatalog.All[i];
                    if ((int)def.Branch != b) continue;
                    bool pair = HasPair(def);
                    float x = pair ? (def.Column == 0 ? 0.27f : 0.73f) : 0.5f;
                    float y = 1f - (def.Tier + 0.5f) / TalentCatalog.TierCount;
                    RectTransform cell = Box("Node" + i, tiers, new Vector2(x, y), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(TalentCell, TalentCell));
                    frames[i] = cell.gameObject.AddComponent<Image>();
                    UiSkin.Sliced(frames[i], UiSkin.GradeFrame(SoloHero.Core.Gacha.Grade.Common));
                    // D-106: 16 px talent icons at 3 units per pixel; D-108: the rank on a chip over the node's bottom edge.
                    icons[i] = Plain(Box("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(44f, 44f)), null);
                    RectTransform rankChip = Box("RankChip", cell, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, -1f), new Vector2(60f, 28f));
                    UiSkin.Sliced(Plain(rankChip, null), UiSkin.LevelBadge);
                    ranks[i] = AddText(Inset("Rank", rankChip, 0f, 2f, 0f, 0f), 22, TextAnchor.MiddleCenter);
                    ranks[i].verticalOverflow = VerticalWrapMode.Overflow;
                    ranks[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                    UiSkin.ButtonText(ranks[i], Tone.Blue);
                    sprites[i] = UiSkin.Icon(TalentIcon(def.Id));
                    Button tap = cell.gameObject.AddComponent<Button>();
                    tap.transition = Selectable.Transition.None;
                    UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.SelectCell, i);
                }
            }

            RectTransform selection = Rect("Selection", tree, 0f, 0f, 1f, 1f);
            UiSkin.Sliced(selection.gameObject.AddComponent<Image>(), UiSkin.Selection);
            selection.GetComponent<Image>().raycastTarget = false;
            selection.gameObject.AddComponent<UiPulse>();
            SubCanvas(selection.gameObject, false);

            // D-158 job talent page: a title and one row per node of the hero's line (icon, name, value, rank chip).
            RectTransform jobPage = Inset("JobPage", page, PanelPad, treeBottom, PanelPad, treeTop);
            UiSkin.Sliced(jobPage.gameObject.AddComponent<Image>(), UiSkin.Inset);
            jobPage.GetComponent<Image>().raycastTarget = false;
            Text jobTitle = InkText(TopBand("Title", jobPage, 4f, 36f, 16f, 16f), 28, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            jobTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            int jobRows = TalentCatalog.JobNodesPerLine;
            var jobRowObjects = new GameObject[jobRows];
            var jobFrames = new Image[jobRows];
            var jobIcons = new Image[jobRows];
            var jobRanks = new Text[jobRows];
            var jobNames = new Text[jobRows];
            var jobValues = new Text[jobRows];
            for (int r = 0; r < jobRows; r++)
            {
                RectTransform row = TopBand("Row" + r, jobPage, 44f + r * 68f, 62f, 12f, 12f);
                jobRowObjects[r] = row.gameObject;
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                Button tap = row.gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.SelectJobCell, r);
                RectTransform cell = Box("Node", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(56f, 56f));
                jobFrames[r] = cell.gameObject.AddComponent<Image>();
                UiSkin.Sliced(jobFrames[r], UiSkin.GradeFrame(SoloHero.Core.Gacha.Grade.Common));
                jobFrames[r].raycastTarget = false;
                jobIcons[r] = Plain(Box("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f)), null);
                jobNames[r] = InkText(Inset("Name", row, 80f, 0f, 520f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                jobNames[r].horizontalOverflow = HorizontalWrapMode.Overflow;
                jobValues[r] = InkText(Inset("Value", row, 420f, 0f, 150f, 0f), 26, TextAnchor.MiddleRight, UiPalette.InkBlue);
                jobValues[r].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform chip = Box("RankChip", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(110f, 40f));
                UiSkin.Sliced(Plain(chip, null), UiSkin.LevelBadge);
                jobRanks[r] = AddText(Inset("Rank", chip, 0f, 2f, 0f, 0f), 24, TextAnchor.MiddleCenter);
                jobRanks[r].verticalOverflow = VerticalWrapMode.Overflow;
                UiSkin.ButtonText(jobRanks[r], Tone.Blue);
            }

            var jobSprites = new Sprite[TalentCatalog.Job.Length];
            for (int j = 0; j < jobSprites.Length; j++) jobSprites[j] = UiSkin.Icon(TalentIcon(TalentCatalog.Job[j].Id));
            jobPage.gameObject.SetActive(false);

            RectTransform detail = BottomBand("Detail", page, 18f, TalentDetailHeight, PanelPad, PanelPad);
            UiSkin.Sliced(detail.gameObject.AddComponent<Image>(), UiSkin.Card);
            UiPunch punch = detail.gameObject.AddComponent<UiPunch>();
            RectTransform frameRect = Box("IconFrame", detail, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 2f), new Vector2(100f, 100f));
            Image detailFrame = Plain(frameRect, UiSkin.GradeFrame(SoloHero.Core.Gacha.Grade.Common));
            detailFrame.type = Image.Type.Sliced;
            Image detailIcon = Plain(Box("Icon", frameRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f)), null);
            Text name = InkText(TopBand("Name", detail, 10f, 44f, 134f, 290f), 36, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            name.verticalOverflow = VerticalWrapMode.Overflow;
            Text rank = InkText(TopBand("Rank", detail, 10f, 44f, 134f, 290f), 28, TextAnchor.MiddleRight, UiPalette.InkGold);
            Text desc = InkText(Inset("Desc", detail, 134f, 8f, 290f, 56f), 24, TextAnchor.UpperLeft, UiPalette.Ink);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Overflow;
            Button learn = MakeButton("Learn", detail, 1f, 0.5f, 1f, 0.5f, "", 36, out Text learnLabel, Tone.Green);
            Place((RectTransform)learn.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(252f, 92f));
            TapGuardButton learnGuard = learn.gameObject.AddComponent<TapGuardButton>();
            learn.gameObject.AddComponent<HoldRepeat>();
            UnityEventTools.AddPersistentListener(learnGuard.OnTap, presenter.Learn);

            var so = new SerializedObject(presenter);
            SetArray(so, "_cellFrames", frames);
            SetArray(so, "_cellIcons", icons);
            SetArray(so, "_cellRanks", ranks);
            SetArray(so, "_icons", sprites);
            SetArray(so, "_branchTexts", branchTexts);
            so.FindProperty("_selection").objectReferenceValue = selection;
            so.FindProperty("_pointsText").objectReferenceValue = points;
            so.FindProperty("_resetButton").objectReferenceValue = resetGuard;
            so.FindProperty("_resetLabel").objectReferenceValue = resetLabel;
            so.FindProperty("_detailIcon").objectReferenceValue = detailIcon;
            so.FindProperty("_detailFrame").objectReferenceValue = detailFrame;
            so.FindProperty("_detailName").objectReferenceValue = name;
            so.FindProperty("_detailRank").objectReferenceValue = rank;
            so.FindProperty("_detailDesc").objectReferenceValue = desc;
            so.FindProperty("_learnButton").objectReferenceValue = learnGuard;
            so.FindProperty("_learnLabel").objectReferenceValue = learnLabel;
            so.FindProperty("_detailPunch").objectReferenceValue = punch;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_treePage").objectReferenceValue = tree.gameObject;
            so.FindProperty("_jobPage").objectReferenceValue = jobPage.gameObject;
            so.FindProperty("_treeTab").objectReferenceValue = treeTab.GetComponent<Image>();
            so.FindProperty("_jobTab").objectReferenceValue = jobTab.GetComponent<Image>();
            so.FindProperty("_jobTitle").objectReferenceValue = jobTitle;
            SetArray(so, "_jobRows", jobRowObjects);
            SetArray(so, "_jobFrames", jobFrames);
            SetArray(so, "_jobIcons", jobIcons);
            SetArray(so, "_jobRanks", jobRanks);
            SetArray(so, "_jobNames", jobNames);
            SetArray(so, "_jobValues", jobValues);
            SetArray(so, "_jobIconSprites", jobSprites);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>True when another node shares this node's branch and tier (the pair sits side by side).</summary>
        private static bool HasPair(TalentDef def)
        {
            foreach (TalentDef other in TalentCatalog.All)
            {
                if (other != def && other.Branch == def.Branch && other.Tier == def.Tier) return true;
            }

            return false;
        }

        private static string TalentIcon(string id)
        {
            switch (id)
            {
                case "sharpness": return "atk";
                case "precision": return "crit";
                case "ferocity": return "burst";
                case "swiftness": return "spd";
                case "giant_slayer": return "skull";
                case "execute": return "strike";
                case "vitality": return "heart";
                case "iron_hide": return "def";
                case "endurance": return "helm";
                case "mending": return "cry";
                case "fortitude": return "heart";
                case "last_stand": return "crown";
                case "focus": return "book";
                case "haste": return "clock";
                case "persistence": return "star";
                case "venom": return "whirl";
                case "mastery": return "burst";
                // D-158 job talent pages
                case "w_blade_mastery": return "atk";
                case "w_iron_body": return "heart";
                case "w_valor": return "burst";
                case "w_crushing": return "skull";
                case "w_bulwark": return "def";
                case "m_arcane_power": return "book";
                case "m_wisdom": return "atk";
                case "m_elemental": return "whirl";
                case "m_spell_haste": return "clock";
                case "m_mana_shield": return "heart";
                case "a_focus": return "atk";
                case "a_sharp_eyes": return "crit";
                case "a_marksmanship": return "burst";
                case "a_quick_draw": return "spd";
                case "a_hunter": return "skull";
                default: return "gem";
            }
        }

        /// <summary>Parts of one skill square, for the presenter arrays.</summary>
        private struct SkillCell
        {
            public Image Frame;
            public Image Icon;
            public GameObject Badge;
            public Text Level;
            public GameObject Tag;
            public Text TagText;
            public GameObject Lock;
            public Text LockText;
        }

        /// <summary>
        /// Skill square on <paramref name="rect"/>: grade frame, icon, level badge (bottom right), slot tag (top left).
        /// Slots get a centred lock with the opening level; catalog cells a small lock in the corner.
        /// </summary>
        private static SkillCell BuildSkillCell(RectTransform rect, bool slotLock, float iconSize)
        {
            var cell = new SkillCell();
            cell.Frame = rect.gameObject.AddComponent<Image>();
            UiSkin.Sliced(cell.Frame, UiSkin.SlotEmpty);
            cell.Icon = Plain(Box("Icon", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize)), null);

            RectTransform badge = Box("Badge", rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(10f, -8f), new Vector2(68f, 34f));
            UiSkin.Sliced(Plain(badge, null), UiSkin.LevelBadge);
            cell.Level = AddText(Inset("Label", badge, 2f, 2f, 2f, 0f), 22, TextAnchor.MiddleCenter);
            UiSkin.ButtonText(cell.Level, Tone.Blue);
            cell.Badge = badge.gameObject;

            RectTransform tag = Box("Tag", rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-8f, 8f), new Vector2(36f, 36f));
            UiSkin.Sliced(Plain(tag, null), UiSkin.PlateSprite(Tone.Green));
            cell.TagText = AddText(Inset("Label", tag, 0f, 2f, 0f, 0f), 24, TextAnchor.MiddleCenter);
            UiSkin.ButtonText(cell.TagText, Tone.Green);
            cell.Tag = tag.gameObject;
            cell.Tag.SetActive(false);

            if (slotLock)
            {
                RectTransform lockRoot = Inset("Lock", rect, 0f, 0f, 0f, 0f);
                FixedIcon(lockRoot, "lock", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), 40f);
                cell.LockText = InkText(BottomBand("Label", lockRoot, 8f, 28f, 0f, 0f), 24, TextAnchor.MiddleCenter, UiPalette.InkMuted);
                cell.Lock = lockRoot.gameObject;
            }
            else
            {
                cell.Lock = FixedIcon(rect, "lock", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 8f), 32f).gameObject;
            }

            return cell;
        }

        /// <summary>
        /// D-106 / D-108 equipment panel: the hero stands on a stone stage in a cream well with the sword and helm slots on the
        /// left and the armor and boots slots on the right. A slot shows its grade frame, icon and grade +level, and the
        /// item's effect under it; tapping it swaps to the next owned grade. Under the stage: ATK / HP / DEF and
        /// "equip best".
        /// </summary>
        private static GameObject BuildEquipment(RectTransform area, CombatSession session, ToastQueue toast)
        {
            RectTransform panel = Panel("EquipmentPanel", area);
            var presenter = panel.gameObject.AddComponent<EquipmentPanelPresenter>();

            RectTransform stage = Inset("Stage", panel, PanelPad, 22f + 88f + 12f, PanelPad, 22f);
            UiSkin.Sliced(stage.gameObject.AddComponent<Image>(), UiSkin.Inset);
            stage.GetComponent<Image>().raycastTarget = true;
            stage.gameObject.AddComponent<RectMask2D>();
            Image glow = Plain(Box("Glow", stage, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(460f, 460f)), UiSkin.Hd("hd_glow"));
            glow.color = new Color(1f, 0.93f, 0.7f, 0.9f);
            glow.gameObject.AddComponent<UiPulse>();
            SubCanvas(glow.gameObject, false);
            Plain(Box("Pedestal", stage, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(320f, 96f)), UiSkin.Hd("hd_pedestal"));
            CharacterArt heroArt = AssetDatabase.LoadAssetAtPath<CharacterArt>(HeroArtPath);
            RectTransform heroRect = Box("Hero", stage, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(96f, 96f));
            Plain(heroRect, heroArt != null && heroArt.idle.Length > 0 ? heroArt.idle[0] : null).preserveAspect = false;
            UiFlipbook flipbook = heroRect.gameObject.AddComponent<UiFlipbook>();
            var flipSo = new SerializedObject(flipbook);
            flipSo.FindProperty("_art").objectReferenceValue = heroArt;
            SetArray(flipSo, "_jobs", JobArts());
            flipSo.FindProperty("_scale").floatValue = 5f;
            flipSo.ApplyModifiedPropertiesWithoutUndo();
            PixelOutline(heroRect.GetComponent<Image>(), 5f);
            Button poke = stage.gameObject.AddComponent<Button>();
            poke.transition = Selectable.Transition.None;
            poke.targetGraphic = stage.GetComponent<Image>();
            UnityEventTools.AddPersistentListener(poke.onClick, flipbook.Poke);

            // D-109: eight slots, 2 x 2 on each side of the hero: gear (sword, helm / armor, boots) on the left,
            // accessories (gloves, necklace / ring, earring) on the right; the owned bonus sits over the hero.
            int slotCount = SoloHero.Core.Gacha.GachaCatalog.SlotCount;
            var slots = new Text[slotCount];
            var owned = new Text[slotCount];
            var buttons = new TapGuardButton[slotCount];
            var icons = new Image[slotCount];
            var frames = new Image[slotCount];
            const float slotSize = 136f;
            const float colPitch = 160f;
            const float rowPitch = 196f;
            const float edge = 18f;
            for (int i = 0; i < slotCount; i++)
            {
                bool left = i < 4;
                int k = i % 4;
                int row = k / 2;
                int col = k % 2;
                // Reading order on each side: the left side's first column is the outer one, the right side's the inner one.
                float x = left ? edge + col * colPitch : -(edge + (1 - col) * colPitch);
                Vector2 anchor = new Vector2(left ? 0f : 1f, 1f);
                Vector2 pos = new Vector2(x, -20f - row * rowPitch);
                RectTransform frameRect = Box("Slot" + i, stage, anchor, new Vector2(left ? 0f : 1f, 1f), pos, new Vector2(slotSize, slotSize));
                frames[i] = Plain(frameRect, UiSkin.SlotEmpty);
                frames[i].type = Image.Type.Sliced;
                frames[i].raycastTarget = true;
                icons[i] = Plain(Box("Icon", frameRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(88f, 88f)), null);
                slots[i] = InkText(Box("Grade", frameRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(slotSize, 32f)), 24, TextAnchor.MiddleCenter, UiPalette.InkMuted);
                slots[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                owned[i] = InkText(Box("Effect", frameRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(colPitch, 36f)), 22, TextAnchor.UpperCenter, UiPalette.Ink);
                owned[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                owned[i].verticalOverflow = VerticalWrapMode.Overflow;
                Button button = frameRect.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = frames[i];
                frameRect.gameObject.AddComponent<PressScale>();
                buttons[i] = frameRect.gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(buttons[i].OnTap, presenter.Swap, i);
            }

            RectTransform ownedPill = Box("OwnedBonus", stage, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(360f, 52f));
            UiSkin.Sliced(ownedPill.gameObject.AddComponent<Image>(), UiSkin.Pill);
            ownedPill.GetComponent<Image>().raycastTarget = false;
            Text ownedBonus = AddText(Inset("Text", ownedPill, 12f, 0f, 12f, 0f), 24, TextAnchor.MiddleCenter);
            ownedBonus.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Under the stage: ATK / HP / DEF chips, "promote all" (D-116) and "equip best".
            RectTransform footer = BottomBand("Footer", panel, 22f, 88f, PanelPad, PanelPad);
            string[] iconNames = { "atk", "heart", "def" };
            var statTexts = new Text[3];
            Image atkStatIcon = null;
            for (int i = 0; i < 3; i++)
            {
                // D-160: narrower chips make room for the stone button.
                RectTransform chip = Rect("Stat" + i, footer, i * 0.14f, 0f, (i + 1) * 0.14f, 1f);
                chip.offsetMin = new Vector2(i == 0 ? 0f : 6f, 6f);
                chip.offsetMax = new Vector2(-6f, -6f);
                UiSkin.Sliced(chip.gameObject.AddComponent<Image>(), UiSkin.Inset);
                chip.GetComponent<Image>().raycastTarget = false;
                Image statIcon = FixedIcon(chip, iconNames[i], new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), 36f);
                if (i == 0) atkStatIcon = statIcon;
                statTexts[i] = InkText(Inset("Value", chip, 46f, 0f, 10f, 0f), 28, TextAnchor.MiddleRight, UiPalette.InkTitle);
                statTexts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            Button stone = MakeButton("StoneEnhance", footer, 0.43f, 0f, 0.62f, 1f, "", 28, out Text stoneLabel, Tone.Orange);
            stoneLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Localize(stoneLabel, "equip.stone");
            TapGuardButton stoneGuard = stone.gameObject.AddComponent<TapGuardButton>();
            stone.gameObject.AddComponent<HoldRepeat>();
            UnityEventTools.AddPersistentListener(stoneGuard.OnTap, presenter.StoneEnhanceNext);
            Button promote = MakeButton("PromoteAll", footer, 0.63f, 0f, 0.81f, 1f, "", 28, out Text promoteLabel, Tone.Purple);
            promoteLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Localize(promoteLabel, "equip.promote");
            TapGuardButton promoteGuard = promote.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(promoteGuard.OnTap, presenter.PromoteAll);
            Button best = MakeButton("EquipBest", footer, 0.82f, 0f, 1f, 1f, "", 28, out Text bestLabel, Tone.Blue);
            bestLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Localize(bestLabel, "equip.best");
            UnityEventTools.AddPersistentListener(best.onClick, presenter.EquipBest);

            var so = new SerializedObject(presenter);
            SetArray(so, "_slotTexts", slots);
            SetArray(so, "_ownedTexts", owned);
            SetArray(so, "_swapButtons", buttons);
            SetArray(so, "_slotIcons", icons);
            SetArray(so, "_slotFrames", frames);
            SetArray(so, "_statTexts", statTexts);
            so.FindProperty("_atkStatIcon").objectReferenceValue = atkStatIcon;
            so.FindProperty("_atkSprite").objectReferenceValue = UiSkin.Icon("atk");
            so.FindProperty("_spellSprite").objectReferenceValue = UiSkin.Icon("spell");
            so.FindProperty("_ownedBonusText").objectReferenceValue = ownedBonus;
            so.FindProperty("_promoteButton").objectReferenceValue = promoteGuard;
            so.FindProperty("_promoteLabel").objectReferenceValue = promoteLabel;
            so.FindProperty("_stoneButton").objectReferenceValue = stoneGuard;
            so.FindProperty("_frames").objectReferenceValue = _gradeFrames;
            so.FindProperty("_icons").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EquipmentIconSet>(EquipmentIconsPath);
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel.gameObject;
        }

        /// <summary>
        /// D-078 / D-108 summon panel: equipment / skill segmented tabs, the pity line and gauge, the rate disclosure, a slowly
        /// turning summon circle with the last result over it, the gem gold pack, and single / 10 / gem 10 buttons.
        /// </summary>
        private static GameObject BuildGacha(RectTransform area, CombatSession session, ToastQueue toast)
        {
            RectTransform panel = Panel("GachaPanel", area);
            var presenter = panel.gameObject.AddComponent<GachaPanelPresenter>();

            // D-114: a third tab for the pet summon.
            string[] modeKeys = { "gacha.mode_gear", "gacha.mode_skill", "gacha.mode_pet" };
            string[] modeIcons = { "helm", "book", "paw" };
            var tabImages = new Image[modeKeys.Length];
            var tabLocks = new GameObject[modeKeys.Length];
            RectTransform modes = TopBand("Modes", panel, 20f, 76f, PanelPad, PanelPad);
            for (int i = 0; i < modeKeys.Length; i++)
            {
                float w = 1f / modeKeys.Length;
                Button tab = MakeButton("Mode" + i, modes, i * w, 0f, (i + 1) * w, 1f, "", 30, out Text tabLabel, Tone.Gold);
                var tabRect = (RectTransform)tab.transform;
                tabRect.offsetMin = new Vector2(i == 0 ? 0f : 6f, 0f);
                tabRect.offsetMax = new Vector2(i == modeKeys.Length - 1 ? 0f : -6f, 0f);
                tab.transition = Selectable.Transition.None;
                tabImages[i] = tab.GetComponent<Image>();
                UiSkin.Sliced(tabImages[i], UiSkin.PlateSprite(Tone.Gold));
                tabLabel.rectTransform.offsetMin = new Vector2(8f, 4f);
                IconButton(tab, tabLabel, modeIcons[i], 48f);
                Localize(tabLabel, modeKeys[i]);
                UnityEventTools.AddIntPersistentListener(tab.onClick, presenter.SetMode, i);
                // D-178: a small lock in the tab's corner while its page waits (skills: first job; pets: first boss).
                tabLocks[i] = FixedIcon(tab.transform, "lock", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -4f), 34f).gameObject;
                tabLocks[i].SetActive(false);
            }

            Text pity = InkText(TopBand("Pity", panel, 106f, 40f, PanelPad, PanelPad), 30, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            RectTransform gauge = TopBand("PityGauge", panel, 150f, 30f, 70f, 70f);
            RectTransform fillRect = Gauge(gauge, UiSkin.FillGold, UiSkin.GaugeLight);
            Image fill = fillRect.GetComponent<Image>();

            // D-113: gear discloses seven grades (two coloured lines) plus the pity line; D-115 adds the summon level on top.
            Text rates = InkText(TopBand("Rates", panel, 182f, 116f, PanelPad, PanelPad), 22, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            rates.verticalOverflow = VerticalWrapMode.Overflow;
            rates.supportRichText = true;

            // D-103 / D-108: a turning summon circle fills the middle; the last result is written over it.
            RectTransform middle = Inset("Middle", panel, PanelPad, 22f + 104f + 10f + 70f, PanelPad, 302f);
            RectTransform circleRect = Rect("SummonCircle", middle, 0.5f, 0f, 0.5f, 1f);
            Image circle = Plain(circleRect, UiSkin.Hd("hd_summon_circle"));
            circle.color = new Color(0.62f, 0.45f, 1f, 0.55f);
            AspectRatioFitter fit = circleRect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = 1f;
            circleRect.gameObject.AddComponent<UiSpin>();
            SubCanvas(circleRect.gameObject, false);
            Text result = InkText(Inset("Result", middle, 0f, 0f, 0f, 0f), 32, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            result.supportRichText = true;
            result.verticalOverflow = VerticalWrapMode.Overflow;

            // D-173: the pickup band (pet and skill pages, while a banner runs) at the top of the middle.
            RectTransform pickupBand = TopBand("Pickup", middle, 0f, 104f, 40f, 40f);
            Image pickupPlate = pickupBand.gameObject.AddComponent<Image>();
            UiSkin.Sliced(pickupPlate, UiSkin.PlateSprite(Tone.Orange));
            pickupPlate.raycastTarget = false;
            RectTransform pickupIconRect = Box("Icon", pickupBand, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 4f), new Vector2(88f, 88f));
            Image pickupIcon = Plain(pickupIconRect, null);
            pickupIcon.enabled = false;
            Text pickupText = MakeText("Text", pickupBand, 0f, 0f, 1f, 1f, "", 28, TextAnchor.MiddleCenter);
            pickupText.rectTransform.offsetMin = new Vector2(104f, 6f);
            pickupText.rectTransform.offsetMax = new Vector2(-14f, -6f);
            pickupText.horizontalOverflow = HorizontalWrapMode.Wrap;
            pickupText.verticalOverflow = VerticalWrapMode.Overflow;
            pickupText.lineSpacing = 0.9f;
            pickupBand.gameObject.AddComponent<UiPulse>();
            pickupBand.gameObject.SetActive(false);

            RectTransform pulls = BottomBand("Pulls", panel, 22f, 104f, PanelPad, PanelPad);
            // D-172: 10 / 100 / gem 10 (the single pull gave way to the x100 button).
            TapGuardButton ten = PullButton(pulls, "PullTen", 0f, 0.32f, out Text tenCost, Tone.Gold, "coin");
            TapGuardButton bulk = PullButton(pulls, "PullBulk", 0.34f, 0.66f, out Text bulkCost, Tone.Orange, "coin");
            TapGuardButton gem = PullButton(pulls, "PullGemTen", 0.68f, 1f, out Text gemCost, Tone.Purple, "gem");
            UnityEventTools.AddPersistentListener(bulk.OnTap, presenter.PullBulk);
            UnityEventTools.AddPersistentListener(ten.OnTap, presenter.PullTen);
            UnityEventTools.AddPersistentListener(gem.OnTap, presenter.PullTenWithGem);
            // D-128: tickets of the shown summon (the gold package moved to the shop).
            Button pack = MakeButton("Tickets", panel, 0.5f, 0f, 1f, 0f, "", 26, out Text packLabel, Tone.Purple);
            var packRect = (RectTransform)pack.transform;
            packRect.pivot = new Vector2(0.5f, 0f);
            packRect.offsetMin = new Vector2(0f, 22f + 104f + 10f);
            packRect.offsetMax = new Vector2(-PanelPad, 22f + 104f + 10f + 66f);
            IconButton(pack, packLabel, "ticket", 40f);
            packLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            TapGuardButton packGuard = pack.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(packGuard.OnTap, presenter.UseTickets);
            // D-120: the free left half of that row holds the ad summon (gear and pet pages).
            Button adSummon = MakeButton("AdSummon", panel, 0f, 0f, 0.5f, 0f, "", 26, out Text adLabel, Tone.Green);
            var adRect = (RectTransform)adSummon.transform;
            adRect.pivot = new Vector2(0.5f, 0f);
            adRect.offsetMin = new Vector2(PanelPad, 22f + 104f + 10f);
            adRect.offsetMax = new Vector2(-8f, 22f + 104f + 10f + 66f);
            IconButton(adSummon, adLabel, "tv", 40f);
            adLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            TapGuardButton adGuard = adSummon.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(adGuard.OnTap, presenter.WatchAdSummon);

            var so = new SerializedObject(presenter);
            so.FindProperty("_pityText").objectReferenceValue = pity;
            so.FindProperty("_pityFill").objectReferenceValue = fill;
            so.FindProperty("_rateText").objectReferenceValue = rates;
            so.FindProperty("_resultText").objectReferenceValue = result;
            so.FindProperty("_bulkCostText").objectReferenceValue = bulkCost;
            so.FindProperty("_tenCostText").objectReferenceValue = tenCost;
            so.FindProperty("_gemCostText").objectReferenceValue = gemCost;
            so.FindProperty("_bulkButton").objectReferenceValue = bulk;
            so.FindProperty("_tenButton").objectReferenceValue = ten;
            so.FindProperty("_gemButton").objectReferenceValue = gem;
            so.FindProperty("_ticketButton").objectReferenceValue = packGuard;
            so.FindProperty("_ticketLabel").objectReferenceValue = packLabel;
            so.FindProperty("_adButton").objectReferenceValue = adGuard;
            so.FindProperty("_adLabel").objectReferenceValue = adLabel;
            so.FindProperty("_pickupRoot").objectReferenceValue = pickupBand.gameObject;
            so.FindProperty("_pickupIcon").objectReferenceValue = pickupIcon;
            so.FindProperty("_pickupText").objectReferenceValue = pickupText;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            SetArray(so, "_tabImages", tabImages);
            SetArray(so, "_tabLocks", tabLocks);
            so.FindProperty("_tabIdle").objectReferenceValue = UiSkin.PlateSprite(Tone.Gray);
            so.FindProperty("_tabActive").objectReferenceValue = UiSkin.PlateSprite(Tone.Gold);
            so.FindProperty("_equipmentIcons").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EquipmentIconSet>(EquipmentIconsPath);
            SetArray(so, "_petArts", PetArts());
            so.FindProperty("_skillIcons").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SkillIconSet>(SkillIconsPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel.gameObject;
        }

        /// <summary>Grade frame sprites for the presenters (Data/Art/GradeFrames.asset), rewritten on every build.</summary>
        private static GradeFrameSet BuildGradeFrames()
        {
            var set = AssetDatabase.LoadAssetAtPath<GradeFrameSet>(GradeFramesPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<GradeFrameSet>();
                AssetDatabase.CreateAsset(set, GradeFramesPath);
            }

            set.frames = new Sprite[4];
            // D-113: seven gear grades (an older asset still holds four).
            set.frames = new Sprite[SoloHero.Core.Gacha.GearGrades.Count];
            for (int g = 0; g < set.frames.Length; g++) set.frames[g] = UiSkin.GradeFrame((SoloHero.Core.Gacha.GearGrade)g);
            set.empty = UiSkin.SlotEmpty;
            set.emptyDark = UiSkin.SlotDark;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        /// <summary>D-078: full-screen colour flash for Epic / Legendary skills (raycasts off).</summary>
        private static ScreenFlash BuildFlash(Transform hud)
        {
            RectTransform rect = Rect(FlashName, hud, 0f, 0f, 1f, 1f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = UiSkin.White;
            image.raycastTarget = false;
            image.enabled = false;
            return rect.gameObject.AddComponent<ScreenFlash>();
        }

        /// <summary>
        /// D-146 skill cut-ins (SkillCutIn): a dim over the battle, a slanted navy band with a grade stripe, speed lines,
        /// the job portrait and the ultimate's name for job ultimates; a gold name ribbon for legendary skills.
        /// Nothing in it takes taps.
        /// </summary>
        private static void BuildSkillCutIn(Transform hud)
        {
            RectTransform holder = Rect(CutInName, hud, 0f, 0f, 1f, 1f);
            SkillCutIn cutIn = holder.gameObject.AddComponent<SkillCutIn>();

            RectTransform dimRect = Rect("Dim", holder, 0f, PanelTop, 1f, 1f);
            Image dim = Plain(dimRect, UiSkin.White);
            dim.preserveAspect = false;
            dim.color = new Color(0.03f, 0.02f, 0.08f, 0f);
            dim.enabled = false;

            RectTransform band = Box("Band", holder, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 250f));
            band.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Image back = Plain(Inset("Back", band, 0f, 0f, 0f, 0f), UiSkin.White);
            back.preserveAspect = false;
            back.color = new Color(0.07f, 0.05f, 0.17f, 0.92f);
            Image accent = Plain(Rect("Accent", band, 0f, 0.86f, 1f, 0.97f), UiSkin.White);
            accent.preserveAspect = false;
            Image edge = Plain(Rect("Edge", band, 0f, 0.04f, 1f, 0.1f), UiSkin.White);
            edge.preserveAspect = false;
            edge.color = new Color(1f, 1f, 1f, 0.75f);
            var lines = new RectTransform[7];
            for (int i = 0; i < lines.Length; i++)
            {
                RectTransform line = Box("Line" + i, band, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -90f + i * 30f), new Vector2(180f + (i % 3) * 90f, i % 2 == 0 ? 6f : 4f));
                Image lineImage = Plain(line, UiSkin.White);
                lineImage.preserveAspect = false;
                lineImage.color = new Color(1f, 1f, 1f, i % 2 == 0 ? 0.45f : 0.28f);
                lines[i] = line;
            }

            Image portrait = Plain(Box("Portrait", band, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330f, 30f), new Vector2(430f, 430f)), null);
            Text sub = AddText(Box("Sub", band, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-90f, 62f), new Vector2(700f, 50f)), 36, TextAnchor.MiddleLeft);
            sub.color = UiPalette.HudGold;
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            Localize(sub, "hud.ultimate");
            Text name = AddText(Box("Name", band, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-90f, -12f), new Vector2(780f, 110f)), 86, TextAnchor.MiddleLeft);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            band.gameObject.SetActive(false);

            RectTransform banner = Box("Banner", holder, new Vector2(0.5f, 0.745f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 112f));
            CanvasGroup bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false;
            bannerGroup.interactable = false;
            Image bannerGlow = Plain(Box("Glow", banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 300f)), UiSkin.Hd("hd_glow"));
            bannerGlow.preserveAspect = false;
            UiSkin.Sliced(Plain(Inset("Ribbon", banner, 0f, 0f, 0f, 0f), null), UiSkin.Ribbon);
            Text bannerName = AddText(Inset("Name", banner, 50f, 30f, 50f, 6f), 50, TextAnchor.MiddleCenter);
            bannerName.horizontalOverflow = HorizontalWrapMode.Overflow;
            bannerName.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.ButtonText(bannerName, Tone.Orange);
            banner.gameObject.SetActive(false);

            foreach (Graphic g in holder.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            var so = new SerializedObject(cutIn);
            so.FindProperty("_dim").objectReferenceValue = dim;
            so.FindProperty("_band").objectReferenceValue = band;
            so.FindProperty("_bandAccent").objectReferenceValue = accent;
            so.FindProperty("_portrait").objectReferenceValue = portrait;
            so.FindProperty("_name").objectReferenceValue = name;
            SetArray(so, "_lines", lines);
            SetArray(so, "_jobArts", JobArts());
            so.FindProperty("_banner").objectReferenceValue = banner;
            so.FindProperty("_bannerGroup").objectReferenceValue = bannerGroup;
            so.FindProperty("_bannerAccent").objectReferenceValue = bannerGlow;
            so.FindProperty("_bannerName").objectReferenceValue = bannerName;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>E8-09 gold punch on the HUD gold label; toast, skill flash and skill-name labels for CombatFx.</summary>
        private static void WireJuice(GameObject hud, ToastQueue toast, ScreenFlash flash)
        {
            BattleHud battleHud = Object.FindObjectOfType<BattleHud>();
            if (battleHud != null)
            {
                var so = new SerializedObject(battleHud);
                var gold = so.FindProperty("_goldText").objectReferenceValue as Text;
                if (gold != null)
                {
                    UiPunch punch = gold.GetComponent<UiPunch>();
                    if (punch == null) punch = gold.gameObject.AddComponent<UiPunch>();
                    so.FindProperty("_goldPunch").objectReferenceValue = punch;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            CombatFx fx = Object.FindObjectOfType<CombatFx>();
            if (fx != null)
            {
                var so = new SerializedObject(fx);
                so.FindProperty("_toast").objectReferenceValue = toast;
                // D-153: the tier-opening ribbon; D-179: the advancement ceremony.
                so.FindProperty("_cutIn").objectReferenceValue = hud.GetComponentInChildren<SkillCutIn>(true);
                so.FindProperty("_advanceFx").objectReferenceValue = hud.GetComponentInChildren<JobAdvanceFx>(true);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // D-146: the skill layer reaches the screen flash, the name labels and the cut-in band.
            SkillFx skillFx = Object.FindObjectOfType<SkillFx>();
            if (skillFx != null)
            {
                var so = new SerializedObject(skillFx);
                so.FindProperty("_flash").objectReferenceValue = flash;
                so.FindProperty("_labels").objectReferenceValue = hud.GetComponentInChildren<DamageTextPool>(true);
                so.FindProperty("_cutIn").objectReferenceValue = hud.GetComponentInChildren<SkillCutIn>(true);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// D-171 reward feedback layer (RewardFx): its own canvas over every popup and under the toast, a pool of 32
        /// flying icons, 6 "+N" labels and a UI particle burst. Gold and gems fly to the top bar numbers, tickets to the
        /// summon tab, stones to the character tab. Every scene component with a <c>_rewardFx</c> field gets it.
        /// </summary>
        private static void BuildRewardFx(GameObject hud, RectTransform root, ScreenFlash flash)
        {
            RectTransform layer = Rect(RewardFxName, hud.transform, 0f, 0f, 1f, 1f);
            Canvas canvas = layer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            Canvas hudCanvas = hud.GetComponent<Canvas>();
            canvas.sortingOrder = (hudCanvas != null ? hudCanvas.sortingOrder : 0) + 15;

            RectTransform burstRect = Rect("Burst", layer, 0f, 0f, 1f, 1f);
            UiBurst burst = burstRect.gameObject.AddComponent<UiBurst>();
            var particles = new Image[18];
            Sprite dot = UiSkin.Hd("hd_glow");
            for (int i = 0; i < particles.Length; i++)
            {
                RectTransform p = Rect("P" + i, burstRect, 0.5f, 0.5f, 0.5f, 0.5f);
                p.sizeDelta = i % 3 == 0 ? new Vector2(30f, 30f) : new Vector2(18f, 18f);
                particles[i] = p.gameObject.AddComponent<Image>();
                particles[i].sprite = dot;
                particles[i].raycastTarget = false;
            }

            var burstSo = new SerializedObject(burst);
            SetArray(burstSo, "_particles", particles);
            burstSo.FindProperty("_speedMin").floatValue = 260f;
            burstSo.FindProperty("_speedMax").floatValue = 620f;
            burstSo.ApplyModifiedPropertiesWithoutUndo();

            var icons = new Image[32];
            for (int i = 0; i < icons.Length; i++)
            {
                RectTransform r = Rect("Icon" + i, layer, 0.5f, 0.5f, 0.5f, 0.5f);
                r.sizeDelta = new Vector2(76f, 76f);
                icons[i] = r.gameObject.AddComponent<Image>();
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = false;
            }

            var labels = new Text[6];
            for (int i = 0; i < labels.Length; i++)
            {
                RectTransform r = Rect("Label" + i, layer, 0.5f, 0.5f, 0.5f, 0.5f);
                r.sizeDelta = new Vector2(520f, 80f);
                labels[i] = AddText(r, 54, TextAnchor.MiddleCenter);
                labels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // Targets: the top bar numbers and two tab icons, each with a punch.
            RectTransform gold = null, gem = null;
            UiPunch goldPunch = null, gemPunch = null;
            BattleHud battleHud = Object.FindObjectOfType<BattleHud>();
            if (battleHud != null)
            {
                var hudSo = new SerializedObject(battleHud);
                var goldText = hudSo.FindProperty("_goldText").objectReferenceValue as Text;
                var gemText = hudSo.FindProperty("_gemText").objectReferenceValue as Text;
                if (goldText != null)
                {
                    gold = goldText.rectTransform;
                    goldPunch = goldText.GetComponent<UiPunch>();
                    if (goldPunch == null) goldPunch = goldText.gameObject.AddComponent<UiPunch>();
                }

                if (gemText != null)
                {
                    gem = gemText.rectTransform;
                    gemPunch = gemText.GetComponent<UiPunch>();
                    if (gemPunch == null) gemPunch = gemText.gameObject.AddComponent<UiPunch>();
                }
            }

            var summonTab = root.Find("TabBar/Tab2/Icon") as RectTransform;
            var heroTab = root.Find("TabBar/Tab0/Icon") as RectTransform;
            var skillTab = root.Find("TabBar/Tab3/Icon") as RectTransform;

            RewardFx fx = layer.gameObject.AddComponent<RewardFx>();
            var so = new SerializedObject(fx);
            SetArray(so, "_icons", icons);
            SetArray(so, "_labels", labels);
            SetArray(so, "_sprites", new[] { UiSkin.Icon("coin"), UiSkin.Icon("gem"), UiSkin.Icon("ticket"), UiSkin.Icon("stone"), UiSkin.Icon("awaken") });
            SetArray(so, "_targets", new[] { gold, gem, summonTab, heroTab, skillTab });
            SetArray(so, "_punches", new[]
            {
                goldPunch, gemPunch, summonTab != null ? summonTab.GetComponent<UiPunch>() : null, heroTab != null ? heroTab.GetComponent<UiPunch>() : null,
                skillTab != null ? skillTab.GetComponent<UiPunch>() : null,
            });
            SerializedProperty colors = so.FindProperty("_colors");
            colors.arraySize = 5;
            colors.GetArrayElementAtIndex(0).colorValue = UiPalette.HudGold;
            colors.GetArrayElementAtIndex(1).colorValue = new Color(0.55f, 0.88f, 1f);
            colors.GetArrayElementAtIndex(2).colorValue = new Color(1f, 0.72f, 0.95f);
            colors.GetArrayElementAtIndex(3).colorValue = new Color(1f, 0.66f, 0.32f);
            colors.GetArrayElementAtIndex(4).colorValue = new Color(0.82f, 0.6f, 1f);
            so.FindProperty("_burst").objectReferenceValue = burst;
            so.FindProperty("_flash").objectReferenceValue = flash;
            so.FindProperty("_cutIn").objectReferenceValue = hud.GetComponentInChildren<SkillCutIn>(true);
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (MonoBehaviour behaviour in Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                var target = new SerializedObject(behaviour);
                SerializedProperty field = target.FindProperty("_rewardFx");
                if (field == null) continue;
                field.objectReferenceValue = fx;
                target.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// E5-11 / E8-10 overlay, last sibling of the HUD so it covers everything: dim tap area, summon circle,
        /// 10 cards (the view lays them out), UI particles, skip button and close hint.
        /// </summary>
        private static GachaRevealView BuildGachaReveal(Transform hud, GachaPanelPresenter presenter)
        {
            RectTransform holder = Rect(RevealName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            GachaRevealView view = holder.gameObject.AddComponent<GachaRevealView>();

            RectTransform root = Rect("Root", holder, 0f, 0f, 1f, 1f);
            Image dim = root.gameObject.AddComponent<Image>();
            // Linear colour space: a 0.94 black still shows the battle at about a quarter brightness, so go near opaque.
            dim.color = new Color(0.03f, 0.015f, 0.08f, 0.985f);
            Button tap = root.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(tap.onClick, view.Tap);

            Image rays = Plain(Box("Glow", root, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 1100f)), UiSkin.Hd("hd_glow"));
            rays.color = new Color(0.55f, 0.35f, 1f, 0.35f);

            RectTransform circle = Rect("Circle", root, 0.5f, 0.55f, 0.5f, 0.55f);
            circle.sizeDelta = new Vector2(720f, 720f);
            Image circleImage = circle.gameObject.AddComponent<Image>();
            circleImage.sprite = UiSkin.Hd("hd_summon_circle");
            circleImage.color = new Color(0.8f, 0.68f, 1f, 1f);
            circleImage.raycastTarget = false;

            RectTransform area = Rect("Cards", root, 0.02f, 0.3f, 0.98f, 0.8f);
            Sprite back = UiSkin.Hd("hd9_cardback");
            Sprite face = UiSkin.Hd("hd9_cardface");
            var cards = new GachaCard[10];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(area, i, back, face);

            // D-172: the bulk grid (10 x 10 small tiles in the card area, so the shake moves it too) and its count line.
            var tiles = new GachaTile[BulkTiles];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = BuildTile(area, i);
            Text summary = MakeText("BulkSummary", root, 0.03f, 0.805f, 0.97f, 0.9f, "", 34, TextAnchor.MiddleCenter);
            summary.supportRichText = true;
            summary.horizontalOverflow = HorizontalWrapMode.Wrap;
            summary.verticalOverflow = VerticalWrapMode.Overflow;
            summary.gameObject.SetActive(false);

            RectTransform burstRect = Rect("Burst", root, 0f, 0f, 1f, 1f);
            UiBurst burst = burstRect.gameObject.AddComponent<UiBurst>();
            var particles = new Image[BurstParticles];
            Sprite dot = UiSkin.Hd("hd_glow");
            for (int i = 0; i < BurstParticles; i++)
            {
                RectTransform p = Rect("P" + i, burstRect, 0.5f, 0.5f, 0.5f, 0.5f);
                p.sizeDelta = i % 3 == 0 ? new Vector2(34f, 34f) : new Vector2(22f, 22f);
                particles[i] = p.gameObject.AddComponent<Image>();
                particles[i].sprite = dot;
                particles[i].raycastTarget = false;
            }

            var burstSo = new SerializedObject(burst);
            SetArray(burstSo, "_particles", particles);
            burstSo.ApplyModifiedPropertiesWithoutUndo();

            Button skip = MakeButton("Skip", root, 0.28f, 0.17f, 0.72f, 0.24f, "", 34, out Text skipLabel, Tone.Gray);
            Localize(skipLabel, "gacha.skip");
            UnityEventTools.AddPersistentListener(skip.onClick, view.SkipAll);
            Text hint = MakeText("CloseHint", root, 0.1f, 0.18f, 0.9f, 0.24f, "", 36, TextAnchor.MiddleCenter);
            hint.gameObject.AddComponent<UiPulse>();
            Localize(hint, "gacha.tap_close");

            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_circle").objectReferenceValue = circle;
            so.FindProperty("_circleImage").objectReferenceValue = circleImage;
            so.FindProperty("_cardArea").objectReferenceValue = area;
            SetArray(so, "_cards", cards);
            SetArray(so, "_tiles", tiles);
            so.FindProperty("_frames").objectReferenceValue = _gradeFrames;
            so.FindProperty("_summary").objectReferenceValue = summary;
            so.FindProperty("_burst").objectReferenceValue = burst;
            so.FindProperty("_skipButton").objectReferenceValue = skip.gameObject;
            so.FindProperty("_closeHint").objectReferenceValue = hint.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);

            if (presenter != null)
            {
                var presenterSo = new SerializedObject(presenter);
                presenterSo.FindProperty("_reveal").objectReferenceValue = view;
                presenterSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return view;
        }

        private const int BulkTiles = 100;

        /// <summary>D-172: one cell of the bulk reveal grid (10 columns): grade frame, icon, NEW mark.</summary>
        private static GachaTile BuildTile(RectTransform area, int index)
        {
            int col = index % 10;
            int row = index / 10;
            RectTransform rect = Rect("Tile" + index, area, col / 10f, 1f - (row + 1) / 10f, (col + 1) / 10f, 1f - row / 10f);
            rect.offsetMin = new Vector2(4f, 4f);
            rect.offsetMax = new Vector2(-4f, -4f);
            Image frame = rect.gameObject.AddComponent<Image>();
            UiSkin.Sliced(frame, UiSkin.GradeFrame(SoloHero.Core.Gacha.GearGrade.Common), 1.6f);
            frame.raycastTarget = false;
            Image icon = Plain(Inset("Icon", rect, 12f, 12f, 12f, 12f), null);
            icon.enabled = false;
            Text mark = MakeText("New", rect, -0.05f, 0.66f, 0.7f, 1.06f, "NEW", 20, TextAnchor.UpperLeft);
            mark.color = new Color(1f, 0.88f, 0.3f, 1f);
            mark.horizontalOverflow = HorizontalWrapMode.Overflow;
            mark.gameObject.SetActive(false);
            rect.gameObject.AddComponent<UiPunch>();
            GachaTile tile = rect.gameObject.AddComponent<GachaTile>();
            var so = new SerializedObject(tile);
            so.FindProperty("_frame").objectReferenceValue = frame;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_newMark").objectReferenceValue = mark.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            rect.gameObject.SetActive(false);
            return tile;
        }

        private static GachaCard BuildCard(RectTransform area, int index, Sprite back, Sprite face)
        {
            RectTransform rect = Rect("Card" + index, area, 0f, 0f, 0.2f, 0.4f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = back;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            RectTransform emblem = Box("Emblem", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
            Plain(emblem, UiSkin.Hd("hd_card_emblem"));
            Text grade = MakeText("Grade", rect, 0.04f, 0.76f, 0.96f, 0.95f, "", 30, TextAnchor.MiddleCenter);
            RectTransform iconRect = Rect("Icon", rect, 0.18f, 0.4f, 0.82f, 0.76f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            Text slot = MakeText("Slot", rect, 0.04f, 0.22f, 0.96f, 0.4f, "", 28, TextAnchor.MiddleCenter);
            Text note = MakeText("Note", rect, 0.04f, 0.04f, 0.96f, 0.22f, "", 22, TextAnchor.MiddleCenter);
            foreach (Text t in new[] { grade, slot, note })
            {
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
            }

            rect.gameObject.AddComponent<UiPunch>();
            GachaCard card = rect.gameObject.AddComponent<GachaCard>();
            var so = new SerializedObject(card);
            so.FindProperty("_image").objectReferenceValue = image;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_grade").objectReferenceValue = grade;
            so.FindProperty("_slot").objectReferenceValue = slot;
            so.FindProperty("_note").objectReferenceValue = note;
            so.FindProperty("_back").objectReferenceValue = back;
            so.FindProperty("_face").objectReferenceValue = face;
            so.FindProperty("_emblem").objectReferenceValue = emblem.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            rect.gameObject.SetActive(false);
            return card;
        }

        /// <summary>
        /// D-089 settings window over everything (dim + framed box), opened from the right menu rail. The presenter
        /// lives on the always-active holder; the window and the credits overlay are its children. D-134: an account
        /// button next to the credits opens the account window.
        /// </summary>
        private static SettingsPresenter BuildSettings(Transform hud, ToastQueue toast)
        {
            RectTransform holder = Rect(SettingsWindowName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            SettingsPresenter presenter = holder.gameObject.AddComponent<SettingsPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(960f, 760f + (SettingKeys.Length - 4) * 116f), "settings.title", presenter.CloseWindow, out RectTransform window);

            var states = new Text[SettingKeys.Length];
            var images = new Image[SettingKeys.Length];
            for (int i = 0; i < SettingKeys.Length; i++)
            {
                RectTransform row = TopBand("Row" + i, box, 96f + i * 116f, 104f, 44f, 44f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                Text rowLabel = InkText(Inset("Label", row, 28f, 4f, 300f, 0f), 36, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                rowLabel.verticalOverflow = VerticalWrapMode.Overflow;
                Localize(rowLabel, SettingKeys[i]);
                Button toggle = MakeButton("Toggle", row, 1f, 0f, 1f, 1f, "", 32, out states[i], Tone.Green);
                var toggleRect = (RectTransform)toggle.transform;
                toggleRect.offsetMin = new Vector2(-232f, 14f);
                toggleRect.offsetMax = new Vector2(-16f, -12f);
                images[i] = toggle.GetComponent<Image>();
                UnityEventTools.AddIntPersistentListener(toggle.onClick, presenter.Toggle, i);
            }

            // Two buttons along the bottom: the D-134 account window and the credits.
            Button account = MakeButton("Account", box, 0.5f, 0f, 0.5f, 0f, "", 34, out Text accountLabel, Tone.Blue);
            Place((RectTransform)account.transform, new Vector2(0.5f, 0f), new Vector2(-196f, 44f), new Vector2(360f, 92f));
            Localize(accountLabel, "settings.account");
            UnityEventTools.AddPersistentListener(account.onClick, presenter.OpenAccount);
            Button credits = MakeButton("Credits", box, 0.5f, 0f, 0.5f, 0f, "", 34, out Text creditsLabel, Tone.Gray);
            Place((RectTransform)credits.transform, new Vector2(0.5f, 0f), new Vector2(196f, 44f), new Vector2(360f, 92f));
            Localize(creditsLabel, "settings.credits");
            UnityEventTools.AddPersistentListener(credits.onClick, presenter.OpenCredits);
            AccountPresenter accountWindow = BuildAccount(hud, toast);

            // Credits: a scrollable text window over everything.
            RectTransform creditsHolder = Rect(SettingsPopupName, hud, 0f, 0f, 1f, 1f);
            creditsHolder.SetAsLastSibling();
            RectTransform creditsBox = PopupWindow(creditsHolder, new Vector2(980f, 1560f), "settings.credits", presenter.CloseCredits, out RectTransform creditsPopup);
            // The credits popup is the holder itself (the presenter toggles it); its dim lives on the inner popup.
            RectTransform viewport = Inset("Viewport", creditsBox, 48f, 48f, 48f, 96f);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image viewportHit = viewport.gameObject.AddComponent<Image>();
            viewportHit.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = Rect("Content", viewport, 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            Text creditsText = content.gameObject.AddComponent<Text>();
            creditsText.font = _font;
            creditsText.fontSize = 26;
            creditsText.color = UiPalette.Ink;
            creditsText.alignment = TextAnchor.UpperLeft;
            creditsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            creditsText.verticalOverflow = VerticalWrapMode.Overflow;
            creditsText.raycastTarget = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            creditsPopup.gameObject.SetActive(true);
            creditsHolder.gameObject.SetActive(false);

            var so = new SerializedObject(presenter);
            so.FindProperty("_window").objectReferenceValue = window.gameObject;
            SetArray(so, "_stateTexts", states);
            SetArray(so, "_stateImages", images);
            so.FindProperty("_creditsPopup").objectReferenceValue = creditsHolder.gameObject;
            so.FindProperty("_creditsText").objectReferenceValue = creditsText;
            so.FindProperty("_credits").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsPath);
            so.FindProperty("_onSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Green);
            so.FindProperty("_offSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Gray);
            so.FindProperty("_account").objectReferenceValue = accountWindow;
            so.ApplyModifiedPropertiesWithoutUndo();
            window.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-134 account window over the settings: account id (copy), device transfer (issue and copy a 24 h code, or
        /// enter one), the consent choices (D-188), privacy options (D-135, shown only where UMP asks) and deleting all
        /// data, plus a confirm box for taking a transfer and deleting. The presenter sits on the always-active holder;
        /// the window and the confirm box are its children.
        /// </summary>
        private static AccountPresenter BuildAccount(Transform hud, ToastQueue toast)
        {
            RectTransform holder = Rect(AccountPopupName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            AccountPresenter presenter = holder.gameObject.AddComponent<AccountPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(980f, 1220f), "account.title", presenter.Close, out RectTransform window);

            Text idLabel = InkText(TopBand("IdLabel", box, 96f, 48f, 56f, 56f), 34, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            Localize(idLabel, "account.id");
            RectTransform idCard = TopBand("IdCard", box, 150f, 100f, 44f, 44f);
            Image idCardImage = idCard.gameObject.AddComponent<Image>();
            UiSkin.Sliced(idCardImage, UiSkin.Card);
            idCardImage.raycastTarget = false;
            Text idText = InkText(Inset("Id", idCard, 24f, 6f, 226f, 6f), 26, TextAnchor.MiddleLeft, UiPalette.Ink);
            idText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button copyId = MakeButton("CopyId", idCard, 1f, 0f, 1f, 1f, "", 30, out Text copyIdLabel, Tone.Blue);
            var copyIdRect = (RectTransform)copyId.transform;
            copyIdRect.offsetMin = new Vector2(-202f, 12f);
            copyIdRect.offsetMax = new Vector2(-14f, -10f);
            Localize(copyIdLabel, "account.copy");
            UnityEventTools.AddPersistentListener(copyId.onClick, presenter.CopyId);

            Text transferLabel = InkText(TopBand("TransferLabel", box, 280f, 48f, 56f, 56f), 34, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            Localize(transferLabel, "account.transfer");
            Text note = InkText(TopBand("Note", box, 332f, 96f, 56f, 56f), 26, TextAnchor.UpperLeft, UiPalette.InkMuted);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            note.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform codeCard = TopBand("CodeCard", box, 436f, 110f, 44f, 44f);
            Image codeCardImage = codeCard.gameObject.AddComponent<Image>();
            UiSkin.Sliced(codeCardImage, UiSkin.Card);
            codeCardImage.raycastTarget = false;
            Text codeText = InkText(Inset("Code", codeCard, 16f, 6f, 16f, 6f), 52, TextAnchor.MiddleCenter, UiPalette.InkBlue);

            RectTransform issueRow = TopBand("IssueRow", box, 566f, 100f, 44f, 44f);
            Button issue = MakeButton("Issue", issueRow, 0f, 0f, 0.62f, 1f, "", 34, out Text issueLabel, Tone.Green);
            ((RectTransform)issue.transform).offsetMax = new Vector2(-8f, 0f);
            Localize(issueLabel, "account.issue");
            UnityEventTools.AddPersistentListener(issue.onClick, presenter.IssueCode);
            Button copyCode = MakeButton("CopyCode", issueRow, 0.62f, 0f, 1f, 1f, "", 34, out Text copyCodeLabel, Tone.Blue);
            ((RectTransform)copyCode.transform).offsetMin = new Vector2(8f, 0f);
            Localize(copyCodeLabel, "account.copy");
            UnityEventTools.AddPersistentListener(copyCode.onClick, presenter.CopyCode);

            RectTransform inputRow = TopBand("InputRow", box, 690f, 100f, 44f, 44f);
            RectTransform field = Rect("Field", inputRow, 0f, 0f, 0.62f, 1f);
            field.offsetMax = new Vector2(-8f, 0f);
            Image fieldImage = field.gameObject.AddComponent<Image>();
            UiSkin.Sliced(fieldImage, UiSkin.Inset);
            InputField input = field.gameObject.AddComponent<InputField>();
            Text inputText = InkText(Inset("Text", field, 24f, 8f, 24f, 8f), 38, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            inputText.supportRichText = false;
            Text placeholder = InkText(Inset("Placeholder", field, 24f, 8f, 24f, 8f), 30, TextAnchor.MiddleLeft, UiPalette.InkFaint);
            Localize(placeholder, "account.code_hint");
            input.textComponent = inputText;
            input.placeholder = placeholder;
            input.targetGraphic = fieldImage;
            input.characterLimit = 16;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            Button redeem = MakeButton("Redeem", inputRow, 0.62f, 0f, 1f, 1f, "", 34, out Text redeemLabel, Tone.Orange);
            ((RectTransform)redeem.transform).offsetMin = new Vector2(8f, 0f);
            Localize(redeemLabel, "account.redeem");
            UnityEventTools.AddPersistentListener(redeem.onClick, presenter.RedeemCode);

            // D-188: the consent screen again, to change what was optional there.
            RectTransform consentBand = TopBand("ConsentBand", box, 824f, 96f, 44f, 44f);
            Button consent = MakeButton("Consent", consentBand, 0f, 0f, 1f, 1f, "", 32, out Text consentLabel, Tone.Blue);
            Localize(consentLabel, "account.consent");
            UnityEventTools.AddPersistentListener(consent.onClick, presenter.OpenConsent);

            RectTransform privacyBand = TopBand("PrivacyBand", box, 936f, 96f, 44f, 44f);
            Button privacy = MakeButton("Privacy", privacyBand, 0f, 0f, 1f, 1f, "", 32, out Text privacyLabel, Tone.Gray);
            Localize(privacyLabel, "account.privacy");
            UnityEventTools.AddPersistentListener(privacy.onClick, presenter.ShowPrivacyOptions);

            Button delete = MakeButton("Delete", box, 0.5f, 0f, 0.5f, 0f, "", 34, out Text deleteLabel, Tone.Red);
            Place((RectTransform)delete.transform, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(560f, 100f));
            Localize(deleteLabel, "account.delete");
            UnityEventTools.AddPersistentListener(delete.onClick, presenter.AskDelete);

            RectTransform confirmBox = PopupWindow(holder, new Vector2(900f, 660f), null, presenter.ConfirmNo, out RectTransform confirm);
            confirm.name = "Confirm";
            Text confirmTitle = InkText(TopBand("Title", confirmBox, 64f, 80f, 48f, 48f), 42, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            Text confirmBody = InkText(TopBand("Body", confirmBox, 160f, 280f, 60f, 60f), 30, TextAnchor.UpperCenter, UiPalette.Ink);
            confirmBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            confirmBody.verticalOverflow = VerticalWrapMode.Overflow;
            Button no = MakeButton("No", confirmBox, 0f, 0f, 0.5f, 0f, "", 38, out Text noLabel, Tone.Gray);
            var noRect = (RectTransform)no.transform;
            noRect.pivot = new Vector2(0.5f, 0f);
            noRect.offsetMin = new Vector2(52f, 50f);
            noRect.offsetMax = new Vector2(-12f, 154f);
            Localize(noLabel, "account.cancel");
            UnityEventTools.AddPersistentListener(no.onClick, presenter.ConfirmNo);
            Button yes = MakeButton("Yes", confirmBox, 0.5f, 0f, 1f, 0f, "", 38, out Text yesLabel, Tone.Red);
            var yesRect = (RectTransform)yes.transform;
            yesRect.pivot = new Vector2(0.5f, 0f);
            yesRect.offsetMin = new Vector2(12f, 50f);
            yesRect.offsetMax = new Vector2(-52f, 154f);
            Localize(yesLabel, "account.confirm");
            UnityEventTools.AddPersistentListener(yes.onClick, presenter.ConfirmYes);

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = window.gameObject;
            so.FindProperty("_idText").objectReferenceValue = idText;
            so.FindProperty("_codeText").objectReferenceValue = codeText;
            so.FindProperty("_codeNote").objectReferenceValue = note;
            so.FindProperty("_codeInput").objectReferenceValue = input;
            SetArray(so, "_actions", new[] { copyId, issue, copyCode, redeem, delete });
            so.FindProperty("_privacyButton").objectReferenceValue = privacyBand.gameObject;
            so.FindProperty("_confirm").objectReferenceValue = confirm.gameObject;
            so.FindProperty("_confirmTitle").objectReferenceValue = confirmTitle;
            so.FindProperty("_confirmBody").objectReferenceValue = confirmBody;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();
            privacyBand.gameObject.SetActive(false);
            window.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// E7-01: portrait layout scales by width (1080 reference) so tall 19.5:9 / 20:9 screens never push UI past
        /// the sides; anchors are ratios, so every region keeps its share of the height.
        /// </summary>
        private static void MatchWidth(GameObject canvas)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referencePixelsPerUnit = 100f;
            EditorUtility.SetDirty(scaler);
        }

        /// <summary>
        /// E7-02: every HUD control goes into a SafeArea container fitted to Screen.safeArea; full-screen layers
        /// (damage numbers, gacha reveal, settings, quit confirm) stay outside so their dims cover the whole screen.
        /// </summary>
        private static void WrapSafeArea(Transform hud)
        {
            var outside = new[] { DamageLayerName, RevealName, SettingsPopupName, SettingsWindowName, AccountPopupName, QuitPopupName, StageSelectName, DailyName, DungeonName, PetName, AchievementName, TowerName, RaidName, ShopName, EventName, PassName, CollectionName, JobName, JobPreviewName, JobFxName, BossIntroName, FlashName, CutInName };
            RectTransform safe = Rect(SafeAreaName, hud, 0f, 0f, 1f, 1f);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var move = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in hud)
            {
                if (child == safe || System.Array.IndexOf(outside, child.name) >= 0) continue;
                move.Add(child);
            }

            foreach (Transform child in move) child.SetParent(safe, false);
            safe.SetAsFirstSibling();
        }

        /// <summary>Undo <see cref="WrapSafeArea"/> so the rebuild finds its children by name directly under the HUD.</summary>
        private static void UnwrapSafeArea(Transform hud)
        {
            Transform safe = hud.Find(SafeAreaName);
            if (safe == null) return;
            int index = safe.GetSiblingIndex();
            var children = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in safe) children.Add(child);
            foreach (Transform child in children)
            {
                child.SetParent(hud, false);
                child.SetSiblingIndex(index++);
            }

            Object.DestroyImmediate(safe.gameObject);
        }

        /// <summary>GDD boss rule 12 / E7-11: dim + banner with the chapter's boss name during BossIntro.</summary>
        private static void BuildBossIntro(Transform hud, CombatSession session)
        {
            RectTransform holder = Rect(BossIntroName, hud, 0f, 0f, 1f, 1f);
            CanvasGroup group = holder.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            Image dim = Rect("Dim", holder, 0f, 0f, 1f, 1f).gameObject.AddComponent<Image>();
            dim.color = new Color(0.05f, 0f, 0.05f, 0.62f);
            dim.raycastTarget = false;
            RectTransform strip = Rect("Banner", holder, 0f, 0.62f, 1f, 0.62f);
            strip.offsetMin = new Vector2(-30f, -10f);
            strip.offsetMax = new Vector2(30f, 200f);
            Image stripImage = strip.gameObject.AddComponent<Image>();
            UiSkin.Sliced(stripImage, UiSkin.Hd("hd9_bossband"));
            stripImage.raycastTarget = false;
            Image skull = FixedIcon(strip, "skull", new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), 80f);
            skull.name = "Skull";
            Text chapter = MakeText("Chapter", strip, 0f, 0.55f, 1f, 0.9f, "", 36, TextAnchor.MiddleCenter);
            UiSkin.ButtonText(chapter, Tone.Red);
            chapter.color = new Color(1f, 0.88f, 0.84f, 1f);
            Text name = MakeText("Name", strip, 0f, 0.08f, 1f, 0.58f, "", 64, TextAnchor.MiddleCenter);
            UiSkin.ButtonText(name, Tone.Red);
            name.color = UiPalette.HudGold;

            BossIntroBanner banner = holder.gameObject.AddComponent<BossIntroBanner>();
            var so = new SerializedObject(banner);
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_group").objectReferenceValue = group;
            so.FindProperty("_chapterText").objectReferenceValue = chapter;
            so.FindProperty("_nameText").objectReferenceValue = name;
            Text rec = MakeText("Rec", strip, 0f, -0.42f, 1f, 0f, "", 36, TextAnchor.MiddleCenter);
            UiSkin.ButtonText(rec, Tone.Red);
            rec.color = new Color(1f, 0.92f, 0.86f, 1f);
            so.FindProperty("_recText").objectReferenceValue = rec;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>E3-09: the stage plate opens a one-chapter sheet of 10 stage buttons (D-072: bosses are not farmable).</summary>
        private static StageSelectPresenter BuildStageSelect(Transform hud, CombatSession session)
        {
            RectTransform holder = Rect(StageSelectName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            StageSelectPresenter presenter = holder.gameObject.AddComponent<StageSelectPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(980f, 620f), "stage.title", presenter.Close, out RectTransform popup);

            RectTransform nav = TopBand("Nav", box, 100f, 96f, 60f, 60f);
            Button prev = MakeButton("Prev", nav, 0f, 0f, 0f, 1f, "", 40, out _, Tone.Blue);
            Place((RectTransform)prev.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(120f, 92f));
            Image prevIcon = FixedIcon(prev.transform, "next", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 56f);
            prevIcon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Text chapter = InkText(Inset("Chapter", nav, 130f, 0f, 130f, 0f), 46, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            Button next = MakeButton("Next", nav, 1f, 0f, 1f, 1f, "", 40, out _, Tone.Blue);
            Place((RectTransform)next.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(120f, 92f));
            FixedIcon(next.transform, "next", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 56f);
            UnityEventTools.AddPersistentListener(prev.onClick, presenter.PrevChapter);
            UnityEventTools.AddPersistentListener(next.onClick, presenter.NextChapter);

            RectTransform grid = Inset("Stages", box, 50f, 60f, 50f, 214f);
            var buttons = new Button[10];
            var labels = new Text[10];
            for (int i = 0; i < 10; i++)
            {
                int col = i % 5;
                int row = i / 5;
                buttons[i] = MakeButton("Stage" + i, grid, col / 5f, 1f - (row + 1) * 0.5f, (col + 1) / 5f, 1f - row * 0.5f, "", 34, out labels[i], Tone.Blue);
                var rect = (RectTransform)buttons[i].transform;
                rect.offsetMin = new Vector2(8f, 10f);
                rect.offsetMax = new Vector2(-8f, -10f);
                UnityEventTools.AddIntPersistentListener(buttons[i].onClick, presenter.Pick, i);
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_chapterText").objectReferenceValue = chapter;
            SetArray(so, "_stageButtons", buttons);
            SetArray(so, "_stageLabels", labels);
            so.FindProperty("_prev").objectReferenceValue = prev;
            so.FindProperty("_next").objectReferenceValue = next;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_normalSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Blue);
            so.FindProperty("_currentSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Gold);
            so.FindProperty("_bossSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Red);
            so.FindProperty("_lockedSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Gray);
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);

            // The stage plate in the HUD opens the sheet (GDD: tap the stage bar).
            BattleHud battleHud = Object.FindObjectOfType<BattleHud>();
            var stageText = battleHud != null ? new SerializedObject(battleHud).FindProperty("_stageText").objectReferenceValue as Text : null;
            if (stageText != null)
            {
                Button oldButton = stageText.GetComponent<Button>();
                if (oldButton != null) Object.DestroyImmediate(oldButton);
                stageText.raycastTarget = true;
                Button open = stageText.gameObject.AddComponent<Button>();
                open.transition = Selectable.Transition.None;
                open.targetGraphic = stageText;
                UnityEventTools.AddPersistentListener(open.onClick, presenter.Open);
            }

            return presenter;
        }

        /// <summary>E7-14: back key router and the quit confirm popup (last sibling, above every other layer).</summary>
        private static void BuildBackKey(Transform hud, GachaRevealView reveal, SettingsPresenter settings, StageSelectPresenter stageSelect, PanelHost panels, DailyPresenter daily, DungeonPresenter dungeon, PetPresenter pet, AchievementPresenter achievements, TowerPresenter tower, RaidPresenter raid, ShopPresenter shop, JobPresenter job, EventPresenter events, PassPresenter pass, CollectionPresenter collection)
        {
            RectTransform holder = Rect(QuitPopupName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            BackKeyRouter router = holder.gameObject.AddComponent<BackKeyRouter>();
            RectTransform box = PopupWindow(holder, new Vector2(860f, 420f), null, router.CancelQuit, out RectTransform popup);
            Text title = InkText(TopBand("Title", box, 70f, 120f, 40f, 40f), 44, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            Localize(title, "quit.title");
            Button cancel = MakeButton("Cancel", box, 0f, 0f, 0.5f, 0f, "", 38, out Text cancelLabel, Tone.Gray);
            var cancelRect = (RectTransform)cancel.transform;
            cancelRect.pivot = new Vector2(0.5f, 0f);
            cancelRect.offsetMin = new Vector2(52f, 50f);
            cancelRect.offsetMax = new Vector2(-12f, 154f);
            Localize(cancelLabel, "quit.cancel");
            Button quit = MakeButton("Quit", box, 0.5f, 0f, 1f, 0f, "", 38, out Text quitLabel, Tone.Red);
            var quitRect = (RectTransform)quit.transform;
            quitRect.pivot = new Vector2(0.5f, 0f);
            quitRect.offsetMin = new Vector2(12f, 50f);
            quitRect.offsetMax = new Vector2(-52f, 154f);
            Localize(quitLabel, "quit.confirm");
            UnityEventTools.AddPersistentListener(cancel.onClick, router.CancelQuit);
            UnityEventTools.AddPersistentListener(quit.onClick, router.ConfirmQuit);

            var so = new SerializedObject(router);
            so.FindProperty("_reveal").objectReferenceValue = reveal;
            so.FindProperty("_settings").objectReferenceValue = settings;
            so.FindProperty("_stageSelect").objectReferenceValue = stageSelect;
            so.FindProperty("_daily").objectReferenceValue = daily;
            so.FindProperty("_dungeon").objectReferenceValue = dungeon;
            so.FindProperty("_pet").objectReferenceValue = pet;
            so.FindProperty("_achievements").objectReferenceValue = achievements;
            so.FindProperty("_pass").objectReferenceValue = pass;
            so.FindProperty("_collection").objectReferenceValue = collection;
            so.FindProperty("_tower").objectReferenceValue = tower;
            so.FindProperty("_raid").objectReferenceValue = raid;
            so.FindProperty("_shop").objectReferenceValue = shop;
            so.FindProperty("_job").objectReferenceValue = job;
            so.FindProperty("_events").objectReferenceValue = events;
            so.FindProperty("_panels").objectReferenceValue = panels;
            so.FindProperty("_quitConfirm").objectReferenceValue = popup.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
        }

        /// <summary>
        /// D-163 free season pass popup: season and time left, the pass level with its XP bar, how XP is earned, a 6 x 5
        /// grid of the level rewards and "claim all".
        /// </summary>
        private static PassPresenter BuildPass(Transform hud, ToastQueue toast)
        {
            RectTransform holder = Rect(PassName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            PassPresenter presenter = holder.gameObject.AddComponent<PassPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 1400f), "pass.title", presenter.Close, out RectTransform popup);

            Text season = InkText(TopBand("Season", box, 96f, 48f, 44f, 44f), 34, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            season.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text timeLeft = InkText(TopBand("TimeLeft", box, 96f, 48f, 44f, 44f), 28, TextAnchor.MiddleRight, UiPalette.InkMuted);
            timeLeft.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text level = InkText(TopBand("Level", box, 152f, 48f, 44f, 600f), 34, TextAnchor.MiddleLeft, UiPalette.InkGold);
            level.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform gauge = TopBand("Xp", box, 156f, 40f, 330f, 44f);
            RectTransform xpFill = Gauge(gauge, UiSkin.FillGold, UiSkin.GaugeLight);
            Text xpText = AddText(Inset("Count", gauge, 0f, 2f, 0f, 0f), 24, TextAnchor.MiddleCenter);
            xpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiSkin.ButtonText(xpText, Tone.Blue);
            Text howTo = InkText(TopBand("HowTo", box, 206f, 40f, 44f, 44f), 24, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            howTo.horizontalOverflow = HorizontalWrapMode.Overflow;

            int count = SoloHero.Core.Pass.PassCatalog.Levels;
            const int columns = 6;
            const float cellW = 145f;
            const float cellH = 180f;
            const float gap = 10f;
            var cells = new Image[count];
            var icons = new Image[count];
            var amounts = new Text[count];
            var checks = new GameObject[count];
            Sprite check = UiSkin.Icon("star");
            for (int i = 0; i < count; i++)
            {
                int col = i % columns;
                int row = i / columns;
                RectTransform cell = Box("Level" + (i + 1), box, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(40f + col * (cellW + gap), -(258f + row * (cellH + gap))), new Vector2(cellW, cellH));
                cells[i] = cell.gameObject.AddComponent<Image>();
                UiSkin.Sliced(cells[i], UiSkin.Card);
                cells[i].raycastTarget = false;
                Text label = InkText(TopBand("Label", cell, 8f, 32f, 0f, 0f), 26, TextAnchor.MiddleCenter, UiPalette.InkMuted);
                label.text = "Lv " + (i + 1);
                icons[i] = Plain(Box("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(64f, 64f)), null);
                amounts[i] = InkText(BottomBand("Amount", cell, 12f, 34f, 0f, 0f), 26, TextAnchor.MiddleCenter, UiPalette.InkTitle);
                amounts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform mark = Box("Done", cell, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(4f, 4f), new Vector2(44f, 44f));
                Plain(mark, check);
                mark.gameObject.SetActive(false);
                checks[i] = mark.gameObject;
            }

            Button all = MakeButton("ClaimAll", box, 0.5f, 0f, 0.5f, 0f, "", 34, out Text allLabel, Tone.Gold);
            Place((RectTransform)all.transform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(440f, 100f));
            Localize(allLabel, "pass.claim_all");
            TapGuardButton allGuard = all.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(allGuard.OnTap, presenter.ClaimAll);

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_season").objectReferenceValue = season;
            so.FindProperty("_timeLeft").objectReferenceValue = timeLeft;
            so.FindProperty("_level").objectReferenceValue = level;
            so.FindProperty("_xpFill").objectReferenceValue = xpFill;
            so.FindProperty("_xpText").objectReferenceValue = xpText;
            so.FindProperty("_howTo").objectReferenceValue = howTo;
            SetArray(so, "_cells", cells);
            SetArray(so, "_icons", icons);
            SetArray(so, "_amounts", amounts);
            SetArray(so, "_checks", checks);
            so.FindProperty("_claimAll").objectReferenceValue = allGuard;
            so.FindProperty("_gemIcon").objectReferenceValue = UiSkin.Icon("gem");
            so.FindProperty("_ticketIcon").objectReferenceValue = UiSkin.Icon("ticket");
            so.FindProperty("_stoneIcon").objectReferenceValue = UiSkin.Icon("stone");
            so.FindProperty("_coinIcon").objectReferenceValue = UiSkin.Icon("coin");
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-164 collection codex popup: the complete sets' total bonus, gear / pet / skill tabs and up to seven grade-set
        /// rows (name in the grade's ink, owned count on a bar, the set's stat, a mark once complete).
        /// </summary>
        private static CollectionPresenter BuildCollection(Transform hud)
        {
            RectTransform holder = Rect(CollectionName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            CollectionPresenter presenter = holder.gameObject.AddComponent<CollectionPresenter>();
            const int rows = 7;
            const float rowStep = 116f;
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 260f + rows * rowStep + 40f), "collection.title", presenter.Close, out RectTransform popup);

            Text summary = InkText(TopBand("Summary", box, 88f, 80f, 44f, 44f), 28, TextAnchor.MiddleCenter, UiPalette.InkGold);
            summary.horizontalOverflow = HorizontalWrapMode.Wrap;
            summary.verticalOverflow = VerticalWrapMode.Overflow;
            string[] tabKeys = { "collection.tab_gear", "collection.tab_pet", "collection.tab_skill" };
            var tabs = new Image[tabKeys.Length];
            for (int t = 0; t < tabKeys.Length; t++)
            {
                Button tab = MakeButton("Tab" + t, box, 0f, 1f, 0f, 1f, "", 30, out Text tabLabel, Tone.Gold);
                Place((RectTransform)tab.transform, new Vector2(0f, 1f), new Vector2(40f + t * 260f, -210f), new Vector2(250f, 64f));
                Localize(tabLabel, tabKeys[t]);
                UnityEventTools.AddIntPersistentListener(tab.onClick, presenter.ShowTab, t);
                tabs[t] = tab.GetComponent<Image>();
            }

            var rowObjects = new GameObject[rows];
            var cards = new Image[rows];
            var names = new Text[rows];
            var counts = new Text[rows];
            var fills = new RectTransform[rows];
            var bonuses = new Text[rows];
            var marks = new GameObject[rows];
            Sprite done = UiSkin.Icon("star");
            for (int i = 0; i < rows; i++)
            {
                RectTransform row = TopBand("Row" + i, box, 260f + i * rowStep, rowStep - 10f, 34f, 34f);
                rowObjects[i] = row.gameObject;
                cards[i] = row.gameObject.AddComponent<Image>();
                UiSkin.Sliced(cards[i], UiSkin.Card);
                cards[i].raycastTarget = false;
                names[i] = InkText(TopBand("Name", row, 8f, 40f, 24f, 300f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform gauge = TopBand("Gauge", row, 54f, 34f, 24f, 300f);
                fills[i] = Gauge(gauge, UiSkin.FillGold, UiSkin.GaugeLight);
                counts[i] = AddText(Inset("Count", gauge, 0f, 2f, 0f, 0f), 22, TextAnchor.MiddleCenter);
                counts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                UiSkin.ButtonText(counts[i], Tone.Blue);
                bonuses[i] = InkText(Inset("Bonus", row, 680f, 0f, 70f, 0f), 28, TextAnchor.MiddleRight, UiPalette.InkGood);
                bonuses[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform mark = Box("Done", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(48f, 48f));
                Plain(mark, done);
                mark.gameObject.SetActive(false);
                marks[i] = mark.gameObject;
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_summary").objectReferenceValue = summary;
            SetArray(so, "_tabs", tabs);
            SetArray(so, "_rows", rowObjects);
            SetArray(so, "_rowCards", cards);
            SetArray(so, "_names", names);
            SetArray(so, "_counts", counts);
            SetArray(so, "_fills", fills);
            SetArray(so, "_bonuses", bonuses);
            SetArray(so, "_marks", marks);
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>A pull button filling its share of the pull row (icon on the left, cost label).</summary>
        private static TapGuardButton PullButton(RectTransform row, string name, float xMin, float xMax, out Text label, Tone tone, string icon)
        {
            Button button = MakeButton(name, row, xMin, 0f, xMax, 1f, "", 32, out label, tone);
            IconButton(button, label, icon, 44f);
            return button.gameObject.AddComponent<TapGuardButton>();
        }

        /// <summary>
        /// D-089 / D-108 battle-screen rails: rewards on the left (A-3 gold booster, A-2 gems: round candy buttons with
        /// an ad badge and a caption chip), a folding menu on the right (navy tile; the column lists daily rewards,
        /// dungeons, pets, settings, stage and credits). Both sit under the top bar and above the battle lane.
        /// </summary>
        private static void BuildRails(RectTransform root, ToastQueue toast, SettingsPresenter settings, StageSelectPresenter stageSelect, DailyPresenter daily, DungeonPresenter dungeon, PetPresenter pet, AchievementPresenter achievements, TowerPresenter tower, RaidPresenter raid, ShopPresenter shop, EventPresenter events, PassPresenter pass, CollectionPresenter collection)
        {
            RectTransform left = Box("LeftRail", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(RailInset, -RailTop), new Vector2(RailItem + 40f, RailStep * 3f));
            TapGuardButton booster = RailButton(left, "Booster", 0, "coin", Tone.Gold, out Text boosterLabel);
            TapGuardButton gem = RailButton(left, "GemAd", 1, "gem", Tone.Purple, out Text gemLabel);
            // D-129: the speed booster under the two others.
            TapGuardButton speed = RailButton(left, "SpeedAd", 2, "speed", Tone.Green, out Text speedLabel);
            AdSlotsPresenter ads = left.gameObject.AddComponent<AdSlotsPresenter>();
            UnityEventTools.AddPersistentListener(booster.OnTap, ads.WatchBooster);
            UnityEventTools.AddPersistentListener(gem.OnTap, ads.WatchGem);
            UnityEventTools.AddPersistentListener(speed.OnTap, ads.WatchSpeed);
            var so = new SerializedObject(ads);
            so.FindProperty("_gemButton").objectReferenceValue = gem;
            so.FindProperty("_gemLabel").objectReferenceValue = gemLabel;
            so.FindProperty("_boosterButton").objectReferenceValue = booster;
            so.FindProperty("_boosterLabel").objectReferenceValue = boosterLabel;
            so.FindProperty("_speedButton").objectReferenceValue = speed;
            so.FindProperty("_speedLabel").objectReferenceValue = speedLabel;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();

            // D-132: entries in two columns so the open menu stays above the panel on 16:9 screens (D-156: ten, events last;
            // D-163 / D-164: the season pass and the codex make twelve; D-175: the raid takes the credits' place - the
            // settings window still opens them).
            string[] icons = { "gift", "shop", "gate", "tower", "paw", "crown", "flag", "cog", "raid", "star", "ticket", "book" };
            string[] keys = { "rail.daily", "rail.shop", "rail.dungeon", "rail.tower", "rail.pet", "rail.achieve", "rail.stage", "rail.settings", "rail.raid", "rail.event", "rail.pass", "rail.codex" };
            const int columns = 2;
            int rows = (icons.Length + columns - 1) / columns;
            float cell = RailItem + 20f;
            float width = Mathf.Max(RailMenuButton + 40f, columns * cell + 8f * (columns - 1) + 28f);
            RectTransform right = Box("RightRail", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-RailInset, -RailTop), new Vector2(width, RailMenuButton + 24f + rows * RailMenuStep));
            RailMenu menu = right.gameObject.AddComponent<RailMenu>();
            Button toggle = MakeButton("Menu", right, 1f, 1f, 1f, 1f, "", 22, out Text unusedLabel, Tone.Gray);
            Object.DestroyImmediate(unusedLabel.gameObject);
            // Same spot as the one-column menu: centred (RailMenuButton + 40) / 2 in from the right edge.
            Place((RectTransform)toggle.transform, new Vector2(1f, 1f), new Vector2(-20f, 0f), new Vector2(RailMenuButton, RailMenuButton));
            UiSkin.Sliced(toggle.GetComponent<Image>(), UiSkin.RailTile);
            toggle.transition = Selectable.Transition.None;
            FixedIcon(toggle.transform, "menu", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), 64f);
            UnityEventTools.AddPersistentListener(toggle.onClick, menu.Toggle);
            var badges = new System.Collections.Generic.List<GameObject> { Badge(toggle.transform, new Vector2(1f, 1f), new Vector2(-8f, -8f)) };

            RectTransform column = Rect("Items", right, 0f, 0f, 1f, 1f);
            column.offsetMax = new Vector2(0f, -(RailMenuButton + 10f));
            UiSkin.Sliced(column.gameObject.AddComponent<Image>(), UiSkin.RailTile);
            column.gameObject.AddComponent<CanvasGroup>();
            column.gameObject.AddComponent<PopupIntro>();
            // The open menu sits over the damage numbers (they are a later HUD layer); its items open popups and fold it.
            Canvas columnCanvas = column.gameObject.AddComponent<Canvas>();
            columnCanvas.overrideSorting = true;
            Canvas hudCanvas = root.parent != null ? root.parent.GetComponent<Canvas>() : null;
            columnCanvas.sortingOrder = (hudCanvas != null ? hudCanvas.sortingOrder : 0) + 10;
            column.gameObject.AddComponent<GraphicRaycaster>();
            UnityAction[] actions = { daily.Open, shop.Open, dungeon.Open, tower.Open, pet.Open, achievements.Open, stageSelect.Open, settings.Open, raid.Open, events.Open, pass.Open, collection.Open };
            // D-118: achievements light their own item and a dot on the menu button at the daily dot's spot (D-128: so does the shop).
            var achieveBadges = new System.Collections.Generic.List<GameObject> { Badge(toggle.transform, new Vector2(1f, 1f), new Vector2(-8f, -8f)) };
            var shopBadges = new System.Collections.Generic.List<GameObject> { Badge(toggle.transform, new Vector2(1f, 1f), new Vector2(-8f, -8f)) };
            var eventBadges = new System.Collections.Generic.List<GameObject> { Badge(toggle.transform, new Vector2(1f, 1f), new Vector2(-8f, -8f)) };
            var passBadges = new System.Collections.Generic.List<GameObject> { Badge(toggle.transform, new Vector2(1f, 1f), new Vector2(-8f, -8f)) };
            for (int i = 0; i < icons.Length; i++)
            {
                int col = i % columns;
                int row = i / columns;
                RectTransform item = Box("Item" + i, column, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(14f + cell / 2f + col * (cell + 8f), -14f - row * RailMenuStep), new Vector2(cell, RailMenuStep - 6f));
                Button button = item.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                Image hit = item.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                button.targetGraphic = hit;
                item.gameObject.AddComponent<PressScale>();
                FixedIcon(item, icons[i], new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), 64f);
                Text caption = AddText(BottomBand("Caption", item, 4f, 30f, -16f, -16f), 24, TextAnchor.MiddleCenter);
                caption.verticalOverflow = VerticalWrapMode.Overflow;
                Localize(caption, keys[i]);
                UnityEventTools.AddPersistentListener(button.onClick, actions[i]);
                UnityEventTools.AddPersistentListener(button.onClick, menu.Fold);
                if (i == 0) badges.Add(Badge(item, new Vector2(0.5f, 1f), new Vector2(34f, -8f)));
                if (i == 1) shopBadges.Add(Badge(item, new Vector2(0.5f, 1f), new Vector2(34f, -8f)));
                if (i == 5) achieveBadges.Add(Badge(item, new Vector2(0.5f, 1f), new Vector2(34f, -8f)));
                if (i == 9) eventBadges.Add(Badge(item, new Vector2(0.5f, 1f), new Vector2(34f, -8f)));
                if (i == 10) passBadges.Add(Badge(item, new Vector2(0.5f, 1f), new Vector2(34f, -8f)));
            }

            // D-178: stage-gated items (dungeon, tower, pet, raid) wear a lock veil and name their opening stage until then.
            int[] gatedItems = { 2, 3, 4, 8 };
            SystemGate[] gates = { SystemGate.Dungeon, SystemGate.Tower, SystemGate.PetSummon, SystemGate.Raid };
            var veils = new GameObject[gatedItems.Length];
            var lockCaptions = new Text[gatedItems.Length];
            var captions = new Text[gatedItems.Length];
            var gateValues = new int[gatedItems.Length];
            for (int i = 0; i < gatedItems.Length; i++)
            {
                Transform item = column.Find("Item" + gatedItems[i]);
                RectTransform veil = Inset("Lock", item, 0f, 0f, 0f, 0f);
                Image veilImage = Plain(veil, UiSkin.Veil);
                veilImage.type = Image.Type.Sliced;
                veilImage.color = new Color(0.12f, 0.1f, 0.2f, 0.62f);
                veilImage.raycastTarget = false;
                FixedIcon(veil, "lock", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), 52f);
                lockCaptions[i] = AddText(BottomBand("Caption", veil, 4f, 30f, -16f, -16f), 22, TextAnchor.MiddleCenter);
                lockCaptions[i].verticalOverflow = VerticalWrapMode.Overflow;
                lockCaptions[i].color = UiPalette.HudMuted;
                veil.SetAsLastSibling();
                veil.gameObject.SetActive(false);
                veils[i] = veil.gameObject;
                captions[i] = item.Find("Caption").GetComponent<Text>();
                gateValues[i] = (int)gates[i];
            }

            RailLocks railLocks = column.gameObject.AddComponent<RailLocks>();
            var locksSo = new SerializedObject(railLocks);
            SetArray(locksSo, "_veils", veils);
            SetArray(locksSo, "_lockCaptions", lockCaptions);
            SetArray(locksSo, "_captions", captions);
            SerializedProperty gateProp = locksSo.FindProperty("_gates");
            gateProp.arraySize = gateValues.Length;
            for (int i = 0; i < gateValues.Length; i++) gateProp.GetArrayElementAtIndex(i).intValue = gateValues[i];
            locksSo.ApplyModifiedPropertiesWithoutUndo();

            var passSo = new SerializedObject(pass);
            SetArray(passSo, "_badges", passBadges.ToArray());
            passSo.ApplyModifiedPropertiesWithoutUndo();

            var shopSo = new SerializedObject(shop);
            SetArray(shopSo, "_badges", shopBadges.ToArray());
            shopSo.ApplyModifiedPropertiesWithoutUndo();

            var eventSo = new SerializedObject(events);
            SetArray(eventSo, "_badges", eventBadges.ToArray());
            eventSo.ApplyModifiedPropertiesWithoutUndo();

            var achieveSo = new SerializedObject(achievements);
            SetArray(achieveSo, "_badges", achieveBadges.ToArray());
            achieveSo.ApplyModifiedPropertiesWithoutUndo();

            var dailySo = new SerializedObject(daily);
            SetArray(dailySo, "_badges", badges.ToArray());
            dailySo.ApplyModifiedPropertiesWithoutUndo();

            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("_content").objectReferenceValue = column.gameObject;
            menuSo.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>D-099: a pulsing red dot, centred at <paramref name="anchor"/> + <paramref name="offset"/>; hidden by default.</summary>
        private static GameObject Badge(Transform parent, Vector2 anchor, Vector2 offset)
        {
            RectTransform dot = Box("Badge", parent, anchor, new Vector2(0.5f, 0.5f), offset, new Vector2(36f, 36f));
            Plain(dot, UiSkin.Dot);
            dot.gameObject.AddComponent<UiPulse>();
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        /// <summary>
        /// D-099 attendance + daily missions popup: a 7-day strip with the claim button, then six mission rows
        /// (name and progress, gem reward, claim). The holder stays active so the presenter can track progress.
        /// </summary>
        private static DailyPresenter BuildDaily(Transform hud, CombatSession session, ToastQueue toast)
        {
            RectTransform holder = Rect(DailyName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            DailyPresenter presenter = holder.gameObject.AddComponent<DailyPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 1240f), "daily.title", presenter.Close, out RectTransform popup);

            Text attendTitle = InkText(TopBand("AttendTitle", box, 92f, 48f, 50f, 50f), 34, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            attendTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            // D-166: the total days attended and the next milestone, right of the title.
            Text attendTotal = InkText(TopBand("AttendTotal", box, 92f, 48f, 50f, 50f), 26, TextAnchor.MiddleRight, UiPalette.InkGold);
            attendTotal.horizontalOverflow = HorizontalWrapMode.Overflow;
            var cells = new Image[7];
            var icons = new Image[7];
            var amounts = new Text[7];
            var checks = new GameObject[7];
            var dayLabels = new Text[7];
            RectTransform strip = TopBand("Days", box, 146f, 168f, 40f, 40f);
            Sprite check = UiSkin.Icon("star");
            for (int d = 0; d < 7; d++)
            {
                RectTransform cell = Rect("Day" + d, strip, d / 7f, 0f, (d + 1) / 7f, 1f);
                cell.offsetMin = new Vector2(5f, 0f);
                cell.offsetMax = new Vector2(-5f, 0f);
                cells[d] = cell.gameObject.AddComponent<Image>();
                UiSkin.Sliced(cells[d], UiSkin.Card);
                Text dayLabel = InkText(TopBand("Label", cell, 8f, 32f, 0f, 0f), 26, TextAnchor.MiddleCenter, UiPalette.InkMuted);
                dayLabel.text = (d + 1).ToString();
                dayLabels[d] = dayLabel;
                icons[d] = Plain(Box("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(56f, 56f)), null);
                amounts[d] = InkText(BottomBand("Amount", cell, 12f, 32f, 0f, 0f), 26, TextAnchor.MiddleCenter, UiPalette.InkTitle);
                RectTransform mark = Box("Done", cell, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(4f, 4f), new Vector2(44f, 44f));
                Plain(mark, check);
                mark.gameObject.SetActive(false);
                checks[d] = mark.gameObject;
            }

            Button attend = MakeButton("Attend", box, 0.5f, 1f, 0.5f, 1f, "", 36, out Text attendLabel, Tone.Green);
            Place((RectTransform)attend.transform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(520f, 96f));
            UnityEventTools.AddPersistentListener(attend.onClick, presenter.ClaimAttendance);

            // D-155: daily / weekly tabs over the same six mission rows, the reset rule on the right.
            Button dailyTab = MakeButton("DailyTab", box, 0f, 1f, 0f, 1f, "", 30, out Text dailyTabLabel, Tone.Gold);
            Place((RectTransform)dailyTab.transform, new Vector2(0f, 1f), new Vector2(40f, -436f), new Vector2(250f, 60f));
            Localize(dailyTabLabel, "daily.tab_daily");
            UnityEventTools.AddPersistentListener(dailyTab.onClick, presenter.ShowDaily);
            Button weeklyTab = MakeButton("WeeklyTab", box, 0f, 1f, 0f, 1f, "", 30, out Text weeklyTabLabel, Tone.Gold);
            Place((RectTransform)weeklyTab.transform, new Vector2(0f, 1f), new Vector2(300f, -436f), new Vector2(250f, 60f));
            Localize(weeklyTabLabel, "daily.tab_weekly");
            UnityEventTools.AddPersistentListener(weeklyTab.onClick, presenter.ShowWeekly);
            Text missionNote = InkText(TopBand("MissionNote", box, 444f, 48f, 580f, 50f), 26, TextAnchor.MiddleRight, UiPalette.InkMuted);
            missionNote.horizontalOverflow = HorizontalWrapMode.Overflow;
            var names = new Text[6];
            var rewards = new Text[6];
            var buttons = new Button[6];
            var labels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                RectTransform row = TopBand("Mission" + i, box, 500f + i * 112f, 102f, 40f, 40f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                names[i] = InkText(Inset("Name", row, 26f, 4f, 380f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                FixedIcon(row, "gem", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-322f, 2f), 48f);
                rewards[i] = InkText(Inset("Reward", row, 600f, 4f, 230f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkBlue);
                rewards[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                buttons[i] = MakeButton("Claim", row, 1f, 0f, 1f, 1f, "", 30, out labels[i], Tone.Gold);
                var claimRect = (RectTransform)buttons[i].transform;
                claimRect.offsetMin = new Vector2(-214f, 12f);
                claimRect.offsetMax = new Vector2(-14f, -10f);
                UnityEventTools.AddIntPersistentListener(buttons[i].onClick, presenter.ClaimMission, i);
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_attendTitle").objectReferenceValue = attendTitle;
            so.FindProperty("_attendTotal").objectReferenceValue = attendTotal;
            so.FindProperty("_giftIcon").objectReferenceValue = UiSkin.Icon("gift");
            SetArray(so, "_dayLabels", dayLabels);
            SetArray(so, "_dayCells", cells);
            SetArray(so, "_dayIcons", icons);
            SetArray(so, "_dayAmounts", amounts);
            SetArray(so, "_dayChecks", checks);
            so.FindProperty("_attendButton").objectReferenceValue = attend;
            so.FindProperty("_attendLabel").objectReferenceValue = attendLabel;
            SetArray(so, "_missionNames", names);
            SetArray(so, "_missionRewards", rewards);
            SetArray(so, "_missionButtons", buttons);
            SetArray(so, "_missionLabels", labels);
            so.FindProperty("_gemIcon").objectReferenceValue = UiSkin.Icon("gem");
            so.FindProperty("_goldIcon").objectReferenceValue = UiSkin.Icon("coin");
            so.FindProperty("_dailyTab").objectReferenceValue = dailyTab.image;
            so.FindProperty("_weeklyTab").objectReferenceValue = weeklyTab.image;
            so.FindProperty("_missionNote").objectReferenceValue = missionNote;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-156 event popup: the event name, time left and coins on top, three tabs (attendance, missions, exchange) over
        /// pages that share the window, and a "no event" message when nothing runs.
        /// </summary>
        private static EventPresenter BuildEvent(Transform hud, ToastQueue toast)
        {
            RectTransform holder = Rect(EventName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            EventPresenter presenter = holder.gameObject.AddComponent<EventPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 1300f), "event.title", presenter.Close, out RectTransform popup);

            RectTransform none = TopBand("None", box, 300f, 300f, 60f, 60f);
            Text noneText = InkText(none, 34, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            noneText.horizontalOverflow = HorizontalWrapMode.Wrap;
            noneText.verticalOverflow = VerticalWrapMode.Overflow;
            Localize(noneText, "event.none");

            RectTransform body = Inset("Body", box, 0f, 0f, 0f, 0f);
            Text name = InkText(TopBand("Name", body, 92f, 52f, 50f, 300f), 38, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text time = InkText(TopBand("Time", body, 146f, 40f, 50f, 300f), 26, TextAnchor.MiddleLeft, UiPalette.InkMuted);
            time.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform coin = Box("Coins", body, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-50f, -100f), new Vector2(240f, 70f));
            UiSkin.Sliced(coin.gameObject.AddComponent<Image>(), UiSkin.Card);
            FixedIcon(coin, "star", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), 48f);
            Text tokens = InkText(Inset("Amount", coin, 68f, 0f, 12f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkGold);
            tokens.horizontalOverflow = HorizontalWrapMode.Overflow;

            string[] tabKeys = { "event.tab_attend", "event.tab_missions", "event.tab_shop" };
            var tabs = new Image[3];
            for (int t = 0; t < 3; t++)
            {
                Button tab = MakeButton("Tab" + t, body, 0f, 1f, 0f, 1f, "", 30, out Text tabLabel, Tone.Gold);
                Place((RectTransform)tab.transform, new Vector2(0f, 1f), new Vector2(40f + t * 310f, -200f), new Vector2(300f, 66f));
                Localize(tabLabel, tabKeys[t]);
                UnityEventTools.AddIntPersistentListener(tab.onClick, presenter.ShowTab, t);
                tabs[t] = tab.image;
            }

            var pages = new GameObject[3];
            for (int p = 0; p < 3; p++) pages[p] = Inset("Page" + p, body, 0f, 0f, 0f, 0f).gameObject;

            // Attendance: seven day cards and the claim button.
            var cells = new Image[7];
            var icons = new Image[7];
            var amounts = new Text[7];
            var checks = new GameObject[7];
            RectTransform strip = TopBand("Days", pages[0].transform, 300f, 190f, 40f, 40f);
            Sprite check = UiSkin.Icon("star");
            for (int d = 0; d < 7; d++)
            {
                RectTransform cell = Rect("Day" + d, strip, d / 7f, 0f, (d + 1) / 7f, 1f);
                cell.offsetMin = new Vector2(5f, 0f);
                cell.offsetMax = new Vector2(-5f, 0f);
                cells[d] = cell.gameObject.AddComponent<Image>();
                UiSkin.Sliced(cells[d], UiSkin.Card);
                Text dayLabel = InkText(TopBand("Label", cell, 8f, 32f, 0f, 0f), 26, TextAnchor.MiddleCenter, UiPalette.InkMuted);
                dayLabel.text = (d + 1).ToString();
                icons[d] = Plain(Box("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(60f, 60f)), null);
                amounts[d] = InkText(BottomBand("Amount", cell, 12f, 34f, 0f, 0f), 28, TextAnchor.MiddleCenter, UiPalette.InkTitle);
                RectTransform mark = Box("Done", cell, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(4f, 4f), new Vector2(44f, 44f));
                Plain(mark, check);
                mark.gameObject.SetActive(false);
                checks[d] = mark.gameObject;
            }

            Button attend = MakeButton("Attend", pages[0].transform, 0.5f, 1f, 0.5f, 1f, "", 36, out Text attendLabel, Tone.Green);
            Place((RectTransform)attend.transform, new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(520f, 100f));
            UnityEventTools.AddPersistentListener(attend.onClick, presenter.ClaimAttendance);

            // Missions: six rows like the daily list, coins as the reward.
            var missionNames = new Text[6];
            var missionRewards = new Text[6];
            var missionButtons = new Button[6];
            var missionLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                RectTransform row = TopBand("Mission" + i, pages[1].transform, 290f + i * 112f, 102f, 40f, 40f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                missionNames[i] = InkText(Inset("Name", row, 26f, 4f, 380f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                missionNames[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                FixedIcon(row, "star", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-322f, 2f), 48f);
                missionRewards[i] = InkText(Inset("Reward", row, 600f, 4f, 230f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkGold);
                missionRewards[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                missionButtons[i] = MakeButton("Claim", row, 1f, 0f, 1f, 1f, "", 30, out missionLabels[i], Tone.Gold);
                var claimRect = (RectTransform)missionButtons[i].transform;
                claimRect.offsetMin = new Vector2(-214f, 12f);
                claimRect.offsetMax = new Vector2(-14f, -10f);
                UnityEventTools.AddIntPersistentListener(missionButtons[i].onClick, presenter.ClaimMission, i);
            }

            // Exchange: item name, coin cost, bought / limit, exchange button.
            var shopNames = new Text[6];
            var shopCosts = new Text[6];
            var shopLimits = new Text[6];
            var shopButtons = new Button[6];
            var shopLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                RectTransform row = TopBand("Item" + i, pages[2].transform, 290f + i * 112f, 102f, 40f, 40f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                shopNames[i] = InkText(Inset("Name", row, 26f, 4f, 420f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                shopNames[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                shopLimits[i] = InkText(Inset("Limit", row, 440f, 4f, 330f, 0f), 24, TextAnchor.MiddleCenter, UiPalette.InkMuted);
                shopLimits[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                FixedIcon(row, "star", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-300f, 2f), 44f);
                shopCosts[i] = InkText(Inset("Cost", row, 640f, 4f, 230f, 0f), 30, TextAnchor.MiddleLeft, UiPalette.InkGold);
                shopCosts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                shopButtons[i] = MakeButton("Buy", row, 1f, 0f, 1f, 1f, "", 30, out shopLabels[i], Tone.Green);
                var buyRect = (RectTransform)shopButtons[i].transform;
                buyRect.offsetMin = new Vector2(-214f, 12f);
                buyRect.offsetMax = new Vector2(-14f, -10f);
                UnityEventTools.AddIntPersistentListener(shopButtons[i].onClick, presenter.Buy, i);
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_timeLeft").objectReferenceValue = time;
            so.FindProperty("_tokens").objectReferenceValue = tokens;
            so.FindProperty("_none").objectReferenceValue = none.gameObject;
            so.FindProperty("_body").objectReferenceValue = body.gameObject;
            SetArray(so, "_tabs", tabs);
            SetArray(so, "_pages", pages);
            SetArray(so, "_dayCells", cells);
            SetArray(so, "_dayIcons", icons);
            SetArray(so, "_dayAmounts", amounts);
            SetArray(so, "_dayChecks", checks);
            so.FindProperty("_attendButton").objectReferenceValue = attend;
            so.FindProperty("_attendLabel").objectReferenceValue = attendLabel;
            SetArray(so, "_missionNames", missionNames);
            SetArray(so, "_missionRewards", missionRewards);
            SetArray(so, "_missionButtons", missionButtons);
            SetArray(so, "_missionLabels", missionLabels);
            SetArray(so, "_shopNames", shopNames);
            SetArray(so, "_shopCosts", shopCosts);
            SetArray(so, "_shopLimits", shopLimits);
            SetArray(so, "_shopButtons", shopButtons);
            SetArray(so, "_shopLabels", shopLabels);
            so.FindProperty("_gemIcon").objectReferenceValue = UiSkin.Icon("gem");
            so.FindProperty("_ticketIcon").objectReferenceValue = UiSkin.Icon("ticket");
            so.FindProperty("_stoneIcon").objectReferenceValue = UiSkin.Icon("stone");
            so.FindProperty("_coinIcon").objectReferenceValue = UiSkin.Icon("coin");
            so.FindProperty("_tokenIcon").objectReferenceValue = UiSkin.Icon("star");
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>D-104 job looks index-aligned with JobCatalog.All, as ArtBuilder writes them.</summary>
        private static CharacterArt[] JobArts()
        {
            var arts = new CharacterArt[SoloHero.Core.Jobs.JobCatalog.Count];
            for (int j = 0; j < arts.Length; j++)
            {
                string look = SoloHero.Core.Jobs.JobCatalog.All[j].Look;
                arts[j] = AssetDatabase.LoadAssetAtPath<CharacterArt>(look == "knight" ? HeroArtPath : ArtBuilder.JobArtPath(look));
            }

            return arts;
        }

        /// <summary>
        /// D-104 job advancement popup: the current job and the next requirement on top, then up to three job cards
        /// (portrait on a stage, name, main attack and mastery, description, pick / confirm button).
        /// </summary>
        private static JobPresenter BuildJobPopup(Transform hud, CombatSession session, ToastQueue toast)
        {
            RectTransform holder = Rect(JobName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            JobPresenter presenter = holder.gameObject.AddComponent<JobPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 1406f), "job.title", presenter.Close, out RectTransform popup);
            Text current = InkText(TopBand("Current", box, 92f, 48f, 44f, 44f), 28, TextAnchor.MiddleCenter, UiPalette.InkGold);
            current.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cards = new GameObject[3];
            var portraits = new Image[3];
            var names = new Text[3];
            var mains = new Text[3];
            var descs = new Text[3];
            var picks = new TapGuardButton[3];
            var pickLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform row = TopBand("Card" + i, box, 150f + i * 412f, 396f, 36f, 36f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                cards[i] = row.gameObject;
                RectTransform well = Box("Stage", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(250f, 350f));
                UiSkin.Sliced(Plain(well, null), UiSkin.Inset);
                Image glow = Plain(Box("Glow", well, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(300f, 300f)), UiSkin.Hd("hd_glow"));
                glow.color = new Color(1f, 0.92f, 0.65f, 0.8f);
                Plain(Box("Pedestal", well, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(220f, 66f)), UiSkin.Hd("hd_pedestal"));
                RectTransform face = Box("Portrait", well, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(384f, 288f));
                portraits[i] = Plain(face, null);
                portraits[i].preserveAspect = false;
                names[i] = InkText(TopBand("Name", row, 22f, 54f, 290f, 30f), 42, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                mains[i] = InkText(TopBand("Main", row, 84f, 110f, 290f, 26f), 26, TextAnchor.UpperLeft, UiPalette.InkBlue);
                mains[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                mains[i].verticalOverflow = VerticalWrapMode.Overflow;
                descs[i] = InkText(Inset("Desc", row, 290f, 122f, 26f, 200f), 24, TextAnchor.UpperLeft, UiPalette.Ink);
                descs[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                descs[i].verticalOverflow = VerticalWrapMode.Overflow;
                Button pick = MakeButton("Pick", row, 1f, 0f, 1f, 0f, "", 34, out pickLabels[i], Tone.Orange);
                var pickRect = (RectTransform)pick.transform;
                pickRect.pivot = new Vector2(1f, 0f);
                pickRect.offsetMin = new Vector2(-330f, 20f);
                pickRect.offsetMax = new Vector2(-24f, 112f);
                picks[i] = pick.gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(picks[i].OnTap, presenter.Pick, i);
                // D-179: the line preview (later jobs and the line's skills) left of the pick.
                Button preview = MakeButton("Preview", row, 1f, 0f, 1f, 0f, "", 30, out Text previewLabel, Tone.Blue);
                var previewRect = (RectTransform)preview.transform;
                previewRect.pivot = new Vector2(1f, 0f);
                previewRect.offsetMin = new Vector2(-566f, 20f);
                previewRect.offsetMax = new Vector2(-346f, 112f);
                Localize(previewLabel, "job.preview");
                UnityEventTools.AddIntPersistentListener(preview.onClick, presenter.Preview, i);
            }

            JobPreviewPresenter previewPopup = BuildJobPreview(hud);
            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_preview").objectReferenceValue = previewPopup;
            so.FindProperty("_current").objectReferenceValue = current;
            so.FindProperty("_window").objectReferenceValue = box;
            so.FindProperty("_windowBase").floatValue = 170f;
            so.FindProperty("_cardStep").floatValue = 412f;
            SetArray(so, "_arts", JobArts());
            SetArray(so, "_cards", cards);
            SetArray(so, "_portraits", portraits);
            SetArray(so, "_names", names);
            SetArray(so, "_mains", mains);
            SetArray(so, "_descs", descs);
            SetArray(so, "_picks", picks);
            SetArray(so, "_pickLabels", pickLabels);
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-179 job line preview popup over the job popup: the branch a card leads to as a small tree (portrait, tier
        /// chip, ultimate icon per job), the line's 20 skills in grade rows (third-job ones badged) and a detail band for
        /// the tapped job or skill.
        /// </summary>
        private static JobPreviewPresenter BuildJobPreview(Transform hud)
        {
            RectTransform holder = Rect(JobPreviewName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            JobPreviewPresenter presenter = holder.gameObject.AddComponent<JobPreviewPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 1560f), null, presenter.Close, out RectTransform popup);
            Text title = InkText(TopBand("Title", box, 34f, 56f, 120f, 120f), 38, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text hint = InkText(TopBand("Hint", box, 92f, 34f, 44f, 44f), 24, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;

            // The tree: five slots anchored at the band's top centre, placed by the presenter per branch size.
            RectTransform tree = TopBand("Tree", box, 134f, 600f, 40f, 40f);
            UiSkin.Sliced(tree.gameObject.AddComponent<Image>(), UiSkin.Inset);
            tree.GetComponent<Image>().raycastTarget = false;
            var slots = new RectTransform[JobPreviewPresenter.JobSlots];
            var slotFrames = new Image[slots.Length];
            var portraits = new Image[slots.Length];
            var names = new Text[slots.Length];
            var tiers = new Text[slots.Length];
            var ults = new Image[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                RectTransform slot = Box("Job" + i, tree, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(236f, 192f));
                slots[i] = slot;
                slotFrames[i] = slot.gameObject.AddComponent<Image>();
                UiSkin.Sliced(slotFrames[i], UiSkin.Card);
                Button tap = slot.gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                slot.gameObject.AddComponent<PressScale>();
                UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.SelectJob, i);
                Plain(Box("Pedestal", slot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(150f, 40f)), UiSkin.Hd("hd_pedestal"));
                portraits[i] = Plain(Box("Portrait", slot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(96f, 72f)), null);
                portraits[i].preserveAspect = false;
                portraits[i].raycastTarget = false;
                names[i] = InkText(BottomBand("Name", slot, 6f, 32f, 6f, 6f), 24, TextAnchor.MiddleCenter, UiPalette.InkTitle);
                names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform chip = Box("Tier", slot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(64f, 30f));
                UiSkin.Sliced(Plain(chip, null), UiSkin.LevelBadge);
                tiers[i] = AddText(Inset("Text", chip, 0f, 2f, 0f, 0f), 20, TextAnchor.MiddleCenter);
                tiers[i].verticalOverflow = VerticalWrapMode.Overflow;
                UiSkin.ButtonText(tiers[i], Tone.Blue);
                ults[i] = Plain(Box("Ult", slot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -8f), new Vector2(54f, 54f)), null);
                ults[i].raycastTarget = false;
            }

            Text skillsHeader = InkText(TopBand("SkillsHeader", box, 744f, 34f, 44f, 44f), 24, TextAnchor.MiddleLeft, UiPalette.InkMuted);
            skillsHeader.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform grid = TopBand("Grid", box, 784f, 580f, 40f, 40f);
            const int cells = JobPreviewPresenter.Columns * JobPreviewPresenter.Rows;
            const float cell = 136f;
            const float stepX = 196f;
            const float stepY = 146f;
            var cellFrames = new Image[cells];
            var cellIcons = new Image[cells];
            var badges = new GameObject[cells];
            var badgeTexts = new Text[cells];
            for (int i = 0; i < cells; i++)
            {
                int col = i % JobPreviewPresenter.Columns;
                int row = i / JobPreviewPresenter.Columns;
                RectTransform c = Box("Cell" + i, grid, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(col * stepX, -row * stepY), new Vector2(cell, cell));
                cellFrames[i] = c.gameObject.AddComponent<Image>();
                UiSkin.Sliced(cellFrames[i], UiSkin.GradeFrame(SoloHero.Core.Gacha.Grade.Common));
                Button tap = c.gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                c.gameObject.AddComponent<PressScale>();
                UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.SelectSkill, i);
                cellIcons[i] = Plain(Box("Icon", c, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(96f, 96f)), null);
                cellIcons[i].raycastTarget = false;
                RectTransform badge = Box("Badge", c, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(64f, 28f));
                UiSkin.Sliced(Plain(badge, null), UiSkin.LevelBadge);
                badgeTexts[i] = AddText(Inset("Text", badge, 0f, 2f, 0f, 0f), 20, TextAnchor.MiddleCenter);
                badgeTexts[i].verticalOverflow = VerticalWrapMode.Overflow;
                UiSkin.ButtonText(badgeTexts[i], Tone.Purple);
                badge.gameObject.SetActive(false);
                badges[i] = badge.gameObject;
            }

            RectTransform detail = TopBand("Detail", box, 1376f, 150f, 40f, 40f);
            UiSkin.Sliced(detail.gameObject.AddComponent<Image>(), UiSkin.Card);
            detail.GetComponent<Image>().raycastTarget = false;
            RectTransform frame = Box("Frame", detail, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(112f, 112f));
            Image detailFrame = Plain(frame, UiSkin.GradeFrame(SoloHero.Core.Gacha.Grade.Common));
            detailFrame.type = Image.Type.Sliced;
            Image detailIcon = Plain(Box("Icon", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(82f, 82f)), null);
            Image detailPortrait = Plain(Box("Portrait", detail, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(70f, 22f), new Vector2(96f, 72f)), null);
            detailPortrait.preserveAspect = false;
            Text detailName = InkText(TopBand("Name", detail, 8f, 40f, 140f, 16f), 32, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            detailName.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text detailInfo = InkText(TopBand("Info", detail, 48f, 44f, 140f, 16f), 21, TextAnchor.UpperLeft, UiPalette.InkBlue);
            detailInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailInfo.verticalOverflow = VerticalWrapMode.Overflow;
            Text detailDesc = InkText(Inset("Desc", detail, 140f, 8f, 16f, 92f), 21, TextAnchor.UpperLeft, UiPalette.Ink);
            detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailDesc.verticalOverflow = VerticalWrapMode.Overflow;

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_hint").objectReferenceValue = hint;
            SetArray(so, "_arts", JobArts());
            so.FindProperty("_icons").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SkillIconSet>(SkillIconsPath);
            so.FindProperty("_frames").objectReferenceValue = _gradeFrames;
            SetArray(so, "_jobSlots", slots);
            SetArray(so, "_jobFrames", slotFrames);
            SetArray(so, "_jobPortraits", portraits);
            SetArray(so, "_jobNames", names);
            SetArray(so, "_jobTiers", tiers);
            SetArray(so, "_jobUltIcons", ults);
            so.FindProperty("_skillsHeader").objectReferenceValue = skillsHeader;
            SetArray(so, "_cellFrames", cellFrames);
            SetArray(so, "_cellIcons", cellIcons);
            SetArray(so, "_cellBadges", badges);
            SetArray(so, "_cellBadgeTexts", badgeTexts);
            so.FindProperty("_detailFrame").objectReferenceValue = detailFrame;
            so.FindProperty("_detailIcon").objectReferenceValue = detailIcon;
            so.FindProperty("_detailPortrait").objectReferenceValue = detailPortrait;
            so.FindProperty("_detailName").objectReferenceValue = detailName;
            so.FindProperty("_detailInfo").objectReferenceValue = detailInfo;
            so.FindProperty("_detailDesc").objectReferenceValue = detailDesc;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-179 job advancement ceremony layer: a full-screen dim (a tap skips), a light pillar and a turning sunburst
        /// behind the new job's animated look, the old look that bursts, sparks, and the tier title, job name and
        /// main-attack / ultimate line. Built after the cut-in so it covers every popup; CombatFx starts it.
        /// </summary>
        private static void BuildJobAdvanceFx(Transform hud, ScreenFlash flash)
        {
            RectTransform holder = Rect(JobFxName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            CanvasGroup group = holder.gameObject.AddComponent<CanvasGroup>();
            JobAdvanceFx fx = holder.gameObject.AddComponent<JobAdvanceFx>();
            Image dim = Plain(Rect("Dim", holder, 0f, 0f, 1f, 1f), UiSkin.White);
            dim.preserveAspect = false;
            dim.color = new Color(0.04f, 0.02f, 0.1f, 0.82f);
            Button skip = dim.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(skip.onClick, fx.Skip);

            RectTransform center = Box("Center", holder, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            RectTransform pillar = Box("Pillar", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(560f, 2600f));
            Image pillarImage = Plain(pillar, UiSkin.Hd("hd_glow"));
            pillarImage.preserveAspect = false;
            pillarImage.raycastTarget = false;
            RectTransform rays = Box("Rays", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(10f, 10f));
            var rayImages = new Image[8];
            for (int i = 0; i < rayImages.Length; i++)
            {
                RectTransform ray = Box("Ray" + i, rays, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1800f, i % 2 == 0 ? 34f : 20f));
                ray.localRotation = Quaternion.Euler(0f, 0f, i * 22.5f);
                rayImages[i] = Plain(ray, UiSkin.White);
                rayImages[i].preserveAspect = false;
                rayImages[i].raycastTarget = false;
            }

            Image oldPortrait = Plain(Box("Old", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, -120f), new Vector2(96f, 72f)), null);
            oldPortrait.preserveAspect = false;
            oldPortrait.raycastTarget = false;
            RectTransform portraitRect = Box("New", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, -120f), new Vector2(96f, 72f));
            Image portrait = Plain(portraitRect, null);
            portrait.preserveAspect = false;
            portrait.raycastTarget = false;
            PixelOutline(portrait, 8f);
            UiFlipbook flipbook = portraitRect.gameObject.AddComponent<UiFlipbook>();
            var bookSo = new SerializedObject(flipbook);
            bookSo.FindProperty("_scale").floatValue = 8f;
            bookSo.ApplyModifiedPropertiesWithoutUndo();

            var sparks = new Image[28];
            Sprite dot = UiSkin.Hd("hd_glow");
            for (int i = 0; i < sparks.Length; i++)
            {
                RectTransform p = Box("Spark" + i, center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(24f, 24f));
                sparks[i] = Plain(p, dot);
                sparks[i].raycastTarget = false;
                sparks[i].enabled = false;
            }

            RectTransform texts = Rect("Texts", center, 0f, 0f, 1f, 1f);
            CanvasGroup textGroup = texts.gameObject.AddComponent<CanvasGroup>();
            RectTransform titleRect = Box("Title", texts, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(900f, 90f));
            Text title = AddText(titleRect, 58, TextAnchor.MiddleCenter);
            title.color = UiPalette.HudGold;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform nameRect = Box("Name", texts, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(1000f, 130f));
            Text name = AddText(nameRect, 96, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            Text sub = AddText(Box("Sub", texts, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 60f)), 32, TextAnchor.MiddleCenter);
            sub.color = UiPalette.HudMuted;
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            sub.verticalOverflow = VerticalWrapMode.Overflow;
            foreach (Graphic g in texts.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

            var so = new SerializedObject(fx);
            so.FindProperty("_group").objectReferenceValue = group;
            so.FindProperty("_dim").objectReferenceValue = dim;
            so.FindProperty("_pillar").objectReferenceValue = pillar;
            so.FindProperty("_pillarImage").objectReferenceValue = pillarImage;
            so.FindProperty("_rays").objectReferenceValue = rays;
            SetArray(so, "_rayImages", rayImages);
            so.FindProperty("_oldPortrait").objectReferenceValue = oldPortrait;
            so.FindProperty("_portraitRect").objectReferenceValue = portraitRect;
            so.FindProperty("_portrait").objectReferenceValue = portrait;
            so.FindProperty("_flipbook").objectReferenceValue = flipbook;
            SetArray(so, "_sparks", sparks);
            so.FindProperty("_titleRect").objectReferenceValue = titleRect;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_nameRect").objectReferenceValue = nameRect;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_sub").objectReferenceValue = sub;
            so.FindProperty("_textGroup").objectReferenceValue = textGroup;
            SetArray(so, "_jobArts", JobArts());
            so.FindProperty("_cutIn").objectReferenceValue = hud.GetComponentInChildren<SkillCutIn>(true);
            so.FindProperty("_flash").objectReferenceValue = flash;
            so.ApplyModifiedPropertiesWithoutUndo();
            holder.gameObject.SetActive(false);
        }

        /// <summary>
        /// D-114 pet popup (the D-102 companions): the selected pet on a pedestal (grade chip, name and level, attack and
        /// owned effect, equip and level-up), the owned-effect total, a 4 x 4 grid of every pet (unowned ones as
        /// silhouettes) and a shortcut to the pet summon.
        /// </summary>
        private static PetPresenter BuildPet(Transform hud, CombatSession session, ToastQueue toast, PanelHost panels, GachaPanelPresenter gacha)
        {
            RectTransform holder = Rect(PetName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            PetPresenter presenter = holder.gameObject.AddComponent<PetPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 1640f), "pet.title", presenter.Close, out RectTransform popup);
            CharacterArt[] arts = PetArts();

            RectTransform detail = TopBand("Detail", box, 96f, 400f, 36f, 36f);
            UiSkin.Sliced(detail.gameObject.AddComponent<Image>(), UiSkin.Card);
            RectTransform well = Box("Well", detail, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(340f, 360f));
            UiSkin.Sliced(Plain(well, null), UiSkin.Inset);
            well.gameObject.AddComponent<RectMask2D>();
            Image glow = Plain(Box("Glow", well, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(380f, 380f)), UiSkin.Hd("hd_glow"));
            glow.color = new Color(1f, 0.95f, 0.75f, 0.8f);
            glow.gameObject.AddComponent<UiPulse>();
            SubCanvas(glow.gameObject, false);
            Plain(Box("Pedestal", well, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(260f, 78f)), UiSkin.Hd("hd_pedestal"));
            CharacterArt first = arts.Length > 0 ? arts[0] : null;
            RectTransform artRect = Box("Pet", well, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(48f, 48f));
            Image artImage = Plain(artRect, first != null && first.idle.Length > 0 ? first.idle[0] : null);
            artImage.preserveAspect = false;
            UiFlipbook book = artRect.gameObject.AddComponent<UiFlipbook>();
            var bookSo = new SerializedObject(book);
            bookSo.FindProperty("_art").objectReferenceValue = first;
            bookSo.FindProperty("_scale").floatValue = 6f;
            bookSo.ApplyModifiedPropertiesWithoutUndo();
            PixelOutline(artImage, 6f);

            RectTransform chip = Box("Grade", detail, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(390f, -26f), new Vector2(120f, 44f));
            Image gradeChip = Plain(chip, UiSkin.PlateSprite(Tone.Gray));
            gradeChip.type = Image.Type.Sliced;
            Text gradeText = AddText(Inset("Label", chip, 0f, 2f, 0f, 0f), 26, TextAnchor.MiddleCenter);
            Text name = InkText(TopBand("Name", detail, 80f, 52f, 390f, 24f), 38, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            Text info = InkText(TopBand("Info", detail, 140f, 120f, 390f, 24f), 27, TextAnchor.UpperLeft, UiPalette.Ink);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            info.verticalOverflow = VerticalWrapMode.Overflow;
            info.lineSpacing = 1.05f;

            RectTransform actions = BottomBand("Actions", detail, 22f, 100f, 390f, 24f);
            Button equip = MakeButton("Equip", actions, 0f, 0f, 0.47f, 1f, "", 32, out Text equipLabel, Tone.Blue);
            TapGuardButton equipGuard = equip.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(equipGuard.OnTap, presenter.Equip);
            Button level = MakeButton("Level", actions, 0.53f, 0f, 1f, 1f, "", 32, out Text levelLabel, Tone.Green);
            IconButton(level, levelLabel, "coin", 40f);
            TapGuardButton levelGuard = level.gameObject.AddComponent<TapGuardButton>();
            level.gameObject.AddComponent<HoldRepeat>();
            UnityEventTools.AddPersistentListener(levelGuard.OnTap, presenter.LevelUp);

            Text summary = InkText(TopBand("Summary", box, 506f, 48f, 36f, 36f), 30, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            summary.horizontalOverflow = HorizontalWrapMode.Overflow;

            // D-176: twenty pets in five columns.
            const int columns = 5;
            const float cellSize = 172f;
            const float rowStep = 190f;
            int count = SoloHero.Core.Pets.PetCatalog.Count;
            RectTransform grid = TopBand("Grid", box, 562f, rowStep * ((count + columns - 1) / columns), 36f, 36f);
            var frames = new Image[count];
            var icons = new Image[count];
            var levels = new Text[count];
            var tags = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                int col = i % columns;
                int row = i / columns;
                RectTransform cell = Box("Cell" + i, grid, new Vector2((col + 0.5f) / columns, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -row * rowStep), new Vector2(cellSize, cellSize));
                frames[i] = cell.gameObject.AddComponent<Image>();
                UiSkin.Sliced(frames[i], UiSkin.SlotEmpty);
                // Ink-cel pet frames are trimmed to the creature (D-168): fit them inside the cell above the level badge.
                icons[i] = Plain(Box("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(150f, 130f)), null);
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = false;
                RectTransform badge = Box("Level", cell, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(124f, 36f));
                UiSkin.Sliced(Plain(badge, null), UiSkin.LevelBadge);
                levels[i] = AddText(Inset("Label", badge, 2f, 2f, 2f, 0f), 23, TextAnchor.MiddleCenter);
                levels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                UiSkin.ButtonText(levels[i], Tone.Blue);
                RectTransform tag = Box("Tag", cell, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-8f, 8f), new Vector2(84f, 38f));
                UiSkin.Sliced(Plain(tag, null), UiSkin.PlateSprite(Tone.Green));
                Text tagText = AddText(Inset("Label", tag, 0f, 2f, 0f, 0f), 22, TextAnchor.MiddleCenter);
                UiSkin.ButtonText(tagText, Tone.Green);
                Localize(tagText, "pet.tag");
                tags[i] = tag.gameObject;
                tags[i].SetActive(false);
                Button tap = cell.gameObject.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                UnityEventTools.AddIntPersistentListener(tap.onClick, presenter.Select, i);
            }

            RectTransform selection = Rect("Selection", grid, 0f, 0f, 1f, 1f);
            UiSkin.Sliced(selection.gameObject.AddComponent<Image>(), UiSkin.Selection);
            selection.GetComponent<Image>().raycastTarget = false;
            selection.gameObject.AddComponent<UiPulse>();
            SubCanvas(selection.gameObject, false);

            Button summon = MakeButton("Summon", box, 0.5f, 0f, 0.5f, 0f, "", 34, out Text summonLabel, Tone.Purple);
            Place((RectTransform)summon.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(440f, 100f));
            IconButton(summon, summonLabel, "paw", 46f);
            // D-178: the presenter writes the label (the stage that opens the summon before the first boss).
            summonLabel.text = "";
            UnityEventTools.AddPersistentListener(summon.onClick, presenter.OpenSummon);

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_panels").objectReferenceValue = panels;
            so.FindProperty("_gacha").objectReferenceValue = gacha;
            so.FindProperty("_summonTab").intValue = 2;
            so.FindProperty("_frames").objectReferenceValue = _gradeFrames;
            SetArray(so, "_arts", arts);
            SetArray(so, "_cellFrames", frames);
            SetArray(so, "_cellIcons", icons);
            SetArray(so, "_cellLevels", levels);
            SetArray(so, "_cellTags", tags);
            so.FindProperty("_selection").objectReferenceValue = selection;
            so.FindProperty("_detailArt").objectReferenceValue = book;
            so.FindProperty("_detailGradeChip").objectReferenceValue = gradeChip;
            so.FindProperty("_detailGrade").objectReferenceValue = gradeText;
            so.FindProperty("_detailName").objectReferenceValue = name;
            so.FindProperty("_detailInfo").objectReferenceValue = info;
            so.FindProperty("_summary").objectReferenceValue = summary;
            so.FindProperty("_equipButton").objectReferenceValue = equipGuard;
            so.FindProperty("_equipLabel").objectReferenceValue = equipLabel;
            so.FindProperty("_levelButton").objectReferenceValue = levelGuard;
            so.FindProperty("_levelLabel").objectReferenceValue = levelLabel;
            so.FindProperty("_levelIcon").objectReferenceValue = level.transform.Find("Icon").GetComponent<Image>();
            so.FindProperty("_goldIcon").objectReferenceValue = UiSkin.Icon("coin");
            so.FindProperty("_awakenIcon").objectReferenceValue = UiSkin.Icon("awaken");
            so.FindProperty("_summonLabel").objectReferenceValue = summonLabel;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-118 achievements popup: one card per track (name and tier, a gauge with the count, the gem reward, a claim
        /// button) and "claim all" at the bottom.
        /// </summary>
        private static AchievementPresenter BuildAchievements(Transform hud, ToastQueue toast)
        {
            RectTransform holder = Rect(AchievementName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            AchievementPresenter presenter = holder.gameObject.AddComponent<AchievementPresenter>();
            int count = SoloHero.Core.Progression.AchievementCatalog.Count;
            const float rowStep = 122f;
            RectTransform box = PopupWindow(holder, new Vector2(1000f, 120f + count * rowStep + 150f), "achieve.title", presenter.Close, out RectTransform popup);

            var names = new Text[count];
            var progress = new Text[count];
            var fills = new RectTransform[count];
            var rewards = new Text[count];
            var buttons = new TapGuardButton[count];
            var labels = new Text[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform row = TopBand("Row" + i, box, 104f + i * rowStep, rowStep - 10f, 34f, 34f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                row.GetComponent<Image>().raycastTarget = false;
                names[i] = InkText(TopBand("Name", row, 10f, 40f, 24f, 300f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform gauge = TopBand("Gauge", row, 58f, 34f, 24f, 300f);
                fills[i] = Gauge(gauge, UiSkin.FillGold, UiSkin.GaugeLight);
                progress[i] = AddText(Inset("Count", gauge, 0f, 2f, 0f, 0f), 22, TextAnchor.MiddleCenter);
                progress[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                UiSkin.ButtonText(progress[i], Tone.Blue);
                RectTransform reward = Box("Reward", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-196f, 0f), new Vector2(100f, 80f));
                FixedIcon(reward, "gem", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 2f), 40f);
                rewards[i] = InkText(BottomBand("Amount", reward, 0f, 32f, -10f, -10f), 22, TextAnchor.MiddleCenter, UiPalette.InkTitle);
                rewards[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                Button claim = MakeButton("Claim", row, 1f, 0.5f, 1f, 0.5f, "", 28, out labels[i], Tone.Green);
                Place((RectTransform)claim.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(140f, 76f));
                buttons[i] = claim.gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(buttons[i].OnTap, presenter.Claim, i);
            }

            Button all = MakeButton("ClaimAll", box, 0.5f, 0f, 0.5f, 0f, "", 32, out Text allLabel, Tone.Gold);
            Place((RectTransform)all.transform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(420f, 96f));
            Localize(allLabel, "achieve.claim_all");
            TapGuardButton allGuard = all.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(allGuard.OnTap, presenter.ClaimAll);

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_toast").objectReferenceValue = toast;
            SetArray(so, "_names", names);
            SetArray(so, "_progress", progress);
            SetArray(so, "_fills", fills);
            SetArray(so, "_rewards", rewards);
            SetArray(so, "_buttons", buttons);
            SetArray(so, "_buttonLabels", labels);
            so.FindProperty("_claimAll").objectReferenceValue = allGuard;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-130 infinite tower popup: the next floor big, its boss, recommended vs own combat power, the floor's reward,
        /// the best floor (or how it opens) and the challenge button.
        /// </summary>
        private static TowerPresenter BuildTower(Transform hud, CombatSession session, ToastQueue toast)
        {
            RectTransform holder = Rect(TowerName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            TowerPresenter presenter = holder.gameObject.AddComponent<TowerPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(960f, 940f), "tower.title", presenter.Close, out RectTransform popup);

            RectTransform card = TopBand("Card", box, 100f, 600f, 40f, 40f);
            UiSkin.Sliced(card.gameObject.AddComponent<Image>(), UiSkin.Card);
            card.GetComponent<Image>().raycastTarget = false;
            RectTransform tile = Box("Tile", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(150f, 150f));
            UiSkin.Sliced(Plain(tile, null), UiSkin.PlateSprite(Tone.Purple));
            FixedIcon(tile, "tower", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 110f);
            Text floor = InkText(TopBand("Floor", card, 186f, 84f, 20f, 20f), 72, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            Text boss = InkText(TopBand("Boss", card, 272f, 50f, 20f, 20f), 36, TextAnchor.MiddleCenter, UiPalette.Ink);
            Text rec = InkText(TopBand("Rec", card, 336f, 50f, 20f, 20f), 36, TextAnchor.MiddleCenter, UiPalette.InkGood);
            Text power = InkText(TopBand("Power", card, 388f, 44f, 20f, 20f), 30, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            // D-143: gems, tickets and stones can take two lines.
            Text reward = InkText(TopBand("Reward", card, 438f, 92f, 20f, 20f), 30, TextAnchor.MiddleCenter, UiPalette.InkGold);
            reward.horizontalOverflow = HorizontalWrapMode.Wrap;
            reward.verticalOverflow = VerticalWrapMode.Overflow;
            Text best = InkText(TopBand("Best", card, 536f, 46f, 20f, 20f), 28, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            foreach (Text t in new[] { floor, boss, rec, power, best }) t.horizontalOverflow = HorizontalWrapMode.Overflow;
            // D-162: the next milestone floor and its bonus, between the card and the challenge button.
            Text milestone = InkText(TopBand("Milestone", box, 708f, 56f, 40f, 40f), 28, TextAnchor.MiddleCenter, UiPalette.InkGold);
            milestone.horizontalOverflow = HorizontalWrapMode.Wrap;
            milestone.verticalOverflow = VerticalWrapMode.Overflow;

            Button enter = MakeButton("Enter", box, 0.5f, 0f, 0.5f, 0f, "", 44, out Text enterLabel, Tone.Green);
            Place((RectTransform)enter.transform, new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(460f, 120f));
            TapGuardButton enterGuard = enter.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(enterGuard.OnTap, presenter.Enter);

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_floorText").objectReferenceValue = floor;
            so.FindProperty("_bossText").objectReferenceValue = boss;
            so.FindProperty("_recText").objectReferenceValue = rec;
            so.FindProperty("_powerText").objectReferenceValue = power;
            so.FindProperty("_rewardText").objectReferenceValue = reward;
            so.FindProperty("_bestText").objectReferenceValue = best;
            so.FindProperty("_milestoneText").objectReferenceValue = milestone;
            so.FindProperty("_enterButton").objectReferenceValue = enterGuard;
            so.FindProperty("_enterLabel").objectReferenceValue = enterLabel;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-175 (L-14) weekly raid popup: "raid" and "shop" tabs. The raid page is a card like the tower's (icon, level with
        /// arrows, boss, recommended and own power, reward, best share), the patterns hint, the week's entries and medals,
        /// then sweep and challenge. The shop page lists RaidService.Shop as rows with a medal price button.
        /// </summary>
        private static RaidPresenter BuildRaid(Transform hud, CombatSession session, ToastQueue toast)
        {
            RectTransform holder = Rect(RaidName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            RaidPresenter presenter = holder.gameObject.AddComponent<RaidPresenter>();
            RectTransform box = PopupWindow(holder, new Vector2(960f, 1320f), "raid.title", presenter.Close, out RectTransform popup);

            string[] tabKeys = { "raid.tab_raid", "raid.tab_shop" };
            var tabImages = new Image[2];
            RectTransform tabs = TopBand("Tabs", box, 92f, 76f, 40f, 40f);
            for (int i = 0; i < 2; i++)
            {
                Button tab = MakeButton("Tab" + i, tabs, i * 0.5f, 0f, (i + 1) * 0.5f, 1f, "", 32, out Text tabLabel, Tone.Gold);
                var tabRect = (RectTransform)tab.transform;
                tabRect.offsetMin = new Vector2(i == 0 ? 0f : 6f, 0f);
                tabRect.offsetMax = new Vector2(i == 0 ? -6f : 0f, 0f);
                tab.transition = Selectable.Transition.None;
                tabImages[i] = tab.GetComponent<Image>();
                Localize(tabLabel, tabKeys[i]);
                UnityEventTools.AddIntPersistentListener(tab.onClick, presenter.ShowPage, i);
            }

            // Raid page.
            RectTransform raidPage = Inset("RaidPage", box, 0f, 0f, 0f, 180f);
            RectTransform card = TopBand("Card", raidPage, 0f, 640f, 40f, 40f);
            UiSkin.Sliced(card.gameObject.AddComponent<Image>(), UiSkin.Card);
            card.GetComponent<Image>().raycastTarget = false;
            RectTransform tile = Box("Tile", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(150f, 150f));
            UiSkin.Sliced(Plain(tile, null), UiSkin.PlateSprite(Tone.Red));
            FixedIcon(tile, "raid", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 110f);
            Text level = InkText(TopBand("Level", card, 180f, 84f, 130f, 130f), 64, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            Button prev = MakeButton("Prev", card, 0f, 1f, 0f, 1f, "<", 52, out Text prevLabel, Tone.Blue);
            Place((RectTransform)prev.transform, new Vector2(0f, 1f), new Vector2(30f, -182f), new Vector2(96f, 80f));
            UnityEventTools.AddPersistentListener(prev.onClick, presenter.PrevLevel);
            Button next = MakeButton("Next", card, 1f, 1f, 1f, 1f, ">", 52, out Text nextLabel, Tone.Blue);
            Place((RectTransform)next.transform, new Vector2(1f, 1f), new Vector2(-30f, -182f), new Vector2(96f, 80f));
            UnityEventTools.AddPersistentListener(next.onClick, presenter.NextLevel);
            Text boss = InkText(TopBand("Boss", card, 268f, 50f, 20f, 20f), 34, TextAnchor.MiddleCenter, UiPalette.Ink);
            Text rec = InkText(TopBand("Rec", card, 326f, 50f, 20f, 20f), 34, TextAnchor.MiddleCenter, UiPalette.InkGood);
            Text power = InkText(TopBand("Power", card, 378f, 44f, 20f, 20f), 30, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            Text reward = InkText(TopBand("Reward", card, 428f, 92f, 20f, 20f), 30, TextAnchor.MiddleCenter, UiPalette.InkGold);
            reward.horizontalOverflow = HorizontalWrapMode.Wrap;
            reward.verticalOverflow = VerticalWrapMode.Overflow;
            Text best = InkText(TopBand("Best", card, 528f, 46f, 20f, 20f), 30, TextAnchor.MiddleCenter, UiPalette.InkMuted);
            Text patterns = InkText(TopBand("Patterns", card, 578f, 50f, 20f, 20f), 25, TextAnchor.MiddleCenter, UiPalette.InkBad);
            Localize(patterns, "raid.patterns");
            foreach (Text t in new[] { level, boss, rec, power, best, patterns }) t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text entries = InkText(TopBand("Entries", raidPage, 660f, 50f, 40f, 40f), 30, TextAnchor.MiddleCenter, UiPalette.InkTitle);
            entries.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform medalRow = TopBand("Medals", raidPage, 716f, 60f, 40f, 40f);
            FixedIcon(medalRow, "medal", new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, 0f), 56f);
            Text medals = InkText(Inset("Text", medalRow, 0f, 0f, 0f, 0f), 34, TextAnchor.MiddleCenter, UiPalette.InkGold);
            medals.rectTransform.offsetMin = new Vector2(60f, 0f);
            medals.horizontalOverflow = HorizontalWrapMode.Overflow;
            Button sweep = MakeButton("Sweep", raidPage, 0.5f, 0f, 0.5f, 0f, "", 40, out Text sweepLabel, Tone.Purple);
            Place((RectTransform)sweep.transform, new Vector2(0.5f, 0f), new Vector2(-225f, 46f), new Vector2(400f, 120f));
            Localize(sweepLabel, "dungeon.sweep");
            TapGuardButton sweepGuard = sweep.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(sweepGuard.OnTap, presenter.Sweep);
            Button enter = MakeButton("Enter", raidPage, 0.5f, 0f, 0.5f, 0f, "", 44, out Text enterLabel, Tone.Green);
            Place((RectTransform)enter.transform, new Vector2(0.5f, 0f), new Vector2(225f, 46f), new Vector2(400f, 120f));
            TapGuardButton enterGuard = enter.gameObject.AddComponent<TapGuardButton>();
            UnityEventTools.AddPersistentListener(enterGuard.OnTap, presenter.Enter);

            // Shop page.
            RectTransform shopPage = Inset("ShopPage", box, 0f, 0f, 0f, 180f);
            RectTransform shopMedalRow = TopBand("Medals", shopPage, 0f, 60f, 40f, 40f);
            FixedIcon(shopMedalRow, "medal", new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, 0f), 56f);
            Text shopMedals = InkText(Inset("Text", shopMedalRow, 0f, 0f, 0f, 0f), 34, TextAnchor.MiddleCenter, UiPalette.InkGold);
            shopMedals.rectTransform.offsetMin = new Vector2(60f, 0f);
            shopMedals.horizontalOverflow = HorizontalWrapMode.Overflow;
            string[] icons = { "awaken", "stone", "ticket", "book", "paw", "gem" };
            Tone[] tones = { Tone.Purple, Tone.Orange, Tone.Blue, Tone.Purple, Tone.Green, Tone.Blue };
            int count = SoloHero.Core.Stage.RaidService.Shop.Length;
            var names = new Text[count];
            var limits = new Text[count];
            var costs = new Text[count];
            var buys = new TapGuardButton[count];
            const float rowStep = 160f;
            for (int i = 0; i < count; i++)
            {
                RectTransform row = TopBand("Row" + i, shopPage, 76f + i * rowStep, rowStep - 14f, 34f, 34f);
                UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
                row.GetComponent<Image>().raycastTarget = false;
                RectTransform itemTile = Box("Tile", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(112f, 112f));
                UiSkin.Sliced(Plain(itemTile, null), UiSkin.PlateSprite(tones[i % tones.Length]));
                FixedIcon(itemTile, icons[i % icons.Length], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 80f);
                names[i] = InkText(TopBand("Name", row, 18f, 52f, 146f, 260f), 32, TextAnchor.MiddleLeft, UiPalette.InkTitle);
                names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                limits[i] = InkText(TopBand("Limit", row, 74f, 44f, 146f, 260f), 28, TextAnchor.MiddleLeft, UiPalette.InkMuted);
                limits[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                Button buy = MakeButton("Buy", row, 1f, 0.5f, 1f, 0.5f, "", 34, out costs[i], Tone.Gold);
                Place((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(230f, 96f));
                IconButton(buy, costs[i], "medal", 48f);
                buys[i] = buy.gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(buys[i].OnTap, presenter.Buy, i);
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_raidPage").objectReferenceValue = raidPage.gameObject;
            so.FindProperty("_shopPage").objectReferenceValue = shopPage.gameObject;
            SetArray(so, "_tabImages", tabImages);
            so.FindProperty("_tabIdle").objectReferenceValue = UiSkin.PlateSprite(Tone.Gray);
            so.FindProperty("_tabActive").objectReferenceValue = UiSkin.PlateSprite(Tone.Gold);
            so.FindProperty("_levelText").objectReferenceValue = level;
            so.FindProperty("_bossText").objectReferenceValue = boss;
            so.FindProperty("_recText").objectReferenceValue = rec;
            so.FindProperty("_powerText").objectReferenceValue = power;
            so.FindProperty("_rewardText").objectReferenceValue = reward;
            so.FindProperty("_bestText").objectReferenceValue = best;
            so.FindProperty("_entriesText").objectReferenceValue = entries;
            so.FindProperty("_medalText").objectReferenceValue = medals;
            so.FindProperty("_prevButton").objectReferenceValue = prev;
            so.FindProperty("_nextButton").objectReferenceValue = next;
            so.FindProperty("_enterButton").objectReferenceValue = enterGuard;
            so.FindProperty("_enterLabel").objectReferenceValue = enterLabel;
            so.FindProperty("_sweepButton").objectReferenceValue = sweepGuard;
            SetArray(so, "_itemNames", names);
            SetArray(so, "_itemLimits", limits);
            SetArray(so, "_itemCosts", costs);
            SetArray(so, "_itemButtons", buys);
            so.FindProperty("_shopMedalText").objectReferenceValue = shopMedals;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>
        /// D-128 daily shop popup: the tickets owned on top, then one card per ShopItem (icon, name, what it gives, price
        /// button).
        /// </summary>
        private static ShopPresenter BuildShop(Transform hud, ToastQueue toast)
        {
            RectTransform holder = Rect(ShopName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            ShopPresenter presenter = holder.gameObject.AddComponent<ShopPresenter>();
            // D-181: the store rows (VIP, gem bundles, gold bundle) above the daily rows, each block under a section label.
            int iapCount = SoloHero.Core.Economy.IapCatalog.Count;
            const int count = 5;
            // D-183: rows 8 px shorter make room for the purchase notice without making the window taller (16:9 fit).
            const float rowStep = 124f;
            const float sectionHeight = 40f;
            const float noticeHeight = 84f;
            float iapTop = 90f + sectionHeight + 6f;
            float noticeTop = iapTop + iapCount * rowStep - 2f;
            float dailyTop = noticeTop + noticeHeight + 8f + sectionHeight + 6f;
            RectTransform box = PopupWindow(holder, new Vector2(1000f, dailyTop + count * rowStep + 30f), "shop.title", presenter.Close, out RectTransform popup);

            Text iapSection = InkText(TopBand(ShopPresenter.StoreSectionName, box, 90f, sectionHeight, 44f, 44f), 28, TextAnchor.MiddleLeft, UiPalette.InkGold);
            iapSection.horizontalOverflow = HorizontalWrapMode.Overflow;
            Localize(iapSection, "shop.section_iap");
            string[] iapIcons = { "crown", "gem", "gem", "gem", "coin" };
            Tone[] iapTones = { Tone.Gold, Tone.Blue, Tone.Purple, Tone.Red, Tone.Gold };
            var iapNames = new Text[iapCount];
            var iapAmounts = new Text[iapCount];
            var iapButtons = new TapGuardButton[iapCount];
            var iapLabels = new Text[iapCount];
            for (int i = 0; i < iapCount; i++)
            {
                RectTransform row = ShopRow(box, "Iap" + i, iapTop + i * rowStep, rowStep, iapIcons[i], iapTones[i % iapTones.Length],
                    out iapNames[i], out iapAmounts[i], out iapLabels[i], Tone.Orange);
                iapButtons[i] = row.Find("Buy").gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(iapButtons[i].OnTap, presenter.BuyIap, i);
            }

            // D-183: what a buyer must be told before paying (withdrawal of the purchase, minors, refunds, the rates).
            Text notice = InkText(TopBand(ShopPresenter.StoreNoticeName, box, noticeTop, noticeHeight, 50f, 50f), 18, TextAnchor.UpperLeft, UiPalette.Ink);
            notice.horizontalOverflow = HorizontalWrapMode.Wrap;
            notice.verticalOverflow = VerticalWrapMode.Overflow;
            notice.lineSpacing = 0.95f;
            notice.raycastTarget = false;
            Localize(notice, "shop.iap_notice");

            RectTransform dailyBand = TopBand(ShopPresenter.DailySectionName, box, dailyTop - sectionHeight - 6f, sectionHeight, 44f, 44f);
            Text dailySection = InkText(Rect("Label", dailyBand, 0f, 0f, 0.3f, 1f), 28, TextAnchor.MiddleLeft, UiPalette.InkGold);
            dailySection.horizontalOverflow = HorizontalWrapMode.Overflow;
            Localize(dailySection, "shop.section_daily");
            Text tickets = InkText(Rect("Tickets", dailyBand, 0.3f, 0f, 1f, 1f), 24, TextAnchor.MiddleRight, UiPalette.InkTitle);
            tickets.horizontalOverflow = HorizontalWrapMode.Overflow;
            string[] icons = { "gift", "ticket", "ticket", "ticket", "coin" };
            Tone[] tones = { Tone.Green, Tone.Blue, Tone.Purple, Tone.Gold, Tone.Gold };
            var names = new Text[count];
            var amounts = new Text[count];
            var buttons = new TapGuardButton[count];
            var labels = new Text[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform row = ShopRow(box, "Row" + i, dailyTop + i * rowStep, rowStep, icons[i], tones[i], out names[i], out amounts[i], out labels[i], Tone.Green);
                buttons[i] = row.Find("Buy").gameObject.AddComponent<TapGuardButton>();
                UnityEventTools.AddIntPersistentListener(buttons[i].OnTap, presenter.Buy, i);
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_ticketsText").objectReferenceValue = tickets;
            SetArray(so, "_names", names);
            SetArray(so, "_amounts", amounts);
            SetArray(so, "_buttons", buttons);
            SetArray(so, "_buttonLabels", labels);
            SetArray(so, "_iapNames", iapNames);
            SetArray(so, "_iapAmounts", iapAmounts);
            SetArray(so, "_iapButtons", iapButtons);
            SetArray(so, "_iapLabels", iapLabels);
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>One shop row: a toned tile with an icon, a name and an amount line, and a price button named "Buy".</summary>
        private static RectTransform ShopRow(RectTransform box, string name, float top, float rowStep, string icon, Tone tone,
            out Text nameText, out Text amountText, out Text buttonLabel, Tone buttonTone)
        {
            RectTransform row = TopBand(name, box, top, rowStep - 10f, 34f, 34f);
            UiSkin.Sliced(row.gameObject.AddComponent<Image>(), UiSkin.Card);
            row.GetComponent<Image>().raycastTarget = false;
            RectTransform tile = Box("Tile", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(98f, 98f));
            UiSkin.Sliced(Plain(tile, null), UiSkin.PlateSprite(tone));
            FixedIcon(tile, icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 72f);
            nameText = InkText(TopBand("Name", row, 10f, 46f, 126f, 250f), 30, TextAnchor.MiddleLeft, UiPalette.InkTitle);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            amountText = InkText(TopBand("Amount", row, 58f, 54f, 126f, 250f), 22, TextAnchor.UpperLeft, UiPalette.Ink);
            amountText.horizontalOverflow = HorizontalWrapMode.Wrap;
            amountText.verticalOverflow = VerticalWrapMode.Overflow;
            Button buy = MakeButton("Buy", row, 1f, 0.5f, 1f, 0.5f, "", 28, out buttonLabel, buttonTone);
            Place((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(220f, 88f));
            return row;
        }

        /// <summary>D-114: pet looks index-aligned with PetCatalog (ArtBuilder writes Data/Art/Pet_{Id}.asset).</summary>
        private static CharacterArt[] PetArts()
        {
            var arts = new CharacterArt[SoloHero.Core.Pets.PetCatalog.Count];
            for (int i = 0; i < arts.Length; i++)
            {
                string id = SoloHero.Core.Pets.PetCatalog.All[i].Id;
                arts[i] = AssetDatabase.LoadAssetAtPath<CharacterArt>("Assets/SoloHero/Data/Art/Pet_" + char.ToUpperInvariant(id[0]) + id.Substring(1) + ".asset");
            }

            return arts;
        }

        /// <summary>
        /// D-100 daily dungeons: an entry popup with a gold and an EXP card (icon tile, title, description, entries left,
        /// reward per kill, enter), and the in-run banner under the top bar (name, seconds left, amount earned).
        /// </summary>
        private static DungeonPresenter BuildDungeon(Transform hud, CombatSession session, ToastQueue toast)
        {
            RectTransform holder = Rect(DungeonName, hud, 0f, 0f, 1f, 1f);
            holder.SetAsLastSibling();
            DungeonPresenter presenter = holder.gameObject.AddComponent<DungeonPresenter>();

            RectTransform banner = Box("Banner", holder, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 128f)), new Vector2(700f, 128f));
            UiSkin.Sliced(banner.gameObject.AddComponent<Image>(), UiSkin.Pill);
            banner.GetComponent<Image>().raycastTarget = false;
            Text bannerTitle = MakeText("Title", banner, 0.07f, 0.5f, 0.62f, 0.94f, "", 34, TextAnchor.MiddleLeft);
            Text bannerTime = MakeText("Time", banner, 0.6f, 0.5f, 0.93f, 0.94f, "", 34, TextAnchor.MiddleRight);
            bannerTime.color = UiPalette.HudGold;
            Text bannerEarned = MakeText("Earned", banner, 0.05f, 0.06f, 0.95f, 0.52f, "", 34, TextAnchor.MiddleCenter);
            bannerEarned.color = UiPalette.HudGood;
            // D-170: leave the run early (genre standard); sits under the banner's right end.
            Button leave = MakeButton("Leave", banner, 1f, 0f, 1f, 0f, "", 30, out Text leaveLabel, Tone.Red);
            Place((RectTransform)leave.transform, new Vector2(1f, 0f), new Vector2(0f, -84f), new Vector2(190f, 76f));
            Localize(leaveLabel, "dungeon.leave");
            UnityEventTools.AddPersistentListener(leave.onClick, presenter.Leave);
            banner.gameObject.SetActive(false);

            // D-165: a third card for the score dungeon; D-174: a fourth for the material dungeon, cards shorter again.
            RectTransform box = PopupWindow(holder, new Vector2(980f, 1640f), "dungeon.title", presenter.Close, out RectTransform popup);
            string[] icons = { "coin", "star", "skull", "awaken" };
            Tone[] tones = { Tone.Gold, Tone.Blue, Tone.Red, Tone.Purple };
            string[] names = { "dungeon.gold", "dungeon.exp", "dungeon.score", "dungeon.material" };
            string[] descs = { "dungeon.gold_desc", "dungeon.exp_desc", "dungeon.score_desc", "dungeon.material_desc" };
            const int cards = 4;
            var tickets = new Text[cards];
            var rewards = new Text[cards];
            var stones = new Text[cards];
            var enters = new Button[cards];
            var sweeps = new Button[cards];
            for (int i = 0; i < cards; i++)
            {
                RectTransform card = TopBand("Card" + i, box, 96f + i * 382f, 366f, 36f, 36f);
                UiSkin.Sliced(card.gameObject.AddComponent<Image>(), UiSkin.Card);
                RectTransform tile = Box("Tile", card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(160f, 160f));
                UiSkin.Sliced(Plain(tile, null), UiSkin.PlateSprite(tones[i]));
                FixedIcon(tile, icons[i], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 104f);
                Localize(InkText(TopBand("Name", card, 22f, 56f, 210f, 30f), 42, TextAnchor.MiddleLeft, UiPalette.InkTitle), names[i]);
                Text desc = InkText(TopBand("Desc", card, 82f, 70f, 210f, 30f), 27, TextAnchor.UpperLeft, UiPalette.Ink);
                desc.horizontalOverflow = HorizontalWrapMode.Wrap;
                desc.verticalOverflow = VerticalWrapMode.Overflow;
                Localize(desc, descs[i]);
                // D-143: the breakthrough stones a run pays (or when the dungeons open), under the description.
                stones[i] = InkText(TopBand("Stones", card, 146f, 44f, 210f, 30f), 30, TextAnchor.MiddleLeft, UiPalette.InkGood);
                stones[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform ticketChip = Box("TicketChip", card, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(104f, -192f), new Vector2(150f, 48f));
                UiSkin.Sliced(Plain(ticketChip, null), UiSkin.LevelBadge);
                tickets[i] = AddText(Inset("Tickets", ticketChip, 0f, 2f, 0f, 0f), 28, TextAnchor.MiddleCenter);
                UiSkin.ButtonText(tickets[i], Tone.Blue);
                // D-161: per kill on the first line, the sweep's pay on the second; sweep and enter side by side.
                rewards[i] = InkText(BottomBand("Reward", card, 24f, 86f, 40f, 460f), 32, TextAnchor.MiddleLeft, UiPalette.InkGold);
                rewards[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                rewards[i].verticalOverflow = VerticalWrapMode.Overflow;
                rewards[i].supportRichText = true;
                sweeps[i] = MakeButton("Sweep", card, 1f, 0f, 1f, 0f, "", 36, out Text sweepLabel, Tone.Purple);
                var sweepRect = (RectTransform)sweeps[i].transform;
                sweepRect.pivot = new Vector2(1f, 0f);
                sweepRect.offsetMin = new Vector2(-440f, 24f);
                sweepRect.offsetMax = new Vector2(-240f, 120f);
                Localize(sweepLabel, "dungeon.sweep");
                UnityEventTools.AddIntPersistentListener(sweeps[i].onClick, presenter.Sweep, i);
                enters[i] = MakeButton("Enter", card, 1f, 0f, 1f, 0f, "", 40, out Text enterLabel, Tone.Green);
                var enterRect = (RectTransform)enters[i].transform;
                enterRect.pivot = new Vector2(1f, 0f);
                enterRect.offsetMin = new Vector2(-228f, 24f);
                enterRect.offsetMax = new Vector2(-28f, 120f);
                Localize(enterLabel, "dungeon.enter");
                UnityEventTools.AddIntPersistentListener(enters[i].onClick, presenter.Enter, i);
            }

            var so = new SerializedObject(presenter);
            so.FindProperty("_popup").objectReferenceValue = popup.gameObject;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_toast").objectReferenceValue = toast;
            SetArray(so, "_ticketTexts", tickets);
            SetArray(so, "_rewardTexts", rewards);
            SetArray(so, "_stoneTexts", stones);
            SetArray(so, "_enterButtons", enters);
            SetArray(so, "_sweepButtons", sweeps);
            so.FindProperty("_banner").objectReferenceValue = banner.gameObject;
            so.FindProperty("_bannerTitle").objectReferenceValue = bannerTitle;
            so.FindProperty("_bannerTime").objectReferenceValue = bannerTime;
            so.FindProperty("_bannerEarned").objectReferenceValue = bannerEarned;
            so.FindProperty("_leave").objectReferenceValue = leave.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            return presenter;
        }

        /// <summary>One left-rail reward: a round candy button with a 4x icon, an ad badge, and a caption chip under it.</summary>
        private static TapGuardButton RailButton(RectTransform rail, string name, int index, string icon, Tone tone, out Text caption)
        {
            RectTransform slot = Box(name, rail, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -index * RailStep), new Vector2(RailItem + 40f, RailStep));
            Button button = MakeButton("Button", slot, 0.5f, 1f, 0.5f, 1f, "", 22, out Text unused, tone);
            Object.DestroyImmediate(unused.gameObject);
            Place((RectTransform)button.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(RailItem, RailItem));
            Image face = button.GetComponent<Image>();
            face.sprite = UiSkin.RoundSprite(tone);
            face.type = Image.Type.Simple;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = Color.white, pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f),
                selectedColor = Color.white, disabledColor = new Color(0.6f, 0.6f, 0.65f, 1f), colorMultiplier = 1f, fadeDuration = 0.08f
            };
            FixedIcon(button.transform, icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 64f);
            RectTransform badge = Box("Ad", button.transform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, -10f), new Vector2(44f, 44f));
            Plain(badge, UiSkin.Icon("tv"));

            RectTransform chip = BottomBand("CaptionChip", slot, 14f, 38f, 0f, 0f);
            UiSkin.Sliced(Plain(chip, null), UiSkin.Caption);
            caption = AddText(Inset("Caption", chip, 4f, 0f, 4f, 0f), 24, TextAnchor.MiddleCenter);
            caption.verticalOverflow = VerticalWrapMode.Overflow;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button.gameObject.AddComponent<TapGuardButton>();
        }

        private static void BuildDamageText(Transform hud, CombatSession session)
        {
            // Last sibling: numbers draw over the battle HUD. Raycasts off so they never block taps.
            RectTransform layer = Rect(DamageLayerName, hud, 0f, 0f, 1f, 1f);
            layer.SetAsLastSibling();
            SubCanvas(layer.gameObject, false);
            RectTransform templateRect = Rect("DamageTextTemplate", layer, 0.5f, 0.5f, 0.5f, 0.5f);
            templateRect.sizeDelta = new Vector2(360f, 70f);
            // Plate first so it draws under the text; only skill-name labels switch it on.
            RectTransform plate = Box("Plate", templateRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 64f));
            Image plateImage = plate.gameObject.AddComponent<Image>();
            UiSkin.Sliced(plateImage, UiSkin.Pill);
            plateImage.color = new Color(1f, 1f, 1f, 0.95f);
            plateImage.raycastTarget = false;
            plate.gameObject.SetActive(false);
            RectTransform labelRect = Rect("Label", templateRect, 0f, 0f, 1f, 1f);
            Text label = labelRect.gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = 38;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            Outline outline = labelRect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.06f, 0.16f, 1f);
            outline.effectDistance = new Vector2(3.5f, -3.5f);
            Shadow shadow = labelRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.02f, 0.1f, 0.6f);
            shadow.effectDistance = new Vector2(0f, -5f);
            DamageText template = templateRect.gameObject.AddComponent<DamageText>();
            var templateSo = new SerializedObject(template);
            templateSo.FindProperty("_label").objectReferenceValue = label;
            templateSo.FindProperty("_plate").objectReferenceValue = plate;
            templateSo.ApplyModifiedPropertiesWithoutUndo();
            templateRect.gameObject.SetActive(false);

            DamageTextPool pool = layer.gameObject.AddComponent<DamageTextPool>();
            var so = new SerializedObject(pool);
            so.FindProperty("_template").objectReferenceValue = template;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_layer").objectReferenceValue = layer;
            so.FindProperty("_normalSize").intValue = 38;
            so.FindProperty("_critSize").intValue = 60;
            so.FindProperty("_skillSize").intValue = 48;
            so.FindProperty("_dotSize").intValue = 34;
            so.FindProperty("_comboSize").intValue = 52;
            so.FindProperty("_petSize").intValue = 40;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// D-111 / D-127 combat power pill left of the stage plate: label, the number, and the fight's recommended
        /// combat power under it (green / red); a green "+N" floats up on every rise and a centre banner shows big jumps.
        /// </summary>
        private static void BuildCombatPower(Transform hud)
        {
            RectTransform pill = Box("CombatPower", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-268f, -(TopBarHeight + 8f)), new Vector2(226f, 120f));
            UiSkin.Sliced(Plain(pill, null), UiSkin.Pill);
            pill.GetComponent<Image>().raycastTarget = false;
            FixedIcon(pill, "atk", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 6f), 54f);
            Text label = AddText(Box("Label", pill, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -6f), new Vector2(150f, 28f)), 22, TextAnchor.MiddleLeft);
            label.color = UiPalette.HudGold;
            Localize(label, "cp.label");
            Text value = AddText(Box("Value", pill, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -32f), new Vector2(150f, 48f)), 40, TextAnchor.MiddleLeft);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text rec = AddText(Box("Rec", pill, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 6f), new Vector2(204f, 30f)), 22, TextAnchor.MiddleLeft);
            rec.horizontalOverflow = HorizontalWrapMode.Overflow;

            RectTransform bannerRect = Box("CpBanner", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -(TopBarHeight + 380f)), new Vector2(700f, 116f));
            UiSkin.Sliced(Plain(bannerRect, null), UiSkin.Pill);
            bannerRect.GetComponent<Image>().raycastTarget = false;
            FixedIcon(bannerRect, "atk", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), 72f);
            Text bannerText = AddText(Inset("Text", bannerRect, 100f, 6f, 24f, 6f), 44, TextAnchor.MiddleCenter);
            bannerText.color = UiPalette.HudGold;
            bannerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            CanvasGroup bannerGroup = bannerRect.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerGroup.blocksRaycasts = false;
            RectTransform gainRect = Box("Gain", pill, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(180f, 44f));
            Text gain = AddText(gainRect, 32, TextAnchor.MiddleLeft);
            gain.color = UiPalette.HudGood;
            gain.horizontalOverflow = HorizontalWrapMode.Overflow;
            CanvasGroup gainGroup = gainRect.gameObject.AddComponent<CanvasGroup>();
            gainGroup.alpha = 0f;
            gainGroup.blocksRaycasts = false;

            CombatPowerPresenter presenter = pill.gameObject.AddComponent<CombatPowerPresenter>();
            var so = new SerializedObject(presenter);
            so.FindProperty("_value").objectReferenceValue = value;
            so.FindProperty("_gain").objectReferenceValue = gain;
            so.FindProperty("_gainGroup").objectReferenceValue = gainGroup;
            so.FindProperty("_session").objectReferenceValue = Object.FindObjectOfType<CombatSession>();
            so.FindProperty("_rec").objectReferenceValue = rec;
            so.FindProperty("_banner").objectReferenceValue = bannerGroup;
            so.FindProperty("_bannerText").objectReferenceValue = bannerText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// D-111 guide quest bar under the left rail: scroll icon, quest and progress, reward on the right. Gold and
        /// pulsing once done; tap to claim or to jump to where the quest is made. Panels and toast are wired later.
        /// </summary>
        private static void BuildGuideQuest(Transform hud)
        {
            // Right of the left rail, in the sky between the boss bar / dungeon banner (down to TopBarHeight + 256) and the
            // hero: under the rails it covered the hero's head on 16:9 screens, where the battle field sits higher.
            RectTransform bar = Box("GuideQuest", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(RailInset + RailItem + 52f, -(TopBarHeight + 268f)), new Vector2(476f, 100f));
            Image background = Plain(bar, null);
            UiSkin.Sliced(background, UiSkin.Pill);
            background.raycastTarget = true;
            FixedIcon(bar, "quest", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), 70f);
            Text title = AddText(Box("Title", bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -10f), new Vector2(286f, 42f)), 27, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text progress = AddText(Box("Progress", bar, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(90f, 10f), new Vector2(286f, 38f)), 25, TextAnchor.MiddleLeft);
            progress.color = UiPalette.HudGold;
            Image rewardIcon = Plain(Box("RewardIcon", bar, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-48f, 12f), new Vector2(46f, 46f)), UiSkin.Icon("gem"));
            rewardIcon.preserveAspect = true;
            UiPunch rewardPunch = rewardIcon.gameObject.AddComponent<UiPunch>();
            Text reward = AddText(Box("Reward", bar, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-48f, -24f), new Vector2(96f, 30f)), 24, TextAnchor.MiddleCenter);
            reward.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiPulse pulse = bar.gameObject.AddComponent<UiPulse>();
            pulse.enabled = false;
            Button button = bar.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = background;
            bar.gameObject.AddComponent<PressScale>();

            GuideQuestPresenter presenter = bar.gameObject.AddComponent<GuideQuestPresenter>();
            UnityEventTools.AddPersistentListener(button.onClick, presenter.OnTap);
            var so = new SerializedObject(presenter);
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_progress").objectReferenceValue = progress;
            so.FindProperty("_reward").objectReferenceValue = reward;
            so.FindProperty("_rewardIcon").objectReferenceValue = rewardIcon;
            so.FindProperty("_gemSprite").objectReferenceValue = UiSkin.Icon("gem");
            so.FindProperty("_goldSprite").objectReferenceValue = UiSkin.Icon("coin");
            so.FindProperty("_background").objectReferenceValue = background;
            so.FindProperty("_idleSprite").objectReferenceValue = UiSkin.Pill;
            so.FindProperty("_readySprite").objectReferenceValue = UiSkin.PlateSprite(Tone.Gold);
            so.FindProperty("_pulse").objectReferenceValue = pulse;
            so.FindProperty("_rewardPunch").objectReferenceValue = rewardPunch;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>D-111: hands the guide quest bar the tab host, the summon panel and the toast once they exist.</summary>
        private static void WireGuideQuest(Transform hud, PanelHost panels, GachaPanelPresenter gacha, ToastQueue toast)
        {
            Transform bar = hud.Find("GuideQuest");
            GuideQuestPresenter presenter = bar != null ? bar.GetComponent<GuideQuestPresenter>() : null;
            if (presenter == null) return;
            var so = new SerializedObject(presenter);
            so.FindProperty("_panels").objectReferenceValue = panels;
            so.FindProperty("_gacha").objectReferenceValue = gacha;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// D-112: the battle's dark sticker outline for a UI character (uGUI Outline copies the sprite one texel each
        /// way in the outline colour); <paramref name="texel"/> is the flipbook's scale, one sprite pixel in canvas units.
        /// </summary>
        private static void PixelOutline(Image image, float texel)
        {
            if (image == null) return;
            Outline outline = image.GetComponent<Outline>();
            if (outline == null) outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.08f, 0.19f, 1f);
            outline.effectDistance = new Vector2(texel, -texel);
            outline.useGraphicAlpha = true;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDeep(parent.GetChild(i), name);
                if (found != null) return found;
            }

            return null;
        }

        private static void BuildTutorial(RectTransform root, CombatSession session, ToastQueue toast, GameObject characterPanel, GachaPanelPresenter gacha)
        {
            RectTransform banner = Box("TutorialBanner", root, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 84f));
            UiSkin.Sliced(banner.gameObject.AddComponent<Image>(), UiSkin.PlateSprite(Tone.Orange));
            banner.GetComponent<Image>().raycastTarget = false;
            Text label = MakeText("Label", banner, 0f, 0f, 1f, 1f, "", 32, TextAnchor.MiddleCenter);
            label.rectTransform.offsetMin = new Vector2(20f, 4f);
            label.rectTransform.offsetMax = new Vector2(-20f, 0f);
            UiSkin.ButtonText(label, Tone.Orange);
            banner.gameObject.AddComponent<UiPulse>();
            banner.gameObject.SetActive(false);

            // D-111: a bobbing hand over the ATK upgrade button while the upgrade hint is up.
            RectTransform pointer = Box("TutorialPointer", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112f, 112f));
            Image hand = Plain(pointer, UiSkin.Icon("hand"));
            hand.raycastTarget = false;
            pointer.gameObject.SetActive(false);
            Transform lane = FindDeep(characterPanel != null ? characterPanel.transform : null, "Lane1");
            Transform buy = lane != null ? lane.Find("Buy") : null;
            if (buy == null) Debug.LogWarning("[UI] ATK upgrade button not found for the tutorial pointer");

            TutorialHints hints = root.gameObject.AddComponent<TutorialHints>();
            var so = new SerializedObject(hints);
            so.FindProperty("_banner").objectReferenceValue = banner.gameObject;
            so.FindProperty("_bannerText").objectReferenceValue = label;
            so.FindProperty("_toast").objectReferenceValue = toast;
            so.FindProperty("_session").objectReferenceValue = session;
            so.FindProperty("_gacha").objectReferenceValue = gacha;
            so.FindProperty("_pointer").objectReferenceValue = pointer;
            so.FindProperty("_pointerTarget").objectReferenceValue = buy as RectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ToastQueue BuildToast(RectTransform root)
        {
            RectTransform box = Box("Toast", root, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 88f));
            // Drawn over every popup: a toast answering a tap inside a popup (shop, daily, account ...) was hidden under
            // the popup's dim, because the popups are later siblings of the growth UI that holds the toast.
            Canvas toastCanvas = box.gameObject.AddComponent<Canvas>();
            toastCanvas.overrideSorting = true;
            Canvas hudCanvas = root.parent != null ? root.parent.GetComponent<Canvas>() : null;
            toastCanvas.sortingOrder = (hudCanvas != null ? hudCanvas.sortingOrder : 0) + 20;
            UiSkin.Sliced(box.gameObject.AddComponent<Image>(), UiSkin.Pill);
            box.GetComponent<Image>().raycastTarget = false;
            box.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.AddComponent<PopupIntro>();
            Text label = MakeText("Label", box, 0f, 0f, 1f, 1f, "", 34, TextAnchor.MiddleCenter);
            label.rectTransform.offsetMin = new Vector2(24f, 0f);
            label.rectTransform.offsetMax = new Vector2(-24f, 0f);
            ToastQueue toast = root.gameObject.AddComponent<ToastQueue>();
            var so = new SerializedObject(toast);
            so.FindProperty("_root").objectReferenceValue = box.gameObject;
            so.FindProperty("_label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            return toast;
        }

        /// <summary>
        /// Portrait layout (E7-01): characters stand on the ground line at 50% of the screen height, so nothing
        /// interactive may sit in 45-62%. The challenge button rides next to the stage plate; skills sit above the panel.
        /// </summary>
        private static void MoveChallengeButton(Transform hud)
        {
            Localize(FindLabel(hud, "FailPanel/Retry"), "hud.retry");
            Localize(FindLabel(hud, "FailPanel/Retreat"), "hud.retreat");
            Localize(FindLabel(hud, "Challenge"), "hud.challenge");

            Transform oldBar = hud.Find("TopBar");
            if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);
            foreach (string stale in new[] { "StagePlate", "BossBar", "GemCount", "CombatPower", "CpBanner", "GuideQuest" })
            {
                Transform t = hud.Find(stale);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            // D-106 / D-108: a navy strip TopBarHeight units tall across the top.
            RectTransform bar = Rect("TopBar", hud, 0f, 1f, 1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(0f, -TopBarHeight);
            bar.offsetMax = Vector2.zero;
            Image barImage = bar.gameObject.AddComponent<Image>();
            UiSkin.Sliced(barImage, UiSkin.HudBar);
            barImage.raycastTarget = false;
            bar.SetSiblingIndex(1);
            SkinHud(hud, bar);
        }

        /// <summary>
        /// D-106 / D-108 HUD: top bar (round portrait with level badge, job name, HP and EXP gauges, gold and gem pills), the
        /// stage plate under it (stage, kill gauge; tap for stage select) with the challenge button beside it, the boss
        /// bar and timer, the fail window and the skill bar. The scene's own texts (Gold, Stage, Kills, BossTimer) and
        /// buttons are placed and restyled here; everything else is rebuilt.
        /// </summary>
        private static void SkinHud(Transform hud, RectTransform bar)
        {
            BattleHud battleHud = Object.FindObjectOfType<BattleHud>();
            var so = battleHud != null ? new SerializedObject(battleHud) : null;

            // Round portrait: sky disc (also the mask), the job look's idle loop cropped to the head, gold ring, level.
            RectTransform avatar = Box("Avatar", bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(112f, 112f));
            Image disc = Plain(avatar, UiSkin.AvatarDisc);
            disc.preserveAspect = false;
            Mask mask = avatar.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            CharacterArt heroArt = AssetDatabase.LoadAssetAtPath<CharacterArt>(HeroArtPath);
            // The chibi face sits about 21 px above and 7 px left of the foot pivot; at 4x that centres it in the disc.
            RectTransform face = Box("Hero", avatar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(28f, -28f), new Vector2(96f, 96f));
            Plain(face, heroArt != null && heroArt.idle.Length > 0 ? heroArt.idle[0] : null).preserveAspect = false;
            UiFlipbook faceBook = face.gameObject.AddComponent<UiFlipbook>();
            var faceSo = new SerializedObject(faceBook);
            faceSo.FindProperty("_art").objectReferenceValue = heroArt;
            SetArray(faceSo, "_jobs", JobArts());
            faceSo.FindProperty("_scale").floatValue = 4f;
            faceSo.ApplyModifiedPropertiesWithoutUndo();
            PixelOutline(face.GetComponent<Image>(), 4f);
            Plain(Box("Ring", bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(112f, 112f)), UiSkin.AvatarRing);
            RectTransform lvBadge = Box("LevelBadge", bar, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(68f, -116f), new Vector2(100f, 40f));
            UiSkin.Sliced(Plain(lvBadge, null), UiSkin.LevelBadge);
            Text heroLevel = AddText(Inset("Label", lvBadge, 2f, 2f, 2f, 0f), 24, TextAnchor.MiddleCenter);
            UiSkin.ButtonText(heroLevel, Tone.Blue);

            const float barsX = 140f;
            const float barsW = 320f;
            Text heroName = AddText(Box("HeroName", bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(barsX + 4f, -8f), new Vector2(barsW, 40f)), 30, TextAnchor.MiddleLeft);
            heroName.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform hpWell = Box("HeroHp", bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(barsX, -52f), new Vector2(barsW, 34f));
            RectTransform hpFill = Gauge(hpWell, UiSkin.FillRed);
            Text hpText = AddText(Inset("Label", hpWell, 8f, 0f, 14f, 0f), 24, TextAnchor.MiddleRight);
            RectTransform expWell = Box("HeroExp", bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(barsX, -92f), new Vector2(barsW, 28f));
            RectTransform expFill = Gauge(expWell, UiSkin.FillBlue);
            Text expTag = AddText(Inset("Tag", expWell, 12f, 0f, 0f, 0f), 20, TextAnchor.MiddleLeft);
            expTag.color = UiPalette.HudGem;
            Localize(expTag, "char.exp");
            Text expText = AddText(Inset("Label", expWell, 0f, 0f, 14f, 0f), 20, TextAnchor.MiddleRight);
            foreach (Text t in new[] { hpText, expTag, expText }) t.verticalOverflow = VerticalWrapMode.Overflow;

            // Currencies: gold and gem pills on the right, the icon overlapping each pill's left end.
            TopPill(bar, "GoldPill", 626f, 226f, "coin");
            TopText(hud, "Gold", new Vector2(0f, 1f), new Vector2(684f, -30f), new Vector2(156f, 56f), 34, TextAnchor.MiddleRight, UiPalette.HudGold);
            TopPill(bar, "GemPill", 870f, 196f, "gem");
            Text gem = AddText(Box("GemCount", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(926f, -30f), new Vector2(126f, 56f)), 34, TextAnchor.MiddleRight);
            gem.text = "0";
            gem.color = UiPalette.HudGem;
            gem.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Stage plate under the bar: "2-7" over a kill gauge with "4 / 12"; tapping the number opens stage select.
            RectTransform plate = Box("StagePlate", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 8f)), new Vector2(300f, 112f));
            UiSkin.Sliced(Plain(plate, null), UiSkin.Pill);
            plate.GetComponent<Image>().raycastTarget = false;
            plate.SetSiblingIndex(2);
            RectTransform killWell = Box("KillGauge", plate, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(232f, 30f));
            RectTransform killFill = Gauge(killWell, UiSkin.FillGold);
            // The stage number's rect covers the whole plate so a tap anywhere on it opens stage select.
            TopText(hud, "Stage", new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 14f)), new Vector2(300f, 104f), 50, TextAnchor.UpperCenter, Color.white);
            TopText(hud, "Kills", new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 8f + 112f - 47f)), new Vector2(232f, 30f), 22, TextAnchor.MiddleCenter, Color.white);

            BuildCombatPower(hud);
            BuildGuideQuest(hud);
            // The power-up banner overlaps the guide quest bar's lower edge: draw it in front while it shows.
            hud.Find("CpBanner").SetAsLastSibling();

            // Boss HP bar: name on the left inside a red gauge under the stage plate; the timer sits under it.
            RectTransform bossBar = Box("BossBar", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 132f)), new Vector2(720f, 62f));
            RectTransform bossFill = Gauge(bossBar, UiSkin.FillRed);
            Text bossName = MakeText("Name", bossBar, 0.03f, 0f, 0.97f, 1f, "", 32, TextAnchor.MiddleLeft);
            FixedIcon(bossBar, "skull", new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30f, 0f), 64f);
            foreach (Graphic g in bossBar.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            bossBar.gameObject.SetActive(false);

            Text timer = hud.Find("BossTimer") != null ? hud.Find("BossTimer").GetComponent<Text>() : null;
            if (timer != null)
            {
                TopText(hud, "BossTimer", new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 200f)), new Vector2(300f, 80f), 64, TextAnchor.MiddleCenter, new Color(1f, 0.62f, 0.5f, 1f));
            }

            if (so != null)
            {
                so.FindProperty("_bossBar").objectReferenceValue = bossBar.gameObject;
                so.FindProperty("_bossFill").objectReferenceValue = bossFill;
                so.FindProperty("_bossName").objectReferenceValue = bossName;
                so.FindProperty("_gemText").objectReferenceValue = gem;
                so.FindProperty("_heroNameText").objectReferenceValue = heroName;
                so.FindProperty("_heroLevelText").objectReferenceValue = heroLevel;
                so.FindProperty("_heroHpFill").objectReferenceValue = hpFill;
                so.FindProperty("_heroHpText").objectReferenceValue = hpText;
                so.FindProperty("_heroExpFill").objectReferenceValue = expFill;
                so.FindProperty("_heroExpText").objectReferenceValue = expText;
                so.FindProperty("_killFill").objectReferenceValue = killFill;
            }

            // Challenge: an orange pill with a skull right of the stage plate, gently pulsing while it is offered.
            Transform challenge = hud.Find("Challenge");
            if (challenge != null)
            {
                Place((RectTransform)challenge, new Vector2(0.5f, 1f), new Vector2(262f, -(TopBarHeight + 64f)), new Vector2(196f, 92f));
                ((RectTransform)challenge).pivot = new Vector2(0.5f, 0.5f);
                StyleExisting(hud, "Challenge", Tone.Orange, 36);
                Button challengeButton = challenge.GetComponent<Button>();
                Text challengeLabel = challenge.GetComponentInChildren<Text>(true);
                if (challengeButton != null && challengeLabel != null) IconButton(challengeButton, challengeLabel, "skull", 44f);
                UiPulse stalePulse = challenge.GetComponent<UiPulse>();
                if (stalePulse != null) Object.DestroyImmediate(stalePulse);
                // The button itself has PressScale; only its skull beats so the two never fight over the scale.
                Transform skull = challenge.Find("Icon");
                if (skull != null) skull.gameObject.AddComponent<UiPulse>();
            }

            Text prompt = hud.Find("RetreatPrompt") != null ? hud.Find("RetreatPrompt").GetComponent<Text>() : null;
            if (prompt != null)
            {
                SetAnchors(hud, "RetreatPrompt", 0.1f, 0.64f, 0.9f, 0.69f);
                prompt.font = _font;
                prompt.fontSize = 38;
                UiSkin.TextShadow(prompt);
            }

            // Fail window: a cream window over the battle with retry (green) and retreat (red).
            Transform fail = hud.Find("FailPanel");
            if (fail != null)
            {
                Place((RectTransform)fail, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(880f, 250f));
                Image failImage = fail.GetComponent<Image>();
                if (failImage != null) UiSkin.Sliced(failImage, UiSkin.Window);
                SetAnchors(fail, "Retry", 0.06f, 0.2f, 0.48f, 0.8f);
                SetAnchors(fail, "Retreat", 0.52f, 0.2f, 0.94f, 0.8f);
            }

            StyleExisting(hud, "FailPanel/Retry", Tone.Green, 40);
            StyleExisting(hud, "FailPanel/Retreat", Tone.Red, 40);

            BuildSkillBar(hud, battleHud, so);
            if (so != null) so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// D-078 skill bar above the panel: one square per slot with the skill icon in a grade frame, a radial
        /// cooldown with seconds, and a lock with the opening hero level. Tapping casts the slot now. Above the slots:
        /// the main attack (left), the 2nd job's ultimate next to it, and the AUTO toggle (right).
        /// </summary>
        private static void BuildSkillBar(Transform hud, BattleHud battleHud, SerializedObject so)
        {
            foreach (string stale in new[] { "Skill1", "Skill2", "Skill3", SkillBarName, SkillAutoName, BasicSkillName, UltimateSkillName })
            {
                Transform t = hud.Find(stale);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            int count = new SoloHero.Core.Config.BalanceValues().SKILL_SLOT_COUNT;
            const float slotSize = 124f;
            const float slotStep = 168f;
            RectTransform bar = Rect(SkillBarName, hud, 0f, PanelTop, 1f, PanelTop);
            bar.offsetMin = new Vector2(0f, 18f);
            bar.offsetMax = new Vector2(0f, 18f + slotSize);
            SubCanvas(bar.gameObject, true);
            // D-104: one more entry after the equip slots for the second job's ultimate, next to the basic skill.
            int total = count + 1;
            var icons = new Image[total];
            var frames = new Image[total];
            var cooldowns = new Image[total];
            var times = new Text[total];
            var locks = new Text[total];
            var punches = new UiPunch[total];
            var castGlows = new Image[total];
            var readyMarks = new GameObject[total];
            Sprite lockSprite = UiSkin.Icon("lock");
            float firstX = (1080f - (count - 1) * slotStep) / 2f;
            for (int i = 0; i < total; i++)
            {
                bool ultimate = i == count;
                RectTransform slot;
                Vector2 inner;
                if (ultimate)
                {
                    // D-178: where the basic-skill box stood (the main attack is no longer shown as a slot).
                    slot = Rect(UltimateSkillName, hud, 0f, PanelTop, 0f, PanelTop);
                    slot.pivot = new Vector2(0f, 0f);
                    slot.anchoredPosition = new Vector2(24f, 18f + slotSize + 26f);
                    slot.sizeDelta = new Vector2(104f, 104f);
                    inner = new Vector2(80f, 80f);
                }
                else
                {
                    slot = Box("Slot" + i, bar, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(firstX + i * slotStep, 0f), new Vector2(slotSize, slotSize));
                    inner = new Vector2(100f, 100f);
                }

                frames[i] = slot.gameObject.AddComponent<Image>();
                UiSkin.Sliced(frames[i], UiSkin.SlotDark);
                Button button = slot.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                if (battleHud != null) UnityEventTools.AddIntPersistentListener(button.onClick, battleHud.CastSlot, i);
                punches[i] = slot.gameObject.AddComponent<UiPunch>();

                icons[i] = Plain(Box("Icon", slot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, inner), null);

                RectTransform overlay = Box("Cooldown", slot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, inner + new Vector2(8f, 8f));
                cooldowns[i] = overlay.gameObject.AddComponent<Image>();
                cooldowns[i].sprite = UiSkin.Veil;
                cooldowns[i].color = new Color(0.05f, 0.03f, 0.12f, 0.72f);
                cooldowns[i].type = Image.Type.Filled;
                cooldowns[i].fillMethod = Image.FillMethod.Radial360;
                cooldowns[i].fillOrigin = (int)Image.Origin360.Top;
                cooldowns[i].fillClockwise = false;
                cooldowns[i].fillAmount = 0f;
                cooldowns[i].raycastTarget = false;

                // D-097: the seconds sit in the lower-right corner so the radial sweep and the icon stay readable.
                times[i] = MakeText("Time", slot, 0.25f, 0.02f, 0.96f, 0.5f, "", 36, TextAnchor.LowerRight);

                // D-085 manual mode: a pulsing ring on slots that can be tapped now.
                RectTransform ready = Box("Ready", slot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(slotSize + 30f, slotSize + 30f));
                UiSkin.Sliced(Plain(ready, null), UiSkin.Selection);
                ready.gameObject.AddComponent<UiPulse>();
                ready.gameObject.SetActive(false);
                readyMarks[i] = ready.gameObject;

                // D-146: a soft burst over the slot when its skill goes off (BattleHud fades and grows it).
                RectTransform castGlow = Box("CastGlow", slot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(slotSize + 70f, slotSize + 70f));
                castGlows[i] = Plain(castGlow, UiSkin.Hd("hd_glow"));
                castGlows[i].enabled = false;

                locks[i] = MakeText("Lock", slot, 0f, 0.04f, 1f, 0.42f, "", 26, TextAnchor.MiddleCenter);
                // D-178: the ultimate's lock says "second job", wider than its 104 slot.
                if (ultimate) locks[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform lockIcon = Rect("LockIcon", locks[i].transform, 0.3f, 1.05f, 0.7f, 2.1f);
                Image lockImage = lockIcon.gameObject.AddComponent<Image>();
                lockImage.sprite = lockSprite;
                lockImage.preserveAspect = true;
                lockImage.raycastTarget = false;
                if (ultimate)
                {
                    RectTransform tagChip = BottomBand("TagChip", slot, -22f, 34f, -20f, -20f);
                    UiSkin.Sliced(Plain(tagChip, null), UiSkin.PlateSprite(Tone.Orange));
                    Text ultTag = AddText(Inset("Tag", tagChip, 0f, 2f, 0f, 0f), 22, TextAnchor.MiddleCenter);
                    UiSkin.ButtonText(ultTag, Tone.Orange);
                    ultTag.verticalOverflow = VerticalWrapMode.Overflow;
                    Localize(ultTag, "hud.ultimate");
                    // D-178: stays visible; BattleHud draws it locked until the job has an ultimate.
                }
            }

            // D-085: AUTO toggle above the last slots; green = auto, gray = manual.
            Button auto = MakeButton(SkillAutoName, hud, 1f, PanelTop, 1f, PanelTop, "", 34, out Text autoLabel, Tone.Green);
            var autoRect = (RectTransform)auto.transform;
            autoRect.pivot = new Vector2(1f, 0f);
            autoRect.anchoredPosition = new Vector2(-24f, 18f + slotSize + 30f);
            autoRect.sizeDelta = new Vector2(196f, 84f);
            IconButton(auto, autoLabel, "auto", 44f);

            // D-093's basic-skill box (the job's main attack with its swing timer) is gone since D-178: the main attack
            // always fires, so the bar shows only what the player chooses; the character panel still describes it.
            Localize(autoLabel, "hud.skill_auto");
            if (battleHud != null) UnityEventTools.AddPersistentListener(auto.onClick, battleHud.ToggleSkillAuto);

            if (so == null) return;
            so.FindProperty("_autoImage").objectReferenceValue = auto.GetComponent<Image>();
            so.FindProperty("_autoLabel").objectReferenceValue = autoLabel;
            so.FindProperty("_autoOnSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Green);
            so.FindProperty("_autoOffSprite").objectReferenceValue = UiSkin.ButtonSprite(Tone.Gray);
            SetArray(so, "_skillReadyMarks", readyMarks);
            so.FindProperty("_emptySlotIcon").objectReferenceValue = UiSkin.Icon("plus");
            so.FindProperty("_skillIconSet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SkillIconSet>(SkillIconsPath);
            so.FindProperty("_gradeFrames").objectReferenceValue = _gradeFrames;
            SetArray(so, "_skillIcons", icons);
            SetArray(so, "_skillFrames", frames);
            SetArray(so, "_skillCooldowns", cooldowns);
            SetArray(so, "_skillTimes", times);
            SetArray(so, "_skillLocks", locks);
            SetArray(so, "_skillPunches", punches);
            SetArray(so, "_skillCastGlows", castGlows);
        }

        /// <summary>D-106: a currency pill in the top bar, x from the left edge, with its icon overlapping the left end.</summary>
        private static void TopPill(RectTransform bar, string name, float x, float width, string icon)
        {
            RectTransform pill = Box(name, bar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -30f), new Vector2(width, 58f));
            Image image = pill.gameObject.AddComponent<Image>();
            UiSkin.Sliced(image, UiSkin.Pill);
            image.raycastTarget = false;
            if (icon != null) FixedIcon(pill, icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), 64f);
        }

        /// <summary>D-106: places a scene HUD text by anchor, position and size, and gives it the outlined HUD style.</summary>
        private static void TopText(Transform hud, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, Color color)
        {
            Transform t = hud.Find(name);
            if (t == null) return;
            var rect = (RectTransform)t;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = t.GetComponent<Text>();
            if (text == null) return;
            text.font = _font;
            text.alignment = alignment;
            text.fontSize = fontSize;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.TextShadow(text);
        }

        private static void StyleExisting(Transform hud, string path, Tone tone, int fontSize)
        {
            Transform t = hud.Find(path);
            Button button = t != null ? t.GetComponent<Button>() : null;
            if (button == null) return;
            UiSkin.Button(button, tone);
            Text label = button.GetComponentInChildren<Text>(true);
            if (label == null) return;
            label.font = _font;
            label.fontSize = fontSize;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.rectTransform.offsetMin = new Vector2(8f, 12f);
            label.rectTransform.offsetMax = new Vector2(-8f, -4f);
            UiSkin.ButtonText(label, tone);
        }

        private static Text FindLabel(Transform parent, string path)
        {
            Transform t = parent.Find(path);
            return t != null ? t.GetComponentInChildren<Text>(true) : null;
        }

        /// <summary>Stores only the key in the scene; LocalizedText fills the Korean value at runtime (E7-17).</summary>
        private static void Localize(Text label, string key)
        {
            if (label == null) return;
            LocalizedText localized = label.GetComponent<LocalizedText>();
            if (localized == null) localized = label.gameObject.AddComponent<LocalizedText>();
            var so = new SerializedObject(localized);
            so.FindProperty("_key").stringValue = key;
            so.ApplyModifiedPropertiesWithoutUndo();
            label.text = key;
        }

        private static void SetAnchors(Transform parent, string child, float xMin, float yMin, float xMax, float yMax)
        {
            Transform t = parent.Find(child);
            if (t == null) return;
            var rect = (RectTransform)t;
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// D-108: a nested canvas, so the elements that change every frame (cooldown sweeps, pulses, the turning summon
        /// circle, damage numbers) re-batch only their own small canvas instead of the whole HUD. Interactive ones need
        /// their own raycaster.
        /// </summary>
        private static void SubCanvas(GameObject go, bool raycast)
        {
            if (go.GetComponent<Canvas>() == null) go.AddComponent<Canvas>();
            if (raycast && go.GetComponent<GraphicRaycaster>() == null) go.AddComponent<GraphicRaycaster>();
        }

        /// <summary>A growth panel: the content rect plus a cream back that tucks under the tab bar.</summary>
        private static RectTransform Panel(string name, RectTransform area)
        {
            RectTransform panel = Rect(name, area, 0f, 0f, 1f, 1f);
            RectTransform back = Rect("Back", panel, 0f, 0f, 1f, 1f);
            back.offsetMin = new Vector2(0f, -40f);
            back.offsetMax = new Vector2(0f, 6f);
            Image image = back.gameObject.AddComponent<Image>();
            UiSkin.Sliced(image, UiSkin.Panel);
            panel.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>
        /// D-108 popup: <paramref name="popup"/> is a full-screen dim (tapping it calls <paramref name="close"/>) holding a
        /// fixed-size wood-framed window that pops in, an orange title ribbon over its top edge (none when
        /// <paramref name="titleKey"/> is null) and a red close button on its top-right corner. Returns the window.
        /// </summary>
        private static RectTransform PopupWindow(RectTransform holder, Vector2 size, string titleKey, UnityAction close, out RectTransform popup)
        {
            popup = Rect("Popup", holder, 0f, 0f, 1f, 1f);
            Image dim = popup.gameObject.AddComponent<Image>();
            dim.color = DimColor;
            if (close != null)
            {
                Button outside = popup.gameObject.AddComponent<Button>();
                outside.transition = Selectable.Transition.None;
                UnityEventTools.AddPersistentListener(outside.onClick, close);
            }

            RectTransform box = Box("Box", popup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), size);
            UiSkin.Sliced(box.gameObject.AddComponent<Image>(), UiSkin.Window);
            box.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.AddComponent<PopupIntro>();
            // A tap on the window itself must not bubble up to the dim's close button (reported on the pass popup).
            box.gameObject.AddComponent<TapBlocker>();
            if (titleKey != null) Ribbon(box, titleKey, Mathf.Min(560f, size.x - 220f));
            if (close != null)
            {
                RectTransform x = Box("Close", box, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(92f, 92f));
                Image xImage = x.gameObject.AddComponent<Image>();
                xImage.sprite = UiSkin.Hd("hd_close");
                Button xButton = x.gameObject.AddComponent<Button>();
                xButton.targetGraphic = xImage;
                xButton.transition = Selectable.Transition.ColorTint;
                x.gameObject.AddComponent<PressScale>();
                UnityEventTools.AddPersistentListener(xButton.onClick, close);
            }

            return box;
        }

        /// <summary>Orange title ribbon centred on the top edge of a window, with the localized title.</summary>
        private static Text Ribbon(Transform box, string titleKey, float width)
        {
            RectTransform ribbon = Box("Ribbon", box, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(width, 100f));
            UiSkin.Sliced(Plain(ribbon, null), UiSkin.Ribbon);
            Text title = AddText(Inset("Title", ribbon, 40f, 26f, 40f, 4f), 42, TextAnchor.MiddleCenter);
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiSkin.ButtonText(title, Tone.Orange);
            Localize(title, titleKey);
            return title;
        }

        private static Button MakeButton(string name, Transform parent, float xMin, float yMin, float xMax, float yMax,
            string text, int size, out Text label, Tone tone = Tone.Green)
        {
            RectTransform rect = Rect(name, parent, xMin, yMin, xMax, yMax);
            rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            UiSkin.Button(button, tone);
            label = MakeText("Label", rect, 0f, 0f, 1f, 1f, text, size, TextAnchor.MiddleCenter);
            // Keep the label on the face of the button, above its 8 unit lip.
            label.rectTransform.offsetMin = new Vector2(8f, 12f);
            label.rectTransform.offsetMax = new Vector2(-8f, -4f);
            // The font's line height is taller than a short button face; truncation would hide the label entirely.
            label.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.ButtonText(label, tone);
            return button;
        }

        /// <summary>Icon at a fixed size on the left of the button face; the label centres in the rest.</summary>
        private static void IconButton(Button button, Text label, string icon, float size)
        {
            Transform stale = button.transform.Find("Icon");
            if (stale != null) Object.DestroyImmediate(stale.gameObject);
            FixedIcon(button.transform, icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 4f), size);
            label.rectTransform.offsetMin = new Vector2(16f + size, label.rectTransform.offsetMin.y);
        }

        /// <summary>A UI icon (16 px art) at a fixed size, so it scales by a whole number (32 = 2x, 48 = 3x, 64 = 4x).</summary>
        private static Image FixedIcon(Transform parent, string icon, Vector2 anchor, Vector2 pivot, Vector2 position, float size) =>
            Plain(Box("Icon", parent, anchor, pivot, position, new Vector2(size, size)), UiSkin.Icon(icon));

        /// <summary>A plain, non-interactive image on <paramref name="rect"/>.</summary>
        private static Image Plain(RectTransform rect, Sprite sprite)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Gauge well with an inset fill; returns the fill, whose anchorMax.x is the ratio.</summary>
        private static RectTransform Gauge(RectTransform well, Sprite fillSprite, Sprite wellSprite = null)
        {
            UiSkin.Sliced(well.gameObject.AddComponent<Image>(), wellSprite != null ? wellSprite : UiSkin.Gauge);
            well.GetComponent<Image>().raycastTarget = false;
            RectTransform area = Inset("FillArea", well, 4f, 4f, 4f, 4f);
            RectTransform fill = Rect("Fill", area, 0f, 0f, 0.5f, 1f);
            UiSkin.Sliced(fill.gameObject.AddComponent<Image>(), fillSprite);
            fill.GetComponent<Image>().raycastTarget = false;
            return fill;
        }

        /// <summary>Band pinned to the parent's top edge: <paramref name="top"/> units down, fixed height, side insets.</summary>
        private static RectTransform TopBand(string name, Transform parent, float top, float height, float left, float right)
        {
            RectTransform rect = Rect(name, parent, 0f, 1f, 1f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Band pinned to the parent's bottom edge.</summary>
        private static RectTransform BottomBand(string name, Transform parent, float bottom, float height, float left, float right)
        {
            RectTransform rect = Rect(name, parent, 0f, 0f, 1f, 0f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
            return rect;
        }

        /// <summary>Stretches over the parent minus fixed insets.</summary>
        private static RectTransform Inset(string name, Transform parent, float left, float bottom, float right, float top)
        {
            RectTransform rect = Rect(name, parent, 0f, 0f, 1f, 1f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Fixed-size box whose pivot sits at <paramref name="anchor"/> of the parent, moved by <paramref name="position"/>.</summary>
        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = Rect(name, parent, anchor.x, anchor.y, anchor.x, anchor.y);
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        /// <summary>Turns an existing rect into a fixed-size box anchored and pivoted at <paramref name="anchor"/>.</summary>
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static Text MakeText(string name, Transform parent, float xMin, float yMin, float xMax, float yMax,
            string text, int size, TextAnchor anchor)
        {
            Text label = AddText(Rect(name, parent, xMin, yMin, xMax, yMax), size, anchor);
            label.text = text;
            return label;
        }

        /// <summary>A white label with the dark outline and drop shadow (HUD, battle field, buttons) filling <paramref name="rect"/>.</summary>
        private static Text AddText(RectTransform rect, int size, TextAnchor anchor)
        {
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Color.white;
            label.text = "";
            label.raycastTarget = false;
            UiSkin.TextShadow(label);
            return label;
        }

        /// <summary>D-108 lettering on the cream surfaces: coloured, no outline.</summary>
        private static Text InkText(RectTransform rect, int size, TextAnchor anchor, Color color)
        {
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = color;
            label.text = "";
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(string name, Transform parent, float xMin, float yMin, float xMax, float yMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void SetArray(SerializedObject so, string field, string[] values)
        {
            SerializedProperty prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        private static void SetArray<T>(SerializedObject so, string field, T[] values) where T : Object
        {
            SerializedProperty prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static Font LoadFont()
        {
            var ui = AssetDatabase.LoadAssetAtPath<Font>(ArtBuilder.FontPath);
            if (ui != null) return ui;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
