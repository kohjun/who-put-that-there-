"""실패 시 Unity 컴파일·에셋·테스트 오류만 Actions 요약에 남긴다. 원본 로그는 올리지 않는다."""

from pathlib import Path
import re
import xml.etree.ElementTree as ET


def messages(folder):
    for path in sorted((folder / "Unity").glob("*-results.xml")):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            yield f"{path.name} XML 형식 오류"
            continue
        for case in root.findall(".//test-case"):
            if case.get("result") != "Passed":
                failure = case.findtext("failure/message") or case.get("result", "")
                yield f"{case.get('fullname')} {failure.strip()[:350]}"
    for path in sorted(folder.glob("**/*.log")):
        with path.open(errors="replace") as stream:
            for line in stream:
                line = line.strip()
                if line.startswith("Rebuilding Library because"):
                    continue
                if re.search(r"error (CS|BC|IL)\d+|^([\w.]+Exception|Exception|Unhandled exception|Shader error|BuildFailedException|Error building Player|error [^:]+:)|^.*[.]asmdef.*(missing|error)|^.*(compilation failed|scripts have compiler errors|could not be found|failed to resolve packages)|^\s*com\.unity\.[\w.]+:|^(?:at )?WhoPutThatThere\.[\w.]+[.:][\w.]+\(", line, re.I):
                    yield line


def annotations(folder):
    seen = set()
    for message in messages(folder):
        if re.search(r"email|password|credential|keychain|token|license|serial|https?://|@[^0-9]|<DeveloperData|secret", message, re.I):
            continue
        text = " ".join(message.split())[:400]
        if text in seen:
            continue
        seen.add(text)
        print("::error title=Unity::" + text.replace("%", "%25"))
        if len(seen) == 12:
            break
    if not seen:
        print("::warning::Unity 오류 요약이 없습니다. 실패 단계의 원본 로그를 확인하세요.")


if __name__ == "__main__":
    annotations(Path("TestResults"))
