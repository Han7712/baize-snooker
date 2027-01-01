shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform int kind;uniform float from;
uniform sampler2D timber:filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 q;varying vec3 p;varying vec3 n;
const vec3 LAMP=vec3(1.,.935,.83);
void vertex(){q=VERTEX;p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;}
void fragment(){
 vec3 N=normalize(n);vec3 V=normalize(CAMERA_POSITION_WORLD-p);
 float a=atan(q.x,q.z)*.15915494+.5;
 float along=from+q.y;
 vec3 g=texture(timber,vec2(a*.42,along*.55)).rgb;
 // Ash: long dark chevrons in pale straw-coloured wood.
 float arrow=abs(fract(a*2.+.02*sin(along*9.))-.5)*2.;
 float grain=smoothstep(.45,.92,g.b+.25*sin(arrow*9.+along*3.));
 vec3 c=mix(vec3(.66,.43,.215),vec3(.34,.185,.075),grain*.55);
 float rough=.30,metal=0.;
 if(kind==1){c=vec3(.78,.56,.25);metal=1.;rough=.22;}
 if(kind==2){c=vec3(.045,.17,.24)*(.6+.9*g.b);rough=.95;}
 if(kind==3){c=vec3(.022,.011,.007)*(.5+1.4*g.b);rough=.2;}
 if(kind==4){c=vec3(.012);rough=.8;}
 float lux=0.;
 for(int s=-1;s<=1;s++)for(int j=-1;j<=1;j++){vec3 l=vec3(float(s)*.42,1.34,float(j)*.97)-p;float d2=dot(l,l);l*=inversesqrt(d2);lux+=max(0.,dot(N,l)*.8+.2)*max(l.y,0.)/d2;}
 lux*=.242*.97;
 vec3 R=reflect(-V,N);
 vec2 hit=p.xz+R.xz*(1.34-p.y)/max(.02,R.y);
 float strip=step(.02,R.y)*(1.-smoothstep(1.3,1.6,abs(hit.y)))*(exp(-pow(hit.x*5.5,2.))+exp(-pow((abs(hit.x)-.42)*5.5,2.)));
 float f=.04+.5*pow(1.-max(0.,dot(N,V)),5.);
 vec3 bounce=vec3(.006,.060,.022)*max(0.,-N.y)*1.3;
 EMISSION=c*LAMP*lux*(1.-metal)*2.1+c*bounce*4.+(metal>.5?c*(.25+strip*1.6)*.8:vec3(f*strip*(kind==2||kind==4?0.:2.2)));
 ALBEDO=c*.6;ROUGHNESS=rough;METALLIC=metal;SPECULAR=.35;
}
