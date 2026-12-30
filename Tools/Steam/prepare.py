"""압축을 푼 Windows 플레이어를 점검하고 SteamPipe 미리보기 폴더를 만든다."""

import argparse
import hashlib
from pathlib import Path
import re
import shutil
import stat
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
if __name__ == "__main__":
    sys.path.insert(0, str(ROOT))
from Tools.CI import cloud, verify


DATA = "WhoPutThatThere_Data"
MANAGED = f"{DATA}/Managed"
NATIVE = f"{DATA}/Plugins/x86_64"
EXE = "WhoPutThatThere.exe"
MONO = "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"
NOTICE = "ThirdPartyNotices/Pretendard-OFL.txt"
OLD_NOTICE = "ThirdPartyNotices/NotoSansKR-OFL.txt"
OLD_LICENSE = ROOT / "Tools/Steam/Notices/NotoSansKR-OFL.txt"
FONT_LICENSE = ROOT / "Assets/_Project/Art/Fonts/OFL.txt"
STEAM_ID = "WpttSteamAppId.txt"
STEAM_LICENSE = "Steamworks.NET-LICENSE.txt"
STEAM_DLL = f"{NATIVE}/steam_api64.dll"
STEAM_INFO = f"{DATA}/Plugins/Steamworks.NET.txt"
STEAM_FILES = {STEAM_ID, STEAM_LICENSE, STEAM_DLL, f"{MANAGED}/com.rlabrecque.steamworks.net.dll"}
# Steamworks.NET 2025.165.0 LICENSE.md와 LICENSE.txt에 공통인 MIT 고지. 줄 바꿈과 BOM만 정규화한다.
STEAM_NOTICE_HASH = "5760a1a32c5b06c462ecacda9162d6987ae8fa3738f522e55dcd31120a190e4c"
REQUIRED = {
    EXE, "UnityPlayer.dll", MONO, f"{DATA}/globalgamemanagers", f"{DATA}/level0",
    f"{DATA}/boot.config", f"{MANAGED}/WhoPutThatThere.dll", f"{MANAGED}/UnityEngine.CoreModule.dll",
    f"{MANAGED}/mscorlib.dll",
}
ONLINE = {f"{MANAGED}/{name}.dll" for name in (
    "Unity.Services.Core", "Unity.Services.Authentication", "Unity.Services.Multiplayer",
    "Unity.Networking.Transport",
)}

# 프로젝트 루트나 SDK 전체를 전달해도 해당 파일이 업로드 대상에 섞이지 않게 한다.
PAYLOAD = re.compile("|".join((
    r"UnityCrashHandler64\.exe|(?:D3D12/)?(?:D3D12Core|WinPixEventRuntime)\.dll",
    r"MonoBleedingEdge/EmbedRuntime/(?:MonoPosixHelper|mono-native|MonoSupportW)\.dll",
    r"MonoBleedingEdge/etc/mono/(?:browscap\.ini|config|mconfig/config\.xml)",
    r"MonoBleedingEdge/etc/mono/[0-9.]+/(?:Browsers/Compat\.browser|DefaultWsdlHelpGenerator\.aspx|"
    r"machine\.config|settings\.map|web\.config)",
    rf"{MANAGED}/[A-Za-z0-9_.-]+\.dll(?:\.config)?",
    rf"{NATIVE}/lib_burst_generated\.dll",
    rf"{DATA}/(?:app\.info|RuntimeInitializeOnLoads\.json|ScriptingAssemblies\.json)",
    rf"{DATA}/(?:globalgamemanagers|resources|sharedassets[0-9]+|level[0-9]+)(?:\.assets)?(?:\.resS|\.resource)?",
    rf"{DATA}/Resources/(?:unity default resources|unity_builtin_extra)",
    rf"{DATA}/StreamingAssets/UnityServicesProjectConfiguration\.json",
)))
DEVELOPMENT_FLAGS = re.compile(
    rb"^\s*(?:wait-for-(?:native|managed)-debugger|player-connection-debug|profiler-enable)\s*=\s*(?:1|true)\s*$",
    re.MULTILINE | re.IGNORECASE,
)
SKIP_DIRS = ("_DoNotShip", "_BackUpThisFolder_ButDontShipItWithYourGame")
VDF = "scripts/app_build.vdf"
CHECKSUMS = "SHA256SUMS"


def steam_id(value):
    if not re.fullmatch(r"[1-9][0-9]{0,9}", value) or int(value) >= 0xFFFFFFFF or value == "480":
        raise ValueError("Steamworks에서 발급한 본인 게임의 양의 십진수 ID를 지정하세요.")
    return value


