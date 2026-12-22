using System;
using Model.Table;
using UnityEngine;

namespace Data.Table
{
    /// <summary>Lightweight immutable table theme metadata for selection UI. The heavy TableThemeAsset is loaded separately.</summary>
    public sealed class TableThemeInfo : IEquatable<TableThemeInfo>
    {
        public TableThemeId Id { get; }
        public string DisplayNameKey { get; }
        public Sprite Thumbnail { get; }

        public TableThemeInfo(TableThemeId id, string displayNameKey, Sprite thumbnail)
        {
            Id = id;
            DisplayNameKey = displayNameKey;
            Thumbnail = thumbnail;
        }

        public bool Equals(TableThemeInfo other)
        {
            if (other is null) return false;
            return Id.Equals(other.Id)
                && string.Equals(DisplayNameKey, other.DisplayNameKey, StringComparison.Ordinal)
                && ReferenceEquals(Thumbnail, other.Thumbnail);
        }

        public override bool Equals(object obj) => obj is TableThemeInfo other && Equals(other);
        public override int GetHashCode() => Id.GetHashCode();
    }
}
