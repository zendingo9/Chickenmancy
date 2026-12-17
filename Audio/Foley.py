"""Original procedural one-shots for Moult. No external samples."""
from pathlib import Path
import numpy as np, wave, hashlib
R=48000
rng=np.random.default_rng(93372)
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
# Dry fibres, air moving round a wing, and small transients. Performance calls
# come from the game, never sampled or rendered into these files.
from xml.etree import ElementTree as ET
master=Path("Score");master.mkdir(exist_ok=True)
def write(name,x):
    folder='Daybreak' if name in ('Wing','Down','Lift','Burst','Scatter') else 'Shell'
    a=t(len(x)/R)
    x=norm(x-x.mean())*.73*fade(a,0,.00043)*(1-fade(a,a[-1]-.042,a[-1]))
    (master/(name+'.f32')).write_bytes(x.astype('<f4').tobytes())
    pcm=np.round(x*32766+rng.random(len(x))-rng.random(len(x))).astype('<i2')
    with wave.open(str(Path('Mod/Sounds')/folder/(name+'.wav')),'wb') as w:
        w.setparams((1,2,R,len(x),'NONE',''));w.writeframes(pcm.tobytes())
def swish(rate=1,amount=1):
    a=t(.29)
    body=air(a,266*rate,117*rate)+.54*air(a,807*rate,427*rate)+.27*air(a,3090,2010)
    s=body*env(a,.049,.033)*(.78+.16*air(a,159,145))
    for k in range(9):
        x=t(.085)
        add(s,.015+k*.008+rng.uniform(.0,.008),air(x,2420+k*213,1339)*env(x,.012,.006)*.13)
    return amount*s*(1-fade(a,.21,.286))
def brush(d):
    s=np.zeros_like(t(d))
    for j in range(round(d*152)):
        x=t(.059)
        add(s,rng.uniform(0,d-.033),rng.uniform(.14,.44)*air(x,rng.uniform(1200,4620),1597)*env(x,rng.uniform(.002,.011),.002))
    return s
def stroke(x,low=150):
    return (.94*air(x,low,66)+.67*air(x,449,208)+.21*air(x,1407,905))*env(x,.043,.006)
a=t(.56);s=.34*brush(.56)
for hit,b,g in [(0,1.12,.82),(.123,.83,.52),(.216,1.2,.72),(.366,1.,.23)]:add(s,hit,swish(b,g))
write("Wing",s)
for i,n in enumerate(["Down","Lift"]):
    x=t(1.13);s=.095*brush(1.13)*env(x,.39,.12)
    for j,off in enumerate([.0,.104,.23,.397,.595]):
        add(s,off,swish(.91+i*.25,(1-j*.155)*(.75+(.32 if i==1 else 0))))
    s+=air(x,227+i*84,159)*env(x,.139,.117)*.52+air(x,4360,1326)*env(x,.18,.22)*.108
    # A single soft glass resonance under the moving air. No ascending steps.
    s+=.036*pipe(x,925+4*i)*env(x,.195,.201)
    write(n,s)
for i,n in enumerate(["Burst","Scatter"]):
    x=t(1.21)
    s=1.72*air(x,119+i*16,56)*env(x,.109,.006)+1.41*air(x,287,151)*env(x,.052,.004)
    s+=.91*air(x,2201,1187)*env(x,.023)+.47*air(x,840,515)*env(x,.099,.05)
    for j in range(16):
        off=rng.uniform(.012,.715)
        add(s,off,swish(rng.uniform(.85,1.65),(.68-off*.72)*rng.uniform(.41,1.12)))
    s+=.84*brush(1.21)*env(x,.331,.024)+.15*air(x,5407,2413)*env(x,.26,.092)
    write(n,np.tanh(s*.43))
write('Heave',swish(.8)+.45*brush(.29))
write('Broody',.63*swish(.68)+.41*brush(.29))
for i in range(3):
    x=t(.54)
    s=.56*stroke(x,172+i*14)+.31*air(x,3562,1794)*env(x,.046,.008)
    add(s,.016,swish(.69+.121*i,1.12));add(s,.14,swish(1.23,.36))
    s+=.38*air(x,525,194)*env(x,.059,.062)+.29*brush(.54)*env(x,.109,.005)
    write('Pip'+str(i),s)
    x=t(.364)
    s=1.09*air(x,2939,1500)*env(x,.0057)+.46*air(x,846,380)*env(x,.016)
    for j,off in enumerate([0,.003,.008,.013,.024,.032,.057,.086,.13,.196,.231,.25]):
        y=t(.054)
        grain=air(y,rng.uniform(1603,6185),928)+.46*air(y,1150,441)
        add(s,off+rng.uniform(0,.005),grain*env(y,rng.uniform(.0021,.0073),.00042)*(.984-j*.068))
    write('Crack'+str(i),s)
def spatter(d,k):
    x=t(d)
    s=.37*stroke(x,212)+.49*air(x,1011,616)*env(x,.029,.003)+.193*air(x,3720,1431)*env(x,.066,.009)
    for j in range(k):
        off=rng.uniform(.0,1)**2*(d-.055)
        y=t(.089);f=rng.uniform(347,1780)
        # Sparse resonant droplets in a broadband sheet. Very short pitch glide.
        g=air(y,f,213)*.54+.69*pipe(y,f*(1+.27*fade(y,.001,.022)))+.34*air(y,3779,1778)
        add(s,off,rng.uniform(.14,.49)*g*env(y,rng.uniform(.004,.015),.0014)*(1-off/d)**1.15)
    return np.tanh(s*.81)
for i in range(3):write('Slop'+str(i),spatter(.596,101))
x=t(.21)
write('Tack',.50*spatter(.21,32)+.57*air(x,1427,719)*env(x,.027,.023)+.147*brush(.21))
