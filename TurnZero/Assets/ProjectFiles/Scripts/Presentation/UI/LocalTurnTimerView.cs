using TMPro;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalTurnTimerView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text timerText;

        private BattleSession session;
        private BattlePhase phase;
        private BattlePhase renderedPhase;
        private int renderedSeconds = -1;
        private bool rendered;
        private string renderedLocale;

        public void Bind(BattleSession value)
        {
            session = value;
        }

        public void Render(BattleView view)
        {
            phase = view.Phase;
            RenderTime();
        }

        private void Update()
        {
            if (session != null)
            {
                RenderTime();
            }
        }

        private void RenderTime()
        {
            int seconds = Mathf.CeilToInt((float)session.SecondsLeft);

            if (rendered && renderedPhase == phase && renderedSeconds == seconds && renderedLocale == GameText.LocaleCode)
            {
                return;
            }

            rendered = true;
            renderedLocale = GameText.LocaleCode;
            renderedPhase = phase;
            renderedSeconds = seconds;
            timerText.text = phase == BattlePhase.Planning
                ? $"{seconds / 60:00}:{seconds % 60:00}"
                : phase == BattlePhase.TurnStart ? GameText.Get("ui.get_ready") : "--";
            timerText.color = phase == BattlePhase.Planning && seconds <= GameDefinitions.PlanningWarningSeconds
                ? LocalUiPalette.Enemy
                : LocalUiPalette.Text;
        }
    }
}
