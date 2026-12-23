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
        [SerializeField]
        private RectTransform[] targets;
        [SerializeField]
        private Image[] targetPictures;
        [SerializeField]
        private TMP_Text[] targetNumbers;
        [SerializeField]
        private Image[] targetFrames;
        private BattleSession session;
        private Camera viewCamera;
        private LocalActorsView actors;
        private Canvas canvas;
        private LocalBattleWorld world;
        private GridCell?[] targetCells;

        public void Bind(BattleSession value)
        {
            session = value;
            viewCamera = value.GetComponentInChildren<LocalBattleCamera>().Camera;
            actors = value.GetComponentInChildren<LocalActorsView>();
            canvas = GetComponentInParent<Canvas>();
            world = value.GetComponentInChildren<LocalBattleWorld>();
            targetCells = new GridCell?[targets.Length];
        }

        public void Render(BattleView view)
        {
            for (int i = 0; i < targetCells.Length; i++)
            {
                targetCells[i] = null;
            }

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
                if (order != null && action != BattleAction.Wait)
                {
                    Target(i * 2, order.Target, i, action, id == session.SelectedId);
                    if (action == BattleAction.Equipment && unit != null && unit.Equipment >= 0 &&
                        session.Rules.Equipment[unit.Equipment].Effect == EquipmentEffect.Portal)
                    {
                        Target(i * 2 + 1, order.Exit, i, action, id == session.SelectedId);
                    }
                }
            }
        }

        private void Target(int index, GridCell cell, int slot, BattleAction action, bool selected)
        {
            targetCells[index] = cell;
            targetPictures[index].sprite = icons.ForAction(action);
            targetNumbers[index].text = "#" + (slot + 1);
            targetFrames[index].color = selected ? LocalUiPalette.Reserved : LocalUiPalette.Frame;
            targets[index].localScale = Vector3.one * (selected ? 1.15f : 1);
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
                    Vector3 point = viewCamera.WorldToScreenPoint(actor.transform.position);
                    point.y -= (markers[i].rect.height * 0.5f + 6) * canvas.scaleFactor;
                    show = point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height;
                    if (show && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, point, null, out Vector2 local))
                    {
                        markers[i].anchoredPosition = local;
                    }
                }
                markers[i].gameObject.SetActive(show);
            }

            for (int i = 0; i < targets.Length; i++)
            {
                bool show = view.Phase == BattlePhase.Planning && !session.Running && targetCells[i].HasValue;
                if (show)
                {
                    int stack = 0;
                    for (int other = 0; other < i; other++)
                    {
                        if (targetCells[other] == targetCells[i])
                        {
                            stack++;
                        }
                    }
                    Vector3 point = viewCamera.WorldToScreenPoint(world.Position(targetCells[i].Value));
                    point.y += (18 + stack * 29) * canvas.scaleFactor;
                    show = point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height;
                    if (show && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)targets[i].parent, point, null, out Vector2 local))
                    {
                        targets[i].anchoredPosition = local;
                    }
                }
                targets[i].gameObject.SetActive(show);
            }
        }
    }
}
