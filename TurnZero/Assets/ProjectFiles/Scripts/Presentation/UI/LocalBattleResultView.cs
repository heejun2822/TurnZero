using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalBattleResultView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text resultText;
        [SerializeField]
        private Button rematchButton;

        private BattleSession session;

        public void Bind(BattleSession value)
        {
            Unbind();
            session = value;
            rematchButton.onClick.AddListener(session.Events.Lobby);
        }

        public void Render(BattleView view)
        {
            bool finished = view.Phase == BattlePhase.Finished;

            gameObject.SetActive(finished);

            if (finished)
            {
                resultText.text = view.Winner == BattleWinner.Draw
                    ? GameText.Get("ui.draw")
                    : GameText.Get("ui.win", view.Winner == BattleWinner.PlayerOne ? 1 : 2, view.Turn);
            }
        }

        private void Unbind()
        {
            if (session == null)
            {
                return;
            }

            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveListener(session.Events.Lobby);
            }
            session = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
