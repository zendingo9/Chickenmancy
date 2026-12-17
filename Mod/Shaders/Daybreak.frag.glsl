#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const float tau=6.283185307;
const vec3 fire=vec3(1.,.419,.045),peach=vec3(1.,.699,.19),ivory=vec3(1.,.98,.831);
float alpha;vec3 rgb;
float hash(float n){return fract(4319.39*sin(n*37.18+5.123));}
float fall(float a,float b,float t){return 1.-smoothstep(a,b,t);}
float bell(float d,float w){return exp(-d*d/(w*w));}
void put(vec3 c,float a){a=clamp(a,0.,1.);rgb=rgb*(1.-a)+c*a;alpha=alpha*(1.-a)+a;}
vec2 dir(float t){return vec2(cos(t),sin(t));}
vec2 turn(vec2 p,float t){vec2 a=dir(t);return vec2(dot(p,a),dot(p,vec2(-a.y,a.x)));}
// A short amber afterimage at the centre gives the eye one last read of the hen.
float egg(vec2 p,vec2 s){return (length(p/s)-1.)*min(s.x,s.y);}
float memory(vec2 p){
    float d=egg(p+vec2(.05,.076),vec2(.47,.34));
    d=min(d,egg(turn(p-vec2(.253,.172),-.31),vec2(.194,.34)));
    d=min(d,length(p-vec2(.34,.398))-.21);
    for(int i=-1;i<=1;i++){
        float k=float(i);
        d=min(d,length(p-vec2(.30+.111*k,.624-.047*abs(k)))-.082);
        d=min(d,egg(turn(p-vec2(-.43,.077+.128*k),-.44-.25*k),vec2(.26-.041*abs(k),.103)));
    }
    d=min(d,max(abs(p.y-.385)+.44*(p.x-.70),.51-p.x));
    for(int i=-1;i<=1;i+=2){
        vec2 v=p-vec2(float(i)*.121,-.476);
        d=min(d,egg(v,vec2(.033,.15)));
        d=min(d,egg(v-vec2(.041,-.124),vec2(.11,.035)));
    }
    return d;
}
void main(){
 float age=u._Root.z;
 if(age>1.86)discard;
 vec2 p=ground-u._Root.xy;
 float px=clamp(fwidth(p.x),.006,.17);
 float r=length(p),s=u._Root.w*17.13;
 float a=atan(p.y,p.x);
 alpha=0.;rgb=vec3(0);
 float reach=1.-exp(-age*11.);
 float ring=reach*4.09;
 put(fire,bell(r,2.98)*fall(.03,.77,age)*.85);
 put(peach,bell(r-ring,.042+px)*fall(.04,.34,age)*(.30+.24*sin(a*5.)));
 // Each shock petal has its own rise and cooling time. The outer light opens before the core.
 if(age<.84&&r<4.6){
    for(int i=0;i<26;i++){
        float j=float(i)+s;float theta=tau*float(i)/26.+hash(j)*.154;
        float z=hash(j+13.);
        float radius=(1.65+2.48*z)*reach;
        vec2 v=turn(p,theta);
        float x=clamp(v.x/max(.01,radius),.0,1.);
        float w=(.035+.14*hash(j+9.))*(1.-.8*x);
        put(mix(peach,ivory,z),bell(v.y,w)*smoothstep(0.,.39,v.x)*fall(radius,radius+.28,v.x)*fall(.045,.32,age));
    }
    for(int i=0;i<29;i++){
        float j=float(i)+s;float z=hash(j+.872);
        float theta=2.39996*float(i)+s;
        float q=age*(1.+z*.47);
        vec2 v=p-dir(theta)*(.93+z*1.21)*reach-vec2(0,q*q*.68);
        float size=(.29+.40*hash(j+8.))*reach*fall(.26,.72,q);
        float d=length(v)-size;
        float l=clamp(.63-dot(v,dir(theta))-.52*q,0.,1.);
        vec3 flame=mix(vec3(.47,.193,.062),vec3(1.,.665,.18),l+fall(.07,.37,q)*.32);
        put(flame,fall(-px,px,d)*fall(.33,.74,q));
        put(ivory,.87*bell(d,.053)*fall(.105,.45,q));
    }
    float edge=r-(.37+1.30*reach)*(.98+.14*sin(a*11.+s)+.101*sin(a*17.-9.*age));
    put(fire,fall(-.18,.46,edge)*fall(.1,.43,age));
    put(peach,fall(-.18,.22,edge+.09)*fall(.077,.36,age));
    put(ivory,fall(-.15,.09,edge+.24)*fall(.16,.37,age));
    put(vec3(1.,1.,.93),bell(r,.77+reach)*fall(.09,.255,age));

 }
 // Flight and adhesion use the same small feathers in Transfer. Keep the
 // light, little amber hen and glints here, independent of contact.
 for(int i=0;i<59;i++){
    float j=float(i)+s*21.,u0=hash(j);
    float q=age*(1.+.64*u0);
    vec2 v=p-dir(j*27.541)*(1.-exp(-q*4.))*(.75+4.34*hash(j+79.))+vec2(0,1.52*age*age);
    if(dot(v,v)>.08)continue;
    v=turn(v,j*27.541);
    float m=fall(.19,1.29,q)*(.8+.2*sin(29.*q+j));
    put(fire,.57*bell(length(v),.119)*m);
    put(ivory,m*bell(v.x,.041+.127*fall(.09,.5,age))*bell(v.y,.017+px*.44));
 }
    if(r<1.35&&age<.31){
       vec2 ghost=p-vec2(0.,.29+age*.55);
       ghost.x*=mod(u._Root.w,2.)>.5?-1.:1.;
       float d=memory(ghost/(.77+.73*age));
       put(ivory,bell(d,.08)*smoothstep(.02,.079,age)*fall(.174,.30,age));
       put(vec3(.91,.339,.024),.91*fall(-px,px,d)*smoothstep(.02,.081,age)*fall(.174,.30,age));
    }
 result=vec4(clamp(rgb/max(alpha,.0001),0.,1.),alpha);
}
