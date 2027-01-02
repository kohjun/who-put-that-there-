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

    def test_game_view_pairs_have_unique_files_and_cover_all_courses(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        for version in compare.VERSIONS[1:]:
            shots = list(compare.shots(version))
            self.assertEqual(len({Path(key).name for _, _, key, _ in shots}), len(shots))
        shots = list(compare.shots("042"))
        self.assertEqual(sum(pair for _, _, _, pair in shots), 75)
        self.assertEqual({key for _, _, key, pair in shots if not pair},
                         {f"film/Parade{i:02}_000" for i in range(13)})

    def test_outfits_and_demos_have_no_false_before_image(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        previous = {key for _, _, key, _ in compare.shots("042")}
        latest = list(compare.shots("043"))
        self.assertEqual({key for _, _, key, pair in latest if pair}, previous)
        extras = {key for _, _, key, pair in latest if not pair}
        self.assertEqual(len(extras), 14)
        self.assertTrue(extras.isdisjoint(previous))
        self.assertIn("film/Bell_022", extras)
        self.assertIn("74_Outfit", extras)
        shots = list(compare.shots("044"))
        self.assertEqual({key for _, _, key, pair in shots if pair},
                         {key for _, _, key, _ in latest} | {"film/Bell_029", "film/Bell_036"})
        self.assertEqual({key for _, _, key, pair in shots if not pair},
                         {f"film/Works{i:02}_000" for i in range(13)} |
                         {f"film/{key}_{n:03}" for key in ("Clock", "Comet", "Depart") for n in (17, 27)})

        next_shots = list(compare.shots("045"))
        self.assertEqual({key for _, _, key, pair in next_shots if pair},
                         {key for _, _, key, _ in shots})
        self.assertEqual({key.split("_")[0] for _, _, key, pair in next_shots if not pair},
                         {"film/Brace", "film/Boot", "film/Pack"})
        self.assertEqual(len({key for _, _, key, _ in next_shots}), len(next_shots))

        halls = list(compare.shots("046"))
        self.assertEqual({key for _, _, key, pair in halls if pair},
                         {key for _, _, key, _ in next_shots})
        self.assertEqual({key for _, _, key, pair in halls if not pair},
                         {f"film/Hall{i}_{n:03}" for i in range(3) for n in (2, 14, 23)})
        self.assertEqual(len({key for _, _, key, _ in halls}), len(halls))

    def test_highlights_link_only_to_real_frames_in_full_gallery(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        all_images = {(key, pair) for _, _, key, pair in compare.shots("046")}
        small = [(key, pair) for _, _, key, pair in compare.highlights("046")]
        self.assertTrue(set(small).issubset(all_images))
        self.assertEqual((len(small), sum(pair for _, pair in small)), (18, 9))
        self.assertIn(("film/Pack_012", True), small)
        with self.assertRaises(ValueError):
            list(compare.highlights("045"))

    def test_hud_gallery_never_pairs_new_timer_samples_with_unrelated_photos(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        old = {key for _, _, key, _ in compare.shots("046")}
        new = {key for _, _, key, paired in compare.shots("047") if paired}
        self.assertEqual(old, new)
        samples = {key: paired for _, _, key, paired in compare.highlights("047")}
        self.assertEqual(len(samples), 12)
        self.assertTrue(samples["film/Pack_012"])
        self.assertEqual({key for key in samples if not samples[key]},
                         {"75_Help", "76_Entry", "77_Half", "78_Finish"})

    def test_interface_gallery_opens_on_home_and_only_uses_current_frames(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        previous = {key for _, _, key, _ in compare.shots("047")}
        comparison = {key: pair for _, _, key, pair in compare.shots("048")}
        self.assertEqual({key for key, pair in comparison.items() if pair}, previous)
        self.assertEqual(set(comparison) - previous, {"79_Room", "80_Board"})
        for version, count in (("047", 14), ("048", 16)):
            slides = list(compare.interfaces(version))
            self.assertEqual(slides[0][1:3], ("홈", "01_Menu"))
            keys = {key for _, _, key, _ in slides}
            self.assertEqual(len(keys), len(slides))
            self.assertEqual(len(keys), count)
            self.assertTrue(keys <= {key for _, _, key, _ in compare.shots(version)})
            self.assertFalse(any(pair or "/" in key for _, _, key, pair in slides))
            self.assertEqual(keys - previous, {"79_Room", "80_Board"} if version == "048" else set())

    def test_missing_or_extra_frames_do_not_shift_the_comparison(self):
        from tempfile import TemporaryDirectory
        spec = importlib.util.spec_from_file_location("routes", CAPTURE / "Routes.py")
        routes = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(routes)
        with TemporaryDirectory() as folder:
            root = Path(folder)
            film = root / 'film'
            film.mkdir()
            for i in (0, 2):
                (film / f'Act_{i:03}.png').touch()
            with self.assertRaises(ValueError):
                routes.sequence(root, 'Act_', 3, 15)
            (film / 'Act_001.png').touch()
            self.assertEqual(routes.sequence(root, 'Act_', 3, 15)[-1], film / 'Act_%03d.png')
            with self.assertRaises(ValueError):
                routes.sequence(root, 'Act_', 2, 15)

    def test_055_comparisons_use_only_frames_already_in_048(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        previous = {key for _, _, key, _ in compare.shots("048")}
        current = {key for _, _, key, paired in compare.shots("055") if paired}
        self.assertEqual(previous, current)
        compact = [key for _, _, key, paired in compare.highlights("055") if paired]
        self.assertEqual(compact[0], "22_Drive")
        self.assertEqual(len(set(compact)), len(compact))
        self.assertTrue({"42_Course", "03_Shop", "film/Brace_008", "17_Awards"} <= set(compact) <= previous)
        self.assertTrue(current.isdisjoint({"81_Drive", "82_Course", "83_Drive"}))

    def test_056_pairs_hd_photographs_without_mixing_them_with_hud_frames(self):
        spec = importlib.util.spec_from_file_location("compare", CAPTURE / "Compare035.py")
        compare = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(compare)
        i = compare.VERSIONS.index("056")
        self.assertEqual(compare.VERSIONS[i - 1], "055")
        old = {key for _, _, key, pair in compare.highlights("055") if pair}
        new = [key for _, _, key, pair in compare.highlights("056") if pair]
        self.assertEqual(len(set(new)), len(new))
        self.assertEqual(new[:2], ["81_Drive", "82_Course"])
        self.assertEqual(set(new[2:]), old | {f"{index}_Drive" for index in range(26, 32)}
                         | {"04_Editor", "07_Settings", "06_Result"})
        self.assertTrue(set(new[:2]).isdisjoint(key for _, _, key, _ in compare.shots("056")))

    def test_057_compares_same_courses_and_preserves_capture_rate(self):
        def load(name):
            spec = importlib.util.spec_from_file_location(name, CAPTURE / (name + ".py"))
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            return module

        compare, routes = load("Compare035"), load("Routes")
        self.assertEqual(compare.VERSIONS[compare.VERSIONS.index("057") - 1], "056")
        slides = list(compare.highlights("057"))
        self.assertEqual(len({key for _, _, key, paired in slides if paired}), len(slides))
        for group in ("출발 시점", "지형 보기"):
            self.assertEqual([label.removesuffix(" (편집본)") for g, label, _, _ in slides if g == group],
                             list(compare.TRACKS))
        self.assertFalse(any(key in {f"{i}_Drive" for i in range(84, 93)} for _, _, key, _ in slides))
        self.assertEqual({fps for _, _, fps, _ in routes.SURFACES}, {15})
        self.assertEqual(sum(count for _, count, _, _ in routes.SURFACES), 581)
        # RecordHall은 공식 코스 0, 3, 4를 각각 Hall0, Hall1, Hall2로 기록한다.
        halls = {key: title for key, _, _, title in routes.SURFACES if key.startswith("Hall")}
        self.assertTrue(halls["Hall0_"].startswith(compare.TRACKS[0]))
        self.assertTrue(halls["Hall2_"].startswith(compare.TRACKS[4]))

    def test_058_uses_the_previous_raw_sequences_and_never_pairs_new_portraits(self):
        def load(name):
            spec = importlib.util.spec_from_file_location(name, CAPTURE / (name + ".py"))
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            return module

        compare, routes = load("Compare035"), load("Routes")
        self.assertEqual(compare.VERSIONS[compare.VERSIONS.index("058") - 1], "057")
        slides = list(compare.highlights("058"))
        self.assertEqual(len(slides), 40)
        self.assertEqual(len({key for _, _, key, both in slides if both}), len(slides))
        self.assertEqual([label for group, label, _, _ in slides if group == "출발 시점"],
                         [label for group, label, _, _ in slides if group == "지형 보기"])
        self.assertTrue(all(key.startswith("film/") or int(key[:2]) <= 82 for _, _, key, _ in slides))
        self.assertEqual({fps for _, _, fps, _ in routes.MOTION}, {15})
        self.assertEqual(sum(count for _, count, _, _ in routes.MOTION), 635)
        self.assertEqual(len(set(k for k, *_ in routes.MOTION)), len(routes.MOTION))

    def test_059_pairs_matching_cameras_and_retains_both_impact_sequences(self):
        def load(name):
            spec = importlib.util.spec_from_file_location(name, CAPTURE / (name + ".py"))
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            return module

        compare, routes = load("Compare035"), load("Routes")
        self.assertEqual(compare.VERSIONS[compare.VERSIONS.index("059") - 1], "058")
        scenes = list(compare.highlights("059"))
        self.assertEqual(len({key for _, _, key, paired in scenes if paired}), 47)
        self.assertEqual(len(scenes), 47)
        self.assertEqual(scenes[0][2], "93_Wave")
        self.assertEqual([item for item in scenes if item[2] not in compare.FULL_HD],
                         [item for item in compare.highlights("058") if item[2] not in compare.FULL_HD])
        self.assertEqual(len(compare.FULL_HD), 9)
        self.assertNotIn("13_Course", compare.FULL_HD)
        clips = routes.PERFORMANCE
        self.assertEqual([key for key, _, fps, _ in clips if fps == 30], ["Bounce_", "Brace_"])
        self.assertEqual([key for key, *_ in clips[:3]], ["Act_", "Pack_", "Boot_"])
        self.assertEqual(sum(count * 30 // fps for _, count, fps, _ in clips), 1390)

    def test_060_preserves_matched_views_and_records_all_passages(self):
        def load(name):
            spec = importlib.util.spec_from_file_location(name, CAPTURE / (name + ".py"))
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            return module

        compare, routes = load("Compare035"), load("Routes")
        self.assertEqual(compare.VERSIONS[compare.VERSIONS.index("060") - 1], "059")
        self.assertEqual(list(compare.highlights("059")), list(compare.highlights("060")))
        self.assertEqual([clip[3] for clip in routes.PASSAGES], ["Sky Factory", *compare.TRACKS])
        self.assertEqual(len({key for key, *_ in routes.PASSAGES}), 13)
        self.assertEqual(sum(n for _, n, _, _ in routes.PASSAGES), 780)
        for key, _, rate, _ in routes.PASSAGES:
            self.assertRegex(key, r"^(Works|Parade)1[3-9]_$")
            self.assertEqual(rate, 30)
