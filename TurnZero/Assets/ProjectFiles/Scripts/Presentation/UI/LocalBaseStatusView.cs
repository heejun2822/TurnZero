using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalBaseStatusView : MonoBehaviour
    {
        [SerializeField]
        private bool enemy;
        [SerializeField]
        private Image icon;
        [SerializeField]
        private LocalHealthBarView healthBar;
        [SerializeField]
        private TMP_Text health;
        private BattleSession session;

        public void Bind(BattleSession value)
        {
            session = value;
        }

        public void Render(BattleView view)
        {
            BattleBase home = enemy ? view.EnemyBase : view.OwnBase;
            Color team = enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally;
            icon.color = team;
            health.text = home == null ? $"-/{session.Rules.BaseHealth}" : $"{home.Health}/{session.Rules.BaseHealth}";
            int id = GameDefinitions.FirstBaseId + (enemy ? 1 - view.Player : view.Player);
            healthBar.Render(home?.Health ?? 0, session.Rules.BaseHealth, team,
                home == null || enemy && !view.EnemyBaseVisible ? 0 : session.PhaseHealthLost(id));
        }
    }
}
