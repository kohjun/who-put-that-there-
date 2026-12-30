"""Unity 촬영의 설치 승인·피격·완주 프레임에 게임 음원을 맞춘다. 원본은 무음으로 보존한다."""
from pathlib import Path
import subprocess
import sys

AUDIO = Path(__file__).resolve().parents[2] / "Assets/_Project/Audio/Resources"


def cues(table):
    times = {}
    for row in table.splitlines():
        path, shot, *data = row.split("\t")
        if not path.startswith("film/"):
            continue
        frame = int(path[5:])
        if shot == "Build" and data[-1] == "placed":
            times.setdefault("lock", frame)
        if shot == "Impact" and data[0] == "0":
            times.setdefault("hit", frame)
        if shot == "Leaders" and any(p.split(",")[-1] == "1" for p in data):
            times.setdefault("finish", frame)
    return times["lock"], times["hit"], times["finish"]


def mix(folder, lock, hit, finish):
    events = [(0, "Express", .68), (2, "Select", .52), (lock, "Lock2", .69),
              (46, "Whoosh", .45), (hit-5, "RotatingHammer", .48), (hit, "Impact", .77),
              (105, "Step2", .36), (109, "Step", .4), (113, "Step4", .36), (117, "Step", .37),
              (finish, "Finish", .66), (finish+8, "Score", .49), (156, "Whoosh", .39),
              (163, "Spring", .28), (203, "JumpPad", .32), (243, "SpeedPad", .3),
              (283, "Turntable", .25), (303, "Fall", .25), (323, "Start", .4),
              (344, "Rotate", .34), (355, "Jump", .55), (380, "Step", .57),
              (420, "Turntable", .4), (488, "Jump", .45), (522, "MovingPlatform", .42),
              (534, "Jump", .57), (558, "Step2", .57), (614, "Cannon", .20),
              (704, "Whoosh", .39), (740, "Jump", .53), (765, "Step", .5),
              (812, "BlinkPlatform", .42), (847, "FakeFloor", .72), (862, "Fall", .42)]
    args = ["ffmpeg", "-y", "-loglevel", "error", "-i", str(folder / "FactoryReel.mp4")]
    graph = []
    for i, (frame, track, gain) in enumerate(events, 1):
        file = ("Tours/" + track + ".ogg") if i == 1 else ("SFX/" + track + ".wav")
        args.extend(["-i", str(AUDIO / file)])
        graph.append(f"[{i}:a]aformat=sample_rates=48000:channel_layouts=stereo,"
                     f"volume={gain},adelay={round(frame*1000/24)}:all=1[a{i}]")
    graph.append("".join(f"[a{i}]" for i in range(1, len(events)+1))
                 + f"amix=inputs={len(events)}:normalize=0,atrim=end_sample=1766000,"
                   "afade=t=in:d=0.06,afade=t=out:st=36.03:d=0.76,"
                   "alimiter=limit=0.82:level=0:latency=1[out]")
    subprocess.run([*args, "-filter_complex", ";".join(graph), "-map", "0:v:0", "-map", "[out]",
                    "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart",
                    str(folder / "WhoPutThatThere030.mp4")], check=True)


if __name__ == "__main__":
    base = Path(sys.argv[1])
    markers = cues((base / "frames.txt").read_text(encoding="utf-8-sig"))
    print("설치, 피격, 첫 완주 프레임", *markers)
    mix(base, *markers)
