"""Original procedural one-shots for Daybreak. No external samples."""
from pathlib import Path
import numpy as np, wave, hashlib
R=48000
rng=np.random.default_rng(220031)
tau=2*np.pi
def t(d):return np.arange(round(R*d))/R
def fade(x,a,b):return .5-.5*np.cos(np.pi*np.clip((x-a)/(b-a),0,1))
def env(x,w,r=.001):return fade(x,0,r)*np.exp(-np.maximum(x-r,0)/w)
def norm(a):return a/(1e-9+np.max(abs(a)))
def air(x,f,b):
    w=rng.normal(size=len(x))
    freq=np.fft.rfftfreq(len(x),1/R)
    a=np.fft.irfft(np.fft.rfft(w)*np.exp(-.5*((freq-f)/b)**2)*fade(freq,90,230),len(x))
    return a/(np.std(a)+1e-9)
def add(dst,sec,sig):
    j=round(sec*R);k=min(len(dst)-j,len(sig))
    if k>0:dst[j:j+k]+=sig[:k]
def pipe(x,hz):return np.sin(np.cumsum(np.full_like(x,hz))*tau/R)
def pin(note,d=.75):
    a=t(d);s=0
    for q,g,w in [(1.,1.,.23),(2.002,.26,.132),(2.995,.14,.10),(4.607,.066,.082)]:
        s+=g*pipe(a,note*q*(1+.0015*np.sin(tau*6*a)))*env(a,w,.004)
    return s*(1-fade(a,d-.08,d))
def flap(b):
    a=t(.24)
    return env(a,.029,.028)*(.24*air(a,239*b,136)+.43*air(a,1387*b,608)+.33*air(a,4480*b,1920))*(
        .78+.22*np.sin(a*tau*22))
def dust(d=.12):
    x=t(d);s=np.zeros_like(x)
    for j in range(21):
        a=t(.034)
        add(s,rng.uniform(0,d*.80),env(a,.003)*air(a,rng.uniform(1600,6600),1000)*rng.uniform(.1,1))
    return s*(1-fade(x,.8*d,d))
defs=['<Defs>'];out=Path('Mod/Sounds/Daybreak');out.mkdir(exist_ok=True,parents=True)
master=Path("Score");master.mkdir(exist_ok=True)
def emit(name,x,v,maxvoices,peak=.67):
    a=t(len(x)/R)
    x=x-x.mean();x=norm(x)*peak*fade(a,0,.0007)*(1-fade(a,a[-1]-.026,a[-1]))
    (master/(name+'.f32')).write_bytes(x.astype('<f4').tobytes())
    pcm=np.round(x*32766+rng.random(len(x))-rng.random(len(x))).astype('<i2')
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((1,2,R,len(x),'NONE',''));w.writeframes(pcm.tobytes())
    defs.append(f"""  <SoundDef>
    <defName>CM_{name}</defName><context>MapOnly</context><maxVoices>{maxvoices}</maxVoices>
    <subSounds><li>
      <grains><li Class="AudioGrain_Clip"><clipPath>Daybreak/{name}</clipPath></li></grains>
      <volumeRange>{v}</volumeRange><pitchRange>0.928~1.078</pitchRange><distRange>12~40</distRange>
    </li></subSounds>
  </SoundDef>""")
    print(name,len(x),round(np.sqrt(np.mean(x*x)),4))
a=t(.119)
emit("Peck",env(a,.008)*(.44*pipe(a,1240-302*fade(a,0,.014))+.51*air(a,2640,913)+.52*air(a,422,137))+.036*dust(.119),9,4)
a=t(.316)
s=env(a,.024)*(.50*pipe(a,206-110*fade(a,0,.032))+.38*air(a,770,543))
add(s,.011,.14*dust());add(s,.054,.4*flap(.71))
emit("Land",s,12,4)
a=t(.388);s=np.zeros_like(a)
for hit in (0,.157):
    add(s,hit,dust(.143));add(s,hit,.37*flap(1.52))
emit("Rake",s,8,3)
a=t(.42);s=np.zeros_like(a)
for off,b,g in [(0,.81,1),(.062,1.39,.48),(.153,1.14,.82),(.227,1.65,.31)]:
    add(s,off,g*flap(b));add(s,off+.04,g*.11*dust(.06))
