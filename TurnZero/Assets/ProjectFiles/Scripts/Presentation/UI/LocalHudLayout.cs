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
        private RectTransform combatLog;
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
        private RectTransform controls;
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
            if (!Application.isPlaying)
            {
                Arrange(1600, 900);
                return;
            }

            size = Vector2.zero;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (safeArea == null || Screen.width == 0 || Screen.height == 0)
            {
                return;
            }

            Rect screenSafe = Screen.safeArea;
            if (lastSafe != screenSafe || size != safeArea.rect.size || size == Vector2.zero)
            {
                lastSafe = screenSafe;
                safeArea.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
                safeArea.offsetMin = Vector2.zero;
                safeArea.offsetMax = Vector2.zero;
                size = safeArea.rect.size;
                if (size.x > 0 && size.y > 0)
                {
                    Arrange(size.x, size.y);
                }
            }
        }

        private void Arrange(float width, float height)
        {
            const float gap = 16;
            const float timerInset = 6;
            const float crest = 7;
            const float timerHeight = 62;
            const float cardWidth = 72;
            const float cardGap = 12;
            const float baseWidth = 106;
            const float enemyHeight = 100;
            const float ownHeight = 126;
            float margin = Mathf.Min(32, Mathf.Floor(height * 0.04f));
            float groupWidth = baseWidth + ownCards.Length * (cardGap + cardWidth);
            float column = Mathf.Clamp(width * 0.25f, 370, 420);
            bool stacked = width < 1340;
            if (stacked)
            {
                column = Mathf.Min(440, width * 0.49f);
            }

            foreach (GameObject label in desktopIntelLabels)
            {
                label.SetActive(false);
            }

            float groupLeft = stacked ? (width - groupWidth) / 2 : margin;
            float timerBottom = margin + timerHeight + 2 * timerInset;
            float enemyTop = stacked ? timerBottom + gap : margin;
            float columnLeft = width - margin - column;
            float timerLeft = stacked ? margin : groupLeft + groupWidth + gap;
            float timerRight = stacked ? width - margin : columnLeft - gap;
            float timerWidth = Mathf.Min(410, timerRight - timerLeft);
            float timerCenter = Mathf.Clamp(width / 2, timerLeft + timerWidth / 2, timerRight - timerWidth / 2);
            header.anchorMin = new Vector2(timerCenter / width, 1);
            header.anchorMax = header.anchorMin;
            header.pivot = new Vector2(0.5f, 1);
            header.sizeDelta = new Vector2(timerWidth - 2 * timerInset, timerHeight);
            header.anchoredPosition = new Vector2(0, -margin - timerInset);

            Set(intel, groupLeft / width, 1 - (enemyTop + enemyHeight) / height,
                (groupLeft + groupWidth) / width, 1 - enemyTop / height);
            Set(roster, groupLeft / width, margin / height,
                (groupLeft + groupWidth) / width, (margin + ownHeight) / height);
            for (int i = 0; i < ownCards.Length; i++)
            {
                float left = baseWidth + cardGap + i * (cardWidth + cardGap);
                RosterCard(ownCards[i], left, cardWidth);
                RosterCard(enemyCards[i], left, cardWidth);
            }

            float top = stacked ? enemyTop + enemyHeight + gap : margin;
            float bottom = stacked ? margin + ownHeight + gap : margin;
            float available = height - top - bottom - gap - crest;
            float spare = stacked ? Mathf.Max(0, available - 910) : 0;
            float apHeight = Mathf.Clamp((available - spare) * 0.408f, 280, 360);
            bottom += spare / 2;
            top += spare / 2;
            Set(ap, columnLeft / width, bottom / height, 1 - margin / width, (bottom + apHeight) / height);
            Set(commands, columnLeft / width, (bottom + apHeight + gap) / height,
                1 - margin / width, 1 - (top + crest) / height);

            float messageLeft = stacked ? margin : groupLeft + groupWidth + gap;
            Set(hint, messageLeft / width, bottom / height, (columnLeft - gap) / width, (bottom + 48) / height);
            float logTop = stacked ? enemyTop + enemyHeight + 6 : timerBottom + 6;
            Set(combatLog, messageLeft / width, 1 - (logTop + 48) / height,
                (columnLeft - gap) / width, 1 - logTop / height);

            Set(selectionHeader, 0, 1, 1, 1);
            selectionHeader.offsetMin = new Vector2(16, -96);
            selectionHeader.offsetMax = new Vector2(-16, -16);
            Set(actions, 0, 1, 1, 1);
            actions.offsetMin = new Vector2(14, -202);
            actions.offsetMax = new Vector2(-14, -108);
            Set(details, 0, 0, 1, 1);
            details.offsetMin = new Vector2(16, 16);
            details.offsetMax = new Vector2(-16, -216);

            const float buttonSize = 44;
            Set(ready, 0, 0, 1, 0);
            ready.offsetMin = new Vector2(16, 16);
            ready.offsetMax = new Vector2(-16 - buttonSize - 12, 16 + buttonSize);
            controls.anchorMin = Vector2.right;
            controls.anchorMax = Vector2.right;
            controls.pivot = Vector2.right;
            controls.sizeDelta = Vector2.one * buttonSize;
            controls.anchoredPosition = new Vector2(-16, 16);
        }

        private static void RosterCard(RectTransform rect, float left, float width)
        {
            Set(rect, 0, 0, 0, 1);
            rect.offsetMin = new Vector2(left, 0);
            rect.offsetMax = new Vector2(left + width, 0);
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
