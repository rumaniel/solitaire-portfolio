using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scene.Ingame.View
{
    /// <summary>The one-time sheet that offers the Daily reminder, with a preview of the notification itself.</summary>
    public class DailyReminderPromptView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text previewTitleText;
        [SerializeField] private TMP_Text previewBodyText;
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button laterButton;

        private readonly Subject<Unit> onAcceptSubject = new();
        private readonly Subject<Unit> onLaterSubject = new();

        public Observable<Unit> OnAcceptObservable => onAcceptSubject;
        public Observable<Unit> OnLaterObservable => onLaterSubject;

        private void Awake()
        {
            acceptButton?.OnClickAsObservable().Subscribe(onAcceptSubject.OnNext).AddTo(this);
            laterButton?.OnClickAsObservable().Subscribe(onLaterSubject.OnNext).AddTo(this);
        }

        /// <summary>Invoked by BackButtonLayer: backing out is the same as "not now".</summary>
        public void TriggerLater() => onLaterSubject.OnNext(Unit.Default);

        public void Show(string previewTitle, string previewBody)
        {
            if (previewTitleText != null) previewTitleText.text = previewTitle;
            if (previewBodyText != null) previewBodyText.text = previewBody;
            if (panel != null) panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            onAcceptSubject.Dispose();
            onLaterSubject.Dispose();
        }
    }
}
