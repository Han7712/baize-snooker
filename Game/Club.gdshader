shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,cull_disabled;
// Everything in the room that does not move. Its light was path-traced in Blender and arrives
// in the vertex data (see Tools/Art/bake.py): room lamps in COLOR.rgb, the canopy in COLOR.a,
// the main light direction in UV, grain axis + random offset and edge wear in UV2.
uniform sampler2D wood:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wear:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D leather:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D felt:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D damask:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D prints:source_color,filter_linear_mipmap_anisotropic;
uniform int mode;
uniform float fade=1.;
const vec3 LAMP=vec3(1.,.935,.83);
varying vec3 p;varying vec3 n;varying vec4 lit;varying vec2 oct;varying vec2 tag;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;lit=COLOR;oct=UV;tag=UV2;}
vec3 unoct(vec2 e){e=e*2.-1.;vec3 v=vec3(e,1.-abs(e.x)-abs(e.y));if(v.z<0.)v.xy=(1.-abs(v.yx))*vec2(v.x>=0.?1.:-1.,v.y>=0.?1.:-1.);return normalize(v);}
vec4 tri(sampler2D t,vec3 q,vec3 N,float s){
 vec3 w=pow(abs(N),vec3(5.));w/=w.x+w.y+w.z;
 vec4 a=texture(t,q.zy*s),b=texture(t,q.xz*s),c=texture(t,q.xy*s);return a*w.x+b*w.y+c*w.z;
}
vec3 tri_bump(vec4 t,vec3 N){vec2 g=(t.rg-.5)*2.;vec3 w=abs(N);if(w.y>w.x&&w.y>w.z)return vec3(g.x,0.,g.y);if(w.x>w.z)return vec3(0.,g.y,g.x);return vec3(g,0.);}
void fragment(){
 if(fade<1.){float d=fract(52.9829189*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))));if(fade<d+.001)discard;}
 vec3 N=normalize(n),V=normalize(CAMERA_POSITION_WORLD-p);if(dot(N,V)<-.05)N=-N;
 vec3 D=unoct(oct);
 vec3 room=lit.rgb*lit.rgb*4.*3.5;float can=lit.a*lit.a*3.;
 vec3 L=room+LAMP*can+vec3(.030,.024,.019);
 float amount=max(L.r,max(L.g,L.b));
 vec2 d=abs(p.xz);bool table=d.x<1.13&&d.y<2.04&&p.y<.10;
 float axis=floor(tag.x),seed=fract(tag.x),edge=tag.y;
 vec3 c=vec3(.03),bump=vec3(0.),glow=vec3(0.);float r=.6,metal=0.,spec=.4,strips=0.;
 if(mode==3||mode==4||mode==13||mode==22||mode==16){
  vec3 A=axis<.5?vec3(1.,0.,0.):axis<1.5?vec3(0.,0.,-1.):vec3(0.,1.,0.);
  vec3 a=abs(N)*(1.-abs(A));vec3 F=a.x>a.y&&a.x>a.z?vec3(1.,0.,0.):a.y>a.z?vec3(0.,1.,0.):vec3(0.,0.,1.);
  vec3 C=cross(A,F);
  vec2 q=vec2(dot(p,C)*2.7,dot(p,A)*1.15)+vec2(seed*7.31,seed*13.7);
  vec4 w=texture(wood,q);vec4 u=texture(wear,vec2(dot(p,C),dot(p,A))*2.1+seed*3.);
  float tone=clamp(w.b+(seed-.5)*.16,0.,1.);
  vec3 dark,mid,pale;
  if(mode==13){dark=vec3(.020,.0075,.0036);mid=vec3(.078,.031,.0135);pale=vec3(.165,.078,.034);}
  else if(mode==16){dark=vec3(.014,.006,.003);mid=vec3(.050,.022,.010);pale=vec3(.10,.050,.023);}
  else{dark=vec3(.026,.0075,.0035);mid=vec3(.125,.040,.0145);pale=vec3(.245,.100,.039);}
  c=tone<.5?mix(dark,mid,tone*2.):mix(mid,pale,tone*2.-1.);
  // Interlocked grain flashes light and dark as you move past it.
  float shot=dot(normalize(V+D),A);c*=1.+.26*(w.a-.5)*(1.+2.2*shot);
  bump=(C*(w.r-.5)+A*(w.g-.5))*.55;
  r=.235+.10*(1.-w.b);
  // Use: rubbed edges, hairlines in the lacquer, hand marks, a little dust on flat tops.
  float rub=smoothstep(.34,.80,edge+(u.a-.5)*(table?.40:.18)+(w.b-.5)*.25);
  c=mix(c,pale*1.35+vec3(.02,.012,.006),rub*.62);r=mix(r,.50,rub);
  float top=smoothstep(.75,.98,N.y);
  c+=vec3(.050,.040,.030)*u.b*(.25+.75*top)*.55;bump+=(C*(u.r-.5)+A*(u.g-.5))*(table?.50:.22);
  r+=u.a*(table?.07+.17*top:.05+.05*top)+u.b*.10;c=mix(c,vec3(.20,.18,.16)*.5,top*u.a*.045);
  spec=.5;strips=1.;
 }else if(mode==5||mode==17){
  vec4 u=tri(wear,p,N,3.);float age=smoothstep(.35,.85,u.a);
  c=mix(vec3(.72,.50,.22),vec3(.36,.22,.085),age*.65);c=mix(c,vec3(.86,.64,.32),smoothstep(.45,.9,edge)*.6);
  metal=1.;r=.20+.26*age+u.b*.16;bump=tri_bump(u,N)*.22;strips=1.;
 }else if(mode==28){
  vec4 u=tri(wear,p,N,4.);float gone=smoothstep(.55,.85,edge+(u.a-.5)*.7);
  c=mix(vec3(.62,.43,.17),vec3(.20,.045,.022),gone*.75);metal=mix(.9,.1,gone);r=.36+.2*u.a;bump=tri_bump(u,N)*.3;
 }else if(mode==7||mode==14){
  float s=mode==7?4.6:3.3;vec4 h=tri(leather,p+seed*2.,N,s);
  vec3 base=mode==7?vec3(.150,.058,.021):vec3(.112,.0175,.0140);
  c=base*(.30+1.35*h.b);float rub=smoothstep(.25,.85,edge*.8+h.a*.55);
  c=mix(c,base*2.1+vec3(.02,.012,.008),rub*.42);bump=tri_bump(h,N)*.85;
  r=.36+.22*(1.-h.b)+.12*rub;spec=.42;strips=.55;
 }else if(mode>=19&&mode<=21){
  vec4 f=texture(felt,p.xz*3.1);vec4 f2=texture(felt,p.xz*.83+.3);
  c=(mode==19?vec3(.150,.018,.020):mode==20?vec3(.42,.26,.115):vec3(.016,.058,.064))*(.35+.75*f.b+.55*f2.b);
  c*=1.-.35*smoothstep(.55,.9,f2.a);bump=vec3(f.r-.5,0.,f.g-.5)*1.5;r=.97;spec=.06;
 }else if(mode==12){
  // Oak herringbone.
  vec2 q=mat2(vec2(.7071,-.7071),vec2(.7071,.7071))*p.xz/.082;float k=6.;
  vec2 g=floor(q);float m=mod(g.x-g.y,2.*k);vec2 id,uv;
  if(m<k){id=vec2(g.x-m,g.y);uv=vec2(q.y-g.y,q.x-id.x);}else{id=vec2(g.x+.37,g.y-(2.*k-1.-m));uv=vec2(q.x-g.x,q.y-id.y);}
  float h=fract(sin(dot(id,vec2(127.1,311.7)))*43758.5453);
  vec4 w=texture(wood,vec2(uv.x*.082*2.7,uv.y*.082*1.15)+vec2(h*9.1,h*5.3));vec4 u=texture(wear,p.xz*.9);
  float tone=clamp(w.b+(h-.5)*.34,0.,1.);c=mix(vec3(.035,.014,.006),vec3(.20,.098,.042),tone);
  vec2 f=fwidth(q)*.6;vec2 e=min(vec2(uv.x,uv.y),vec2(1.-uv.x,k-uv.y));
  float gap=min(smoothstep(0.,.022+f.x,e.x),smoothstep(0.,.022+f.y,e.y));c*=mix(.22,1.,gap);
  r=.26+.16*(1.-w.b)+.22*u.a;spec=.5*gap;c+=vec3(.03,.025,.02)*u.b*.5;
  bump=vec3(w.r-.5+(h-.5)*.05,0.,w.g-.5+(fract(h*17.)-.5)*.05)*.35;
 }else if(mode==23){
  vec2 q=abs(N.x)>.55?p.zy:p.xy;vec4 t=texture(damask,q*2.1);vec4 f=texture(felt,q*3.7);
  c=mix(vec3(.0125,.046,.037),vec3(.030,.088,.066),t.b)*(.62+.72*f.b);
  bump=(abs(N.x)>.55?vec3(0.,t.g-.5,t.r-.5):vec3(t.r-.5,t.g-.5,0.))*.9;r=mix(.86,.50,t.b);spec=.3;
 }else if(mode==10||mode==11||mode==25){
  float f=max(0.,dot(N,V));c=vec3(.25,.20,.14);
  glow=mix(vec3(.95,.40,.12),vec3(1.,.66,.36),f)*(mode==10?1.25:mode==11?1.25:1.2)*(.55+.6*f);amount=.3;
 }else if(mode==27){
  c=texture(prints,vec2(tag.x-4.,tag.y)).rgb;r=.22;spec=.35;
 }else if(mode==8){c=vec3(.46,.37,.22)*(.5+texture(felt,p.xy*9.).b);r=.9;spec=.15;}
 else if(mode==9){c=vec3(.010,.008,.007);r=.75;}
 else if(mode==15){c=vec3(.055,.060,.060);r=.05;spec=.9;}
 else if(mode==29){c=vec3(.52,.19,.028);r=.05;spec=.6;glow=vec3(.30,.10,.012)*amount*.9;}
 else if(mode==24){vec4 u=tri(wear,p,N,3.);c=vec3(.13,.12,.11);metal=.9;r=.34+.25*u.a;}
 else if(mode==26){vec4 u=tri(wear,p,N,1.7);c=vec3(.021,.025,.025)+vec3(.05)*u.a*.35+vec3(.07)*u.b*.4;r=.72;}
 else if(mode==30){c=vec3(.62,.57,.44);r=.45;}
 else {c=vec3(.014,.012,.011);r=.85;}
 vec3 Nb=normalize(N+bump-N*dot(N,bump));
 float face=max(dot(N,D),.22);float turn=clamp(max(dot(Nb,D),0.)/face,.15,2.1);
 vec3 col=c*(1.-metal)*L*mix(1.,turn,.85);
 // One broad highlight from the main light, with the energy that was baked at this point.
 vec3 H=normalize(V+D);float nh=max(dot(Nb,H),0.),nv=max(dot(Nb,V),.02),a2=pow(max(r,.12)+.10,4.);
 float gg=a2/(3.1416*pow(nh*nh*(a2-1.)+1.,2.));vec3 f0=mix(vec3(.08*spec),c,metal);
 vec3 fr=f0+(1.-f0)*pow(1.-max(dot(V,H),0.),5.);
 col+=(strips>.5&&table&&N.y>.3?room:L)*fr*min(gg,26.)*.20;
 if(metal>.5)col+=c*L*.22;
 // Close to the table the three strips are close enough to show their shape.
 vec3 R=reflect(-V,normalize(mix(N,Nb,.45)));
 if(strips>0.&&table&&R.y>.03&&can>.05){
  vec2 h=p.xz+R.xz*(1.34-p.y)/R.y;float b=.045+r*r*1.9;float s=0.;
  for(int k=-1;k<=1;k++)s+=1.-smoothstep(.121-b,.121+b,abs(h.x-float(k)*.42));
  s*=(1.-smoothstep(1.46-b,1.46+b,abs(h.y)))*.25/(.25+b);
  float f=metal>.5?.75:.045+.85*pow(1.-max(0.,dot(N,V)),5.);
  col+=(metal>.5?c:vec3(1.))*LAMP*s*f*(metal>.5?3.2:5.2)*strips*clamp(can*1.6,0.,1.);
 }
 EMISSION=col+glow;ALBEDO=metal>.5?c:vec3(0.);ROUGHNESS=r;METALLIC=metal;
 SPECULAR=spec*clamp(amount*7.,.08,1.);AO=clamp(amount*6.,.15,1.);AO_LIGHT_AFFECT=1.;
 NORMAL=normalize((VIEW_MATRIX*vec4(Nb,0.)).xyz);
}
