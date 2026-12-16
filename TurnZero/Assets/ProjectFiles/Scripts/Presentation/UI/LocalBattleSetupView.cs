using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalBattleSetupView : MonoBehaviour
    {
        [SerializeField]
        private Button[] fieldButtons;
        [SerializeField]
        private TMP_Text[] fieldLabels;
        [SerializeField]
        private Button[] deckButtons;
        [SerializeField]
        private TMP_Text[] deckLabels;
        [SerializeField]
        private Button startButton;
        [SerializeField]
        private Button autoDeployButton;
        [SerializeField]
        private Button modeButton;
        [SerializeField]
        private TMP_Text modeLabel;
        [SerializeField]
        private TMP_Text[] rosterTexts;
        [SerializeField]
        private Image[] fieldFrames = new Image[0];
        [SerializeField]
        private TMP_Text[] characterLabels = new TMP_Text[0];
        private UnityAction[] fieldHandlers;
        private UnityAction[] deckHandlers;

        [SerializeField]
        private TMP_Text messageText;

        private LocalLobbySession session;

        public void Bind(LocalLobbySession value)
        {
            Unbind();
            session = value;
            session.Changed += Render;
            startButton.onClick.AddListener(session.StartMatch);
            autoDeployButton.onClick.AddListener(session.QuickStart);
            modeButton.onClick.AddListener(ToggleMode);
            fieldHandlers = new UnityAction[fieldButtons.Length];
            deckHandlers = new UnityAction[deckButtons.Length];

            for (int i = 0; i < fieldButtons.Length; i++)
            {
                int index = i;

                fieldHandlers[i] = () => session.SetField(index);
                fieldButtons[i].onClick.AddListener(fieldHandlers[i]);
            }

            for (int i = 0; i < deckButtons.Length; i++)
            {
                int index = i;

                deckHandlers[i] = () => session.CycleDeck(index / GameDefinitions.EquipmentDeckSlots, index % GameDefinitions.EquipmentDeckSlots);
                deckButtons[i].onClick.AddListener(deckHandlers[i]);
            }
        }

        public void Render()
        {
            GameRules rules = session.Rules;

            for (int i = 0; i < fieldButtons.Length; i++)
            {
                fieldButtons[i].interactable = !LocalSceneFlow.IsLoading &&
                    i < session.Configuration.Fields.Length;

                fieldLabels[i].text = (session.Setup.MapIndex == i ? "> " : "") + (i < session.Configuration.Fields.Length
                    ? LocalContentText.Field(session.Configuration.Fields[i])
                    : GameText.Get("ui.empty"));

                if (i < fieldFrames.Length)
                {
                    fieldFrames[i].color = session.Setup.MapIndex == i ? LocalUiPalette.Ally : LocalUiPalette.Edge;
                    fieldLabels[i].color = session.Setup.MapIndex == i ? LocalUiPalette.Target : LocalUiPalette.Text;
                }
            }

            for (int i = 0; i < deckButtons.Length; i++)
            {
                int type = session.Setup.EquipmentDecks[i / GameDefinitions.EquipmentDeckSlots][i % GameDefinitions.EquipmentDeckSlots];
                deckButtons[i].interactable = !LocalSceneFlow.IsLoading && (!session.IsBotMatch || i / GameDefinitions.EquipmentDeckSlots == 0);

                deckLabels[i].text = $"{i % GameDefinitions.EquipmentDeckSlots + 1}\n" + (type < 0 ? GameText.Get("ui.empty") : LocalContentText.Equipment(rules.Equipment[type]));
            }

            string roster = GameText.Get("ui.lobby.roster", string.Join(" / ", rules.Characters.Select(c => GameText.Get("ui.lobby.character", LocalContentText.Character(c), c.Health))));

            foreach (TMP_Text text in rosterTexts)
            {
                text.text = roster;
            }

            for (int i = 0; i < characterLabels.Length; i++)
            {
                CharacterSpec character = rules.Characters[i];
                characterLabels[i].text = $"<color=#899FAA><size=70%>{i + 1:00}</size></color>  <b>{LocalContentText.Character(character)}</b>\n" +
                    $"<size=70%><color=#899FAA><sprite index={(int)HudIcon.Health} tint=1> {character.Health} HP</color></size>";
            }

            startButton.interactable = !LocalSceneFlow.IsLoading;
            autoDeployButton.interactable = !LocalSceneFlow.IsLoading;
            modeButton.interactable = !LocalSceneFlow.IsLoading;
            messageText.text = session.Message ?? GameText.Get("ui.lobby.hint");
            modeLabel.text = GameText.Get(session.IsBotMatch ? "ui.mode.bot" : "ui.mode.local");
        }

        private void ToggleMode()
        {
            session.ToggleMode();
        }

        private void Unbind()
        {
            if (session == null)
            {
                return;
            }

            if (startButton != null)
            {
                startButton.onClick.RemoveListener(session.StartMatch);
            }

            if (autoDeployButton != null)
            {
                autoDeployButton.onClick.RemoveListener(session.QuickStart);
            }

            if (modeButton != null)
            {
                modeButton.onClick.RemoveListener(ToggleMode);
            }
            if (fieldHandlers != null)
            {
                for (int i = 0; i < fieldHandlers.Length; i++)
                {
                    if (fieldButtons[i] != null)
                    {
                        fieldButtons[i].onClick.RemoveListener(fieldHandlers[i]);
                    }
                }

                fieldHandlers = null;
            }

            if (deckHandlers != null)
            {
                for (int i = 0; i < deckHandlers.Length; i++)
                {
                    if (deckButtons[i] != null)
                    {
                        deckButtons[i].onClick.RemoveListener(deckHandlers[i]);
                    }
                }

                deckHandlers = null;
            }

            session.Changed -= Render;
            session = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
