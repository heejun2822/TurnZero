using TMPro;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalTurnBannerView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text phaseBannerText;

        private BattleSession session;

        public void Bind(BattleSession value)
        {
            session = value;
        }

        public void Render(BattleView view)
        {
            bool starting = view.Phase == BattlePhase.TurnStart;

            bool phaseStarting = view.Phase == BattlePhase.Resolving && session.ShowingPhaseIntro;
            gameObject.SetActive(starting || phaseStarting);

            if (phaseStarting)
            {
                phaseBannerText.text = GameText.Get("ui.phase_banner", view.Turn, BattlePlayback.PhaseTitle(session.PlaybackPhase));
            }
            else if (starting)
            {
                phaseBannerText.text = GameText.Get("ui.turn_banner", view.Turn, session.Rules.TurnIncome);
            }
        }
    }
}
