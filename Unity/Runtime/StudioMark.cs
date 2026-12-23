using System;
using UnityEngine;

namespace MasaChanStudio
{
    /// <summary>
    /// The mark of Masa-chan Studio: p = z + s*z^2/phi, drawn by a circle that rides on a circle. s goes 0, 1, 0: a circle opens,
    /// an inside and an outside come into being, and it closes again. Every stage stays behind it in the depth of the room, so
    /// the finished line is a circle and its way there is what is seen inside it. At the end it becomes the round sign of STYLY.
    /// Its parent stands where the viewer sees it: x to the right, y up, z away from the viewer, metres. The picture is a
    /// function of time alone.
    /// </summary>
    internal sealed class StudioMark
    {
        /// <summary>The line of code that is shown while the mark is being made. <see cref="Circle"/> is the same formula.</summary>
        public const string Code = "z = exp(i*t); p = z + s*z^2/phi";
        /// <summary>The golden ratio.</summary>
        public static readonly double Phi = (1.0 + Math.Sqrt(5.0)) / 2.0;

        /// <summary>The picture grows from stage 1, a circle, to this stage, the mark.</summary>
        public const int Stages = 24;
        const int Points = 256, Layers = 48; // as in the shaders
        const int Quarters = 8;              // steps from the first circle to the mark, over bars 1 to 3
        const float First = 0.66f, Size = 0.80f;               // longer side of the first circle and of the mark, in units of Width
        const float Width = 0.88f, Height = 0.19f;             // metres: unit of the drawing, and height of its middle
        const float LayerGap = 0.030f, LineWidth = 0.017f;     // metres: between two stages, and of the finished line
        const float Behind = 0.62f;                            // light of the stages behind the finished line

        static readonly int IdCurve = Shader.PropertyToID("_MarkCurve"), IdState = Shader.PropertyToID("_MarkState"), IdView = Shader.PropertyToID("_MarkView"),
            IdSign = Shader.PropertyToID("_MarkSign"), IdLine = Shader.PropertyToID("_MarkLine"), IdCircle = Shader.PropertyToID("_MarkCircle");

        // At every stage: how much larger than in the formula it is drawn, and its middle.
        readonly float[] _zoom = new float[Stages + 1];
        readonly Vector2[] _middle = new Vector2[Stages + 1];
        readonly Vector4[] _circle = new Vector4[2];
        readonly MaterialPropertyBlock _block = new(), _circleBlock = new();
        GraphicsBuffer _buffer;
        MeshRenderer _curve, _circles;
        Mesh _curveMesh, _circleMesh;

        // ------------------------------------------------------------------------------------------------ the form

        /// <summary>The terms of the formula: circle 0 is z, circle 1 is s*z^2/phi.</summary>
        static Vector2 Circle(int i, float stage, double turns)
        {
            double a = 2.0 * Math.PI * (i + 1) * turns, size = i == 0 ? 1.0 : Opening(stage) / Phi;
            return new Vector2((float)(Math.Cos(a) * size), (float)(Math.Sin(a) * size));
        }

        /// <summary>s in the line of code: 0, 1, 0. Of the eight steps five lead out and three lead back, as near as eight steps come to the golden section.</summary>
        public static float Opening(float stage)
        {
            const float turn = 5f / Quarters;
            float x = Grown(stage);
            return x < turn ? Mathf.Sin(x / turn * Mathf.PI * 0.5f) : Mathf.Max(0f, Mathf.Cos((x - turn) / (1f - turn) * Mathf.PI * 0.5f));
        }

        static float Grown(float stage) => Mathf.Clamp01((stage - 1f) / (Stages - 1f));

        /// <summary>Keeps the line in the middle, and lets it grow evenly from the first circle to the mark.</summary>
        public StudioMark()
        {
            for (int stage = 0; stage <= Stages; stage++)
            {
                Vector2 low = Vector2.one * 1e3f, high = -low;
                for (int s = 0; s < 360; s++)
                {
                    var p = Circle(0, stage, s / 360.0) + Circle(1, stage, s / 360.0);
                    low = Vector2.Min(low, p);
                    high = Vector2.Max(high, p);
                }
                _zoom[stage] = Mathf.Lerp(First, Size, Grown(stage)) / Mathf.Max(high.x - low.x, high.y - low.y);
                _middle[stage] = (low + high) * 0.5f * _zoom[stage];
            }
        }

