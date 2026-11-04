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

                fieldHandlers[i] = () => session.SetField(index / 3, index % 3);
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
                int field = i % 3;

                fieldButtons[i].interactable = !LocalSceneFlow.IsLoading &&
                    field < session.Configuration.Fields.Length &&
                    (!session.IsBotMatch || i / 3 == 0);

                fieldLabels[i].text = (session.Setup.Fields[i / 3] == field ? "> " : "") + (field < session.Configuration.Fields.Length
                    ? session.Configuration.Fields[field].DisplayName.ToUpperInvariant()
                    : "EMPTY");
            }

            for (int i = 0; i < deckButtons.Length; i++)
            {
                int type = session.Setup.EquipmentDecks[i / GameDefinitions.EquipmentDeckSlots][i % GameDefinitions.EquipmentDeckSlots];
                deckButtons[i].interactable = !LocalSceneFlow.IsLoading && (!session.IsBotMatch || i / GameDefinitions.EquipmentDeckSlots == 0);

                deckLabels[i].text = $"{i % GameDefinitions.EquipmentDeckSlots + 1}\n" + (type < 0 ? "EMPTY" : rules.Equipment[type].Name.ToUpperInvariant());
            }

            string roster = "STARTER ROSTER / FIVE DISTINCT CHARACTERS\n" + string.Join(" / ", rules.Characters.Select(c => $"{c.Name.ToUpperInvariant()} {c.Health}HP"));

            foreach (TMP_Text text in rosterTexts)
            {
                text.text = roster;
            }

            startButton.interactable = !LocalSceneFlow.IsLoading;
            autoDeployButton.interactable = !LocalSceneFlow.IsLoading;
            modeButton.interactable = !LocalSceneFlow.IsLoading;
            messageText.text = session.Message ?? "Choose a field and equipment deck, then start a local match.";
            modeLabel.text = session.IsBotMatch ? "HUMAN VS BOT" : "LOCAL TWO PLAYER";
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