def build_script(app_id, depot_id):
    # SteamCMD에서 상대 경로의 기준은 이 VDF가 있는 디렉터리다.
    return f'''"AppBuild"
{{
    "AppID" "{steam_id(app_id)}"
    "Desc" "WhoPutThatThere - Windows x64 UGS"
    "Preview" "1"
    "ContentRoot" "../content"
    "BuildOutput" "../output"
    "Depots"
    {{
        "{steam_id(depot_id)}"
        {{
            "FileMapping"
            {{
                "LocalPath" "*"
                "DepotPath" "."
                "Recursive" "1"
            }}
            "FileExclusion" "steam_appid.txt"
            "FileExclusion" "*.pdb"
            "FileExclusion" "*.mdb"
        }}
    }}
}}
'''.encode("ascii")


def checked_stat(path):
    info = path.lstat()
    if stat.S_ISLNK(info.st_mode) or getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT:
        raise ValueError(f"링크 또는 Windows 연결 지점은 사용할 수 없습니다. {path.name}")
    return info


def directory(path):
    root = path.absolute()
    for part in (*reversed(root.parents), root):
        if part.name == ".." or not stat.S_ISDIR(checked_stat(part).st_mode):
            raise ValueError("상위 이동 기호가 없는 실제 폴더를 지정하세요.")
    return root


def inventory(root, *, raw=False):
    files = {}
    seen = set()

    def visit(folder):
        for path in folder.iterdir():
            info = checked_stat(path)
            name = path.relative_to(root).as_posix()
            if (name.casefold() in seen or not re.fullmatch(r"[A-Za-z0-9_][A-Za-z0-9_. -]*", path.name)
                    or path.name.endswith((" ", "."))
                    or re.match(r"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)", path.name, re.IGNORECASE)):
                raise ValueError(f"Windows에서 중복되거나 허용하지 않는 이름입니다. {name!r}")
            seen.add(name.casefold())
            if stat.S_ISDIR(info.st_mode):
                if raw and path.name.endswith(SKIP_DIRS):
                    continue
                visit(path)
            elif not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
                raise ValueError(f"일반 파일이 아니거나 하드 링크입니다. {name}")
            elif raw and path.suffix.lower() in (".pdb", ".mdb"):
                continue
            else:
                files[name] = path

    visit(root)
    return files


def normalized(path):
    return path.read_text(encoding="utf-8-sig").strip().encode("utf-8")


def legacy_notice(path):
    # 이전 배포본의 고지 한 줄에 공백이 붙어 있었다. 행 끝 공백만 무시한다.
    return [line.rstrip() for line in normalized(path).splitlines()]


def player_files(source, app_id, project_id, *, raw=True):
    files = inventory(source, raw=raw)
    required = REQUIRED.copy()
    if project_id:
        required.update(ONLINE)
    steam = STEAM_INFO in files or bool(STEAM_FILES.intersection(files))
    if steam:
        required.update(STEAM_FILES)
        required.add(f"{MANAGED}/Assembly-CSharp.dll")
        if STEAM_INFO in files:
            required.add(STEAM_INFO)
    missing = required.difference(files)
    if missing:
        raise ValueError("필수 파일이 없습니다. " + ", ".join(sorted(missing)))
    for name, path in files.items():
        if name not in required and name not in (NOTICE, OLD_NOTICE):
            lower = path.name.casefold()
            if ("steam" in lower or not PAYLOAD.fullmatch(name)
                    or lower.startswith(("nunit.", "unityeditor."))
                    or lower.endswith((".editor.dll", ".testrunner.dll", ".playtests.dll", ".editortests.dll"))):
                raise ValueError(f"배포 목록에 없는 파일입니다. {name}")
        if name in required and not path.stat().st_size:
            raise ValueError(f"필수 파일이 비었습니다. {name}")
    if DEVELOPMENT_FLAGS.search(files[f"{DATA}/boot.config"].read_bytes()):
        raise ValueError("플레이어에 디버거나 프로파일러 시작 옵션이 있습니다.")
    for name in (EXE, "UnityPlayer.dll", MONO):
        verify.check_binary(files[name])
    if steam:
        verify.check_binary(files[STEAM_DLL])
        if STEAM_INFO in files:
            if b"Steamworks.NET Version: 2025.165.0" not in normalized(files[STEAM_INFO]).splitlines():
                raise ValueError("Steamworks.NET 버전과 배포 검사를 함께 갱신하세요.")
        if not app_id or normalized(files[STEAM_ID]) != steam_id(app_id).encode("ascii"):
            raise ValueError("플레이어의 WpttSteamAppId.txt와 --app-id가 일치해야 합니다.")
        if hashlib.sha256(normalized(files[STEAM_LICENSE])).hexdigest() != STEAM_NOTICE_HASH:
            raise ValueError("Steamworks.NET 2025.165.0의 원본 MIT 고지를 확인하세요.")
    if project_id:
        cloud.verify_player(source, project_id)
    # 이미 배포한 플레이어의 고지는 제거하거나 다른 글꼴의 고지로 덮지 않는다.
    if OLD_NOTICE in files and legacy_notice(files[OLD_NOTICE]) != legacy_notice(OLD_LICENSE):
        raise ValueError("기존 Noto Sans KR 사용 고지가 원본과 다릅니다.")
    if NOTICE not in files and raw:
        # Unity에서 직접 만든 원본에는 CI가 넣는 글꼴 고지가 없을 수 있다.
        files[NOTICE] = FONT_LICENSE
    if NOTICE not in files or normalized(files[NOTICE]) != normalized(FONT_LICENSE):
        raise ValueError("Pretendard 사용 고지가 없거나 프로젝트 원본과 다릅니다.")
    return files


