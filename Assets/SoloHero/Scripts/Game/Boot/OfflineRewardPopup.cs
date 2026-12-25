using SoloHero.Core.Analytics;
using SoloHero.Core.Common;
using SoloHero.Core.Config;
using SoloHero.Core.Economy;
using SoloHero.Core.Growth;
using SoloHero.Core.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SoloHero.Game.Boot
{
    public sealed class OfflineRewardPopup : MonoBehaviour
    {
        [SerializeField] private Button _doubleButton;
        [SerializeField] private Text _doubleLabel;
        [SerializeField] private Text _timeText;
        [SerializeField] private RectTransform _capFill;

        private double _gold;
        private bool _claimed;
        private bool _adBusy;

        /// <summary>Open and not yet claimed; the back key claims normally (E7-14).</summary>
        public bool IsOpen
        {
            get
            {
                GameObject panel = FindPanel();
                return !_claimed && panel != null && panel.activeSelf;
            }
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        public void Show(double gold, long countedSeconds = 0, int capSeconds = 0)
        {
            _gold = gold;
            _claimed = false;

            // GDD: the offline popup shows the accumulated time against the 6 h cap.
            if (_timeText != null)
                _timeText.text = Strings.Format("offline.time", countedSeconds / 3600, (countedSeconds % 3600) / 60, capSeconds / 3600);
            if (_capFill != null)
                _capFill.anchorMax = new Vector2(capSeconds > 0 ? Mathf.Clamp01((float)countedSeconds / capSeconds) : 0f, 1f);

            Text text = FindGoldText();
            if (text != null)
                text.text = BigNumberFormat.Format(gold);

            GameObject panel = FindPanel();
            if (panel != null)
                panel.SetActive(true);
            RefreshDoubleButton();
        }

        public void Claim() => ClaimWith(adDoubled: false);

        /// <summary>A-1: watch an ad to claim x2. Ad failure or early close keeps the popup and the normal claim.</summary>
        public void ClaimDoubled()
        {
            if (_claimed || _adBusy) return;
            AdSlotPolicy policy = TryGet<AdSlotPolicy>();
            IAdGateway ads = TryGet<IAdGateway>();
            if (policy == null || ads == null || !policy.CanUse(AdSlot.OfflineDouble).Ok)
            {
                RefreshDoubleButton();
                return;
            }

            _adBusy = true;
            ads.Show(outcome =>
            {
                _adBusy = false;
                Result watched = policy.Complete(AdSlot.OfflineDouble, outcome);
                UI.Common.GameAnalytics.Log(watched.Ok ? AnalyticsEvents.AdReward : AnalyticsEvents.AdFail,
                    AnalyticsParam.Of(AnalyticsEvents.PSlot, AdSlot.OfflineDouble.ToString()));
                if (watched.Ok)
                    ClaimWith(adDoubled: true);
                else
                    RefreshDoubleButton(watched.Reason);
            });
        }

        private void ClaimWith(bool adDoubled)
        {
            if (_claimed)
                return;

            GameObject panel = FindPanel();
            if (panel != null && !panel.activeSelf)
                return;

            BalanceValues balance = TryGet<BalanceValues>() ?? new BalanceValues();
            ISaveRequester requester = TryGet<ISaveRequester>();
            IClock clock = TryGet<IClock>();
            long now = clock != null ? clock.UtcNowSeconds : 0L;
            SaveDataV2 save = TryGet<SaveDataV2>();
            if (save == null)
                return;

            var reward = new OfflineReward(_gold, showPopup: true, grantNow: false, resetQuitTime: false);
            var before = new UI.Common.RewardSnapshot(save);
            Result result = new OfflineClaim(balance, requester).Apply(save, reward, now, adDoubled);
            if (!result.Ok)
                return;

            // D-171: the gold flies from the claim button to the top bar (the game scene's reward layer; this popup
            // lives on from the boot scene, so it looks the layer up once per claim).
            UI.Common.RewardFx fx = FindObjectOfType<UI.Common.RewardFx>();
            if (fx != null)
                fx.PlayGain(before, save);

            _claimed = true;
            UI.Common.GameAnalytics.Log(AnalyticsEvents.OfflineClaim,
                AnalyticsParam.Of(AnalyticsEvents.PGold, System.Math.Round(adDoubled ? _gold * balance.OFFLINE_AD_MULT : _gold)),
                AnalyticsParam.Of(AnalyticsEvents.PDoubled, adDoubled));
            if (panel != null)
                panel.SetActive(false);

            BootSequence boot = FindObjectOfType<BootSequence>();
            if (boot != null)
                boot.NotifyOfflineClaimed();
        }

        /// <summary>The label is the only place here for a failure; one who does not agree to ads (D-188) needs none.</summary>
        private void RefreshDoubleButton(FailReason failed = FailReason.None)
        {
            if (_doubleButton == null) return;
            AdSlotPolicy policy = TryGet<AdSlotPolicy>();
            int left = policy != null ? policy.Remaining(AdSlot.OfflineDouble) : 0;
            _doubleButton.interactable = left > 0;
            if (_doubleLabel != null)
                _doubleLabel.text = failed == FailReason.AdPreparing ? Strings.Get("offline.ad_preparing")
                    : failed == FailReason.AdUnavailable ? Strings.Get("offline.ad_failed")
                    : Strings.Format("offline.double", left);
        }

        private Text FindGoldText()
        {
            Text[] texts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (IsButtonLabel(texts[i]))
                    continue;
                return texts[i];
            }

            return null;
        }

        private static bool IsButtonLabel(Text text)
        {
            Transform node = text.transform;
            while (node != null)
            {
                if (node.GetComponent<Button>() != null)
                    return true;
                node = node.parent;
            }

            return false;
        }

        private GameObject FindPanel()
        {
            Transform panel = transform.Find("Panel");
            return panel != null ? panel.gameObject : null;
        }

        private static T TryGet<T>() where T : class
        {
            try
            {
                return Services.Get<T>();
            }
            catch (System.Exception)
            {
                return null;
            }
        }
    }
}
