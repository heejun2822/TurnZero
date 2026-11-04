using System;

namespace TurnZero
{
    [Serializable]
    public sealed class LocalMatchSetup
    {
        public LocalBattleMode Mode;
        public bool QuickDeploy;
        public int[] Fields = new int[GameDefinitions.PlayerCount];
        public int[][] EquipmentDecks =
        {
            new[] { 0, 1, 2, -1, -1 },
            new[] { 0, 1, 2, -1, -1 }
        };

        public LocalMatchSetup Copy()
        {
            return new LocalMatchSetup
            {
                Mode = Mode,
                QuickDeploy = QuickDeploy,
                Fields = (int[])Fields.Clone(),
                EquipmentDecks = Array.ConvertAll(EquipmentDecks, deck => (int[])deck.Clone())
            };
        }

        public bool Validate(GameRules rules, int fieldCount, out string error)
        {
            error = null;

            if (!Enum.IsDefined(typeof(LocalBattleMode), Mode) ||
                Fields == null || Fields.Length != GameDefinitions.PlayerCount ||
                EquipmentDecks == null || EquipmentDecks.Length != GameDefinitions.PlayerCount)
            {
                error = "Invalid local match setup.";
                return false;
            }

            for (int player = 0; player < GameDefinitions.PlayerCount; player++)
            {
                int[] deck = EquipmentDecks[player];

                if (Fields[player] < 0 || Fields[player] >= fieldCount ||
                    deck == null || deck.Length != GameDefinitions.EquipmentDeckSlots)
                {
                    error = $"P{player + 1} / Choose a valid field and equipment deck.";
                    return false;
                }

                int count = 0;

                for (int slot = 0; slot < deck.Length; slot++)
                {
                    int equipment = deck[slot];

                    if (equipment < -1 || equipment >= rules.Equipment.Length)
                    {
                        error = $"P{player + 1} / Unknown equipment.";
                        return false;
                    }

                    if (equipment < 0)
                    {
                        continue;
                    }

                    count++;

                    for (int previous = 0; previous < slot; previous++)
                    {
                        if (deck[previous] == equipment)
                        {
                            error = $"P{player + 1} / Equipment types must be distinct.";
                            return false;
                        }
                    }
                }

                if (count == 0)
                {
                    error = $"P{player + 1} / Choose at least one equipment type.";
                    return false;
                }
            }

            return true;
        }
    }
}
