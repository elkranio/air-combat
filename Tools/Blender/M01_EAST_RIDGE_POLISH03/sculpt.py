"""EAST_RIDGE_POLISH03: targeted support pass for the thin right wall.

Read the installed 02 export, preserve its topology and exact Y78/78.001
intersection, and generate independent 03 exports plus a guarded Unity installer.
The original 02 authoring remains unchanged. No Blender/Unity process is started.
"""
import importlib.util
import json
import sys
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
BANK = ROOT / "Resources/Blender"
PREVIOUS = BANK / "M01_EAST_RIDGE_POLISH02"
OUT = BANK / "M01_EAST_RIDGE_POLISH03"
EDITOR = ROOT / "Assets/_Project/Editor"
COLS = 23

# Broad positive relief on the flight-facing right wall. Each entry is
# row, column, longitudinal radius, transverse radius, vertical gain and drift.
# These are intentionally wide support masses, not new sharp ridges.
SUPPORTS = {
    13: [(16, 16.0, 7.0, 4.0, 7.0, 0.45), (22, 15.4, 7.0, 4.8, 8.5, 0.18), (29, 14.4, 6.5, 4.2, 5.5, -0.10)],
    14: [(24, 15.6, 7.5, 4.2, 8.0, -0.12), (30, 14.8, 6.0, 3.8, 5.5, -0.20)],
    15: [(14, 16.2, 7.0, 4.2, 8.0, 0.42), (20, 15.5, 8.5, 4.8, 10.5, 0.28), (29, 14.7, 6.0, 4.0, 6.0, -0.12)],
    16: [(11, 16.1, 7.5, 4.4, 7.0, 0.42), (20, 15.6, 8.0, 4.8, 10.0, 0.22), (29, 15.0, 6.5, 4.0, 6.5, -0.18)],
    17: [(22, 17.0, 8.0, 4.6, 9.5, 0.32), (29, 15.9, 7.0, 4.3, 8.5, 0.10), (36, 14.9, 6.0, 3.8, 5.5, -0.18)],
}

# Slight extra low/mid-height body under the wall so it grows out of the massif.
BASE_GAIN = {13: 4.0, 14: 3.5, 15: 4.5, 16: 4.5, 17: 4.2}


