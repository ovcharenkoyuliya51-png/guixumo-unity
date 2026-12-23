Shader "GuixuMo/QSilk" {
 Properties {
 _MainTex("Ink",2D)="white"{}
 _Packed("PBR",2D)="white"{}
 _DetailMap("Normals",2D)="gray"{}
 _Show("Reveal",Float)=1
 _Blade("Blade",Float)=0
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard vertex:vert addshadow fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_Packed,_DetailMap;
 float _Show,_Blade;
 struct Input { float2 uv_MainTex; float3 localPos; };
 void vert(inout appdata_full v,out Input o){
 UNITY_INITIALIZE_OUTPUT(Input,o);
 o.localPos=v.vertex.xyz;
 }
 void surf(Input i,inout SurfaceOutputStandard o){
 float2 uv=i.uv_MainTex;
 half3 p=tex2D(_Packed,uv).rgb;
 o.Albedo=tex2D(_MainTex,uv).rgb;
 o.Normal=normalize(tex2D(_DetailMap,uv).xyz*2-1);
 o.Metallic=p.b*.65;
 o.Smoothness=saturate(1-p.g)*.83;
 if(_Blade>.5){
 float3 q=floor(i.localPos*155);
 float n=frac(sin(dot(q,float3(12.9898,78.233,47.7)))*43758.5453);
 float edge=lerp(-.27,1.45,_Show)-i.localPos.z+.12*(n-.5);
 clip(edge);
 o.Emission=(1-smoothstep(0,.07,edge))*half3(.28,.87,.85);
 }
 }
 ENDCG
 }
 Fallback "Diffuse"
}
