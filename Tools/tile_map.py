"""Partition projected map into tiles; index every tile touched by feature bounds."""
import argparse,json,math
from pathlib import Path

def partition(data,size):
    if not math.isfinite(size) or size<=0: raise ValueError('positive tile size required')
    tiles={}; features={}
    for kind in ('roads','buildings'):
        for f in data[kind]:
            pts=f['points']; key=kind+':'+str(f['id'])
            if key in features: raise ValueError('duplicate '+key)
            features[key]=f
            pad=(f.get('width') or 4)/2 if kind=='roads' else 0
            x0,x1=[math.floor(v/size) for v in (min(p['x'] for p in pts)-pad,max(p['x'] for p in pts)+pad)]
            z0,z1=[math.floor(v/size) for v in (min(p['z'] for p in pts)-pad,max(p['z'] for p in pts)+pad)]
            for x in range(x0,x1+1):
                for z in range(z0,z1+1): tiles.setdefault((x,z),[]).append(key)
    return features,tiles

def write(data,out,size=256,road_surfaces=False,terrain_dir=None):
    features,tiles=partition(data,size); out=Path(out); out.mkdir(parents=True,exist_ok=True)
    for (x,z),keys in tiles.items():
        tile={'roads':[],'buildings':[],'requiresElevation':data.get('requiresElevation',False)}
        for k in keys: tile[k.split(':')[0]].append(features[k])
        if road_surfaces:
            from road_surface import bake
            terrain = None
            if tile['requiresElevation']:
                terrain = json.loads((Path(terrain_dir)/f'{x}_{z}.json').read_text())
            tile['surface'] = bake(tile['roads'], x, z, size, terrain)
        (out/f'{x}_{z}.json').write_text(json.dumps(tile,separators=(',',':')))
    manifest={'tileSize':size,'tiles':[{'x':x,'z':z} for x,z in sorted(tiles)],'source':data.get('source'),'featureCount':len(features)}
    (out/'manifest.json').write_text(json.dumps(manifest)); return manifest
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('input');p.add_argument('output');p.add_argument('--size',type=float,default=256);p.add_argument("--road-surfaces",action="store_true");p.add_argument("--terrain-dir");a=p.parse_args();print(write(json.loads(Path(a.input).read_text()),a.output,a.size,a.road_surfaces,a.terrain_dir))
