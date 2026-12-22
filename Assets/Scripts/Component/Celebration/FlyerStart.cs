using Model.Card;
using UnityEngine;

namespace Component.Celebration
{
    /// <summary>One card of a win show and where it leaves from, in stage coordinates.</summary>
    public readonly struct FlyerStart
    {
        public PlayingCard Card { get; }
        public Vector2 Position { get; }

        /// <summary>Size of the real card it leaves from, relative to a show card.</summary>
        public float Scale { get; }

        public FlyerStart(PlayingCard card, Vector2 position, float scale)
        {
            Card = card;
            Position = position;
            Scale = scale;
        }
    }
}
