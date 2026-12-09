"""LYNX09: two lighter tailplane variants of L2 Vandal.
Run with Python 3 to regenerate only the two new model JSON files.
The LYNX08 build preserves shell, exhausts, fins, wings, gun and glass.
"""
from copy import deepcopy
from pathlib import Path
import json
from build_tail import TAILS, build

VARIANTS = {
    'L3S_Vandal': [
        (1.72, -3.7, -5.72),
        (2.22, -4.12, -6.02),
        (3.1, -4.91, -6.42),
        (3.64, -5.82, -6.82),
        (3.78, -6.12, -6.61),
    ],
    'L3L_Vandal': [
        (1.72, -3.85, -5.68),
        (2.22, -4.26, -6.05),
        (3.02, -5.27, -6.88),
        (3.68, -6.62, -7.62),
        (3.82, -6.94, -7.43),
    ],
}

if __name__ == '__main__':
    out = Path(__file__).resolve().parents[1] / 'Models'
    for name, tail in VARIANTS.items():
        spec = deepcopy(TAILS['L2_Vandal'])
        spec['tail'] = tail
        data = build(spec).data(name)
        (out / (name + '.json')).write_text(
            json.dumps(data, separators=(',', ':')) + '\n', encoding='utf-8')
        print(name, sum(len(p['vertices']) // 9 for p in data['parts']), 'triangles')
