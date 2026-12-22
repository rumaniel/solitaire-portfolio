using Model.Table;
using UnityEngine;

namespace Service.TableThemeService
{
    public class PlayerPrefsTableThemePreferenceStore : ITableThemePreferenceStore
    {
        private const string ThemeIdKey = "table_theme.selected_id";

        public bool TryLoad(out TableThemeId id)
        {
            var raw = PlayerPrefs.GetString(ThemeIdKey, string.Empty);
            if (string.IsNullOrEmpty(raw))
            {
                id = default;
                return false;
            }
            id = new TableThemeId(raw);
            return true;
        }

        public void Save(TableThemeId id)
        {
            PlayerPrefs.SetString(ThemeIdKey, id.Value ?? string.Empty);
            PlayerPrefs.Save();
        }
    }
}
