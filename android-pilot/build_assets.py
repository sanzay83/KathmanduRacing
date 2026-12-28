from pathlib import Path
import json
root=Path('release/KathmanduRacing/Assets/Resources')
dest=Path('android-pilot/assets')
def load(p):return json.loads(p.read_text())
def rounded(a):return [round(v,4) for v in a]
heights=[];surfaces=[];buildings={}
for p in sorted((root/'TerrainTiles').glob('*.json')):
 d=load(p);heights.append([d['x'],d['z'],rounded(d['heights'])])
for p in sorted((root/'ValleyTiles').glob('*_*.json')):
 d=load(p);m=d['surface']
 if m['indices']:
  surfaces.append([rounded([c for v in m['vertices'] for c in (v['x'],v['y'],-v['z'])]),m['indices']])
 for b in d['buildings']:
  if b.get('elevationKnown'):
   buildings[b['id']]=[round(b['points'][0]['y'],4),b['height'] or 6,[[round(v['x'],4),round(v['z'],4)] for v in b['points'][:-1]]]
(dest/'world.js').write_text('const WORLD='+json.dumps([heights,surfaces,list(buildings.values())],separators=(',',':'))+';')
