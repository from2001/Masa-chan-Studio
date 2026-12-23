using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MasaChanStudio.Tests
{
    public sealed class OpeningTests
    {
        const string Prefab = "Packages/com.masachan-studio.opening/Runtime/StudioOpening.prefab";
        static readonly StudioMark Mark = new();

        static StudioOpening Create() => UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab)).GetComponent<StudioOpening>();

        /// <summary>Picture and sound have the same length.</summary>
        [Test]
        public void TheSoundIsAsLongAsThePicture()
        {
            var sound = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).GetComponent<StudioOpening>().Sound;
            Assert.That(sound.length, Is.EqualTo(StudioOpening.Length).Within(0.02));
            Assert.That(sound.channels, Is.EqualTo(2));
        }

        [Test]
        public void ItIsSeenOnlyInItsTime()
        {
            var opening = Create();
            try
            {
                foreach (var (seconds, visible) in new[] { (-1.0, false), (0.0, true), (7.0, true), (StudioOpening.Length - 0.001, true), (StudioOpening.Length, false), (3.0, true), (100.0, false) })
                {
                    opening.Evaluate(seconds);
                    Assert.That(opening.Visible, Is.EqualTo(visible), $"{seconds} s");
                }
                Assert.That(opening.Darkness, Is.EqualTo(0f));
                opening.Evaluate(7.0);
                Assert.That(opening.Darkness, Is.EqualTo(1f));
                opening.Release();
                Assert.That(opening.transform.childCount, Is.EqualTo(0), "everything is freed");
                opening.Evaluate(7.0);
                Assert.That(opening.Visible, "and created again");
            }
            finally { UnityEngine.Object.DestroyImmediate(opening.gameObject); }
        }

        [Test]
        public void EveryShaderWorksHere()
        {
            foreach (string path in AssetDatabase.FindAssets("t:Shader", new[] { "Packages/com.masachan-studio.opening" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                Assert.That(shader.isSupported && !ShaderUtil.ShaderHasError(shader), path);
            }
        }

        [Test]
        public void ItStandsUprightInFrontOfTheEyes()
        {
            var opening = Create();
            try
            {
                foreach (var forward in new[] { Vector3.right, new Vector3(0.3f, -0.8f, -0.4f), Vector3.down })
                {
                    var eye = new Vector3(1f, 1.6f, -2f);
                    opening.PlaceInFrontOf(eye, forward);
                    var way = opening.transform.position - eye;
                    Assert.That(Vector3.ProjectOnPlane(way, Vector3.up).magnitude, Is.EqualTo(StudioOpening.Distance).Within(1e-3f));
                    Assert.That(opening.transform.up.y, Is.EqualTo(1f).Within(1e-4f));
                    Assert.That(Vector3.Dot(way, forward), Is.GreaterThanOrEqualTo(-0.05f));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(opening.gameObject); }
        }

        [Test]
        public void TheTypefaceHasEveryLetterItNeeds([Values("Masa-chan Studio", "Powered by")] string text)
        {
            var line = TitleType.Set(text, 20, 64);
            Assert.That(line.Letters, Is.EqualTo(text.Count(c => c != ' ')));
            Assert.That(line.Width, Is.GreaterThan(1f));
        }

        [Test]
        public void TheDotFontHasEveryCharacterItNeeds()
        {
            foreach (char c in StudioMark.Code.Distinct().Where(c => c > ' '))
                Assert.That(DotFont.Bits(c), Is.Not.EqualTo(Vector3.zero), $"'{c}' is empty");
        }

        /// <summary>The name is complete for at least two seconds before the pen takes it back.</summary>
        [Test]
        public void TheNameCanBeRead()
        {
            const float writing = 0.3f; // bars, see TitleLine.Draw
            double complete = (OpeningTiming.LetterStart(14) + writing) * OpeningTiming.SecondsPerBar;
            Assert.That(OpeningTiming.Leave * OpeningTiming.SecondsPerBar - complete, Is.GreaterThan(2.0));
        }

        // ------------------------------------------------------------------------------------------------- the mark

        static Vector2[] Line(float stage) => Enumerable.Range(0, 720).Select(s => Mark.At(stage, s / 720.0)).ToArray();

        /// <summary>What we say about the mark of the studio: it begins and ends as a circle, and an inside opens on the way.</summary>
        [Test]
        public void TheMarkIsACircleThatOpensAndCloses()
        {
            float Roundness(float stage) // smallest distance from the middle to the largest
            {
                var away = Line(stage).Select(p => p.magnitude).ToArray();
                return away.Min() / away.Max();
            }
            Assert.That(Roundness(1f), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Roundness(1f + (StudioMark.Stages - 1f) * 0.625f), Is.LessThan(0.7f), "an inside opens on the way");
            Assert.That(Roundness(StudioMark.Stages), Is.EqualTo(1f).Within(1e-3f));
        }

        /// <summary>What is written below the mark is what is drawn. One circle is to the other as the golden section divides a line.</summary>
        [Test]
        public void TheLineOfCodeIsTheMark()
        {
            Assert.That(StudioMark.Code, Is.EqualTo("z = exp(i*t); p = z + s*z^2/phi"));
            Assert.That(StudioMark.Phi * StudioMark.Phi, Is.EqualTo(StudioMark.Phi + 1).Within(1e-12));
            for (float stage = 1f; stage <= StudioMark.Stages; stage += 1f)
            {
                float s = StudioMark.Opening(stage);
                Assert.That(s, Is.InRange(0f, 1f));
                Vector2 Formula(double turns)
                {
                    var z = System.Numerics.Complex.Exp(new System.Numerics.Complex(0, 2 * Math.PI * turns));
                    var p = z + s * z * z / StudioMark.Phi;
                    return new Vector2((float)p.Real, (float)p.Imaginary);
                }
                // The drawing may be moved and scaled, so compare the ways between points.
                float scale = (Mark.At(stage, 0.5) - Mark.At(stage, 0)).magnitude / (Formula(0.5) - Formula(0)).magnitude;
                for (double turns = 0.05; turns < 1; turns += 0.05)
                    Assert.That((Mark.At(stage, turns) - Mark.At(stage, 0) - (Formula(turns) - Formula(0)) * scale).magnitude, Is.LessThan(1e-4f), $"stage {stage}");
            }
        }

        /// <summary>From the first circle to the mark it stays in the middle, and never reaches down to the line of code.</summary>
        [Test]
        public void TheMarkKeepsItsPlaceAndSizeWhileItGrows()
        {
            for (float stage = 1f; stage <= StudioMark.Stages; stage += 0.5f)
            {
                var line = Line(stage);
                float width = line.Max(p => p.x) - line.Min(p => p.x), height = line.Max(p => p.y) - line.Min(p => p.y);
                Assert.That(Mathf.Max(width, height), Is.InRange(0.64f, 0.82f), $"stage {stage}");
                Assert.That(line.Max(p => p.x) + line.Min(p => p.x), Is.EqualTo(0f).Within(0.02f), $"stage {stage}");
                Assert.That(line.Max(p => p.y) + line.Min(p => p.y), Is.EqualTo(0f).Within(0.02f), $"stage {stage}");
            }
        }
    }
}
