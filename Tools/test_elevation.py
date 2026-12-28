import unittest,tempfile
from pathlib import Path
import numpy as np,rasterio,json
from rasterio.transform import from_origin
from elevation import build
from import_osm import P
class ElevationTests(unittest.TestCase):
 def test_constant_and_seam(self):
  with tempfile.TemporaryDirectory() as tmp:
   p=Path(tmp); dem=p/'dem.tif'
   with rasterio.open(dem,'w',driver='GTiff',width=100,height=100,count=1,dtype='float32',crs=P.target_crs.to_wkt(),transform=from_origin(-100,700,10,10),nodata=-9999) as dst: dst.write(np.full((100,100),1300,dtype='float32'),1)
   d={'roads':[{'id':'1','points':[{'x':10,'z':10},{'x':300,'z':10}]}],'buildings':[]}; r=build(d,dem,p/'out',datum=1200); self.assertEqual(r['missingTiles'],[]); self.assertEqual(d['roads'][0]['points'][0]['y'],100); a=json.loads((p/'out/0_0.json').read_text()); b=json.loads((p/'out/1_0.json').read_text()); self.assertEqual(a['heights'][32::33],b['heights'][::33])
 def test_invalid_spacing(self):
  with self.assertRaises(ValueError): build({},'none','none',step=7)
if __name__=='__main__':unittest.main()
