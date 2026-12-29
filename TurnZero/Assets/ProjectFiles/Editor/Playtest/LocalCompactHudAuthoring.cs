using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero.Editor
{
    // Reuses the authored HUD and its serialized references while arranging the compact interface.
    public static class LocalCompactHudAuthoring
    {
        private static readonly Color Panel = new Color(0.035f, 0.085f, 0.115f, 0.98f);
        private static readonly Color Edge = new Color(0.3f, 0.39f, 0.44f);

        [MenuItem("TurnZero/Local Playtest/Apply compact in-game UI")]
        public static void UpgradePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before upgrading the HUD.");
            }

            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Apply(root.GetComponentInChildren<LocalBattleHud>(true));
                foreach (LocalActorView actor in root.GetComponentsInChildren<LocalActorView>(true))
                {
                    LocalPlaytestBuilder.AttachHealthBar(actor);
                }
                LocalLocalizationAuthoring.Apply(root);
                LocalMechUiAuthoring.ApplyBattle(root.GetComponentInChildren<LocalBattleHud>(true));
                LocalBattleAudioAuthoring.Configure(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        public static void Apply(LocalBattleHud hud)
        {
            LocalHudIcons icons = ImportIcons();
            RectTransform safe = Find<RectTransform>(hud, "Safe area");
            RectTransform main = Find<RectTransform>(hud, "AP and inventory");
            RectTransform commands = Find<RectTransform>(hud, "Command panel");
            RectTransform own = Find<RectTransform>(hud, "Your roster");
            RectTransform enemy = Find<RectTransform>(hud, "Enemy intel");
            Surface(own, Panel);
            Surface(enemy, Panel);
            foreach (string name in new[] { "Intel heading", "Intel rule", "Intel footer", "Build label", "Base health" })
            {
                Find<Transform>(hud, name).gameObject.SetActive(false);
            }
            RectTransform header = Find<RectTransform>(hud, "Match header");
            Surface(header, Panel);
            Find<Transform>(hud, "Accent").gameObject.SetActive(false);
            Find<Transform>(hud, "Brand").gameObject.SetActive(false);
            Place(Find<RectTransform>(hud, "Perspective"), 0.22f, 0.08f, 0.66f, 0.34f);
            Find<Transform>(hud, "Perspective").gameObject.SetActive(true);
            Find<TMP_Text>(hud, "Perspective").alignment = TextAlignmentOptions.MidlineLeft;
            Find<TMP_Text>(hud, "Perspective").fontSize = 12;

            LocalBaseStatusView[] homes = { Base(own, false, icons), Base(enemy, true, icons) };
            foreach (LocalRosterCard card in hud.GetComponentsInChildren<LocalRosterCard>(true))
            {
                Card(card, card.name.StartsWith("Enemy", StringComparison.Ordinal), icons);
            }

            TMP_Text phase = Find<TMP_Text>(hud, "Phase");
            phase.transform.SetParent(header, false);
            RectTransform turnFrame = Box(header, "Turn counter frame", LocalUiPalette.Inset, 0.025f, 0.14f, 0.18f, 0.90f);
            TMP_Text turn = Label(turnFrame, "Turn number", "1", 42, 0.035f, 0.025f, 0.965f, 0.975f);
            turn.fontStyle = FontStyles.Bold;
            turn.enableAutoSizing = true;
            turn.alignment = TextAlignmentOptions.Center;
            LocalPlaytestBuilder.Wire(hud.GetComponentInChildren<LocalMatchHeaderView>(true), ("turnText", turn));
            Place(phase.rectTransform, 0.22f, 0.36f, 0.66f, 0.91f);
            phase.fontSize = 25;
            phase.fontStyle = FontStyles.Bold;
            phase.enableAutoSizing = true;
            phase.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_Text timer = Find<TMP_Text>(hud, "Timer");
            timer.transform.SetParent(header, false);
            Place(timer.rectTransform, 0.69f, 0.12f, 0.96f, 0.90f);
            timer.fontSize = 40;
            timer.fontStyle = FontStyles.Bold;
            timer.enableAutoSizing = true;
            timer.alignment = TextAlignmentOptions.Center;
            RectTransform ready = Find<RectTransform>(hud, "Ready");
            ready.SetParent(main, false);
            Place(ready, 0.035f, 0.025f, 0.835f, 0.16f);
            TMP_Text readyLabel = ready.GetComponentInChildren<TMP_Text>(true);
            readyLabel.fontSize = 24;
            readyLabel.fontStyle = FontStyles.Bold;

            Transform tools = Find<Transform>(hud, "Local test toolbar");
            Transform help = Find<Transform>(hud, "Controls guide");
            Transform helpBody = help.GetChild(0);
            // Modal() may include a backdrop sibling before its body; use the title's parent.
            helpBody = Find<Transform>(hud, "Controls title").parent;
            tools.SetParent(helpBody, false);
            Place((RectTransform)tools, 0.025f, 0.13f, 0.975f, 0.19f);
            Place(Find<RectTransform>(hud, "Controls copy"), 0.07f, 0.22f, 0.93f, 0.80f);
            Button guide = Find<Button>(hud, "Controls");
            guide.transform.SetParent(main, false);
            Place((RectTransform)guide.transform, 0.855f, 0.025f, 0.965f, 0.16f);
            guide.GetComponentInChildren<TMP_Text>(true).text = "";
            Picture(guide.transform, "Settings icon", icons.Get(HudIcon.Equipment), 0.17f, 0.17f, 0.83f, 0.83f);
            LocalPlaytestBuilder.Wire(hud.GetComponent<LocalHudLayout>(), ("controls", (RectTransform)guide.transform));
            for (int i = 0; i < tools.childCount; i++)
            {
                Place((RectTransform)tools.GetChild(i), i / 5f + 0.005f, 0, (i + 1) / 5f - 0.005f, 1);
            }
            TMP_Text helpCopy = Find<TMP_Text>(hud, "Controls copy");
            helpCopy.text = helpCopy.text.Replace("T wait-cancel", "T wait. ESC or right-click cancels target/path selection; otherwise it deselects the character. Reserved commands and AP are kept")
                .Replace("Right-click moves immediately. ", "")
                .Replace("Enemy * values are last observed.", "Dim enemy values are last observed. A dash means never observed.");

            Selection(hud, icons);
            Actions(hud, icons);
            Details(hud, icons);
            Inventory(hud, icons);
            CraftPopup(hud, safe);
            OrderMarkers(hud, safe, icons);
            ApplyDeathMarks(hud);
            foreach (TMP_Text text in hud.GetComponentsInChildren<TMP_Text>(true))
            {
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = Mathf.Min(12, text.fontSize);
            }
            LocalPlaytestBuilder.Wire(hud, ("commandPanel", commands.gameObject), ("bases", homes));
            commands.gameObject.SetActive(false);
            hud.GetComponent<LocalHudLayout>().RefreshLayout();
            EditorUtility.SetDirty(hud);
        }

        internal static void ApplyDeathMarks(LocalBattleHud hud)
        {
            LocalHudIcons icons = AssetDatabase.LoadAssetAtPath<LocalHudIcons>(GameDefinitions.AssetRoot + "Data/LocalHudIcons.asset");

            foreach (LocalRosterCard card in hud.GetComponentsInChildren<LocalRosterCard>(true))
            {
                Image portrait = Find<Image>(card, "Portrait");
                Image mark = Picture(portrait.transform, "Death mark", icons.Get(HudIcon.Close), 0.12f, 0.12f, 0.88f, 0.88f);
                mark.color = new Color(1, 0.12f, 0.16f);
                mark.gameObject.SetActive(false);
                LocalPlaytestBuilder.Wire(card, ("deathMark", mark));
            }
        }

        private static LocalHudIcons ImportIcons()
        {
            string folder = GameDefinitions.AssetRoot + "Art/UI/Icons";
            Directory.CreateDirectory(folder);
            Sprite[] sprites = new Sprite[Enum.GetValues(typeof(HudIcon)).Length];
            foreach (HudIcon icon in Enum.GetValues(typeof(HudIcon)))
            {
                string name = icon.ToString().ToLowerInvariant();
                string destination = folder + "/" + name + ".png";
                string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../../output/ui-proposal/icons-v10/256/" + name + ".png"));
                bool changed = !File.Exists(destination);
                if (changed)
                {
                    File.Copy(source, destination, true);
                    AssetDatabase.ImportAsset(destination);
                }
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(destination);
                if (changed || importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize = 256;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                }
                sprites[(int)icon] = AssetDatabase.LoadAssetAtPath<Sprite>(destination);
            }

            string path = GameDefinitions.AssetRoot + "Data/LocalHudIcons.asset";
            LocalHudIcons result = AssetDatabase.LoadAssetAtPath<LocalHudIcons>(path);
            if (result == null)
            {
                result = ScriptableObject.CreateInstance<LocalHudIcons>();
                AssetDatabase.CreateAsset(result, path);
            }
            LocalPlaytestBuilder.Wire(result, ("sprites", sprites));
            EditorUtility.SetDirty(result);
            return result;
        }

        private static void Card(LocalRosterCard card, bool enemy, LocalHudIcons icons)
        {
            Image portrait = Find<Image>(card, "Portrait");
            Image border = Find<Image>(card, "Team accent");
            Surface(border.rectTransform, Edge);
            border.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 2;
            border.GetComponent<Outline>().enabled = false;
            float bottom = enemy ? 0.31f : 0.53f;
            Place(border.rectTransform, 0.09f, bottom - 0.012f, 0.91f, 0.98f);
            border.transform.SetAsFirstSibling();
            Place(portrait.rectTransform, 0.11f, bottom, 0.89f, 0.965f);
            Image heart = Picture(card.transform, "HP heart", icons.Get(HudIcon.Health), 0.08f, enemy ? 0.12f : 0.38f, 0.25f, enemy ? 0.27f : 0.49f);
            TMP_Text health = Find<TMP_Text>(card, "Health");
            Place(health.rectTransform, 0.27f, enemy ? 0.11f : 0.375f, 0.96f, enemy ? 0.28f : 0.50f);
            health.fontSize = 15;
            health.alignment = TextAlignmentOptions.Left;
            TMP_Text number = Find<TMP_Text>(card, "Character name");
            Place(number.rectTransform, 0.14f, 0.78f, 0.42f, 0.965f);
            number.fontSize = 16;
            number.transform.SetAsLastSibling();
            RectTransform track = Find<RectTransform>(card, "Health track");
            Place(track, 0.10f, enemy ? 0.03f : 0.315f, 0.90f, enemy ? 0.09f : 0.36f);
            RectTransform badge = Box(card.transform, "Observation age", Panel, 0.50f, 0.76f, 0.99f, 0.97f);
            TMP_Text status = Find<TMP_Text>(card, "Status");
            status.transform.SetParent(badge, false);
            Place(status.rectTransform, 0, 0, 1, 1);
            status.fontSize = 12;
            status.alignment = TextAlignmentOptions.Center;
            RectTransform order = Box(card.transform, "Reserved action badge", new Color(0.055f, 0.11f, 0.145f), 0.045f, 0.04f, 0.955f, 0.28f);
            TMP_Text cost = Find<TMP_Text>(card, "Order");
            cost.transform.SetParent(order, false);
            Place(cost.rectTransform, 0.44f, 0.1f, 0.95f, 0.9f);
            cost.fontSize = 13;
            cost.alignment = TextAlignmentOptions.Center;
            Image orderIcon = Picture(order, "Order icon", icons.Get(HudIcon.Wait), 0.3f, 0.1f, 0.7f, 0.9f);
            LocalPlaytestBuilder.Wire(card, ("icons", icons), ("healthIcon", heart), ("healthTrack", track.GetComponent<Image>()),
                ("healthBar", HealthBar(track, Find<Image>(card, "Health fill"), false)),
                ("orderIcon", orderIcon), ("observationBadge", badge.gameObject));
        }

        private static LocalBaseStatusView Base(Transform parent, bool enemy, LocalHudIcons icons)
        {
            RectTransform root = Rect(parent, enemy ? "Enemy base" : "Own base", 0.02f, 0.04f, 0.20f, 0.96f);
            Image icon = Picture(root, "Base icon", icons.Get(HudIcon.Base), 0.18f, enemy ? 0.31f : 0.53f, 0.82f, 0.97f);
            Picture(root, "Base HP heart", icons.Get(HudIcon.Health), 0.04f, enemy ? 0.12f : 0.38f, 0.23f, enemy ? 0.27f : 0.49f);
            TMP_Text health = Label(root, "Base HP", "-/-", 15, 0.24f, enemy ? 0.11f : 0.375f, 0.98f, enemy ? 0.28f : 0.5f);
            RectTransform track = Box(root, "Base health track", new Color(0.16f, 0.25f, 0.3f), 0.09f, enemy ? 0.03f : 0.315f, 0.91f, enemy ? 0.09f : 0.36f);
            Image fill = Picture(track, "Base health fill", null, 0, 0, 1, 1);
            fill.preserveAspect = false;
            LocalBaseStatusView result = root.GetComponent<LocalBaseStatusView>();
            if (result == null)
            {
                result = root.gameObject.AddComponent<LocalBaseStatusView>();
            }
            LocalPlaytestBuilder.Wire(result, ("enemy", enemy), ("icon", icon), ("health", health),
                ("healthBar", HealthBar(track, fill, false)));
            return result;
        }

        private static void Selection(LocalBattleHud hud, LocalHudIcons icons)
        {
            LocalSelectionView view = hud.GetComponentInChildren<LocalSelectionView>(true);
            RectTransform root = (RectTransform)view.transform;
            Image portrait = Find<Image>(view, "Selected portrait");
            Place(portrait.rectTransform, 0.005f, 0.08f, 0.21f, 0.94f);
            RectTransform frame = Box(root, "Selected portrait frame", Edge, 0, 0.065f, 0.215f, 0.955f);
            frame.GetComponent<Image>().fillCenter = false;
            frame.GetComponent<Image>().pixelsPerUnitMultiplier = 10;
            frame.SetAsFirstSibling();
            Place(Find<TMP_Text>(view, "Selected name").rectTransform, 0.25f, 0.53f, 0.93f, 0.94f);
            Find<TMP_Text>(view, "Selected name").fontSize = 20;
            Picture(root, "Selected HP heart", icons.Get(HudIcon.Health), 0.25f, 0.19f, 0.31f, 0.43f);
            TMP_Text hp = Find<TMP_Text>(view, "Selected HP");
            Place(hp.rectTransform, 0.33f, 0.16f, 0.53f, 0.46f);
            hp.fontSize = 18;
            RectTransform track = Box(root, "Selected health track", Edge, 0.55f, 0.23f, 0.94f, 0.39f);
            Image fill = Picture(track, "Selected health fill", null, 0, 0, 1, 1);
            fill.preserveAspect = false;
            TMP_Text status = Find<TMP_Text>(view, "Selected status");
            Place(status.rectTransform, 0.25f, 0, 0.95f, 0.15f);
            Find<TMP_Text>(view, "Reserved order").gameObject.SetActive(false);
            Button close = Button(root, "Clear selection", 0.94f, 0.68f, 1, 0.99f);
            Picture(close.transform, "Close icon", icons.Get(HudIcon.Close), 0.1f, 0.1f, 0.9f, 0.9f);
            LocalPlaytestBuilder.Wire(view, ("healthBar", HealthBar(track, fill, true)),
                ("portraitFrame", frame.GetComponent<Image>()), ("closeButton", close));
        }

        private static void Actions(LocalBattleHud hud, LocalHudIcons icons)
        {
            LocalActionButtonsView view = hud.GetComponentInChildren<LocalActionButtonsView>(true);
            Image[] pictures = new Image[5];
            Image[] borders = new Image[5];
            TMP_Text[] costs = new TMP_Text[5];
            string[] keys = { "Q", "W", "E", "R", "T" };
            for (int i = 0; i < 5; i++)
            {
                Button button = Find<Button>(view, "Action " + (BattleAction)i);
                Place((RectTransform)button.transform, i / 5f + 0.005f, 0.02f, (i + 1) / 5f - 0.005f, 0.98f);
                borders[i] = button.GetComponent<Image>();
                RectTransform inner = Box(button.transform, "Button surface", Panel, 0, 0, 1, 1);
                inner.offsetMin = new Vector2(2, 2);
                inner.offsetMax = new Vector2(-2, -2);
                inner.SetAsFirstSibling();
                button.targetGraphic = inner.GetComponent<Image>();
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                Place(label.rectTransform, 0.02f, 0.25f, 0.98f, 0.47f);
                label.fontSize = 13;
                TMP_Text hotkey = Label(button.transform, "Hotkey", keys[i], 14, 0, 1, 0, 1);
                hotkey.rectTransform.pivot = new Vector2(0, 1);
                hotkey.rectTransform.sizeDelta = new Vector2(20, 20);
                hotkey.rectTransform.anchoredPosition = new Vector2(7, -5);
                hotkey.alignment = TextAlignmentOptions.TopLeft;
                pictures[i] = Picture(button.transform, "Action icon", icons.ForAction((BattleAction)i), 0.27f, 0.47f, 0.73f, 0.80f);
                costs[i] = Label(button.transform, "Action cost", "", 14, 0.03f, 0.035f, 0.97f, 0.25f);
                costs[i].alignment = TextAlignmentOptions.Center;
            }
            LocalPlaytestBuilder.Wire(view, ("actionIcons", pictures), ("borders", borders), ("costs", costs), ("icons", icons));
            Image material = Picture(Find<Button>(view, "Action Equipment").transform, "Craft material cost", icons.Get(HudIcon.Material), 0.23f, 0.04f, 0.43f, 0.24f);
            LocalPlaytestBuilder.Wire(view, ("craftMaterial", material));
        }

        private static void Details(LocalBattleHud hud, LocalHudIcons icons)
        {
            LocalActionDetailsView view = hud.GetComponentInChildren<LocalActionDetailsView>(true);
            Transform root = view.transform;
            TMP_Text title = Label(root, "Action title", "WAIT", 22, 0.18f, 0.83f, 0.97f, 0.99f);
            Image icon = Picture(root, "Detail action icon", icons.Get(HudIcon.Wait), 0.025f, 0.83f, 0.13f, 0.99f);
            foreach (string oldStat in new[] { "Stat Damage", "Stat Range", "Stat Area" })
            {
                Transform old = root.Find(oldStat);
                if (old != null)
                {
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
                }
            }

            TMP_Text[] values = new TMP_Text[3];
            HudIcon[] symbols = { HudIcon.AP, HudIcon.Phase, HudIcon.Cooldown };
            string[] keywords = { "ap", "phase", "cooldown" };
            for (int i = 0; i < symbols.Length; i++)
            {
                float left = i / 3f + 0.015f;
                RectTransform cell = Box(root, "Stat " + symbols[i], new Color(0.035f, 0.09f, 0.12f), left, 0.67f, left + 0.30f, 0.82f);
                Picture(cell, "Stat icon", icons.Get(symbols[i]), 0.07f, 0.16f, 0.42f, 0.84f);
                values[i] = Label(cell, "Stat value", "-", 19, 0.44f, 0.05f, 0.98f, 0.95f);
                values[i].alignment = TextAlignmentOptions.Center;
                RectTransform tooltip = Box(cell, "Tooltip", new Color(0.02f, 0.035f, 0.05f), -i * 1.11f, 1.05f, 3.15f - i * 1.11f, 4.9f);
                TMP_Text tip = Label(tooltip, "Tooltip label", LocalLocalizationAuthoring.EditorText("ui.tooltip." + keywords[i]), 15, 0.035f, 0.05f, 0.965f, 0.95f);
                tip.alignment = TextAlignmentOptions.MidlineLeft;
                tooltip.GetComponent<Image>().raycastTarget = false;
                LocalStatTooltip target = cell.GetComponent<LocalStatTooltip>();
                if (target == null)
                {
                    target = cell.gameObject.AddComponent<LocalStatTooltip>();
                }
                LocalPlaytestBuilder.Wire(target, ("tooltip", tooltip.gameObject));
                tooltip.gameObject.SetActive(false);
            }

            RectTransform scrollRoot = Rect(root, "Description scroll", 0.035f, 0.10f, 0.965f, 0.64f);
            Image scrollSurface = scrollRoot.GetComponent<Image>();
            if (scrollSurface == null)
            {
                scrollSurface = scrollRoot.gameObject.AddComponent<Image>();
            }
            scrollSurface.color = Color.clear;
            ScrollRect scroll = scrollRoot.GetComponent<ScrollRect>();
            if (scroll == null)
            {
                scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            }
            RectTransform viewport = Rect(scrollRoot, "Viewport", 0, 0, 0.96f, 1);
            if (viewport.GetComponent<RectMask2D>() == null)
            {
                viewport.gameObject.AddComponent<RectMask2D>();
            }
            TMP_Text description = Find<TMP_Text>(view, "Action information");
            description.transform.SetParent(viewport, false);
            Place(description.rectTransform, 0, 1, 1, 1);
            description.rectTransform.pivot = new Vector2(0.5f, 1);
            description.fontSize = 18;
            description.enableAutoSizing = false;
            description.color = new Color(0.85f, 0.90f, 0.94f);
            description.paragraphSpacing = 5;
            description.alignment = TextAlignmentOptions.TopLeft;
            description.overflowMode = TextOverflowModes.Overflow;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.richText = true;
            description.raycastTarget = true;
            description.spriteAsset = LocalInlineIconAuthoring.Build(icons);
            ContentSizeFitter fitter = description.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = description.gameObject.AddComponent<ContentSizeFitter>();
            }
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = description.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24;
            RectTransform track = Box(scrollRoot, "Scroll track", new Color(0.08f, 0.15f, 0.19f), 0.982f, 0, 0.997f, 1);
            RectTransform handle = Box(track, "Handle", new Color(0.34f, 0.56f, 0.62f), 0, 0, 1, 1);
            Scrollbar scrollbar = track.GetComponent<Scrollbar>();
            if (scrollbar == null)
            {
                scrollbar = track.gameObject.AddComponent<Scrollbar>();
            }
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            RectTransform bubble = Box(root, "Keyword tooltip", new Color(0.02f, 0.035f, 0.05f), 0.02f, 0.015f, 0.98f, 0.66f);
            bubble.GetComponent<Image>().raycastTarget = false;
            TMP_Text bubbleText = Label(bubble, "Keyword explanation", "", 15, 0.035f, 0.05f, 0.965f, 0.95f);
            bubbleText.alignment = TextAlignmentOptions.MidlineLeft;
            LocalActionTextTooltip links = description.GetComponent<LocalActionTextTooltip>();
            if (links == null)
            {
                links = description.gameObject.AddComponent<LocalActionTextTooltip>();
            }
            LocalPlaytestBuilder.Wire(links, ("text", description), ("tooltip", bubble.gameObject), ("tooltipText", bubbleText), ("scroll", scroll));
            bubble.gameObject.SetActive(false);
            TMP_Text availability = Label(root, "Action availability", "", 14, 0.04f, 0.005f, 0.96f, 0.095f);
            availability.color = new Color(0.95f, 0.72f, 0.38f);
            availability.enableAutoSizing = true;
            LocalPlaytestBuilder.Wire(view, ("title", title), ("values", values), ("icon", icon), ("icons", icons), ("description", links), ("availability", availability));
        }

        private static void Inventory(LocalBattleHud hud, LocalHudIcons icons)
        {
            LocalApPanel view = hud.GetComponentInChildren<LocalApPanel>(true);
            Transform root = view.transform;
            TMP_Text available = Find<TMP_Text>(view, "AP available");
            Place(available.rectTransform, 0.065f, 0.715f, 0.46f, 0.88f);
            available.fontSize = 44;
            available.fontStyle = FontStyles.Bold;
            available.alignment = TextAlignmentOptions.MidlineLeft;
            available.enableAutoSizing = true;
            TMP_Text reserved = Find<TMP_Text>(view, "AP reserved");
            Place(reserved.rectTransform, 0.55f, 0.715f, 0.935f, 0.88f);
            reserved.fontSize = 44;
            reserved.fontStyle = FontStyles.Bold;
            reserved.alignment = TextAlignmentOptions.MidlineLeft;
            reserved.enableAutoSizing = true;
            Image gem = Picture(root, "Reserved AP icon", icons.Get(HudIcon.AP), 0.065f, 0.89f, 0.12f, 0.96f);
            gem.color = LocalUiPalette.Text;
            Label(root, "AP title", "AP", 18, 0.145f, 0.89f, 0.38f, 0.96f);
            Label(root, "AP available label", "AVAILABLE", 14, 0.065f, 0.65f, 0.46f, 0.73f).color = LocalUiPalette.Ally;
            Label(root, "AP reserved label", "RESERVED", 14, 0.55f, 0.65f, 0.935f, 0.73f).color = LocalUiPalette.Reserved;
            TMP_Text maximum = Find<TMP_Text>(view, "AP maximum");
            Place(maximum.rectTransform, 0.55f, 0.89f, 0.935f, 0.96f);
            maximum.fontSize = 15;
            maximum.alignment = TextAlignmentOptions.MidlineRight;
            Place(Find<TMP_Text>(view, "AP heading").rectTransform, 0.065f, 0.525f, 0.935f, 0.58f);
            RectTransform grid = Find<RectTransform>(view, "25 AP slots");
            Place(grid, 0.065f, 0.575f, 0.935f, 0.645f);
            GridLayoutGroup gauge = grid.GetComponent<GridLayoutGroup>();
            gauge.spacing = new Vector2(1.5f, 0);
            gauge.enabled = false;
            gauge.constraintCount = Mathf.Max(1, grid.childCount);
            gauge.childAlignment = TextAnchor.MiddleLeft;
            Sprite pipSprite = ApGaugeSprite(icons.Get(HudIcon.AP));
            foreach (Image pip in grid.GetComponentsInChildren<Image>(true))
            {
                pip.sprite = pipSprite;
                pip.type = Image.Type.Simple;
                pip.preserveAspect = true;
            }
            string pipPath = GameDefinitions.AssetRoot + "Prefabs/UI/Indicators/ApPip.prefab";
            GameObject pipRoot = PrefabUtility.LoadPrefabContents(pipPath);
            pipRoot.GetComponent<Image>().sprite = pipSprite;
            pipRoot.GetComponent<Image>().type = Image.Type.Simple;
            pipRoot.GetComponent<Image>().preserveAspect = true;
            PrefabUtility.SaveAsPrefabAsset(pipRoot, pipPath);
            PrefabUtility.UnloadPrefabContents(pipRoot);
            view.RefreshPipLayout();
            RectTransform inventory = Rect(root, "Inventory slots", 0.065f, 0.19f, 0.935f, 0.505f);
            GridLayoutGroup layout = inventory.GetComponent<GridLayoutGroup>();
            if (layout == null)
            {
                layout = inventory.gameObject.AddComponent<GridLayoutGroup>();
            }
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = new Vector2(10, 8);
            Button material = null;
            Image materialIcon = null;
            for (int i = 0; i < 8; i++)
            {
                RectTransform slot = Box(inventory, "Inventory slot " + (i + 1), Panel, 0, 0, 1, 1);
                if (i == 0)
                {
                    material = slot.GetComponent<Button>();
                    if (material == null)
                    {
                        material = slot.gameObject.AddComponent<Button>();
                    }
                    material.targetGraphic = slot.GetComponent<Image>();
                    materialIcon = Picture(slot, "Material icon", icons.Get(HudIcon.Material), 0.15f, 0.15f, 0.85f, 0.85f);
                    TMP_Text quantity = Find<TMP_Text>(view, "Inventory");
                    quantity.transform.SetParent(slot, false);
                    Place(quantity.rectTransform, 0.55f, 0.02f, 0.96f, 0.39f);
                    quantity.fontSize = 19;
                    quantity.alignment = TextAlignmentOptions.BottomRight;
                }
            }
            LocalPlaytestBuilder.Wire(view, ("materialIcon", materialIcon), ("materialButton", material), ("inventoryGrid", layout));
        }

        public static void CraftPopup(LocalBattleHud hud, Transform safe)
        {
            LocalEquipmentView view = hud.GetComponentInChildren<LocalEquipmentView>(true);
            RectTransform popup = Box(safe, "Craft equipment popup", Panel, 0.5f, 0.5f, 0.5f, 0.5f);
            popup.pivot = new Vector2(1, 1);
            popup.sizeDelta = new Vector2(420, 360);
            RectTransform body = Box(popup, "Craft popup body", Panel, 0, 0, 1, 1);
            view.transform.SetParent(body, false);
            Place((RectTransform)view.transform, 0.035f, 0.14f, 0.965f, 0.97f);
            TMP_Text information = Find<TMP_Text>(view, "Craft information");
            Place(information.rectTransform, 0, 0.80f, 1, 1);
            information.fontSize = 18;
            information.alignment = TextAlignmentOptions.TopLeft;
            for (int i = 0; i < 3; i++)
            {
                Button choice = Find<Button>(view, "Craft " + i);
                float top = 0.76f - i * 0.245f;
                Place((RectTransform)choice.transform, 0, top - 0.225f, 1, top);
                choice.GetComponentInChildren<TMP_Text>(true).fontSize = 16;
            }
            Button close = Button(body, "Close crafting", 0.37f, 0.035f, 0.63f, 0.14f);
            Label(close.transform, "Close crafting label", "CLOSE", 17, 0, 0, 1, 1).alignment = TextAlignmentOptions.Center;
            LocalPlaytestBuilder.Wire(view, ("popup", popup.gameObject), ("closeButton", close),
                ("popupAnchor", (RectTransform)Find<Button>(hud, "Action Equipment").transform));
            popup.gameObject.SetActive(false);
            Find<Transform>(hud, "Replace equipment").SetAsLastSibling();
        }

        internal static void ResizeWorldOrders(LocalBattleHud hud)
        {
            LocalOrderMarkersView view = hud.GetComponentInChildren<LocalOrderMarkersView>(true);

            foreach (Transform child in view.transform)
            {
                if (!child.name.StartsWith("World order ", StringComparison.Ordinal))
                {
                    continue;
                }
                ((RectTransform)child).sizeDelta = new Vector2(64, 20);
                child.GetComponentInChildren<TMP_Text>(true).fontSize = 11;
            }
        }

        private static void OrderMarkers(LocalBattleHud hud, Transform safe, LocalHudIcons icons)
        {
            RectTransform root = Rect(safe, "World reserved commands", 0, 0, 1, 1);
            root.SetAsFirstSibling();
            RectTransform[] markers = new RectTransform[GameDefinitions.CharactersPerTeam];
            Image[] pictures = new Image[markers.Length];
            TMP_Text[] costs = new TMP_Text[markers.Length];
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i] = Box(root, "World order " + (i + 1), Panel, 0.5f, 0.5f, 0.5f, 0.5f);
                markers[i].sizeDelta = new Vector2(64, 20);
                markers[i].GetComponent<Image>().raycastTarget = false;
                pictures[i] = Picture(markers[i], "World order icon", icons.Get(HudIcon.Wait), 0.32f, 0.08f, 0.68f, 0.92f);
                costs[i] = Label(markers[i], "World order cost", "", 11, 0.42f, 0.02f, 0.98f, 0.98f);
                costs[i].alignment = TextAlignmentOptions.Center;
                markers[i].gameObject.SetActive(false);
            }
            LocalOrderMarkersView view = root.GetComponent<LocalOrderMarkersView>();
            if (view == null)
            {
                view = root.gameObject.AddComponent<LocalOrderMarkersView>();
            }
            LocalPlaytestBuilder.Wire(view, ("icons", icons), ("markers", markers), ("pictures", pictures), ("costs", costs));
            RectTransform targetRoot = Rect(root, "Reserved targets", 0, 0, 1, 1);
            RectTransform[] targets = new RectTransform[GameDefinitions.CharactersPerTeam * 2];
            Image[] targetPictures = new Image[targets.Length];
            TMP_Text[] targetNumbers = new TMP_Text[targets.Length];
            Image[] targetFrames = new Image[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = Box(targetRoot, "Order target " + (i + 1), LocalUiPalette.Frame, 0.5f, 0.5f, 0.5f, 0.5f);
                targets[i].sizeDelta = new Vector2(58, 24);
                targetFrames[i] = targets[i].GetComponent<Image>();
                targetFrames[i].raycastTarget = false;
                RectTransform inner = Box(targets[i], "Target surface", LocalUiPalette.Panel, 0, 0, 1, 1);
                inner.GetComponent<Image>().raycastTarget = false;
                inner.GetComponent<Outline>().enabled = false;
                targetFrames[i].GetComponent<Outline>().enabled = false;
                inner.offsetMin = new Vector2(2, 2);
                inner.offsetMax = new Vector2(-2, -2);
                inner.SetAsFirstSibling();
                targetNumbers[i] = Label(targets[i], "Target number", "", 13, 0.08f, 0.08f, 0.53f, 0.92f);
                targetPictures[i] = Picture(targets[i], "Target action", icons.Get(HudIcon.Attack), 0.56f, 0.12f, 0.91f, 0.88f);
                targets[i].gameObject.SetActive(false);
            }
            LocalPlaytestBuilder.Wire(view, ("targets", targets), ("targetPictures", targetPictures),
                ("targetNumbers", targetNumbers), ("targetFrames", targetFrames));
            LocalPlaytestBuilder.Wire(hud, ("orderMarkers", view));
        }

        private static Sprite ApGaugeSprite(Sprite source)
        {
            Texture2D image = new Texture2D(2, 2);
            ImageConversion.LoadImage(image, File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));
            Color32[] pixels = image.GetPixels32();
            int left = image.width;
            int bottom = image.height;
            int right = 0;
            int top = 0;
            for (int y = 0; y < image.height; y++)
            {
                for (int x = 0; x < image.width; x++)
                {
                    if (pixels[y * image.width + x].a > 0)
                    {
                        left = Mathf.Min(left, x);
                        bottom = Mathf.Min(bottom, y);
                        right = Mathf.Max(right, x + 1);
                        top = Mathf.Max(top, y + 1);
                    }
                }
            }
            Rect bounds = UnityEngine.Rect.MinMaxRect(Mathf.Max(0, left - 2), Mathf.Max(0, bottom - 2),
                Mathf.Min(image.width, right + 2), Mathf.Min(image.height, top + 2));
            UnityEngine.Object.DestroyImmediate(image);

            string path = GameDefinitions.AssetRoot + "Art/UI/Icons/ApGauge.asset";
            Sprite saved = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (saved != null && saved.texture == source.texture && saved.rect == bounds && saved.pixelsPerUnit == source.pixelsPerUnit)
            {
                return saved;
            }
            Sprite cropped = Sprite.Create(source.texture, bounds, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            cropped.name = "AP gauge";
            if (saved == null)
            {
                AssetDatabase.CreateAsset(cropped, path);
                return cropped;
            }
            EditorUtility.CopySerialized(cropped, saved);
            UnityEngine.Object.DestroyImmediate(cropped);
            EditorUtility.SetDirty(saved);
            return saved;
        }

        internal static LocalHealthBarView HealthBar(RectTransform track, Image fill, bool segmented)
        {
            fill.sprite = null;
            fill.type = Image.Type.Simple;
            fill.raycastTarget = false;
            Image damage = Picture(track, "Phase damage fill", null, 0, 0, 1, 1);
            damage.type = Image.Type.Simple;
            damage.preserveAspect = false;
            damage.color = LocalUiPalette.Reserved;
            damage.enabled = false;
            damage.rectTransform.offsetMin = fill.rectTransform.offsetMin;
            damage.rectTransform.offsetMax = fill.rectTransform.offsetMax;
            damage.transform.SetSiblingIndex(fill.transform.GetSiblingIndex() + 1);
            RectTransform root = Rect(track, "HP ticks", 0, 0, 1, 1);
            LocalHealthBarTicks ticks = root.GetComponent<LocalHealthBarTicks>();
            if (ticks == null)
            {
                ticks = root.gameObject.AddComponent<LocalHealthBarTicks>();
                ticks.color = LocalUiPalette.Inset;
            }
            ticks.raycastTarget = false;
            ticks.enabled = segmented;
            root.offsetMin = fill.rectTransform.offsetMin;
            root.offsetMax = fill.rectTransform.offsetMax;
            root.SetAsLastSibling();
            LocalHealthBarView view = track.GetComponent<LocalHealthBarView>();
            if (view == null)
            {
                view = track.gameObject.AddComponent<LocalHealthBarView>();
            }
            LocalPlaytestBuilder.Wire(view, ("fill", fill), ("damageFill", damage), ("ticks", ticks));
            return view;
        }

        private static T Find<T>(Component root, string name) where T : Component
        {
            return root.GetComponentsInChildren<T>(true).First(component => component.name == name);
        }

        private static RectTransform Rect(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            Transform existing = parent.Find(name);
            RectTransform result = existing == null ? new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>() : (RectTransform)existing;
            result.SetParent(parent, false);
            result.gameObject.layer = LayerMask.NameToLayer("UI");
            Place(result, x0, y0, x1, y1);
            return result;
        }

        private static void Place(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image Surface(RectTransform rect, Color color)
        {
            Image image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<Image>();
            }
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = color;
            Outline outline = rect.GetComponent<Outline>();
            if (outline == null)
            {
                outline = rect.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = Edge;
            outline.effectDistance = new Vector2(1, -1);
            return image;
        }

        private static RectTransform Box(Transform parent, string name, Color color, float x0, float y0, float x1, float y1)
        {
            RectTransform result = Rect(parent, name, x0, y0, x1, y1);
            Surface(result, color);
            return result;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            RectTransform result = Rect(parent, name, x0, y0, x1, y1);
            Image image = result.GetComponent<Image>();
            if (image == null)
            {
                image = result.gameObject.AddComponent<Image>();
            }
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, string text, int size, float x0, float y0, float x1, float y1)
        {
            RectTransform result = Rect(parent, name, x0, y0, x1, y1);
            TextMeshProUGUI label = result.GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = result.gameObject.AddComponent<TextMeshProUGUI>();
            }
            label.font = parent.GetComponentInParent<LocalBattleHud>().GetComponentsInChildren<TMP_Text>(true).First().font;
            label.text = text;
            label.fontSize = size;
            label.color = Color.white;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        private static Button Button(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            RectTransform result = Box(parent, name, Panel, x0, y0, x1, y1);
            Button button = result.GetComponent<Button>();
            if (button == null)
            {
                button = result.gameObject.AddComponent<Button>();
            }
            button.targetGraphic = result.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }
    }
}
