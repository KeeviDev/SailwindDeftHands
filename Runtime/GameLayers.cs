using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>Holds the layer masks of the game's own rays and of the surfaces items hang on.</summary>
    internal static class GameLayers
    {
        /// <summary>Holds the layers the player's look ray hits, as GoPointer casts it.</summary>
        public const int LookRay = -67713029;

        /// <summary>
        /// Holds the layers items hang on: those of <see cref="LookRay"/> and the layer of the colliders boat hulls
        /// give the player, which the look ray passes through.
        /// </summary>
        public static readonly int HangingSurfaces = LookRay | LayerMask.GetMask("OnlyPlayerCol+Paintable");
    }
}
