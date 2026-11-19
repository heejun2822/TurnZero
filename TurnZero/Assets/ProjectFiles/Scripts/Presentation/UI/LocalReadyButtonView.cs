using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalReadyButtonView : MonoBehaviour
    {
        [SerializeField]
        private Button readyButton;
        [SerializeField]
        private TMP_Text readyLabel;

        private BattleSession session;
        private LocalBattleCamera cameraRig;

        public void Bind(BattleSession value, LocalBattleCamera camera)
        {
            Unbind();
            session = value;
            cameraRig = camera;
            readyButton.onClick.AddListener(Click);
        }

        public void Render(BattleView view)
        {
            bool autoCamera = cameraRig.CanResumeAuto;
            readyLabel.text = autoCamera ? "AUTO CAMERA   /   C" : view.Ready ? "UNREADY   /   ENTER" : "READY   /   ENTER";
            readyButton.interactable = autoCamera || view.Phase == BattlePhase.Planning && !session.Running;
        }

        private void Click()
        {
            if (cameraRig.CanResumeAuto)
            {
                cameraRig.ResumeAuto();
            }
            else
            {
                session.Events.Ready();
            }
        }

        private void Unbind()
        {
            if (session == null)
            {
                return;
            }

            if (readyButton != null)
            {
                readyButton.onClick.RemoveListener(Click);
            }
            session = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
