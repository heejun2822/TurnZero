using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace TurnZero.Editor
{
    public static class LocalActorMemoryAuthoring
    {
        [MenuItem("TurnZero/Local Playtest/Apply remembered enemy status")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating remembered enemy status.");
            }

            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (LocalActorHealthView view in root.GetComponentsInChildren<LocalActorHealthView>(true))
                {
                    Configure(view);
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            string[] csv = File.ReadAllLines(GameDefinitions.AssetRoot + "Localization/CSV/UI.csv");
            string entry = csv.Single(line => line.StartsWith("\"ui.last_seen\","));
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            using (StringReader reader = new StringReader(csv[0] + "\n" + entry))
            {
                Csv.ImportInto(reader, collection, false, null, false);
            }

            foreach (StringTable table in collection.StringTables)
            {
                table.GetEntry("ui.last_seen").IsSmart = true;
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }
        }

        internal static void Configure(LocalActorHealthView view)
        {
            RectTransform track = (RectTransform)view.transform;
            track.sizeDelta = new Vector2(216, 44);
            RectTransform badge = (RectTransform)view.transform.Find("Slot frame");
            badge.sizeDelta = new Vector2(44, 44);
            TMP_Text number = badge.GetComponentInChildren<TMP_Text>(true);
            number.fontSize = 40;
            number.color = Color.white;

            RectTransform Rect(Transform parent, string name, Vector2 minimum, Vector2 maximum)
            {
                Transform existing = parent.Find(name);
                RectTransform rect = existing != null ? (RectTransform)existing :
                    new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = minimum;
                rect.anchorMax = maximum;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.gameObject.layer = parent.gameObject.layer;
                return rect;
            }

            Image Picture(RectTransform rect, Color color)
            {
                Image image = rect.GetComponent<Image>();
                if (image == null)
                {
                    image = rect.gameObject.AddComponent<Image>();
                }

                image.color = color;
                image.raycastTarget = false;
                return image;
            }

            RectTransform frame = Rect(view.transform, "Memory state", Vector2.zero, Vector2.one);
            Picture(frame, LocalUiPalette.Primary);
            RectTransform body = Rect(frame, "Memory face", Vector2.zero, Vector2.one);
            body.offsetMin = Vector2.one * 2;
            body.offsetMax = Vector2.one * -2;
            Color background = LocalUiPalette.Inset;
            background.a = 1;
            Picture(body, background);
            Image clock = Picture(Rect(body, "Observation clock", new Vector2(0.035f, 0.1f), new Vector2(0.205f, 0.9f)), LocalUiPalette.Primary);
            clock.sprite = AssetDatabase.LoadAssetAtPath<LocalHudIcons>(GameDefinitions.AssetRoot + "Data/LocalHudIcons.asset").Get(HudIcon.Cooldown);
            clock.preserveAspect = true;
            RectTransform ageRect = Rect(body, "Memory age", new Vector2(0.24f, 0), Vector2.one);
            TMP_Text age = ageRect.GetComponent<TMP_Text>();
            if (age == null)
            {
                age = ageRect.gameObject.AddComponent<TextMeshProUGUI>();
            }

            age.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(GameDefinitions.AssetRoot + "Art/Fonts/Pretendard-Medium SDF.asset");
            age.fontSharedMaterial = age.font.material;
            age.fontStyle = FontStyles.Normal;
            age.fontSize = 40;
            age.enableAutoSizing = true;
            age.fontSizeMin = 30;
            age.fontSizeMax = 40;
            age.textWrappingMode = TextWrappingModes.NoWrap;
            age.alignment = TextAlignmentOptions.MidlineLeft;
            age.color = LocalUiPalette.Focus;
            age.raycastTarget = false;
            age.text = "";
            frame.SetAsLastSibling();
            LocalPlaytestBuilder.Wire(view, ("memoryState", frame.gameObject), ("memoryAge", age));
            frame.gameObject.SetActive(false);
        }
    }
}
