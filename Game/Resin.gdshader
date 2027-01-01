shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
#include "res://lamp.gdshaderinc"
// Polished phenolic resin. The canopy is reflected exactly, neighbours and cloth are traced,
// and the room itself comes from the reflection probe.
uniform vec3 tint:source_color;
uniform bool cue=false;
uniform int self=0;
const vec3 PAINT[8]=vec3[8](vec3(.86,.80,.67),vec3(.54,.006,.011),vec3(.82,.44,.004),vec3(.004,.19,.062),vec3(.19,.045,.012),vec3(.008,.083,.47),vec3(.85,.26,.36),vec3(.007));
const vec3 DYE=vec3(.0150,.140,.0470);
varying vec3 p;varying vec3 n;varying vec3 o;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;o=NORMAL;}
float bed_light(vec2 q){return .86*(1.-smoothstep(1.1,2.3,abs(q.y))*.55)*(1.-smoothstep(.45,1.3,abs(q.x))*.35);}
void fragment(){
 vec3 N=normalize(n),V=normalize(CAMERA_POSITION_WORLD-p),R=reflect(-V,N);
 float nv=max(0.,dot(N,V));
 vec3 base=tint;
 if(cue){
  vec3 a=abs(normalize(o));float d=max(max(a.x,a.y),a.z),w=clamp(fwidth(d),.0003,.02);
  base=mix(base,vec3(.47,.004,.006),smoothstep(.9972-w,.9972+w,d));
 }
 vec3 C=p-N*.02625;
 float floor_y=clamp((p.y)/.0525,0.,1.);
 // Light from the strips, softened a little by scattering inside the resin.
 float lux=canopy_light(p+N*.0004,N,self)*.90+canopy_light(p+N*.0004,vec3(0.,1.,0.),self)*.085;
 float bed=bed_light(C.xz);
 // Green light returned by the cloth, blocked close to the contact point.
 float under=max(0.,.5-.5*N.y);
 float open=smoothstep(.0,.55,floor_y);
 vec3 bounce=DYE*bed*2.5*under*(.18+.82*open)*.95;
 vec3 col=base*(LAMP*lux*(cue?2.95:2.5)+bounce+vec3(.020,.022,.028));
 // Fresnel at ior 1.55.
 float F=.046+.954*pow(1.-max(nv,.07),5.);
 vec3 refl=vec3(0.);float room=1.;
 if(R.y<.06){
  float t=p.y/max(.002,-R.y);vec2 q=p.xz+R.xz*min(t,6.);
  vec2 e=abs(q);
  float on=(1.-smoothstep(.86,.92,e.x))*(1.-smoothstep(1.75,1.82,e.y));
  float away=length(q-C.xz)/.02625;
  vec3 green=DYE*bed_light(q)*2.5*smoothstep(.25,1.9,away);
  refl=mix(vec3(.05,.022,.012),green,on)*smoothstep(.06,-.10,R.y);
  room=smoothstep(-.14,.06,R.y);
 }
 float lamp=0.,halo=0.;
 if(R.y>.02){
  vec2 h=p.xz+R.xz*(LAMP_H-p.y)/R.y;
  vec2 fw=clamp(fwidth(h)*.85,vec2(.012),vec2(.30,.9));
  for(int s=-1;s<=1;s++){
   vec2 e=abs(h-vec2(float(s)*.42,0.));
   float edge=(1.-smoothstep(STRIP*.5-fw.x,STRIP*.5+fw.x,e.x))*(1.-smoothstep(LAMP_Z-fw.y,LAMP_Z+fw.y,e.y))*min(1.,STRIP*.9/(STRIP*.5+fw.x));
   lamp+=edge*mix(1.,.72,smoothstep(.06,.12,e.x));
  }
  vec2 b=max(abs(h)-vec2(.55,1.5),0.);
  halo=exp(-dot(b,b)*5.)*.05;
 }
 float nearest=2.;float cover=0.;
 for(int i=0;i<22;i++){
  if(i==self)continue;
  vec3 v=centres[i].xyz-p;float s2=dot(v,v);
  if(s2>1.6)continue;
  float t=dot(v,R);
  if(t>0.&&t<nearest){
   float d2=s2-t*t;
   if(d2<.00072){
    float a=1.-smoothstep(.00058,.00072,d2);
    vec3 hn=normalize(R*(t-sqrt(max(0.,.000689-d2)))-v);
    vec3 c=PAINT[int(centres[i].w+.5)]*(max(0.,hn.y*.8+.2)*2.1+.16)+DYE*max(0.,-hn.y)*.9;
    nearest=t;refl=mix(refl,c,a);cover=max(cover,a);lamp*=1.-a;halo*=1.-a;room*=1.-a;
   }
  }
 }
 col+=refl*F+LAMP*(lamp*F*23.*smoothstep(.02,.16,nv)+halo*F*6.);
 // Bottom of the ball sits in its own shade.
 col*=mix(.50,1.,smoothstep(0.,.30,floor_y));
 EMISSION=col;
 ALBEDO=base*.35;ROUGHNESS=.07;SPECULAR=.5*room;AO=open*.8+.2;AO_LIGHT_AFFECT=.5;
}
