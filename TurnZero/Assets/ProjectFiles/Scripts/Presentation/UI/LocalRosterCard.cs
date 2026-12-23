using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalRosterCard : MonoBehaviour
    {
        [SerializeField]
        private int slot;
        [SerializeField]
        private bool enemy;
        [SerializeField]
        private Button button;
        [SerializeField]
        private Image portrait;
        [SerializeField]
        private Image accent;
        [SerializeField]
        private Image background;
        [SerializeField]
        private Image healthFill;
        [SerializeField]
        private LocalHealthBarTicks healthTicks;
        [SerializeField]
        private TMP_Text nameText;
        [SerializeField]
        private TMP_Text healthText;
        [SerializeField]
        private TMP_Text statusText;
        [SerializeField]
        private TMP_Text equipmentText;
        [SerializeField]
        private TMP_Text orderText;
        [SerializeField]
        private LocalHudIcons icons;
        [SerializeField]
        private Image healthIcon;
        [SerializeField]
        private Image healthTrack;
        [SerializeField]
        private Image orderIcon;
        [SerializeField]
        private GameObject observationBadge;
        [SerializeField]
        private Image deathMark;
        private BattleSession session;
        private double lastClick = -10;

        public void Bind(BattleSession value)
        {
            button.onClick.RemoveListener(Click);
            session = value;
            button.onClick.AddListener(Click);
        }

        private void Click()
        {
            bool twice = Time.unscaledTimeAsDouble - lastClick <= 0.32;

            lastClick = Time.unscaledTimeAsDouble;

            session.Events.Select((enemy ? 1 - session.Player : session.Player) * GameDefinitions.CharactersPerTeam + slot + 1, twice);
        }

        private void OnDestroy()
        {
            button.onClick.RemoveListener(Click);
        }

        public void Render(BattleView view)
        {
            int owner = enemy ? 1 - view.Player : view.Player;
            int id = owner * GameDefinitions.CharactersPerTeam + slot + 1;
            CharacterDefinition definition = session.Configuration.Characters[slot];
            BattleUnit unit = view.FindUnit(id);
            UnitObservation observation = view.FindKnownEnemy(id);
            BattleUnit known = unit ?? observation?.Unit;

            portrait.sprite = definition.Portrait;
            bool dead = known != null && known.Placed && !known.Alive;
            bool visible = (!enemy || unit != null) && !dead;
            deathMark.gameObject.SetActive(dead);
            Color healthColor = visible ? Color.white : new Color(0.435f, 0.482f, 0.518f);
            portrait.color = visible ? Color.white : new Color(0.45f, 0.47f, 0.5f);
            accent.color = session.SelectedId == id
                ? enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally
                : LocalUiPalette.Frame;
            background.color = Color.clear;
            nameText.text = (slot + 1).ToString();
            int health = known?.Health ?? definition.Values.Health;
            healthText.text = $"{health}/{definition.Values.Health}";
            healthText.color = healthColor;
            healthIcon.color = healthColor;
            float healthRatio = Mathf.Clamp01((float)health / definition.Values.Health);

            healthFill.rectTransform.anchorMax = new Vector2(healthRatio, 1);
            healthFill.enabled = healthRatio > 0;
            healthFill.color = visible
                ? enemy ? LocalUiPalette.Enemy : LocalUiPalette.Ally
                : enemy ? new Color(0.49f, 0.17f, 0.18f) : new Color(0.045f, 0.3f, 0.3f);
            healthTrack.color = visible ? new Color(0.16f, 0.25f, 0.3f) : new Color(0.094f, 0.153f, 0.192f);
            healthTicks.Render(health, definition.Values.Health, unit == null ? 0 : session.PhaseHealthLost(id), false);
            observationBadge.SetActive(enemy && unit == null);
            statusText.text = observation == null ? "-" : GameText.Get("ui.turns_short", Mathf.Max(0, view.Turn - observation.Turn));
            equipmentText.gameObject.SetActive(false);
            BattleOrder order = view.FindOrder(id);
            BattleAction action = order?.Action ?? BattleAction.Wait;
            orderIcon.sprite = icons.ForAction(action);
            orderIcon.color = new Color(0.906f, 0.929f, 0.949f);
            orderIcon.transform.parent.gameObject.SetActive(!enemy);
            orderText.text = action == BattleAction.Wait || enemy
                ? ""
                : $"{BattleCommands.Cost(session.Rules, known, action, view.Turn)} AP";
            orderText.color = orderIcon.color;
            orderIcon.rectTransform.anchorMin = new Vector2(action == BattleAction.Wait ? 0.3f : 0.08f, 0.1f);
            orderIcon.rectTransform.anchorMax = new Vector2(action == BattleAction.Wait ? 0.7f : 0.45f, 0.9f);
            button.interactable = !session.Running && view.Phase != BattlePhase.Setup;
        }
    }
}
