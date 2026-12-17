"""Replay the four deterministic sessions in a new directory, leaving the assets untouched."""
from pathlib import Path
import os,sys,subprocess,wave
root=Path(__file__).resolve().parents[1]
out=Path(sys.argv[1]).resolve()
out.mkdir(parents=True,exist_ok=False)
for folder in ['Mod/Defs','Mod/Sounds/Daybreak','Mod/Sounds/Shell']:(out/folder).mkdir(parents=True)
for recipe in ['Score','Foley','Flutter','Breathe']:
 subprocess.run([sys.executable,'-B',str(root/'Audio'/(recipe+'.py'))],cwd=out,check=True)
changed=[]
for src in (root/'Mod/Sounds').rglob('*.wav'):
 for a,b in [(src,out/src.relative_to(root)),(root/'Audio/Masters'/(src.stem+'.f32'),out/'Score'/(src.stem+'.f32'))]:
    if a.read_bytes()!=b.read_bytes():changed.append(a.name)
print("Changed",changed)
assert not changed
