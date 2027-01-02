"""실제 Unity 실행 없이 CI의 실패 처리와 배포 경로를 검사한다."""

from pathlib import Path
import tempfile
import unittest
import xml.etree.ElementTree as ET

if __package__:
    from . import verify
else:
    import verify


def make_result(path, mode):
    root = ET.Element("test-run", result="Passed", total="1", testcasecount="1",
                      passed="1", failed="0", skipped="0", inconclusive="0")
    product = ET.SubElement(root, "test-suite", type="TestSuite", name="Who Put That There?")
    assembly = ET.SubElement(product, "test-suite", type="Assembly", result="Passed",
                             name=verify.ASSEMBLIES[mode] + ".dll")
    ET.SubElement(assembly, "test-case", fullname="WhoPutThatThere.Tests.Example.Run", result="Passed")
    ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)
    return root


def make_build(builds):
    player = builds / "Windows64_20260101_010203_456"
    data = player / "WhoPutThatThere_Data"
    (data / "Managed").mkdir(parents=True)
    (data / "globalgamemanagers").write_bytes(b"fixture")
    (data / "Managed/WhoPutThatThere.dll").write_bytes(b"fixture")
    runtime = player / "MonoBleedingEdge/EmbedRuntime"
    runtime.mkdir(parents=True)
    (runtime / "mono-2.0-bdwgc.dll").write_bytes(b"fixture")
    pe = b"MZ" + bytes(58) + (64).to_bytes(4, "little") + b"PE\0\0\x64\x86"
    for name in ("WhoPutThatThere.exe", "UnityPlayer.dll"):
        (player / name).write_bytes(pe)
    return player


class VerifyTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        self.xml = root / "results.xml"
        self.builds = root / "Builds"
        self.output = root / "배포 폴더"

    def test_samples_include_only_known_measurements_on_success(self):
        root = make_result(self.xml, "PlayMode")
        sample = "WPTT Relay | 1라운드 | 입력 확인 평균 152ms | 최대 수신 간격 181ms"
        race = "WPTT TCP | 구름 오르막 1라운드 | 30Hz 입력 주행 방장 12.33초, 참가자 14.50초, 복귀 1회"
        lag = ("WPTT Relay 주행 | 2라운드 | 완주 13.30초 15.13초 | 복귀 1회 | "
               "확인 212건 평균 324ms | 최대 수신 간격 271ms | 최대 보정 287cm | 즉시 표시 202cm")
        case = root.find(".//test-case")
        corrected = lag + " | 보정 200건 P50 0cm P95 200+cm 중복 조정 15회"
        peak = corrected + " | 최대 시점 간격 4틱 확인 증가 6건 대기 9건 높이 12cm"
        visible = peak + " | 화면 최대 시점 보정 67cm 수직 이동 2cm"
        jpg = "WPTT JPG 0709 | draw 135 read 4 save 5 ms"
        ride = "WPTT Relay 열차 | 3명 28m | 확인 61/70건 | 평균 56/68ms"
        grid = "WPTT Grid | SW 16 Full | 720p 20 P50 80.10ms P95 110.15ms"
        hd = grid.replace("720p", "1080p") + " | driver NA MiB textures 130.01 MiB"
        render = "WPTT Render | SW 2 Eco | 720p 20 P50 83.04ms P95 114.90ms"
        ET.SubElement(case, "output").text = f"token\n{sample} private\nWPTT TCP | 초대코드\n{race}\n{lag}\n{corrected} secret\n{peak} private\n{visible} private\n{ride}\n{render} ignored\n{grid}\n{hd}\n{jpg}"
        ET.ElementTree(root).write(self.xml, encoding="utf-8")
        self.assertEqual(list(verify.play_samples(self.xml)), [sample, race, lag, corrected, peak, visible, ride, render, grid, hd, jpg])
        case.set("result", "Failed")
        ET.ElementTree(root).write(self.xml, encoding="utf-8")
        self.assertEqual(list(verify.play_samples(self.xml)), [])

    def test_each_mode_requires_its_own_assembly(self):
        for mode in verify.ASSEMBLIES:
            root = make_result(self.xml, mode)
            self.assertEqual(verify.verify_tests(mode, self.xml), 1)
            other = "PlayMode" if mode == "EditMode" else "EditMode"
            with self.assertRaises(ValueError):
                verify.verify_tests(other, self.xml)
            # 두 모드를 한 XML로 합친 경우도 두 개의 독립적인 성공으로 인정하지 않는다.
            mixed = make_result(self.xml, other)
            root.append(mixed.find("test-suite"))
            root.attrib.update(total="2", passed="2", testcasecount="2")
            ET.ElementTree(root).write(self.xml)
            with self.assertRaises(ValueError):
                verify.verify_tests(mode, self.xml)

    def test_missing_empty_or_unreadable_report(self):
        with self.assertRaises(ValueError):
            verify.verify_tests("EditMode", self.xml)
        for bad in ("", "<broken", "<test-run result='Passed' total='0' passed='0'/>"):
            self.xml.write_text(bad)
            with self.assertRaises((ValueError, ET.ParseError)):
                verify.verify_tests("EditMode", self.xml)

    def test_failed_skipped_incomplete_and_wrong_project(self):
        for query, key, value in [
            (".", "result", "Failed"), (".", "skipped", "1"), (".", "inconclusive", "1"),
            (".", "failed", "1"), (".", "total", "2"), (".", "passed", "0"),
            (".//test-case", "result", "Skipped"), (".//test-case", "result", "Failed"),
            (".//test-case", "fullname", "Other.Tests.Run"),
        ]:
            with self.subTest(query=query, key=key, value=value):
                root = make_result(self.xml, "PlayMode")
                root.find(query).set(key, value)
                ET.ElementTree(root).write(self.xml)
                with self.assertRaises(ValueError):
                    verify.verify_tests("PlayMode", self.xml)

    def test_player_contains_runtime_but_no_debug_backups(self):
        source = make_build(self.builds)
        for folder in ("WhoPutThatThere_BurstDebugInformation_DoNotShip",
                       "WhoPutThatThere_BackUpThisFolder_ButDontShipItWithYourGame"):
            (source / folder).mkdir()
        verify.package(self.builds, self.output)
        self.assertEqual({p.name for p in self.output.iterdir()},
                         {"WhoPutThatThere.exe", "UnityPlayer.dll", "WhoPutThatThere_Data", "MonoBleedingEdge"})
        self.assertTrue((self.output / "WhoPutThatThere_Data/Managed/WhoPutThatThere.dll").is_file())
        self.assertTrue((self.output / "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll").is_file())
        with self.assertRaises(ValueError):
            verify.package(self.builds, self.output)

    def test_missing_or_multiple_builds_are_rejected(self):
        with self.assertRaises(ValueError):
            verify.package(self.builds, self.output)
        make_build(self.builds)
        (self.builds / "Windows64_old").mkdir()
        with self.assertRaises(ValueError):
            verify.package(self.builds, self.output)
        self.assertFalse(self.output.exists())

    def test_wrong_architecture_missing_or_empty_files(self):
        source = make_build(self.builds)
        for path in source.rglob("*"):
            if not path.is_file():
                continue
            with self.subTest(file=path):
                contents = path.read_bytes()
                path.write_bytes(contents[:-2] + b"\x4c\x01" if contents.startswith(b"MZ") else b"")
                with self.assertRaises(ValueError):
                    verify.package(self.builds, self.output)
                path.write_bytes(contents)
        (source / "WhoPutThatThere_Data/globalgamemanagers").unlink()
        with self.assertRaises(ValueError):
            verify.package(self.builds, self.output)
        self.assertFalse(self.output.exists())

    def test_output_inside_build_or_symlink_is_rejected(self):
        source = make_build(self.builds)
        with self.assertRaises(ValueError):
            verify.package(self.builds, source / "recursive")
        (source / "WhoPutThatThere_Data/external").symlink_to(source.parent, target_is_directory=True)
        with self.assertRaises(ValueError):
            verify.package(self.builds, self.output)
        self.assertFalse(self.output.exists())


if __name__ == "__main__":
    unittest.main()
