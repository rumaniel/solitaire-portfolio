using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using Data.Audio;
using Gateway.Snapshot;
using Model.App;
using Model.Game;
using R3;
using Scene.Lobby.View;
using Scene.Shared;
using Service.AchievementService;
using Service.AudioService;
using Service.ClipboardService;
using Service.DailyService;
using Service.DeepLinkService;
using Service.GameService;
using Service.LocalizationService;
using Service.RouteService;
using Service.ShareService;
using Service.StatsService;
using Shared;
using UnityEngine;
using UnityEngine.Localization;
using VContainer;
using VContainer.Unity;

namespace Scene.Lobby
{
    public class LobbyPresenter : IStartable, IDisposable
    {
        [Inject] private LobbyComponent Component { get; set; }
        [Inject] private IGameSnapshotRepository SnapshotRepository { get; set; }
        [Inject] private IBoardSnapshotRepository BoardSnapshotRepository { get; set; }
        [Inject] private IRouteService RouteService { get; set; }
        [Inject] private IAudioService AudioService { get; set; }
        [Inject] private IDailyStatsService DailyStats { get; set; }
        [Inject] private IAppConfig AppConfig { get; set; }
        [Inject] private ILocalizationService LocalizationService { get; set; }
        [Inject] private IPlatformAchievementService PlatformAchievementService { get; set; }
        [Inject] private PlatformAchievementMirror AchievementMirror { get; set; }
        [Inject] private IDeepLinkService DeepLinks { get; set; }
        [Inject] private IClipboardService ClipboardService { get; set; }

        private readonly CompositeDisposable disposable = new();
        // Presence = a resumable save exists for that key; value = its elapsed seconds (for the badge).
        // Type-agnostic so board and card saves share one path.
        private readonly Dictionary<SnapshotKey, float> snapshotElapsed = new();
        private readonly List<SnapshotKey> playableKeys = new();

        // A UniTask takes one awaiter at a time; the tile tap and shared deals can wait on the scan together.
        private readonly UniTaskCompletionSource snapshotsLoaded = new();
        private bool dialogOpen;
        private PendingLink askedDeal;
        private GameSnapshot dailySnapshot;

        private static readonly SnapshotKey DailySnapshotKey =
            new SnapshotKey(GameType.Klondike, 1, GameRouteParams.ModeDaily);

        public void Start()
        {
            Component.OnTileSelectedObservable
                .Subscribe(OnTileSelected)
                .AddTo(disposable);

            Component.OnDailyTileSelectedObservable
                .Subscribe(_ => OnDailyTileSelected())
                .AddTo(disposable);

            DailyStats.OnStatsChanged
                .Subscribe(_ => RefreshDailyTile())
                .AddTo(disposable);

            Component.OnDailyResultsCopyObservable()
                .Subscribe(_ =>
                {
                    var text = Component.DailyResultsShareText;
                    if (string.IsNullOrEmpty(text)) return;
                    if (!ClipboardService.Copy(text)) return;
                    AudioService.Play(AudioCatalog.UI.Click);
                    ShowLocalizedToastAsync(Component.ToastCopied).Forget();
                })
                .AddTo(disposable);

            Component.OnDailyResultsTwitterObservable()
                .Subscribe(_ =>
                {
                    var text = Component.DailyResultsShareText;
                    if (string.IsNullOrEmpty(text)) return;
                    Application.OpenURL(ShareIntents.TwitterUrl(text));
                    AudioService.Play(AudioCatalog.UI.Click);
                })
                .AddTo(disposable);

            Component.OnDailyResultsCloseObservable()
                .Subscribe(_ =>
                {
                    Component.HideDailyResultsPanel();
                    AudioService.Play(AudioCatalog.UI.Click);
                })
                .AddTo(disposable);

            Component.OnSettingsRequestedObservable
                .Subscribe(_ =>
                {
                    AudioService.Play(AudioCatalog.UI.Click);
                    Component.ShowSettingPanel();
                })
                .AddTo(disposable);

            Component.OnAchievementsRequestedObservable
                .Subscribe(_ =>
                {
                    AudioService.Play(AudioCatalog.UI.Click);
                    ShowAchievementsAsync().Forget();
                })
                .AddTo(disposable);

            Component.OnPlayWithCodeRequestedObservable
                .Subscribe(_ =>
                {
                    AudioService.Play(AudioCatalog.UI.Click);
                    Component.ShowCodeInput(ClipboardService.ReadGameCodeOrEmpty());
                })
                .AddTo(disposable);

            Component.OnCodeSubmittedObservable
                .Subscribe(OnCodeSubmitted)
                .AddTo(disposable);

            Component.OnSharedDealDecisionObservable
                .Subscribe(OnSharedDealDecided)
                .AddTo(disposable);

            Component.OnSharedDealDismissObservable
                .Subscribe(_ => OnSharedDealDismissed())
                .AddTo(disposable);

            ScanSnapshotsAsync().Forget();

            // Pending replays its current value, so this also takes a link that came before the Lobby did.
            DeepLinks.Pending
                .Where(link => link != null)
                .Subscribe(_ => HandlePendingAsync().Forget())
                .AddTo(disposable);

            InitializeDailyTileAsync().Forget();
        }

