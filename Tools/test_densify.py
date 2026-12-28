import unittest,math
from elevation import densify
class DensifyTests(unittest.TestCase):
 def test_spacing_and_endpoints(self):
  p=[dict(x=-10,z=0),dict(x=10,z=20),dict(x=10,z=30)]
  q=densify(p,8)
  self.assertEqual(q[0],p[0]);self.assertEqual(q[-1],p[-1]);self.assertIn(p[1],q)
  self.assertTrue(all(math.hypot(a['x']-b['x'],a['z']-b['z'])<=8 for a,b in zip(q,q[1:])))
 def test_invalid(self):
  with self.assertRaises(ValueError): densify([],0)
 def test_empty(self): self.assertEqual(densify([],8),[])
