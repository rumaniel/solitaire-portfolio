using System;

namespace Model.Table
{
    /// <summary>Stable identifier for a table theme. Wraps a string for type safety.</summary>
    public readonly struct TableThemeId : IEquatable<TableThemeId>
    {
        public string Value { get; }

        public TableThemeId(string value)
        {
            Value = value;
        }

        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public bool Equals(TableThemeId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is TableThemeId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
    }
}
