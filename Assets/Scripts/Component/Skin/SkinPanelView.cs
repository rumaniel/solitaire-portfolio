using Core;
using Cysharp.Threading.Tasks;
using Data.Audio;
using R3;
using Service.AudioService;
using Service.SkinService;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Component.Skin
{
    /// <summary>
    /// Sub-panel of Settings listing every skin in a scrollable grid. Self-contained — reads services directly.
    /// Lives on an always-active object and toggles <see cref="panel"/>, so injection has run before the first Show.
    /// </summary>
    public class SkinPanelView : ComponentBase
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private SkinSelectView skinSelectView;

        [Inject] private ISkinService SkinService { get; set; }
        [Inject] private IAudioService AudioService { get; set; }

        protected override void Awake()
        {
            base.Awake();

            closeButton?.OnClickAsObservable().Subscribe(_ => Hide()).AddTo(this);

            if (skinSelectView != null)
            {
                skinSelectView.OnSkinSelectedObservable()
                    .Subscribe(id =>
                    {
                        AudioService?.Play(AudioCatalog.UI.Click);
                        SkinService?.SelectSkinAsync(id).Forget();
                    })
                    .AddTo(this);
            }
            if (SkinService != null && skinSelectView != null)
            {
                SkinService.CurrentSkinId
                    .Subscribe(id => skinSelectView.SetSelected(id))
                    .AddTo(this);
            }
        }

        public void Show()
        {
            if (panel == null) return;

            if (skinSelectView != null && SkinService != null)
            {
                skinSelectView.Build(SkinService.AvailableSkins);
                skinSelectView.SetSelected(SkinService.CurrentSkinId.CurrentValue);
            }
            panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        public void TriggerBack() => Hide();
    }
}
