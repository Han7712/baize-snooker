shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,cull_disabled;
#include "res://lamp.gdshaderinc"
uniform sampler2D wool:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D felt:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bed:filter_linear_mipmap_anisotropic;
uniform int mode;
uniform vec4 cue_a;uniform vec4 cue_b;
varying vec3 p;varying vec3 n;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;}
void fragment(){
 vec3 N=normalize(n);if(!FRONT_FACING)N=-N;
 vec3 V=normalize(CAMERA_POSITION_WORLD-p);
 vec2 uv=p.xz+vec2(p.y)*abs(N.xz);
 float dist=length(CAMERA_POSITION_WORLD-p);
 // Combed wool: single fibres close up, tufts and brushing further away.
 vec4 f1=texture(felt,uv*8.3);vec4 f2=texture(felt,mat2(vec2(2.9,.5),vec2(-.45,2.3))*uv);
 vec3 w1=texture(wool,uv*vec2(2.1,1.5)).rgb;
 float broad=texture(wool,uv*.19).b-.5;
 float close=1.-smoothstep(.5,2.6,dist);
 float tone=(f1.b-.5)*mix(.35,.95,close)+(f2.b-.5)*.55+(w1.b-.5)*.45;
 vec2 slope=(f1.rg-.5)*mix(.45,1.55,close)+(f2.rg-.5)*.55+(w1.xy-.5)*.35;
 vec4 use=mode==1?texture(bed,vec2(p.x/1.90+.5,p.z/3.70+.5)):vec4(0.,0.,.5,1.);
 // The nap runs from baulk to the black spot and catches light when seen against it.
 vec3 T=normalize(vec3(0.,0.,-1.)-N*dot(vec3(0.,0.,-1.),N));
 vec3 Nb=normalize(N+vec3(slope.x,0.,slope.y)*.55);
 float lux=canopy_light(p+N*.0006,Nb,-1);
 vec3 dye=mode==6?vec3(.42,.47,.36):vec3(.0150,.140,.0470);
 dye*=1.+.85*tone+.12*broad+.16*(use.b-.5);
 // Ball tracks lie flatter and darker, chalk sits on top, lint catches the light.
 dye*=1.-.085*use.g;dye=mix(dye,vec3(.20,.33,.36),use.r*.22);dye=mix(dye,dye*1.9+.01,f2.a*.22*close);
 dye=mix(dye,dye*vec3(1.45,1.08,.75),clamp(.5+broad*1.6,0.,1.)*.25);
 if(mode==1){
  // Baulk line, D and spots. Drawn here so they stay continuous at grazing angles.
  vec2 q=vec2(p.x,p.z-1.0475);vec2 f=vec2(length(vec2(dFdx(p.x),dFdy(p.x))),length(vec2(dFdx(p.z),dFdy(p.z))));
  float r=length(q);vec2 dir=abs(q)/max(r,1e-5);float fr=dot(dir,f);
  float la=abs(q.y),lb=q.y>-.001?abs(r-.292):9.;
  float ca=clamp((.0011-la)/max(f.y,1e-5)+.5,0.,1.)*clamp(.0022/max(f.y,1e-5),.34,1.);
  float cb=clamp((.0011-lb)/max(fr,1e-5)+.5,0.,1.)*clamp(.0022/max(fr,1e-5),.34,1.);
  float s=9.;
  s=min(s,length(p.xz));s=min(s,length(p.xz+vec2(0.,.89225)));s=min(s,length(p.xz+vec2(0.,1.4605)));
  s=min(s,r);s=min(s,length(vec2(abs(q.x)-.292,q.y)));
  float fs=max(f.x,f.y);float cs=clamp((.0052-s)/max(fs,1e-5)+.5,0.,1.)*.8;
  dye=mix(dye,vec3(.43,.47,.36),max(max(ca,cb),cs)*(.74+.3*(f1.b-.5)));
 }
 // Creases and lint where cushion meets bed.
 vec2 d=abs(p.xz);
 float corner=1.;
 if(mode!=2){float e=min(.889-d.x,1.7845-d.y);corner=mix(1.,.36+.64*(1.-exp(-max(e,0.)*26.)),1.);}
 else corner=mix(.62,1.,smoothstep(-.002,.030,p.y));
 // Cue shadow: a narrow body high above the cloth, blurred by the width of the strips.
 if(mode!=2&&cue_a.y>-1.){
  vec2 a=cue_a.xz,b=cue_b.xz,ab=b-a;
  float t=clamp(dot(p.xz-a,ab)/dot(ab,ab),0.,1.);
  float h=max(.0,mix(cue_a.y,cue_b.y,t));
  float r=mix(cue_a.w,cue_b.w,t);
  float blur=r+h*.36;
  float q=length(p.xz-a-ab*t)/blur;
  corner*=1.-.86*clamp(r/blur*1.25,0.,1.)*exp(-q*q*1.15);
 }
 float fuzz=pow(1.-abs(dot(V,N)),3.5);
 float against=.5+.5*dot(normalize(V-N*dot(V,N)),T);
 vec3 col=dye*LAMP*lux*corner*2.42;
 col+=dye*vec3(1.35,1.1,.95)*LAMP*lux*corner*fuzz*mix(.35,1.05,against)*1.15;
 EMISSION=col;
 ALBEDO=dye*.9;ROUGHNESS=.97;SPECULAR=.05;AO=corner;AO_LIGHT_AFFECT=.6;
 NORMAL=normalize((VIEW_MATRIX*vec4(Nb,0.)).xyz);
}
