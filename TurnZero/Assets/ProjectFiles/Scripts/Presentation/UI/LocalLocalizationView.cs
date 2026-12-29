using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalLocalizationView : MonoBehaviour
    {
        [SerializeField]
        private CanvasGroup canvas;
        [SerializeField]
        private Button languageButton;
        private Coroutine loading;
        public bool IsReady { get; private set; }

        private void Awake()
        {
            TMP_Settings.useModernHangulLineBreakingRules = true;
            canvas.alpha = 0;
            canvas.interactable = false;
        }

        private IEnumerator Start()
        {
            yield return LocalizationSettings.InitializationOperation;
            string code = PlayerPrefs.GetString(GameDefinitions.LanguagePreference, "ko");
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code)
                ?? LocalizationSettings.AvailableLocales.GetLocale("ko");
            LocalizationSettings.SelectedLocaleChanged += ChangeLocale;
            languageButton.onClick.AddListener(ToggleLanguage);
            loading = StartCoroutine(LoadLocale(LocalizationSettings.SelectedLocale));
        }

        private void ToggleLanguage()
        {
            string code = LocalizationSettings.SelectedLocale.Identifier.Code == "ko" ? "en" : "ko";
            IsReady = false;
            canvas.interactable = false;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
        }

        private void ChangeLocale(Locale locale)
        {
            if (loading != null)
            {
                StopCoroutine(loading);
            }

            loading = StartCoroutine(LoadLocale(locale));
        }

        private IEnumerator LoadLocale(Locale locale)
        {
            IsReady = false;
            canvas.interactable = false;
            yield return GameText.Load(locale);
            LocalBattleSetupView lobby = GetComponentInChildren<LocalBattleSetupView>(true);
            if (lobby != null)
            {
                lobby.Render();
            }

            BattleSession battle = GetComponent<BattleSession>();
            if (battle != null)
            {
                battle.Events.Refresh();
            }

            canvas.alpha = 1;
            canvas.interactable = true;
            IsReady = true;
            PlayerPrefs.SetString(GameDefinitions.LanguagePreference, locale.Identifier.Code);
            PlayerPrefs.Save();
            loading = null;
        }

        private void OnDestroy()
        {
            LocalizationSettings.SelectedLocaleChanged -= ChangeLocale;
            languageButton.onClick.RemoveListener(ToggleLanguage);
            StopAllCoroutines();
        }
    }
}
