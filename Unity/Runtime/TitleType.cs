using System;
using System.Collections.Generic;
using UnityEngine;

namespace MasaChanStudio
{
    /// <summary>A straight line or an arc: the only two things the letters are made of.</summary>
    internal readonly struct Stroke
    {
        public readonly Vector4 A;     // line: from xy, to xy. arc: centre xy, radius, start angle
        public readonly bool IsArc;
        public readonly float Sweep;   // radians, counter-clockwise

        Stroke(Vector4 a, bool arc, float sweep) { A = a; IsArc = arc; Sweep = sweep; }

        public static Stroke Line(float x0, float y0, float x1, float y1) => new(new Vector4(x0, y0, x1, y1), false, 0f);
        public static Stroke Arc(float x, float y, float r, float fromDegrees, float sweepDegrees) =>
            new(new Vector4(x, y, r, fromDegrees * Mathf.Deg2Rad), true, sweepDegrees * Mathf.Deg2Rad);

        public float Length => IsArc ? Mathf.Abs(Sweep) * A.z : new Vector2(A.z - A.x, A.w - A.y).magnitude;

        public Vector2 Point(float t)
        {
            if (!IsArc) return new Vector2(Mathf.Lerp(A.x, A.z, t), Mathf.Lerp(A.y, A.w, t));
            float a = A.w + Sweep * t;
            return new Vector2(A.x + Mathf.Cos(a) * A.z, A.y + Mathf.Sin(a) * A.z);
        }
    }

    /// <summary>
    /// The typeface of the titles. There is no font file: a letter is a list of lines and arcs, drawn by distance in the
    /// shader. That makes it sharp at every distance and lets a pen write it. Only the letters that are needed exist.
    /// Units: small letters are 0.46 high, capitals 0.70, measured between the middles of the strokes.
    /// </summary>
    internal static class TitleType
    {
        public const float SmallHeight = 0.46f, CapitalHeight = 0.70f, HalfWeight = 0.034f;

        enum Side { Straight, Round, Open }

        sealed class Glyph
        {
            public Stroke[] Strokes;
            public Side Left, Right;
            public float MinX = float.MaxValue, MinY = float.MaxValue, MaxX = float.MinValue, MaxY = float.MinValue, Length;
        }

        static Stroke L(float x0, float y0, float x1, float y1) => Stroke.Line(x0, y0, x1, y1);
        static Stroke C(float x, float y, float r, float from, float sweep) => Stroke.Arc(x, y, r, from, sweep);

