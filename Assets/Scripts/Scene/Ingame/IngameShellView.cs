using System;
using System.Collections.Generic;
using System.Threading;
using Component.Card;
using Component.Celebration;
using Component.CodeInput;
using Component.Settings;
using Cysharp.Threading.Tasks;
using Data.Audio;
using Data.Card;
using Model.Game;
using Model.Stats;
using R3;
using Scene.Ingame.View;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using NaughtyAttributes;

namespace Scene.Ingame
{
    public class IngameShellView : MonoBehaviour
    {
        [Header("Views")]
        [SerializeField] private IngameHudView hudView;
        [SerializeField] private WinPanelView winPanelView;
        [SerializeField] private DailyWinPanelView dailyWinPanelView;
        [SerializeField] private DailyReminderPromptView dailyReminderPromptView;
        [SerializeField] private StatsPanelView statsPanelView;
        [SerializeField] private CodeInputView codeInputView;
        [SerializeField] private StuckPanelView stuckPanelView;
        [SerializeField] private PausePanelView pausePanelView;
        [SerializeField] private SettingPanelView settingPanelView;
        [SerializeField] private ToastView toastView;
        [SerializeField, Required] private WinCelebrationStage winStage;

        [Header("Input")]
        [SerializeField] private GameObject inputBlocker;

        [Header("Toolbar")]
        [SerializeField, Required] private CanvasGroup undoButtonGroup;

        [Header("Deal Loading")]
        [SerializeField] private GameObject dealLoadingOverlay;
        [SerializeField] private GameObject cardTableRoot;

        [Header("Localized Strings")]
        [SerializeField] private LocalizedString toastCopied;
        [SerializeField] private LocalizedString toastAchievementUnlocked;
        [SerializeField] private LocalizedString errorCodeInvalid;
        [SerializeField] private LocalizedString toastUpdateApp;

        public LocalizedString ToastCopied => toastCopied;
        public LocalizedString ToastAchievementUnlocked => toastAchievementUnlocked;
        public LocalizedString ErrorCodeInvalid => errorCodeInvalid;
        public LocalizedString ToastUpdateApp => toastUpdateApp;

        [Header("Events")]
        [SerializeField] public UnityEvent OnWin;

        private const float UnavailableUndoAlpha = 0.35f;

        private readonly Subject<Unit> onRefreshEventsSubject = new Subject<Unit>();
        private readonly Subject<Unit> onUndoSubject = new Subject<Unit>();
        private readonly Subject<Unit> onNewGameSubject = new Subject<Unit>();
        private readonly Subject<Unit> onPauseSubject = new Subject<Unit>();
        private readonly Subject<bool> onApplicationPauseSubject = new Subject<bool>();
        private readonly Subject<Unit> onStatsSubject = new Subject<Unit>();
        private readonly Subject<Unit> onHintSubject = new Subject<Unit>();
        private readonly Subject<string> onPanelSoundSubject = new Subject<string>();

        public Observable<Unit> OnRefreshEventsObservable() => onRefreshEventsSubject;
        public Observable<Unit> OnUndoObservable() => onUndoSubject;
        public Observable<Unit> OnNewGameObservable() => onNewGameSubject;
        public Observable<Unit> OnPauseObservable() => onPauseSubject;
        public Observable<bool> OnApplicationPauseObservable() => onApplicationPauseSubject;
        public Observable<Unit> OnStatsObservable() => onStatsSubject;
        public Observable<Unit> OnHintObservable() => onHintSubject;

        /// <summary>Keys of the sounds a win show and the panel after it make, as they are due.</summary>
        public Observable<string> OnWinSoundObservable() => Observable.Merge(winStage.OnSound, onPanelSoundSubject);

        [Button("Refresh Events")]
        public void RefreshEvents()
        {
            Debug.Log("Refreshing event Button");
            onRefreshEventsSubject.OnNext(Unit.Default);
        }

        [Button("Undo")]
        public void Undo()
        {
            onUndoSubject.OnNext(Unit.Default);
        }

        [Button("New Game")]
        public void NewGame()
        {
            onNewGameSubject.OnNext(Unit.Default);
        }

        [Button("Pause")]
        public void Pause()
        {
            onPauseSubject.OnNext(Unit.Default);
        }

        [Button("Stats")]
        public void Stats()
        {
            onStatsSubject.OnNext(Unit.Default);
        }

        [Button("Hint")]
        public void Hint()
        {
            onHintSubject.OnNext(Unit.Default);
        }

        public void TriggerWin()
        {
            SetInputBlocker(true);
            OnWin?.Invoke();
        }

        /// <summary>Skins the cards of the win shows.</summary>
        public void ApplySpriteSet(CardSpriteSet spriteSet) => winStage.ApplySpriteSet(spriteSet);

