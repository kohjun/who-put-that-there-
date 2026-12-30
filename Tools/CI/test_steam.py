"""게임이나 SDK를 실행하지 않고 임시 파일로 SteamPipe 미리보기 경계를 검사한다."""

from contextlib import redirect_stderr, redirect_stdout
import hashlib
import io
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import uuid

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from Tools.Steam import prepare


# 실제 앱·계정과 무관한 검사 전용 정수와 실행할 수 없는 짧은 PE 헤더.
APP = "4294967294"
DEPOT = "4294967293"
PE = b"MZ" + bytes(58) + (64).to_bytes(4, "little") + b"PE\0\0\x64\x86"


class SteamPreviewTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.player = self.root / "원본"
        self.output = self.root / "검사"
        self.project = str(uuid.uuid4())
        self.options = ["--app-id", APP, "--depot-id", DEPOT, "--project-id", self.project]
        for item in prepare.REQUIRED | prepare.ONLINE:
            self.write(item, PE if item in (prepare.EXE, prepare.MONO, "UnityPlayer.dll") else b"mock")
        self.write("WhoPutThatThere_Data/globalgamemanagers", self.project.encode("ascii"))
        self.write("WhoPutThatThere_Data/StreamingAssets/UnityServicesProjectConfiguration.json", b"{}")
        self.write("MonoBleedingEdge/etc/mono/4.5/Browsers/Compat.browser")
        self.write("MonoBleedingEdge/EmbedRuntime/MonoPosixHelper.dll")
        self.write("WhoPutThatThere_Data/Plugins/x86_64/lib_burst_generated.dll")

    def write(self, name, content=b"fixture"):
        path = self.player / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
        return path

    def invoke(self, *args, failure=0):
        messages = io.StringIO()
        with redirect_stdout(messages), redirect_stderr(messages):
            if failure:
                with self.assertRaises(SystemExit) as error:
                    prepare.main(list(map(str, args)))
                self.assertEqual(error.exception.code, failure)
            else:
                prepare.main(list(map(str, args)))
        return messages.getvalue()

    def stage(self, failure=0):
        return self.invoke("stage", self.player, self.output, *self.options, failure=failure)

    def verify(self, failure=0):
        return self.invoke("verify", self.output, *self.options, failure=failure)

    def test_preview_script_is_offline_and_maps_only_content(self):
        self.write("WhoPutThatThere_BurstDebugInformation_DoNotShip/data.txt")
        self.write("WhoPutThatThere_BackUpThisFolder_ButDontShipItWithYourGame/private.dat")
        self.write("WhoPutThatThere_Data/Managed/WhoPutThatThere.pdb")
        self.stage()
        self.verify()
        script = (self.output / prepare.VDF).read_text()
        for line in (f'"AppID" "{APP}"', f'"{DEPOT}"', '"Preview" "1"', '"ContentRoot" "../content"',
                     '"BuildOutput" "../output"', '"DepotPath" "."', '"Recursive" "1"'):
            self.assertIn(line, script)
        self.assertNotIn("setlive", script.lower())
        self.assertNotIn(self.project, script)
        content = self.output / "content"
        entries = list(prepare.inventory(content))
        self.assertFalse(any(x.endswith((".vdf", ".pdb", ".dat", "data.txt")) for x in entries))
        self.assertEqual((content / prepare.NOTICE).read_bytes(), prepare.FONT_LICENSE.read_bytes())
        self.assertFalse((self.player / prepare.NOTICE).exists())
        self.assertTrue((content / prepare.EXE).is_file())

    def test_local_inspection_does_not_stage_an_online_release(self):
        self.write("WhoPutThatThere_Data/globalgamemanagers", b"local")
        self.assertIn("로컬", self.invoke("check", self.player, "--local"))
        self.stage(failure=1)
        self.invoke("stage", self.player, self.output, "--app-id", APP, "--depot-id", DEPOT, "--local", failure=2)
        self.invoke("stage", self.player, self.output, *self.options[:-1], "", failure=1)
        self.assertFalse(self.output.exists())

    def test_ids_cannot_insert_vdf_keys_or_use_the_example_app(self):
        for value in ("0", "480", "-7", "1.5", "１２", "4294967295", '1"\n"SetLive" "default'):
            with self.subTest(value=value):
                for ids in ((value, DEPOT), (APP, value)):
                    with self.assertRaises(ValueError):
                        prepare.build_script(*ids)

    def test_release_must_be_complete_and_x64(self):
        for name in (prepare.EXE, "UnityPlayer.dll", prepare.MONO, "WhoPutThatThere_Data/level0",
                     "WhoPutThatThere_Data/Managed/Unity.Services.Multiplayer.dll"):
            with self.subTest(name=name):
                path = self.player / name
                original = path.read_bytes()
                path.write_bytes(PE[:-2] + b"\x4c\x01" if original == PE else b"")
                self.stage(failure=1)
                self.assertFalse(self.output.exists())
                path.write_bytes(original)

    def test_development_flags_and_editor_assemblies_are_refused(self):
        config = self.write(f"{prepare.DATA}/boot.config", b"profiler-enable=0\r\nplayer-connection-debug=1\n")
        self.stage(failure=1)
        config.write_bytes(b"profiler-enable=0\n")
        self.write(f"{prepare.MANAGED}/WhoPutThatThere.PlayTests.dll")
        self.stage(failure=1)
        self.assertFalse(self.output.exists())

    def test_unknown_files_and_secrets_do_not_enter_depot(self):
        for path in ("steam_appid.txt", "WhoPutThatThere_Data/StreamingAssets/steam_appid.txt",
                     "WhoPutThatThere_Data/Managed/.env", "config/credentials.json", "Unity_lic.ulf",
                     "WhoPutThatThere_Data/Plugins/x86_64/steamclient64.dll", "user.pfx", "cache/log.txt"):
            with self.subTest(path=path):
                file = self.write(path, b"private-value-not-for-logs")
                self.assertNotIn("private-value-not-for-logs", self.stage(failure=1))
                self.assertFalse(self.output.exists())
                file.unlink()

    def test_new_font_notice_preserves_an_existing_valid_legacy_notice(self):
        source = self.write(prepare.OLD_NOTICE, b"wrong")
        self.stage(failure=1)
        source.write_bytes(prepare.OLD_LICENSE.read_bytes())
        self.stage()
        content = self.output / "content"
        self.assertEqual((content / prepare.OLD_NOTICE).read_bytes(), prepare.OLD_LICENSE.read_bytes())
        self.assertEqual((content / prepare.NOTICE).read_bytes(), prepare.FONT_LICENSE.read_bytes())
        self.verify()

    def test_changed_notice_is_rejected_and_original_is_preserved(self):
        source = self.write(prepare.NOTICE, b"missing")
        self.stage(failure=1)
        self.assertEqual(source.read_bytes(), b"missing")
        source.write_bytes(prepare.FONT_LICENSE.read_bytes())
        self.stage()
        (self.output / "content" / prepare.NOTICE).unlink()
        self.verify(failure=1)

    def test_steam_integration_requires_matching_app_runtime_and_license(self):
        for path in prepare.STEAM_FILES:
            self.write(path)
        self.write(prepare.STEAM_DLL, PE)
        self.write(prepare.STEAM_ID, APP.encode("ascii") + b"\r\n")
        self.write(prepare.STEAM_INFO, b"Steamworks.NET Version: 2025.165.0\r\n")
        license_file = self.write(prepare.STEAM_LICENSE, b"test-notice")
        self.write(f"{prepare.MANAGED}/Assembly-CSharp.dll")
        self.stage(failure=1)
        with patch.object(prepare, "STEAM_NOTICE_HASH", hashlib.sha256(license_file.read_bytes()).hexdigest()):
            self.invoke("stage", self.player, self.output, "--app-id", DEPOT, *self.options[2:], failure=1)
            for item in prepare.STEAM_FILES | {f"{prepare.MANAGED}/Assembly-CSharp.dll"}:
                file = self.player / item
                data = file.read_bytes()
                file.unlink()
                self.stage(failure=1)
                file.write_bytes(data)
            self.write(prepare.STEAM_DLL, PE[:-2] + b"\x4c\x01")
            self.stage(failure=1)
            self.write(prepare.STEAM_DLL, PE)
            self.assertIn("Steamworks.NET 파일 포함", self.stage())
            self.verify()

    def test_repeat_does_not_overwrite_and_recursive_output_is_refused(self):
        self.invoke("stage", self.player, self.player / "inside", *self.options, failure=1)
        self.stage()
        self.stage(failure=1)
        self.verify()

    def test_links_and_outside_targets_are_blocked(self):
        outside = self.root / "external"
        outside.mkdir()
        alias = self.root / "alias"
        try:
            alias.symlink_to(outside, target_is_directory=True)
        except OSError:
            self.skipTest("이 계정에서 심볼릭 링크를 만들 수 없습니다.")
        self.invoke("stage", self.player, alias / "out", *self.options, failure=1)
        self.assertFalse((outside / "out").exists())
        (self.player / "linked").symlink_to(outside, target_is_directory=True)
        self.stage(failure=1)
        self.assertFalse(self.output.exists())

    def test_interrupted_copy_never_exposes_partial_content(self):
        with patch.object(prepare.shutil, "copyfile", side_effect=OSError("검사용 복사 오류")):
            self.stage(failure=1)
        self.assertEqual(list(self.root.iterdir()), [self.player])
        self.stage()
        self.verify()

    def test_changed_preview_is_rejected_including_untracked_files(self):
        self.stage()
        path = self.output / prepare.VDF
        original = path.read_bytes()
        path.write_bytes(original.replace(b'"Preview" "1"', b'"Preview" "0"'))
        self.verify(failure=1)
        path.write_bytes(original)
        new_file = self.output / "content" / "WhoPutThatThere_Data/Managed/Extra.dll"
        new_file.write_bytes(b"new")
        self.verify(failure=1)
        new_file.unlink()
        (self.output / "content" / prepare.EXE).write_bytes(PE + b"changed")
        self.verify(failure=1)


if __name__ == "__main__":
    unittest.main()