        static readonly Dictionary<char, Glyph> Glyphs = new()
        {
            ['M'] = Make(Side.Straight, Side.Straight, L(0, 0, 0, .70f), L(0, .70f, .29f, .20f), L(.29f, .20f, .58f, .70f), L(.58f, .70f, .58f, 0)),
            ['P'] = Make(Side.Straight, Side.Round, L(0, 0, 0, .70f), L(0, .70f, .20f, .70f), C(.20f, .515f, .185f, 90, -180), L(.20f, .33f, 0, .33f)),
            ['S'] = Make(Side.Round, Side.Round, L(.38f, .70f, .175f, .70f), C(.175f, .525f, .175f, 90, 180), L(.175f, .35f, .225f, .35f), C(.225f, .175f, .175f, 90, -180), L(.225f, 0, 0, 0)),
            ['a'] = Make(Side.Round, Side.Straight, C(.23f, .23f, .23f, 0, 360), L(.46f, .46f, .46f, 0)),
            ['b'] = Make(Side.Straight, Side.Round, L(0, .74f, 0, 0), C(.23f, .23f, .23f, 180, 360)),
            ['c'] = Make(Side.Round, Side.Open, C(.23f, .23f, .23f, 48, 264)),
            ['d'] = Make(Side.Round, Side.Straight, C(.23f, .23f, .23f, 0, 360), L(.46f, .74f, .46f, 0)),
            ['e'] = Make(Side.Round, Side.Round, L(0, .23f, .46f, .23f), C(.23f, .23f, .23f, 0, 312)),
            ['h'] = Make(Side.Straight, Side.Straight, L(0, .74f, 0, 0), C(.19f, .27f, .19f, 180, -180), L(.38f, .27f, .38f, 0)),
            ['i'] = Make(Side.Straight, Side.Straight, L(0, .46f, 0, 0), L(0, .665f, 0, .67f)),
            ['n'] = Make(Side.Straight, Side.Straight, L(0, .46f, 0, 0), C(.19f, .27f, .19f, 180, -180), L(.38f, .27f, .38f, 0)),
            ['o'] = Make(Side.Round, Side.Round, C(.23f, .23f, .23f, 90, 360)),
            ['r'] = Make(Side.Straight, Side.Open, L(0, .46f, 0, 0), C(.19f, .27f, .19f, 180, -118)),
            ['s'] = Make(Side.Round, Side.Round, L(.27f, .46f, .115f, .46f), C(.115f, .345f, .115f, 90, 180), L(.115f, .23f, .175f, .23f), C(.175f, .115f, .115f, 90, -180), L(.175f, 0, .01f, 0)),
            ['t'] = Make(Side.Open, Side.Open, L(.10f, .66f, .10f, .13f), C(.23f, .13f, .13f, 180, 90), L(0, .46f, .24f, .46f)),
            ['u'] = Make(Side.Straight, Side.Straight, L(0, .46f, 0, .19f), C(.19f, .19f, .19f, 180, 180), L(.38f, .46f, .38f, 0)),
            ['w'] = Make(Side.Open, Side.Open, L(0, .46f, .15f, 0), L(.15f, 0, .30f, .44f), L(.30f, .44f, .45f, 0), L(.45f, 0, .60f, .46f)),
            ['y'] = Make(Side.Open, Side.Open, L(0, .46f, .20f, 0), L(.40f, .46f, .11f, -.21f)),
            ['-'] = Make(Side.Open, Side.Open, L(0, .23f, .20f, .23f)),
        };

        static Glyph Make(Side left, Side right, params Stroke[] strokes)
        {
            var g = new Glyph { Strokes = strokes, Left = left, Right = right };
            foreach (var s in strokes)
            {
                g.Length += s.Length;
                for (int i = 0; i <= 32; i++)
                {
                    var p = s.Point(i / 32f);
                    g.MinX = Mathf.Min(g.MinX, p.x); g.MaxX = Mathf.Max(g.MaxX, p.x);
                    g.MinY = Mathf.Min(g.MinY, p.y); g.MaxY = Mathf.Max(g.MaxY, p.y);
                }
            }
            return g;
        }

        /// <summary>White space beside a stroke. Straight stems need more of it than bowls and diagonals.</summary>
        static float Space(Side side) => side switch { Side.Straight => 0.095f, Side.Round => 0.070f, _ => 0.045f };

        /// <summary>One line of text, ready for Title Type.shader. Letters are numbered without the spaces between words.</summary>
        public sealed class Layout
        {
            public int Letters;
            public float Width;
            /// <summary>x position, first stroke, number of strokes, height of the lowest point.</summary>
            public Vector4[] Glyph;
            /// <summary>Corners of the box around the middles of the strokes.</summary>
            public Vector4[] Box;
            public Vector4[] StrokeA;
            /// <summary>1 for an arc, sweep, and where on the whole path of the pen (0..1) the stroke begins and ends.</summary>
            public Vector4[] StrokeB;
        }

