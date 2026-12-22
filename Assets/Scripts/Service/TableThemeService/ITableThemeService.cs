using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Data.Table;
using Model.Table;
using R3;

namespace Service.TableThemeService
{
    public interface ITableThemeService
    {
        IReadOnlyList<TableThemeInfo> AvailableThemes { get; }
        ReadOnlyReactiveProperty<TableThemeId> CurrentThemeId { get; }
        ReadOnlyReactiveProperty<TableThemeAsset> CurrentTheme { get; }

        /// <summary>Restores the saved theme and loads it; uses the default if the saved theme is unknown or fails to load (preference kept). Call once at app start.</summary>
        UniTask InitializeAsync();

        /// <summary>Switches to the given theme: loads the new asset, releases the previous handle, persists selection.</summary>
        UniTask SelectThemeAsync(TableThemeId id);
    }
}
