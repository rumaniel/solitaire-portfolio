using Data.Table;
using Model.Table;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace Component.Table
{
    /// <summary>One selectable table theme tile. Variant of the SkinTile base prefab.</summary>
    public class TableThemeTileView : MonoBehaviour
    {
        [SerializeField] private Image thumbnailImage;
        [SerializeField] private Button button;
        [SerializeField] private GameObject selectedIndicator;

        private readonly Subject<TableThemeId> onClickedSubject = new Subject<TableThemeId>();
        public Observable<TableThemeId> OnClickedObservable() => onClickedSubject;

        private TableThemeId themeId;

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(() => onClickedSubject.OnNext(themeId));
        }

        public void Bind(TableThemeInfo info)
        {
            themeId = info.Id;
            if (thumbnailImage != null) thumbnailImage.sprite = info.Thumbnail;
        }

        public void SetSelected(bool selected)
        {
            if (selectedIndicator != null) selectedIndicator.SetActive(selected);
        }

        private void OnDestroy() => onClickedSubject.Dispose();
    }
}
