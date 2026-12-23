// One line of code in the characters of an old terminal, with a cursor. See Runtime/DotFont.cs.
Shader "Masa-chan Studio/Opening/Code"
{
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

            float4 _Code[48];  // bits of each character
            float4 _CodeState; // characters typed, characters in the line, light
            float4 _CodePlace; // middle of the line, metres from character to character

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 dots : TEXCOORD0;
                nointerpolation float4 bits : TEXCOORD1; // w: 1 for the cursor
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(OpeningAttributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = OpeningNowhere();
                float id = floor(i.positionOS.z + 0.5);
                bool cursor = id >= _CodeState.y - 0.5;
                if (!cursor && id >= _CodeState.x) return o;
                float place = cursor ? min(_CodeState.x, _CodeState.y) : id;
                o.bits = float4(cursor ? 0.0 : _Code[(int)id].xyz, cursor ? 1.0 : 0.0);
                // cell of 6 x 9 dots, one dot of margin for the filter
                float2 corner = float2(i.positionOS.x, -i.positionOS.y) * 0.5 + 0.5;
                o.dots = lerp(float2(-1, -1), float2(6, 8), corner);
                float dotSize = _CodePlace.w / 6.0;
                float3 p = _CodePlace.xyz + float3((place - 0.5 * _CodeState.y) * _CodePlace.w + o.dots.x * dotSize, (3.5 - o.dots.y) * dotSize, 0);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(p));
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float character = TitleCharacter(i.bits.xyz, i.dots);
                float2 edge = min(i.dots, float2(5, 7) - i.dots) / max(fwidth(i.dots), 1e-3);
                float block = saturate(edge.x + 0.5) * saturate(edge.y + 0.5) * step(frac(_OpeningTime.y), 0.6);
                float a = lerp(character, block, i.bits.w);
                return OpeningMatter(lerp(OPENING_WHITE * 0.75, OPENING_VERMILION * 1.4, i.bits.w), a) * (_CodeState.z * _OpeningLight);
            }
            ENDHLSL
        }
    }
}
