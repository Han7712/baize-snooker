shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
#include "res://lamp.gdshaderinc"
// One turned piece: leather tip, brass ferrule, ash shaft, ebony spliced into it by hand, brass
// joint, rubber foot. UV = turn around the cue (0 underneath), metres from the tip.
uniform sampler2D ash:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wood:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wear:filter_linear_mipmap_anisotropic,repeat_enable;
const vec3 DYE=vec3(.0150,.140,.0470);
varying vec3 p;varying vec3 n;varying vec3 axis;varying vec3 q;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;axis=normalize(MODEL_MATRIX[2].xyz);q=VERTEX;}
float ramp(float a,float b,float x,float w){w=max(w,1e-6);return clamp((x-a)/w+.5,0.,1.)*clamp((b-x)/w+.5,0.,1.);}
// Marks of use, laid on from above and from the side so that nothing wraps into a seam.
vec4 marks(vec3 o,vec3 N,float s){float k=smoothstep(.35,.65,abs(N.x));return mix(texture(wear,vec2(o.x,o.z)*s),texture(wear,vec2(o.y+.37,o.z+.19)*s),k);}
void fragment(){
 vec3 N=normalize(n),V=normalize(CAMERA_POSITION_WORLD-p),A=normalize(axis);
 vec3 T=normalize(cross(A,N));
 float turn=UV.x,z=UV.y;float fz=fwidth(z);
 float round=6.2831853*turn;vec3 No=vec3(sin(round),-cos(round),0.);
 vec4 g=texture(ash,vec2(turn,z/1.10));
 vec4 u=marks(q,No,2.3);vec4 m=marks(q,No,11.);
 // Four ebony points: flat cuts through a tapered stick, so their edges are true parabolas.
 float corner=abs(fract(turn*4.+.5)-.5)*1.5707963;
 float cut=cos(corner)-mix(1.,.70710678,(z-.885)/.185);
 float ebony=clamp(cut/max(fwidth(cut),1e-5)+.5,0.,1.);
 float glue=1.-smoothstep(0.,.006+1.2*fwidth(cut),abs(cut));
 if(z>1.07){ebony=1.;glue=0.;}
 float leather=1.-step(.0048,z);
 float brass=max(ramp(.0048,.0145,z,0.),ramp(1.106,1.113,z,fz));
 float rubber=step(1.443,z);
 vec3 c=vec3(0.),bump=vec3(0.);float r=.3,metal=0.,coat=1.,fibre=0.,chalk=0.;
 // Oiled ash: dark filled vessels in honey-coloured wood, browner where hands have been.
 {
  float hand=smoothstep(.75,.10,z)*.55+.45*u.a;
  vec3 pale=mix(vec3(.580,.345,.135),vec3(.490,.265,.092),hand*.75);
  c=mix(vec3(.190,.076,.021),pale,smoothstep(.18,.84,g.b));
  c=mix(c,vec3(.046,.018,.007),g.a*.85);
  c*=1.-.10*u.a-.07*m.a;c=mix(c,c*1.18+.01,u.b*.35);
  bump=(T*(g.r-.5)+A*(g.g-.5))*.30+(T*(u.r-.5)+A*(u.g-.5))*.30;
  r=.17+.20*g.a+.13*u.a+.08*m.a+.05*(1.-g.b);coat=.85;fibre=1.;
  // Chalk settles on the first few centimetres and is rubbed in by the bridge hand.
  chalk=exp(-max(z-.0145,0.)*26.)*(.16+.36*smoothstep(.25,.8,m.a))+.05*smoothstep(.30,.05,z)*u.a;
 }
 if(ebony>0.){
  vec4 e=texture(wood,vec2(turn+.3,z*1.7));
  vec3 b=mix(vec3(.0050,.0036,.0030),vec3(.040,.0195,.0105),smoothstep(.45,.95,e.b));
  b+=vec3(.012,.010,.008)*u.b;
  c=mix(c,b,ebony);r=mix(r,.20+.10*u.a+.05*m.a,ebony);fibre*=1.-.75*ebony;coat=mix(coat,.82,ebony);
  bump=mix(bump,(T*(e.r-.5)+A*(e.g-.5))*.16+(T*(u.r-.5)+A*(u.g-.5))*.26,ebony);
 }
 c=mix(c,vec3(.022,.011,.006),glue*.85);
 if(brass>0.){
  float age=smoothstep(.30,.85,m.a);
  vec3 b=mix(vec3(.74,.49,.19),vec3(.36,.20,.070),age*.6);
  float lathe=sin(z*26000.)*.5*clamp(1.-fz*9000.,0.,1.);
  c=mix(c,b,brass);metal=brass;r=mix(r,.19+.20*age+.12*m.b,brass);fibre*=1.-brass;coat=mix(coat,1.,brass);
  bump=mix(bump,(T*(m.r-.5)+A*(m.g-.5))*.20+A*lathe*.035,brass);
  float seat=1.-smoothstep(0.,.00022+fz,min(abs(z-.0145),abs(z-.0048)));c*=1.-.78*seat;
  if(z<.02)chalk=(.03+.42*smoothstep(.35,.8,m.a))*exp(-max(z-.0048,0.)*120.);
 }
 if(leather>0.){
  // Layered hide, burnished dark at the side, chalk ground into the crown and caught in the layers.
  float side=smoothstep(.0014,.0024,z);vec4 k=marks(q,No,37.);
  float ply=.5+.5*sin(z*9500.+m.a*2.);
  c=mix(vec3(.100,.052,.026),vec3(.105,.046,.018)*(.55+.45*ply),side)*(.7+.6*k.a);
  r=mix(.95,.62,side);coat=mix(.06,.34,side);fibre=0.;metal=0.;
  bump=(T*(k.r-.5)+A*(k.g-.5))*mix(1.2,.6,side);
  chalk=mix(.97,clamp(.95-.42*smoothstep(.0022,.0046,z)-.55*smoothstep(.25,.8,k.a),0.,1.),side);
 }
 if(rubber>0.){c=vec3(.0105)*(1.+.8*u.a);r=.62;coat=.55;metal=0.;fibre=0.;bump=(T*(m.r-.5)+A*(m.g-.5))*.5;}
 chalk=clamp(chalk,0.,1.);
 c=mix(c,vec3(.022,.150,.290)*(.72+.56*m.a),chalk);metal*=1.-chalk;r=mix(r,.92,chalk);coat*=1.-.85*chalk;fibre*=1.-chalk;

 vec3 Nb=normalize(N+bump);
 // Highlights narrower than a pixel become a broader sheen instead of sparkle.
 vec3 dx=dFdx(Nb),dy=dFdy(Nb);
 float alpha=sqrt(r*r*r*r+min(.5*(dot(dx,dx)+dot(dy,dy)),.10));
 float nv=max(dot(Nb,V),.03);
 bool over=abs(p.x)<.93&&abs(p.z)<1.83;
 float bed=.86*(1.-smoothstep(1.1,2.3,abs(p.z))*.55)*(1.-smoothstep(.45,1.3,abs(p.x))*.35);
 // The cue shades the cloth it is reflected from.
 vec3 below=over?DYE*bed*1.15:vec3(.020,.009,.005);

 float lux=canopy_light(p+N*.0006,Nb,-1)*.94+bed*.05;
 float under=max(0.,.5-.5*N.y);
 vec3 light=LAMP*lux*2.0+below*under*1.7+vec3(.020,.018,.018);
 vec3 col=c*(1.-metal)*light;

 // The three strips as long lamps: nearest point to the mirror direction, widened by the finish.
 vec3 R=reflect(-V,Nb);vec3 f0=mix(vec3(.045),c,metal);
 vec3 shine=vec3(0.);float silk=0.;
 for(int s=-1;s<=1;s++){
  vec3 a=vec3(float(s)*.42,LAMP_H,-LAMP_Z)-p;float len=2.*LAMP_Z;
  float rl=R.z*len;float t=clamp((dot(R,a)*rl-a.z*len)/max(len*len-rl*rl,1e-4),0.,1.);
  vec3 L=a+vec3(0.,0.,len*t);float d=length(L);L/=d;
  float nl=dot(Nb,L);if(nl<=0.)continue;
  vec3 h=normalize(L+V);float nh=max(dot(Nb,h),0.),vh=max(dot(V,h),0.);
  float wide=STRIP*max(L.y,.05)/d;float al=alpha+wide*.20;float a2=al*al;
  float k=nh*nh*(a2-1.)+1.;float lobe=a2/k;lobe*=lobe;
  float fill=wide/(wide+3.2*alpha);
  float shade=nl/(nl*(1.-alpha*.5)+alpha*.5)*nv/(nv*(1.-alpha*.5)+alpha*.5);
  vec3 F=f0+(1.-f0)*pow(1.-vh,5.);
  shine+=F*lobe*fill*shade*smoothstep(0.,.10,nl);
  // Light that enters the wood and runs along the fibres: a silky band that slides as you move.
  vec3 w=normalize(vec3(float(s)*.42,LAMP_H,clamp(p.z,-LAMP_Z,LAMP_Z))-p);
  vec3 B=normalize(A+T*(g.r-.5)*.25+N*(g.b-.62)*.30);
  float e=dot(B,w)+dot(B,V);silk+=exp(-e*e*7.)*max(dot(N,w),0.);
 }
 col+=shine*LAMP*14.*coat;
 col+=c*c*fibre*silk*LAMP*lux*1.0;

 // Nearby things seen in the polish: the white ball ahead, the cloth below, else the room probe.
 float F1=pow(1.-nv,5.);vec3 Fr=f0+(max(vec3(1.-r),f0)-f0)*F1*.45;
 float room=smoothstep(-.16,.10,R.y);vec3 seen=below*(1.-room);
 vec3 v=centres[0].xyz-p;float t=dot(v,R);
 if(t>0.){
  float d2=dot(v,v)-t*t,soft=.10+r*1.3;float rim=.02625+soft*t*.25;
  float a=(1.-smoothstep(.02625*.02625*max(0.,1.-soft*2.),rim*rim,d2));
  vec3 hn=normalize(R*(t-sqrt(max(0.,.000689-d2)))-v);
  vec3 ball=vec3(.86,.80,.67)*(max(0.,hn.y*.8+.2)*2.1+.16)+DYE*max(0.,-hn.y)*.9;
  seen=mix(seen,ball*mix(1.,.28,metal),a);room*=1.-a;
 }
 col+=seen*Fr*coat;
 EMISSION=col;
 ALBEDO=metal>.5?c:c*.5;METALLIC=metal;ROUGHNESS=max(r,.12);SPECULAR=.5*coat*room;AO=max(room,.1);AO_LIGHT_AFFECT=.5;
 NORMAL=normalize((VIEW_MATRIX*vec4(Nb,0.)).xyz);
}