        private async UniTaskVoid ScanSnapshotsAsync()
        {
            try
            {
                await LoadSnapshotsAsync();
            }
            finally
            {
                snapshotsLoaded.TrySetResult();
            }
        }

        private async UniTask LoadSnapshotsAsync()
        {
            snapshotElapsed.Clear();
            playableKeys.Clear();
            playableKeys.AddRange(Component.GetActiveSnapshotKeys());

            if (playableKeys.Count == 0)
            {
                Component.ApplySnapshots(snapshotElapsed);
                return;
            }

            var tasks = new UniTask<(SnapshotKey, float?)>[playableKeys.Count];
            for (int i = 0; i < playableKeys.Count; i++)
                tasks[i] = LoadOneAsync(playableKeys[i]);

            var results = await UniTask.WhenAll(tasks);
            foreach (var (key, elapsed) in results)
            {
                if (elapsed.HasValue)
                    snapshotElapsed[key] = elapsed.Value;
            }

            Component.ApplySnapshots(snapshotElapsed);
        }

        private async UniTask<(SnapshotKey key, float? elapsed)> LoadOneAsync(SnapshotKey key)
        {
            try
            {
                if (key.GameType.IsBoardMode())
                {
                    var board = await BoardSnapshotRepository.LoadAsync(key);
                    return (key, board?.Stats?.ElapsedSeconds);
                }

                var snapshot = await SnapshotRepository.LoadAsync(key);
                return (key, snapshot?.Stats?.ElapsedSeconds);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[Lobby] Failed to load snapshot for {key}: {ex.Message}");
                return (key, null);
            }
        }

        private async void OnTileSelected(TileSelection selection)
        {
            AudioService.Play(AudioCatalog.UI.Click);

            await snapshotsLoaded.Task;

            var key = new SnapshotKey(selection.GameType, selection.Variant);
            var query = BuildTileQuery(selection.GameType, selection.Variant, snapshotElapsed.ContainsKey(key));
            RouteService.NavigateAsync("Ingame", query).Forget();
        }

        private static Dictionary<string, string> BuildTileQuery(GameType gameType, int variant, bool continueSaved)
        {
            var variantString = variant.ToString(CultureInfo.InvariantCulture);
            var query = new Dictionary<string, string>
            {
                { GameRouteParams.GameType, gameType.ToString() },
                { GameRouteParams.Variant, variantString },
                { GameRouteParams.DrawCount, variantString },
            };

            if (continueSaved)
                query[GameRouteParams.Continue] = "true";

            return query;
        }

        private async UniTaskVoid InitializeDailyTileAsync()
        {
            try
            {
                await DailyStats.LoadAsync();

                // Resolve via the same frozen v2 chain so the expected seed matches what
                // IngamePresenter will produce — a plain DailySeed.For value would differ.
                var utcNowForResolve = DateTime.UtcNow;
                var expectedSeed = await SolverScheduler.ResolveDailyKlondikeDrawOneAsync(utcNowForResolve);
                var loaded = await SnapshotRepository.LoadAsync(DailySnapshotKey);
                if (loaded != null && loaded.Seed != expectedSeed)
                {
                    try
                    {
                        await SnapshotRepository.DeleteAsync(DailySnapshotKey);
                    }
                    catch (Exception deleteEx)
                    {
                        UnityEngine.Debug.LogWarning(
                            $"[Lobby] Failed to delete stale daily snapshot: {deleteEx.Message}");
                    }
                    loaded = null;
                }
                dailySnapshot = loaded;

                RefreshDailyTile();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[Lobby] Daily init failed: {ex.Message}");
            }
        }

