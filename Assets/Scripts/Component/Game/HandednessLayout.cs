using Core;
using R3;
using Service.LayoutService;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Component.Game
{
    /// <summary>Mirrors the bottom toolbar's button order for left-handed play. The top bar is not mirrored.</summary>
    public class HandednessLayout : ComponentBase
    {
        [SerializeField] private HorizontalLayoutGroup toolbar;

        [Inject] private ILayoutService LayoutService { get; set; }

        private readonly CompositeDisposable disposable = new();

        protected override void Awake()
        {
            base.Awake();
            if (LayoutService == null) return;

            ApplyLeftHanded(LayoutService.IsLeftHanded);
            LayoutService.OnLeftHandedChanged
                .Subscribe(ApplyLeftHanded)
                .AddTo(disposable);
        }

        private void OnDestroy()
        {
            disposable.Dispose();
        }

        private void ApplyLeftHanded(bool leftHanded)
        {
            toolbar.reverseArrangement = leftHanded;
        }
    }
}
