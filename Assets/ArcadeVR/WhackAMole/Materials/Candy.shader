Shader "WhackAMole/Candy"
{
 Properties { _Color("Tint",Color)=(1,1,1,1) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Color;
   CBUFFER_END
   struct Vertex { float3 position:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Out { float4 pos:SV_POSITION; half3 n:TEXCOORD0; float3 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
   Out vert(Vertex v){
    Out o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(v.position);
    o.pos=TransformWorldToHClip(o.world);
    o.n=TransformObjectToWorldNormal(v.normal);
    return o;
   }
   half4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 n=normalize(i.n), v=GetWorldSpaceNormalizeViewDir(i.world);
    half3 l=normalize(half3(-.45,.8,-.55));
    half edge=1-saturate(dot(n,v));
    half3 lit=_Color.rgb*(.46+.64*saturate(dot(n,l)))+half3(.06,.14,.24)*edge*edge*edge+.24*pow(saturate(dot(n,normalize(l+v))),40);
    return half4(lerp(lit,_Color.rgb,_Color.a),1);
   }
   ENDHLSL
  }
 }
}
