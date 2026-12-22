using System;
using System.Collections.Generic;
using Component.Skin;
using Component.Table;
using Core;
using Cysharp.Threading.Tasks;
using Data.Audio;
using Model.App;
using Model.Skin;
using R3;
using Service.AudioService;
using Service.ClipboardService;
using Service.DailyService;
using Service.HapticService;
using Service.LayoutService;
using Service.LocalizationService;
using Service.SkinService;
using Service.TableThemeService;
using Service.UserService;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using VContainer;

namespace Component.Settings
{
    /// <summary>Shared Settings panel. Self-contained — reads services directly, no presenter.</summary>
    public class SettingPanelView : ComponentBase
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private Toggle hapticToggle;
        [SerializeField] private Toggle leftHandedToggle;
        [SerializeField] private Toggle reminderToggle;
        [SerializeField] private Button privacyButton;
        [SerializeField] private Button rateButton;
        [SerializeField] private Button licensesButton;
        [SerializeField] private Button copyUserIdButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private TMP_Text userIdText;
        [SerializeField] private LicensesPanelView licensesPanelView;
        [SerializeField] private TMP_Dropdown languageDropdown;
        [SerializeField] private Button skinButton;
        [SerializeField] private Image currentSkinThumbnail;
        [SerializeField] private SkinPanelView skinPanelView;
        [SerializeField] private TableThemeSelectView tableThemeSelectView;

        [Inject] private IAudioService AudioService { get; set; }
        [Inject] private IHapticService HapticService { get; set; }
        [Inject] private ILayoutService LayoutService { get; set; }
        [Inject] private IUserService UserService { get; set; }
        [Inject] private IAppConfig AppConfig { get; set; }
        [Inject] private ILocalizationService LocalizationService { get; set; }
        [Inject] private ISkinService SkinService { get; set; }
        [Inject] private ITableThemeService TableThemeService { get; set; }
        [Inject] private IDailyReminderService DailyReminderService { get; set; }
        [Inject] private IClipboardService ClipboardService { get; set; }

        private IReadOnlyList<Locale> dropdownLocales;

        private readonly CompositeDisposable disposable = new();

        protected override void Awake()
        {
            base.Awake();

            // Not OnValueChangedAsObservable(): it replays the toggle's serialized state on subscribe,
            // which would overwrite the saved preference every time a scene creates this panel.
            musicToggle?.onValueChanged.AsObservable<bool>().Subscribe(OnMusicToggled).AddTo(this);
            sfxToggle?.onValueChanged.AsObservable<bool>().Subscribe(OnSfxToggled).AddTo(this);
            hapticToggle?.onValueChanged.AsObservable<bool>().Subscribe(OnHapticToggled).AddTo(this);
            leftHandedToggle?.onValueChanged.AsObservable<bool>().Subscribe(OnLeftHandedToggled).AddTo(this);
            reminderToggle?.onValueChanged.AsObservable<bool>().Subscribe(OnReminderToggled).AddTo(this);
            privacyButton?.OnClickAsObservable().Subscribe(_ => OnPrivacyClicked()).AddTo(this);
            rateButton?.OnClickAsObservable().Subscribe(_ => OnRateClicked()).AddTo(this);
            licensesButton?.OnClickAsObservable().Subscribe(_ => OnLicensesClicked()).AddTo(this);
            copyUserIdButton?.OnClickAsObservable().Subscribe(_ => OnCopyUserIdClicked()).AddTo(this);
            closeButton?.OnClickAsObservable().Subscribe(_ => Hide()).AddTo(this);

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged
                    .AsObservable<int>()
                    .Subscribe(OnLanguageDropdownChanged)
                    .AddTo(disposable);
            }
            // Re-sync the dropdown when locale changes from elsewhere.
            if (LocalizationService != null && languageDropdown != null)
            {
                LocalizationService.OnLocaleChanged
                    .Subscribe(_ => SyncDropdownSelection())
                    .AddTo(disposable);
            }

