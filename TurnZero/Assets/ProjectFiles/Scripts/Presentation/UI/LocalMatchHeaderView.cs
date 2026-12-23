using TMPro;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalMatchHeaderView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text turnText;
        [SerializeField]
        private TMP_Text phaseText;
        [SerializeField]
        private TMP_Text baseText;
        [SerializeField]
        private TMP_Text perspectiveText;

        private BattleSession session;

        public void Bind(BattleSession value)
        {
            session = value;
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;

            turnText.text = view.Turn.ToString();
            phaseText.text = view.Phase == BattlePhase.Setup
                ? GameText.Get("ui.phase.setup")
                : view.Phase == BattlePhase.BasePlacement
                ? GameText.Get("ui.phase.baseplacement")
                : view.Phase == BattlePhase.UnitPlacement
                ? GameText.Get("ui.phase.unitplacement", view.PlacementSlot + 1)
                : view.Phase == BattlePhase.Resolving
                ? BattlePlayback.PhaseTitle(session.PlaybackPhase)
                : GameText.Get("ui.phase." + view.Phase.ToString().ToLowerInvariant());
            perspectiveText.text = GameText.Get("ui.perspective", view.Player + 1) + (session.IsBotMatch ? " / " + GameText.Get("ui.vs_bot") : "") + (session.RevealAll ? "  /  " + GameText.Get("ui.debug") : "");
            baseText.text = $"P{view.Player + 1}  {view.OwnBase.Health}/{rules.BaseHealth}     VS     P{2 - view.Player}  " + (view.EnemyBase == null
                ? "?/?"
                : $"{view.EnemyBase.Health}/{rules.BaseHealth}{(view.EnemyBaseVisible ? "" : " *")}");
        }
    }
}
