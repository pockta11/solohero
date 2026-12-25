using System;
using GoogleMobileAds.Api;
using SoloHero.Core.Common;
using SoloHero.Core.Economy;
using SoloHero.Core.Privacy;
using SoloHero.Game.Config;
using UnityEngine;

namespace SoloHero.Game.Infrastructure
{
    /// <summary>
    /// AdMob rewarded ads behind <see cref="IAdGateway"/> (E6-09..E6-13, ported from Legacy AdMobService).
    /// Every SDK callback is posted to <see cref="MainThreadDispatcher"/>. A failed load or show is a normal
    /// outcome (<see cref="AdOutcome.Failed"/>), never an error state. In the editor an ad is an instant reward.
    /// D-188: the SDK starts only once the player agreed to ads - on the consent screen, in the settings, or on the
    /// screen an ad button opens - and loads nothing more once that is taken back.
    /// </summary>
    public sealed class AdService : MonoBehaviour, IAdGateway
    {
        private const float RetrySeconds = 30f;

        [SerializeField] private BuildConfig _build;

        private RewardedAd _ad;
        private ConsentService _consent;
        private IConsentPrompt _prompt;
        private bool _started;
        private bool _initialized;
        private bool _loading;
        private bool _showing;
        private bool _rewarded;
        private float _retryAt = -1f;
        private Action<AdOutcome> _pending;

        public bool IsReady => Application.isEditor || (_ad != null && _ad.CanShowAd());

        private bool Allowed => _consent != null && _consent.Ads;

        /// <summary>Called once at boot; <paramref name="prompt"/> asks for consent when an ad is tapped without it.</summary>
        public void Begin(ConsentService consent, IConsentPrompt prompt)
        {
            if (_consent != null || consent == null) return;
            _consent = consent;
            _prompt = prompt;
            _consent.Changed += OnConsentChanged;
            OnConsentChanged();
        }

        private void OnConsentChanged()
        {
            if (!Allowed)
            {
                DropAd();
                return;
            }

            if (_started)
            {
                Load();
                return;
            }

            _started = true;
            if (Application.isEditor) return;
            if (_build != null && !_build.adsEnabled)
            {
                Log.Info(LogTag.Ad, "ads disabled by build config");
                return;
            }

            // D-135: Google's own consent question first, where the law asks for it (UMP); the SDK starts once ads may
            // be requested.
            AdConsent.Gather(StartSdk);
        }

        private void StartSdk()
        {
            try
            {
                MobileAds.Initialize(_ => MainThreadDispatcher.Post(() =>
                {
                    _initialized = true;
                    Load();
                }));
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Ad, "ad sdk init failed, ads disabled: " + e.Message);
            }
        }

        private void Update()
        {
            if (_retryAt >= 0f && Time.unscaledTime >= _retryAt)
            {
                _retryAt = -1f;
                Load();
            }
        }

        /// <summary>A QA build without the ad SDK (BuildConfig.adsEnabled off): never shipped, so it may fake the store too.</summary>
        public bool QaBuild => _build != null && !_build.adsEnabled;

        public void Show(Action<AdOutcome> onDone)
        {
            if (VipSkipsAds())
            {
                onDone?.Invoke(AdOutcome.Rewarded);
                return;
            }

            if (!Allowed)
            {
                if (_prompt == null) onDone?.Invoke(AdOutcome.NoConsent);
                else _prompt.AskAds(agreed => onDone?.Invoke(agreed ? AdOutcome.Preparing : AdOutcome.NoConsent));
                return;
            }

            if (Application.isEditor)
            {
                onDone?.Invoke(AdOutcome.Rewarded);
                return;
            }

            if (_showing || !IsReady)
            {
                onDone?.Invoke(AdOutcome.Failed);
                Load();
                return;
            }

            Log.Info(LogTag.Ad, "showing rewarded ad");
            _pending = onDone;
            _rewarded = false;
            _showing = true;
            try
            {
                _ad.Show(_ => MainThreadDispatcher.Post(() =>
                {
                    Log.Info(LogTag.Ad, "reward earned");
                    _rewarded = true;
                }));
            }
            catch (Exception e)
            {
                Log.Warn(LogTag.Ad, "ad show failed: " + e.Message);
                Finish(AdOutcome.Failed);
            }
        }

        private void Load()
        {
            if (!Allowed || !_initialized || _loading || _ad != null) return;
            string unitId = _build != null ? _build.RewardedAdUnitId : "";
            if (string.IsNullOrEmpty(unitId))
            {
                Log.Warn(LogTag.Ad, "no rewarded ad unit id, ads disabled");
                return;
            }

            _loading = true;
            try
            {
                RewardedAd.Load(unitId, new AdRequest(), (ad, error) => MainThreadDispatcher.Post(() => OnLoaded(ad, error)));
            }
            catch (Exception e)
            {
                _loading = false;
                Log.Warn(LogTag.Ad, "ad load threw: " + e.Message);
                _retryAt = Time.unscaledTime + RetrySeconds;
            }
        }

        private void OnLoaded(RewardedAd ad, LoadAdError error)
        {
            _loading = false;
            if (error != null || ad == null)
            {
                Log.Warn(LogTag.Ad, "ad load failed: " + (error != null ? error.GetMessage() : "no ad"));
                _retryAt = Time.unscaledTime + RetrySeconds;
                return;
            }

            if (!Allowed)
            {
                // Taken back while it was loading.
                ad.Destroy();
                return;
            }

            _ad = ad;
            Log.Info(LogTag.Ad, "rewarded ad loaded");
            _ad.OnAdFullScreenContentClosed += () =>
                MainThreadDispatcher.Post(() => Finish(_rewarded ? AdOutcome.Rewarded : AdOutcome.Closed));
            _ad.OnAdFullScreenContentFailed += _ => MainThreadDispatcher.Post(() => Finish(AdOutcome.Failed));
        }

        /// <summary>D-181: a VIP gets every rewarded-ad reward without watching (the daily counts still apply).</summary>
        private static bool VipSkipsAds()
        {
            try
            {
                PurchaseService purchases = Services.Get<PurchaseService>();
                return purchases != null && purchases.VipActive;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void Finish(AdOutcome outcome)
        {
            Log.Info(LogTag.Ad, "ad finished: " + outcome + " showing=" + _showing);
            if (!_showing) return;
            _showing = false;
            Action<AdOutcome> callback = _pending;
            _pending = null;
            DropAd();
            Load();
            callback?.Invoke(outcome);
        }

        private void DropAd()
        {
            if (_ad == null || _showing) return;
            _ad.Destroy();
            _ad = null;
        }
    }
}
