Shader "GuixuMo/SilkWash"
{
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard noforwardadd exclude_path:deferred
  #pragma target 3.0
  struct Input { float4 color : COLOR; float3 worldNormal; float3 worldPos; };
  void surf(Input i, inout SurfaceOutputStandard o)
  {
    half3 pigment = i.color.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
      pigment = GammaToLinearSpace(pigment);
    #endif
    half edge = 1-smoothstep(.05,.34,abs(dot(normalize(i.worldNormal), normalize(UnityWorldSpaceViewDir(i.worldPos)))));
    o.Albedo = lerp(pigment,pigment*.41+half3(.018,.031,.034),edge*.82);
    o.Emission = o.Albedo*.09;
    o.Metallic = 0;
    o.Smoothness = .13;
    o.Alpha = 1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
