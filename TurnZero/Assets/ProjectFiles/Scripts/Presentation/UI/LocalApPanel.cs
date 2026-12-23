using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalApPanel : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text availableText;
        [SerializeField]
        private TMP_Text reservedText;
        [SerializeField]
        private TMP_Text maximumText;
        [SerializeField]
        private TMP_Text inventoryText;
        [SerializeField]
        private TMP_Text headingText;
        [SerializeField]
        private Image[] authoredPips;
        [SerializeField]
        private GridLayoutGroup grid;
        [SerializeField]
        private Image pipPrefab;
        [SerializeField]
        private Image materialIcon;
        [SerializeField]
        private Button materialButton;
        [SerializeField]
        private GridLayoutGroup inventoryGrid;
        private List<Image> pips;
        private BattleView lastView;
        private int lastMaximum;
        private Vector2 lastSize;
        private Coroutine rewardFlash;
        private BattleSession session;

        public void Bind(BattleSession value)
        {
            if (session != null)
            {
                materialButton.onClick.RemoveListener(session.Events.OpenCraftMenu);
            }
            session = value;
            materialButton.onClick.AddListener(session.Events.OpenCraftMenu);
        }

        public void Render(BattleView view, int maximum)
        {
            lastView = view;
            lastMaximum = maximum;
            lastSize = ((RectTransform)transform).rect.size;
            if ((view.Phase == BattlePhase.BasePlacement || view.Phase == BattlePhase.Setup) && rewardFlash != null)
            {
                StopCoroutine(rewardFlash);
                rewardFlash = null;
            }
            if (pips == null)
            {
                pips = new List<Image>(authoredPips);
            }
            if (pips.Count != maximum)
            {
                foreach (Image pip in pips)
                {
                    Destroy(pip.gameObject);
                }
                pips.Clear();
                for (int i = 0; i < maximum; i++)
                {
                    pips.Add(Instantiate(pipPrefab, grid.transform));
                }
            }

            RefreshPipLayout();
            RectTransform inventoryRect = (RectTransform)inventoryGrid.transform;
            float inventorySide = Mathf.Max(2, Mathf.Min((inventoryRect.rect.width - inventoryGrid.spacing.x * 3) / 4,
                (inventoryRect.rect.height - inventoryGrid.spacing.y) / 2));
            inventoryGrid.cellSize = new Vector2(inventorySide, inventorySide);
            int available = view.AP - view.ReservedAP;
            availableText.text = available.ToString();
            reservedText.text = view.ReservedAP.ToString();
            maximumText.text = GameText.Get("ui.ap_capacity", maximum);
            inventoryText.text = view.Materials > 0 ? view.Materials.ToString() : "";
            materialIcon.enabled = view.Materials > 0;
            materialButton.interactable = session.Selected != null && session.Selected.Owner == view.Player &&
                session.Selected.Alive && view.Phase == BattlePhase.Planning && !view.Ready && !session.Running && view.Materials > 0;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].color = i < available
                    ? LocalUiPalette.Ally
                    : i < view.AP ? LocalUiPalette.Reserved : LocalUiPalette.Empty;
            }
            if (rewardFlash == null)
            {
                headingText.text = "";
            }
        }

        public void RefreshPipLayout()
        {
            const int groupSize = 5;
            const float extraGroupGap = 3;
            IReadOnlyList<Image> slots = pips;
            if (slots == null)
            {
                slots = authoredPips;
            }

            RectTransform rect = (RectTransform)grid.transform;
            int columns = Mathf.Max(1, slots.Count);
            int groups = (columns - 1) / groupSize;
            float width = Mathf.Max(2, (rect.rect.width - grid.spacing.x * (columns - 1) - extraGroupGap * groups) / columns);
            grid.enabled = false;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2(width, rect.rect.height);
            for (int i = 0; i < slots.Count; i++)
            {
                RectTransform pip = slots[i].rectTransform;
                pip.anchorMin = new Vector2(0, 0.5f);
                pip.anchorMax = pip.anchorMin;
                pip.pivot = new Vector2(0, 0.5f);
                pip.sizeDelta = grid.cellSize;
                pip.anchoredPosition = new Vector2(i * (width + grid.spacing.x) + i / groupSize * extraGroupGap, 0);
            }
        }

        public void FlashReward(int amount)
        {
            if (rewardFlash != null)
            {
                StopCoroutine(rewardFlash);
            }
            rewardFlash = StartCoroutine(Reward(amount));
        }

        private IEnumerator Reward(int amount)
        {
            headingText.text = amount > 0 ? $"+{amount} AP" : GameText.Get("ui.ap_cap");
            for (float elapsed = 0; elapsed < 0.7f; elapsed += Time.unscaledDeltaTime)
            {
                headingText.color = Color.Lerp(Color.white, new Color(1, 0.72f, 0.2f), Mathf.PingPong(elapsed * 4, 1));
                yield return null;
            }
            headingText.text = "";
            headingText.color = Color.white;
            rewardFlash = null;
        }

        private void LateUpdate()
        {
            if (lastView != null && lastSize != ((RectTransform)transform).rect.size)
            {
                Render(lastView, lastMaximum);
            }
        }

        private void OnDestroy()
        {
            if (session != null)
            {
                materialButton.onClick.RemoveListener(session.Events.OpenCraftMenu);
            }
        }
    }
}
