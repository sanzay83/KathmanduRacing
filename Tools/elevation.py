"""Convert a licensed DEM to local metre-grid terrain tiles and align map features."""
import argparse,json,math
from pathlib import Path
import numpy as np
import rasterio
from rasterio.warp import reproject,Resampling
from rasterio.transform import from_origin
from import_osm import P
from tile_map import partition

def densify(points, spacing):
    if not math.isfinite(spacing) or spacing <= 0: raise ValueError('positive spacing required')
    if not points: return []
    result=[points[0].copy()]
    for a,b in zip(points,points[1:]):
        count=max(1,math.ceil(math.hypot(b['x']-a['x'],b['z']-a['z'])/spacing))
        for i in range(1,count):
            t=i/count
            result.append(dict(x=a['x']+(b['x']-a['x'])*t,z=a['z']+(b['z']-a['z'])*t))
        result.append(b.copy())
    return result

def build(data,dem,out,size=256,step=8,datum=0):
    if size<=0 or step<=0 or size%step: raise ValueError('step must divide tile size')
    _,tiles=partition(data,size); out=Path(out); out.mkdir(parents=True,exist_ok=True)
    n=int(size/step)+1; cache={}; missing=[]
    with rasterio.open(dem) as src:
        if not src.crs: raise ValueError('DEM CRS required')
        def sample_grid(x,z):
            a=np.full((n,n),np.nan,dtype='float32')
            reproject(rasterio.band(src,1),a,src_transform=src.transform,src_crs=src.crs,src_nodata=src.nodata,dst_transform=from_origin(x*size-step/2,(z+1)*size+step/2,step,step),dst_crs=P.target_crs.to_wkt(),dst_nodata=np.nan,resampling=Resampling.bilinear)
            return a[::-1].copy()-datum
        for x,z in sorted(tiles):
            a=sample_grid(x,z); cache[x,z]=a
            if not np.isfinite(a).all(): missing.append([x,z]); continue
            (out/f'{x}_{z}.json').write_text(json.dumps(dict(x=x,z=z,size=size,step=step,n=n,heights=a.ravel().tolist())))
        def sample(p):
            x,z=p['x'],p['z']; k=(math.floor(x/size),math.floor(z/size)); a=cache.get(k)
            if a is None: a=sample_grid(*k); cache[k]=a
            u=(x-k[0]*size)/step; v=(z-k[1]*size)/step; i=min(int(u),n-2); j=min(int(v),n-2); u-=i; v-=j
            q=a[j:j+2,i:i+2]
            if not np.isfinite(q).all(): return None
            return float((1-v)*((1-u)*q[0,0]+u*q[0,1])+v*((1-u)*q[1,0]+u*q[1,1]))
        for kind in ('roads','buildings'):
            for f in data[kind]:
                if kind=='roads': f['points']=densify(f['points'],step)
                pts=f['points']; values=[sample(p) for p in pts]; f['elevationKnown']=all(v is not None for v in values)
                if f['elevationKnown']:
                    if kind=='buildings': values=[min(values)]*len(values)
                    for p,v in zip(pts,values): p['y']=v
    data['requiresElevation']=True
    return {'missingTiles':missing,'tileCount':len(tiles),'verticalOffset':datum,'demFile':Path(dem).name}
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('map');p.add_argument('dem');p.add_argument('output');p.add_argument('--datum',type=float,default=0);a=p.parse_args(); out=Path(a.output); data=json.loads(Path(a.map).read_text()); report=build(data,a.dem,out/'TerrainTiles',datum=a.datum); (out/'elevated.json').write_text(json.dumps(data)); (out/'elevation-report.json').write_text(json.dumps(report));print(report)
