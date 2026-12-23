// The two circles whose sum is the position of the pen, the second one riding on the first.
Shader "Masa-chan Studio/Opening/Mark Circles"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" "RenderType" = "Transparent" }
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

            float4 _MarkCircle[2]; // centre of a circle, way from there to the next

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ink : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(OpeningAttributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = OpeningNowhere();
                float4 arm = _MarkCircle[(int)(i.positionOS.z + 0.5)];
                float radius = length(arm.zw);
                if (radius < 0.0015) return o;
                // the line leaves the centre along the arm and then goes once around
                float t = i.positionOS.x * 49.0 / 48.0 - 1.0 / 48.0;
                float2 a, b;
                float begin = atan2(arm.w, arm.z);
                if (t < -0.0001) { a = arm.xy; b = arm.xy + arm.zw; }
                else
                {
                    float s, c; sincos(begin + t * OPENING_TAU, s, c);
                    a = arm.xy + float2(c, s) * radius;
                    b = a + float2(-s, c) * radius * 0.05;
                }
                float2 profile;
                float3 ws = MarkRibbon(MarkPlace(a, -0.004), MarkPlace(b, -0.004), i.positionOS.y, 0.0016, profile);
                o.ink = float3(profile, _MarkState.z * (0.16 + 0.5 * saturate(radius * 3.0)));
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return OpeningMatter(OPENING_WHITE, MarkInk(i.ink.xy) * i.ink.z) * _OpeningLight;
            }
            ENDHLSL
        }
    }
}
