using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero.Editor
{
    // Applies one restrained mech console skin to the existing, wired UI objects.
    public static class LocalMechUiAuthoring
    {
        private const string SkinRoot = GameDefinitions.AssetRoot + "Art/UI/MechSkin/";
        private static Sprite surface;
        private static Sprite frame;
        private static Sprite portraitBorder;

        [MenuItem("TurnZero/Local Playtest/Apply mech UI skin")]
        public static void UpgradePrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before styling UI prefabs.");
            }

            EnsureSprites();
            Upgrade("LocalLobby", root => ApplyLobby(root));
            Upgrade("LocalBattleSession", root => ApplyBattle(root.GetComponentInChildren<LocalBattleHud>(true)));
            AssetDatabase.SaveAssets();
        }

        private static void Upgrade(string name, Action<GameObject> apply)
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/" + name + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                apply(root);
                LocalBattleAudioAuthoring.Configure(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void ApplyBattle(LocalBattleHud hud)
        {
            EnsureSprites();
            foreach (string name in new[] { "Match header", "Your roster", "Enemy intel", "AP and inventory", "Command panel" })
            {
                Surface(Find<RectTransform>(hud, name), LocalUiPalette.Panel, true);
            }
            Surface(Find<RectTransform>(hud, "Turn counter frame"), LocalUiPalette.Inset, true);

            foreach (Button button in hud.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<LocalRosterCard>() == null)
                {
                    StyleButton(button, button.name == "Ready" || button.name == "Back to lobby");
                }
            }

            foreach (LocalRosterCard card in hud.GetComponentsInChildren<LocalRosterCard>(true))
            {
                PortraitFrame(Find<Image>(card, "Team accent"), Find<Image>(card, "Portrait"));
                Image badge = Find<Image>(card, "Reserved action badge");
                badge.color = LocalUiPalette.Raised;
                DisableOutline(badge);
                Surface(Find<RectTransform>(card, "Observation age"), LocalUiPalette.Inset, false);
            }

            LocalSelectionView selected = hud.GetComponentInChildren<LocalSelectionView>(true);
            PortraitFrame(Find<Image>(selected, "Selected portrait frame"), Find<Image>(selected, "Selected portrait"));
            Find<Image>(hud, "Command accent").gameObject.SetActive(false);
            foreach (Image image in hud.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Accent" || image.name == "Command accent" || image.name == "Modal accent")
                {
                    image.color = LocalUiPalette.Edge;
                    if (image.name == "Modal accent")
                    {
                        image.gameObject.SetActive(false);
                    }
                }
                if (image.name.StartsWith("Action ", StringComparison.Ordinal) && image.GetComponent<Button>() != null)
                {
                    Frame(image);
                }
                if (image.name.StartsWith("Inventory slot ", StringComparison.Ordinal) ||
                    image.name.StartsWith("Stat ", StringComparison.Ordinal) && image.name != "Stat icon" && image.name != "Stat value")
                {
                    Surface(image.rectTransform, LocalUiPalette.Inset, true);
                }
            }

            LocalActionDetailsView details = hud.GetComponentInChildren<LocalActionDetailsView>(true);
            Image detailBackground = details.GetComponent<Image>();
            if (detailBackground != null)
            {
                detailBackground.color = Color.clear;
                DisableOutline(detailBackground);
            }
            LocalSelectionView selection = hud.GetComponentInChildren<LocalSelectionView>(true);
            Image selectionBackground = selection.GetComponent<Image>();
            if (selectionBackground != null)
            {
                selectionBackground.color = Color.clear;
                DisableOutline(selectionBackground);
            }

            foreach (string name in new[] { "Keyword tooltip", "Craft equipment popup", "Controls guide body", "Match result body", "Replace equipment body" })
            {
                RectTransform panel = Find<RectTransform>(hud, name);
                Surface(panel, LocalUiPalette.Panel, true);
                if (name != "Keyword tooltip")
                {
                    Accent(panel);
                }
            }

            TMP_Text brand = Find<TMP_Text>(hud, "Brand");
            Font(brand, 19, FontStyles.Bold);
            brand.color = LocalUiPalette.Muted;
            TMP_Text available = Find<TMP_Text>(hud, "AP available");
            available.color = LocalUiPalette.Ally;
            Find<TMP_Text>(hud, "AP reserved").color = LocalUiPalette.Reserved;
            Find<TMP_Text>(hud, "AP maximum").color = LocalUiPalette.Muted;
            Find<TMP_Text>(hud, "Perspective").color = LocalUiPalette.Muted;
            Find<TMP_Text>(hud, "Turn number").color = LocalUiPalette.Timing;
            Find<TMP_Text>(hud, "Phase").color = LocalUiPalette.Timing;
            foreach (string name in new[] { "Stat Phase", "Stat Cooldown" })
            {
                RectTransform stat = Find<RectTransform>(hud, name);
                Find<TMP_Text>(stat, "Stat value").color = LocalUiPalette.Timing;
                Find<Image>(stat, "Stat icon").color = LocalUiPalette.Timing;
            }
            Find<TMP_Text>(hud, "Timer").color = LocalUiPalette.Text;
            RectTransform main = Find<RectTransform>(hud, "AP and inventory");
            Rule(main, "Resource divider", 0.05f, 0.535f, 0.95f, LocalUiPalette.Edge);
            Accent(main);
            Accent(Find<RectTransform>(hud, "Command panel"));
            CornerButton(Find<Button>(hud, "Clear selection"), 4, 4);
        }

        public static void ApplyLobby(GameObject root)
        {
            EnsureSprites();
            LocalBattleSetupView view = root.GetComponentInChildren<LocalBattleSetupView>(true);
            BattleConfiguration configuration = new SerializedObject(root.GetComponent<LocalLobbySession>())
                .FindProperty("configuration").objectReferenceValue as BattleConfiguration;
            RectTransform body = Find<RectTransform>(root.transform, "Match setup body");
            Place(body, 0.035f, 0.055f, 0.965f, 0.94f);
            Surface(Find<RectTransform>(root.transform, "Match setup"), new Color(0.025f, 0.043f, 0.065f), false);
            Surface(body, LocalUiPalette.Panel, true);
            Find<Transform>(root.transform, "Modal accent").gameObject.SetActive(false);
            Find<Transform>(root.transform, "Setup eyebrow").gameObject.SetActive(false);
            Accent(body);

            TMP_Text title = Find<TMP_Text>(root.transform, "Setup title");
            Place(title.rectTransform, 0.035f, 0.875f, 0.78f, 0.967f);
            Font(title, 42, FontStyles.Bold);
            title.characterSpacing = 1.8f;
            TMP_Text copy = Find<TMP_Text>(root.transform, "Setup copy");
            Place(copy.rectTransform, 0.036f, 0.815f, 0.96f, 0.87f);
            Font(copy, 15);
            copy.color = LocalUiPalette.Muted;
            Rule(body, "Header divider", 0.035f, 0.802f, 0.965f, LocalUiPalette.Edge);
            TMP_Text fieldHeading = Find<TMP_Text>(root.transform, "Battlefield label");
            Place(fieldHeading.rectTransform, 0.33f, 0.755f, 0.965f, 0.795f);
            Font(fieldHeading, 14, FontStyles.Bold);
            fieldHeading.color = LocalUiPalette.Muted;

            Image[] fieldFrames = new Image[configuration.Fields.Length];
            for (int i = 0; i < configuration.Fields.Length; i++)
            {
                Button button = Find<Button>(root.transform, "Battlefield " + (i + 1));
                float left = 0.33f + i * 0.645f / configuration.Fields.Length;
                Place((RectTransform)button.transform, left, 0.565f, left + 0.645f / configuration.Fields.Length - 0.01f, 0.748f);
                StyleButton(button, false);
                fieldFrames[i] = Find<Image>(button, "Tech frame");
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                Place(label.rectTransform, 0.06f, 0.035f, 0.94f, 0.255f);
                Font(label, 16, FontStyles.Bold);
                Image preview = Picture(button.transform, "Field preview", MapPreview(configuration, i), 0.06f, 0.27f, 0.94f, 0.95f);
                preview.color = Color.white;
                preview.transform.SetAsFirstSibling();
            }

            TMP_FontAsset font = copy.font;
            TMP_SpriteAsset inlineIcons = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(GameDefinitions.AssetRoot + "Data/LocalInlineIcons.asset");
            TMP_Text[] characters = new TMP_Text[GameDefinitions.CharactersPerTeam];
            for (int i = 0; i < characters.Length; i++)
            {
                float top = 0.775f - i * 0.105f;
                RectTransform row = Rect(body, "Lobby unit " + (i + 1), 0.035f, top - 0.093f, 0.297f, top);
                Surface(row, LocalUiPalette.Inset, true);
                Picture(row, "Unit portrait", configuration.Characters[i].Portrait, 0.025f, 0.08f, 0.23f, 0.92f);
                characters[i] = Label(row, "Unit summary", font, 20, 0.27f, 0.10f, 0.97f, 0.9f);
                characters[i].enableAutoSizing = false;
                characters[i].spriteAsset = inlineIcons;
            }

            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                RectTransform team = Find<RectTransform>(root.transform, "Player " + (owner + 1) + " setup");
                Place(team, 0.33f + owner * 0.325f, 0.29f, 0.64f + owner * 0.325f, 0.525f);
                Surface(team, LocalUiPalette.Inset, true);
                TMP_Text heading = Find<TMP_Text>(team, "Team heading");
                Place(heading.rectTransform, 0.035f, 0.71f, 0.965f, 0.95f);
                Font(heading, 22, FontStyles.Bold);
                heading.color = owner == 0 ? LocalUiPalette.Ally : LocalUiPalette.Enemy;
                Find<Transform>(team, "Roster list").gameObject.SetActive(false);
                TMP_Text equipment = Find<TMP_Text>(team, "Equipment heading");
                Place(equipment.rectTransform, 0.035f, 0.52f, 0.965f, 0.70f);
                Font(equipment, 13);
                equipment.color = LocalUiPalette.Muted;
                for (int i = 0; i < GameDefinitions.EquipmentDeckSlots; i++)
                {
                    Button slot = Find<Button>(team, "P" + (owner + 1) + " equipment slot " + (i + 1));
                    Place((RectTransform)slot.transform, 0.035f + i * 0.187f, 0.075f, 0.205f + i * 0.187f, 0.49f);
                    StyleButton(slot, false);
                    Font(slot.GetComponentInChildren<TMP_Text>(), 14);
                }
            }

            TMP_Text message = Find<TMP_Text>(root.transform, "Local profile");
            Place(message.rectTransform, 0.33f, 0.18f, 0.965f, 0.255f);
            Font(message, 14);
            message.color = LocalUiPalette.Muted;
            message.alignment = TextAlignmentOptions.MidlineLeft;
            Button mode = Find<Button>(root.transform, "Match mode");
            Button quick = Find<Button>(root.transform, "Quick deploy");
            Button start = Find<Button>(root.transform, "Start deployment");
            Place((RectTransform)mode.transform, 0.33f, 0.07f, 0.54f, 0.15f);
            Place((RectTransform)quick.transform, 0.56f, 0.07f, 0.745f, 0.15f);
            Place((RectTransform)start.transform, 0.765f, 0.07f, 0.965f, 0.15f);
            StyleButton(mode, false);
            StyleButton(quick, false);
            StyleButton(start, true);
            Font(mode.GetComponentInChildren<TMP_Text>(), 16, FontStyles.Bold);
            Font(quick.GetComponentInChildren<TMP_Text>(), 18, FontStyles.Bold);
            Font(start.GetComponentInChildren<TMP_Text>(), 20, FontStyles.Bold);
            start.GetComponentInChildren<TMP_Text>().color = LocalUiPalette.Inset;
            Button language = root.GetComponentsInChildren<Button>(true).FirstOrDefault(button => button.name == "Language selection");
            if (language != null)
            {
                language.transform.SetParent(body.GetComponentInParent<Canvas>().transform, false);
                CornerButton(language, 108, 88);
                ((RectTransform)language.transform).sizeDelta = new Vector2(210, 40);
                StyleButton(language, false);
            }
            LocalPlaytestBuilder.Wire(view, ("fieldFrames", fieldFrames), ("characterLabels", characters));
        }

        private static void EnsureSprites()
        {
            if (surface != null && frame != null && portraitBorder != null)
            {
                return;
            }
            Directory.CreateDirectory(SkinRoot);
            if (!AssetDatabase.IsValidFolder(SkinRoot.TrimEnd('/')))
            {
                AssetDatabase.Refresh();
            }
            surface = SkinSprite("Surface", false);
            frame = SkinSprite("Frame", true);
            portraitBorder = SkinSprite("PortraitBorder", true, true);
        }

        private static Sprite SkinSprite(string name, bool border, bool square = false)
        {
            string path = SkinRoot + name + ".png";
            if (!File.Exists(path))
            {
                const int size = 64;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float edge = Mathf.Min(x + 0.5f, y + 0.5f, size - x - 0.5f, size - y - 0.5f,
                            (size - 10 - Mathf.Abs(x - y)) * 0.7071f);
                        float alpha = Mathf.Clamp01(edge);
                        if (border)
                        {
                            alpha *= 1 - Mathf.Clamp01(edge - 1.1f);
                        }
                        if (square)
                        {
                            alpha = x < 2 || y < 2 || x >= size - 2 || y >= size - 2 ? 1 : 0;
                        }
                        pixels[y * size + x] = new Color(1, 1, 1, alpha);
                    }
                }
                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = square ? new Vector4(2, 2, 2, 2) : new Vector4(12, 12, 12, 12);
            importer.filterMode = square ? FilterMode.Point : FilterMode.Bilinear;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite MapPreview(BattleConfiguration configuration, int index)
        {
            string path = GameDefinitions.AssetRoot + "Art/UI/FieldPreviews/Field-" + (index + 1) + ".png";
            FieldDefinition field = configuration.Fields[index];
            if (AssetDatabase.GetAssetPath(field).StartsWith(GameDefinitions.MechWorldDataRoot) && File.Exists(path))
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            GameRules rules = configuration.CreateRules(index);
            Texture2D texture = new Texture2D(128, 64, TextureFormat.RGBA32, false);
            Color[] pixels = Enumerable.Repeat(Color.clear, 128 * 64).ToArray();
            for (int y = 0; y < rules.Height; y++)
            {
                for (int x = 0; x < rules.Width; x++)
                {
                    TerrainKind terrain = rules.TerrainAt(new GridCell(x, y));
                    Color ground = field.TileColor(x, y);
                    Color color = terrain == TerrainKind.Wall ? Color.Lerp(ground, LocalUiPalette.Text, 0.55f) :
                        terrain == TerrainKind.LowObstacle ? Color.Lerp(ground, LocalUiPalette.Text, 0.25f) :
                        rules.Home(0, new GridCell(x, y)) ? Color.Lerp(ground, LocalUiPalette.Ally, 0.20f) :
                        rules.Home(1, new GridCell(x, y)) ? Color.Lerp(ground, LocalUiPalette.Enemy, 0.14f) : ground;
                    int px = 14 + (x - y + rules.Height - 1) * 2;
                    int py = 5 + x + y;
                    int height = terrain == TerrainKind.Wall ? 4 : terrain == TerrainKind.LowObstacle ? 2 : 0;
                    for (int level = 0; level < height; level++)
                    {
                        Pixel(pixels, px, py + level, Color.Lerp(color, LocalUiPalette.Inset, 0.45f));
                        Pixel(pixels, px + 2, py + level, Color.Lerp(color, LocalUiPalette.Inset, 0.25f));
                    }
                    Pixel(pixels, px, py + height, color);
                    Pixel(pixels, px + 1, py + height + 1, color);
                    Pixel(pixels, px + 2, py + height, color);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Pixel(Color[] pixels, int x, int y, Color color)
        {
            if (x >= 0 && x < 128 && y >= 0 && y < 64)
            {
                pixels[y * 128 + x] = color;
            }
        }

        private static void CornerButton(Button button, int right, int top)
        {
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(36, 36);
        }

        private static void StyleButton(Button button, bool primary)
        {
            Image image = button.targetGraphic as Image;
            if (image == null)
            {
                return;
            }
            Surface(image.rectTransform, primary ? LocalUiPalette.Primary : LocalUiPalette.Raised,
                !button.name.StartsWith("Action ", StringComparison.Ordinal));
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f);
            colors.selectedColor = new Color(1.22f, 1.22f, 1.22f);
            colors.pressedColor = new Color(0.76f, 0.76f, 0.76f);
            colors.disabledColor = new Color(0.42f, 0.42f, 0.42f, 0.70f);
            colors.fadeDuration = 0.09f;
            button.colors = colors;
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.color = primary ? LocalUiPalette.Inset : LocalUiPalette.Text;
                if (primary)
                {
                    text.fontStyle = FontStyles.Bold;
                }
            }
        }

        private static void Surface(RectTransform root, Color color, bool border)
        {
            Image image = root.GetComponent<Image>();
            if (image == null)
            {
                image = root.gameObject.AddComponent<Image>();
            }
            image.sprite = surface;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.useSpriteMesh = false;
            image.pixelsPerUnitMultiplier = 1;
            image.fillCenter = true;
            image.color = color;
            DisableOutline(image);
            if (border)
            {
                Image edge = Picture(root, "Tech frame", frame, 0, 0, 1, 1);
                edge.type = Image.Type.Sliced;
                edge.color = LocalUiPalette.Edge;
                edge.transform.SetAsFirstSibling();
            }
            else
            {
                Transform old = root.Find("Tech frame");
                if (old != null)
                {
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
                }
            }
        }

        private static void Frame(Image image)
        {
            image.sprite = frame;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1;
            DisableOutline(image);
        }

        private static void PortraitFrame(Image image, Image portrait)
        {
            Frame(image);
            image.sprite = portraitBorder;
            image.fillCenter = false;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = portrait.rectTransform.anchorMin;
            image.rectTransform.anchorMax = portrait.rectTransform.anchorMax;
            image.rectTransform.offsetMin = portrait.rectTransform.offsetMin - Vector2.one * 2;
            image.rectTransform.offsetMax = portrait.rectTransform.offsetMax + Vector2.one * 2;
            image.transform.SetAsLastSibling();
        }

        private static void DisableOutline(Image image)
        {
            Outline outline = image.GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = false;
            }
        }

        private static void Accent(RectTransform root)
        {
            Rule(root, "Tech accent", 0.035f, 1, 0.19f, LocalUiPalette.Frame);
            RectTransform rect = (RectTransform)root.Find("Tech accent");
            rect.pivot = new Vector2(0.5f, 1);
            rect.anchoredPosition = new Vector2(0, -3);
            rect.gameObject.SetActive(true);
        }

        private static void Rule(Transform parent, string name, float left, float y, float right, Color color)
        {
            RectTransform rect = Rect(parent, name, left, y, right, y);
            rect.sizeDelta = new Vector2(0, 1.5f);
            Image image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<Image>();
            }
            image.color = color;
            image.raycastTarget = false;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            RectTransform rect = Rect(parent, name, x0, y0, x1, y1);
            Image image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<Image>();
            }
            image.sprite = sprite;
            image.preserveAspect = sprite != frame;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, int size, float x0, float y0, float x1, float y1)
        {
            RectTransform rect = Rect(parent, name, x0, y0, x1, y1);
            TextMeshProUGUI label = rect.GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            }
            label.font = font;
            Font(label, size);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.richText = true;
            return label;
        }

        private static void Font(TMP_Text label, int size, FontStyles style = FontStyles.Normal)
        {
            label.fontSize = size;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Min(12, size);
            label.fontStyle = style;
            label.color = LocalUiPalette.Text;
        }

        private static RectTransform Rect(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            Transform found = parent.Find(name);
            RectTransform rect = found == null ? new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>() : (RectTransform)found;
            rect.gameObject.layer = LayerMask.NameToLayer("UI");
            rect.SetParent(parent, false);
            Place(rect, x0, y0, x1, y1);
            return rect;
        }

        private static void Place(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static T Find<T>(Component root, string name) where T : Component
        {
            return root.GetComponentsInChildren<T>(true).First(component => component.name == name);
        }
    }
}
