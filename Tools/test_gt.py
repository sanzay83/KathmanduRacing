import gzip
import struct
import unittest
from pathlib import Path

class ValleyGTTests(unittest.TestCase):
    def test_parts_and_pivots(self):
        root = Path(__file__).resolve().parents[1]/'Assets/Resources'
        raw = gzip.decompress((root/'Yatra/ValleyGT.bytes').read_bytes())
        cursor = 4
        parts = []
        wheels = set()
        for _ in range(struct.unpack_from('<I',raw)[0]):
            part,x,y,z,vertices,faces = struct.unpack_from('<BfffII',raw,cursor)
            parts.append(part)
            if part == 1:
                wheels.add((round(x,2),round(z,2)))
                self.assertAlmostEqual(y,.41,places=4)
            cursor += 21+12*vertices
            indices = struct.unpack_from(f'<{faces*3}H',raw,cursor)
            self.assertLess(max(indices),vertices)
            cursor += faces*6
        self.assertEqual(cursor,len(raw))
        self.assertEqual(sorted(parts),[0,1,1,1,1,2,2])
        self.assertEqual(wheels,{(x,z) for x in (-.82,.82) for z in (-1.48,1.48)})
