"""Import Yatra beta 43 player vehicle 4. Keep the authored metre scale and wheel pivots."""
import base64
import gzip
import json
import struct
import sys
from pathlib import Path


def export(source):
    fleet = json.JSONDecoder().raw_decode(source.read_text().split('=',1)[1])[0]
    palette, paint, parts = fleet[4][0]
    data = bytearray(struct.pack('<I',len(parts)))
    for kind, pivot, glass, pos, normal, color, faces in parts:
        assert kind in ('wheel','body','caliper') and not glass
        positions = list(struct.iter_unpack('<hhh',base64.b64decode(pos)))
        normals = list(struct.iter_unpack('<bbb',base64.b64decode(normal)))
        colors = base64.b64decode(color)
        indices = list(struct.iter_unpack('<HHH',base64.b64decode(faces)))
        assert len(positions)==len(normals)==len(colors)
        # Mirror the source -Z nose to Unity +Z. Each wheel rotates around its own hub.
        data.extend(struct.pack('<BfffII',('body','wheel','caliper').index(kind),
                                pivot[0],pivot[1],-pivot[2],len(colors),len(indices)))
        for point, n, slot in zip(positions,normals,colors):
            rgb = 0xc51a25 if palette[slot]==paint else palette[slot]
            data.extend(struct.pack('<hhhbbbBBB',point[0],point[1],-point[2],
                                    n[0],n[1],-n[2],rgb>>16,(rgb>>8)&255,rgb&255))
        for a,b,c in indices:
            assert max(a,b,c)<len(colors)
            data.extend(struct.pack('<HHH',a,c,b))
    target = Path(__file__).resolve().parents[1]/'Assets/Resources/Yatra/ValleyGT.bytes'
    target.write_bytes(gzip.compress(data,mtime=0))


if __name__=='__main__':
    export(Path(sys.argv[1]))
