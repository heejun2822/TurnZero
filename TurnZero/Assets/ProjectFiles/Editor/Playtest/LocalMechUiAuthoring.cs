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
    // Applies one restrained mech console skin to the existing, wired UI objects.
    public static class LocalMechUiAuthoring
    {
        private const string PanelLayers = "Frames/FourCornerCutLayers";
        private const string CardLayers = "Frames/BottomRightCutLayers";
        private const string ButtonLayers = "Frames/DiagonalCutLayers";

        [MenuItem("TurnZero/Local Playtest/Apply mech UI skin")]
        public static void UpgradePrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before styling UI prefabs.");
            }

            LocalMechUiSprites.Ensure();
            ImportReadyLabels();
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
            LocalMechUiSprites.Ensure();
            RemoveOldTrims(hud.transform);
            Layers(Find<RectTransform>(hud, "Match header"), "Panels/TurnTimerLayers", LocalUiPalette.Panel);
            Layers(Find<RectTransform>(hud, "Command panel"), "Panels/CharacterDetailLayers", LocalUiPalette.Panel);

            RectTransform main = Find<RectTransform>(hud, "AP and inventory");
            Layers(main, PanelLayers, LocalUiPalette.Panel);

            foreach (Button button in hud.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<LocalRosterCard>() == null)
                {
                    StyleButton(button, button.name == "Ready" || button.name == "New local match");
                }
            }

            foreach (LocalRosterCard card in hud.GetComponentsInChildren<LocalRosterCard>(true))
            {
                Image badge = Find<Image>(card, "Reserved action badge");
                badge.color = LocalUiPalette.Raised;
                DisableOutline(badge);
            }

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
                Layers(panel, PanelLayers, LocalUiPalette.Panel);
            }

            TMP_Text brand = Find<TMP_Text>(hud, "Brand");
            Font(brand, 19, FontStyles.Bold);
            brand.color = LocalUiPalette.Muted;
            TMP_Text available = Find<TMP_Text>(hud, "AP available");
            available.color = LocalUiPalette.Ally;
            Find<TMP_Text>(hud, "AP reserved").color = LocalUiPalette.Reserved;
            Find<TMP_Text>(hud, "AP maximum").color = LocalUiPalette.Muted;
            Find<TMP_Text>(hud, "Perspective").color = LocalUiPalette.Muted;
            Find<TMP_Text>(hud, "Turn number").color = LocalUiPalette.Ally;
            Find<TMP_Text>(hud, "Phase").color = LocalUiPalette.Text;
            Find<TMP_Text>(hud, "Timer").color = LocalUiPalette.Text;
            ConsoleBattle(hud);
        }

        private static void ImportReadyLabels()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            string[] lines = File.ReadAllLines(GameDefinitions.AssetRoot + "Localization/CSV/UI.csv");
            string csv = string.Join("\n", lines.Where((line, index) => index == 0 ||
                line.StartsWith("\"ui.ready\",", StringComparison.Ordinal) ||
                line.StartsWith("\"ui.unready\",", StringComparison.Ordinal)));
            using (StringReader reader = new StringReader(csv))
            {
                Csv.ImportInto(reader, collection, false, null, false);
            }

            foreach (StringTable table in collection.StringTables)
            {
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }
        }

        private static void ConsoleBattle(LocalBattleHud hud)
        {
            ConsoleHeader(hud);
            ConsoleRoster(hud);
            Color dividerColor = LocalUiPalette.Edge;
            dividerColor.a = 0.38f;
            LocalSelectionView selection = hud.GetComponentInChildren<LocalSelectionView>(true);
            TMP_Text selectedName = Find<TMP_Text>(selection, "Selected name");
            TopBand(selectedName.rectTransform, 96, 36, 0, 34);
            Font(selectedName, 23, FontStyles.Bold);
            selectedName.enableAutoSizing = true;
            selectedName.fontSizeMax = 23;
            selectedName.textWrappingMode = TextWrappingModes.NoWrap;
            Image portrait = Find<Image>(selection, "Selected portrait");
            Pin(portrait.rectTransform, Vector2.up, Vector2.up, new Vector2(2, -2), new Vector2(76, 76));
            portrait.preserveAspect = true;
            PortraitFrame(Find<Image>(selection, "Selected portrait frame"), portrait);
            Pin(Find<RectTransform>(selection, "Selected HP heart"), Vector2.up, Vector2.up, new Vector2(96, -40), new Vector2(20, 20));
            TMP_Text hp = Find<TMP_Text>(selection, "Selected HP");
            Font(hp, 19);
            Pin(hp.rectTransform, Vector2.up, Vector2.up, new Vector2(122, -37), new Vector2(60, 26));
            hp.alignment = TextAlignmentOptions.MidlineLeft;
            TopBand(Find<RectTransform>(selection, "Selected health track"), 186, 0, 43, 14);
            TopBand(Find<RectTransform>(selection, "Selected status"), 96, 0, 62, 18);
            Button close = Find<Button>(selection, "Clear selection");
            CornerButton(close, -5, -5);
            ((RectTransform)close.transform).sizeDelta = new Vector2(32, 32);
            Surface((RectTransform)close.transform, Color.clear);
            close.transition = Selectable.Transition.None;
            foreach (Image icon in close.GetComponentsInChildren<Image>(true))
            {
                if (icon.gameObject != close.gameObject)
                {
                    icon.color = LocalUiPalette.Text;
                    Place(icon.rectTransform, 0, 0, 1, 1);
                }
            }

            LocalActionButtonsView actions = hud.GetComponentInChildren<LocalActionButtonsView>(true);
            for (int i = 0; i < 5; i++)
            {
                Button button = Find<Button>(actions, "Action " + (BattleAction)i);
                Image buttonSurface = Picture(button.transform, "Button surface", LocalMechUiSprites.BottomRightCutSurface, 0, 0, 1, 1);
                buttonSurface.type = Image.Type.Sliced;
                buttonSurface.preserveAspect = false;
                buttonSurface.rectTransform.offsetMin = Vector2.one * 2;
                buttonSurface.rectTransform.offsetMax = -Vector2.one * 2;
                buttonSurface.color = LocalUiPalette.Raised;
                buttonSurface.transform.SetAsFirstSibling();
                TMP_Text label = button.GetComponentsInChildren<TMP_Text>(true)
                    .First(text => text.name != "Hotkey" && text.name != "Action cost");
                Place(label.rectTransform, 0.025f, 0.28f, 0.975f, 0.49f);
                Font(label, 17, FontStyles.Bold);
                label.enableAutoSizing = true;
                Place(Find<RectTransform>(button, "Action icon"), 0.28f, 0.49f, 0.76f, 0.82f);
                TMP_Text hotkey = Find<TMP_Text>(button, "Hotkey");
                Image key = Picture(button.transform, "Keycap", null, 0.075f, 0.75f, 0.32f, 0.94f);
                key.color = Color.clear;
                key.transform.SetSiblingIndex(1);
                foreach (RectTransform keyRect in new[] { key.rectTransform, hotkey.rectTransform })
                {
                    Place(keyRect, 0, 1, 0, 1);
                    keyRect.pivot = new Vector2(0, 1);
                    keyRect.sizeDelta = new Vector2(22, 22);
                    keyRect.anchoredPosition = new Vector2(7, -5);
                }
                hotkey.transform.SetAsLastSibling();
                Font(hotkey, 16, FontStyles.Bold);
                hotkey.alignment = TextAlignmentOptions.Center;
                Transform band = button.transform.Find("Cost band");
                if (band != null)
                {
                    UnityEngine.Object.DestroyImmediate(band.gameObject);
                }
                TMP_Text cost = Find<TMP_Text>(button, "Action cost");
                Font(cost, 17, FontStyles.Bold);
                cost.transform.SetAsLastSibling();
                Transform rail = button.transform.Find("State rail");
                if (rail != null)
                {
                    UnityEngine.Object.DestroyImmediate(rail.gameObject);
                }
            }

            LocalActionDetailsView details = hud.GetComponentInChildren<LocalActionDetailsView>(true);
            RectTransform detailRoot = (RectTransform)details.transform;
            Image titleBand = Picture(detailRoot, "Action title background", null, 0, 0, 1, 1);
            titleBand.color = new Color(0.095f, 0.18f, 0.22f);
            TopBand(titleBand.rectTransform, 0, 0, 0, 38);
            titleBand.transform.SetAsFirstSibling();
            RectTransform actionIcon = Find<RectTransform>(details, "Detail action icon");
            Pin(actionIcon, Vector2.up, Vector2.up, new Vector2(10, -6), new Vector2(26, 26));
            TMP_Text actionTitle = Find<TMP_Text>(details, "Action title");
            TopBand(actionTitle.rectTransform, 46, 10, 0, 38);
            actionTitle.alignment = TextAlignmentOptions.MidlineLeft;
            Font(actionTitle, 21, FontStyles.Bold);
            actionTitle.enableAutoSizing = true;
            actionTitle.fontSizeMax = 21;
            actionTitle.textWrappingMode = TextWrappingModes.NoWrap;
            string[] stats = { "Stat AP", "Stat Phase", "Stat Cooldown" };
            for (int i = 0; i < stats.Length; i++)
            {
                RectTransform stat = Find<RectTransform>(details, stats[i]);
                Surface(stat, Color.clear);
                Place(stat, i / 3f, 1, (i + 1) / 3f, 1);
                stat.offsetMin = new Vector2(0, -76);
                stat.offsetMax = new Vector2(0, -42);
                TMP_Text value = Find<TMP_Text>(stat, "Stat value");
                Font(value, 19, FontStyles.Bold);
                Place(value.rectTransform, 0.48f, 0, 0.96f, 1);
                value.alignment = TextAlignmentOptions.MidlineLeft;
                Image icon = Find<Image>(stat, "Stat icon");
                Place(icon.rectTransform, 0.17f, 0.12f, 0.40f, 0.88f);
                icon.color = LocalUiPalette.Text;
            }

            Rule(detailRoot, "Stats divider", 0, 1, 1, dividerColor);
            TopBand(Find<RectTransform>(details, "Stats divider"), 0, 0, 79, 1);
            RectTransform scroll = Find<RectTransform>(details, "Description scroll");
            Place(scroll, 0, 0, 1, 1);
            scroll.offsetMax = new Vector2(0, -89);
            scroll.offsetMin = new Vector2(0, 21);
            TMP_Text body = Find<TMP_Text>(details, "Action information");
            Font(body, 18);
            body.enableAutoSizing = false;
            body.lineSpacing = 3;
            body.paragraphSpacing = 7;
            TMP_Text availability = Find<TMP_Text>(details, "Action availability");
            availability.color = LocalUiPalette.Reserved;
            Place(availability.rectTransform, 0, 0, 1, 0);
            availability.rectTransform.offsetMax = new Vector2(0, 19);

            LocalApPanel ap = hud.GetComponentInChildren<LocalApPanel>(true);
            Place(Find<RectTransform>(ap, "Reserved AP icon"), 0.04f, 0.875f, 0.09f, 0.955f);
            Place(Find<RectTransform>(ap, "AP title"), 0.108f, 0.875f, 0.30f, 0.955f);
            Place(Find<RectTransform>(ap, "AP maximum"), 0.64f, 0.875f, 0.96f, 0.955f);
            Place(Find<RectTransform>(ap, "AP heading"), 0.30f, 0.875f, 0.64f, 0.955f);
            ApCounter(ap, "AP available", 0.04f, LocalUiPalette.Ally);
            ApCounter(ap, "AP reserved", 0.54f, LocalUiPalette.Reserved);
            Place(Find<RectTransform>(ap, "25 AP slots"), 0.045f, 0.62f, 0.955f, 0.70f);
            RectTransform inventory = Find<RectTransform>(ap, "Inventory slots");
            Place(inventory, 0.13f, 0, 0.87f, 0.54f);
            inventory.offsetMin = new Vector2(0, 74);
            GridLayoutGroup inventoryGrid = inventory.GetComponent<GridLayoutGroup>();
            inventoryGrid.enabled = true;
            inventoryGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            inventoryGrid.constraintCount = 4;
            inventoryGrid.childAlignment = TextAnchor.MiddleCenter;
            inventoryGrid.spacing = new Vector2(12, 10);
            for (int i = 0; i < 8; i++)
            {
                RectTransform slot = Find<RectTransform>(inventory, "Inventory slot " + (i + 1));
                slot.gameObject.SetActive(true);
                Layers(slot, ButtonLayers, LocalUiPalette.SlotSurface);
                if (i == 0)
                {
                    Place(Find<RectTransform>(slot, "Material icon"), 0.18f, 0.20f, 0.82f, 0.84f);
                    TMP_Text quantity = Find<TMP_Text>(slot, "Inventory");
                    Place(quantity.rectTransform, 0.52f, 0.04f, 0.93f, 0.43f);
                    Font(quantity, 18, FontStyles.Bold);
                    quantity.alignment = TextAlignmentOptions.BottomRight;
                }
            }

            Rule((RectTransform)ap.transform, "Resource divider", 0.045f, 0.58f, 0.955f, dividerColor);
            Button ready = Find<Button>(hud, "Ready");
            TMP_Text readyLabel = ready.GetComponentInChildren<TMP_Text>(true);
            Place(readyLabel.rectTransform, 0.08f, 0.08f, 0.70f, 0.92f);
            Font(readyLabel, 24, FontStyles.Bold);
            Image keycap = Picture(ready.transform, "Enter keycap", null, 0.73f, 0.18f, 0.95f, 0.82f);
            keycap.color = Color.clear;
            TMP_Text enter = Label(keycap.transform, "Enter key label", readyLabel.font, 14, 0, 0, 1, 1);
            enter.text = "ENTER";
            enter.alignment = TextAlignmentOptions.Center;
            RectTransform readyLayers = Layers((RectTransform)ready.transform, "Buttons/ReadyButtonLayers", LocalUiPalette.Command);
            LocalPlaytestBuilder.Wire(hud.GetComponentInChildren<LocalReadyButtonView>(true),
                ("stateHatches", readyLayers.Find("Decoration").GetComponent<Image>()));
            RectTransform controls = Find<RectTransform>(hud, "Controls");
            LocalHudLayout layout = hud.GetComponentInChildren<LocalHudLayout>(true);
            LocalPlaytestBuilder.Wire(layout, ("controls", controls), ("combatLog", Find<RectTransform>(hud, "Combat log")));
            layout.RefreshLayout();
        }

        private static void ApCounter(LocalApPanel ap, string name, float left, Color color)
        {
            TMP_Text amount = Find<TMP_Text>(ap, name);
            Place(amount.rectTransform, left, 0.715f, left + 0.15f, 0.865f);
            Font(amount, 40, FontStyles.Bold);
            amount.fontSizeMax = 40;
            amount.color = color;
            amount.alignment = TextAlignmentOptions.MidlineRight;
            TMP_Text label = Find<TMP_Text>(ap, name + " label");
            Place(label.rectTransform, left + 0.175f, 0.715f, left + 0.42f, 0.865f);
            Font(label, 16, FontStyles.Bold);
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMax = 16;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static RectTransform Layers(RectTransform root, string template, Color background, Color? border = null)
        {
            // Keep the original input rectangle. Only the nested prefab draws the visible layers.
            Surface(root, Color.clear);
            RectTransform layers = (RectTransform)root.Find(Path.GetFileName(template));
            if (layers == null)
            {
                string path = GameDefinitions.AssetRoot + "Prefabs/UI/" + template + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene);
                layers = (RectTransform)instance.transform;
                layers.SetParent(root, false);
            }

            Image frame = layers.Find("Frame").GetComponent<Image>();
            Image surface = layers.Find("Surface").GetComponent<Image>();
            layers.anchorMin = Vector2.zero;
            layers.anchorMax = Vector2.one;
            layers.offsetMin = -frame.rectTransform.offsetMin;
            layers.offsetMax = -frame.rectTransform.offsetMax;
            layers.SetAsFirstSibling();
            surface.color = background;
            if (border.HasValue)
            {
                frame.color = border.Value;
            }

            if (root.TryGetComponent(out Button button))
            {
                button.targetGraphic = surface;
            }

            return layers;
        }

        private static void ConsoleHeader(LocalBattleHud hud)
        {
            RectTransform header = Find<RectTransform>(hud, "Match header");
            RectTransform counter = Find<RectTransform>(hud, "Turn counter frame");
            Surface(counter, Color.clear);
            Place(counter, 0.025f, 0.17f, 0.18f, 0.89f);
            TMP_Text turn = Find<TMP_Text>(hud, "Turn number");
            Font(turn, 38, FontStyles.Bold);
            turn.color = LocalUiPalette.Ally;
            TMP_Text phase = Find<TMP_Text>(hud, "Phase");
            Place(phase.rectTransform, 0.23f, 0.43f, 0.64f, 0.92f);
            Font(phase, 23, FontStyles.Bold);
            TMP_Text perspective = Find<TMP_Text>(hud, "Perspective");
            Place(perspective.rectTransform, 0.23f, 0.07f, 0.64f, 0.40f);
            Font(perspective, 14);
            perspective.color = LocalUiPalette.Muted;
            TMP_Text timer = Find<TMP_Text>(hud, "Timer");
            Place(timer.rectTransform, 0.66f, 0.17f, 0.96f, 0.89f);
            Font(timer, 34, FontStyles.Bold);
            timer.enableAutoSizing = true;
            timer.fontSizeMax = 34;
            timer.textWrappingMode = TextWrappingModes.NoWrap;
            Image separator = Picture(header, "Turn separator", null, 0.208f, 0.23f, 0.210f, 0.77f);
            separator.color = LocalUiPalette.Edge;
        }

        private static void ConsoleRoster(LocalBattleHud hud)
        {
            foreach (string name in new[] { "Your roster", "Enemy intel" })
            {
                RectTransform group = Find<RectTransform>(hud, name);
                Surface(group, Color.clear);
                group.GetComponent<Image>().raycastTarget = false;
            }

            foreach (LocalRosterCard card in hud.GetComponentsInChildren<LocalRosterCard>(true))
            {
                bool enemy = card.name.StartsWith("Enemy", StringComparison.Ordinal);
                Surface((RectTransform)card.transform, LocalUiPalette.Panel);
                card.GetComponent<Image>().sprite = LocalMechUiSprites.BottomRightCutSurface;

                Image portraitPanel = Picture(card.transform, "Roster portrait surface", LocalMechUiSprites.BottomRightCutSurface, 0, 0, 1, 1);
                TopBand(portraitPanel.rectTransform, 4, 4, 4, 64);
                portraitPanel.type = Image.Type.Sliced;
                portraitPanel.preserveAspect = false;
                portraitPanel.color = Color.Lerp(LocalUiPalette.Panel, enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally, 0.12f);
                portraitPanel.transform.SetAsFirstSibling();
                Image portrait = Find<Image>(card, "Portrait");
                TopBand(portrait.rectTransform, 4, 4, 4, 64);
                portrait.preserveAspect = true;
                LocalPlaytestBuilder.Wire(card, ("portraitPanel", portraitPanel));

                TMP_Text number = Find<TMP_Text>(card, "Character name");
                Pin(number.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -5), new Vector2(18, 18));
                Font(number, 15, FontStyles.Bold);
                number.transform.SetAsLastSibling();
                TMP_Text health = Find<TMP_Text>(card, "Health");
                TopBand(health.rectTransform, 21, 4, 68, 20);
                Font(health, 14, FontStyles.Bold);
                health.alignment = TextAlignmentOptions.MidlineLeft;
                health.enableAutoSizing = false;
                Image heart = Find<Image>(card, "HP heart");
                Pin(heart.rectTransform, Vector2.up, Vector2.up, new Vector2(5, -71), new Vector2(14, 14));
                heart.color = enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally;
                TopBand(Find<RectTransform>(card, "Health track"), 6, 6, 89, 5);

                RectTransform badge = Find<RectTransform>(card, "Observation age");
                Surface(badge, new Color(0.19f, 0.22f, 0.24f));
                badge.GetComponent<Image>().sprite = LocalMechUiSprites.RoundBadge;
                Pin(badge, Vector2.one, Vector2.one, new Vector2(-5, -5), new Vector2(26, 16));
                TMP_Text status = Find<TMP_Text>(card, "Status");
                Font(status, 11);
                status.color = LocalUiPalette.Text;
                badge.SetAsLastSibling();

                RectTransform order = Find<RectTransform>(card, "Reserved action badge");
                Surface(order, Color.clear);
                TopBand(order, 5, 5, 96, 26);
                Image orderIcon = Find<Image>(card, "Order icon");
                Place(orderIcon.rectTransform, 0.28f, 0, 0.72f, 1);
                orderIcon.preserveAspect = true;
                TMP_Text cost = Find<TMP_Text>(card, "Order");
                Place(cost.rectTransform, 0.43f, 0, 1, 1);
                Font(cost, 13, FontStyles.Bold);
                cost.enableAutoSizing = true;
                cost.fontSizeMin = 11;
                cost.fontSizeMax = 13;
                cost.textWrappingMode = TextWrappingModes.NoWrap;

                Image outline = Find<Image>(card, "Team accent");
                Frame(outline);
                outline.raycastTarget = false;
                Place(outline.rectTransform, 0, 0, 1, 1);
                outline.transform.SetAsLastSibling();
            }

            foreach (LocalBaseStatusView home in hud.GetComponentsInChildren<LocalBaseStatusView>(true))
            {
                bool enemy = home.name.StartsWith("Enemy", StringComparison.Ordinal);
                RectTransform rect = (RectTransform)home.transform;
                Layers(rect, CardLayers, LocalUiPalette.Panel, enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally);
                Place(rect, 0, 0, 0, 1);
                rect.offsetMax = new Vector2(106, 0);
                TopBand(Find<RectTransform>(home, "Base icon"), 12, 12, 6, enemy ? 60 : 82);
                Image heart = Find<Image>(home, "Base HP heart");
                heart.color = enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally;
                Pin(heart.rectTransform, Vector2.zero, Vector2.zero, new Vector2(10, 15), new Vector2(14, 14));
                TMP_Text health = Find<TMP_Text>(home, "Base HP");
                Place(health.rectTransform, 0, 0, 1, 0);
                health.rectTransform.offsetMin = new Vector2(27, 12);
                health.rectTransform.offsetMax = new Vector2(-8, 32);
                Font(health, 15, FontStyles.Bold);
                RectTransform track = Find<RectTransform>(home, "Base health track");
                Place(track, 0, 0, 1, 0);
                track.offsetMin = new Vector2(9, 6);
                track.offsetMax = new Vector2(-9, 11);
            }
        }

        public static void ApplyLobby(GameObject root)
        {
            LocalMechUiSprites.Ensure();
            RemoveOldTrims(root.transform);
            LocalBattleSetupView view = root.GetComponentInChildren<LocalBattleSetupView>(true);
            BattleConfiguration configuration = new SerializedObject(root.GetComponent<LocalLobbySession>())
                .FindProperty("configuration").objectReferenceValue as BattleConfiguration;
            RectTransform body = Find<RectTransform>(root.transform, "Match setup body");
            Place(body, 0.035f, 0.055f, 0.965f, 0.94f);
            Surface(Find<RectTransform>(root.transform, "Match setup"), new Color(0.025f, 0.043f, 0.065f));
            Layers(body, PanelLayers, LocalUiPalette.Panel);
            Find<Transform>(root.transform, "Modal accent").gameObject.SetActive(false);
            Find<Transform>(root.transform, "Setup eyebrow").gameObject.SetActive(false);

            TMP_Text title = Find<TMP_Text>(root.transform, "Setup title");
            Place(title.rectTransform, 0.035f, 0.875f, 0.78f, 0.967f);
            Font(title, 42, FontStyles.Bold);
            title.characterSpacing = 1.8f;
            TMP_Text copy = Find<TMP_Text>(root.transform, "Setup copy");
            Place(copy.rectTransform, 0.036f, 0.815f, 0.96f, 0.87f);
            Font(copy, 18);
            copy.color = LocalUiPalette.Muted;
            Rule(body, "Header divider", 0.035f, 0.802f, 0.965f, LocalUiPalette.Edge);
            TMP_Text fieldHeading = Find<TMP_Text>(root.transform, "Battlefield label");
            Place(fieldHeading.rectTransform, 0.33f, 0.755f, 0.965f, 0.795f);
            Font(fieldHeading, 17, FontStyles.Bold);
            fieldHeading.color = LocalUiPalette.Muted;

            Image[] fieldFrames = new Image[configuration.Fields.Length];
            for (int i = 0; i < configuration.Fields.Length; i++)
            {
                Button button = Find<Button>(root.transform, "Battlefield " + (i + 1));
                int columns = Mathf.Min(5, configuration.Fields.Length);
                int rows = Mathf.CeilToInt((float)configuration.Fields.Length / columns);
                float width = 0.645f / columns;
                float height = 0.278f / rows;
                float left = 0.33f + i % columns * width;
                float top = 0.748f - i / columns * height;
                Place((RectTransform)button.transform, left, top - height + 0.012f, left + width - 0.012f, top);
                StyleButton(button, false);
                fieldFrames[i] = button.transform.Find("DiagonalCutLayers/Frame").GetComponent<Image>();
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                Place(label.rectTransform, 0.045f, 0.035f, 0.955f, 0.30f);
                Font(label, 17, FontStyles.Bold);
                Image preview = Picture(button.transform, "Field preview", MapPreview(configuration, i), 0.06f, 0.33f, 0.94f, 0.95f);
                preview.color = Color.white;
                preview.transform.SetSiblingIndex(1);
            }

            TMP_FontAsset font = copy.font;
            TMP_SpriteAsset inlineIcons = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(GameDefinitions.AssetRoot + "Data/LocalInlineIcons.asset");
            TMP_Text[] characters = new TMP_Text[GameDefinitions.CharactersPerTeam];
            for (int i = 0; i < characters.Length; i++)
            {
                float top = 0.775f - i * 0.105f;
                RectTransform row = Rect(body, "Lobby unit " + (i + 1), 0.035f, top - 0.093f, 0.297f, top);
                Layers(row, CardLayers, LocalUiPalette.Inset);
                Picture(row, "Unit portrait", configuration.Characters[i].Portrait, 0.025f, 0.08f, 0.23f, 0.92f);
                characters[i] = Label(row, "Unit summary", font, 20, 0.27f, 0.10f, 0.97f, 0.9f);
                characters[i].enableAutoSizing = false;
                characters[i].spriteAsset = inlineIcons;
            }

            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                RectTransform team = Find<RectTransform>(root.transform, "Player " + (owner + 1) + " setup");
                Place(team, 0.33f + owner * 0.325f, 0.23f, 0.64f + owner * 0.325f, 0.445f);
                Layers(team, PanelLayers, LocalUiPalette.Inset);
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
            Place(message.rectTransform, 0.33f, 0.16f, 0.965f, 0.215f);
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
            start.GetComponentInChildren<TMP_Text>().color = LocalUiPalette.Focus;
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
            bool action = button.name.StartsWith("Action ", StringComparison.Ordinal);
            if (!action && button.name != "Ready" && button.name != "Clear selection" &&
                !button.name.StartsWith("Inventory slot ", StringComparison.Ordinal))
            {
                Color background = button.name == "Controls" ? LocalUiPalette.SlotSurface : LocalUiPalette.Raised;
                Layers((RectTransform)button.transform, ButtonLayers, primary ? LocalUiPalette.Command : background,
                    primary ? LocalUiPalette.Ally : LocalUiPalette.ConsoleFrame);
            }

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
                text.color = primary ? LocalUiPalette.Focus : LocalUiPalette.Text;
                if (primary)
                {
                    text.fontStyle = FontStyles.Bold;
                }
            }
        }

        private static void Surface(RectTransform root, Color color)
        {
            Image image = root.GetComponent<Image>();
            if (image == null)
            {
                image = root.gameObject.AddComponent<Image>();
            }

            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.useSpriteMesh = false;
            image.pixelsPerUnitMultiplier = 1;
            image.fillCenter = true;
            image.color = color;
            DisableOutline(image);
        }

        private static void Frame(Image image)
        {
            image.sprite = LocalMechUiSprites.BottomRightCutFrame;
            image.fillCenter = false;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1;
            DisableOutline(image);
        }

        private static void PortraitFrame(Image image, Image portrait)
        {
            Frame(image);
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

        private static void RemoveOldTrims(Transform root)
        {
            foreach (Transform old in root.GetComponentsInChildren<Transform>(true)
                .Where(child => child.name == "Tech accent" || child.name == "Exterior trim" ||
                    child.name == "Timer corner trim" || child.name == "Panel crest" ||
                    child.name == "Upper hatch" || child.name == "Lower hatch" || child.name == "Corner hatches" ||
                    child.name == "Command LED" || child.name == "Tech frame" || child.name == "Roster portrait frame").ToArray())
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
        }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void TopBand(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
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
            image.preserveAspect = sprite != null;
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
            if ((style & FontStyles.Bold) != 0)
            {
                label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(GameDefinitions.AssetRoot + "Art/Fonts/Pretendard-Bold SDF.asset");
                style &= ~FontStyles.Bold;
            }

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
