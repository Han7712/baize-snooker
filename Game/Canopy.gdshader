shader_type spatial;
render_mode cull_disabled;
uniform sampler2D timber:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wool;uniform sampler2D hide;
uniform int mode;
uniform float fade=1.;
varying vec3 p;varying vec3 n;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;}
void fragment(){
 float dither=fract(52.9829189*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))));
 if(fade<.999&&fade<dither+.001)discard;
 vec3 N=normalize(n);
 if(mode==18){
  // Opal glass: brightest over the tubes, a little warmer at the rim.
  float e=smoothstep(.121,.085,abs(abs(p.x)-step(.2,abs(p.x))*.42));
  ALBEDO=vec3(.02);EMISSION=mix(vec3(1.,.80,.56),vec3(1.,.91,.77),e)*mix(1.0,1.75,e);ROUGHNESS=.4;
 }else if(mode==17){
  ALBEDO=vec3(.62,.38,.15);METALLIC=.95;ROUGHNESS=.30;
  float up=1.-smoothstep(1.33,1.52,p.y);
  if(p.y<1.7)EMISSION=vec3(.50,.27,.10)*.30*up*clamp(.55-N.y,0.,1.);
 }else{
  vec2 uv=abs(N.y)>.6?p.xz:abs(N.x)>.5?p.zy:p.xy;
  vec3 t=texture(timber,uv*vec2(1.9,.9)).rgb;
  ALBEDO=vec3(.085,.030,.014)*(.35+1.2*t.b);ROUGHNESS=.38+.2*(1.-t.b);
  if(p.y>2.)EMISSION=ALBEDO*vec3(1.,.66,.36)*.12;
 }
}
