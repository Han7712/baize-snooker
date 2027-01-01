shader_type canvas_item;
uniform float grain=1.;
uniform float foot=0.;
uniform float dim=0.;
uniform float left=0.;
float hash(vec2 q){vec3 a=fract(vec3(q.xyx)*.1031);a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);}
void fragment(){
 vec2 q=(UV-.5)*vec2(1.06,1.);
 float r=dot(q,q)*2.;
 float edge=.66*smoothstep(.18,1.05,r);
 float bar=foot*(.34*pow(max(0.,UV.y*3.6-2.6),1.4)+.74*pow(max(0.,1.-UV.y*5.2),1.05));
 float a=1.-(1.-edge)*(1.-bar)*(1.-dim)*(1.-left*.74*(1.-smoothstep(.0,.56,UV.x)));
 float g=(hash(FRAGCOORD.xy+fract(TIME)*vec2(521.,313.))-.5)*.017*grain*(1.-dim)*(1.-left*.74*(1.-smoothstep(.0,.56,UV.x)));
 COLOR=vec4(vec3(.012,.011,.010)+vec3(max(0.,g)*8.),clamp(a+abs(g)*.55,0.,1.));
}