        private void RefreshDailyTile()
        {
            var tile = Component.DailyTile;
            if (tile == null) return;

            var utcNow = DateTime.UtcNow;
            var state = ComputeDailyState(utcNow);
            var dateLabel = DailySeed.DateKey(utcNow);
            var streak = DailyStats.Stats?.CurrentStreak ?? 0;
            float elapsed = dailySnapshot?.Stats?.ElapsedSeconds ?? -1f;
            var record = state == DailyTileView.DailyState.Completed
                ? DailyStats.GetTodayRecord(utcNow) : null;
            tile.Apply(state, dateLabel, streak, record, elapsed);

            Component.PlaceDailyTile(state == DailyTileView.DailyState.Completed);
        }

        private DailyTileView.DailyState ComputeDailyState(DateTime utcNow)
        {
            if (DailyStats.IsCompletedToday(utcNow))
                return DailyTileView.DailyState.Completed;
            return dailySnapshot != null
                ? DailyTileView.DailyState.InProgress
                : DailyTileView.DailyState.NotStarted;
        }

        private void OnDailyTileSelected()
        {
            AudioService.Play(AudioCatalog.UI.Click);

            var utcNow = DateTime.UtcNow;
            if (DailyStats.IsCompletedToday(utcNow))
            {
                ShowDailyResultsPanel(utcNow);
                return;
            }

            var variantString = DailySnapshotKey.VariantId.ToString(CultureInfo.InvariantCulture);
            var query = new Dictionary<string, string>
            {
                { GameRouteParams.GameType, DailySnapshotKey.GameType.ToString() },
                { GameRouteParams.Variant, variantString },
                { GameRouteParams.DrawCount, variantString },
                { GameRouteParams.Mode, GameRouteParams.ModeDaily },
            };
            RouteService.NavigateAsync("Ingame", query).Forget();
        }

        private void ShowDailyResultsPanel(DateTime utcNow)
        {
            ShowDailyResultsPanelAsync(utcNow).Forget();
        }

        private async UniTaskVoid ShowDailyResultsPanelAsync(DateTime utcNow)
        {
            var record = DailyStats.GetTodayRecord(utcNow);
            if (record == null) return;

            var streak = DailyStats.Stats?.CurrentStreak ?? 0;
            var url = AppConfig?.DailyPlayUrl ?? string.Empty;

            var shareText = await DailyShareTextBuilder.BuildAsync(LocalizationService, record, streak, url);

            Component.ShowDailyResultsPanel(DailyPuzzle.Number(record.DateKey), record.MoveCount, record.ElapsedSeconds,
                record.Trace?.ToTrace(), streak, shareText);
        }

        private void OnCodeSubmitted(string code)
        {
            var result = GameCode.Decode(code?.Trim());
            if (result == null)
            {
                ShowLocalizedCodeInputErrorAsync().Forget();
                return;
            }

            var (gameType, variant, seed) = result.Value;
            Component.HideCodeInput();
            AudioService.Play(AudioCatalog.UI.Click);
            HandleCodeAsync(PendingLink.Deal(gameType, variant, seed, GameCode.Encode(gameType, variant, seed))).Forget();
        }

        private async UniTaskVoid HandlePendingAsync()
        {
            if (!await WaitUntilSettledAsync() || dialogOpen)
                return;

            var link = DeepLinks.Consume();
            if (link != null)
                HandleDeal(link);
        }

        private async UniTaskVoid HandleCodeAsync(PendingLink link)
        {
            if (!await WaitUntilSettledAsync() || dialogOpen)
                return;

            HandleDeal(link);
        }

        /// <returns>False when the Lobby closed while waiting.</returns>
        private async UniTask<bool> WaitUntilSettledAsync()
        {
            var lobbyClosed = Component.GetCancellationTokenOnDestroy();
            await snapshotsLoaded.Task;
            if (lobbyClosed.IsCancellationRequested)
                return false;

            try
            {
                // NavigateAsync drops a call made while another navigation is in flight, and the Lobby starts
                // before the navigation that brought it here has finished.
                // Polled rather than awaited on the observable: that continuation would run inside RouteService's
                // finally and start the next navigation before the previous one cleared its loading blocker.
                await UniTask.WaitUntil(() => !RouteService.IsNavigating.CurrentValue, cancellationToken: lobbyClosed);
            }
            catch (OperationCanceledException)
            {
                return false;
            }

            return true;
        }

