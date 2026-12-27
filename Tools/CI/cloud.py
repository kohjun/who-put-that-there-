"""Unity 6.0에서 생성한 일회성 빌드 프로젝트에만 공개 Cloud Project ID를 연결한다."""

import argparse
import os
from pathlib import Path
import re
import tempfile
import uuid


def project_id(value):
    if value == "":
        return ""
    value = value.strip()
    if not re.fullmatch(r"[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}", value) or not uuid.UUID(value).int:
        raise ValueError("UNITY_PROJECT_ID는 Unity Cloud의 Project ID여야 합니다. 비어 있지 않은 UUID를 확인하세요.")
    return value.lower()


def configure(settings, requested):
    if settings.is_symlink() or not settings.is_file():
        raise ValueError("Setup Project에서 생성한 ProjectSettings.asset을 찾을 수 없습니다.")
    raw = settings.read_bytes()
    fields = list(re.finditer(rb"^  cloudProjectId: *([^\r\n]*)", raw, re.MULTILINE))
    if len(fields) != 1 or not re.search(rb"^PlayerSettings:\r?$", raw, re.MULTILINE):
        raise ValueError("Unity 6.0 PlayerSettings의 cloudProjectId 필드를 확인하세요.")
    field = fields[0]
    current = field.group(1).strip()
    if current in (b"''", b'""', b"00000000-0000-0000-0000-000000000000"):
        current = b""
    if current and current.lower() != requested.encode():
        raise ValueError("기존 Cloud Project ID와 빌드 설정이 다릅니다. 프로젝트 연결을 확인하세요.")
    if current or not requested:
        return

    # GameCI 컨테이너가 만든 파일을 직접 덮어쓰지 않고 같은 디렉터리에서 교체한다.
    replacement = raw[:field.start()] + b"  cloudProjectId: " + requested.encode() + raw[field.end():]
    with tempfile.TemporaryDirectory(dir=settings.parent) as tmp:
        staged = Path(tmp) / settings.name
        staged.write_bytes(replacement)
        staged.chmod(0o644)
        staged.replace(settings)


def verify_player(player, requested):
    if requested:
        settings = player / "WhoPutThatThere_Data/globalgamemanagers"
        if requested.encode() not in settings.read_bytes().lower():
            raise ValueError("Windows 플레이어의 설정에서 요청한 Unity Cloud Project ID를 확인할 수 없습니다.")
        return "Windows 플레이어에 UGS Project ID가 포함됐습니다. 실제 로그인과 Relay 접속은 게임에서 확인하세요."
    return "로컬 빌드입니다. 인터넷 방은 UNITY_PROJECT_ID 등록 후 새 빌드를 사용하세요."


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("step", choices=["prepare", "configure", "verify"])
    parser.add_argument("--player", type=Path)
    args = parser.parse_args()
    # Project ID는 실행 파일에 들어가는 공개 식별자다. 계정 정보나 API 키를 받지 않는다.
    expected = Path("TestResults/WpttCloudProject.txt")
    try:
        if args.step == "prepare":
            requested = project_id(os.environ["UNITY_PROJECT_ID"])
            expected.parent.mkdir(exist_ok=True)
            with expected.open("x", encoding="ascii") as file:
                file.write(requested)
            mode = "UGS" if requested else "Local"
            with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as output:
                print(f"mode={mode}", file=output)
            print(f"::notice::Windows 빌드 설정 {mode}")
        elif args.step == "configure":
            configure(Path("ProjectSettings/ProjectSettings.asset"), project_id(expected.read_text("ascii")))
        else:
            if not args.player:
                parser.error("--player 경로가 필요합니다.")
            message = verify_player(args.player, project_id(expected.read_text("ascii")))
            print("::notice::" + message)
            with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as summary:
                print(message, file=summary)
    except (KeyError, ValueError, OSError) as error:
        parser.exit(1, f"::error::UGS 빌드 설정 실패  {error}\n")


if __name__ == "__main__":
    main()
