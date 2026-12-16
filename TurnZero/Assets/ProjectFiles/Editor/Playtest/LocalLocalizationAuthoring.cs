using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace TurnZero.Editor
{
    public static class LocalLocalizationAuthoring
    {
        private const string Root = "Assets/ProjectFiles/Localization/";
        private const string Fonts = "Assets/ProjectFiles/Art/Fonts/Pretendard-";

        public static string EditorText(string key)
        {
            StringTable table = LocalizationEditorSettings.GetStringTableCollection("UI")?.GetTable("en") as StringTable;
            return table?.GetEntry(key)?.Value ?? key;
        }

        [MenuItem("TurnZero/Localization/Import CSV and apply UI")]
        public static void ImportAndApply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before authoring localized UI.");
            }

            foreach (string name in new[] { "UI", "Content", "Messages" })
            {
                StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(name);
                using (StreamReader reader = new StreamReader(Root + "CSV/" + name + ".csv"))
                {
                    Csv.ImportInto(reader, collection, false, null, false);
                }

                foreach (StringTable table in collection.StringTables)
                {
                    foreach (StringTableEntry entry in table.Values)
                    {
                        entry.IsSmart = entry.Value.Contains("{");
                    }

                    LocalizationEditorSettings.SetPreloadTableFlag(table, true, false);
                    EditorUtility.SetDirty(table);
                    AssetDatabase.SaveAssetIfDirty(table);
                }

                EditorUtility.SetDirty(collection.SharedData);
                EditorUtility.SetDirty(collection);
                AssetDatabase.SaveAssetIfDirty(collection.SharedData);
                AssetDatabase.SaveAssetIfDirty(collection);
            }

            LocalizationSettings.ProjectLocale = LocalizationEditorSettings.GetLocale("ko");
            EditorUtility.SetDirty(LocalizationEditorSettings.ActiveLocalizationSettings);
            AssetDatabase.SaveAssetIfDirty(LocalizationEditorSettings.ActiveLocalizationSettings);

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            foreach (FieldDefinition field in configuration.Fields)
            {
                string key = "content.field." + field.DisplayName.ToLowerInvariant().Replace(" ", "_");
                if (string.IsNullOrEmpty(field.LocalizationKey) &&
                    LocalizationEditorSettings.GetStringTableCollection("Content").SharedData.GetEntry(key) != null)
                {
                    field.LocalizationKey = key;
                    EditorUtility.SetDirty(field);
                    AssetDatabase.SaveAssetIfDirty(field);
                }
            }

            foreach (string path in new[] { GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab", GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab" })
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Apply(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { GameDefinitions.AssetRoot + "Prefabs/World" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    TMP_Text[] labels = root.GetComponentsInChildren<TMP_Text>(true);
                    foreach (TMP_Text label in labels)
                    {
                        SetFont(label);
                    }

                    if (labels.Length > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            ExportCsv();
        }

        [MenuItem("TurnZero/Localization/Export string tables to CSV")]
        public static void ExportCsv()
        {
            foreach (string name in new[] { "UI", "Content", "Messages" })
            {
                using (StreamWriter writer = new StreamWriter(Root + "CSV/" + name + ".csv", false, new System.Text.UTF8Encoding(true)))
                {
                    Csv.Export(writer, LocalizationEditorSettings.GetStringTableCollection(name), null);
                }

                AssetDatabase.ImportAsset(Root + "CSV/" + name + ".csv");
            }
        }

        public static void Apply(GameObject root)
        {
            if (LocalizationEditorSettings.GetStringTableCollection("UI") == null)
            {
                return;
            }

            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            configuration.DamageNumberFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "Bold SDF.asset");
            EditorUtility.SetDirty(configuration);
            AssetDatabase.SaveAssetIfDirty(configuration);

            HashSet<TMP_Text> dynamicLabels = new HashSet<TMP_Text>();
            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || component.GetType().Namespace != "TurnZero")
                {
                    continue;
                }

                SerializedProperty iterator = new SerializedObject(component).GetIterator();
                while (iterator.NextVisible(true))
                {
                    if (iterator.propertyType == SerializedPropertyType.ObjectReference && iterator.objectReferenceValue is TMP_Text label)
                    {
                        dynamicLabels.Add(label);
                    }
                }
            }

            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                SetFont(label);
                if (!dynamicLabels.Contains(label))
                {
                    BindStatic(label);
                }
            }

            Canvas canvas = null;
            foreach (Canvas candidate in root.GetComponentsInChildren<Canvas>(true))
            {
                if (candidate.renderMode != RenderMode.WorldSpace)
                {
                    canvas = candidate;
                    break;
                }
            }
            if (canvas == null)
            {
                return;
            }

            CanvasGroup group = canvas.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = canvas.gameObject.AddComponent<CanvasGroup>();
            }

            LocalLocalizationView view = root.GetComponent<LocalLocalizationView>();
            if (view == null)
            {
                view = root.AddComponent<LocalLocalizationView>();
            }
            Transform existing = canvas.transform.Find("Language selection");
            LocalBattleHelpView help = root.GetComponentInChildren<LocalBattleHelpView>(true);
            Transform languageParent = canvas.transform;
            if (help != null)
            {
                foreach (TMP_Text label in help.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label.name == "Controls title")
                    {
                        languageParent = label.transform.parent;
                        break;
                    }
                }

                if (existing != null)
                {
                    existing.SetParent(languageParent, false);
                }
                else
                {
                    existing = languageParent.Find("Language selection");
                }
            }
            Button button;
            if (existing == null)
            {
                GameObject panel = new GameObject("Language selection", typeof(RectTransform), typeof(Image), typeof(Button));
                panel.transform.SetParent(languageParent, false);
                RectTransform rect = panel.GetComponent<RectTransform>();
                rect.anchorMin = help != null ? Vector2.zero : Vector2.one;
                rect.anchorMax = rect.anchorMin;
                rect.pivot = help != null ? Vector2.zero : Vector2.one;
                rect.anchoredPosition = help != null ? new Vector2(20, 16) : new Vector2(-16, -12);
                rect.sizeDelta = new Vector2(184, 34);
                panel.GetComponent<Image>().color = new Color(0.06f, 0.12f, 0.16f, 0.96f);
                button = panel.GetComponent<Button>();
                GameObject textObject = new GameObject("Language label", typeof(RectTransform), typeof(TextMeshProUGUI));
                textObject.transform.SetParent(panel.transform, false);
                TMP_Text label = textObject.GetComponent<TMP_Text>();
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = Vector2.zero;
                label.rectTransform.offsetMax = Vector2.zero;
                label.fontSize = 16;
                label.alignment = TextAlignmentOptions.Center;
                SetFont(label);
                Bind(label, "UI", "ui.language");
            }
            else
            {
                button = existing.GetComponent<Button>();
                RectTransform rect = (RectTransform)existing;
                rect.anchorMin = help != null ? Vector2.zero : Vector2.one;
                rect.anchorMax = rect.anchorMin;
                rect.pivot = help != null ? Vector2.zero : Vector2.one;
                rect.anchoredPosition = help != null ? new Vector2(20, 16) : new Vector2(-16, -12);
            }

            LocalPlaytestBuilder.Wire(view, ("canvas", group), ("languageButton", button));
        }

        private static void SetFont(TMP_Text label)
        {
            string name = label.name.ToLowerInvariant();
            bool body = name.Contains("copy") || name.Contains("information") || name.Contains("tooltip") ||
                name.Contains("message") || name.Contains("log") || name.Contains("footer") || name.Contains("profile") || name == "unit summary";
            bool heading = !body && ((label.fontStyle & FontStyles.Bold) != 0 && label.GetComponentInParent<Button>(true) == null || name.Contains("title") ||
                name.Contains("heading") || name.Contains("health") || name.Contains("number") || name.Contains("timer") ||
                name.Contains("banner") || name.Contains("cost") || name.StartsWith("value") ||
                name == "brand" || name == "phase" || name == "selected name" || name == "ap available");
            string weight = body ? "Regular" : heading ? "Bold" : "Medium";
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + weight + " SDF.asset");
            label.fontSharedMaterial = label.font.material;
            label.fontStyle &= ~FontStyles.Bold;
            label.fontWeight = FontWeight.Regular;
        }

        private static void BindStatic(TMP_Text label)
        {
            LocalizeStringEvent existing = label.GetComponent<LocalizeStringEvent>();
            if (existing != null && !existing.StringReference.IsEmpty)
            {
                return;
            }

            foreach (string name in new[] { "UI", "Content" })
            {
                StringTable table = LocalizationEditorSettings.GetStringTableCollection(name).GetTable("en") as StringTable;
                foreach (StringTableEntry entry in table.Values)
                {
                    if (string.Equals(entry.Value, label.text, StringComparison.OrdinalIgnoreCase) && !entry.IsSmart)
                    {
                        Bind(label, name, entry.Key);
                        return;
                    }
                }
            }
        }

        private static void Bind(TMP_Text label, string collection, string key)
        {
            LocalizeStringEvent localized = label.GetComponent<LocalizeStringEvent>();
            if (localized == null)
            {
                localized = label.gameObject.AddComponent<LocalizeStringEvent>();
            }
            localized.StringReference = new LocalizedString(collection, key);
            if (localized.OnUpdateString.GetPersistentEventCount() == 0)
            {
                UnityAction<string> setter = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), label, "set_text");
                UnityEventTools.AddPersistentListener(localized.OnUpdateString, setter);
            }

            StringTable korean = LocalizationEditorSettings.GetStringTableCollection(collection).GetTable("ko") as StringTable;
            label.text = korean.GetEntry(key).Value;
        }
    }
}
