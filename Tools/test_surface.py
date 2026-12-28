import unittest
from shapely import Polygon, union_all
from road_surface import bake

def road(*points, **tags):
    return dict(kind="residential", width=4, elevationKnown=True,
                points=[dict(x=x,z=z) for x,z in points], **tags)

def polygons(mesh):
    pts = [(p['x'],p['z']) for p in mesh['vertices']]
    idx = mesh['indices']
    return [Polygon([pts[i] for i in idx[k:k+3]]) for k in range(0,len(idx),3)]

class RoadTests(unittest.TestCase):
    def test_intersection(self):
        faces=polygons(bake([road((-3,8),(20,8)),road((8,-3),(8,20))],0,0,16))
        self.assertAlmostEqual(sum(f.area for f in faces),112)
        self.assertAlmostEqual(union_all(faces).area,112)
        self.assertTrue(all(not f.exterior.is_ccw for f in faces))

    def test_grid_diagonal(self):
        terrain=dict(x=0,z=0,n=2,step=16,size=16,heights=[0,0,0,16])
        mesh=bake([road((0,4),(16,12))],0,0,16,terrain)
        self.assertGreater(len(mesh['indices']),0)
        for p in mesh['vertices']:
            self.assertAlmostEqual(p['y'],max(0,p['x']+p['z']-16)+0.04)

    def test_bridge(self):
        self.assertEqual(bake([road((1,1),(7,7),bridge="yes")],0,0,16)['indices'],[])
