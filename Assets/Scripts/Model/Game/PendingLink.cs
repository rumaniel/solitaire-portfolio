using System;

namespace Model.Game
{
    public enum PendingLinkKind
    {
        Deal,
        Unknown,
    }

    /// <summary>
    /// What an opened challenge link asks for: a specific deal, or a link of ours the app can't read.
    /// </summary>
    public sealed class PendingLink : IEquatable<PendingLink>
    {
        public static readonly PendingLink Unknown = new(PendingLinkKind.Unknown, GameType.None, 0, 0, null);

        public PendingLinkKind Kind { get; }
        public GameType GameType { get; }
        public int Variant { get; }
        public int Seed { get; }
        public string Code { get; }

        private PendingLink(PendingLinkKind kind, GameType gameType, int variant, int seed, string code)
        {
            Kind = kind;
            GameType = gameType;
            Variant = variant;
            Seed = seed;
            Code = code;
        }

        public static PendingLink Deal(GameType type, int variant, int seed, string code) =>
            new(PendingLinkKind.Deal, type, variant, seed, code);

        public bool Equals(PendingLink other) =>
            other is not null
            && (Kind == other.Kind)
            && (GameType == other.GameType)
            && (Variant == other.Variant)
            && (Seed == other.Seed)
            && (Code == other.Code);

        public override bool Equals(object obj) => Equals(obj as PendingLink);

        public override int GetHashCode() => HashCode.Combine(Kind, GameType, Variant, Seed, Code);

        public static bool operator ==(PendingLink left, PendingLink right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(PendingLink left, PendingLink right) => !(left == right);

        public override string ToString() => $"PendingLink({Kind}, {Code})";
    }
}
