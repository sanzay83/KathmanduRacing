"""Convert Yatra beta 43 homesData41.js into the packed Unity resource."""
from pathlib import Path
import base64
import gzip
import json
import struct
import sys
import shutil

folder = Path(__file__).resolve().parents[1]/'Assets/Resources/Yatra'


def convert(source):
    models = json.loads((source/'homesData41.js').read_text().split('=',1)[1].strip(';\n '))
    folder.mkdir(exist_ok=True)
    shutil.copyfile(source/'homes41.jpg', folder/'Atlas.jpg')
    data = bytearray(struct.pack('<I',len(models)))
    bounds = []
    for model in models:
        vertices = base64.b64decode(model['v'])
        indices = base64.b64decode(model['i'])
        count = len(vertices)//18
        assert len(vertices)%18 == len(indices)%6 == 0
        assert max(i for i, in struct.iter_unpack('<H',indices)) < count
        name = model['name'].encode()
        data.extend(struct.pack('<B',len(name))+name)
        data.extend(struct.pack('<II',count,len(indices)//2)+vertices+indices)
        bounds.append(dict(name=model['name'],lo=model['min'],hi=model['max']))
    packed = gzip.compress(data,mtime=0)
    middle = len(packed)//2
    (folder/'HomesA.bytes').write_bytes(packed[:middle])
    (folder/'HomesB.bytes').write_bytes(packed[middle:])
    (folder/'Bounds.json').write_text(json.dumps(bounds,indent=2))


if __name__=='__main__':
    convert(Path(sys.argv[1]))
