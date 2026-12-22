using Model.Table;
using Service.TableThemeService;

namespace Tests.EditMode
{
    internal class InMemoryTableThemePreferenceStore : ITableThemePreferenceStore
    {
        private bool hasValue;
        private TableThemeId value;
        public int SaveCalls { get; private set; }

        public InMemoryTableThemePreferenceStore() { }
        public InMemoryTableThemePreferenceStore(TableThemeId initial) { hasValue = true; value = initial; }

        public bool TryLoad(out TableThemeId id) { id = value; return hasValue; }
        public void Save(TableThemeId id) { hasValue = true; value = id; SaveCalls++; }
    }
}