def load_base():
    spec = importlib.util.spec_from_file_location(
        "east01", ROOT / "Tools/Blender/M01_EAST_RIDGE_POLISH01/sculpt.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def midpoint_key(p, q=None):
    return tuple(round(p[k] if q is None else (p[k] + q[k]) / 2, 7) for k in "xz")


def midpoints(base, original, current, half, top):
    """Recover the parent edges for all midpoint vertices created by 01 split()."""
    lookup = defaultdict(set)
    verts = current["vertices"]
    for face in original["faces"][:top]:
        for a, b in base.pairs(base.ids(face)):
            edge = tuple(sorted((a, b)))
            lookup[midpoint_key(verts[a], verts[b])].add(edge)
    parents = {}
    for i in range(2 * half, len(verts)):
        candidates = lookup[midpoint_key(verts[i])]
        if len(candidates) != 1:
            raise ValueError(f"ambiguous midpoint {i}: {candidates}")
        parents[i] = next(iter(candidates))
    return parents


def feature(chunk, r, c):
    total = 0.0
    for rr, cc, lr, lc, height, drift in SUPPORTS[chunk]:
        t = ((r - rr) / lr) ** 2 + ((c - cc - drift * (r - rr)) / lc) ** 2
        total += height * max(0.0, 1.0 - t) ** 2
    return total


def smoothstep(base, a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    return base.smooth((x - a) / (b - a))


def mid_band(base, h):
    return smoothstep(base, 0.18, 0.42, h) * (1.0 - smoothstep(base, 0.82, 0.94, h))


def low_band(base, h):
    return smoothstep(base, 0.07, 0.22, h) * (1.0 - smoothstep(base, 0.55, 0.72, h))


def straddles(base, verts, face):
    ys = [verts[i]["y"] for i in base.ids(face)]
    return any(min(ys) <= level <= max(ys) for level in (78.0, base.ALTITUDE))


def sculpt(base, original, current, chunk):
    old = current["vertices"]
    points = [p.copy() for p in old]
    half = len(original["vertices"]) // 2
    if half % COLS or len(old) < 2 * half or original["rim"] != current["rim"]:
        raise ValueError(f"Layout_{chunk}: unexpected source topology")
    rows = half // COLS
    top = next(i for i, f in enumerate(original["faces"]) if max(base.ids(f)) >= half)
    parents = midpoints(base, original, current, half, top)
    frozen = set(current["rim"])
    frozen.update(i for i, p in enumerate(old) if p["y"] <= 92)
    crossing = [f for f in current["faces"] if straddles(base, old, f)]
    for face in crossing:
        frozen.update(base.ids(face))

    crest = max(p["y"] for p in old)
    delta = [0.0] * len(old)

    for r in range(1, rows - 1):
        row = old[r * COLS:(r + 1) * COLS]
        peak = max(p["y"] for p in row)
        if peak <= 92:
            continue
        axis = base.crest(chunk, r)[0]
        taper = base.smooth((r - 2) / 4) * base.smooth((rows - 3 - r) / 4)
        for c in range(1, COLS - 1):
            i = r * COLS + c
            if i in frozen:
                continue
            y = old[i]["y"]
            h = max(0.0, min(1.0, (y - 78.0) / max(1e-5, peak - 78.0)))
            # Only reinforce the right wall side. We intentionally leave the
            # left/inner side alone to preserve the 02 macro read.
            if c < axis - 0.15:
                continue
            u = max(0.0, min(1.0, (c - axis) / max(1.0, 22.0 - axis)))
            support = feature(chunk, r, c) * mid_band(base, h)
            apron = BASE_GAIN[chunk] * (u ** 0.65) * low_band(base, h)
            gain = (support + apron) * taper
            # Keep the wall heavier in the body than at the razor edge.
            gain *= 0.82 + 0.18 * (1.0 - abs(u - 0.62) / 0.62)
            delta[i] = min(crest, max(92.0, y + gain)) - y

    for i, (a, b) in parents.items():
        if i not in frozen:
            y = old[i]["y"]
            delta[i] = min(crest, max(92.0, y + (delta[a] + delta[b]) / 2.0)) - y

    for i, d in enumerate(delta):
        if i not in frozen and d:
            points[i]["y"] += d

    assert all(points[i] == old[i] for i in frozen)
    assert all(p[k] == q[k] for p, q in zip(points, old) for k in "xz")
    assert all(p == q for p, q in zip(points[half:2 * half], old[half:2 * half]))

    f32old = [{k: base.float32(v[k]) for k in "xyz"} for v in old]
    f32new = [{k: base.float32(v[k]) for k in "xyz"} for v in points]
    before = [base.ids(f) for f in current["faces"] if straddles(base, f32old, f)]
    after = [base.ids(f) for f in current["faces"] if straddles(base, f32new, f)]
    assert before == after and all(f32old[i] == f32new[i] for f in before for i in f)

    result = {**current, "vertices": points, "faces": [f.copy() for f in current["faces"]],
              "cornerUV": [uv.copy() for uv in current["cornerUV"]]}
    base.validate(original, result, chunk, top)
    changed = sum(p != q for p, q in zip(old, points))
    assert changed > 0
    print(f"POLISH03 Layout_{chunk}: {changed} moved vertices, {len(before)} identical Y78 crossing faces; "
          f"crest {crest:.1f} -> {max(p['y'] for p in points):.1f}")
    return result


def installer_source():
    """Reuse the current 02 authoring contract and retarget it to 03 assets."""
    src = (EDITOR / "M01EastRidgePolish02Authoring.cs").read_text(encoding="utf-8-sig")
    assert src.count('var revised = Read("M01_EAST_RIDGE_POLISH02", name);') == 1, "02 target contract changed"
    src = src.replace("EastRidgePolish02", "EastRidgePolish03").replace("EAST_RIDGE_POLISH02", "EAST_RIDGE_POLISH03")

    old_mesh = 'static string OriginalMesh(string name) => Base + "Art/Environment/M01EastRidgePolish01/" + name + ".asset";'
    new_mesh = 'static string OriginalMesh(string name) => Base + "Art/Environment/M01EastRidgePolish02/" + name + ".asset";'
    source = 'var source = Read("M01_EAST_RIDGE_POLISH01", name);'
    revised = 'var revised = Read("M01_EAST_RIDGE_POLISH03", name);'
    assert src.count(old_mesh) == 1 and src.count(source) == 1 and src.count(revised) == 1, "02 installer contract changed"
    src = src.replace(old_mesh, new_mesh).replace(source, 'var source = Read("M01_EAST_RIDGE_POLISH02", name);')
    assert 'public static class M01EastRidgePolish03Authoring' in src
    return '// Generated by Tools/Blender/M01_EAST_RIDGE_POLISH03/sculpt.py.\n' + src


def main():
    base = load_base()
    cs = installer_source()
    outputs = {}
    for chunk in sorted(SUPPORTS):
        name = f"Layout_{chunk}_mesh.json"
        original = read(BANK / "M01_RIDGE_LAYOUT_CORRECT02" / name)
        current = read(PREVIOUS / name)
        outputs[name] = sculpt(base, original, current, chunk)
    OUT.mkdir(parents=True, exist_ok=True)
    for name, data in outputs.items():
        (OUT / name).write_text(json.dumps(data, separators=(",", ":")) + "\n", encoding="utf-8")
    (EDITOR / "M01EastRidgePolish03Authoring.cs").write_text(cs, encoding="utf-8")
    print("EAST_RIDGE_POLISH03 five exports and independent installer generated; retain A7 and INTERIOR12B.")


if __name__ == "__main__":
    main()
