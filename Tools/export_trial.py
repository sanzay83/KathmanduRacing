"""Build the standalone browser trial from the Nag Pokhari OSM way."""
import json
import sys
from pathlib import Path
from road_surface import carriageway

def coordinates(feature):
    return [[round(p['x'],3),round(p['z'],3)] for p in feature['points']]

def export(source, output):
    data=json.loads(Path(source).read_text())
    roads=[r for r in data['roads'] if carriageway(r)]
    route=next(r for r in roads if r['id']=='28579038')
    layer=dict(route=coordinates(route), buildings=[coordinates(f) for f in data['buildings']],
               roads=[dict(p=coordinates(f), w=f['width'] or 4) for f in roads])
    template=Path(__file__).resolve().parents[1]/'Web/trial.template'
    Path(output).write_text(template.read_text().replace('__MAP__',json.dumps(layer,separators=(',',':'))))

if __name__=='__main__':
    export(*sys.argv[1:])
