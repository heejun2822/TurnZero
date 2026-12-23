using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalSelectionView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text selectedName;
        [SerializeField]
        private TMP_Text selectedHealth;
        [SerializeField]
        private TMP_Text selectedStatus;
        [SerializeField]
        private Image selectedPortrait;
        [SerializeField]
        private TMP_Text reservedInfo;
        [SerializeField]
        private Image healthFill;
        [SerializeField]
        private LocalHealthBarTicks healthTicks;
        [SerializeField]
        private Image portraitFrame;
        [SerializeField]
        private Button closeButton;

        private BattleSession session;

        public void Bind(BattleSession value)
        {
            if (session != null)
            {
                closeButton.onClick.RemoveListener(session.Events.ClearSelection);
            }
            session = value;
            closeButton.onClick.AddListener(session.Events.ClearSelection);
        }

        public void Render(BattleView view)
        {
            BattleUnit unit = session.Selected;
            int slot = (session.SelectedId - 1) % GameDefinitions.CharactersPerTeam;
            CharacterDefinition definition = session.SelectedId <= 0 ? null : session.Configuration.Characters[slot];
            bool enemy = session.SelectedId > 0 && (session.SelectedId - 1) / GameDefinitions.CharactersPerTeam != view.Player;

            selectedName.text = definition == null ? GameText.Get("ui.select") : $"#{slot + 1}  {LocalContentText.Character(definition.Values)}";
            selectedName.color = Color.white;
            selectedHealth.text = definition == null ? "-/-" : $"{unit?.Health ?? definition.Values.Health}/{definition.Values.Health}";
            selectedStatus.text = unit == null
                ? enemy ? GameText.Get("ui.unobserved") : ""
                : unit.Owner != view.Player && view.FindUnit(unit.Id) == null
                ? GameText.Get("ui.last_observed")
                : !unit.Alive
                ? unit.Owner != view.Player ? GameText.Get("ui.enemy_dead")
                : unit.DiedTurn >= view.Turn ? GameText.Get("ui.dead_next") : GameText.Get("ui.dead_revive")
                : unit.Rooted(view.Turn)
                ? GameText.Get("ui.rooted")
                : BattleStatusEffects.Has(unit, StatusEffectKind.Stealth, view.Turn)
                ? GameText.Get("ui.stealthed")
                : "";

            selectedPortrait.sprite = definition?.Portrait;
            bool stale = enemy && view.FindUnit(session.SelectedId) == null;
            selectedPortrait.color = definition == null ? Color.clear : stale ? new Color(0.45f, 0.47f, 0.5f) : Color.white;
            portraitFrame.color = enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally;
            healthFill.rectTransform.anchorMax = new Vector2(definition == null ? 0 : Mathf.Clamp01((float)(unit?.Health ?? definition.Values.Health) / definition.Values.Health), 1);
            healthFill.color = portraitFrame.color;
            healthTicks.Render(unit?.Health ?? definition?.Values.Health ?? 0, definition?.Values.Health ?? 0,
                stale || unit == null ? 0 : session.PhaseHealthLost(unit.Id));
            selectedHealth.color = stale ? new Color(0.435f, 0.482f, 0.518f) : Color.white;
            reservedInfo.gameObject.SetActive(false);

        }

        private void OnDestroy()
        {
            if (session != null)
            {
                closeButton.onClick.RemoveListener(session.Events.ClearSelection);
            }
        }
    }
}
