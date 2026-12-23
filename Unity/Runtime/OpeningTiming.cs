using UnityEngine;

namespace MasaChanStudio
{
    /// <summary>The timetable of the opening, in bars of its sound. The sound is composed to the same numbers.</summary>
    public static class OpeningTiming
    {
        public const double BeatsPerMinute = 126.0;
        public const int BeatsPerBar = 4, Bars = 8;
        public const double SecondsPerBar = 60.0 / BeatsPerMinute * BeatsPerBar;
        /// <summary>15.24 s.</summary>
        public const double Seconds = Bars * SecondsPerBar;

        /// <summary>The mark is complete and the name begins.</summary>
        public const float Name = 3f;
        /// <summary>Mark and name leave.</summary>
        public const float Leave = 5f;
        public const float Powered = 5.5f, Logo = 5.75f, PoweredLeaves = 7.1f;
        /// <summary>The surroundings become dark at the beginning and are bright again before the end.</summary>
        public const float LightsDown = 0.75f, LightsUp = 7.2f;

        /// <summary>Bar at which a letter of the name begins to be drawn.</summary>
        internal static float LetterStart(int letter) => Name + letter / 24f;

        internal static float Ramp(float bar, float from, float to) => Mathf.SmoothStep(0f, 1f, (bar - from) / (to - from));
    }
}
