using UnityEngine;

namespace TurnZero
{
    public sealed class LocalHudLayout : MonoBehaviour
    {
        [SerializeField]
        private RectTransform safeArea;
        [SerializeField]
        private RectTransform header;
        [SerializeField]
        private RectTransform intel;
        [SerializeField]
        private RectTransform commands;
        [SerializeField]
        private RectTransform roster;
        [SerializeField]
        private RectTransform ap;
        [SerializeField]
        private RectTransform toolbar;
        [SerializeField]
        private RectTransform hint;
        [SerializeField]
        private RectTransform selectionHeader;
        [SerializeField]
        private RectTransform actions;
        [SerializeField]
        private RectTransform details;
        [SerializeField]
        private RectTransform craft;
        [SerializeField]
        private RectTransform ready;
        [SerializeField]
        private RectTransform[] ownCards;
        [SerializeField]
        private RectTransform[] enemyCards;
        [SerializeField]
        private GameObject[] desktopIntelLabels = new GameObject[0];
        private Vector2 size;
        private Rect lastSafe;

        public void RefreshLayout()
        {
            size = Vector2.zero;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (safeArea == null || Screen.width == 0 || Screen.height == 0 ||
                size.x == Screen.width && size.y == Screen.height && lastSafe == Screen.safeArea)
            {
                return;
            }
            size = new Vector2(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            safeArea.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
            bool portrait = Screen.height > Screen.width;
            foreach (GameObject label in desktopIntelLabels)
            {
                label.SetActive(false);
            }
            Set(header, portrait ? 0.012f : 0.38f, 0.90f, portrait ? 0.988f : 0.71f, 0.987f);
            Set(intel, 0.012f, portrait ? 0.76f : 0.862f, portrait ? 0.988f : 0.36f, portrait ? 0.885f : 0.987f);
            Set(roster, 0.012f, portrait ? 0.015f : 0.018f, portrait ? 0.988f : 0.36f, portrait ? 0.14f : 0.18f);
            Set(ap, portrait ? 0.50f : 0.73f, portrait ? 0.15f : 0.06f, 0.988f, portrait ? 0.44f : 0.48f);
            Set(commands, portrait ? 0.50f : 0.73f, portrait ? 0.45f : 0.495f, 0.988f, portrait ? 0.745f : 0.935f);
            Set(hint, portrait ? 0.02f : 0.40f, portrait ? 0.15f : 0.018f, portrait ? 0.48f : 0.69f, portrait ? 0.22f : 0.075f);
            Set(selectionHeader, 0.035f, 0.79f, 0.965f, 0.98f);
            Set(actions, 0.035f, 0.54f, 0.965f, 0.77f);
            Set(details, 0.035f, 0.025f, 0.965f, 0.52f);
            Set(ready, 0.035f, 0.025f, 0.835f, 0.16f);
            for (int i = 0; i < ownCards.Length; i++)
            {
                float left = 0.22f + i * 0.153f;
                Set(ownCards[i], left, 0.04f, left + 0.143f, 0.96f);
                Set(enemyCards[i], left, 0.07f, left + 0.143f, 0.93f);
            }
        }

        private static void Set(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
