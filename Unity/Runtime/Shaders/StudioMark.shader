// All stages of the mark, one behind the other, from the first circle to the last. See Runtime/StudioMark.cs.
Shader "Masa-chan Studio/Opening/Mark"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "StudioMark.hlsl"

            #define POINTS 256
            #define LAYERS 48

            StructuredBuffer<float2> _MarkCurve; // (stage, point)
            float4 _MarkSign;                    // round sign of STYLY: middle, radius, how far the curve has become it
            float4 _MarkLine;                    // width of the finished line, light of the stages behind it

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 ink : TEXCOORD0; // profile xy, light, spark of the pen
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float2 Curve(float stage, int s)
            {
                s = s < 0 ? s + POINTS : s > POINTS ? s - POINTS : s;
                float low = floor(stage);
                return lerp(_MarkCurve[(uint)low * (POINTS + 1) + s], _MarkCurve[(uint)min(low + 1.0, 24.0) * (POINTS + 1) + s], stage - low);
            }

            Varyings Vert(OpeningAttributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = OpeningNowhere();
                float circles = _MarkState.x;
                int layer = (int)(i.positionOS.z + 0.5), s = (int)(i.positionOS.x * POINTS + 0.5);
                bool front = layer == LAYERS;                   // the curve that is being drawn
                float stage = front ? circles : 1.0 + layer * (23.0 / LAYERS);
                if (stage > circles || (!front && circles - stage < 0.02)) return o;

                // The first turn of the pen draws the first circle.
                float t = i.positionOS.x, pen = _MarkState.y;
                float drawn = pen < 1.0 ? step(t, pen) : 1.0;
                if (pen < 1.0 && t > pen + 1.5 / POINTS) return o;
                float behind = frac(pen - t);                   // turns since the pen was here

                // stages sink into the depth, closely packed at the end so that the mark keeps its crisp front
                float depth = (circles - stage) * _MarkView.z;
                float2 p = Curve(stage, s), next = Curve(stage, s + 1) - Curve(stage, s - 1);
                float3 a = MarkPlace(p, depth), b = MarkPlace(p + next * 0.5, depth);
                if (front)
                {
                    float angle = t * OPENING_TAU;
                    float2 round_ = float2(cos(angle), sin(angle)), side = float2(-round_.y, round_.x) * 0.01;
                    float3 c = TransformObjectToWorld(float3(_MarkSign.xy + round_ * _MarkSign.z, 0));
                    float3 d = TransformObjectToWorld(float3(_MarkSign.xy + (round_ + side) * _MarkSign.z, 0));
                    a = lerp(a, c, _MarkSign.w);
                    b = a + lerp(normalize(b - MarkPlace(p, depth) + 1e-7), normalize(d - c), _MarkSign.w) * 0.01;
                }
                float far_ = depth / (23.0 * _MarkView.z);
                float width = front ? lerp(lerp(0.0055, _MarkLine.x, _MarkState.w), 0.006, _MarkSign.w) : lerp(0.0030, 0.0016, far_);
                float2 profile;
                float3 ws = MarkRibbon(a, b, i.positionOS.y, width, profile);
                float light = front ? 1.15 : 0.62 * _MarkLine.y * exp(-far_ * 1.7) * (1.0 - _MarkState.z);
                float spark = front ? exp(-behind * 26.0) * (1.0 - _MarkState.w) : 0.0;
                light *= front ? 1.0 - smoothstep(5.85, 6.1, _OpeningTime.z) : 1.0;
                o.ink = float4(profile, light * drawn, spark);
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a = MarkInk(i.ink.xy);
                float4 ink = OpeningMatter(lerp(OPENING_WHITE, OPENING_VERMILION * 2.2, saturate(i.ink.w * 1.3)), a * min(1.0, i.ink.z));
                return (ink + OpeningGlow(OPENING_VERMILION * (i.ink.w * a * 2.0))) * _OpeningLight;
            }
            ENDHLSL
        }
    }
}
