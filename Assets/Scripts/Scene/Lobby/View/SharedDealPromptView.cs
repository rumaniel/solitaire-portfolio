using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scene.Lobby.View
{
    /// <summary>Asks whether a shared deal replaces the saved game of the same kind.</summary>
    public class SharedDealPromptView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button startNewButton;

        private readonly Subject<bool> decisionSubject = new();
        private readonly Subject<Unit> dismissSubject = new();

        /// <summary>True to start the shared deal, false to continue the saved game.</summary>
        public Observable<bool> OnDecision => decisionSubject;

        public Observable<Unit> OnDismiss => dismissSubject;

        private void Awake()
        {
            continueButton?.OnClickAsObservable().Subscribe(_ => decisionSubject.OnNext(false)).AddTo(this);
            startNewButton?.OnClickAsObservable().Subscribe(_ => decisionSubject.OnNext(true)).AddTo(this);
        }

        /// <summary>Invoked by BackButtonLayer and by a tap outside the card.</summary>
        public void Dismiss() => dismissSubject.OnNext(Unit.Default);

        public void Show(string body)
        {
            if (bodyText != null) bodyText.text = body;
            if (panel != null) panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            decisionSubject.Dispose();
            dismissSubject.Dispose();
        }
    }
}
