"""New procedurally performed sounds. Reuse the exact local Moult noise and brush functions."""
from pathlib import Path
import hashlib
src=Path(__file__).with_name('Foley.py').read_bytes()
lib=src.decode().split('a=t(.56);s=.34*brush')[0]
exec(lib.replace("folder='Daybreak' if name in ('Wing','Down','Lift','Burst','Scatter') else 'Shell'","folder='Whorl'"))
rng=np.random.default_rng(148943)
Path('Mod/Sounds/Whorl').mkdir(exist_ok=True)
defs=ET.Element('Defs')
def cue(name,volume,s):
    write(name,s)
    defs.append(ET.fromstring(f"""<SoundDef><defName>CM_{name}</defName><context>MapOnly</context><maxVoices>3</maxVoices>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Whorl/{name}</clipPath></li></grains>
    <volumeRange>{volume}</volumeRange><pitchRange>0.90~1.10</pitchRange><distRange>11~40</distRange></li></subSounds></SoundDef>"""))
# Soft-edged strokes in groups. Leave an irregular intake of air between
# phrases and keep the narrow, percussive band for the wet end of the scene.
for name,d,beats,vol in [
 ('Unfold',.82,[.011,.209,.362,.486,.593,.683],12),
 ('Settle',1.29,[0,.091,.219,.387,.607,.931],11),
 ('Rush0',.67,[.012,.119,.199,.317,.398,.515],8),
 ('Rush1',.66,[.006,.099,.208,.294,.411,.509],7)]:
    x=t(d);s=.07*brush(d)
    for i,b in enumerate(beats):
        size=.72+.31*np.cos(i*2.27)
        a=t(.23)
        flutter=air(a,rng.uniform(196,311),117)*.51+air(a,959,502)*.44+air(a,2817,1550)*.23
        flutter*=env(a,.039,.043)
        flutter+=.073*brush(.23)*env(a,.05,.036)
        add(s,b,size*flutter)
    if name=='Settle':s*=1-.57*fade(x,.08,1.13)
    cue(name,vol,s)
for i in range(3):
    x=t(.22)
    # A soft plosive with an airy release, no oscillator on launch.
    s=air(x,174+i*24,86)*env(x,.021,.012)+.35*air(x,469,259)*env(x,.033,.021)
    s+=.099*brush(.22)*env(x,.034,.024)+.14*air(x,1450,600)*env(x,.03,.017)
    cue('Puff'+str(i),[4,6,5][i],s)
    x=t(.32);s=.19*stroke(x,261+i*32)
    for j in range(5):
        a=t(.034)
        add(s,rng.uniform(.002,.021),air(a,rng.uniform(2260,5160),1492)*env(a,.0022,.0005)*rng.uniform(.38,.66))
    # Second contact is heavier and less brittle. Short resonances in the
    # spray vary independently, without forming a pitched cartoon cue.
    add(s,.016,.36*stroke(t(.23),242+i*17))
    for j in range(28):
        a=t(.059);f=rng.uniform(555,1980)
        b=.011+.141*rng.random()**2
        drop=(air(a,f,f*.29)+.66*pipe(a,f*(1+.26*fade(a,.001,.011))))*env(a,rng.uniform(.003,.011),.0014)
        add(s,b,drop*rng.uniform(.12,.40)*(1-2.3*b))
    cue('Split'+str(i),[9,12,10][i],np.tanh(s*.89))
ET.indent(defs,space='  ')
ET.ElementTree(defs).write('Mod/Defs/Flutter.xml',encoding='unicode')