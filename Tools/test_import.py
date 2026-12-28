import tempfile,unittest
from pathlib import Path
from import_osm import convert,P
class Tests(unittest.TestCase):
 def test_origin(self):
  x,z=P.transform(85.324,27.7172);self.assertAlmostEqual(x,0,places=5);self.assertAlmostEqual(z,0,places=5)
 def test_ways(self):
  xml='''<osm><way id="1"><nd ref="1"/><nd ref="2"/><nd ref="3"/><nd ref="1"/><tag k="building" v="yes"/><tag k="building:levels" v="2"/></way><way id="2"><nd ref="1"/><nd ref="2"/><tag k="highway" v="residential"/></way><node id="1" lat="27.7172" lon="85.324"/><node id="2" lat="27.7172" lon="85.325"/><node id="3" lat="27.718" lon="85.325"/></osm>'''
  with tempfile.TemporaryDirectory() as d:
   p=Path(d)/'fixture.osm';p.write_text(xml);m=convert(p)
  self.assertEqual(len(m['roads']),1);self.assertEqual(m['buildings'][0]['height'],6);self.assertEqual(m['buildings'][0]['heightSource'],'estimated_levels')
if __name__=='__main__':unittest.main()