        float Zoom(float stage) => Mathf.Lerp(_zoom[(int)stage], _zoom[Mathf.Min((int)stage + 1, Stages)], stage % 1f);
        Vector2 Centre(float stage) => -Vector2.Lerp(_middle[(int)stage], _middle[Mathf.Min((int)stage + 1, Stages)], stage % 1f);

        /// <summary>The line at a stage.</summary>
        public Vector2 At(float stage, double turns)
        {
            return Centre(stage) + (Circle(0, stage, turns) + Circle(1, stage, turns)) * Zoom(stage);
        }

        /// <summary>Stage at a bar, with a short glide into every step. The music opens at the same places.</summary>
        static float StageAt(float bar)
        {
            float stage = 1f;
            for (int i = 0; i < Quarters; i++)
                stage += (Stages - 1f) / Quarters * Mathf.SmoothStep(0f, 1f, (bar - 1f - i * 0.25f) / 0.12f);
            return stage;
        }

        // --------------------------------------------------------------------------------------------- the picture

        /// <summary>Makes the mark visible. Without this it is only a formula, see <see cref="At"/>.</summary>
        public void Show(Transform parent, Material curve, Material circles)
        {
            var stages = new Vector2[(Stages + 1) * (Points + 1)];
            for (int stage = 0; stage <= Stages; stage++)
                for (int s = 0; s <= Points; s++)
                    stages[stage * (Points + 1) + s] = At(stage, (double)s / Points);
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, stages.Length, 8);
            _buffer.SetData(stages);
            _curveMesh = OpeningMesh.Ribbons(Layers + 1, Points);
            _curve = OpeningMesh.CreateRenderer(parent, "Curve", _curveMesh, curve);
            _circleMesh = OpeningMesh.Ribbons(_circle.Length, 48);
            _circles = OpeningMesh.CreateRenderer(parent, "Circles", _circleMesh, circles);
            _circles.sortingOrder = 1;
        }

        /// <param name="bar">Bars since the opening began.</param>
        public void Evaluate(float bar)
        {
            float leave = OpeningTiming.Ramp(bar, OpeningTiming.Leave, OpeningTiming.Leave + 0.5f);
            float stage = Mathf.Lerp(StageAt(bar), 1f, leave);
            float pen = bar;                                             // turns: one per bar
            float sway = Mathf.Sin((bar - 0.4f) * 0.85f) * 17f * (1f - leave);
            float built = OpeningTiming.Ramp(bar, 2.75f, 3.1f);

            _block.SetBuffer(IdCurve, _buffer);
            _block.SetVector(IdState, new Vector4(stage, pen, leave, built));
            var view = new Vector4(sway * Mathf.Deg2Rad, Width, LayerGap, Height);
            _block.SetVector(IdView, view);
            var sign = StylyLogo.Sign;                                   // the circle becomes the round sign of STYLY
            _block.SetVector(IdSign, new Vector4(sign.x, sign.y, StylyLogo.Height * 0.5f, OpeningTiming.Ramp(bar, OpeningTiming.Leave + 0.3f, OpeningTiming.Logo)));
            _block.SetVector(IdLine, new Vector4(LineWidth, Mathf.Lerp(1f, Behind, built)));
            _curve.SetPropertyBlock(_block);
            _curve.enabled = bar < OpeningTiming.Logo + 0.4f;

            // The two circles. The last point of the second one is the pen.
            float show = (1f - OpeningTiming.Ramp(bar, 3f, 3.5f)) * OpeningTiming.Ramp(bar, 0f, 0.2f);
            _circles.enabled = show > 0.002f;
            if (!_circles.enabled) return;
            var centre = Centre(stage);
            for (int i = 0; i < _circle.Length; i++)
            {
                var way = Circle(i, stage, pen) * Zoom(stage);
                _circle[i] = new Vector4(centre.x, centre.y, way.x, way.y);
                centre += way;
            }
            _circleBlock.SetVectorArray(IdCircle, _circle);
            _circleBlock.SetVector(IdState, new Vector4(stage, pen, show, 0f));
            _circleBlock.SetVector(IdView, view);
            _circles.SetPropertyBlock(_circleBlock);
        }

        public void Release()
        {
            _buffer?.Release();
            _buffer = null;
            foreach (var r in new[] { _curve, _circles }) if (r != null) OpeningMesh.Release(r.gameObject);
            OpeningMesh.Release(_curveMesh);
            OpeningMesh.Release(_circleMesh);
            _curve = _circles = null;
            _curveMesh = _circleMesh = null;
        }
    }
}
