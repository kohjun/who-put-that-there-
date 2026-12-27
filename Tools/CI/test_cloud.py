"""실제 계정이나 서비스에 접속하지 않고 빌드 설정과 UGS 표시 조건을 검사한다."""

from pathlib import Path
import tempfile
import unittest
import uuid

if __package__:
    from . import cloud
else:
    import cloud


class CloudTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.settings = self.root / "ProjectSettings.asset"
        self.original = b"PlayerSettings:\r\n  cloudProjectId: \r\n  projectName: Toy\r\n"
        self.settings.write_bytes(self.original)
        self.project = str(uuid.uuid4())

    def test_only_cloud_project_uuid_or_unset(self):
        self.assertEqual(cloud.project_id(""), "")
        self.assertEqual(cloud.project_id(self.project.upper()), self.project)
        for bad in [" ", "my project", "{}", str(uuid.UUID(int=0)), self.project + "\nmode=Local"]:
            with self.subTest(value=bad), self.assertRaises(ValueError):
                cloud.project_id(bad)

    def test_no_project_keeps_existing_settings(self):
        cloud.configure(self.settings, "")
        self.assertEqual(self.settings.read_bytes(), self.original)
        self.assertIn("로컬", cloud.verify_player(self.root, ""))

    def test_field_replacement_is_idempotent_and_preserves_crlf(self):
        for _ in range(2):
            cloud.configure(self.settings, self.project)
            self.assertEqual(self.settings.read_bytes(), self.original.replace(
                b"cloudProjectId: ", b"cloudProjectId: " + self.project.encode()))

    def test_mismatched_or_missing_fields_fail_without_overwrite(self):
        for data in [b"PlayerSettings:\n", self.original * 2, self.original.replace(
                b"cloudProjectId: ", b"cloudProjectId: " + str(uuid.uuid4()).encode())]:
            self.settings.write_bytes(data)
            with self.assertRaises(ValueError):
                cloud.configure(self.settings, self.project)
            self.assertEqual(self.settings.read_bytes(), data)

    def test_player_requires_the_requested_public_id(self):
        settings = self.root / "WhoPutThatThere_Data/globalgamemanagers"
        settings.parent.mkdir()
        settings.write_bytes(b"\x00" + self.project.encode() + b"\x00")
        self.assertIn("UGS", cloud.verify_player(self.root, self.project))
        with self.assertRaises(ValueError):
            cloud.verify_player(self.root, str(uuid.uuid4()))


if __name__ == "__main__":
    unittest.main()
