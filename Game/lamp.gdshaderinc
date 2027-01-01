// The canopy: three opal strips 1.34 m above the slate, integrated analytically.
const float LAMP_H=1.34;
const float LAMP_Z=1.46;
const float STRIP=.242;
const vec3 LAMP=vec3(1.,.935,.83);
uniform vec4 centres[22];

// Irradiance from the strips on a surface with normal n, sampled five times per strip,
// with soft shadows from nearby balls. skip = index of the ball being shaded.
float canopy_light(vec3 p,vec3 n,int skip){
 // No cap on neighbours: in a pack the ball that matters is often the seventh nearest.
 int near[22];int count=0;
 for(int i=0;i<22;i++){
  if(i==skip)continue;
  vec3 v=centres[i].xyz-p;
  if(dot(v,v)<.0225){near[count]=i;count++;}
 }
 float sum=0.;
 for(int s=-1;s<=1;s++)for(int j=-2;j<=2;j++){
  vec3 l=vec3(float(s)*.42,LAMP_H,float(j)*.584)-p;
  float d2=dot(l,l);float inv=inversesqrt(d2);l*=inv;
  float c=max(dot(n,l),0.)*max(l.y,0.)/d2;
  if(c<=0.)continue;
  float lit=1.;
  for(int k=0;k<count;k++){
   vec3 v=centres[near[k]].xyz-p;
   float t=dot(v,l);
   if(t<=0.)continue;
   float d=sqrt(max(0.,dot(v,v)-t*t));
   float soft=.0015+t*.20;
   float reach=1.-smoothstep(.0144,.0225,dot(v,v));
   lit*=1.-smoothstep(-soft,soft,.02625-d)*reach;
  }
  sum+=c*lit;
 }
 return sum*STRIP*.584;
}
