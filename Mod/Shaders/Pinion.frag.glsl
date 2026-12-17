#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Head; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
float bell(float a,float w){return exp(-a*a/(w*w));}
void main(){
 if(u._Head.w<1.)discard;
 vec2 start=u._Root.xy;
 vec2 vec=u._Root.zw-start;
 float L=max(.01,length(vec));
 vec2 a=vec/L,b=vec2(-a.y,a.x);
 float t=u._Head.x,age=u._Head.y,id=u._Head.z;
 vec2 rel=ground-start;
 float x=clamp(dot(rel,a)/L,0.,1.);
 float arch=.34+.20*mod(id,3.);
 float wave=arch*4.*x*(1.-x);
 float y=dot(rel,b)-wave;
 float px=clamp(fwidth(ground.x),.01,.11);
 float lead=clamp(t,0.,1.);
 vec2 d=rel-a*lead*L-b*(4.*arch*lead*(1.-lead));
 float n=length(d),s=length(rel);
 float taper=smoothstep(-.015,.11,t-x)*(1.-smoothstep(.19,.91,t-x))*step(0.,dot(rel,a))*step(dot(rel,a),L);
 float hair=bell(y,.021+px*.5)*taper;
 float halo=bell(y,.133)*taper;
 float swirl=sin(x*9.-t*5.+id)*sin(x*3.14159);
 hair+=.43*bell(y-.20*swirl,.016+px*.41)*taper;
 float needle=bell(dot(d,a),.183)*bell(dot(d,b),.034+px*.47);
 float seconds=t*u._Head.w/60.;
 float ring=(.14+.96*(1.-exp(-9.*seconds)));
 float crest=bell(s-ring,.028+px*.58)*(.58+.42*sin(atan(rel.y,rel.x)*3.+seconds*13.))*(1.-smoothstep(.1,.45,seconds));
 float light=(hair+.36*halo+bell(n,.37)*.68+needle+bell(n,.13)+crest*.5)*(1.-smoothstep(-1.,9.,age));
 result=vec4(mix(vec3(1.,.43,.037),vec3(1.,.98,.68),clamp(hair+needle+bell(n,.135)+crest,0.,1.)),clamp(light,0.,1.));
}
