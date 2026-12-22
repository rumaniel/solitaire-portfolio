using Component.Celebration;
using R3;
using Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scene.Ingame.View
{
    /// <summary>Full-screen overlay shown on game win with stats, the game code, share buttons and actions.</summary>
    public class WinPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text scoreValueText;
        [SerializeField] private TMP_Text timeValueText;
        [SerializeField] private TMP_Text moveValueText;
        [SerializeField] private GameObject codeRow;
        [SerializeField] private TMP_Text gameCodeText;
        [SerializeField] private GameObject shareButtons;
        [SerializeField] private Button copyButton;
        [SerializeField] private Button twitterButton;
        [SerializeField] private Button lobbyButton;
        [SerializeField] private PanelEntrance entrance;
        [SerializeField] private EmblemLanding emblemLanding;

        private readonly Subject<Unit> onCopySubject = new();
        private readonly Subject<Unit> onTwitterSubject = new();
        private readonly Subject<Unit> onLobbySubject = new();

        public Observable<Unit> OnCopyObservable => onCopySubject;
        public Observable<Unit> OnTwitterObservable => onTwitterSubject;
        public Observable<Unit> OnLobbyObservable => onLobbySubject;

        /// <summary>Last rendered share text — Presenter reads this when handling copy/twitter.</summary>
        public string ShareText { get; private set; }

        private void Awake()
        {
            copyButton?.OnClickAsObservable().Subscribe(onCopySubject.OnNext).AddTo(this);
            twitterButton?.OnClickAsObservable().Subscribe(onTwitterSubject.OnNext).AddTo(this);
            lobbyButton?.OnClickAsObservable().Subscribe(onLobbySubject.OnNext).AddTo(this);
        }

        /// <summary>Invoked by BackButtonLayer to return to lobby. Ignored while the panel is opening: that press was still meant for the show.</summary>
        public void TriggerLobby()
        {
            if ((entrance != null) && entrance.IsOpening) return;
            onLobbySubject.OnNext(Unit.Default);
        }

        /// <param name="shareText">Empty for a game that cannot be challenged: the code and the share buttons are hidden.</param>
        public void Show(int score, int moves, float elapsedSeconds, string gameCode, string shareText)
        {
            ShareText = shareText;
            scoreValueText.SetText("{0}", score);
            moveValueText.SetText("{0}", moves);
            timeValueText.text = TimeFormatHelper.Format(elapsedSeconds);

            bool shareable = !string.IsNullOrEmpty(shareText);
            if (gameCodeText != null) gameCodeText.text = gameCode;
            if (codeRow != null) codeRow.SetActive(shareable);
            if (shareButtons != null) shareButtons.SetActive(shareable);

            panel.SetActive(true);
        }

        /// <summary>Opens the shown panel with the movement that follows a win show.</summary>
        /// <param name="heldEmblem">The emblem the stage is holding, which lands on the card; null when there is none.</param>
        public void PlayEntrance(RectTransform heldEmblem)
        {
            entrance.Play(emblemLands: heldEmblem != null);
            if (heldEmblem != null) emblemLanding.Play(heldEmblem);
        }

        public void Hide()
        {
            entrance.Settle();
            emblemLanding.Settle();
            panel.SetActive(false);
        }

        private void OnDestroy()
        {
            onCopySubject?.Dispose();
            onTwitterSubject?.Dispose();
            onLobbySubject?.Dispose();
        }
    }
}
