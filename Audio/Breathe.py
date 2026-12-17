"""Marigold. Studio noise layers at 48 kHz plus native voices referenced in place."""
from pathlib import Path
import hashlib
src=Path(__file__).with_name('Foley.py').read_bytes()
lib=src.decode().split('a=t(.56);s=.34*brush')[0]
exec(lib.replace("folder='Daybreak' if name in ('Wing','Down','Lift','Burst','Scatter') else 'Shell'","folder='Marigold'"))
rng=np.random.default_rng(614723)
Path('Mod/Sounds/Marigold').mkdir(exist_ok=True)
defs=ET.Element('Defs')
def cue(name,volume,s=None,lo=.92,hi=1.05,native=None):
    if native:
        grain=f'<li Class="AudioGrain_Folder"><clipFolderPath>Pawn/Animal/Chicken/Chicken_{native}</clipFolderPath></li>'
    else:
        write(name,s)
        grain=f'<li Class="AudioGrain_Clip"><clipPath>Marigold/{name}</clipPath></li>'
    defs.append(ET.fromstring(f"""<SoundDef><defName>CM_{name}</defName><context>MapOnly</context><maxVoices>3</maxVoices>
    <subSounds><li><grains>{grain}</grains>
    <volumeRange>{volume}</volumeRange><pitchRange>{lo}~{hi}</pitchRange><distRange>10~40</distRange></li></subSounds></SoundDef>"""))
# Toes drag before catching. The rear one lands a little more heavily.
for i in range(2):
    x=t(.27)
    s=.18*brush(.27)*env(x,.033,.047)
    add(s,.052,.13*dust(.13))
    for b,amp in [(.058,.24),(.077,.13),(.093,.37+i*.15)]:
        a=t(.13)
        add(s,b,(air(a,313,169)+.28*air(a,1590,801))*env(a,.015,.003)*amp)
    cue('Grip'+str(i),6+2*i,s)
# A rush through plumage, textured with very short loose fibres.
def throat(d,rise,decay,low):
    a=t(d)
    return (air(a,low,140)*.66+air(a,835,246)*.94+air(a,1527,329)*.37+air(a,3441,1608)*.12)*env(a,decay,rise)
x=t(.39)
s=throat(.39,.151,.054,411)
s+=.30*brush(.39)*env(x,.085,.126)
cue("Haul",16,s)
s=np.zeros_like(t(.52))
add(s,.008,throat(.28,.023,.068,350))
add(s,.149,throat(.31,.035,.075,294)*.72)
s+=.24*brush(.52)
cue("Exhale",23,s)
s=np.zeros_like(t(.61))
for off,scale,vol in [(0,.86,.86),(.103,1.19,.59),(.202,.68,.36),(.32,1.31,.21)]:
    add(s,off,flap(scale)*vol)
    add(s,off+.021,.34*dust(.14)*vol)
cue('Preen',16,s)
for i in range(2):
    x=t(.40)
    s=.56*stroke(x,164+36*i)+.44*throat(.40,.041,.053,294+i*93)
    add(s,.012,.52*flap(.94+i*.22))
    add(s,.091,.36*brush(.23))
    cue("Effort"+str(i),15+i*2,s)
cue("GatherBreath",19,native='Call',lo=.84,hi=.93)
cue("LastCry",31,native='Angry',lo=.81,hi=.93)
ET.indent(defs,space='  ')
ET.ElementTree(defs).write('Mod/Defs/Marigold.xml',encoding='unicode')