#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Ink; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
float a,px;vec3 rgb;
float hash(float x){return fract(51.7264*fract(x*.17314));}
float fill(float d){return 1.-smoothstep(-px,px,d);}
float bell(float x,float w){return exp(-x*x/(w*w));}
vec2 rot(vec2 p,float t){float c=cos(t),s=sin(t);return vec2(c*p.x+s*p.y,c*p.y-s*p.x);}
float oval(vec2 q,vec2 s){return (length(q/s)-1.)*min(s.x,s.y);}
float joinD(float l,float r,float w){float k=max(0.,w-abs(l-r));return min(l,r)-k*k*.25/w;}
void over(vec3 c,float f){f=clamp(f,0.,1.);rgb=rgb*(1.-f)+c*f;a=a*(1.-f)+f;}
const vec3 ivory=vec3(1.,.978,.88),amber=vec3(.96,.365,.002),sun=vec3(1.,.781,.029),tea=vec3(.27,.118,.054);
void main(){
 vec2 p=ground-u._Root.xy;
 float mode=u._Root.z,time=u._Root.w;
 float seed=u._Ink.x,dir=u._Ink.y,level=u._Ink.z,since=u._Ink.w;
 px=clamp(fwidth(p.x)*.56,.006,.063);
 a=0.;rgb=vec3(0);
 vec2 q=rot(p,dir);
 if(mode<.5){
    float arc=sin(3.14159*time);
    float scale=(.83+.17*arc)*(.46+.54*smoothstep(0.,.04,time));
    float tail=level*arc;
    over(vec3(1.,.64,.174),.38*tail*bell(q.x+.33,.36)*bell(q.y,.079));
    over(ivory,.6*tail*bell(q.x+.39,.21)*bell(abs(q.y)-.059,.012+px*.5));
    q=rot(q,.13*sin(seed+time*5.))/scale;
    float egg=oval(q,vec2(.212,.153-.123*clamp(q.x,-.23,.23)));
    over(amber,.69*tail*bell(max(egg,0.),.073));
    over(tea,fill(egg-.034));
    over(mix(vec3(.755,.422,.139),ivory,smoothstep(-.16,.057,p.y-.15*p.x)),fill(egg));
    over(vec3(1.),fill(max(egg,oval(p+vec2(.061,-.062),vec2(.066,.032)))));
 }else{
    float u0=clamp(time/24.,0.,1.);
    float dry=1.-smoothstep(.46,.99,u0);
    float rise=1.-exp(-time*.42);
    if(time<3.){
        float e=oval(q,vec2(.158-.029*time,.154+.034*time));
        over(tea,fill(e-.022));over(ivory,fill(e));
        over(amber,fill(max(e,abs(q.x+.032*sin(q.y*56.))-.025)));
    }
    for(int i=0;i<11;i++){
        float j=float(i),h=hash(j+seed),w=2.4*j+seed;
        vec2 speed=vec2(cos(w),sin(w))*(.34+h*.68);
        vec2 at=rot(speed,-dir)*rise+rot(vec2(.28*rise,0.),-dir);
        at.y+=.23*sin(u0*3.1416)-.49*u0*u0;
        vec2 r=rot(p-at,w+7.*u0);
        if(i<4){
           float d=max(max(abs(r.x)-.078,abs(r.y)-.065+.5*r.x),r.y-.049+.027*sin(r.x*61.));
           over(tea,.75*dry*fill(d-.016));over(mix(vec3(.745,.436,.194),ivory,smoothstep(-.058,.023,r.y)),dry*fill(d));
        }else{
           float d=oval(r,vec2(.117-.078*u0,.036+.025*h));
           over(ivory,.68*dry*fill(d-.019));over(mix(amber,sun,h),dry*fill(d));
        }
    }
 }
 if(a<.002)discard;
 result=vec4(rgb/a,a);
}
