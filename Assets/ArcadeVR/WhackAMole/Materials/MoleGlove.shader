Shader "WhackAMole/Glove"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Wrist, _Across, _Along;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 world : TEXCOORD1;
                float2 palm : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 delta = o.world - _Wrist.xyz;
                o.palm = float2(dot(delta,_Across.xyz),dot(delta,_Along.xyz));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float rim = 1-saturate(dot(v,n));
                float spec = saturate(dot(n,normalize(v+float3(.35,.87,.34))));
                float2 p = i.palm;
                float x = abs(p.x);
                // Two tapered light pipes, a short centre seam and a wrist band.
                float rails = max(abs(x-.011-.18*p.y)-.00085,abs(p.y-.053)-.034);
                float seam = max(abs(x-.003)-.0006,abs(p.y-.049)-.016);
                float band = abs(p.y-.009)-.0012;
                float d = min(band,min(rails,seam));
                float aa = max(.00025,fwidth(d)*.65);
                float led = 1-smoothstep(-aa,aa,d);
                float panel = smoothstep(.0002,.002,rails);
                float3 leather = float3(.009,.013,.023)*(.65+.55*saturate(n.y)+.35*panel);
                leather += float3(.06,.083,.13)*(rim*rim + pow(spec,24));
                return half4(leather + float3(.008,.32,1.6)*(led+.24*exp2(-abs(d)*580)),1);
            }
            ENDHLSL
        }
    }
}

