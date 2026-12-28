"""Bake the union of at-grade carriageways against the actual terrain triangles."""
import math
from shapely import LineString, Polygon, box, constrained_delaunay_triangles, union_all

CARRIAGEWAYS = {"motorway", "trunk", "primary", "secondary", "tertiary",
                "residential", "unclassified", "living_street", "service", "road", "track"}
CARRIAGEWAYS.update({"motorway_link", "trunk_link", "primary_link", "secondary_link", "tertiary_link"})


def carriageway(road):
    return (road["kind"] in CARRIAGEWAYS and road.get("layer", "0") in ("", "0")
            and all(road.get(key, "") in ("", "no") for key in ("tunnel", "bridge")))


def bake(roads, x, z, size, terrain=None):
    ox, oz = x * size, z * size
    bounds = box(ox, oz, ox + size, oz + size)
    strips = []
    for road in roads:
        if not carriageway(road) or (terrain and not road.get("elevationKnown")):
            continue
        line = LineString([(p["x"], p["z"]) for p in road["points"]])
        if line.length:
            strip = line.buffer((road.get("width") or 4) / 2, quad_segs=4)
            strips.append(strip.intersection(bounds))
    area = union_all(strips)
    vertices, indices, lookup = [], [], {}

    def emit(shape, height):
        for triangle in constrained_delaunay_triangles(shape).geoms:
            corners = list(triangle.exterior.coords)[:3]
            if triangle.exterior.is_ccw:
                corners.reverse()
            for px, pz in corners:
                key = (round(px, 7), round(pz, 7))
                if key not in lookup:
                    lookup[key] = len(vertices)
                    vertices.append(dict(x=px, z=pz, y=height(px, pz) + 0.04))
                indices.append(lookup[key])

    if not area.is_empty and terrain:
        n, step, heights = terrain["n"], terrain["step"], terrain["heights"]
        if (terrain["x"], terrain["z"], terrain["size"]) != (x, z, size) or (n-1)*step != size:
            raise ValueError("Terrain grid and map tile disagree")
        xmin, zmin, xmax, zmax = area.bounds
        for j in range(max(0, math.floor((zmin-oz)/step)), min(n-1, math.ceil((zmax-oz)/step))):
            for i in range(max(0, math.floor((xmin-ox)/step)), min(n-1, math.ceil((xmax-ox)/step))):
                a, b = ox+i*step, oz+j*step
                patch = area.intersection(box(a,b,a+step,b+step))
                if patch.area == 0:
                    continue
                k = j*n+i
                low, right, top, high = (heights[h] for h in (k,k+1,k+n,k+n+1))
                lower = Polygon([(a,b),(a+step,b),(a,b+step)])
                emit(patch.intersection(lower), lambda u,v: low+(right-low)*(u-a)/step+(top-low)*(v-b)/step)
                emit(patch.difference(lower), lambda u,v: high+(top-high)*(a+step-u)/step+(right-high)*(b+step-v)/step)
    elif not area.is_empty:
        emit(area, lambda u,v: 0)
    return {"vertices": vertices, "indices": indices}
