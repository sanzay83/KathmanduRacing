import unittest,tempfile,json
from pathlib import Path
from tile_map import partition,write
class TileTests(unittest.TestCase):
 def fixture(self): return {'roads':[{'id':'1','points':[{'x':-10,'z':10},{'x':300,'z':10}]}],'buildings':[{'id':'1','points':[{'x':10,'z':10},{'x':20,'z':20}]}]}
 def test_crossing(self):
  f,t=partition(self.fixture(),256);self.assertEqual(len(f),2);self.assertIn('roads:1',t[-1,0]);self.assertIn('roads:1',t[1,0]);self.assertIn('buildings:1',t[0,0])
 def test_write(self):
  with tempfile.TemporaryDirectory() as d:
   m=write(self.fixture(),d);self.assertEqual(m['featureCount'],2);self.assertEqual(len(json.loads((Path(d)/'0_0.json').read_text())['roads']),1)
 def test_invalid(self):
  with self.assertRaises(ValueError): partition(self.fixture(),0)
