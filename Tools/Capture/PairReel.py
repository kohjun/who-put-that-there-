"""실제 Unity 2인 영상을 그대로 두고 조작법과 프로젝트 효과음을 넣은 한국어 사본을 만든다."""
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
SOUNDS = ROOT / "Assets/_Project/Audio/Resources"
FONT = "Assets/_Project/Art/Fonts/NotoSansKR_Bold.ttf"
# CaptureTrapPairs의 컷 순서. 각 컷은 60프레임이며 주자가 처음 잡힌 시점은 컷마다 다르다.
SHOTS = (
    ("비눗방울 만", "방울 감옥", "방울을 터뜨려 내 쪽으로 당기기", "Portal", 4),
    ("비눗방울 만", "방울 감옥", "방울째 섬 밖으로 밀어내기", "Portal", 8),
    ("사탕 조립소", "엿가락", "엿가락을 새총처럼 튕기기", "StickyFloor", 14),
    ("태엽 시계탑", "시계 감옥", "멈춘 시간 풀어 주기", "Transit/GearLatch", 14),
    ("한밤의 작업장", "네온 전격", "옆으로 튕겨 감전시키기", "ElectricFloor", 14),
    ("구름 특급", "역풍 엔진", "역풍을 순풍으로 바꾸기", "Fan", 14),
    ("고철 산맥", "자석 코일", "극성을 바꿔 밀어내기", "BlackHole", 14),
    ("천공 도약탑", "하강 기류", "상승 기류로 들어 올리기", "Whoosh", 16),
    ("용광로 급강하", "용암 간헐천", "한 번 더 높이 솟구치게 하기", "Transit/SteamBrake", 14),
    ("사탕 교차전", "팝콘 폭죽", "연속 튕기기를 멈추고 착지시키기", "Spring", 14),
    ("태엽 대회전", "소용돌이", "회전 방향으로 멀리 던지기", "Turntable", 14),
    ("하늘 환승역", "선로 전환기", "선로 전환 방향 되돌리기", "Transit/RailJoint", 14),
    ("와르르 빌딩숲", "철거 추", "두 번째 타격으로 날리기", "Transit/FacadeBreak", 14),
)


def edit(source, output):
    source, output = source.resolve(), output.resolve()
    if source == output:
        raise ValueError("원본을 덮어쓸 수 없습니다.")
    frames = len(SHOTS) * 60
    probe = subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries",
        "stream=width,height,r_frame_rate,nb_frames", "-of", "csv=p=0", str(source)
    ], text=True).strip()
    if probe != f"960,540,30/1,{frames}":
        raise ValueError(f"2인 원본의 크기와 프레임 수를 확인하세요. {probe}")

    inputs = ["-i", str(source)]
    clips, filters, overlays = [], [], []

    def sound(name, frame, volume):
        file = SOUNDS / (name if "/" in name else "SFX/" + name)
        inputs.extend(["-i", str(file.with_suffix(".wav"))])
        i = len(clips) + 1
        clips.append(f"[a{i}]")
        filters.append(f"[{i}:a]aresample=48000,volume={volume},adelay={round(frame * 1000 / 30)}:all=1[a{i}]")

    for i, (course, trap, action, effect, catch) in enumerate(SHOTS):
        start = i * 60
        shove = i == 1 or i >= 2 and i % 2 == 0
        accent = "ff8763" if shove else "68f7d0"
        key = "F   방해" if shove else "E   구조"
        window = f":enable='between(n,{start},{start+59})'"
        pressed = f":enable='between(n,{start+18},{start+59})'"

        def box(x, y, w, h, color, when=window):
            overlays.append(f"drawbox=x={x}:y={y}:w={w}:h={h}:color=0x{color}:t=fill" + when)

        def text(x, y, size, body, color="ffffff", when=window):
            overlays.append(f"drawtext=fontfile={FONT}:text='{body}':fontsize={size}:fontcolor=0x{color}:x={x}:y={y}" + when)

        box(22, 20, 189, 72, "0e1931@0.88")
        text(42, 30, 16, course, "dce9fa")
        text(41, 52, 25, trap)
        box(22, 464, 449, 48, "0e1931@0.9")
        text(42, 477, 19, key, "dce9fa")
        text(42, 477, 19, key, accent, pressed)
        text(142, 477, 19, action)
        box(0, 535, 960, 5, "0e1931@0.8")
        box(0, 535, round(960 * (i + 1) / len(SHOTS)), 5, accent)
        sound(effect, start + catch, .72)
        sound("Punch" if shove else "SpeedPad", start + 18, .94)
        if i <= 1:
            sound("Remove", start + (18 if i == 0 else 42), .64)
    filters.append("[0:v]" + ",".join(overlays) + "[video]")
    filters.append("".join(clips) + f"amix=inputs={len(clips)}:normalize=0,"
                   f"alimiter=limit=0.92,apad,atrim=duration={frames/30}[audio]")
    with tempfile.TemporaryDirectory() as folder:
        script = Path(folder) / "filters.txt"
        script.write_text(";\n".join(filters), encoding="utf-8")
        subprocess.run([
            "ffmpeg", "-v", "error", "-y", "-filter_complex_threads", "3", *inputs,
            "-filter_complex_script", str(script), "-map", "[video]", "-map", "[audio]",
            "-c:v", "libx264", "-threads", "4", "-preset", "fast", "-crf", "16", "-g", "60",
            "-sc_threshold", "0", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k",
            "-movflags", "+faststart", str(output)
        ], cwd=ROOT, check=True)


if __name__ == "__main__":
    edit(Path(sys.argv[1]), Path(sys.argv[2]))
