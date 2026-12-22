Shader "GuixuMo/InkBackup" {
 Properties {
  _MainTex ("Base",2D)="white"{}
  _Color ("Tint",Color)=(1,1,1,1)
  _VertexTint ("Vertex",Float)=0
  _Ground ("Terrain",Float)=0
  _Glossiness ("Gloss",Float)=0
  _EmissionColor ("Glow",Color)=(0,0,0,0)
 }
 SubShader {
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   struct V { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   struct F { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) };
   sampler2D _MainTex;
   float4 _MainTex_ST;
   fixed4 _Color,_EmissionColor;
   half _VertexTint;
   F vert(V v) {
    F o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=TRANSFORM_TEX(v.uv,_MainTex);
    o.color=_Color*lerp(fixed4(1,1,1,1),v.color,_VertexTint);
    o.color.rgb*=.74+.26*saturate(dot(UnityObjectToWorldNormal(v.normal),float3(.4,.85,-.3)));
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   fixed4 frag(F i):SV_Target {
    fixed4 result=tex2D(_MainTex,i.uv)*i.color;
    result.rgb+=_EmissionColor.rgb*.25;
    UNITY_APPLY_FOG(i.fogCoord,result);
    return result;
   }
   ENDCG
  }
 }
}
