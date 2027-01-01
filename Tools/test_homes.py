import gzip
import json
import math
import struct
import unittest
from shapely import Polygon
from place_homes import root, generate


class HouseTests(unittest.TestCase):
    def test_model_data(self):
        folder = root/'Yatra'
        raw = gzip.decompress(b''.join((folder/name).read_bytes() for name in ('HomesA.bytes','HomesB.bytes')))
        bounds = json.loads((folder/'Bounds.json').read_text())
        self.assertEqual(struct.unpack_from('<I',raw)[0],len(bounds))
        cursor = 4
        for item in bounds:
            n = raw[cursor]
            cursor += 1
            self.assertEqual(item['name'],raw[cursor:cursor+n].decode())
            cursor += n
            vertices,indices = struct.unpack_from('<II',raw,cursor)
            cursor += 8
            self.assertEqual(indices%3,0)
            self.assertLessEqual(max(raw[cursor+16:cursor+18*vertices:18]),12)
            cursor += 18*vertices
            self.assertLess(max(struct.unpack_from(f'<{indices}H',raw,cursor)),vertices)
            cursor += 2*indices
        self.assertEqual(cursor,len(raw))

    def test_lot_fit(self):
        models = json.loads((root/'Yatra/Bounds.json').read_text())
        plans = {p['id']:p for p in json.loads((root/'Racing/Frontages.json').read_text())['items']}
        sites = json.loads((root/'Yatra/Sites.json').read_text())['items']
        self.assertEqual({s['model'] for s in sites},set(range(11)))
        self.assertEqual(len({s['id'] for s in sites}),len(sites))
        self.assertEqual([s['id'] for s in generate()],[s['id'] for s in sites])
        for s in sites:
            m = models[s['model']]
            ring = plans[s['id']]['ring']
            lot = Polygon(list(zip(ring[::2],ring[1::2])))
            theta = math.radians(s['yaw'])
            a,b = math.cos(theta),math.sin(theta)
            corners = []
            for x in (m['lo'][0],m['hi'][0]):
                for z in (m['lo'][2],m['hi'][2]):
                    corners.append((s['x']+x*s['sx']*a+z*s['sz']*b, s['z']-x*s['sx']*b+z*s['sz']*a))
            self.assertTrue(lot.buffer(.001).covers(Polygon(corners).convex_hull))
