// The typeface of the titles: letters are lines and arcs (Runtime/TitleType.cs), drawn by distance and written by a pen.
Shader "Masa-chan Studio/Opening/Type"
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

            #define LETTERS 20
            #define STROKES 64
            #define HALF_WEIGHT 0.034
            #define MARGIN 0.16

            float4 _TypeGlyph[LETTERS];   // x position, first stroke, number of strokes
            float4 _TypeBox[LETTERS];     // corners around the middles of the strokes
            float4 _TypeInk[LETTERS];     // part of the path that is written: from, to; light
            float4 _TypeStrokeA[STROKES]; // line: from xy, to xy. arc: centre xy, radius, start angle
            float4 _TypeStrokeB[STROKES]; // 1 for an arc, sweep, begin and end on the path of the pen
            float4 _TypePlace;            // origin xyz, size of the unit in metres

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 ink : TEXCOORD1;    // from, to, light
                nointerpolation float2 strokes : TEXCOORD2; // first, number
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(OpeningAttributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = OpeningNowhere();
                int letter = (int)(i.positionOS.z + 0.5);
                float4 glyph = _TypeGlyph[letter], box = _TypeBox[letter], ink = _TypeInk[letter];
                if (ink.y <= ink.x) return o;
                o.uv = lerp(box.xy - MARGIN, box.zw + MARGIN, i.positionOS.xy * 0.5 + 0.5);
                o.ink = ink;
                o.strokes = glyph.yz;
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(_TypePlace.xyz + float3(glyph.x + o.uv.x, o.uv.y, 0) * _TypePlace.w));
                return o;
            }

            float2 PointOn(float4 a, float4 b, float t)
            {
                if (b.x < 0.5) return lerp(a.xy, a.zw, t);
                float s, c; sincos(a.w + b.y * t, s, c);
                return a.xy + float2(c, s) * a.z;
            }

            float Distance(float2 p, float4 a, float4 b, float from, float to)
            {
                if (b.x < 0.5)
                {
                    float2 start = lerp(a.xy, a.zw, from), way = (a.zw - a.xy) * (to - from), q = p - start;
                    return length(q - way * saturate(dot(q, way) / max(dot(way, way), 1e-9)));
                }
                float2 q = p - a.xy;
                float middle = a.w + b.y * 0.5 * (from + to), reach = abs(b.y) * 0.5 * (to - from);
                float off = atan2(q.y, q.x) - middle;
                off -= OPENING_TAU * round(off / OPENING_TAU);
                if (abs(off) <= reach) return abs(length(q) - a.z);
                return min(length(p - PointOn(a, b, from)), length(p - PointOn(a, b, to)));
            }

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float px = max(length(ddx(i.uv)), length(ddy(i.uv)));
                float d = 10.0;
                float2 pen = -10.0;
                int first = (int)(i.strokes.x + 0.5), count = (int)(i.strokes.y + 0.5);
                [loop] for (int k = 0; k < count; k++)
                {
                    float4 a = _TypeStrokeA[first + k], b = _TypeStrokeB[first + k];
                    float way = max(b.w - b.z, 1e-5);
                    float from = saturate((i.ink.x - b.z) / way), to = saturate((i.ink.y - b.z) / way);
                    if (i.ink.y >= b.z && i.ink.y <= b.w) pen = PointOn(a, b, to);
                    if (to <= from) continue;
                    d = min(d, Distance(i.uv, a, b, from, to));
                }
                float body = saturate((HALF_WEIGHT - d) / px + 0.5) * saturate(2.0 * HALF_WEIGHT / px);
                // a soft dark halo keeps the letters readable in front of a white wall
                float halo = 0.35 * exp(-max(0.0, d - HALF_WEIGHT) * 26.0);
                float writing = smoothstep(1.0, 0.9, i.ink.y) * step(0.001, i.ink.y);
                float2 toPen = i.uv - pen;
                float spark = writing * exp(-dot(toPen, toPen) * 700.0);
                float4 ink = OpeningMatter(OPENING_WHITE * i.ink.z, body);
                ink.a = max(ink.a, halo * i.ink.z);
                ink += OpeningGlow(OPENING_VERMILION * spark * 5.0);
                return ink * _OpeningLight;
            }
            ENDHLSL
        }
    }
}
