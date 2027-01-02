"""Blender 없이도 전신 리그, 프리팹 적합성, 거리별 관절과 AO를 검토한다."""
from collections import Counter
from math import cos, hypot, radians, sin
from pathlib import Path
import struct
import unittest

ROOT = Path(__file__).resolve().parents[2] / 'Assets/_Project'
BASE = ROOT / 'Models/Windup.bytes'
HERO = ROOT / 'Art/Resources/WindupHero.bytes'


def read(source, fmt):
    data = struct.Struct('<' + fmt)
    return data.unpack(source.read(data.size))


def pose(row, angle, pivots):
    x, y, z, nx, ny, nz, _, primary, secondary, weight, _ = row
    for bone, t in ((primary, 1 - weight / 256), (secondary, weight / 256)):
        if bone not in (7, 8, 11, 12):
            continue
        a = radians(-angle if bone < 9 else angle)
        c, s = 1 + t * (cos(a) - 1), t * sin(a)
        _, py, pz = pivots[bone]
        y, z = py + c * (y - py) - s * (z - pz), pz + s * (y - py) + c * (z - pz)
        ny, nz = c * ny - s * nz, s * ny + c * nz
    return x, y, z, nx, ny, nz


def facing(p, q, r):
    a, b, c = (q[i] - p[i] for i in range(3))
    d, e, f = (r[i] - p[i] for i in range(3))
    x, y, z = (p[i] + q[i] + r[i] for i in range(3, 6))
    return x * (b*f - c*e) + y * (c*d - a*f) + z * (a*e - b*d)


class WindupHero(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with HERO.open('rb') as f:
            cls.header = read(f, '4sII')
            cls.rig = [read(f, '16s3f') for _ in range(15)]
            cls.meshes = {}
            for _ in range(5):
                key, count, length = read(f, '16sII')
                rows = [read(f, '6f5B') for _ in range(count)]
                faces = [read(f, '3H') for _ in range(length // 3)]
                cls.meshes[key.rstrip(b'\0').decode()] = rows, faces
            cls.tail = f.read()

    def test_baker_source_and_slot_signature(self):
        self.assertEqual(self.header, (b'WPT2', 15, 5))
        self.assertEqual(self.tail, b'')
        self.assertEqual(list(self.meshes), ['Frame', 'Suit', 'FrameFar', 'SuitFar', 'Visor'])
        code = (ROOT / 'Scripts/Art/WindupHero.cs').read_text()
        with BASE.open('rb') as f:
            self.assertEqual(read(f, '4sII'), (b'WPT1', 15, 15))
            self.assertEqual(self.rig, [read(f, '16s3f') for _ in range(15)])
            for _ in range(15):
                key, count, length = read(f, '16sII')
                name = key.rstrip(b'\0').decode()
                keys = []
                for _ in range(count):
                    x, y, z, nx, ny, nz, slot, joint = read(f, '6fBB')
                    # WindupBaker.ReadMesh와 같은 UV 중심값. 바이저에는 본 채널이 없다.
                    u = (slot + .5) / 16
                    value = 0
                    for v in (int(x * 4096), int(y * 4096), int(z * 4096),
                              round(nx * 128), round(ny * 128), round(nz * 128),
                              int((u * 16 - .5) * 4096), joint * 4096 if name != 'Visor' else 0):
                        value = (value * 31 ^ v) & 0xffffffff
                    keys.append(value)
                total = sum(keys)
                def face(a, b, c):
                    return ((a * 31 ^ b) * 31 ^ c) & 0xffffffff
                for _ in range(length // 3):
                    a, b, c = (keys[i] for i in read(f, '3H'))
                    total += min(face(a, b, c), face(b, c, a), face(c, a, b))
                total &= 0xffffffff
                if name in self.meshes:
                    self.assertIn(f'{count}, {length}, 0x{total:08x}', code, name)

    def test_closed_surfaces_palette_and_bake(self):
        for name, (rows, faces) in self.meshes.items():
            slots = {r[6] for r in rows}
            self.assertEqual(slots, {9} if 'Suit' in name else {2, 4, 10} if name == 'Visor' else {0, 1, 2, 3, 4})
            self.assertEqual(min(r[10] for r in rows), 0)
            self.assertGreater(max(r[10] for r in rows), 100)
            edges = Counter()
            for a, b, c in faces:
                self.assertEqual(len({rows[v][6] for v in (a, b, c)}), 1)
                edges.update(((a, b), (b, c), (c, a)))
            self.assertTrue(all(n == 1 and edges[b, a] == 1 for (a, b), n in edges.items()), name)
            for row in rows:
                self.assertAlmostEqual(hypot(*row[3:6]), 1, delta=.0001)
                self.assertLess(hypot(*row[:3]), 1.5)
                self.assertLess(max(row[7:9]), 15)
                self.assertLessEqual(row[9], 128)
        self.assertLess(max(v[2] for v in self.meshes['Visor'][0]), .44814)
        for name in ('Suit', 'SuitFar'):
            self.assertEqual({r[7] for r in self.meshes[name][0]}, {0, 1})
        for name in ('Frame', 'FrameFar'):
            rows = self.meshes[name][0]
            self.assertEqual({r[7] for r in rows if r[9] == 0}, set(range(15)))
            weights = Counter(tuple(sorted(row[7:9])) for row in rows if row[9])
            self.assertEqual(set(weights), {(3, 7), (4, 8), (5, 11), (6, 12)})
            self.assertGreaterEqual(min(weights.values()), 15)
            self.assertTrue(any(v[9] == 128 for v in rows))
            self.assertAlmostEqual(min(v[1] for v in rows), -.84, delta=.002)
            self.assertAlmostEqual(max(v[0] for v in rows if v[7] == 2), .377, delta=.01)
        triangles = {k: len(v[1]) for k, v in self.meshes.items()}
        near = triangles['Frame'] + triangles['Suit'] + triangles['Visor']
        far = triangles['FrameFar'] + triangles['SuitFar'] + triangles['Visor']
        self.assertLessEqual(near, 13000)
        self.assertLess(far, near * .4)

    def test_no_inverted_faces_during_bends(self):
        pivots = [p[1:] for p in self.rig]
        for name, (rows, faces) in self.meshes.items():
            for angle in ((0, 20, 41, 58, 71, 79, 82) if 'Frame' in name else (0,)):
                points = [pose(row, angle, pivots) for row in rows]
                for a, b, c in faces:
                    if facing(points[a], points[b], points[c]) <= 0:
                        self.fail(f'{name} {angle}도 면 {a}, {b}, {c}')
