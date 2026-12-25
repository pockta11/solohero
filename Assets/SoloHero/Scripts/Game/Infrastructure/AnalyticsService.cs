using System;
using System.Collections.Generic;
using Firebase.Analytics;
using SoloHero.Core.Analytics;
using SoloHero.Core.Common;
using SoloHero.Core.Privacy;

namespace SoloHero.Game.Infrastructure
{
    /// <summary>
    /// Firebase Analytics adapter (E6-15). Only active when Firebase dependencies resolved at boot; otherwise every call
    /// is dropped (local mode, editor without google-services.json). Never throws into gameplay.
    /// D-188: only with the player's consent. The SDK would start collecting by itself when the app opens, so the manifest
    /// turns it off (firebase_analytics_collection_enabled) and this class switches it with the consent. The SDK remembers
    /// the last switch for good, so it is set on every start, off as well as on.
    /// </summary>
    public sealed class AnalyticsService : IAnalytics
    {
        private readonly ConsentService _consent;
        private bool _enabled;

        public AnalyticsService(bool firebaseReady, ConsentService consent)
        {
            _consent = consent ?? throw new ArgumentNullException(nameof(consent));
            if (!firebaseReady) return;
            Apply();
            _consent.Changed += Apply;
        }

        private void Apply()
        {
            bool was = _enabled;
            _enabled = false;
            try
            {
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(_consent.Analytics);
                // Taken back: the device forgets its analytics id too, so nothing later joins up with what was sent.
                if (was && !_consent.Analytics) FirebaseAnalytics.ResetAnalyticsData();
                _enabled = _consent.Analytics;
            }
            catch (Exception e)
            {
                Core.Common.Log.Warn(LogTag.Boot, "analytics disabled: " + e.Message);
            }
        }

        public void Log(string eventName, IReadOnlyList<AnalyticsParam> parameters)
        {
            if (!_enabled) return;
            try
            {
                var list = new Parameter[parameters != null ? parameters.Count : 0];
                for (int i = 0; i < list.Length; i++) list[i] = Convert(parameters[i]);
                FirebaseAnalytics.LogEvent(eventName, list);
            }
            catch (Exception e)
            {
                Core.Common.Log.Warn(LogTag.Boot, "analytics event " + eventName + " failed: " + e.Message);
            }
        }

        public void SetUserProperty(string name, string value)
        {
            if (!_enabled) return;
            try
            {
                FirebaseAnalytics.SetUserProperty(name, value);
            }
            catch (Exception e)
            {
                Core.Common.Log.Warn(LogTag.Boot, "analytics property " + name + " failed: " + e.Message);
            }
        }

        private static Parameter Convert(AnalyticsParam p)
        {
            switch (p.Kind)
            {
                case AnalyticsParam.ValueKind.Long: return new Parameter(p.Key, p.LongValue);
                case AnalyticsParam.ValueKind.Double: return new Parameter(p.Key, p.DoubleValue);
                default: return new Parameter(p.Key, p.TextValue);
            }
        }
    }
}
