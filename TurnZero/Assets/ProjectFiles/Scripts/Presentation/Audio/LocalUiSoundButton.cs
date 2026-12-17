using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    [RequireComponent(typeof(Button))]
    public sealed class LocalUiSoundButton : MonoBehaviour
    {
        [SerializeField]
        private LocalSoundPlayer player;
        private Button button;

        private void OnEnable()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(Click);
        }

        private void Click()
        {
            if (button.interactable && player != null)
            {
                player.RequestClick();
            }
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(Click);
        }
    }
}
