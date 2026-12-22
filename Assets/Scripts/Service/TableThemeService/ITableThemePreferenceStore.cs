using Model.Table;

namespace Service.TableThemeService
{
    /// <summary>Persists the selected table theme id. Abstracted over PlayerPrefs for testability.</summary>
    public interface ITableThemePreferenceStore
    {
        bool TryLoad(out TableThemeId id);
        void Save(TableThemeId id);
    }
}
