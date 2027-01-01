import json
import unittest
from shapely import LineString, Polygon
from plan_shops import root


class StreetTests(unittest.TestCase):
    def test_catalogue(self):
        plans = json.loads((root/'Racing/Frontages.json').read_text())['items']
        course = json.loads((root/'Racing/NagPokhari.json').read_text())['points']
        route = LineString([(p['x'], p['z']) for p in course])
        self.assertEqual(len(plans),len({p['id'] for p in plans}))
        nearby = 0
        for plan in plans:
            ring = list(zip(plan['ring'][::2],plan['ring'][1::2]))
            polygon = Polygon(ring)
            self.assertTrue(polygon.is_valid and polygon.exterior.is_ccw,plan['id'])
            self.assertGreater(polygon.distance(route),.85)
            if plan['shop']:
                self.assertIn(plan['edge'],range(len(ring)))
                nearby += polygon.distance(route)<20
        self.assertGreater(nearby,0)
