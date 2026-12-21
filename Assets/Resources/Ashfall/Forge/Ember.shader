Shader "Ashfall/Ember" {
Properties { _Pose("stride, lift, sway, tilt",Vector)=(0,0,0,0) _Action("arm, spread, impact, heat",Vector)=(0,0,0,0) _Fade("Dissolve",Float)=0 }
SubShader { Tags {"RenderType"="Opaque"} Pass {
Tags {"LightMode"="ForwardBase"}
CGPROGRAM
#pragma target 3.0
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "UnityCG.cginc"
#include "Lighting.cginc"
float4 _Pose,_Action;
float _Fade;
struct input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 info:TEXCOORD0; };
struct output { float4 pos:SV_POSITION; half3 color:COLOR; UNITY_FOG_COORDS(0) float3 local:TEXCOORD1; };
float2 turn(float2 p,float t){float s,c;sincos(t,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}
output vert(input v){
 output o; float3 p=v.vertex.xyz,n=v.normal;float b=v.info.x;
 float side=(b==1 || b==3)?-1:1;
 float2 pivot=float2(1,0); float a=0;
 if(b>0 && b<3){pivot.x=.85;a=_Pose.x*side;}
 if(b>=3 && b<=4){pivot.x=1.44;a=-_Pose.x*side*.69-_Action.x*(side>0?1:.52);p.xy=turn(p.xy-float2(side*.34,1.44),side*_Action.y)+float2(side*.34,1.44); n.xy=turn(n.xy,side*_Action.y);}
 if(b==5){pivot=float2(1.56,-.14);a=_Pose.z;}
 if(b==6){pivot.x=1.59;a=_Pose.z*.32;}
 p.yz=turn(p.yz-pivot,a)+pivot; n.yz=turn(n.yz,a);
 p.yz=turn(p.yz,_Pose.w);n.yz=turn(n.yz,_Pose.w);p.y+=_Pose.y;
 o.local=p;o.pos=UnityObjectToClipPos(float4(p,1));
 half3 normal=UnityObjectToWorldNormal(n);float3 world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
 half3 viewDir=normalize(_WorldSpaceCameraPos-world);half3 l=_WorldSpaceLightPos0.xyz;
 half rim=1-saturate(dot(normal,viewDir)); half spec=pow(saturate(dot(normal,normalize(viewDir+l))),20);
 half3 base=v.color.rgb;
 #ifndef UNITY_COLORSPACE_GAMMA
 base=GammaToLinearSpace(base);
 #endif
 half3 color=base*(half3(.44,.49,.62)+_LightColor0.rgb*saturate(dot(normal,l)*.78+.22));
 color+=half3(.48,.64,.82)*rim*rim*.51;
 if(v.info.y==1)color+=spec*.83+rim*rim*base*.46;
 if(v.info.y==2)color=base*(1.58+.27*sin(_Time.y*5+p.y*3)+_Action.w)+.12;
 o.color=lerp(color+half3(.5,.08,.01)*_Action.w,half3(1.5,1.22,.87),_Action.z);
 UNITY_TRANSFER_FOG(o,o.pos);return o;
}
fixed4 frag(output i):SV_Target{
 if(_Fade>.001){float f=frac(dot(floor(i.local*13),float3(.325,.726,.126)))-_Fade;clip(f);if(f<.16)i.color=half3(1,.43,.05);}
 fixed4 c=fixed4(i.color,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;
}
ENDCG
} }
Fallback "Diffuse"
}