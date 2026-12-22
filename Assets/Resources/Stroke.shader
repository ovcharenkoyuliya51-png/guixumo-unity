Shader "GuixuMo/Stroke" {
Properties { _Color("Tint",Color)=(1,1,1,1) }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct V {float4 vertex:POSITION; fixed4 color:COLOR;};
 struct F {float4 pos:SV_POSITION; fixed4 color:COLOR;};
 F vert(V v){F o;o.pos=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;return o;}
 fixed4 frag(F i):SV_Target{return i.color;}
 ENDCG
 }
}
}
