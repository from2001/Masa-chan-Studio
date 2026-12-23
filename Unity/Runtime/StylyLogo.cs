using UnityEngine;

namespace MasaChanStudio
{
    /// <summary>Where the logo of STYLY stands, metres. Its round sign is the full height.</summary>
    internal static class StylyLogo
    {
        public const float Width = 0.84f, Height = Width / Aspect, Aspect = 2048f / 544f, Y = -0.04f;
        /// <summary>Middle of the round sign.</summary>
        public static Vector2 Sign => new(-Width * 0.5f + Height * 0.5f, Y);
    }
}
