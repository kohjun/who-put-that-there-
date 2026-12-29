"""촬영 의존성, 프레임 기록과 효과음 연결을 플레이어 빌드 없이 검사한다."""
import importlib.util
import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
CAPTURE = ROOT / "Tools/Capture"
SPEC = importlib.util.spec_from_file_location("capture_mix", CAPTURE / "Mix.py")
MIX = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MIX)


class CaptureTests(unittest.TestCase):
    def test_image_conversion_available_to_opt_in_test(self):
        packages = json.loads((ROOT / "Packages/manifest.json").read_text())["dependencies"]
        self.assertIn("com.unity.modules.imageconversion", packages)
        self.assertTrue((CAPTURE / "FactoryReel.cs").exists())

    def test_take_only_first_matching_film_frame(self):
        rows = [
            "film/0000\tBuild\t0.3,0.1\t8\t3\tpreview",
            "film/0035\tBuild\t0.5,0.1\t5\t3\tplaced",
            "film/0036\tBuild\t0.5,0.1\t5\t3\tplaced",
            "film/0061\tImpact\t-1",
            "film/0062\tImpact\t0",
            "02_Contact\tImpact\t0",
            "film/0104\tLeaders\t0.3,0.1,1,귤이,0\t0.6,0.5,2,민트,0",
            "film/0138\tLeaders\t0.3,0.1,2,귤이,0\t0.6,0.5,1,민트,1",
            "film/0139\tLeaders\t0.3,0.1,2,귤이,2\t0.6,0.5,1,민트,1",
        ]
        self.assertEqual(MIX.cues("\n".join(rows)), (35, 62, 138))
        with self.assertRaises(KeyError):
            MIX.cues("\n".join(rows[:-2]))
