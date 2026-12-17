"""Offline structural and provenance checks. Run from any directory."""
from pathlib import Path
from xml.etree import ElementTree as ET
import hashlib, sys, wave
root=Path(__file__).resolve().parent
mod=root/'Mod'
nodes=[x for f in (mod/'Defs').glob('*.xml') for x in ET.parse(f).getroot()]
defs={x.findtext('defName'):x for x in nodes}
assert len({(x.tag,x.findtext("defName")) for x in nodes})==len(nodes) and None not in defs
assert not any('Mental' in x.tag or 'Thought' in x.tag for x in nodes)
a={k for k,x in defs.items() if x.tag=='VEF.Abilities.AbilityDef'}
assert a=={'CM_Boom','CM_Gatling','CM_ShellShock'}
assert defs['CM_Yard'].findtext('tab')=='Psycast Studio'
source='\n'.join(f.read_text(encoding='utf-8-sig') for f in (root/'Source').glob('*.cs'))
for k in a:
 x=defs[k]
 e=x.find('modExtensions/li')
 assert e.findtext('path')=='CM_Yard'
 assert int(e.findtext('level'))==(1 if k=='CM_Boom' else 2)
 assert [n.text for n in e.findall('prerequisites/li')]==([] if k=='CM_Boom' else ['CM_Boom'])
 assert 'class '+x.findtext('abilityClass').split('.')[-1]+':' in source
assert defs['CM_Scratch'].findtext('collideWithPawns')=='true'
henKind=next(x for x in nodes if x.tag=='PawnKindDef' and x.findtext('defName')=='CM_Hen')
assert henKind.findtext('canMeleeAttack')=='false'
for k,cost,heat,cooldown,reach in [('CM_Boom',.02,7,180,18),('CM_ShellShock',.05,18,660,24),('CM_Gatling',.04,14,360,16)]:
 x=defs[k]
 e=x.find('modExtensions/li')
 assert x.findtext('gizmoClass')=='Chickenmancy.FlockCommand'
 assert float(e.findtext('psyfocusCost'))==cost and int(e.findtext('entropyGain'))==heat
 assert int(x.findtext('range'))==reach and int(x.findtext('cooldownTime'))==cooldown
for name in ['iconPath','texPath','background','altBackground']:
 for x in nodes:
    for p in x.iter(name):assert (mod/'Textures'/(p.text+'.png')).is_file(),p.text
for x in nodes:
 for name in ['vertexShaderFileName','fragmentShaderFileName']:
    for p in x.iter(name):assert (mod/'Shaders'/p.text).is_file(),p.text
sounds=set()
for x in nodes:
 for p in x.iter('clipPath'):
    f=mod/'Sounds'/(p.text+'.wav')
    assert f.exists(),p.text
    sounds.add(f)
for f in (mod/'Sounds').rglob('*.wav'):
 with wave.open(str(f)) as w:
    assert (w.getsampwidth(),w.getnchannels(),w.getframerate())==(2,1,48000)
    assert w.getnframes()*4==(root/'Audio/Masters'/(f.stem+'.f32')).stat().st_size
 assert f in sounds,f
for p in ['Licences','CC-BY-4.0','MIT','ShaderNotice']:assert (mod/'About'/(p+'.txt')).stat().st_size>300
about=ET.parse(mod/'About/About.xml')
assert about.findtext('packageId')=='PsycastStudioII.Chickenmancy'
assert len(about.findall('modDependencies/li'))==4
if '--built' in sys.argv:
 dll=mod/'Assemblies/Chickenmancy.dll'
 assert dll.read_bytes()[:2]==b'MZ'
 assert list(dll.parent.iterdir())==[dll]
 print('Release SHA-256',hashlib.sha256(dll.read_bytes()).hexdigest())
print(len(nodes),'defs,',len(a),'abilities,',len(sounds),'clip/master pairs')
