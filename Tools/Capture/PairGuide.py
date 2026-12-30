"""같은 Unity 촬영본과 기획서로 인터넷 연결 없이 열 수 있는 장면 목록을 만든다."""
import argparse
import base64
import json
from pathlib import Path
import subprocess
import sys
import tempfile

sys.dont_write_bytecode = True
from PairReel import ROOT, SHOTS


def encoded(path, mime):
    return f"data:{mime};base64," + base64.b64encode(path.read_bytes()).decode("ascii")


def rules():
    text = (ROOT / "GAME_DESIGN.md").read_text(encoding="utf-8")
    table = text.split("| 코스 | 구조 | 방해 |", 1)[1].split("\n\n", 1)[0]
    result = {}
    for row in table.strip().splitlines()[1:]:
        course, rescue, shove = (s.strip() for s in row.strip("|").split("|"))
        result[course] = [rescue, shove]
    return result


def extract(video, index, output):
    # 촬영 워크플로에서 2초마다 키 프레임을 저장한다. 다시 인코딩하지 않는다.
    subprocess.run([
        "ffmpeg", "-v", "error", "-y", "-ss", str(index * 2), "-i", str(video),
        "-map", "0:v:0", "-an", "-c:v", "copy", "-frames:v", "60", "-movflags", "+faststart", str(output)
    ], check=True)
    probe = subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries",
        "stream=width,height,start_time,duration,nb_frames", "-of", "csv=p=0", str(output)
    ], text=True).strip()
    if probe != "960,540,0.000000,2.000000,60":
        raise ValueError(f"{index + 1}번째 영상의 2초 구간을 확인하세요. {probe}")


def make(folder, output):
    if output.suffix.lower() != ".html":
        raise ValueError("저장할 HTML 파일 이름을 지정하세요.")
    template = Path(__file__).with_suffix(".html.in").read_text(encoding="utf-8")
    effects = rules()
    font = ROOT / "Assets/_Project/Art/Fonts"
    with tempfile.TemporaryDirectory() as temp:
        clip = Path(temp) / "clip.mp4"
        items = []
        for index, (course, title, *_) in enumerate(SHOTS):
            photo, = (folder / "raw").glob(f"{29 + index}_*.jpg")
            stem = photo.stem.split("_", 1)[1]
            if not stem.endswith(("Shove", "Rescue")):
                raise ValueError(f"사진 이름을 확인하세요. {photo.name}")
            extract(folder / "TrapPairs033.mp4", index, clip)
            items.append(dict(id=stem, map=course, title=title, effects=effects[course],
                              shove=stem.endswith("Shove"), photo=encoded(photo, "image/jpeg"),
                              video=encoded(clip, "video/mp4")))

        # 예약된 서체 이름을 유지하기 위해 배포 원본과 OFL 고지를 그대로 넣는다.
        html = template.replace("__FONT__", encoded(font / "Pretendard-Bold.ttf", "font/ttf"))
        html = html.replace("__OFL__", (font / "OFL.txt").read_text(encoding="utf-8"))
        payload = json.dumps(items, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
        output.write_text(html.replace("__DATA__", payload), encoding="utf-8")
        print(f"{len(items)}개 장면 저장 완료   {output}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="raw 폴더와 TrapPairs033.mp4가 있는 촬영 폴더")
    parser.add_argument("output", type=Path, help="저장할 HTML 경로")
    args = parser.parse_args()
    make(args.folder, args.output)