        /// <summary>
        /// Plays a win show and opens the result panel over its last picture. A cancel takes the show down at once and
        /// opens nothing.
        /// </summary>
        /// <param name="foundationPiles">The finished foundations, bottom cards first; empty for a board game.</param>
        /// <param name="openPanel">Yields the call that opens the panel once its content is ready, or null when there is nothing to open.</param>
        public async UniTask CelebrateWinAsync(WinShowKind show, IReadOnlyList<IReadOnlyList<UICard>> foundationPiles,
            UniTask<Action> openPanel, CancellationToken ct)
        {
            try
            {
                // Back opens Pause even while auto-complete plays the last moves; the show waits under it.
                await UniTask.WaitWhile(() => pausePanelView.IsOpen, cancellationToken: ct);
                await PlayShowAsync(show, foundationPiles, ct);

                var open = await openPanel.AttachExternalCancellation(ct);
                if (open == null) return;

                open();
                onPanelSoundSubject.OnNext(AudioCatalog.Win.PanelOpen);
                await winStage.LiftAsync(ct);
            }
            catch (OperationCanceledException) { }
            finally
            {
                winStage.Clear();
            }
        }

        /// <summary>A show that fails is logged and over, so it cannot cost the player the result panel.</summary>
        private async UniTask PlayShowAsync(WinShowKind show, IReadOnlyList<IReadOnlyList<UICard>> foundationPiles, CancellationToken ct)
        {
            try
            {
                await winStage.PlayAsync(show, foundationPiles, ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Debug.LogException(e);
            }
        }

        public void SetInputBlocker(bool active)
        {
            if (inputBlocker != null) inputBlocker.SetActive(active);
        }

        /// <summary>Dims the Undo button and stops it reacting to taps while there is nothing to undo.</summary>
        public void SetUndoAvailable(bool available)
        {
            undoButtonGroup.interactable = available;
            undoButtonGroup.alpha = available ? 1f : UnavailableUndoAlpha;
        }

        public void ShowDealLoading()
        {
            if (dealLoadingOverlay != null) dealLoadingOverlay.SetActive(true);
        }

        public void HideDealLoading()
        {
            if (dealLoadingOverlay != null) dealLoadingOverlay.SetActive(false);
        }

        /// <summary>Shows or hides the card-table root. The merged Ingame scene hosts card and board roots side by side; the presenter that claims the current game type switches roots.</summary>
        public void SetCardTableActive(bool active)
        {
            if (cardTableRoot != null) cardTableRoot.SetActive(active);
        }

        // --- HUD ---

        public void UpdateHudScore(int score) => hudView.SetScore(score);
        public void UpdateHudMoves(int moves) => hudView.SetMoves(moves);
        public void UpdateHudTime(float seconds) => hudView.SetTime(seconds);
        public void ResetHud() => hudView.ResetDisplay();

        // --- Win Panel ---

        /// <param name="shareText">Empty for a game that cannot be challenged; the code and share buttons are then hidden.</param>
        public void ShowWinPanel(int score, int moves, float elapsedSeconds, string gameCode, string shareText)
        {
            winPanelView.Show(score, moves, elapsedSeconds, gameCode, shareText);
            winPanelView.PlayEntrance(winStage.HeldEmblem);
            winStage.HandOverEmblem();
        }

        public void HideWinPanel()
        {
            SetInputBlocker(false);
            winPanelView.Hide();
        }

        /// <summary>Last rendered challenge share text. Used when handling copy/twitter.</summary>
        public string WinShareText => winPanelView != null ? winPanelView.ShareText : string.Empty;

        public Observable<Unit> OnWinCopyObservable()
            => winPanelView != null ? winPanelView.OnCopyObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnWinTwitterObservable()
            => winPanelView != null ? winPanelView.OnTwitterObservable : Observable.Empty<Unit>();

        // --- Pause Panel ---

        public void ShowPausePanel() => pausePanelView?.Show();
        public void HidePausePanel() => pausePanelView?.Hide();

        public Observable<Unit> OnPauseToGameObservable()
            => pausePanelView != null ? pausePanelView.OnToGameObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnPauseNewGameObservable()
            => pausePanelView != null ? pausePanelView.OnNewGameObservable : Observable.Empty<Unit>();

        /// <summary>
        /// Emitted when the user taps "Restart" on the Pause panel. Distinct
        /// from <see cref="OnPauseNewGameObservable"/> — Restart re-deals
        /// with the current seed, New Game rolls a fresh random deal.
        /// </summary>
        public Observable<Unit> OnPauseRestartObservable()
            => pausePanelView != null ? pausePanelView.OnRestartObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnPauseLobbyObservable()
            => pausePanelView != null ? pausePanelView.OnLobbyObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnPausePlayWithCodeObservable()
            => pausePanelView != null ? pausePanelView.OnPlayWithCodeObservable : Observable.Empty<Unit>();

        // --- Setting Panel ---

        /// <summary>
        /// Invoked from the Bottom Panel "Setting" Button via UnityEvent.
        /// Public + <see cref="UnityEngine.UI.Button"/> so Inspector can wire it directly.
        /// </summary>
        [Button("Show Setting Panel")]
        public void ShowSettingPanel() => settingPanelView?.Show();

        public void HideSettingPanel() => settingPanelView?.Hide();

        // --- Win Panel Lobby ---

        public Observable<Unit> OnWinLobbyObservable()
            => winPanelView != null ? winPanelView.OnLobbyObservable : Observable.Empty<Unit>();

        // --- Daily Win Panel ---

        public void ShowDailyWinPanel(int puzzleNumber, int moves, float elapsedSeconds, RunTrace trace, int streak, string shareText)
        {
            SetInputBlocker(true);
            dailyWinPanelView.Show(puzzleNumber, moves, elapsedSeconds, trace, streak, shareText);
            dailyWinPanelView.PlayEntrance();
        }

        public void HideDailyWinPanel()
        {
            SetInputBlocker(false);
            dailyWinPanelView?.Hide();
        }

        /// <summary>Last rendered Daily share text. Used by Presenter when handling copy/twitter.</summary>
        public string DailyShareText => dailyWinPanelView != null ? dailyWinPanelView.ShareText : string.Empty;

        public Observable<Unit> OnDailyCopyObservable()
            => dailyWinPanelView != null ? dailyWinPanelView.OnCopyObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnDailyTwitterObservable()
            => dailyWinPanelView != null ? dailyWinPanelView.OnTwitterObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnDailyWinLobbyObservable()
            => dailyWinPanelView != null ? dailyWinPanelView.OnLobbyObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnDailyReminderObservable()
            => dailyWinPanelView != null ? dailyWinPanelView.OnReminderObservable : Observable.Empty<Unit>();

        public void SetDailyReminderOffered(bool offered) => dailyWinPanelView?.SetReminderOffered(offered);

        // --- Daily Reminder Prompt ---

        public void ShowDailyReminderPrompt(string previewTitle, string previewBody)
            => dailyReminderPromptView?.Show(previewTitle, previewBody);

        public void HideDailyReminderPrompt() => dailyReminderPromptView?.Hide();

        public Observable<Unit> OnDailyReminderAcceptObservable()
            => dailyReminderPromptView != null ? dailyReminderPromptView.OnAcceptObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnDailyReminderLaterObservable()
            => dailyReminderPromptView != null ? dailyReminderPromptView.OnLaterObservable : Observable.Empty<Unit>();

        // --- Toast ---

        /// <summary>
        /// Enqueues a transient toast message. Safe to call concurrently —
        /// <see cref="ToastView"/> uses a FIFO queue. No-op if toastView is unwired.
        /// </summary>
        public void ShowToast(string message, float? durationSeconds = null)
            => toastView?.Show(message, durationSeconds);

        // --- Code Input ---

        public void ShowCodeInput(string prefill = "") => codeInputView?.Show(prefill);
        public void HideCodeInput() => codeInputView?.Hide();
        public void ShowCodeInputError(string message) => codeInputView?.ShowError(message);

        public Observable<string> OnPlayWithCodeObservable()
            => codeInputView != null ? codeInputView.OnPlayWithCodeObservable : Observable.Empty<string>();

        // --- Stuck Panel ---

        public void ShowStuckPanel(bool canUndo) => stuckPanelView?.Show(canUndo);
        public void HideStuckPanel() => stuckPanelView?.Hide();

        public Observable<Unit> OnStuckNewGameObservable()
            => stuckPanelView != null ? stuckPanelView.OnNewGameObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnStuckRestartObservable()
            => stuckPanelView != null ? stuckPanelView.OnRestartObservable : Observable.Empty<Unit>();

        public Observable<Unit> OnStuckUndoObservable()
            => stuckPanelView != null ? stuckPanelView.OnUndoObservable : Observable.Empty<Unit>();

        // --- Stats Panel ---

        public void ShowStatsPanel(LifetimeStats stats) => statsPanelView.Show(stats);
        public void HideStatsPanel() => statsPanelView.Hide();

        private void OnApplicationPause(bool pauseStatus)
        {
            onApplicationPauseSubject.OnNext(pauseStatus);
        }

        private void OnDestroy()
        {
            onRefreshEventsSubject?.Dispose();
            onUndoSubject?.Dispose();
            onNewGameSubject?.Dispose();
            onPauseSubject?.Dispose();
            onApplicationPauseSubject?.Dispose();
            onStatsSubject?.Dispose();
            onHintSubject?.Dispose();
            onPanelSoundSubject?.Dispose();
        }
    }
}
