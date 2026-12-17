#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _A; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _B; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _C; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _D; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _E; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _F; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _G; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _H; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _I; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _J; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _K; // @default = vec4(0.0,0.0,0.0,0.0)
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

float joinD(float x,float y,float k){float m=max(k-abs(x-y),0.);return min(x,y)-m*m*.25/k;}
float segment(vec2 p,vec2 d,float r,float s){
 float t=clamp(dot(p,d)/max(.0001,dot(d,d)),0.,1.);
 return length(p-d*t)-mix(r,s,t);
}
float tri(float t){return 1.-4.*abs(fract(t)-.5);}
int kindAt(vec2 q){
 ivec2 cell=ivec2(floor(q+.5))+ivec2(5);
 if(any(lessThan(cell,ivec2(0)))||any(greaterThan(cell,ivec2(10))))return 0;
 vec4 row=cell.y<4?u._I:cell.y<8?u._J:u._K;
 return (int(row[cell.y%4])>>(2*cell.x)) & 3;
}
void main(){
 vec2 p=ground-u._Root.xy;
 px=clamp(fwidth(p.x)*.65,.006,.09);
 float life=u._Root.w,side=u._Root.z;
 bool little=side>1.5;
 if(little)side=1.;
 if(side==0.)discard;
 int here=kindAt(p);
 vec2 local=fract(p+.5)-.5;
 float obstacle=here==1?-.15:here==2?length(local)-.176:here==3?max(abs(local.x)-.344,abs(local.y)-.259):3.;
 if(obstacle<-.08)discard;
 vec4 shots[8]=vec4[8](u._A,u._B,u._C,u._D,u._E,u._F,u._G,u._H);
 float white=20.,yolk=20.,shell=20.,rim=20.,foam=20.,beads=20.,bowl=20.,wave=0.,spot=0.,last=999.;
 vec2 glass=vec2(0);
 float sheen=0.;
 // The spill has one optical surface. Blend distances before lighting to lose
 // the dark overlap seams that appear when transparent decals stack.
 for(int j=0;j<8;j++){
    vec4 e=shots[j];float t=e.z-1.,id=e.w;
    if(t<0.||t>life+46.)continue;
    
    // Small clumps share the same continuous meniscus as a large clutch.
    // Work in egg units only after the obstacle tests in world space.
    float amount=little?floor(id/64.):0.;
    if(little)id=mod(id,64.);
    float unit=little?.365+.024*amount:1.;
    vec2 rel=p-e.xy;
    float dist=length(rel);
    if(dist>3.66)continue;
    // Cast a very short shadow from the point of contact for each incoming sheet.
    // A solid interrupts it, low furniture leaves gaps, and white curls round trunks.
    if(kindAt(e.xy+rel*.28)==1||kindAt(e.xy+rel*.54)==1||kindAt(e.xy+rel*.79)==1)continue;
    rel/=unit;dist/=unit;
    float dry=1.-smoothstep(life-3.,life+45.,t);
    float creep=.089*smoothstep(9.,126.,t);
    float spread=(.19+.72*smoothstep(0.,10.,t)+.119*bell(t-11.,5.)+creep)*(.085+.915*dry);
    float torn=smoothstep(.11,.84,hash(.73*id+float(j)*.656));
    float split=smoothstep(3.,22.-6.*torn,t);
    float drag=(split+smoothstep(16.,86.,t)*.41)*(.46+.71*torn)*dry;
    vec2 q=rel*vec2(side,1.);
    float w=atan(q.y,q.x)+id;
    float r=1.50+.153*sin(3.*w)+.124*sin(5.*w+id)+.092*sin(8.*w+2.24)+.044*sin(14.*w+id);
    float outer=length((q-vec2(.19*spread,0))*vec2(.925,1.08))-r*spread;
    float ripple=bell(dist-t*.113,.13)*fall(10.,32.,t);
    wave=max(wave,ripple);
    // A dense membrane stretches and then releases towards one long runner.
    vec2 run=vec2(cos(id),sin(id));
    vec2 heart=q-vec2(.21*drag,.05)-run*.094*split;
    vec2 v=rot(heart,id);
    float dome=(little?1.:.80)*(.18+.30*smoothstep(0.,5.,t)+(.18+.04*torn)*split+.058*bell(t-9.,4.)+creep)*(.015+.985*dry);
    float inner=length(v*vec2(.94,1.15))-(1.+split*(.144*sin(3.*w+.9)+.071*sin(5.*w)+.048*sin(9.*w+id))*(.27+.84*torn))*dome;
    inner=joinD(inner,segment(v,vec2(.99*drag,.18*drag),.43*dome,.136*dome),.17);
    inner=joinD(inner,length(v-vec2(1.04,.18)*drag)-(.16+.122*torn)*dome,.103);
    vec2 fork=vec2(.61,-.56)*drag;
    inner=joinD(inner,segment(v,fork,.35*dome,.16*dome),.11);
    inner=min(inner,length(v-1.27*fork)-.114*dome);
    // Offset threads of white outrun the yolk and pinch off into clear drops.
    for(int n=0;n<5;n++){
        float i=float(n);
        vec2 dir=vec2(cos(id+2.4*i),sin(id+2.4*i));
        float reach=1.59+.63*hash(id+3.2*i);
        float arrive=.17+.83*smoothstep(.0,12.+i*2.,t);
        vec2 lip=dir*reach*arrive*(.06+.94*dry)+vec2(.17*spread,0);
        float bead=(.078+.12*hash(id*7.4+i))*dry;
        outer=joinD(outer,segment(q,lip,.46*spread,(.052+.09*bell(t-16.,9.))*dry),.17);
        outer=joinD(outer,length(q-lip)-bead,.10);
        outer=min(outer,length(q-1.17*lip-vec2(.06,-.08))-bead*.5);
        float bubble=length(q-lip*.71)-(.032+.032*hash(id+i))*dry;
        foam=min(foam,abs(bubble)-.013);
        if(n<2){
           vec2 off=lip*(.66+.12*i);
           inner=min(inner,length(q-off)-bead*.67);
        }
    }
    if(inner<yolk){
        glass=heart/max(dome,.05);sheen=1.-.43*split;
        spot=fill(oval(rot(glass-vec2(-.33,.43),.46),vec2(.25,.098)))+
              fill(length(glass-vec2(.04,.57))-.072);
    }
    outer=max(outer,-obstacle);inner=max(inner,.03-obstacle);
    if(min(inner,outer)<.32)last=min(last,t);
    white=joinD(white,outer,little?.42:.286);
    yolk=joinD(yolk,inner,.112);
    // Chips land independently and stay ivory against the darker wet earth.
    for(int n=0;n<12;n++){
       if(little&&n>4)break;
       float i=float(n),m=hash(id*4.77+i);
       vec2 off=rot(vec2(.78+1.37*m,0),i*2.4+id*.69)*vec2(1.,.74);
       vec2 h=rot(q-off,id+23.4*i);
       float rad=(.054+.084*hash(id+1.4*i)+(n==0?.104:0.))*dry*smoothstep(10.+7.*m,25.+6.*m,t);
       if(rad<.005)continue;
       if(length(h)<rad+.21)last=min(last,t);
       float d=max(length(h)-rad,h.y+rad*.32*tri(h.x*8.));
       shell=min(shell,d);
       bowl=min(bowl,max(d,oval(h,vec2(rad*.86,rad*.48))));
       rim=min(rim,max(d,abs(h.y+rad*.32*tri(h.x*8.))-.019));
    }
 }
 if(last>life+46.)discard;
 float wet=fall(life,life+43.,last);if(little)px*=1.84;
 // A broken reflection of the sky at the meniscus. The centre transmits
 // most of the terrain colour. Light and shadow are derived from the union.
 vec2 norm=normalize(vec2(dFdx(white),-dFdy(white))+.00001);
 float f=dot(norm,vec2(-.56,.83));
 float thin=fall(.0,.21,abs(white));
 float stripe=.5+.5*sin(p.x*5.8+p.y*8.4+1.5*sin(4.*p.x));
 rgb=vec3(0);a=0.;
 over(vec3(.125,.068,.028),.45*wet*fill(white-.055));
 over(vec3(.795,.833,.759),wet*fill(white)*(.34+.27*thin+.10*stripe));
 over(vec3(.986,1.,.90),wet*(.13+.73*smoothstep(-.55,.94,f)+.12*stripe)*bell(white+.053,.043+px*.43));
 over(vec3(1.,.988,.855),wet*fill(white)*(.42*wave+.57*fill(foam)+.24*thin*stripe));
 // A second landing sends a short pressure front through earlier yolks.
 yolk+=wave*.122;
 vec2 yn=normalize(vec2(dFdx(yolk),-dFdy(yolk))+.00001);
 float glint=dot(yn,vec2(-.52,.86));
 float edge=fall(.0,.16,abs(yolk));
 over(vec3(.38,.142,.012),wet*.76*fill(yolk-.052));
 vec3 amber=mix(vec3(.943,.343,.008),vec3(1.,.823,.027),clamp(.59+.24*glass.y-.11*glass.x-.36*edge,0.,1.));
 amber=mix(amber,vec3(1.,.89,.27),edge*smoothstep(-.12,.99,glint));
 over(amber,fill(yolk)*wet);
 over(vec3(1.,.998,.801),wet*fill(yolk)*(spot*sheen+.67*bell(yolk+.076,.035+px*.26)*smoothstep(.35,.95,glint)));
 over(dark,.76*wet*fill(shell-.032));
 over(chalk,wet*fill(shell));over(vec3(.698,.47,.282),wet*.77*fill(bowl));over(vec3(1.),wet*fill(rim));
 if(a<.004)discard;
 result=vec4(rgb/a,a);
}
