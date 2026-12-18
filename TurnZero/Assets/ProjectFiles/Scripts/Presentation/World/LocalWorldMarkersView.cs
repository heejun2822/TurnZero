using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalWorldMarkersView : MonoBehaviour
    {
        [SerializeField]
        private LocalFieldMap map;
        [SerializeField]
        private GameObject itemPrefab;
        [SerializeField]
        private GameObject structurePrefab;
        [SerializeField]
        private GameObject portalExitPrefab;
        [SerializeField]
        private GameObject beaconPrefab;
        [SerializeField]
        private GameObject impactPrefab;

        private BattleSession session;
        private Camera viewCamera;
        private MaterialPropertyBlock block;
        private readonly Dictionary<string, GameObject> markers = new Dictionary<string, GameObject>();

        public void Bind(BattleSession value, Camera camera)
        {
            session = value;
            viewCamera = camera;
            block = new MaterialPropertyBlock();
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;
            FieldAppearance appearance = session.Field.Appearance;
            GameObject entrance = appearance?.PortalEntrance;
            GameObject exit = appearance?.PortalExit;
            GameObject beacon = appearance?.Beacon;
            entrance = entrance != null ? entrance : structurePrefab;
            exit = exit != null ? exit : portalExitPrefab;
            beacon = beacon != null ? beacon : beaconPrefab;

            foreach (GameObject marker in markers.Values)
            {
                marker.SetActive(false);
            }

            foreach (GroundItem item in view.Items)
            {
                Marker($"item/{item.Id}", appearance?.Item != null ? appearance.Item : itemPrefab,
                    item.Cell, GameText.Get("ui.action.craft"), new Color(0.96f, 0.72f, 0.25f), true, view.Visible.Contains(item.Cell));
            }

            foreach (BattleStructure structure in view.Structures)
            {
                Marker(
                    $"structure/{structure.Id}",
                    structure.Kind == StructureKind.Beacon ? beacon :
                        structure.Kind == StructureKind.PortalExit ? exit : entrance,
                    structure.Cell,
                    structure.Kind == StructureKind.Beacon
                    ? GameText.Get("ui.structure.beacon", structure.Health)
                    : GameText.Get("ui.structure.portal",
                        GameText.Get(structure.Kind == StructureKind.PortalEntrance ? "ui.structure.in" : "ui.structure.out"),
                        structure.Completed ? GameText.Get("ui.structure.ready") : GameText.Get("ui.turns_short", structure.ReadyTurn - view.Turn),
                        structure.Health),
                    LocalBattleWorld.Team(structure.Owner == view.Player ? 0 : 1),
                    structure.Kind == StructureKind.Beacon ? structure.Operational : structure.Completed && structure.Operational,
                    structure.Owner == view.Player || view.Visible.Contains(structure.Cell));
            }

            foreach (FireZone fire in view.Fires)
            {
                if (session.Configuration.Effects != null)
                {
                    continue;
                }

                foreach (GridCell cell in BattleCombat.EffectArea(rules, fire.Cell, fire.Area))
                {
                    if (fire.Owner != view.Player && !view.Visible.Contains(cell))
                    {
                        continue;
                    }

                    Marker($"fire/{fire.Id}/{cell}", impactPrefab, cell, "", new Color(0.72f, 0.19f, 0.05f));
                }
            }

            if (view.Phase == BattlePhase.Setup || view.Phase == BattlePhase.BasePlacement)
            {
                Clear();
            }
        }

        private void Marker(string key, GameObject prefab, GridCell cell, string text, Color color, bool ready = true, bool observed = true)
        {
            if (!markers.TryGetValue(key, out GameObject marker))
            {
                marker = Instantiate(prefab, transform);
                marker.name = key;
                markers.Add(key, marker);
            }

            marker.SetActive(true);
            marker.transform.position = map.Position(cell) + Vector3.up * 0.07f;

            LocalWorldMarkerView visual = marker.GetComponent<LocalWorldMarkerView>();
            if (visual != null)
            {
                visual.Render(text, color, ready, observed, viewCamera);
                return;
            }

            TMP_Text label = marker.GetComponentInChildren<TMP_Text>(true);

            if (label != null)
            {
                label.text = text;
                label.transform.rotation = viewCamera.transform.rotation;
            }

            block.SetColor("_BaseColor", color);

            foreach (MeshRenderer renderer in marker.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.SetPropertyBlock(block);
            }
        }

        private void LateUpdate()
        {
            if (viewCamera == null)
            {
                return;
            }

            foreach (GameObject marker in markers.Values)
            {
                if (!marker.activeSelf)
                {
                    continue;
                }

                TMP_Text label = marker.GetComponentInChildren<TMP_Text>();

                if (label != null)
                {
                    label.transform.rotation = viewCamera.transform.rotation;
                }
            }
        }

        private void Clear()
        {
            foreach (GameObject marker in markers.Values)
            {
                Destroy(marker);
            }

            markers.Clear();
        }
    }
}
