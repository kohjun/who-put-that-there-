"""Unity가 없어도 장치의 그림 순서와 원본 크기를 확인한다."""

from pathlib import Path
import re
import struct
import unittest
import xml.etree.ElementTree as ET


ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Assets/_Project"


class DeviceIconTests(unittest.TestCase):
    def test_svg_order_matches_wire_ids(self):
        source = PROJECT / "Scripts/Building/Rules/DeviceSpec.cs"
        body = re.search(r"enum\s+DeviceKind\s*:\s*byte\s*\{([^}]*)\}", source.read_text(encoding="utf-8"))
        self.assertIsNotNone(body)
        names = [name.strip() for name in body.group(1).split(",") if name.strip()]
        svg = ET.parse(ROOT / "Tools/Art/DeviceIcons.svg").getroot()
        self.assertEqual([item.get("id") for item in svg if item.get("id")], names)
        self.assertEqual(len(names), 25)

    def test_png_is_5_by_5_transparent_rgba(self):
        with (PROJECT / "Art/Resources/UI/DeviceIcons.png").open("rb") as image:
            header = image.read(26)
        self.assertEqual(header[:8], b"\x89PNG\r\n\x1a\n")
        self.assertEqual(header[12:16], b"IHDR")
        self.assertEqual(struct.unpack(">IIBB", header[16:]), (960, 960, 8, 6))
