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
        private Image healthFill;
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
            Color team = enemy ? new Color(0.95f, 0.32f, 0.33f) : new Color(0.1f, 0.83f, 0.83f);
            icon.color = team;
            health.text = home == null ? $"-/{session.Rules.BaseHealth}" : $"{home.Health}/{session.Rules.BaseHealth}";
            healthFill.color = team;
            healthFill.rectTransform.anchorMax = new Vector2(home == null ? 0 : Mathf.Clamp01((float)home.Health / session.Rules.BaseHealth), 1);
            healthFill.enabled = home != null && home.Health > 0;
        }
    }
}
