#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Head; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Step; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Wings; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Act; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _ColorKey; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Drift; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Ground; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Train; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Dame; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Labour; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Feet; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Effort; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
const float tau=6.283185307;
const vec3 ink=vec3(.102,.048,.028), gold=vec3(1.,.57,.028), butter=vec3(1.,.93,.56);
float px,alpha,edge;vec3 rgb;
float sq(float a){return a*a;}
float bell(float x,float w){return exp(-sq(x/w));}
float fall(float a,float b,float t){return 1.-smoothstep(a,b,t);}
vec2 rot(vec2 p,float t){float c=cos(t),s=sin(t);return vec2(c*p.x+s*p.y,c*p.y-s*p.x);}
// Use the local surface normal for distance. Scaling all distances by the short
// radius stretched the aura of each flight feather right into the quad edge.
float oval(vec2 p,vec2 rad){
 vec2 v=p/rad;float k=length(v);
 return k<.0001?-min(rad.x,rad.y):k*(k-1.)/length(v/rad);
}
float cap(vec2 p,vec2 a,vec2 b,float r){
 vec2 d=b-a;return length(p-a-d*clamp(dot(p-a,d)/max(.00001,dot(d,d)),0.,1.))-r;
}
float meld(float a,float b,float w){float v=max(w-abs(a-b),0.);return min(a,b)-v*v*.25/w;}
void over(vec3 c,float a){a=clamp(a,0.,1.);rgb=rgb*(1.-a)+c*a;alpha=alpha*(1.-a)+a;}
void paint(float d,vec3 c,float w){
 edge=min(edge,d-w);over(mix(c,ink,smoothstep(-px,px,d)),fall(-px,px,d-w));
}
float fan(vec2 p,float reach,float fluff){
 // Coverts sit above three staggered primaries. The pinion length is independent of the breast.
 float f=oval(p-vec2(.10,0),vec2(.254,.157));
 for(int j=-1;j<=1;j++){
    float i=float(j);
    vec2 v=rot(p,i*(.29+.13*fluff));
    float l=reach-.061*abs(i);
    f=min(f,oval(v-vec2(l*.59,.016*i),vec2(l*.48,.081+.016*fluff)));
 }
 return f;
}
// The bird supplies the pigment. The canopy is asymmetric in profile, with
// the lower vanes folding in as they pass the rump. Tip lag and foreshortening
// make a single long feather trace a loop instead of spinning a flat decal.
vec3 coat(float id){
 if(id==1.)return vec3(.97,.735,.414);
 if(id==2.)return vec3(.98,.964,.896);
 if(id==3.)return vec3(.852,.482,.226);
 if(id==4.)return vec3(.915,.858,.74);
 return vec3(1.,.917,.747);
}
void train(vec2 p,float by,float op,float phase,vec2 rear,float fx,float pulse){
 float id=u._Root.w;
 vec3 bone=coat(id),sunlit=mix(bone,vec3(1.),.23);
 float kick=u._Labour.z;
 float side=abs(rear.x),signX=rear.x<0.?-1.:1.;
 float up=rear.y;
 float behind=smoothstep(.46,.99,-up);
 vec2 base=vec2(.294*rear.x,by+.095+.14*up+.034*pulse);
 vec2 v=p-base;
 if(dot(v,v)>3.61)return;
 float reach=.22+.78*op;
 float lift=op*(.493+.045*pulse-.080*kick+.038*sin(2.*phase+id));
 float tip=.707+.039*cos(id*2.17);
 float disk=.94-.313*side*side;
 float dir=id==1.||id==4.?-1.:1.;
 // Backmost quills pass behind the folded ones. Sort by depth, including
 // the two short secondary feathers, instead of painting an axle on top.
 float closest[7],depth[7];vec3 pigments[7];
 for(int i=0;i<7;i++){
    float j=float(i);
    float w=phase+j*tau/7.+.059*sin(j*5.3+id);
    float reachJ=reach*(.87+.095*cos(j*2.81)+.169*step(5.,j));
    float angle=w-dir*.76;
    float d=cos(angle);
    float high=sin(angle);
    depth[i]=cos(w-dir*.38)*(.82+.16*side)+.04*j;
    // The butt is rooted in the back. The rachis lifts first and bends
    // toward the following feather. Fit six tapered pieces to its curve.
    vec2 a=vec2(0);
    float z=10.,h=0.,rib=10.;
    float spread=reachJ*disk;
    float fat=(.119+.047*(.5+.5*cos(w*2.3+j))+.023*kick)*(.54+.46*op);
    for(int k=1;k<=6;k++){
        float t=float(k)/6.;
        float theta=w-dir*(.76*t*t+.065*kick);
        float down=sin(theta);
        float bend=t*(1.-t);
        float x=rear.x*(.682*t-.272*bend)+spread*cos(theta)*t;
        float y=lift*t+.099*t+.249*up*t+.726*bend*op+tip*down*t;
        // A rear view reveals the comb above the foreshortened fan.
        y+=.155*t*min(0.,-up)*down;
        y-=behind*(.319*t+.118*t*down+.32*bend);
        vec2 b=reachJ*vec2(x,y);
        vec2 l=b-a;
        float g=clamp(dot(v-a,l)/max(.0001,dot(l,l)),0.,1.);
        float u0=t-(1.-g)/6.;
        float width=fat*(.46+.59*sin(3.02*u0))*(1.-.865*smoothstep(.77,1.,u0));
        float m=length(v-a-g*l);
        if(m-width<z){z=m-width;h=u0;rib=m;}
        a=b;
    }
    closest[i]=z;
    vec3 c=mix(bone*(.55+.155*d),sunlit,.24+.42*h+.19*high+.16*d);
    c=mix(c,bone*.57,.52*bell(h-.74,.086)*step(4.5,j));
    c=mix(c,sunlit,.53*fall(.008,.022+px,rib)*smoothstep(.20,.42,h));
    pigments[i]=c;
 }
 // Resolve visible face and soft anti-aliased rim. A single dark contour
 // around the silhouette leaves the pale shafts legible at colony scale.
 float border=10.;float lead=-10.;vec3 color=bone;
 for(int i=0;i<7;i++){
    float z=closest[i];
    border=min(border,z);
    float rank=depth[i]-max(0.,z+.005)*32.;
    if(z<.050+px&&rank>lead){
        lead=rank;
        color=mix(pigments[i],mix(ink,bone,.27),.83*smoothstep(-.026-px,.015+px,z));
    }
 }
 float show=smoothstep(.0,.26,op);
 over(ink,show*fall(-px,px,border-.057));
 over(color,show*fall(-px,px,border));
 // Compact shingled coverts remain in the rump even at full extension.
 float f=10.;
 for(int k=-1;k<=1;k++){
    float j=float(k);
    vec2 q=v*vec2(signX,1.);
    q.x-=j*(1.-side)*.108;
    q=rot(q,1.37-.72*side+.44*j+.102*pulse-.21*kick);
    f=min(f,oval(q-vec2(.166*reach,.03*j),vec2(.287*reach,.116)));
 }
 over(mix(ink,bone,.23),show*fall(-px,px,f-.039));
 over(mix(bone*.83,sunlit,smoothstep(-.14,.29,v.y)),show*fall(-px,px,f));
 float glint=length(p-rear*.69-vec2(0.,.082+by));
 over(butter,fx*op*u._Labour.w*bell(glint,.178)*.75);
}
void main(){
 vec2 s=ground-u._Root.xy;
 float t=u._Root.z,id=u._Root.w,seed=id*4.31;
 float fx=u._ColorKey.w,charge=u._ColorKey.x;
 float hot=u._Drift.w*smoothstep(.04,.28,charge),feed=u._ColorKey.y,alert=u._ColorKey.z;
 float face=u._Head.x,look=u._Head.y,north=u._Head.z,up=u._Head.w;
 float speed=u._Step.x,phase=u._Step.y,bank=u._Step.z,pulse=u._Step.w;
 float wing=u._Wings.x,flap=u._Wings.y,shake=u._Wings.z,ruff=u._Wings.w;
 float crouch=u._Act.x,rise=u._Act.y,jab=u._Act.z,hurt=u._Act.w;
 float spreadTail=u._Train.y;

 float front=1.-abs(face),axis=face>=0.?1.:-1.;
 float scr=u._Ground.y,rt=u._Ground.x,bound=u._Ground.z;
 float size=.62*(.972+.065*cos(seed))*(.84+.16*smoothstep(.0,.18,t))*(1.+.085*hot+.072*ruff);
 float big=step(.01,u._Dame.x),brace=u._Dame.y,cry=u._Dame.z;
 brace+=max(0.,spreadTail);
 cry+=u._Labour.y;
 if(big>.5)size=u._Dame.x;
 px=clamp(fwidth(s.x)*.59/size,.003,.074);rgb=vec3(0);alpha=0.;edge=10.;
 vec2 p=s/size;
 float pogo=abs(sin(tau*phase));
 float hop=pogo*speed*(.055+.055*hot);
 float groundY=-.553;
 over(vec3(.076,.036,.009),fall(.3,1.,length((p-vec2(0,groundY))/vec2(.66,.125)))*.34/(1.+2.6*rise));
 // A short rake sends two unequal showers of real-coloured earth behind the toes.
 if(scr>0.)for(int i=0;i<10;i++){
    float j=float(i);
    float a=clamp((rt-.19-.4*step(5.,j)-.033*mod(j,4.))/.34,0.,1.);
    vec2 crumb=vec2(-face*(.14+a*(.43+.127*mod(j,5.))),groundY+(.17+.049*mod(j,3.))*4.*a*(1.-a));
    over(mix(vec3(.19,.09,.048),vec3(.77,.55,.26),mod(j,2.)),scr*fall(.0,.05+px,length(p-crumb))*sin(3.14159*a));
 }
 float opener=max(fall(.18,.67,t),big*(1.-u._Dame.w));
 float ruffleLight=bell(charge-.18,.25)*u._Drift.w;
 if(fx>.5){
    float shine=max(opener,ruffleLight);
    vec2 uv=p-vec2(0,groundY);uv.y*=3.1;
    float r=length(uv),ang=atan(uv.y,uv.x);
    over(gold,.44*shine*bell(r,.85));
    for(int i=0;i<3;i++){
        float fi=float(i),a=t*8.+fi*2.14+id;
        float w=abs(r-.63-.16*fi-.165*shine);
        over(mix(gold,butter,.5+.5*sin(a+ang)),shine*bell(w,.025+px)*smoothstep(-.9,.16,sin(ang+a)));
    }
    vec2 v=u._Drift.xy/max(length(u._Drift.xy),.00001);
    vec2 trail=vec2(-dot(s,v),dot(s,vec2(v.y,-v.x)));
    for(int i=0;i<8;i++){
        float j=float(i),h=fract(.217*j+3.41*t+id*.61);
        float l=.48+1.72*h;
        float z=.215*sin(j*9.14+seed)+.031*sin(13.*h+j);
        over(mix(gold,butter,.56),(.3+.67*hot)*speed*fall(.52,1.,h)*bell(trail.x-l,.38)*bell(trail.y-z,.015+px*.52));
    }
    for(int i=0;i<12;i++){
        float j=float(i),ph=fract(.281*j+1.02*t+id*.31);
        vec2 w=p-vec2((.64+.35*ph)*sin(j*53.+id),-.47+ph*1.71);
        over(butter,(shine+.65*hot)*sin(3.14*ph)*bell(length(w),.018+px));
    }
 }
 float nearSide=1.-smoothstep(-.76,-.53,u._Train.w);
 if(spreadTail>.001&&nearSide<1.)train(p,rise-crouch,spreadTail,u._Train.x,u._Train.zw,fx,pulse);
 if(abs(p.x)<1.83&&p.y<2.04&&p.y>-1.53){
    vec3 bone=coat(id);
    bone=mix(bone,vec3(1.,.77,.344),hot*.26);
    vec3 lit=mix(bone,vec3(1.),.23);
    float ruffSize=hot+.65*ruff;
    float drive=smoothstep(.001,.125,speed);
    float by=.018+.017*pulse+hop+rise-crouch+.032*pogo*drive+.024*scr*sin(rt*tau*2.);
    vec2 body=vec2(.038*shake-.054*face,by);
    // The stance foot travels back as far as the body advances. The other folds and recovers.
    for(int i=0;i<2;i++){
        float k=float(i)*2.-1.,q=fract(phase+.5*float(i));
        float swing=sin(3.14159*clamp((q-.5)*2.,0.,1.));
        float stepX=q<.5?.5-q*2.:-.5+(q-.5)*2.;
        float groundLift=rise+drive*(.117+.06*speed)*swing;
        float stride=(.42+.36*speed)*drive*stepX*(1.-bound);
        float scrape=clamp((rt-.418*float(i))/.51,0.,1.);
        stride+=scr*(.32*smoothstep(.0,.28,scrape)-.70*smoothstep(.28,.63,scrape)+.38*smoothstep(.63,1.,scrape));
        groundLift+=scr*.134*bell(scrape-.17,.121)+bound*(.154+.04*k);
        stride-=bound*(.19+.041*k);
        float spread=mix(.132,.043,drive*abs(face))+.106*brace;
        vec2 foot=vec2(spread*k+stride*face,groundY+.033+groundLift+.29*north*stride);
        foot+=u._Train.zw*u._Labour.x;
        vec2 hock=vec2(.101*k-.099*face+stride*face*.54,groundY+.154+rise+.07*drive*swing-.38*crouch+.123*bound);
        if(big>.5){
           // An asymmetric toe spread belongs to the mortar hen alone. The ankle
           // takes up the body's motion even when both toes stay in the dirt.
           bool lead=k*face>0.;
           float high=lead?u._Feet.z:u._Feet.w;
           foot=vec2(face*(lead?u._Feet.x:u._Feet.y),groundY+.033+rise+high);
           hock=vec2(.46*foot.x-.066*face,groundY+.17+rise-.37*crouch+.63*high);
           swing=high*5.;drive=1.;
        }
        float leg=cap(p,body+vec2(.106*k,-.18),hock,.037);
        leg=min(leg,cap(p,hock,foot,.030));
        float toeTilt=swing*.056*drive;
        leg=min(leg,cap(p,foot-vec2(.031*face,0),foot+vec2(.116*face+.066*k*front,-.008-toeTilt),.030));
        leg=min(leg,cap(p,foot,foot+vec2(.063*face+.04*k*front,-.048-toeTilt),.022));
        paint(leg,mix(vec3(.81,.376,.025),gold,float(i)),.033);
    }
    float fwing=wing*(.55+.45*sin(flap)),flick=wing*sin(flap+.4);
    if(wing>.025){
        vec2 far=p-body-vec2(.07*face,.06);
        far.x*=axis;
        paint(fan(rot(far,2.76-1.25*fwing-big*u._Effort.w),.34+.40*wing,wing),bone*.75,.044);
    }
    vec2 q=rot(p-body,bank*face);
    float tail=10.;
    for(int i=-1;i<=1;i++){
        float j=float(i);
        vec2 anchor=vec2(-.34*face,.06-.10*north*front);
        vec2 v=q-anchor;v.x*=-axis;
        v=rot(v,.45+.29*j+.18*speed+.105*pulse+.18*shake+.20*hot+.32*big*ruff);
        float extent=(.26+.034*big-.028*abs(j))*(1.-.57*front);
        tail=min(tail,oval(v-vec2(extent*.65,.048*j),vec2(extent,.108+j*.008)));
    }
    float trunk=oval(q,vec2(.485-.087*front+.043*hot,.352+.018*pulse+.035*hot));
    // Head slip has a long hold and a short forward catch on every step.
    float slip=u._Ground.w+.072*scr*sin(rt*2.*tau);
    float eyeX=(.282+.16*speed+.248*feed+.18*jab)*face+(.124+slip)*look;
    float eyeY=by+.429-.119*speed+.208*alert-.56*feed+.04*up+.052*shake-.68*hop+.026*sin(t*8.+seed)-.10*jab-.106*scr;
    eyeY+=.189*max(0.,spreadTail)*smoothstep(.4,.95,north);
    eyeY+=big*(u._Effort.x+.016*cry-.065*brace-.229*jab+.056*wing);
    eyeX-=big*(.043*(look-face)+.121*cry*face);
    vec2 head=vec2(eyeX,eyeY);
    vec2 dome=p-head;
    vec2 throat=body+vec2(.192*face,.04);
    float neck=cap(p,throat,head,.196+.014*hot+.013*big);
    float skull=oval(dome,vec2(.227,.23));
    float flesh=meld(meld(trunk,neck,.155),skull,.071);
    flesh=meld(flesh,tail+.027*max(spreadTail,0.),.035);
    // The mantle lifts as a series of individual hackles when the flock changes.
    if(ruffSize>(big>.5?.30:.01))for(int j=0;j<5;j++){
        float n=float(j);
        vec2 root=vec2(-.33+.124*n,.24+.094*sin(.71*n));
        vec2 v=rot(q-root,.73*face+.20*shake);
        flesh=min(flesh,oval(v,vec2(.085,.151*ruffSize*(.91+.11*sin(t*24.+n)))));
    }
    float scallop=10.;
    for(int i=-1;i<=1;i++){
        float j=float(i);
        vec2 knob=vec2(.107*j-.035*look+.019*shake-.069*feed*face,.219+.064*(1.-abs(j))+.011*pulse);
        if(big>.5)knob+=vec2(-.059*face*u._Effort.y,-.035*abs(u._Effort.y)+.012*j*u._Effort.y);
        scallop=min(scallop,oval(dome-knob,vec2(.075,.103+.012*j*look)));
    }
    paint(scallop,vec3(.90,.072,.084),.043);
    vec3 fluff=mix(bone*.79,lit,smoothstep(-.37,.24,q.y+.12*q.x*face));
    fluff=mix(fluff,lit,smoothstep(.02,.30,dome.y+.285)*.25);
    paint(flesh,fluff,.066-.016*big);
    if(big>.5){
       vec2 w=dome*vec2(1.,1.17);
       float bib=length(w)+.024*cos(11.*atan(w.y,w.x));
       over(vec3(.85,.43,.10),.47*fall(-px,px,flesh)*fall(.40,.44,bib)*smoothstep(.28,.38,bib)*fall(-.2,-.13,dome.y));
    }
    float tailStroke=abs(oval(q-vec2(-.42*face,.083),vec2(.141,.095)));
    over(bone*.77,.30*fall(.0,.016,tailStroke)*fall(-.003,.0,flesh));
    vec2 v=q-vec2(.092*face,.052);
    v.x*=-axis;
    float ang=-.335-.23*speed+1.62*fwing+.103*shake+.056*pulse;
    float penn=fan(rot(v,ang),.435+.345*wing+.048*hot,wing+.18*hot);
    if(front>.48){
        for(int i=-1;i<=1;i+=2){
            vec2 w=(q-vec2(float(i)*.266,.082))*vec2(float(i),1.);
            paint(fan(rot(w,-1.14+1.79*fwing),.274+.36*wing,wing),bone*.93,.026);
        }
    }else paint(penn,mix(bone*.92,lit,.54+.37*sin(flap)*wing),.018+.018*wing);
    // A front view keeps two eyes as the beak crosses the midline. The back view hides them.
    float back=smoothstep(.31,.77,up)*(1.-abs(look));
    float facing=1.-abs(look);
    if(back<.58){
        vec2 mouth=dome-vec2(.227*look-.061*feed*face,-.043-.139*feed+.019*up-.025*facing);
        float bf=look>=0.?1.:-1.;
        paint(oval(mouth-vec2(-.028*look,-.075),vec2(.051,.072)),vec3(.89,.1,.045),.021);
        vec2 bill=vec2(mouth.x*bf,mouth.y);
        bill=rot(bill,-1.01*feed-.13*speed);
        float beak=max(abs(bill.y)-.066+.429*bill.x,max(-.039-bill.x,bill.x-.147));
        if(facing>.52)beak=max(abs(mouth.x)-.069-.508*mouth.y,max(mouth.y-.026,-.104-mouth.y));
        if(big>.5&&u._Effort.z>.01){
           float g=u._Effort.z;
           vec2 low=rot(bill+vec2(0,.035+.024*g),-.69*g);
           float jaw=max(abs(low.y)-.042+.26*low.x,max(-.049-low.x,low.x-.135));
           paint(jaw,mix(gold,vec3(1.,.34,.02),g),.024);
        }else if(cry>.01){
           vec2 low=rot(bill+vec2(0,.054),-.52*cry);
           float jaw=max(abs(low.y)-.037+.24*low.x,max(-.036-low.x,low.x-.119));
           paint(jaw,vec3(1.,.44,.02),.018);
        }
        paint(beak,gold,.024);
        float blink=bell(fract(.405*t+.233*id)-.67,.018);
        float radius=.069*(1.-.68*max(max(blink,hurt),.95*cry));
        for(int j=0;j<2;j++){
            if(j==1&&facing<.51)continue;
            vec2 eye=dome-vec2((.079+.036*feed)*look+(j==0?1.:-1.)*.127*facing,.044+.013*up-.046*feed);
            over(ink,fall(-px,px,oval(eye,vec2(.067,radius))));
            over(vec3(1.),.94*fall(.006,.021+px*.24,length(eye-vec2(.014,.018)))*(1.-blink));
        }
    }
    over(vec3(1.,.32,.08),(1.-big)*hurt*.35*fall(.0,px,edge));
    if(fx>.5){
        float z=max(edge,0.);
        float glow=(.31+.49*hot+.48*opener+.32*ruffleLight)*(.96+.13*pulse)
          *fall(1.39,1.82,abs(p.x))*smoothstep(-1.52,-.90,p.y)*fall(1.8,2.04,p.y);
        glow*=1.-.83*max(0.,spreadTail);
        float outer=smoothstep(-px*.8,px,edge);
        over(gold,glow*exp(-z*5.4)*outer);
        over(butter,glow*bell(z-.023,.028)*outer);
        over(vec3(1.,.89,.46),ruffleLight*.24*fall(0.,.09,edge));
    }
 }
 if(spreadTail>.001&&nearSide>.0){
     vec3 prior=rgb;float origA=alpha;
     train(p,rise-crouch,spreadTail,u._Train.x,u._Train.zw,fx,pulse);
     rgb=mix(prior,rgb,nearSide);alpha=mix(origA,alpha,nearSide);
 }
 result=vec4(clamp(rgb/max(alpha,.0001),0.,1.),clamp(alpha,0.,1.)*mix(1.,u._Dame.w,big)*(1.-clamp(-spreadTail,0.,1.)));
}
