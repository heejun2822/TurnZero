using UnityEngine;

namespace TurnZero
{
    public sealed class LocalHudIcons : ScriptableObject
    {
        [SerializeField]
        private Sprite[] sprites;

        public Sprite Get(HudIcon icon)
        {
            return sprites[(int)icon];
        }

        public Sprite ForAction(BattleAction action)
        {
            switch (action)
            {
                case BattleAction.Move:
                    return Get(HudIcon.Move);
                case BattleAction.Attack:
                    return Get(HudIcon.Attack);
                case BattleAction.Skill:
                    return Get(HudIcon.Skill);
                case BattleAction.Equipment:
                    return Get(HudIcon.Equipment);
                case BattleAction.Revive:
                    return Get(HudIcon.Health);
                default:
                    return Get(HudIcon.Wait);
            }
        }
    }
}
