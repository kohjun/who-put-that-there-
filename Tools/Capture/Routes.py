"""Unity PlayMode가 기록한 주행과 시상식 PNG를 순서대로 묶는다. 게임 빌드는 필요 없다."""
import argparse
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory


def encode(output, *inputs):
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-y', *map(str, inputs),
                    '-c:v', 'libx264', '-crf', '16', '-preset', 'fast', '-pix_fmt', 'yuv420p',
                    '-movflags', '+faststart', str(output)], check=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-xerror', '-i', str(output), '-f', 'null', '-'], check=True)


def runs(source, target, counts):
    inputs = []
    for i, count in enumerate(counts, 1):
        prefix = f'Run{i}_'
        directory = source / 'film'
        frames = sorted(p.name for p in directory.glob(prefix + '*.png'))
        if frames != [f'{prefix}{j:03}.png' for j in range(count)]:
            raise ValueError(f'{directory}의 {prefix} 시퀀스를 확인하세요.')
        inputs.extend(['-framerate', 15, '-i', directory / (prefix + '%03d.png')])
    encode(target, *inputs, '-filter_complex', '[0:v][1:v][2:v]concat=n=3:v=1:a=0', '-an')


def awards(source, target, sound=True):
    frames = sorted((source / 'film').glob('Frame*.png'))
    times = [int(f.stem.split('_')[1]) for f in frames]
    if not (96 <= len(times) <= 105 and times[0] < 750 and times[-1] > 6800
            and all(f.stem.startswith(f'Frame{i:03}_') for i, f in enumerate(frames))
            and all(55 <= b - a <= 80 for a, b in zip(times, times[1:]))):
        raise ValueError('시상식 프레임 번호와 실제 시각을 확인하세요.')
    with TemporaryDirectory() as tmp:
        audio = ['-an']
        if sound:
            # 게임 소리를 녹음할 수 없는 CI에서는 같은 효과음을 첫 프레임의 게임 시각에 맞춘다.
            wav = Path(tmp) / 'ceremony.wav'
            maker = Path(__file__).resolve().parents[1] / 'Audio' / 'Ceremony.py'
            subprocess.run([sys.executable, '-B', str(maker), '--check', '--preview', str(wav)], check=True)
            audio = ['-ss', times[0] / 1000, '-i', wav, '-af', 'apad', '-shortest', '-c:a', 'aac', '-b:a', '160k']
        encode(target, '-framerate', 15, '-pattern_type', 'glob', '-i', source / 'film/Frame*.png',
               '-loop', 1, '-framerate', 15, '-t', 1.8, '-i', source / '06_Result.png', *audio,
               '-filter_complex', '[0:v][1:v]concat=n=2:v=1:a=0')


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('source', type=Path, help='촬영 원본과 film 폴더가 있는 경로')
    cli.add_argument('destination', type=Path)
    cli.add_argument('--release', choices=['036', '037'], required=True)
    args = cli.parse_args()
    args.destination.mkdir(parents=True, exist_ok=True)
    prefix = args.destination / ('WPTT' + args.release)
    old = args.release == '036'
    runs(args.source, prefix.with_name(prefix.name + '_Run.mp4'), (43, 50, 43) if old else (104, 50, 80))
    awards(args.source, prefix.with_name(prefix.name + '_Awards.mp4'), not old)
