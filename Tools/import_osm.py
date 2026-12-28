"""Import OSM XML into a local WGS84 azimuthal equidistant metre grid."""
import argparse,json,math,re,xml.etree.ElementTree as ET
from pyproj import Transformer
P=Transformer.from_crs('EPSG:4326','+proj=aeqd +lat_0=27.7172 +lon_0=85.324 +datum=WGS84 +units=m +no_defs',always_xy=True)
def number(s):
    m=re.fullmatch(r'\s*(\d+(?:\.\d+)?)\s*(?:m)?\s*',s or '')
    return float(m[1]) if m else 0

def convert(source):
    nodes={}; ways=[]; relations=0
    for _,e in ET.iterparse(source,events=('end',)):
        if e.tag=='node':
            x,z=P.transform(float(e.get('lon')),float(e.get('lat'))); nodes[e.get('id')]={'x':x,'z':z}; e.clear()
        elif e.tag=='way':
            ways.append((e.get('id'),[n.get('ref') for n in e.findall('nd')],{t.get('k'):t.get('v') for t in e.findall('tag')})); e.clear()
        elif e.tag=='relation': relations+=1; e.clear()
    roads=[]; buildings=[]; missing=0
    for id,refs,t in ways:
        if not ('highway' in t or 'building' in t): continue
        if not refs or any(r not in nodes for r in refs): missing+=1; continue
        pts=[nodes[r] for r in refs]; h=number(t.get('height')); levels=number(t.get('building:levels'))
        obj=dict(id=id,name=t.get('name',''),points=pts,width=number(t.get('width')),height=h or levels*3, heightSource='tag' if h else 'estimated_levels' if levels else 'unknown',layer=t.get('layer','0'),bridge=t.get('bridge',''),tunnel=t.get('tunnel',''))
        if 'highway' in t and len(pts)>1: roads.append(dict(obj,kind=t['highway']))
        if 'building' in t and t['building']!='no' and len(pts)>=4 and refs[0]==refs[-1]: buildings.append(dict(obj,kind=t['building']))
    return dict(roads=roads,buildings=buildings,missingWays=missing,unsupportedRelations=relations,source='OpenStreetMap contributors')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('input');p.add_argument('output');a=p.parse_args(); data=convert(a.input)
    with open(a.output,'w') as f:json.dump(data,f,separators=(',',':'))
    print({k:len(v) if isinstance(v,list) else v for k,v in data.items()})