        public static Layout Set(string text, int maxLetters, int maxStrokes)
        {
            var line = new Layout { Glyph = new Vector4[maxLetters], Box = new Vector4[maxLetters], StrokeA = new Vector4[maxStrokes], StrokeB = new Vector4[maxStrokes] };
            float x = 0f;
            int stroke = 0;
            Glyph last = null;
            foreach (char c in text)
            {
                if (c == ' ') { x += 0.27f; continue; }
                if (!Glyphs.TryGetValue(c, out var g)) throw new ArgumentException($"The title typeface has no letter '{c}'.");
                if (last != null) x += Space(last.Right) + Space(g.Left) + 2f * HalfWeight;
                line.Glyph[line.Letters] = new Vector4(x - g.MinX, stroke, g.Strokes.Length, 0f);
                line.Box[line.Letters] = new Vector4(g.MinX, g.MinY, g.MaxX, g.MaxY);
                float way = 0f;
                foreach (var s in g.Strokes)
                {
                    float next = way + s.Length / g.Length;
                    line.StrokeA[stroke] = s.A;
                    line.StrokeB[stroke++] = new Vector4(s.IsArc ? 1f : 0f, s.Sweep, way, next);
                    way = next;
                }
                line.Letters++;
                x += g.MaxX - g.MinX;
                last = g;
            }
            line.Width = x;
            for (int i = 0; i < line.Letters; i++) line.Glyph[i].x -= x * 0.5f; // centred
            return line;
        }
    }

    /// <summary>A line of <see cref="TitleType"/> in space. A pen writes it, and takes it back in the same direction.</summary>
    internal sealed class TitleLine
    {
        const int MaxLetters = 20, MaxStrokes = 64;

        static readonly int IdGlyph = Shader.PropertyToID("_TypeGlyph"), IdBox = Shader.PropertyToID("_TypeBox"), IdA = Shader.PropertyToID("_TypeStrokeA"),
            IdB = Shader.PropertyToID("_TypeStrokeB"), IdInk = Shader.PropertyToID("_TypeInk"), IdPlace = Shader.PropertyToID("_TypePlace");

        readonly TitleType.Layout _layout;
        readonly Vector4[] _ink = new Vector4[MaxLetters];
        readonly MaterialPropertyBlock _block = new();
        readonly Vector3 _position;
        readonly float _size;
        MeshRenderer _renderer;
        Mesh _mesh;

        /// <param name="position">Middle of the base line.</param>
        /// <param name="width">Width of the whole line in metres.</param>
        public TitleLine(Transform parent, string name, string text, Material material, Vector3 position, float width)
        {
            _layout = TitleType.Set(text, MaxLetters, MaxStrokes);
            _position = position;
            _size = width / _layout.Width;
            _mesh = OpeningMesh.Quads(_layout.Letters);
            _renderer = OpeningMesh.CreateRenderer(parent, name, _mesh, material);
            _renderer.sortingOrder = 20;
        }

        public int Letters => _layout.Letters;

        /// <param name="start">Bar at which a letter begins to be written.</param>
        /// <param name="leave">Bar at which the first letter begins to be taken back.</param>
        public void Draw(float bar, Func<int, float> start, float leave, float light = 1f, float writing = 0.3f)
        {
            bool visible = false;
            for (int i = 0; i < _layout.Letters; i++)
            {
                float to = Mathf.Clamp01((bar - start(i)) / writing), from = Mathf.Clamp01((bar - leave - i / 48f) / 0.2f);
                to = 1f - (1f - to) * (1f - to); // the pen slows down towards the end of a letter
                _ink[i] = new Vector4(from * from, to, light, 0f);
                visible |= to > from;
            }
            _renderer.enabled = visible;
            if (!visible) return;
            _block.SetVectorArray(IdGlyph, _layout.Glyph);
            _block.SetVectorArray(IdBox, _layout.Box);
            _block.SetVectorArray(IdA, _layout.StrokeA);
            _block.SetVectorArray(IdB, _layout.StrokeB);
            _block.SetVectorArray(IdInk, _ink);
            _block.SetVector(IdPlace, new Vector4(_position.x, _position.y, _position.z, _size));
            _renderer.SetPropertyBlock(_block);
        }

        public void Release()
        {
            if (_renderer != null) OpeningMesh.Release(_renderer.gameObject);
            OpeningMesh.Release(_mesh);
            _renderer = null;
            _mesh = null;
        }
    }
}
