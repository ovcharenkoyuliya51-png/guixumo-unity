Shader "GuixuMo/SilkWash"
{
 Properties {
  _Color ("Base", Color)=(1,1,1,1)
  _MainTex ("Wash",2D)="white"{}
  _Glossiness ("Silk", Range(0,1))=.11
  _VertexTint ("Pigment", Float)=0
  _Ground ("Landscape", Float)=0
  _EmissionColor ("Glow",Color)=(0,0,0,0)
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard noforwardadd exclude_path:deferred
  #pragma target 3.0
  sampler2D _MainTex;
  fixed4 _Color,_EmissionColor;
  half _VertexTint,_Glossiness,_Ground;
  struct Input { float4 color : COLOR; float3 worldNormal; float3 worldPos; float2 uv_MainTex; };
  void surf(Input i, inout SurfaceOutputStandard o)
  {
    half3 dye = i.color.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
      dye = GammaToLinearSpace(dye);
    #endif
    half3 pigment = _Color.rgb*lerp(half3(1,1,1),dye,_VertexTint);
    float2 p=i.worldPos.xz;
    half3 grain=tex2D(_MainTex,i.uv_MainTex).rgb;
    if(_Ground>.5)
    {
        half noise=tex2D(_MainTex,p*.09).g;
        half dry=tex2D(_MainTex,p*.39+float2(.32,.57)).r;
        half fiber=tex2D(_MainTex,p*1.74).g;
        float path=abs(p.x-3.7*sin((p.y+12)*.106));
        float bend=abs(length(p*float2(.83,1))-13.2);
        float dist=min(path,bend)+(noise-.55)*4.1+(dry-.5)*1.9;
        half road=1-smoothstep(.76,2.7,dist);
        half moss=1-smoothstep(.2,.66,grain.g);
        half3 grass=lerp(grain,half3(.29,.40,.31),.22+.14*moss);
        half3 earth=half3(.59,.46,.33)*(.72+noise*.52);
        half court=1-smoothstep(32,70,length(p));
        pigment=lerp(grain,lerp(grass,earth,road),court);
        pigment*=.71+.18*noise+.22*dry+.18*fiber;
        float2 bank=p-float2(14.7,-6.5);
        float shore=length(bank*float2(.75,.46))+.51*sin(bank.y*1.2)+dry*.45;
        float ripples=sin(17*bank.y+2*sin(bank.x*3+_Time.y)+_Time.y*1.3+noise*6);
        half3 water=lerp(half3(.21,.37,.36),half3(.53,.64,.53),smoothstep(.1,3.2,shore));
        water+=.11*smoothstep(.93,1,ripples)*smoothstep(.4,.65,dry);
        pigment=lerp(water,pigment,smoothstep(2.8,3.37,shore));
        pigment*=.83+.17*smoothstep(9,10.2,length(p));
    }
    else
    {
        float2 sheet=(i.worldPos.xz+i.worldPos.y*float2(.37,.91))*.27;
        pigment*=.88+.14*tex2D(_MainTex,sheet).r;
    }
    float3 n=normalize(i.worldNormal);
    half edge=1-smoothstep(.04,.285,abs(dot(n,normalize(UnityWorldSpaceViewDir(i.worldPos)))));
    half light=dot(n,normalize(float3(.44,.84,-.3)));
    pigment*=.83+.09*smoothstep(-.23,-.07,light)+.08*smoothstep(.43,.55,light);
    o.Albedo=lerp(pigment,pigment*.24+half3(.018,.028,.028),edge*.91);
    o.Emission=o.Albedo*.095+_EmissionColor.rgb*.28;
    o.Smoothness=_Glossiness;
    o.Metallic=0;o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
