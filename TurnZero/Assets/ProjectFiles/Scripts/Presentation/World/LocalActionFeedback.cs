using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero
{
    // Draws an observed attack's geometric footprint and transient damage numbers.
    public sealed class LocalActionFeedback : MonoBehaviour
    {
        private static readonly List<Rect> occupiedLabels = new List<Rect>();
        private static int labelFrame = -1;
        private Material material;
        private Mesh footprint;
        private TMP_Text label;
        private Camera viewCamera;
        private Color color;
        private float started;
        private float seconds;
        private float impactAt = -1;
        private Vector3 labelAnchor;
        private TMP_Text[] actorLabels;

        internal static LocalActionFeedback Attack(
            Transform parent, LocalFieldMap map, BattleSession session, BattleCue cue)
        {
            float seconds = float.PositiveInfinity;
            LocalActionFeedback feedback = Create("Attack footprint", parent, seconds, LocalFieldIndicatorStyle.Effect);
            feedback.material = new Material(session.Configuration.FieldIndicators);
            feedback.material.SetFloat("_Pattern", (float)FieldIndicatorKind.Target);
            feedback.material.SetFloat("_CentreFromMesh", 1);
            feedback.impactAt = float.PositiveInfinity;
            HashSet<GridCell> area = new HashSet<GridCell> { cue.Target };
            feedback.Tiles(map, area, cue.Target);
            feedback.material.SetFloat("_ZTest", (float)CompareFunction.Always);
            LocalParticleEffect.Attach(feedback.gameObject, map, session, area, seconds);
            return feedback;
        }

        internal void Impact(LocalFieldMap map, BattleSession session, BattleCue cue, float duration)
        {
            foreach (LineRenderer line in GetComponentsInChildren<LineRenderer>())
            {
                Destroy(line.gameObject);
            }

            Destroy(footprint);
            HashSet<GridCell> area = new HashSet<GridCell>(BattleVisibility.Area(session.Rules, cue.Target, cue.Area));
            Tiles(map, area, cue.Target);
            GetComponent<LocalParticleEffect>().SetCells(area);
            impactAt = 0;
            material.SetFloat("_Pattern", (float)FieldIndicatorKind.Effect);
            seconds = Time.unscaledTime - started + duration;
            GetComponent<LocalParticleEffect>().ExpireAfter(duration);
        }

        internal static void Damage(
            Transform parent, BattleSession session, Vector3 point, int damage)
        {
            if (damage <= 0)
            {
                return;
            }

            float seconds = session.Configuration.ActionSeconds * 0.5f + session.Configuration.ResultHoldSeconds;
            LocalActionFeedback feedback = Create("Damage number", parent, seconds, new Color(1, 0.5f, 0.35f));
            feedback.Text($"-{damage}", point + Vector3.up * 3.5f, session.Configuration.DamageNumberFont);
            LocalParticleEffect.Attach(feedback.gameObject, null, session, null, seconds);
        }

        private static LocalActionFeedback Create(string name, Transform parent, float seconds, Color color)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, true);
            LocalActionFeedback feedback = root.AddComponent<LocalActionFeedback>();
            feedback.color = color;
            feedback.seconds = seconds;
            feedback.started = Time.unscaledTime;
            feedback.viewCamera = Camera.main;
            List<TMP_Text> labels = new List<TMP_Text>();
            LocalBattleWorld world = parent.GetComponentInParent<LocalBattleWorld>();
            if (world != null)
            {
                foreach (LocalActorView actor in world.GetComponentsInChildren<LocalActorView>(true))
                {
                    labels.AddRange(actor.GetComponentsInChildren<TMP_Text>(true));
                }
            }

            feedback.actorLabels = labels.ToArray();
            return feedback;
        }

        private void Tiles(LocalFieldMap map, HashSet<GridCell> area, GridCell target)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            List<Vector2> uv = new List<Vector2>();
            List<Vector2> centres = new List<Vector2>();
            float radius = map.Spacing * 0.48f;
            foreach (GridCell cell in area)
            {
                Vector3 center = map.Position(cell) + Vector3.up * 0.13f;
                Vector3[] corners =
                {
                    center + new Vector3(-radius, 0, -radius),
                    center + new Vector3(-radius, 0, radius),
                    center + new Vector3(radius, 0, radius),
                    center + new Vector3(radius, 0, -radius)
                };
                int index = vertices.Count;
                vertices.AddRange(corners);
                for (int i = 0; i < 4; i++)
                {
                    centres.Add(new Vector2(cell == target ? 1 : 0, 0));
                }
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });

                triangles.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
                if (cell == target && area.Count > 1)
                {
                    Line("Attack centre", new[] { corners[0], corners[1], corners[2], corners[3], corners[0] }, 0.07f);
                }
                GridCell[] neighbours =
                {
                    new GridCell(cell.X - 1, cell.Y),
                    new GridCell(cell.X, cell.Y + 1),
                    new GridCell(cell.X + 1, cell.Y),
                    new GridCell(cell.X, cell.Y - 1)
                };
                for (int edge = 0; edge < corners.Length; edge++)
                {
                    if (!area.Contains(neighbours[edge]))
                    {
                        Line("Area boundary", new[] { corners[edge], corners[(edge + 1) % 4] }, 0.12f);
                    }
                }
            }

            footprint = new Mesh { name = "Published action tiles" };
            footprint.SetVertices(vertices);
            footprint.SetTriangles(triangles, 0);
            footprint.SetUVs(0, uv);
            footprint.SetUVs(1, centres);
            footprint.RecalculateBounds();
            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = gameObject.AddComponent<MeshFilter>();
            }

            filter.sharedMesh = footprint;
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = gameObject.AddComponent<MeshRenderer>();
            }
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void Line(string name, Vector3[] points, float width)
        {
            GameObject child = new GameObject(name, typeof(LineRenderer));
            child.transform.SetParent(transform, false);
            child.transform.rotation = Quaternion.Euler(90, 0, 0);
            LineRenderer line = child.GetComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetFloat("_Pattern", (float)FieldIndicatorKind.Stroke);
            properties.SetFloat("_CentreFromMesh", 0);
            line.SetPropertyBlock(properties);
        }

        private void Text(string text, Vector3 position, TMP_FontAsset font)
        {
            GameObject child = new GameObject("Feedback label", typeof(TextMeshPro));
            child.transform.SetParent(transform, true);
            child.transform.position = position;
            labelAnchor = position;
            label = child.GetComponent<TextMeshPro>();
            label.font = font != null ? font : TMP_Settings.defaultFontAsset;
            label.fontSize = 4.8f;
            label.fontStyle = FontStyles.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(8, 2);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.text = text;
            label.color = color;
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color(0.02f, 0.025f, 0.035f);
            label.ForceMeshUpdate();
        }

        private void LateUpdate()
        {
            float elapsed = Time.unscaledTime - started;
            float alpha = Mathf.Clamp01((seconds - elapsed) / 0.35f);
            Color current = impactAt >= 0 && elapsed >= impactAt ? LocalFieldIndicatorStyle.Impact : color;
            current.a = alpha * (float.IsPositiveInfinity(impactAt) ? 0.75f + Mathf.Sin(elapsed * 8) * 0.25f : 1);
            if (material != null)
            {
                material.SetColor("_BaseColor", current);
            }
            if (label == null)
            {
                return;
            }

            label.color = new Color(color.r, color.g, color.b, alpha);
            if (viewCamera != null)
            {
                label.transform.rotation = viewCamera.transform.rotation;
                float halfHeight = viewCamera.orthographic ? viewCamera.orthographicSize :
                    Vector3.Distance(viewCamera.transform.position, label.transform.position) *
                    Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
                label.transform.localScale = Vector3.one * Mathf.Clamp(halfHeight / 15, 1, 2.5f);
                PositionLabel(elapsed);
            }
        }

        private void PositionLabel(float elapsed)
        {
            if (labelFrame != Time.frameCount)
            {
                labelFrame = Time.frameCount;
                occupiedLabels.Clear();
                foreach (TMP_Text actorLabel in actorLabels)
                {
                    if (actorLabel.isActiveAndEnabled)
                    {
                        occupiedLabels.Add(LabelRect(actorLabel, actorLabel.transform.position));
                    }
                }
            }

            Vector3 anchor = labelAnchor + Vector3.up * elapsed * 0.3f;
            Rect rect = LabelRect(label, anchor);
            float originalY = rect.center.y;
            for (int attempt = 0; attempt <= occupiedLabels.Count; attempt++)
            {
                bool overlap = false;
                foreach (Rect other in occupiedLabels)
                {
                    if (rect.Overlaps(other))
                    {
                        rect.y = other.yMax + 5;
                        overlap = true;
                        break;
                    }
                }

                if (!overlap)
                {
                    break;
                }
            }

            occupiedLabels.Add(rect);
            float pixelsPerUnit = viewCamera.WorldToScreenPoint(anchor + Vector3.up).y - viewCamera.WorldToScreenPoint(anchor).y;
            label.transform.position = anchor + Vector3.up * ((rect.center.y - originalY) / Mathf.Max(1, pixelsPerUnit));
        }

        private Rect LabelRect(TMP_Text text, Vector3 point)
        {
            Vector3 screen = viewCamera.WorldToScreenPoint(point);
            Vector3 size = Vector3.Scale(text.textBounds.size, text.transform.lossyScale);
            float width = Mathf.Abs(viewCamera.WorldToScreenPoint(point + viewCamera.transform.right * size.x).x - screen.x) + 8;
            float height = Mathf.Abs(viewCamera.WorldToScreenPoint(point + viewCamera.transform.up * size.y).y - screen.y) + 8;
            return new Rect(screen.x - width * 0.5f, screen.y - height * 0.5f, width, height);
        }

        private void OnDestroy()
        {
            Destroy(material);
            Destroy(footprint);
        }
    }
}
