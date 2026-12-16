using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace TurnZero.Tests
{
    public sealed class LocalTestLocale : IDisposable
    {
        private readonly bool hadPreference = PlayerPrefs.HasKey(GameDefinitions.LanguagePreference);
        private readonly string previous = PlayerPrefs.GetString(GameDefinitions.LanguagePreference);

        public IEnumerator Initialize(string code)
        {
            PlayerPrefs.SetString(GameDefinitions.LanguagePreference, code);
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
            yield return GameText.Load(LocalizationSettings.SelectedLocale);
        }

        public static IEnumerator WaitForUi()
        {
            float deadline = Time.realtimeSinceStartup + 10;
            LocalLocalizationView ui = UnityEngine.Object.FindAnyObjectByType<LocalLocalizationView>();
            while (ui != null && !ui.IsReady && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(ui == null || ui.IsReady, Is.True, "Localized scene UI did not finish loading.");
        }

        public void Dispose()
        {
            if (hadPreference)
            {
                PlayerPrefs.SetString(GameDefinitions.LanguagePreference, previous);
            }
            else
            {
                PlayerPrefs.DeleteKey(GameDefinitions.LanguagePreference);
            }
        }
    }
}
