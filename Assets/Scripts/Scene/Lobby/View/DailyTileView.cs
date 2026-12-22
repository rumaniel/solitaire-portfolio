using Component.Helpers;
using Model.Stats;
using R3;
using Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Scene.Lobby.View
{
    public class DailyTileView : MonoBehaviour
    {
        public enum DailyState
        {
            NotStarted,
            InProgress,
            Completed,
        }

        [Header("References")]
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text dateText;
        [Tooltip("The status line's event. It needs the variables 'time' (string), 'score' and 'moves' (int).")]
        [SerializeField] private LocalizeStringEvent statusLocalizer;
        [SerializeField] private TMP_Text streakText;
        [SerializeField] private LocalizeStringEvent streakLocalizer;

        [Header("Status Strings")]
        [SerializeField] private LocalizedString notStartedStatus;
        [SerializeField] private LocalizedString inProgressStatus;
        [SerializeField] private LocalizedString inProgressTimedStatus;
        [SerializeField] private LocalizedString completedStatus;
        [SerializeField] private LocalizedString completedRecordStatus;

        private readonly Subject<Unit> clickSubject = new();

        public Observable<Unit> OnClickObservable => clickSubject;

        private void Awake()
        {
            button?.OnClickAsObservable().Subscribe(clickSubject.OnNext).AddTo(this);
        }

        private void OnDestroy()
        {
            clickSubject.Dispose();
        }

        public void Apply(DailyState state, string dateLabel, int currentStreak,
            DailyRecord completedRecord = null, float elapsedSeconds = -1f)
        {
            if (dateText != null)
                dateText.text = dateLabel ?? string.Empty;

            if (streakLocalizer != null)
            {
                bool hasStreak = currentStreak > 0;
                streakLocalizer.gameObject.SetActive(hasStreak);
                if (hasStreak) streakLocalizer.SetIntVar("count", currentStreak);
            }
            else if (streakText != null)
            {
                // Fallback: English-only when localizer is unwired.
                bool hasStreak = currentStreak > 0;
                streakText.gameObject.SetActive(hasStreak);
                if (hasStreak) streakText.SetText("Streak: {0} day", currentStreak);
            }

            if (statusLocalizer != null)
                ApplyStatus(state, completedRecord, elapsedSeconds);

            if (button != null)
                button.interactable = true;
        }

        private void ApplyStatus(DailyState state, DailyRecord completedRecord, float elapsedSeconds)
        {
            switch (state)
            {
                case DailyState.NotStarted:
                    ShowStatus(notStartedStatus);
                    break;
                case DailyState.InProgress when elapsedSeconds >= 0f:
                    statusLocalizer.SetStringVar("time", TimeFormatHelper.Format(elapsedSeconds));
                    ShowStatus(inProgressTimedStatus);
                    break;
                case DailyState.InProgress:
                    ShowStatus(inProgressStatus);
                    break;
                case DailyState.Completed when completedRecord != null:
                    statusLocalizer.SetIntVar("score", completedRecord.Score);
                    statusLocalizer.SetIntVar("moves", completedRecord.MoveCount);
                    statusLocalizer.SetStringVar("time", TimeFormatHelper.Format(completedRecord.ElapsedSeconds));
                    ShowStatus(completedRecordStatus);
                    break;
                case DailyState.Completed:
                    ShowStatus(completedStatus);
                    break;
            }

            // The event is saved switched off: enabled from the start it would show its own first string until this call.
            statusLocalizer.enabled = true;
        }

        /// <summary>Switches the status line to another string. SetReference keeps the event's variables; assigning a new StringReference would drop them.</summary>
        private void ShowStatus(LocalizedString status)
        {
            statusLocalizer.StringReference.SetReference(status.TableReference, status.TableEntryReference);
        }
    }
}
