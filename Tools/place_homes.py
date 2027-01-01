"""Fit Yatra envelopes inside mapped lots. Local +Z points out to the road."""
import json
import math
import random
from shapely import Polygon
from shapely.affinity import affine_transform
from plan_shops import height, root


def generate():
    models = json.loads((root/'Yatra/Bounds.json').read_text())
    buildings = json.loads((root/'Racing/Frontages.json').read_text())['items']
    tiles = {}
    for path in (root/'TerrainTiles').glob('*.json'):
        tile = json.loads(path.read_text())
        tiles[tile['x'],tile['z']] = tile['heights']
    sites = []
    for b in buildings:
        i = b['edge']
        if i < 0:
            continue
        pts = list(zip(b['ring'][::2],b['ring'][1::2]))
        polygon = Polygon(pts)
        x,z = pts[i]
        u,v = pts[(i+1)%len(pts)]
        span = math.hypot(u-x,v-z)
        # Right-handed rotation in Unity XZ. The natural edge order is reversed.
        a,c = (x-u)/span,(z-v)/span
        local = affine_transform(polygon, [a,c,-c,a,0,0])
        center = local.centroid
        xmin,zmin,xmax,zmax = local.bounds
        w,d = xmax-xmin,zmax-zmin
        if w*d>620 or polygon.area<22:
            continue
        for factor in (.985,.94,.88,.82,.76,.70,.64):
            width,depth = w*factor,d*factor
            corners = [(center.x+dx*width/2,center.y+dz*depth/2) for dx in (-1,1) for dz in (-1,1)]
            if local.covers(Polygon(corners).convex_hull):
                break
        else:
            continue
        rng = random.Random(b['id'])
        choices = []
        for k,model in enumerate(models):
            lo,hi = model['lo'],model['hi']
            sx,sz = width/(hi[0]-lo[0]),depth/(hi[2]-lo[2])
            if min(sx,sz)<.46 or max(sx,sz)>1.85 or max(sx/sz,sz/sx)>1.75:
                continue
            sy = b['height']/hi[1] if b['height'] else min(1.32,max(.65,(sx+sz)/2))
            if .45<=sy<=1.75:
                score = abs(math.log(sx/sz)) + rng.random()*.76
                if b['shop'] and k in (0,2,7):
                    score -= .17
                choices.append((score,k,sx,sy,sz))
        if not choices:
            continue
        _,k,sx,sy,sz = min(choices)
        model = models[k]
        cx,_,cz = [(l+h)/2 for l,h in zip(model['lo'],model['hi'])]
        ox,oz = center.x-cx*sx,center.y-cz*sz
        ys = [height(tiles,a*px-c*pz,c*px+a*pz) for px,pz in corners]
        if None in ys:
            continue
        sites.append(dict(id=b['id'],model=k,x=a*ox-c*oz,z=c*ox+a*oz,y=max(ys)-.04,
                          bottom=min(ys)-.45,yaw=math.degrees(math.atan2(-c,a)),sx=sx,sy=sy,sz=sz))
    return sites


if __name__=='__main__':
    import collections
    items=generate()
    print(len(items),collections.Counter(item['model'] for item in items))
    (root/'Yatra/Sites.json').write_text(json.dumps(dict(items=items),separators=(',',':')))
