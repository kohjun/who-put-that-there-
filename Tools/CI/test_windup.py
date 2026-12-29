"""Blender가 없어도 게임에 넘기는 관절, 팔레트, 색인과 거리별 예산을 검사한다."""
from pathlib import Path
import math
import struct
import unittest

MODEL = Path(__file__).resolve().parents[2] / "Assets/_Project/Models/Windup.bytes"


class WindupModel(unittest.TestCase):
    def test_exported_skin(self):
        with MODEL.open("rb") as source:
            def read(fmt):
                fmt = "<" + fmt
                return struct.unpack(fmt, source.read(struct.calcsize(fmt)))

            self.assertEqual(read("4sII"), (b"WPT1", 15, 15))
            names = ["Body", "Head", "Key"]
            for pair in ("Arm", "Leg", "Elbow", "Hand", "Knee", "Boot"):
                names.extend(["Left" + pair, "Right" + pair])
            for name in names:
                key, *pos = read("16s3f")
                self.assertEqual(key.rstrip(b"\0").decode(), name)
                self.assertTrue(all(abs(v) < 1 for v in pos))
                if name == "Body":
                    self.assertEqual(pos, [0, 0, 0])
            sizes = {}
            for _ in range(15):
                key, count, length = read("16sII")
                name = key.rstrip(b"\0").decode()
                self.assertTrue(0 < count <= 65535 and 0 < length <= 300000 and length % 3 == 0)
                rows = [read("6fBB") for _ in range(count)]
                for x, y, z, nx, ny, nz, pigment, joint in rows:
                    self.assertTrue(all(abs(v) < 1.5 for v in (x, y, z)), name)
                    self.assertAlmostEqual(math.hypot(nx, ny, nz), 1, delta=.0001, msg=name)
                    self.assertLess(pigment, 12)
                    self.assertLess(joint, 15)
                if name == "Signal":
                    # 원래 지름 1인 런타임 공용 구에서 마스트와 전구 사이의 틈을 방지한다.
                    for vertex in rows:
                        self.assertAlmostEqual(math.hypot(*vertex[:3]), .5, delta=.00001)
                if name.startswith("Frame"):
                    self.assertEqual({r[-1] for r in rows}, set(range(15)))
                indices = read(f"{length}H")
                self.assertLess(max(indices), count)
                for i in range(0, length, 3):
                    a, b, c = indices[i:i+3]
                    self.assertEqual(rows[a][-2:], rows[b][-2:], name)
                    self.assertEqual(rows[a][-2:], rows[c][-2:], name)
                sizes[name] = length // 3
            self.assertEqual(source.read(), b"")
            self.assertEqual(set(sizes), set("Frame Suit FrameFar SuitFar Visor Mark Eyes Happy Focus "
                                             "Wings Star Ears Bolt Stripes Signal".split()))
            self.assertLess(sizes["Frame"] + sizes["Suit"], 10000)
            self.assertLess(sizes["FrameFar"] + sizes["SuitFar"], 4000)
