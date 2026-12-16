using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace TurnZero
{
    public static class GameText
    {
        private static Dictionary<string, StringTable> tables = new Dictionary<string, StringTable>();

        public static bool Ready => tables.Count == 3;
        public static string LocaleCode { get; private set; } = "ko";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            tables.Clear();
            LocaleCode = "ko";
        }

        public static IEnumerator Load(Locale locale)
        {
            if (Ready && LocaleCode == locale.Identifier.Code)
            {
                yield break;
            }

            Dictionary<string, StringTable> loaded = new Dictionary<string, StringTable>();
            foreach (string name in new[] { "UI", "Content", "Messages" })
            {
                UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<StringTable> operation =
                    LocalizationSettings.StringDatabase.GetTableAsync(name, locale);
                if (!operation.IsDone)
                {
                    yield return operation;
                }
                if (operation.Result == null)
                {
                    throw new System.InvalidOperationException("Localization table could not be loaded: " + name);
                }

                loaded.Add(name, operation.Result);
            }

            tables = loaded;
            LocaleCode = locale.Identifier.Code;
        }

        public static string Get(string key, params object[] arguments)
        {
            if (!Ready)
            {
                return "";
            }

            string collection = key.StartsWith("content.") ? "Content" : key.StartsWith("message.") ? "Messages" : "UI";
            StringTableEntry entry = tables[collection].GetEntry(key);
            return entry == null ? key : entry.GetLocalizedString(arguments);
        }
    }
}
