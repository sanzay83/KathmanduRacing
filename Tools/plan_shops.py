"""Bake frontage choices against the complete pilot map before streaming."""
from pathlib import Path
import json
import math
import sys
from shapely import Polygon, LineString, Point, STRtree
from shapely.ops import nearest_points
from import_osm import convert
from road_surface import carriageway

root = Path(__file__).resolve().parents[1] / "Assets/Resources"


def height(tiles, x, z):
    tx, tz = math.floor(x/256), math.floor(z/256)
    grid = tiles.get((tx,tz))
    if grid is None:
        return None
    u, v = (x-tx*256)/8, (z-tz*256)/8
    i, j = int(u), int(v)
    a, b = u-i, v-j
    k = j*33+i
    if a+b <= 1:
        return grid[k]*(1-a-b)+grid[k+1]*a+grid[k+33]*b
    return grid[k+34]*(a+b-1)+grid[k+1]*(1-b)+grid[k+33]*(1-a)


def plan(extra):
    buildings, roads, tiles = {}, {}, {}
    for file in sorted((root/'ValleyTiles').glob('*_*.json')):
        data = json.loads(file.read_text())
        buildings.update({f['id']:f for f in data['buildings'] if f['elevationKnown']})
        roads.update({f['id']:f for f in data['roads'] if carriageway(f)})
        terrain = json.loads((root/'TerrainTiles'/file.name).read_text())
        tiles[terrain['x'],terrain['z']] = terrain['heights']
    streets = [LineString([(p['x'],p['z']) for p in r['points']]) for r in roads.values()]
    widths = [(r['width'] or 4)/2 for r in roads.values()]
    index = STRtree(streets)
    route = streets[list(roads).index('28579038')]
    old = len(buildings)
    for f in extra:
        buildings.setdefault(f['id'], f)
    plans = []
    for key, f in buildings.items():
        polygon = Polygon([(p['x'],p['z']) for p in f['points']])
        if not polygon.is_valid or polygon.area < 1:
            continue
        if not f.get('elevationKnown') and (polygon.distance(route)>65 or polygon.distance(route)<2.2):
            continue
        pts = list(polygon.exterior.coords)[:-1]
        if not polygon.exterior.is_ccw:
            pts.reverse()
        levels = [height(tiles,*pt) for pt in pts]
        if None in levels:
            continue
        # Prefer long, outward-facing walls close to the street.
        choices = []
        for i, ((x,z),(u,v)) in enumerate(zip(pts,pts[1:]+pts[:1])):
            length = math.hypot(u-x,v-z)
            if length < 1.6:
                continue
            mid = Point((x+u)/2,(z+v)/2)
            road = index.nearest(mid)
            target = nearest_points(mid,streets[road])[1]
            distance = mid.distance(target)
            facing = ((target.x-mid.x)*(v-z)-(target.y-mid.y)*(u-x))/(length*max(.001,distance))
            if facing < .25:
                continue
            clearance = LineString([(x,z),(u,v)]).distance(streets[road])-widths[road]
            score = distance + (1-facing)*10 - min(12,length)*.7
            choices.append((score,i,distance,clearance))
        _,edge,distance,clearance = min(choices,default=(0,-1,100,0))
        shop = distance < 26 and f['kind'] in ('yes','commercial','retail','shop','hotel')
        plans.append(dict(id=key,ring=[round(n,3) for pt in pts for n in pt],
                          y=round(min(levels),3),height=f['height'],edge=edge,shop=shop,
                          depth=round(max(.08,min(1.15,clearance-.2)),2)))
    print(old, 'original buildings;',len(plans),'total;',sum(p['shop'] for p in plans),'shops')
    return plans


if __name__ == '__main__':
    plans = plan(convert(sys.argv[1])['buildings'])
    (root/'Racing/Frontages.json').write_text(json.dumps(dict(items=plans),separators=(',',':')))
