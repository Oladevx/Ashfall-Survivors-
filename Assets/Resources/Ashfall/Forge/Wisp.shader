Shader "Ashfall/Wisp" {
Properties { _MainTex("Shape",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) }
SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;fixed4 _Tint;
struct output {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
output vert(appdata_full v){output o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Tint;o.uv=v.texcoord.xy;return o;}
fixed4 frag(output i):SV_Target{return tex2D(_MainTex,i.uv)*i.color;}
ENDCG
} } }