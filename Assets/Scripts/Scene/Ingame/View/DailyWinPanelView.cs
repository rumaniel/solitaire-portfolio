using Component.Celebration;
using Component.Helpers;
using Model.Stats;
using R3;
using Service.DailyService;
using Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Scene.Ingame.View
{
    /// <summary>
    /// Daily-specific victory overlay. Shows the deal's number, the run (time, moves, undos, deck passes), the
    /// streak and the reveal map; the share text itself is only copied or posted. Copy/Twitter/Lobby buttons are
    /// fixed — add more by extending this view (no runtime button factory).
    /// </summary>
    public class DailyWinPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text timeValueText;
        [SerializeField] private TMP_Text moveValueText;
        [SerializeField] private TMP_Text undoValueText;
        [SerializeField] private TMP_Text deckValueText;
        [SerializeField] private GameObject undoCell;
        [SerializeField] private GameObject deckCell;
        [SerializeField] private GameObject revealMapBox;
        [SerializeField] private RevealMapView revealMap;
        [SerializeField] private TMP_Text streakValueText;
        [SerializeField] private LocalizeStringEvent streakLocalizer;
        [SerializeField] private Button copyButton;
        [SerializeField] private Button twitterButton;
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button reminderButton;
        [SerializeField] private PanelEntrance entrance;

        private readonly Subject<Unit> onCopySubject = new();
        private readonly Subject<Unit> onTwitterSubject = new();
        private readonly Subject<Unit> onLobbySubject = new();
        private readonly Subject<Unit> onReminderSubject = new();

        public Observable<Unit> OnCopyObservable => onCopySubject;
        public Observable<Unit> OnTwitterObservable => onTwitterSubject;
        public Observable<Unit> OnLobbyObservable => onLobbySubject;
        public Observable<Unit> OnReminderObservable => onReminderSubject;

        /// <summary>Last rendered share text — Presenter reads this when handling copy/twitter.</summary>
        public string ShareText { get; private set; }

        private void Awake()
        {
            copyButton?.OnClickAsObservable().Subscribe(onCopySubject.OnNext).AddTo(this);
            twitterButton?.OnClickAsObservable().Subscribe(onTwitterSubject.OnNext).AddTo(this);
            lobbyButton?.OnClickAsObservable().Subscribe(onLobbySubject.OnNext).AddTo(this);
            reminderButton?.OnClickAsObservable().Subscribe(onReminderSubject.OnNext).AddTo(this);
        }

        /// <summary>Invoked by BackButtonLayer to return to lobby. Ignored while the panel is opening: that press was still meant for the show.</summary>
        public void TriggerLobby()
        {
            if ((entrance != null) && entrance.IsOpening) return;
            onLobbySubject.OnNext(Unit.Default);
        }

        /// <param name="trace">Null for a day recorded before traces existed: the undo and deck cells and the map
        /// are hidden, since their values are unknown.</param>
        public void Show(int puzzleNumber, int moves, float elapsedSeconds, RunTrace trace, int streak, string shareText)
        {
            ShareText = shareText;
            if (numberText != null) numberText.SetText("#{0}", puzzleNumber);
            if (moveValueText != null) moveValueText.SetText("{0}", moves);
            if (timeValueText != null) timeValueText.text = TimeFormatHelper.Format(elapsedSeconds);

            bool traced = trace != null;
            if (undoCell != null) undoCell.SetActive(traced);
            if (deckCell != null) deckCell.SetActive(traced);
            if (revealMapBox != null) revealMapBox.SetActive(traced);
            if (traced)
            {
                if (undoValueText != null) undoValueText.SetText("{0}", trace.UndoCount);
                if (deckValueText != null) deckValueText.SetText("{0}", DailyShareTextBuilder.DeckPasses(trace));
                if (revealMap != null) revealMap.Show(RevealGrid.Rows(trace, moves));
            }
            if (streakLocalizer != null)
            {
                streakLocalizer.SetIntVar("count", streak);
            }
            else if (streakValueText != null)
            {
                // Fallback: English-only, no plural.
                streakValueText.SetText("Streak: {0} day", streak);
            }
            if (panel != null) panel.SetActive(true);
        }

        /// <summary>Shows or hides the "remind me tomorrow" button; hidden, it takes no room in the card.</summary>
        public void SetReminderOffered(bool offered)
        {
            if (reminderButton != null) reminderButton.gameObject.SetActive(offered);
        }

        /// <summary>Opens the shown panel with the movement that follows a win show. The Lobby does not call this.</summary>
        public void PlayEntrance() => entrance.Play(emblemLands: false);

        public void Hide()
        {
            if (entrance != null) entrance.Settle();
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            onCopySubject?.Dispose();
            onTwitterSubject?.Dispose();
            onLobbySubject?.Dispose();
            onReminderSubject?.Dispose();
        }
    }
}
