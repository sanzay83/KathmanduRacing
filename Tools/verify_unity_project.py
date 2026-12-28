"""Check the distributable pilot scene, resource links and mapped driving corridor."""
import json
import re
from pathlib import Path
from shapely import LineString, Polygon, union_all

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
RESOURCES = ASSETS / "Resources"


def read(path):
    return json.loads(path.read_text())


def guid(path):
    return re.search(r"^guid: (\w+)$", Path(str(path)+".meta").read_text(), re.M)[1]


def verify():
    files = [p for p in ASSETS.rglob("*") if p.suffix != ".meta"]
    ids = [guid(p) for p in files]
    assert len(ids) == len(set(ids)), "Duplicate GUID"
    scene = ASSETS / "Scenes/NagPokhari.unity"
    assert guid(scene) in (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text()
    race = ASSETS / "Scripts/PilotRace.cs"
    assert guid(race) in scene.read_text()
    for name in re.findall(r'Mat\("(\w+)"\)', race.read_text()):
        assert (RESOURCES / "Racing" / (name+".mat")).is_file(), name
    route = read(RESOURCES / "Racing/NagPokhari.json")["points"]
    line = LineString([(p["x"],p["z"]) for p in route])
    assert 450 < line.length < 452
    manifest = read(RESOURCES / "ValleyTiles/manifest.json")
    buildings, faces = {}, []
    for tile in manifest["tiles"]:
        name = f"{tile['x']}_{tile['z']}.json"
        height = read(RESOURCES / "TerrainTiles" / name)
        assert len(height["heights"]) == height["n"]**2
        features = read(RESOURCES / "ValleyTiles" / name)
        buildings.update({b["id"]: b for b in features["buildings"]})
        mesh = features["surface"]
        coords = [(p["x"],p["z"]) for p in mesh["vertices"]]
        indices = mesh["indices"]
        for i in range(0,len(indices),3):
            faces.append(Polygon([coords[k] for k in indices[i:i+3]]))
    surface = union_all(faces)
    for i in range(int(line.length)+2):
        assert line.interpolate(i).distance(surface) < 0.001, f"Missing surface at {i} m"
    for building in buildings.values():
        footprint = Polygon([(p["x"],p["z"]) for p in building["points"]])
        assert line.distance(footprint) >= 0.85, building["id"]
    print(f"Verified {len(ids)} asset IDs, {len(manifest['tiles'])} terrain/map pairs, "
          f"{len(buildings)} footprints, and {line.length:.2f} m of course.")


if __name__ == "__main__":
    verify()
