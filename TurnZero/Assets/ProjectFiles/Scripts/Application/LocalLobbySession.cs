using System;
using System.Collections;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalLobbySession : MonoBehaviour
    {
        [SerializeField]
        private BattleConfiguration configuration;
        [SerializeField]
        private LocalBattleSetupView view;

        public event Action Changed;
        public BattleConfiguration Configuration => configuration;
        public GameRules Rules { get; private set; }
        public LocalMatchSetup Setup { get; private set; }
        public bool IsBotMatch => Setup.Mode == LocalBattleMode.HumanVsBot;
        public string Message => currentMessage?.ToString();
        private LocalMessage currentMessage;

        private void Awake()
        {
            Rules = configuration.CreateRules();
            Setup = LocalSceneFlow.GetSetup(configuration);
            view.Bind(this);
            Changed?.Invoke();
        }

        private IEnumerator Start()
        {
            while (LocalSceneFlow.IsLoading)
            {
                yield return null;
            }

            Changed?.Invoke();
        }

        public void SetField(int field)
        {
            if (LocalSceneFlow.IsLoading || field < 0 || field >= configuration.Fields.Length)
            {
                return;
            }

            Setup.MapIndex = field;
            currentMessage = null;
            Changed?.Invoke();
        }

        public void CycleDeck(int player, int slot)
        {
            if (!CanEdit(player) || slot < 0 || slot >= GameDefinitions.EquipmentDeckSlots)
            {
                return;
            }

            int[] deck = Setup.EquipmentDecks[player];
            int candidate = deck[slot];
            bool duplicate;

            do
            {
                candidate = (candidate + 2) % (Rules.Equipment.Length + 1) - 1;
                duplicate = false;

                for (int i = 0; i < deck.Length; i++)
                {
                    if (i != slot && candidate >= 0 && deck[i] == candidate)
                    {
                        duplicate = true;
                    }
                }
            }
            while (duplicate);

            deck[slot] = candidate;
            currentMessage = null;
            Changed?.Invoke();
        }

        public void ToggleMode()
        {
            if (LocalSceneFlow.IsLoading)
            {
                return;
            }

            Setup.Mode = IsBotMatch ? LocalBattleMode.TwoPlayers : LocalBattleMode.HumanVsBot;

            if (IsBotMatch)
            {
                for (int slot = 0; slot < GameDefinitions.EquipmentDeckSlots; slot++)
                {
                    Setup.EquipmentDecks[1][slot] = slot < Rules.Equipment.Length ? slot : -1;
                }
            }

            currentMessage = null;
            Changed?.Invoke();
        }

        public void StartMatch()
        {
            BeginMatch(false);
        }

        public void QuickStart()
        {
            BeginMatch(true);
        }

        private void BeginMatch(bool quickDeploy)
        {
            LocalMatchSetup selection = Setup.Copy();
            selection.QuickDeploy = quickDeploy;
            bool started = LocalSceneFlow.StartMatch(configuration, selection, out string error);
            currentMessage = started ? new LocalMessage("message.loading") : LocalErrorText.From(error);
            Changed?.Invoke();
        }

        private bool CanEdit(int player)
        {
            return !LocalSceneFlow.IsLoading && player >= 0 &&
                player < GameDefinitions.PlayerCount && (!IsBotMatch || player == 0);
        }
    }
}
