"""Draw the same 256 m surface tiles used by the Unity pilot, with north at the top."""
import json
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[1]/'Assets/Resources'
image = Image.new('RGB',(1024,1280),'#111d24')
draw = ImageDraw.Draw(image)
tiles = sorted((root/'ValleyTiles').glob('*_*.json'))
for path in tiles:
    x,z = map(int,path.stem.split('_'))
    left,top = (x+2)*256,-z*256
    draw.rectangle((left,top,left+255,top+255),'#354841')
for path in tiles:
    mesh = json.loads(path.read_text())['surface']
    points = [(p['x']+512,256-p['z']) for p in mesh['vertices']]
    indices = mesh['indices']
    for i in range(0,len(indices),3):
        draw.polygon([points[k] for k in indices[i:i+3]],'#f3e8c7')
image.save(root/'Racing/Roam.png')
