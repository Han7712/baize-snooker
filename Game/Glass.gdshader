shader_type spatial;
render_mode blend_mix,specular_schlick_ggx,cull_back,depth_draw_never;
// Thin tumbler glass: almost clear face-on, bright at the rims.
varying vec3 p;varying vec3 n;varying vec4 lit;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;n=MODEL_NORMAL_MATRIX*NORMAL;lit=COLOR;}
void fragment(){
 vec3 N=normalize(n),V=normalize(CAMERA_POSITION_WORLD-p);float f=pow(1.-abs(dot(N,V)),3.);
 vec3 L=lit.rgb*lit.rgb*4.*3.5+vec3(1.,.935,.83)*lit.a*lit.a*3.;
 ALBEDO=vec3(.0);EMISSION=L*(.05+.55*f);ALPHA=clamp(.10+.75*f,0.,1.);ROUGHNESS=.04;SPECULAR=.8;
}
