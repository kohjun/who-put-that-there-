"""Unity와 Blender가 없어도 BAY2 마감, 좌표 변환과 도색 경계, 회전 여유를 검사한다."""
from pathlib import Path
import math
import struct
import unittest

MODEL = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/Resources/Factory/BubbleHarbor.bytes"


class BubbleHarborKit(unittest.TestCase):
    def test_glass_and_hull_keep_blender_viewport_finishes(self):
        with MODEL.open("rb") as stream:
            self.assertEqual(stream.read(4), b"BAY2")
            stream.read(16 * 3)
            for slot in range(16):
                roughness, metal = struct.unpack("BB", stream.read(2))
                # Ink, Lens, Surf가 광택이 높은 세 열이다. 나머지는 선체 도료다.
                expected = .23 if slot in (0, 11, 12) else .34
                self.assertAlmostEqual(roughness / 255, expected, delta=.5 / 255)
                self.assertEqual(metal, 0)

    def test_paint_winding_and_clearance(self):
        with MODEL.open("rb") as stream:
            self.assertEqual(stream.read(4), b"BAY2")
            self.assertEqual(len({stream.read(3) for _ in range(16)}), 16)
            stream.read(16 * 2)
            total = 0
            for name in ("Skipper", "Bell", "Pump", "Impeller"):
                count, faces = struct.unpack("<HH", stream.read(4))
                total += faces
                vertices = [struct.unpack("<fffhhhBB", stream.read(20)) for _ in range(count)]
                self.assertLess(min(v[7] for v in vertices), 128, name)
                self.assertEqual(max(v[7] for v in vertices), 255, name)
                for x, y, z, nx, ny, nz, paint, _ in vertices:
                    self.assertLess(math.hypot(x, y, z), 4)
                    self.assertAlmostEqual(math.hypot(nx, ny, nz) / 32767, 1, delta=.0001)
                    self.assertLess(paint, 16)
                    if name == "Skipper":
                        self.assertLess(math.hypot(x, y, z) * 1.55, 5.21)
                    if name == "Bell":
                        self.assertLess((math.hypot(x, z) + abs(y) * math.sin(math.radians(6))) * 1.37, 2.48)
                    if name == "Impeller":
                        # 축을 중심으로 한 바퀴 돌아도 고무 링 안쪽에 남는다.
                        self.assertLess(math.hypot(x, y), .832)
                for _ in range(faces):
                    indices = struct.unpack("<HHH", stream.read(6))
                    self.assertLess(max(indices), count)
                    a, b, c = [vertices[k] for k in indices]
                    self.assertEqual(a[6], b[6])
                    self.assertEqual(b[6], c[6])
                    # Blender Z와 Y를 맞바꿀 때 삼각형 순서를 뒤집지 않으면 내적이 음수가 된다.
                    x, y, z = [b[i] - a[i] for i in range(3)]
                    u, v, w = [c[i] - a[i] for i in range(3)]
                    normal = (y * w - z * v, z * u - x * w, x * v - y * u)
                    self.assertGreater(sum(n * (a[i] + b[i] + c[i]) for i, n in enumerate(normal, 3)), 0, name)
            self.assertLess(total, 24000)
            self.assertEqual(stream.read(), b"")