            // Skins are picked in their own sub-panel; this row only opens it and mirrors the current skin.
            skinButton?.OnClickAsObservable().Subscribe(_ => skinPanelView?.Show()).AddTo(this);
            if (SkinService != null && currentSkinThumbnail != null)
            {
                SkinService.CurrentSkinId
                    .Subscribe(RefreshCurrentSkinThumbnail)
                    .AddTo(disposable);
            }

            // Table theme selection — same flow as skins.
            if (tableThemeSelectView != null)
            {
                tableThemeSelectView.OnThemeSelectedObservable()
                    .Subscribe(id =>
                    {
                        AudioService?.Play(AudioCatalog.UI.Click);
                        TableThemeService?.SelectThemeAsync(id).Forget();
                    })
                    .AddTo(disposable);
            }
            if (TableThemeService != null && tableThemeSelectView != null)
            {
                TableThemeService.CurrentThemeId
                    .Subscribe(id => tableThemeSelectView.SetSelected(id))
                    .AddTo(disposable);
            }

            if (UserService != null)
            {
                UserService.User
                    .AsObservable()
                    .Subscribe(RefreshUserId)
                    .AddTo(disposable);
            }

            if (versionText != null)
                versionText.text = $"v{Application.version}";

            if (rateButton != null && string.IsNullOrEmpty(BuildRateUrl()))
                rateButton.interactable = false;
            if (privacyButton != null && string.IsNullOrEmpty(AppConfig?.PrivacyPolicyUrl))
                privacyButton.interactable = false;
        }

        public void Show()
        {
            if (panel == null) return;

            if (musicToggle != null && AudioService != null)
                musicToggle.SetIsOnWithoutNotify(!AudioService.IsMusicMuted);
            if (sfxToggle != null && AudioService != null)
                sfxToggle.SetIsOnWithoutNotify(!AudioService.IsSfxMuted);
            if (hapticToggle != null && HapticService != null)
                hapticToggle.SetIsOnWithoutNotify(HapticService.IsEnabled);
            if (leftHandedToggle != null && LayoutService != null)
                leftHandedToggle.SetIsOnWithoutNotify(LayoutService.IsLeftHanded);
            if (reminderToggle != null)
            {
                bool supported = (DailyReminderService != null) && DailyReminderService.IsSupported;
                reminderToggle.gameObject.SetActive(supported);
                if (supported) reminderToggle.SetIsOnWithoutNotify(DailyReminderService.IsEnabled);
            }

            PopulateLanguageDropdown();

            if (tableThemeSelectView != null && TableThemeService != null)
            {
                tableThemeSelectView.Build(TableThemeService.AvailableThemes);
                tableThemeSelectView.SetSelected(TableThemeService.CurrentThemeId.CurrentValue);
            }

            licensesPanelView?.Hide();
            skinPanelView?.Hide();
            panel.SetActive(true);
        }

        private void PopulateLanguageDropdown()
        {
            if (languageDropdown == null || LocalizationService == null) return;
            dropdownLocales = LocalizationService.AvailableLocales;
            if (dropdownLocales == null || dropdownLocales.Count == 0) return;

            var options = new List<TMP_Dropdown.OptionData>();
            foreach (var locale in dropdownLocales)
            {
                var label = string.IsNullOrEmpty(locale.LocaleName)
                    ? locale.Identifier.Code
                    : locale.LocaleName;
                options.Add(new TMP_Dropdown.OptionData(label));
            }
            languageDropdown.ClearOptions();
            languageDropdown.AddOptions(options);
            SyncDropdownSelection();
        }

        private void SyncDropdownSelection()
        {
            if (languageDropdown == null || dropdownLocales == null || LocalizationService == null) return;
            var current = LocalizationService.CurrentLocale;
            if (current == null) return;
            for (int i = 0; i < dropdownLocales.Count; i++)
            {
                // Compare by Identifier — reloaded Locale assets may differ by instance.
                if (dropdownLocales[i] != null
                    && dropdownLocales[i].Identifier == current.Identifier)
                {
                    languageDropdown.SetValueWithoutNotify(i);
                    break;
                }
            }
        }

        private void OnLanguageDropdownChanged(int index)
        {
            if (dropdownLocales == null || index < 0 || index >= dropdownLocales.Count) return;
            var locale = dropdownLocales[index];
            if (locale == null) return;
            var current = LocalizationService?.CurrentLocale;
            if (current != null && locale.Identifier == current.Identifier) return;
            LocalizationService?.SetLocaleAsync(locale).Forget();
        }

        public void Hide()
        {
            licensesPanelView?.Hide();
            skinPanelView?.Hide();
            if (panel != null) panel.SetActive(false);
        }

        public void TriggerBack() => Hide();

        private void OnMusicToggled(bool isOn) => AudioService?.SetMusicMuted(!isOn);
        private void OnSfxToggled(bool isOn) => AudioService?.SetSfxMuted(!isOn);

        private void OnHapticToggled(bool isOn)
        {
            HapticService?.SetEnabled(isOn);
            if (isOn) HapticService?.Trigger(HapticTier.Light);
        }

        private void OnLeftHandedToggled(bool isOn) => LayoutService?.SetLeftHanded(isOn);

        private void OnReminderToggled(bool isOn)
        {
            if (DailyReminderService == null) return;
            if (isOn) EnableReminderAsync().Forget();
            else DailyReminderService.Disable();
        }

        private async UniTaskVoid EnableReminderAsync()
        {
            // The system may refuse (or the player may, in its dialog): the switch then goes back to off.
            bool enabled = await DailyReminderService.EnableAsync();
            if (!enabled && (reminderToggle != null)) reminderToggle.SetIsOnWithoutNotify(false);
        }

        private void OnPrivacyClicked()
        {
            var url = AppConfig?.PrivacyPolicyUrl;
            if (!string.IsNullOrEmpty(url))
                Application.OpenURL(url);
        }

        private void OnRateClicked()
        {
            var url = BuildRateUrl();
            if (!string.IsNullOrEmpty(url))
                Application.OpenURL(url);
        }

        private void OnLicensesClicked() => licensesPanelView?.Show();

        private void RefreshCurrentSkinThumbnail(SkinId id)
        {
            foreach (var info in SkinService.AvailableSkins)
            {
                if (!info.Id.Equals(id)) continue;
                currentSkinThumbnail.sprite = info.Thumbnail;
                return;
            }
        }

        private void OnCopyUserIdClicked()
        {
            var id = UserService?.User?.Value?.UserId;
            if (!string.IsNullOrEmpty(id))
                ClipboardService.Copy(id);
        }

        private void RefreshUserId(Model.User.User user)
        {
            if (userIdText == null) return;
            userIdText.text = string.IsNullOrEmpty(user?.UserId) ? "-" : user.UserId;
        }

        private string BuildRateUrl()
        {
            var ios = AppConfig?.IosStoreId;
            var android = AppConfig?.AndroidStoreId;

            switch (Application.platform)
            {
                case RuntimePlatform.IPhonePlayer:
                    if (string.IsNullOrEmpty(ios)) return null;
                    return IsHttpUrl(ios) ? ios : $"itms-apps://itunes.apple.com/app/id{ios}";
                case RuntimePlatform.Android:
                    if (string.IsNullOrEmpty(android)) return null;
                    return IsHttpUrl(android) ? android : $"market://details?id={android}";
                default:
                    if (!string.IsNullOrEmpty(android))
                        return IsHttpUrl(android) ? android : $"https://play.google.com/store/apps/details?id={android}";
                    if (!string.IsNullOrEmpty(ios))
                        return IsHttpUrl(ios) ? ios : $"https://apps.apple.com/app/id{ios}";
                    return null;
            }
        }

        private static bool IsHttpUrl(string s)
            => !string.IsNullOrEmpty(s)
               && (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                   || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

        private void OnDestroy()
        {
            disposable.Dispose();
        }
    }
}
