using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    [DefaultExecutionOrder(100)]
    public sealed class LocalActorStatusLayout : MonoBehaviour
    {
        private const float Gap = 5;
        private Camera viewCamera;
        private LocalActorHealthView[] views;
        private readonly List<Placement> candidates = new List<Placement>();
        private readonly List<Rect> placed = new List<Rect>();

        public void Bind(Camera camera, LocalActorHealthView[] statusViews)
        {
            viewCamera = camera;
            views = statusViews;
        }

        private void LateUpdate()
        {
            if (viewCamera == null || views == null)
            {
                return;
            }

            candidates.Clear();
            placed.Clear();
            for (int index = 0; index < views.Length; index++)
            {
                LocalActorHealthView view = views[index];
                // Hidden and fully faded actors must never displace public labels.
                if (view == null || !view.IsDisplayed || viewCamera.WorldToViewportPoint(view.transform.position).z <= 0)
                {
                    continue;
                }

                Rect bounds = view.LayoutBounds(viewCamera);
                if (viewCamera.pixelRect.Overlaps(bounds))
                {
                    candidates.Add(new Placement { View = view, Bounds = bounds, Order = index });
                }
            }

            candidates.Sort((first, second) =>
            {
                int vertical = first.Bounds.yMin.CompareTo(second.Bounds.yMin);
                if (vertical != 0)
                {
                    return vertical;
                }

                int horizontal = first.Bounds.xMin.CompareTo(second.Bounds.xMin);
                return horizontal != 0 ? horizontal : first.Order.CompareTo(second.Order);
            });
            foreach (Placement candidate in candidates)
            {
                Rect result = FindFree(candidate.Bounds, true);
                if (result.yMax > viewCamera.pixelRect.yMax - Gap)
                {
                    Rect below = FindFree(candidate.Bounds, false);
                    if (below.yMin >= viewCamera.pixelRect.yMin + Gap)
                    {
                        result = below;
                    }
                }

                candidate.View.ShiftScreen(viewCamera, result.y - candidate.Bounds.y);
                placed.Add(result);
            }
        }

        private Rect FindFree(Rect bounds, bool above)
        {
            for (int pass = 0; pass <= placed.Count; pass++)
            {
                bool moved = false;
                foreach (Rect other in placed)
                {
                    if (bounds.xMin < other.xMax + Gap && bounds.xMax > other.xMin - Gap &&
                        bounds.yMin < other.yMax + Gap && bounds.yMax > other.yMin - Gap)
                    {
                        bounds.y += above ? other.yMax + Gap - bounds.yMin : other.yMin - Gap - bounds.yMax;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            return bounds;
        }

        private struct Placement
        {
            public LocalActorHealthView View;
            public Rect Bounds;
            public int Order;
        }
    }
}
