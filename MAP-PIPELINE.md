# Kathmandu Racing 0.6 — Nag Pokhari pilot

Open KathmanduRacing-Trial.html in a browser and tap **Start race**. The standalone overhead time trial follows OSM way 28579038 for about 451 m. Steering and braking support touch or arrow keys. Leaving the route by more than 12 m resets the car to its last checkpoint and adds two seconds.

The included Kathmandu extract contains 54 highway ways and 532 closed building ways. The surface baker selects 49 at-grade carriageways. The generated road, building and terrain data are packaged under Assets/Resources. The HTML trial uses the plan view; elevation and collision meshes are for Unity. Open Data/NOTICE.txt for source URLs, attribution, licence and scale details.

## Rebuild

Install Python packages pyproj, rasterio, numpy and shapely>=2.1 (GEOS >=3.10). In the project directory run:

```sh
python Tools/import_osm.py Data/pilot.osm map.json
python Tools/elevation.py map.json Data/pilot-dsm.tif build --datum 1300
python Tools/tile_map.py build/elevated.json Assets/Resources/ValleyTiles --road-surfaces --terrain-dir build/TerrainTiles
python Tools/export_trial.py map.json KathmanduRacing-Trial.html
python -m unittest discover -s Tools -v
```

Copy build/TerrainTiles into Assets/Resources after changing elevation. In Unity assign the player transform, ValleyMap prefab and terrain material on TileStreamer. Use an identity-scale streaming root. For Nag Pokhari start near local x=88.58, z=8.83 and place the player above the surface. TileStreamer prefers the baked mesh on new tiles and accepts legacy tiles.

Road buffers are merged per tile, clipped to the terrain triangles, triangulated and raised 4 cm to separate their surface from the terrain. A rounded bend or intersection reflects mapped centrelines and source widths where supplied. Street façades, measured road grades, turn restrictions, building collision in the browser and grade-separated routes remain open. See the historical notes below for earlier milestones.

## Historical notes — 0.2
Unity URP source scripts, not a standalone Unity project or APK. Copy Assets/Scripts into a Unity project. Install pyproj (`pip install pyproj`), obtain a Kathmandu OSM XML extract (Nepal PBF source: https://download.geofabrik.de/asia/nepal.html ; convert/crop with osmium), run `python Tools/import_osm.py valley.osm Assets/valley.json`. Assign JSON and materials to ValleyMap in a scene. Data attribution: © OpenStreetMap contributors, https://www.openstreetmap.org/copyright . Follow ODbL obligations.
New: WGS84 local azimuthal equidistant projection, simple polygon building extrusion with concave roof triangulation, wall UVs, building colliders, explicit height provenance. Unknown heights stay outlines unless preview is enabled. Levels-based heights are estimates. Bridges/tunnels/nonzero layers are omitted rather than falsely placed at ground level. No multipolygon holes, elevation, junction stitching, streaming, driving or real map data yet. Projection is metre-based with small distortion away from origin; not a survey guarantee. Python importer tests use synthetic fixtures only. Unity compilation and mesh rendering untested. Network download failed in build environment.

## v0.3 — spatial tile streaming
Run `python Tools/tile_map.py map.json Assets/Resources/ValleyTiles` in a Unity project. Attach TileStreamer to an identity-scale root, assign player and a ValleyMap prefab with materials, and disable the legacy map renderer on the scene. Default tiles are 256 metres, radius 1. Feature bounding boxes are indexed conservatively; cross-tile objects are reference counted. This is synchronous prototype streaming, not a final optimized renderer; Resources packaging and per-feature objects need replacement/profiling for large datasets. Use a clean output directory for each export. No actual Kathmandu dataset is included. Geofabrik download attempt failed DNS resolution. Unity runtime untested.

## v0.4 — DEM elevation prototype
Install rasterio, numpy and pyproj. Obtain a licensed GeoTIFF DEM with documented vertical datum (e.g. Copernicus DEM GLO-30; retain attribution and license). Run `python Tools/elevation.py map.json dem.tif output --datum 0`, then tile `output/elevated.json` with tile_map.py. Terrain grids use 8 m sample spacing, which does not improve the underlying DEM resolution. Missing cells suppress entire terrain tiles; missing feature elevations suppress rendering. TerrainTile.cs builds a mesh and collider from an assigned terrain JSON; terrain streaming integration is pending. Road vertices sample the DEM, buildings use minimum footprint elevation; road densification, foundations, intersections, bridges and tunnels remain pending. No real DEM or map is included. Tests use synthetic data. Unity compilation and runtime are untested. Geofabrik and Overpass DNS failed. Do not reuse output directories containing stale tiles.

## v0.5 — terrain streaming and road sampling
Copy output/TerrainTiles into Assets/Resources/TerrainTiles alongside ValleyTiles; assign terrainMaterial on TileStreamer. Terrain loads and unloads with elevated feature tiles; missing or mismatched terrain suppresses tile loading. Terrain mesh memory is explicitly released. Road centerlines are subdivided at DEM grid spacing before elevation sampling, preserving original vertices. This improves sampling, not underlying DEM accuracy. Road cubes, junctions, bridge/tunnel omission, foundations and synchronous streaming remain limitations. Unity runtime not tested; no real geodata bundled.
