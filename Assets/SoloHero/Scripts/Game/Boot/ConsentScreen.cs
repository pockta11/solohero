using System;
using System.Threading.Tasks;
using SoloHero.Core.Common;
using SoloHero.Core.Privacy;
using SoloHero.Game.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SoloHero.Game.Boot
{
    /// <summary>
    /// D-188 consent to the collection of personal data. The boot opens it before anything is collected (first run, or
    /// the terms changed) and waits for the answer; the account window opens it again to change the optional items, and an
    /// ad button when the player has not agreed to ads. It sits on its own canvas above every other one and survives the
    /// scene change. The window is as tall as its text needs and at most as tall as the screen; the rest scrolls.
    /// </summary>
    public sealed class ConsentScreen : MonoBehaviour, IConsentPrompt
    {
        private enum Purpose
        {
            FirstRun,
            Settings,
            Ads
        }

        /// <summary>Free space over the window (its title ribbon stands out of it) and under it, in canvas units.</summary>
        private const float RoomAbove = 90f;
        private const float RoomBelow = 30f;

        [SerializeField] private GameObject _popup;
        [SerializeField] private RectTransform _box;
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private RectTransform _content;
        [SerializeField] private Text _intro;

        [Tooltip("One card per ConsentItem, in its order.")]
        [SerializeField] private GameObject[] _cards = new GameObject[0];
        [SerializeField] private Image[] _checkBoxes = new Image[0];
        [SerializeField] private GameObject[] _checkMarks = new GameObject[0];
        [SerializeField] private Sprite _onSprite;
        [SerializeField] private Sprite _offSprite;
        [SerializeField] private Sprite _lockedSprite;

        [SerializeField] private GameObject _allRow;
        [SerializeField] private Image _allBox;
        [SerializeField] private GameObject _allMark;
        [SerializeField] private Button _agreeButton;
        [SerializeField] private Text _agreeLabel;
        [SerializeField] private Text _leaveLabel;

        [Tooltip("Hidden while BuildConfig has no policy address (a release build refuses to be made without one).")]
        [SerializeField] private GameObject _policyButton;
        [SerializeField] private BuildConfig _build;

        private ConsentService _consent;
        private ConsentForm _form;
        private Purpose _purpose;
        private TaskCompletionSource<bool> _asked;
        private Action<bool> _adsDone;
        private float _footer = -1f;

        /// <summary>Open over the game, where the back key closes it (the boot's own question cannot be closed).</summary>
        public bool IsOpen => _popup != null && _popup.activeSelf;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            if (_popup != null) _popup.SetActive(false);
        }

        public Task AskAsync(ConsentService consent)
        {
            _consent = consent;
            _asked = new TaskCompletionSource<bool>();
            Open(Purpose.FirstRun, ConsentForm.FirstRun());
            return _asked.Task;
        }

        /// <summary>Account window: look the terms up again and change the optional items.</summary>
        public void OpenSettings(ConsentService consent)
        {
            if (IsOpen || consent == null || consent.IsNeeded) return;
            _consent = consent;
            Open(Purpose.Settings, ConsentForm.ForSettings(consent));
        }

        public void AskAds(Action<bool> onDone)
        {
            ConsentService consent = _consent ?? UI.Panels.PanelServices.TryGet<ConsentService>();
            if (IsOpen || consent == null || consent.IsNeeded)
            {
                onDone?.Invoke(false);
                return;
            }

            _consent = consent;
            _adsDone = onDone;
            Open(Purpose.Ads, ConsentForm.ForSettings(consent));
        }

        // ---- Buttons ----

        /// <summary>A check box row; <paramref name="item"/> is a <see cref="ConsentItem"/>.</summary>
        public void Toggle(int item)
        {
            if (_form == null || _purpose == Purpose.Ads) return;
            _form.Toggle((ConsentItem)item);
            Refresh();
        }

        public void ToggleAll()
        {
            if (_form == null) return;
            _form.ToggleAll();
            Refresh();
        }

        public void Agree()
        {
            if (!IsOpen || _consent == null) return;
            Result kept = _purpose == Purpose.Ads ? _consent.AgreeToAds() : _consent.Agree(_form);
            if (kept.Ok) Finish(true);
        }

        /// <summary>The left button: a player who does not agree on the first run leaves the app; elsewhere it closes.</summary>
        public void Leave()
        {
            if (_purpose == Purpose.FirstRun) Application.Quit();
            else Close();
        }

        /// <summary>Closes without changing anything (the back key, too).</summary>
        public void Close()
        {
            if (IsOpen && _purpose != Purpose.FirstRun) Finish(false);
        }

        public void OpenPolicy()
        {
            if (HasPolicy) Application.OpenURL(_build.privacyPolicyUrl);
        }

        // ---- Showing ----

        private bool HasPolicy => _build != null && !string.IsNullOrEmpty(_build.privacyPolicyUrl);

        private void Open(Purpose purpose, ConsentForm form)
        {
            _purpose = purpose;
            _form = form;
            bool first = purpose == Purpose.FirstRun;
            bool ads = purpose == Purpose.Ads;
            for (int i = 0; i < _cards.Length; i++) _cards[i].SetActive(!ads || i == (int)ConsentItem.Ads);
            if (_policyButton != null) _policyButton.SetActive(HasPolicy);

            string name = first ? "first" : ads ? "ads" : "settings";
            _intro.text = first ? Strings.Get(_consent.TermsChanged ? "consent.intro.again" : "consent.intro.first")
                : ads ? Strings.Get("consent.intro.ads")
                : Strings.Format("consent.intro.settings", DateOf(_consent.AgreedUtc));
            _agreeLabel.text = Strings.Get("consent.agree." + name);
            _leaveLabel.text = Strings.Get(first ? "consent.leave.first" : "consent.leave.close");

            // Only the first run has the "agree to all" row; without it the list reaches down to the buttons.
            if (_footer < 0f) _footer = _viewport.offsetMin.y;
            _allRow.SetActive(first);
            float footer = first ? _footer : _footer - ((RectTransform)_allRow.transform).rect.height;
            _viewport.offsetMin = new Vector2(_viewport.offsetMin.x, footer);

            Refresh();
            _popup.SetActive(true);
            // Marker for tools/qa/Qa.ps1: a fresh install waits here for an answer.
            if (first) Debug.Log("[Boot] consent screen");
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            _content.anchoredPosition = Vector2.zero;
            Fit();
        }

        private void Finish(bool agreed)
        {
            _popup.SetActive(false);
            _form = null;
            TaskCompletionSource<bool> asked = _asked;
            Action<bool> adsDone = _adsDone;
            _asked = null;
            _adsDone = null;
            asked?.TrySetResult(true);
            adsDone?.Invoke(agreed);
        }

        private void Refresh()
        {
            for (int i = 0; i < _checkBoxes.Length; i++)
            {
                var item = (ConsentItem)i;
                bool on = _form.IsOn(item);
                _checkBoxes[i].sprite = !on ? _offSprite : _form.IsLocked(item) ? _lockedSprite : _onSprite;
                _checkMarks[i].SetActive(on);
                // Where only the ads are asked about, the button is the answer.
                _checkBoxes[i].gameObject.SetActive(_purpose != Purpose.Ads);
            }

            _allBox.sprite = _form.AllOn ? _onSprite : _offSprite;
            _allMark.SetActive(_form.AllOn);
            _agreeButton.interactable = _purpose == Purpose.Ads || _form.CanAgree;
        }

        private void LateUpdate()
        {
            if (IsOpen) Fit();
        }

        /// <summary>As tall as the whole text, but never taller than the free screen (folded out, a phone is short).</summary>
        private void Fit()
        {
            float room = ((RectTransform)_box.parent).rect.height - RoomAbove - RoomBelow;
            float frame = _box.rect.height - _viewport.rect.height;
            float height = Mathf.Min(frame + _content.rect.height, room);
            if (height > 0f && Mathf.Abs(height - _box.sizeDelta.y) > 0.5f) _box.sizeDelta = new Vector2(_box.sizeDelta.x, height);
        }

        private static string DateOf(long utcSeconds) =>
            DateTimeOffset.FromUnixTimeSeconds(utcSeconds).LocalDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }
}
