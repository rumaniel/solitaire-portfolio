using Core;
using R3;
using Service.TableThemeService;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Component.Table
{
    /// <summary>Paints the table backdrop Image from the current table theme and follows live theme changes.</summary>
    public class TableBackgroundView : ComponentBase
    {
        [SerializeField] private Image target;

        [Inject] private ITableThemeService TableThemeService { get; set; }

        protected override void Awake()
        {
            base.Awake();
            if (target == null || TableThemeService == null) return;

            TableThemeService.CurrentTheme
                .Where(theme => theme != null)
                .Subscribe(Apply)
                .AddTo(this);
        }

        // A null Background is valid: shader themes paint the Image's bare quad via the material.
        private void Apply(Data.Table.TableThemeAsset theme)
        {
            target.sprite = theme.Background;
            target.material = theme.Material;
            target.color = theme.Tint;
        }
    }
}
