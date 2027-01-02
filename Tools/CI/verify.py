"""Unity Test Runner 결과와 Windows x64 플레이어를 배포 전에 확인한다."""

import argparse
from pathlib import Path
import re
import shutil
import tempfile
import xml.etree.ElementTree as ET


ASSEMBLIES = {
    "EditMode": "WhoPutThatThere.EditorTests",
    "PlayMode": "WhoPutThatThere.PlayTests",
}


def verify_tests(mode, path):
    if path.is_symlink() or not path.is_file():
        raise ValueError(f"{mode} 결과 XML 파일이 없습니다.")
    root = ET.parse(path).getroot()
    # Unity Test Framework 1.6.0의 ResultsWriter는 test-run에 전체 실행 수를 기록한다.
    cases = root.findall(".//test-case")
    count = str(len(cases))
    if (root.tag != "test-run" or root.get("result") != "Passed" or not cases
            or any(root.get(key) != count for key in ("total", "passed", "testcasecount"))
            or any(root.get(key) != "0" for key in ("failed", "skipped", "inconclusive"))
            or any(case.get("result") != "Passed" for case in cases)):
        raise ValueError(f"{mode} 결과가 비어 있거나 집계 오류, 실패 또는 미실행 항목이 있습니다.")

    # 두 모드의 네임스페이스가 같아 어셈블리까지 대조해야 XML 재사용을 감지할 수 있다.
    found = []
    for suite in root.findall(".//test-suite[@type='Assembly']"):
        name = suite.get("name", "").removesuffix(".dll")
        if name not in ASSEMBLIES.values():
            continue
        if name != ASSEMBLIES[mode] or suite.get("result") != "Passed":
            raise ValueError(f"{mode}와 일치하지 않거나 실패한 게임 테스트 어셈블리입니다.")
        found.extend(suite.findall(".//test-case"))
    if not found or not all(c.get("fullname", "").startswith("WhoPutThatThere.Tests.") for c in found):
        raise ValueError(f"{ASSEMBLIES[mode]}의 게임 테스트를 확인할 수 없습니다.")
    return len(found)


def play_samples(path):
    # 테스트 계정의 코드와 SDK 응답을 내보내지 않도록 고정된 지표 형식만 허용한다.
    pattern = re.compile(
        r"WPTT (?:JPG [0-9]{4} [|] draw [0-9]+ read [0-9]+ save [0-9]+ ms|"
        r"Grid [|] (?:SW|GPU) 16 (?:Full|Eco) [|] (?:720|1080)p 20 P50 [0-9.]+ms P95 [0-9.]+ms"
        r"(?: [|] driver (?:[0-9]+[.][0-9]{2}|NA) MiB textures (?:[0-9]+[.][0-9]{2}|NA) MiB)?|"
        r"Render [|] (?:SW|GPU) [0-2] (?:Full|Eco) [|] 720p 20 P50 [0-9.]+ms P95 [0-9.]+ms|"
        r"Relay 열차 [|] 3명 28m [|] 확인 [0-9]+/[0-9]+건 [|] 평균 [0-9]+/[0-9]+ms|"
        r"TCP [|] (?:구름 오르막|별빛 내리막|직선 조립장|태엽 나선탑) [1-3]라운드 [|] "
        r"30Hz 입력 주행 방장 [0-9.,]+초, 참가자 [0-9.,]+초, 복귀 [0-9]+회|"
        r"Relay [|] [1-3]라운드 [|] 입력 확인 평균 [0-9]+ms [|] 최대 수신 간격 [0-9]+ms|"
        r"Relay 주행 [|] [1-3]라운드 [|] 완주 [0-9.,]+초 [0-9.,]+초 [|] 복귀 [0-9]+회 [|] "
        r"확인 [0-9]+건 평균 [0-9]+ms [|] 최대 수신 간격 [0-9]+ms [|] 최대 보정 [0-9]+cm [|] 즉시 표시 [0-9]+cm"
        r"(?: [|] 보정 [0-9]+건 P50 [0-9]+[+]?cm P95 [0-9]+[+]?cm 중복 조정 [0-9]+회"
        r"(?: [|] 최대 시점 간격 [0-9]+틱 확인 증가 [0-9]+건 대기 [0-9]+건(?: 높이 [0-9]+cm)?"
        r"(?: [|] 화면 최대 시점 보정 [0-9]+cm 수직 이동 [0-9]+cm)?)?)?)"
    )
    for output in ET.parse(path).findall(".//test-case[@result='Passed']/output"):
        yield from pattern.findall(output.text or "")


def check_binary(path):
    # PE 서명의 바로 다음 필드가 Windows x64의 머신 코드 0x8664다.
    with path.open("rb") as stream:
        header = stream.read(64)
        stream.seek(int.from_bytes(header[60:64], "little"))
        if header[:2] != b"MZ" or stream.read(6) != b"PE\0\0\x64\x86":
            raise ValueError(f"Windows x64 실행 형식을 확인하세요. {path.name}")


def package(builds, output):
    sources = list(builds.glob("Windows64_*"))
    if builds.is_symlink() or len(sources) != 1 or not sources[0].is_dir() or sources[0].is_symlink():
        raise ValueError("빌드 폴더에 Windows64_* 디렉토리가 정확히 하나 필요합니다.")
    if output.exists() or output.is_symlink() or output.resolve().is_relative_to(builds.resolve()):
        raise ValueError("빌드 폴더 바깥의 새 출력 경로를 지정하세요.")
    source = sources[0]
    # 링크가 가리키는 작업 영역 밖 파일을 읽거나 배포에 포함하지 않는다.
    if any(item.is_symlink() for item in source.rglob("*")):
        raise ValueError("Windows 빌드에 심볼릭 링크가 있습니다.")
    check_binary(source / "WhoPutThatThere.exe")
    check_binary(source / "UnityPlayer.dll")
    data = source / "WhoPutThatThere_Data"
    for required in (data / "globalgamemanagers", data / "Managed/WhoPutThatThere.dll",
                     source / "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"):
        if not required.is_file() or not required.stat().st_size:
            raise ValueError(f"Mono 플레이어 필수 파일이 없거나 비었습니다. {required.relative_to(source)}")

    # 복사가 중단되더라도 부분 산출물이 아티팩트 경로에 남지 않게 한다.
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output.parent) as tmp:
        stage = Path(tmp) / "player"
        exclude = shutil.ignore_patterns("*_DoNotShip", "*_BackUpThisFolder_ButDontShipItWithYourGame")
        shutil.copytree(source, stage, ignore=exclude)
        stage.rename(output)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    tests = commands.add_parser("tests")
    tests.add_argument("mode", choices=ASSEMBLIES)
    tests.add_argument("xml", type=Path)
    commands.add_parser("samples").add_argument("xml", type=Path)
    build = commands.add_parser("package")
    build.add_argument("builds", type=Path)
    build.add_argument("output", type=Path)
    args = parser.parse_args()
    try:
        if args.command == "tests":
            count = verify_tests(args.mode, args.xml)
            print(f"{args.mode} 게임 테스트 {count}건 통과")
        elif args.command == "samples":
            for line in play_samples(args.xml):
                print(f"::notice::{line}")
        else:
            package(args.builds, args.output)
            print("Windows x64 Mono 플레이어 배포 파일을 준비했습니다.")
    except (OSError, ET.ParseError, ValueError) as error:
        parser.exit(1, f"검증 실패  {error}\n")


if __name__ == "__main__":
    main()
