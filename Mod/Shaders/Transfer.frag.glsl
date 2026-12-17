#version 450
layout(location=0) in vec2 ground;
layout(location=0) out vec4 result;
layout(set=2,binding=0) uniform MaterialUniforms {
 vec4 _Root; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Detail; // @default = vec4(0.0,0.0,0.0,0.0)
 vec4 _Motion; // @default = vec4(0.0,0.0,0.0,0.0)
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

const vec3 sunny=vec3(1.,.715,.018),pale=vec3(1.,.939,.61),honey=vec3(.98,.30,.006);
float sat(float v){return clamp(v,0.,1.);}
float mixD(float x,float y,float k){float m=max(k-abs(x-y),0.);return min(x,y)-m*m*.25/k;}
float line(vec2 p,vec2 tip,float w,float e){
 float v=sat(dot(p,tip)/max(.00001,dot(tip,tip)));
 return length(p-v*tip)-mix(w,e,v);
}
// Preserve a legible silhouette at 8 to 20 pixels. The centre shaft stays
// narrower than the vanes when the feather rolls towards the camera.
void feather(vec2 p,float span,float angle,float roll,float light,float opacity){
 vec2 q=rot(p,angle)/span;
 float s=q.x+.46;
 q.y-=(q.x*q.x-.079)*.39;
 float bow=pow(max(0.,4.*s*(1.-s)),.78);
 float vane=(.097+.088*roll)*bow;
 float notch=smoothstep(.68,.97,fract(s*4.7-abs(q.y)*4.3));
 vane*=1.-.48*notch*smoothstep(.035,.135,abs(q.y));
 float d=max(abs(q.y)-vane,abs(s-.5)-.5)*span;
 float vein=max(abs(q.y)-.021,abs(q.x+.064)-.511)*span;
 float shape=min(d,vein);
 over(vec3(1.,.51,.024),light*opacity*.54*bell(max(shape,0.),.083));
 over(mix(vec3(.235,.12,.067),honey,light),opacity*.92*fill(shape-.024));
 over(mix(vec3(.92,.789,.56),vec3(1.,.994,.898),smoothstep(-.14,.08,q.y)+.055),opacity*fill(d));
 over(mix(ochre,chalk,fall(-.34,-.16,q.x)),opacity*.78*fill(vein));
 over(chalk,opacity*fill(max(d,abs(q.y-.07)*span-.017)));
}
void goo(vec2 p,vec2 size,float seed,float hang,float opacity){
 float phi=atan(p.y,p.x);
 float w=oval(p,size)+.014*sin(phi*5.+seed)+.023*cos(phi*3.+seed);
 float y=oval(p+vec2(.009,.008),size*vec2(.82,.86))+.014*sin(phi*4.+seed);
 for(int i=0;i<3;i++){
    float j=float(i),u=hash(seed+2.14*j);
    vec2 b=vec2((j-1.)*size.x*(.54+.32*hash(seed*3.5+j)),-.029);
    vec2 tip=vec2(.036*sin(j+seed),-size.y-(.19+1.17*u)*hang);
    w=mixD(w,line(p-b,tip,.055,.022),.04);
    w=min(w,length(p-b-tip)-.043);
    if(i==0||u>.69){
       y=mixD(y,line(p-b,tip*.86,.043,.022),.027);
       y=min(y,length(p-b-tip*.86)-.033);
    }
 }
 over(dark,opacity*.62*fill(w-.028));
 over(vec3(1.,.984,.87),opacity*.69*fill(w));
 over(chalk,opacity*.60*fill(abs(w+.013)-.012));
 over(mix(honey,sunny,sat(.67+p.y*3.-.4*smoothstep(-.051,.0,y))),opacity*fill(y));
 over(pale,opacity*fill(max(y,abs(y+.03)-.017))*smoothstep(-.08,.06,p.y-.72*p.x));
 over(vec3(1.,1.,.92),opacity*fill(oval(p-vec2(-.26*size.x,.33*size.y),vec2(.057,.029))));
}
void main(){
 vec2 p=ground-u._Root.xy;
 float kind=u._Root.z,scale=u._Root.w;
 float seed=u._Detail.x,f=u._Detail.y,face=u._Detail.z,count=u._Detail.w;
 float t=u._Motion.x,boot=u._Motion.y;
 a=0.;rgb=vec3(0);
 px=clamp(fwidth(p.x)*.58,.005,.069);
 float drip=(1.-exp(-2.9*t))*.142+.049*smoothstep(.2,6.,t);
 if(kind<1.5){
   feather(p,scale,face,abs(cos(t*(6.1+hash(seed)*5.8)+seed)),fall(.19,1.19,t),f);
 }else if(kind<2.5){
   vec2 q=rot(p,face+.16*sin(seed));
   float size=.33+.62*sqrt(scale)+.11*hash(seed);
   q.y+=.039*sin(q.x*8.+seed);
   q.x*=.84+.38*hash(seed+2.);
   q/=size;
   float d=min(oval(q-vec2(.052,.0),vec2(.126,.071+.037*hash(seed))),oval(q+vec2(.135,.0),vec2(.064,.069)));
   d=min(d,length(q+vec2(.23,.059*sin(seed)))-.036);
   d=min(d,length(q-vec2(.132,.13*cos(seed)))-.042);
   d=mixD(d,line(q,vec2(-.26,.046),.036,.014),.03);
   // A soft dragged tongue precedes the broken beads. Only the wettest
   // steps still have enough albumen to bridge most of the previous stride.
   float drag=.23+(.18+.25*hash(seed+4.))*sqrt(scale);
   vec2 tip=vec2(-drag,.097*sin(seed*2.));
   float smear=line(q,tip,.073,.007);
   d=mixD(d,smear,.029);
   for(int j=0;j<5;j++){
     float n=float(j),h=hash(seed+n);
     d=min(d,length(q-tip*(.6+.114*n)-vec2(.036*h,(h-.5)*.135))-.009-.032*hash(seed+2.1*n));
   }
   float v=f*(.06+.84*sqrt(scale));
   over(chalk,.33*v*fill(line(q,tip*1.07,.101,.019)));
   over(dark,.56*v*fill(d-.03));over(chalk,.59*v*fill(d-.019));
   over(mix(honey,sunny,.54+.32*hash(seed)),.94*v*fill(d)*(.49+.51*smoothstep(-drag,-.14,q.x)));
   over(pale,.93*v*fill(oval(q-vec2(.076,.024),vec2(.051,.02))));
 }else{
   p/=scale;px/=scale;
   float dir=face==1.?1.:face==3.?-1.:0.;
   float side=dir==0.?(face==2.?1.:-1.):dir;
   float jitter=.029*cos(seed*2.636);
   if(kind<5.5){
      bool tree=kind==4.;
      float stain=hash(seed+41.6);
      float radius=tree?.123:(kind==3.?.212+.114*stain:.278);
      vec2 q=p-vec2(0,.132+.107*sin(seed*7.2));
      float strength=f*smoothstep(0.,.11,t);
      if(kind==3.){
         // Fracture high, drain low. White follows the long runs, yolk
         // splits into shorter off-centre lobes. Never draw a concentric disc.
         float layers=u._Motion.z;
         q.y-=.056;
         q.x+=.103*sin(seed*.63)*q.y;
         q.y+=.27*cos(seed*3.44)*q.x;
         float slant=.31*cos(seed+1.77);
         vec2 rip=rot(q-vec2(.05*sin(7.*seed),.0),slant);
         float swipe=oval(rip,vec2(.192+.024*layers,.065+.047*hash(seed)))+.036*sin(28.*rip.x+seed)+.029*cos(34.*rip.y+seed);
         float flow=1.-exp(-2.39*t);
         float white=swipe-.029,yolk=swipe+.034;
         for(int i=0;i<6;i++){
           float j=float(i),h=hash(seed*1.7+j*2.03+j*j*.163),h2=hash(seed+1.183*j+.137*j*j);
           float band=(j-2.6)*(.108+.012*layers);
           vec2 off=q-vec2(band+.058*h,.21*(h2-.5)+.15*band*cos(seed));
           off.x+=.011*sin(23.*off.y+seed+j);
           float len=(.039+.525*h*h+.068*h2+.036*layers)*flow;
           vec2 end=vec2(.043*(h2-.5),-len);
           float w=line(off,end,.045+.071*h2,.008+.014*h);
           w=min(w,length(off-end)-.019-.028*h);
           float bead=clamp((t-.36-j*.21)*.56,0.,1.);
           w=min(w,length(off-end+vec2(.012,bead*bead*.158))-(.012+.024*h)*sin(3.14*bead));
           w=min(w,line(off,vec2(.071*sign(band),.05+.106*h),.061,.009));
           white=mixD(white,w,.021);
           if(h2>.34||i==1||i==4){
              vec2 blob=off-vec2(.024,.043*h);
              vec2 tail=end*(.4+.51*h2);
              float y=min(line(blob,tail,.037+.048*h,.013),length(blob-tail)-.028-.014*h);
              yolk=mixD(yolk,y,.024);
           }
         }
         over(dark,.42*strength*fill(white-.025));
         over(chalk,.49*strength*fill(white));
         over(chalk,.55*strength*fill(abs(white+.016)-.012));
         over(mix(honey,sunny,.51+.34*sin(17.*q.x+seed+q.y)),strength*fill(yolk));
         over(pale,.8*strength*fill(abs(yolk+.022)-.012)*smoothstep(-.06,.1,q.y+.085*cos(29.*q.x)));
      }else if(kind==5.){
         q=rot(q,face+.21);
         goo(q,vec2(.31,.137),seed,drip*.45,strength);
      }else if(stain>.34||tree||scale>.92){
         goo(q,vec2(radius,.079+.075*hash(seed)),seed,drip*(tree?1.52:1.13+.9*stain),strength);
      }else{
         for(int j=0;j<3;j++){
            float k=float(j);
            vec2 tip=vec2(.016*sin(k+seed),-.75*drip*(1.+.84*hash(seed+k)));
            vec2 pt=q-vec2((k-1.)*.158,.18*sin(k*4.+seed));
            float d=min(line(pt,tip,.068,.027),length(pt-tip)-.046);
            over(chalk,.63*strength*fill(d-.019));over(mix(honey,sunny,.59),strength*fill(d));
         }
      }
      for(int j=0;j<6;j++){
          float h=float(j),w=seed+h*2.399;
          vec2 point=q-vec2((radius+.033+.122*hash(seed+h))*cos(w),.22*sin(w));
          float drop=length(point)-(.018+.036*hash(seed*2.+h));
          over(chalk,.55*strength*fill(drop-.011));over(sunny,strength*fill(drop));
      }
      for(int j=0;j<2;j++)if(float(j)<count){
          float n=float(j);
          feather(p-vec2((n-.5)*.155,.08-.076*n),.242+.079*n,.81+2.51*n+.19*seed,.88,0.,f);
      }
   }else if(kind<6.5){
      float base=u._Motion.w==0.?0.:-.089;
      vec2 q=p-vec2(jitter-.071*side,base+.012);
      float wet=f*smoothstep(0.,.067,t);
      goo(q,vec2(.224,.152),seed,drip*.97,wet);
      for(int i=1;i<9;i++)if(float(i)<u._Motion.z){
          float j=float(i),b=hash(seed+7.1*j);
          vec2 r=vec2((mod(j,2.)-.5)*(.32+.19*b)*side,-.23+.42*hash(seed+j));
          vec2 mark=p-r;
          float d=line(mark,vec2(.021*sin(j),-.064-.153*b),.049+.044*b,.019);
          over(chalk,.73*wet*fill(d-.026));
          over(mix(honey,sunny,.35+.59*b),wet*fill(d));
          over(pale,.82*wet*fill(length(mark-vec2(-.019,.028))-.027));
      }
      // The boot line in a vanilla torso is the lower curve of the cloak.
      // Break up the edge so a walker carries drops, not a floating yellow bar.
      vec2 hem=p-vec2(.038*side,base-.339);
      for(int i=0;i<4;i++){
         float n=float(i),k=hash(seed+3.843*n);
         vec2 edge=hem-vec2(.094*(n-1.5),.029*sin(n*3.1+seed)+.028*k);
         float d=oval(edge,vec2(.035+.041*k,.039+.038*k));
         over(chalk,boot*.76*fill(d-.016));
         over(mix(honey,sunny,k+.04),boot*fill(d));
      }
      for(int i=0;i<5;i++)if(float(i)<count){
         float n=float(i),z=hash(seed+4.83*n);
         float ang=side*(2.96+.76*sin(n*2.+seed)+n*1.92)+.046*sin(t*5.+n);
         vec2 start=vec2(.168*cos(n*2.4+seed),.115*sin(n*2.4+seed));
         float span=.229+.134*z;
         feather(q-start-vec2(cos(ang),sin(ang))*.30*span,span,ang,.93,0.,wet);
      }
   }else{
      vec2 q=p-vec2(.119*side+jitter,.194);
      float wet=f*smoothstep(0.,.059,t);
      goo(q,vec2(.153,.093),seed+3.,drip*.64,wet);
      if(u._Motion.z>3.)goo(q+vec2(.131*side,.112),vec2(.087,.042),seed+12.,drip*.66,wet*.87);
      if(count>=2.)feather(q-vec2(.081*side,.095),.348,1.57-.78*side+.19*sin(seed),1.,0.,wet);
      if(count>=5.)feather(q-vec2(-.116*side,.029),.284,1.57+1.27*side,.86,0.,wet);
   }
 }
 if(a<.002)discard;
 result=vec4(clamp(rgb/a,0.,1.),a);
}
