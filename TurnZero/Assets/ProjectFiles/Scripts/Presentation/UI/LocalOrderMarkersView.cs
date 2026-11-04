using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalOrderMarkersView : MonoBehaviour
    {
        [SerializeField]
        private LocalHudIcons icons;
        [SerializeField]
        private RectTransform[] markers;
        [SerializeField]
        private Image[] pictures;
        [SerializeField]
        private TMP_Text[] costs;
        private BattleSession session;
        private Camera viewCamera;
        private LocalActorsView actors;
        private Canvas canvas;

        public void Bind(BattleSession value)
        {
            session = value;
            viewCamera = value.GetComponentInChildren<LocalBattleCamera>().Camera;
            actors = value.GetComponentInChildren<LocalActorsView>();
            canvas = GetComponentInParent<Canvas>();
        }

        public void Render(BattleView view)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                int id = view.Player * GameDefinitions.CharactersPerTeam + i + 1;
                BattleUnit unit = view.FindUnit(id);
                BattleOrder order = view.FindOrder(id);
                BattleAction action = order?.Action ?? BattleAction.Wait;
                pictures[i].sprite = icons.ForAction(action);
                costs[i].text = unit == null || action == BattleAction.Wait ? "" :
                    $"{BattleCommands.Cost(session.Rules, unit, action, view.Turn)} AP";
                pictures[i].rectTransform.anchorMin = new Vector2(action == BattleAction.Wait ? 0.32f : 0.07f, 0.08f);
                pictures[i].rectTransform.anchorMax = new Vector2(action == BattleAction.Wait ? 0.68f : 0.40f, 0.92f);
            }
        }

        private void LateUpdate()
        {
            if (session == null)
            {
                return;
            }

            BattleView view = session.View;
            for (int i = 0; i < markers.Length; i++)
            {
                int id = view.Player * GameDefinitions.CharactersPerTeam + i + 1;
                BattleUnit unit = view.FindUnit(id);
                LocalActorView actor = actors.FindActor(id);
                bool show = view.Phase == BattlePhase.Planning && !session.Running &&
                    unit != null && unit.Alive && unit.Placed && actor != null && actor.gameObject.activeSelf;
                if (show)
                {
                    Vector3 point = viewCamera.WorldToScreenPoint(actor.transform.position + Vector3.up * 2.8f);
                    point.y += (markers[i].rect.height * 0.5f + 8) * canvas.scaleFactor;
                    show = point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height;
                    if (show && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, point, null, out Vector2 local))
                    {
                        markers[i].anchoredPosition = local;
                    }
                }
                markers[i].gameObject.SetActive(show);
            }
        }
    }
}