def manifest(files):
    lines = []
    for name, path in sorted(files.items()):
        digest = hashlib.sha256()
        with path.open("rb") as stream:
            for chunk in iter(lambda: stream.read(1024 * 1024), b""):
                digest.update(chunk)
        lines.append(f"{digest.hexdigest()}  content/{name}\n")
    return "".join(lines).encode("utf-8")


def verify_stage(root, script, app_id, project_id):
    # VDF의 경로를 해석하지 않는다. 고정된 미리보기 전용 설정과 일치할 때만 통과한다.
    for name in (VDF, CHECKSUMS):
        path = root / name
        directory(path.parent)
        if not stat.S_ISREG(checked_stat(path).st_mode):
            raise ValueError("미리보기 폴더의 설정 파일을 확인하세요.")
    directory(root / "output")
    if (root / VDF).read_bytes() != script:
        raise ValueError("Steam ID 또는 미리보기 설정이 달라졌습니다.")
    files = player_files(directory(root / "content"), app_id, project_id, raw=False)
    if (root / CHECKSUMS).read_bytes() != manifest(files):
        raise ValueError("스테이징 이후 파일이 추가, 변경 또는 삭제됐습니다.")
    return files


def stage(source, destination, script, app_id, project_id):
    destination = destination.absolute()
    parent = directory(destination.parent)
    if destination.is_relative_to(source) or destination.exists() or destination.is_symlink():
        raise ValueError("플레이어 폴더 밖에 존재하지 않는 새 출력 경로를 지정하세요.")
    files = player_files(source, app_id, project_id)
    checksums = manifest(files)
    with tempfile.TemporaryDirectory(dir=parent) as temp:
        pending = Path(temp) / "SteamPreview"
        for name, path in files.items():
            target = pending / "content" / name
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(path, target)
        (pending / "output").mkdir()
        (pending / VDF).parent.mkdir()
        (pending / VDF).write_bytes(script)
        (pending / CHECKSUMS).write_bytes(checksums)
        verify_stage(pending, script, app_id, project_id)
        pending.rename(destination)
    return files


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    for name, description in (("check", "플레이어 폴더 읽기 검사"), ("stage", "새 미리보기 폴더 생성"),
                              ("verify", "기존 미리보기 폴더 대조")):
        sub = commands.add_parser(name, help=description)
        sub.add_argument("source", type=Path, help="미리보기 폴더" if name == "verify" else "플레이어 폴더")
        if name == "stage":
            sub.add_argument("destination", type=Path, help="새로 만들 미리보기 폴더")
        sub.add_argument("--app-id", required=name != "check", help="Steamworks 앱 ID")
        if name != "check":
            sub.add_argument("--depot-id", required=True, help="Windows 전용 디포 ID")
        mode = sub.add_mutually_exclusive_group(required=True)
        mode.add_argument("--project-id", help="Unity Cloud의 공개 Project ID")
        if name == "check":
            mode.add_argument("--local", action="store_true", help="Windows 파일 구조만 확인")
    args = parser.parse_args(argv)
    try:
        source = directory(args.source)
        app_id = steam_id(args.app_id) if args.app_id is not None else None
        project_id = cloud.project_id(args.project_id or "")
        if not project_id and not getattr(args, "local", False):
            raise ValueError("인터넷 플레이어에는 Unity Cloud Project ID가 필요합니다.")
        if args.command == "check":
            files = player_files(source, app_id, project_id)
            if files[NOTICE] == FONT_LICENSE:
                print("원본에 Pretendard 고지가 없어 스테이징 때 프로젝트에서 추가합니다.")
        else:
            script = build_script(app_id, args.depot_id)
            if args.command == "stage":
                files = stage(source, args.destination, script, app_id, project_id)
            else:
                files = verify_stage(source, script, app_id, project_id)
        mode = "UGS ID 확인" if project_id else "로컬 구조 확인"
        integration = "Steamworks.NET 파일 포함" if STEAM_ID in files else "Steamworks.NET 파일 없음"
        print(f"검사 통과 · {mode} · {integration} · 대상 {len(files)}개 · Steam 접속과 업로드 없음")
    except (ValueError, OSError) as error:
        parser.exit(1, f"검사 실패  {error}\n")


if __name__ == "__main__":
    main()
