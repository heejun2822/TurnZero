using UnityEngine;

namespace TurnZero
{
    public sealed class LocalBattleHud : MonoBehaviour
    {
        [SerializeField]
        private LocalMatchHeaderView header;
        [SerializeField]
        private LocalTurnTimerView timer;
        [SerializeField]
        private LocalBattleMessageView messages;
        [SerializeField]
        private LocalSelectionView selection;
        [SerializeField]
        private LocalActionButtonsView actions;
        [SerializeField]
        private LocalActionDetailsView details;
        [SerializeField]
        private LocalEquipmentView equipment;
        [SerializeField]
        private LocalEquipmentConfirmationView confirmation;
        [SerializeField]
        private LocalBattleToolbarView toolbar;
        [SerializeField]
        private LocalReadyButtonView ready;
        [SerializeField]
        private LocalBattleHelpView help;
        [SerializeField]
        private LocalBattleResultView result;
        [SerializeField]
        private LocalTurnBannerView banner;
        [SerializeField]
        private LocalRosterCard[] cards;
        [SerializeField]
        private LocalApPanel apPanel;
        [SerializeField]
        private GameObject commandPanel;
        [SerializeField]
        private LocalBaseStatusView[] bases;
        [SerializeField]
        private LocalOrderMarkersView orderMarkers;
        private BattleSession session;

        public void Bind(BattleSession value, LocalBattleCamera cameraRig)
        {
            if (session != null)
            {
                session.Events.Changed -= Render;
                session.Events.CueRequested -= Cue;
            }

            session = value;
            header.Bind(value);
            timer.Bind(value);
            messages.Bind(value);
            selection.Bind(value);
            actions.Bind(value);
            details.Bind(value);
            equipment.Bind(value);
            confirmation.Bind(value);
            toolbar.Bind(value);
            ready.Bind(value, cameraRig);
            help.Bind(value);
            result.Bind(value);
            banner.Bind(value);
            apPanel.Bind(value);
            orderMarkers.Bind(value);

            foreach (LocalBaseStatusView home in bases)
            {
                home.Bind(value);
            }

            foreach (LocalRosterCard card in cards)
            {
                card.Bind(value);
            }

            session.Events.Changed += Render;
            session.Events.CueRequested += Cue;
        }

        private void Render()
        {
            BattleView view = session.View;
            commandPanel.SetActive(session.SelectedId != 0 && view.Phase != BattlePhase.Setup &&
                view.Phase != BattlePhase.BasePlacement && view.Phase != BattlePhase.UnitPlacement);

            header.Render(view);
            timer.Render(view);
            messages.Render();
            selection.Render(view);
            actions.Render(view);
            details.Render(view);
            equipment.Render(view);
            confirmation.Render(view);
            toolbar.Render(view);
            ready.Render(view);
            help.Render();
            result.Render(view);
            banner.Render(view);

            foreach (LocalRosterCard card in cards)
            {
                card.Render(view);
            }

            apPanel.Render(view, session.Rules.MaximumAP);
            orderMarkers.Render(view);

            foreach (LocalBaseStatusView home in bases)
            {
                home.Render(view);
            }
        }

        private void Cue(BattleCue cue)
        {
            if (cue.Kind == CueKind.Reward && cue.Owner == session.Player)
            {
                apPanel.FlashReward(cue.APDelta);
            }

            messages.Render();
        }

        private void OnDestroy()
        {
            if (session != null)
            {
                session.Events.Changed -= Render;
                session.Events.CueRequested -= Cue;
            }
        }
    }
}
