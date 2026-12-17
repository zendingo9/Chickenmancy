#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Spin; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Hue; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
vec3 rgb;float a,px;
float fall(float x,float y,float z){return 1.-smoothstep(x,y,z);}
float fill(float d){return fall(-px,px,d);}
float sq(float x){return x*x;}
float bell(float x,float w){return exp(-sq(x/w));}
float hash(float x){return fract(51.7264*fract(x*.17314));}
vec2 rot(vec2 p,float t){float c=cos(t),s=sin(t);return vec2(c*p.x+s*p.y,c*p.y-s*p.x);}
float oval(vec2 p,vec2 r){return (length(p/r)-1.)*min(r.x,r.y);}
void over(vec3 c,float f){f=clamp(f,0.,1.);rgb=rgb*(1.-f)+c*f;a=a*(1.-f)+f;}
vec3 chalk=vec3(1.,.964,.864),ochre=vec3(.51,.29,.154),dark=vec3(.22,.093,.028);

// A jagged lip, shadowed concave face and alternating back face give the two
// halves different reads as they turn. Smaller flecks cross in front of the pawns.
void chip(vec2 q,float r,float spin,float turn){
 vec2 w=rot(q,spin)/r;
 float cut=w.y+.09*sin(9.*w.x)+.08*sin(16.*w.x);
 float d=max(length(w*vec2(1.,.85))-1.,cut-.04-.45*turn)*r;
 over(dark,.87*fill(d-.028));
 over(mix(chalk,vec3(.80,.57,.35),smoothstep(-.38,.95,w.x-w.y)),fill(d));
 float inside=max(length(w/vec2(.94,.12+.33*abs(turn)))-.96,cut-.04-.45*turn);
 if(turn>.0)over(mix(ochre,chalk,.55+.4*w.y),fill(inside*r));
 over(vec3(1.),.92*fill(max(d,abs(cut-.04-.45*turn)*r-.023)));
}
void main(){
 vec2 p=ground-u._Root.xy;
 float kind=u._Root.z,angle=u._Root.w,phase=u._Spin.x,power=u._Spin.y,age=u._Hue.x,magic=u._Hue.y;
 px=clamp(fwidth(p.x)*.6,.006,.09);rgb=vec3(0);a=0.;
 vec3 gold=vec3(1.,.59,.064),sun=vec3(1.,.965,.58);
 if(kind<.5)discard;
 if(kind<1.5){
    over(vec3(.16,.084,.042),.45*fall(.36,1.1,length(p/vec2(.301,.119)))*(.63+.37*sq(phase*2.-1.)));
 }else if(kind<2.5){
    vec2 path=u._Spin.zw;
    float speed=length(path);
    vec2 forward=path/max(speed,.001);
    float s=-dot(p,forward),across=dot(p,vec2(-forward.y,forward.x));
    float energy=magic*fall(.35,.76,phase);
    if(s>.0&&s<2.25){
        float v=s/2.25;
        over(gold,.46*energy*bell(across,.24)*fall(.04,1.,v));
        for(int j=0;j<4;j++){
            float i=float(j),off=(.15+.073*i)*cos(5.*v+i*1.76+phase*7.)+.095*s*s*abs(forward.x);
            over(mix(gold,sun,.47),energy*bell(across-off,.017+px)*fall(.16,.96,v+.054*i));
        }
    }
    float bust=smoothstep(-.7,2.1,age);
    // Scale only the shell, contact squash and its halo. Keep the release socket and flight.
    vec2 q=rot(p+vec2(0,.16*bust),angle)/.70;
    px/=.70;
    float d=oval(q,vec2((.334+.177*bust)*(1.-.294*clamp(q.y,-1.,1.)),.445-.218*bust));
    over(gold,energy*.89*bell(max(d,0.),.155));
    over(mix(dark,gold,energy),fill(d-.052));
    over(mix(chalk,vec3(.81,.545,.298),smoothstep(-.09,.36,.56*q.x-.72*q.y)),fill(d));
    over(vec3(1.),.97*fill(oval(q-vec2(-.13,.12),vec2(.073,.115))));
    float jag=q.x-.057*asin(sin(q.y*24.))+.07*q.y;
    over(dark,bust*fill(max(d,min(abs(jag),abs(jag-.21+q.y*.84))-.033)));
 }else if(kind<3.5){
    float r=length(p),w=atan(p.y,p.x);
    over(gold,magic*power*bell(r,.72));
    over(sun,magic*power*(.6*bell(r,.47)+bell(r-.37-power*.36,.034)+bell(r-.32-power*.62,.018)));
    for(int j=0;j<7;j++){
        float i=float(j),h=fract(i*.71+age*2.);
        vec2 q=rot(p,i*2.4+angle+age);
        over(sun,power*magic*bell(q.y,.025+px)*bell(q.x-.48-.79*h,.14)*sin(h*3.14));
    }
 }else if(kind>4.5){
    vec2 along=u._Spin.zw;
    vec2 q=vec2(dot(p,along),dot(p,vec2(-along.y,along.x)));
    float b=fract(phase+.31*angle),h=smoothstep(.0,.69,b);
    float extent=power*(.63+.36*h);
    float v=clamp(q.x/extent,0.,1.);
    q.y+=.088*sin(3.14159*v)*sin(angle+6.28*b);
    float d=length(vec2(q.x-v*extent,q.y))-(.037+.082*pow(abs(2.*v-1.),3.));
    float pulse=smoothstep(.0,.22,b)*fall(.67,1.,b);
    over(vec3(.87,.86,.64),pulse*.63*fill(d));
    over(chalk,pulse*.84*fill(abs(d+.014)-.012));
 }else{
    for(int j=0;j<23;j++){
        float i=float(j),v=angle+8.23*i;
        float time=age-2.-hash(v)*3.;
        if(time<=0.)continue;
        float dur=12.+hash(v+21.)*13.;
        float b=time/dur;
        float stage=clamp(b,0.,1.);
        float hop=clamp((b-1.)*2.6,0.,1.);
        float h=(4.*stage*(1.-stage)+.59*hop*(1.-hop))*(.53+1.31*hash(v+7.));
        float phi=j<2?angle*.33+i*3.14159:i*2.4+angle;
        float radius=.94+1.57*hash(v-3.);
        vec2 target=vec2(cos(phi),.62*sin(phi))*radius;
        target.x+=.27*power;
        vec2 offset=target*(stage+.19*hop);
        vec2 q=p-offset-vec2(0,h);
        float f=fall(29.,46.,age);
        float size=(j<2?.279+.037*i:.046+.085*hash(v+14.))*f;
        if(size<.002)continue;
        float spin=phi+(j%2==0?1.:-1.)*(5.+i*.24)*(stage+.36*hop);
        if(j<2)chip(q,size,spin,sin(spin));
        else{
           vec2 w=rot(q,spin);
           float d=max(abs(w.y)+w.x*.4-.63*size,max(-.64*size-w.x,w.x-size));
           if(j%4==0)over(vec3(1.,.65,.035),fill(oval(w,vec2(size,.79*size))));
           else {over(ochre,.94*fill(d-.024*f));over(chalk,fill(d));}
        }
    }
 }
 if(a<.002)discard;
 result=vec4(rgb/a,a);
}
