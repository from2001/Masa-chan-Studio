// The STYLY logo, unchanged: only uncovered from left to right and covered again.
Shader "Masa-chan Studio/Opening/Logo"
{
    Properties
    {
        _Logo ("Logo", 2D) = "black" {}
        _LogoMargin ("Empty margin of the image (x, y)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Opening.hlsl"

            TEXTURE2D(_Logo); SAMPLER(sampler_Logo);
            float4 _LogoState; // covered from the left, uncovered up to, width, height
            float4 _LogoMargin; // share of the image that is empty at each side: x, y

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(OpeningAttributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.uv = i.positionOS.xy * 0.5 + 0.5; // the whole image with its empty margin, so that no edge is cut off
                float2 size = _LogoState.zw / (1.0 - 2.0 * _LogoMargin.xy);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(float3((o.uv - 0.5) * size + float2(0, -0.04), 0)));
                return o;
            }

            // The headset resamples the picture once more, which turns uneven edges into steps. Sixteen samples with
            // bell-shaped weights make every edge equally wide, 1.5 pixels, at any distance and angle. Two pixels were
            // smoother still, but the whole logo looked out of focus.
            float4 Smooth(float2 uv)
            {
                float2 dx = ddx(uv) * 0.4, dy = ddy(uv) * 0.4;
                float4 sum = 0;
                float weights = 0;
                [unroll] for (int y = 0; y < 4; y++)
                [unroll] for (int x = 0; x < 4; x++)
                {
                    float2 at = float2(x, y) - 1.5;
                    float weight = exp(-0.9 * dot(at, at));
                    float4 s = SAMPLE_TEXTURE2D_GRAD(_Logo, sampler_Logo, uv + dx * at.x + dy * at.y, dx, dy);
                    sum += float4(s.rgb * s.a, s.a) * weight;
                    weights += weight;
                }
                return float4(sum.rgb / max(sum.a, 1e-4), sum.a / weights);
            }

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 logo = Smooth(i.uv);
                // Half covered by a bright logo looks almost fully covered in front of a dark room. This evens the ramp out.
                float a = pow(saturate(logo.a), 1.2);
                float2 wipe = _LogoState.xy * 1.2 - 0.1;
                float line_ = (i.uv.x - _LogoMargin.x) / (1.0 - 2.0 * _LogoMargin.x);
                a *= smoothstep(wipe.y + 0.05, wipe.y - 0.05, line_) * smoothstep(wipe.x - 0.05, wipe.x + 0.05, line_);
                return OpeningMatter(logo.rgb * 1.15, a) * _OpeningLight;
            }
            ENDHLSL
        }
    }
}