        private void HandleDeal(PendingLink link)
        {
            switch (SharedDealDecision.Decide(link, playableKeys, snapshotElapsed))
            {
                case SharedDealAction.UpdateApp:
                    ShowLocalizedToastAsync(Component.ToastUpdateApp).Forget();
                    break;
                case SharedDealAction.StartNow:
                    StartDeal(link);
                    break;
                case SharedDealAction.Ask:
                    AskAboutSavedGameAsync(link).Forget();
                    break;
            }
        }

        private void StartDeal(PendingLink link)
        {
            RouteService.NavigateAsync("Ingame", GameRouteParams.ForDeal(link.GameType, link.Variant, link.Seed)).Forget();
        }

        private async UniTaskVoid AskAboutSavedGameAsync(PendingLink link)
        {
            // The Lobby tile names break the line between the game and its variant; the prompt names it inline.
            var gameName = await LocalizationService.GetStringAsync(ChallengeShareTextBuilder.UiTable,
                ChallengeShareTextBuilder.GameNameKey(link.GameType, link.Variant));
            var elapsed = snapshotElapsed[new SnapshotKey(link.GameType, link.Variant)];
            var body = await LocalizationService.GetStringAsync(Component.SharedDealBody,
                gameName.Replace('\n', ' '), TimeFormatHelper.Format(elapsed));

            // Set only once the prompt can show; a failed build above must not leave later links ignored.
            dialogOpen = true;
            askedDeal = link;
            Component.ShowSharedDealPrompt(body);
        }

        private void OnSharedDealDecided(bool startNew)
        {
            var link = CloseSharedDealPrompt();
            if (link == null)
                return;

            // A link that came while the prompt was open would pull the player straight back out of this game.
            DeepLinks.Consume();

            if (startNew)
                StartOverAsync(link).Forget();
            else
                RouteService.NavigateAsync("Ingame", BuildTileQuery(link.GameType, link.Variant, continueSaved: true)).Forget();
        }

        private void OnSharedDealDismissed()
        {
            if (CloseSharedDealPrompt() != null)
                HandlePendingAsync().Forget();
        }

        /// <returns>The deal the prompt asked about, or null when it was not open.</returns>
        private PendingLink CloseSharedDealPrompt()
        {
            var link = askedDeal;
            if (link == null)
                return null;

            askedDeal = null;
            dialogOpen = false;
            Component.HideSharedDealPrompt();
            AudioService.Play(AudioCatalog.UI.Click);
            return link;
        }

        /// <summary>Deletes the saved game first, so it cannot come back if the new deal is left before its first save.</summary>
        private async UniTaskVoid StartOverAsync(PendingLink link)
        {
            var key = new SnapshotKey(link.GameType, link.Variant);
            try
            {
                if (link.GameType.IsBoardMode())
                    await BoardSnapshotRepository.DeleteAsync(key);
                else
                    await SnapshotRepository.DeleteAsync(key);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[Lobby] Failed to delete the save for {key} before a shared deal: {ex.Message}");
            }

            StartDeal(link);
        }

        private async UniTaskVoid ShowLocalizedToastAsync(LocalizedString entry)
        {
            var message = await LocalizationService.GetStringAsync(entry);
            Component.ShowToast(message);
        }

        private async UniTaskVoid ShowAchievementsAsync()
        {
            if (await PlatformAchievementService.EnsureSignedInAsync())
            {
                await AchievementMirror.FlushAllToPlatformAsync();
                if (await PlatformAchievementService.ShowAchievementsUiAsync()) return;
            }
            Component.ShowAchievementPanel();
        }

        private async UniTaskVoid ShowLocalizedCodeInputErrorAsync()
        {
            var msg = await LocalizationService.GetStringAsync(Component.ErrorCodeInvalid);
            Component.ShowCodeInputError(msg);
        }

        public void Dispose()
        {
            disposable.Dispose();
        }
    }
}
