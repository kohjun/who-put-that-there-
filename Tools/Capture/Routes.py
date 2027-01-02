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


def sequence(source, prefix, count, fps):
    directory = source / 'film'
    frames = sorted(p.name for p in directory.glob(prefix + '*.png'))
    if frames != [f'{prefix}{i:03}.png' for i in range(count)]:
        raise ValueError(f'{directory}의 {prefix} 시퀀스를 확인하세요.')
    return ['-framerate', fps, '-i', directory / (prefix + '%03d.png')]


def sequences(source, counts):
    inputs = []
    for i, count in enumerate(counts, 1):
        inputs.extend(sequence(source, f'Run{i}_', count, 15))
    return inputs


def runs(source, target, counts):
    encode(target, *sequences(source, counts), '-filter_complex', '[0:v][1:v][2:v]concat=n=3:v=1:a=0', '-an')


def compare(before, after, target, counts, release='038'):
    # 같은 코스의 첫 입력을 맞춘다. 주행 속도를 유지하고 짧은 쪽은 마지막 프레임을 유지한다.
    previous = {'038': '037', '040': '039', '042': '041', '043': '042', '044': '043', '045': '044', '046': '045'}[release]
    inputs = sequences(before, counts[previous]) + sequences(after, counts[release])
    labels = [('나선 경사로', '반지름 5m   상승 6m', '반지름 7m   상승 8m'),
              ('원형 섬', '지름 8m', '가로 12m와 10m 교차 배치'),
              ('곡선 도로', '굽이 6   평지', '굽이 −7   상승 3m')]
    if release in ('040', '042', '043', '044', '045', '046'):
        labels = [(name, '0.' + previous[1:], '0.' + release[1:])
                  for name in ('태엽 시계탑', '비눗방울 만', '한밤의 작업장')]
    filters = []
    font = 'Assets/_Project/Art/Fonts/Pretendard-Bold.ttf'
    for i, (name, old, new) in enumerate(labels):
        for channel, title, value in [(i, '변경 전', old), (i + 3, '변경 후', new)]:
            filters.append(
                f'[{channel}:v]scale=960:540:flags=lanczos,pad=960:604:0:64:color=0xDBF5FF,'
                f"drawtext=fontfile={font}:fontsize=26:fontcolor=0x11294E:x=(w-tw)/2:y=(64-th)/2:"
                f"text='{title}    {name}    {value}'[side{channel}]")
        filters.append(f'[side{i}][side{i+3}]hstack=inputs=2:shortest=0[pair{i}]')
    filters.append('[pair0][pair1][pair2]concat=n=3:v=1:a=0')
    encode(target, *inputs, '-filter_complex', ';'.join(filters), '-an')


def upper_routes(source, target):
    parts = []
    for i in range(3):
        parts.extend(sequence(source, f'Ride{i}_', 48, 15))
    encode(target, *parts, '-filter_complex', '[0:v][1:v][2:v]concat=n=3:v=1:a=0', '-an')


# 0.48 이후 같은 물리 입력으로 만든 구간만 쓴다. 그림은 덧그리지 않는다.
REVIEW = (
    ('Reef_', 60, 15, '비눗방울 만 산호길'),
    ('Bell_', 48, 15, '복어 발판에서 도약'),
    ('Pack_', 24, 15, '단체 출발'),
    ('Bounce_', 60, 30, '가속 발판과 범퍼'),
    ('Brace_', 60, 30, '충격과 회복'),
    ('Boot_', 60, 15, '나선 주행'),
    ('Comet_', 48, 15, '한밤의 작업장'),
    ('Finish_', 54, 15, '결승과 관전'),
    ('Act_', 126, 15, '태엽 로봇 인사와 환호'),
)


# 0.57은 동일하게 초당 15장인 입력만 사용한다. 촬영본의 프레임을 보간하거나 늘리지 않는다.
SURFACES = (
    ('Pack_', 24, 15, 'Sky Factory 단체 출발'),
    ('Hall0_', 36, 15, '사탕 조립소'),
    ('Run1_', 132, 15, '태엽 시계탑 나선'),
    ('Run2_', 50, 15, '비눗방울 만 원형 섬'),
    ('Reef_', 60, 15, '비눗방울 만 산호길'),
    ('Bell_', 48, 15, '복어 발판에서 도약'),
    ('Run3_', 90, 15, '한밤의 작업장 곡선'),
    ('Dial_', 60, 15, '태엽 대회전'),
    ('Hall2_', 36, 15, '구름 특급 우편물 분류역'),
    ('Chase_', 45, 15, '와르르 빌딩숲'),
)


# 0.58 비교 순서. 촬영본을 다시 자르지 않고 손짓·점프도 원래 속도로 보여준다.
MOTION = (
    ('Pack_', 24, 15, 'Sky Factory 단체 출발'),
    ('Boot_', 60, 15, '태엽 시계탑 달리기'),
    ('Run1_', 132, 15, '나선 경사로'),
    ('Run2_', 50, 15, '비눗방울 만 원형 섬'),
    ('Reef_', 60, 15, '산호길'),
    ('Bell_', 48, 15, '복어 발판과 공중 도약'),
    ('Run3_', 90, 15, '한밤의 작업장 곡선'),
    ('Chase_', 45, 15, '와르르 빌딩숲 추적 시점'),
    ('Act_', 126, 15, '태엽 로봇의 인사와 환호'),
)


# 0.59는 손동작을 맨 앞에 놓고 뒤에서 보는 관절 움직임과 충격 직후를 이어 본다.
# 30 Hz 충격 구간을 보존하기 위해 15 Hz 구간만 각 프레임을 두 번 표시한다.
PERFORMANCE = (
    MOTION[-1], MOTION[0], MOTION[1],
    ('Bounce_', 60, 30, '범퍼 연쇄 타격'),
    ('Brace_', 60, 30, '손 짚기와 회복'),
    *MOTION[2:-1],
)


# gallery의 Works00~12와 Parade00~12는 기존 원경 자료다. 각 묶음의 13번부터
# 같은 이름 순서로 공식 7개와 도전·동적 6개 코스의 새 문 안쪽을 따로 저장한다.
PASSAGES = tuple(
    (f'Works{i+13}_' if i < 7 else f'Parade{i+6}_', 60, 30, label)
    for i, label in enumerate((
        'Sky Factory', '사탕 조립소', '태엽 시계탑', '비눗방울 만', '한밤의 작업장', '구름 특급', '고철 산맥',
        '천공 도약탑', '용광로 급강하', '사탕 교차전', '태엽 대회전', '하늘 환승역', '와르르 빌딩숲',
    ))
)


def interiors(source, target):
    # 입구 사진 1.5초를 보여 준 다음 실제 주행 2초를 붙인다. 정지 화면과 주행을 구분한다.
    inputs, filters = [], []
    font = Path(__file__).resolve().parents[2] / 'Assets/_Project/Art/Fonts/Pretendard-Bold.ttf'
    for i, (key, count, rate, label) in enumerate(PASSAGES):
        image = source / f'{52+i:02}_Drive.png'
        if not image.is_file():
            raise ValueError(f'{image} 입구 사진이 없습니다.')
        inputs.extend(['-framerate', rate, '-i', image])
        inputs.extend(sequence(source, key, count, rate))
        for part, caption in enumerate(('입구 사진', '주행')):
            n = i * 2 + part
            still = 'scale=1280:720:flags=lanczos,tpad=stop_mode=clone:stop=44,' if part == 0 else ''
            filters.append(f'[{n}:v]{still}setsar=1,format=yuv420p,pad=1280:780:0:60:color=0x102746,'
                           f"drawtext=fontfile='{font}':fontsize=28:fontcolor=white:x=(w-tw)/2:"
                           f"y=(60-th)/2:text='{label}    {caption}'[cut{n}]")
    cuts = ''.join(f'[cut{i}]' for i in range(len(filters)))
    filters.append(cuts + f'concat=n={len(filters)}:v=1:a=0,fps=30')
    encode(target, *inputs, '-filter_complex', ';'.join(filters), '-an')


def review(source, target, release='056'):
    inputs, filters = [], []
    clips = {'057': SURFACES, '058': MOTION, '059': PERFORMANCE, '060': PERFORMANCE}.get(release, REVIEW)
    rate = 15 if release in ('057', '058') else 30
    for i, (key, count, fps, _) in enumerate(clips):
        inputs.extend(sequence(source, key, count, fps))
        filters.append(f'[{i}:v]fps={rate}[cut{i}]')
    cuts = ''.join(f'[cut{i}]' for i in range(len(clips)))
    filters.append(cuts + f'concat=n={len(clips)}:v=1:a=0')
    encode(target, *inputs, '-filter_complex', ';'.join(filters), '-an')


def action_compare(before, after, output, release="041"):
    # 두 릴의 동일 틱을 먼저 묶어 재생 속도를 바꿔도 양쪽이 어긋나지 않게 한다.
    clips = [('Bounce_', 60, 30, '가속 발판과 범퍼'), ('Chase_', 45, 15, '질주와 점프')]
    clips += [(f'Machine{i}_', 30, 10, name)
              for i, name in enumerate(('태엽 대회전', '하늘 환승역', '와르르 빌딩숲'))]
    versions = ('0.40', '0.41')
    if release in ('042', '043', '044', '045', '046'):
        clips = [('Act_', 126, 15, '손짓과 환호'), ('Start_', 45, 15, '출발'),
                 ('Bounce_', 60, 30, '범퍼 반동'), ('Finish_', 54, 15, '결승과 관전')]
        versions = (f'0.{int(release) - 1}', f'0.{int(release)}')
    if release == '044':
        clips = [('Bell_', 48, 15, '비눗방울 만 공중 도약'), ('Bounce_', 60, 30, '범퍼 반동'),
                 ('Chase_', 45, 15, '질주와 착지'), ('Dial_', 60, 15, '태엽 대회전')]
    if release == '045':
        clips = [('Bounce_', 60, 15, '범퍼 반동  0.5배속'), ('Chase_', 45, 15, '질주와 착지'),
                 ('Works03_', 24, 15, '비눗방울 만 공방'), ('Works11_', 24, 15, '하늘 환승역 공방')]
    if release == '046':
        clips = [('Pack_', 24, 15, '단체 출발'), ('Brace_', 60, 15, '자세 회복  0.5배속'),
                 ('Boot_', 60, 15, '나선 주행'), ('Chase_', 45, 15, '질주와 착지')]
    if release in ('055', '056'):
        clips = REVIEW
        versions = ('0.48', '0.55') if release == '055' else ('0.55', '0.56')
    if release == '057':
        clips = SURFACES
        versions = ('0.56', '0.57')
    if release == '058':
        clips = MOTION
        versions = ('0.57', '0.58')
    if release in ('059', '060'):
        clips = PERFORMANCE
        versions = (f'0.{int(release)-1}', f'0.{int(release)}')
    rate = 15 if release in ('057', '058') else 30
    inputs, filters = [], []
    font = Path(__file__).resolve().parents[2] / 'Assets/_Project/Art/Fonts/Pretendard-Bold.ttf'
    for i, (key, count, fps, name) in enumerate(clips):
        for index, source, label in ((2 * i, before, versions[0]), (2 * i + 1, after, versions[1])):
            inputs.extend(sequence(source, key, count, fps))
            filters.append(
                f'[{index}:v]scale=960:540:flags=lanczos,pad=960:604:0:64:color=0xDBF5FF,'
                f"drawtext=fontfile='{font}':fontsize=28:fontcolor=0x11294E:x=(w-tw)/2:y=(64-th)/2:"
                f"text='{label}    {name}'[side{index}]")
        filters.append(f'[side{2*i}][side{2*i+1}]hstack=inputs=2,fps={rate}[pair{i}]')
    if release in ('042', '043', '044', '045', '046', '055', '056', '057', '058', '059', '060'):
        pairs = ''.join(f'[pair{i}]' for i in range(len(clips)))
        filters.append(pairs + f'concat=n={len(clips)}:v=1:a=0,fps={rate}')
    else:
        filters.extend(('[pair0]split[hit][detail]', '[detail]setpts=3*PTS,fps=30[slow]',
                        '[hit][slow][pair1][pair2][pair3][pair4]concat=n=6:v=1:a=0,fps=30'))
    encode(output, *inputs, '-filter_complex', ';'.join(filters), '-an')


def parade(source, target):
    inputs = []
    for i in (2, 3, 10, 12):
        inputs.extend(sequence(source, f'Parade{i:02}_', 24, 15))
    encode(target, *inputs, '-filter_complex', '[0:v][1:v][2:v][3:v]concat=n=4:v=1:a=0', '-an')


def overview(before, after, output, release="044"):
    # 원본 HUD가 보이도록 720p 화면 위에만 자막을 덧붙인다. 범퍼는 양쪽 모두 절반 속도다.
    clips = [
        (before, 'Bell', 48, '비눗방울 만', '한 번 점프'),
        (after, 'Bell', 48, '비눗방울 만', '공중에서 Space 한 번 더'),
        (before, 'Bounce', 60, '범퍼 충돌', '0.5배속'),
        (after, 'Bounce', 60, '범퍼 충돌', '0.5배속'),
        (after, 'Clock', 48, '태엽 시계탑', '점프 정점에서 잠시 체공'),
        (after, 'Comet', 48, '한밤의 작업장', 'Ctrl로 길게 다이빙'),
        (after, 'Depart', 48, '하늘 환승역', '열차 가속 발동'),
        (after, 'Works01', 24, '사탕 조립소', '아이스크림 가게'),
        (after, 'Works03', 24, '비눗방울 만', '산호와 불가사리'),
        (after, 'Works07', 24, '천공 도약탑', '행성 관측소'),
        (after, 'Works11', 24, '하늘 환승역', '케이블카'),
    ]
    if release == '045':
        clips = [
            (before, 'Bounce', 60, '범퍼 충돌', '0.5배속'),
            (after, 'Bounce', 60, '범퍼 충돌', '0.5배속'),
            (after, 'Brace', 60, '자세 회복', '근접 카메라    0.5배속'),
            (after, 'Boot', 60, '나선 주행', '근접 카메라'),
        ]
        for key, title in (('Works03', '비눗방울 만'), ('Works11', '하늘 환승역'),
                           ('Works01', '사탕 조립소'), ('Works07', '천공 도약탑')):
            clips.extend([(before, key, 24, title, '작업장 도감'), (after, key, 24, title, '작업장 도감')])
        clips.extend([(after, 'Chase', 45, '와르르 빌딩숲', '점프와 착지'),
                      (after, 'Pack', 24, '16인 방 출발', '로컬 TCP    자동 입력 15명')])
    if release == '046':
        clips = []
        for key, count, title, hint in (
                ('Pack', 24, '16인 방 출발', '로컬 TCP    자동 입력 15명'),
                ('Brace', 60, '범퍼 충돌과 회복', '근접 카메라    0.5배속'),
                ('Boot', 60, '나선 주행', '근접 카메라')):
            clips.extend((src, key, count, title, hint) for src in (before, after))
        clips.extend([(after, 'Hall0', 36, '사탕 조립소', '과자 가마'),
                      (after, 'Hall1', 36, '한밤의 작업장', '변전소'),
                      (after, 'Hall2', 36, '구름 특급', '우편물 분류역')])
    font = Path(__file__).resolve().parents[2] / 'Assets/_Project/Art/Fonts/Pretendard-Bold.ttf'
    inputs, filters = [], []
    for i, (source, key, count, title, hint) in enumerate(clips):
        inputs.extend(sequence(source, key + '_', count, 15))
        # 접촉과 착지 후 멈춰 있는 마지막 2초를 생략한다.
        trim = 'trim=end_frame=30,' if key == 'Bounce' else ''
        version = f'0.{int(release) - (1 if source == before else 0)}'
        header = 'DBF5FF' if source == before else 'FFCE40'
        filters.append(
            f'[{i}:v]{trim}pad=1280:800:0:80:color=0x{header},'
            f"drawtext=fontfile='{font}':fontsize=32:fontcolor=0x11294E:x=32:y=(80-th)/2:"
            f"text='{version}    {title}',"
            f"drawtext=fontfile='{font}':fontsize=25:fontcolor=0x11294E:x=w-tw-32:y=(80-th)/2:"
            f"text='{hint}'[v{i}]")
    channels = ''.join(f'[v{i}]' for i in range(len(clips)))
    filters.append(channels + f'concat=n={len(clips)}:v=1:a=0,fps=15')
    encode(output, *inputs, '-filter_complex', ';'.join(filters), '-an')


def halls(source, target):
    parts = []
    for i in range(3):
        parts.extend(sequence(source, f'Hall{i}_', 36, 15))
    encode(target, *parts, '-filter_complex', '[0:v][1:v][2:v]concat=n=3:v=1:a=0', '-an')


def close_ups(source, prefix):
    for key, frames, fps in (('Brace', 60, 30), ('Boot', 60, 15), ('Pack', 24, 15)):
        encode(prefix.with_name(prefix.name + '_' + key + '.mp4'),
               *sequence(source, key + '_', frames, fps), '-an')


def powers(source, prefix):
    # 작업장은 발동 장면과 분리한다. 네 곳 모두 게임 속 모형을 같은 속도로 보여 준다.
    for title, keys, frames in (('Powers', ('Clock', 'Bell', 'Comet', 'Depart'), 48),
                                ('Works', ('Works01', 'Works03', 'Works07', 'Works11'), 24)):
        inputs = []
        for key in keys:
            inputs.extend(sequence(source, key + '_', frames, 15))
        encode(prefix.with_name(prefix.name + '_' + title + '.mp4'), *inputs, '-filter_complex',
               '[0:v][1:v][2:v][3:v]concat=n=4:v=1:a=0', '-an')


def specials(source, prefix):
    # 고정 시각으로 읽는다. 물결과 태엽은 30틱 중 홀수 틱만 저장한 15fps 영상이다.
    sets = (("Set0", 48), ("Set1", 48), ("Set2", 48))
    bends = (("Reef", 60), ("Dial", 60))
    race = (("Start", 45), ("Bell", 48), *bends, ("Finish", 54), *sets)
    for title, clips in (("Wardrobe", sets), ("Bypass", bends), ("Highlights", race)):
        inputs = []
        for key, count in clips:
            inputs.extend(sequence(source, key + '_', count, 15))
        channels = ''.join(f'[{i}:v]' for i in range(len(clips)))
        encode(prefix.with_name(prefix.name + '_' + title + '.mp4'), *inputs, '-filter_complex',
               channels + f'concat=n={len(clips)}:v=1:a=0', '-an')
    encode(prefix.with_name(prefix.name + '_Cheer.mp4'), *sequence(source, 'Bell_', 48, 15), '-an')


def mouse_look(source, target):
    directory = source / 'film'
    if sorted(f.name for f in directory.glob('Look_*.png')) != [f'Look_{i:03}.png' for i in range(90)]:
        raise ValueError('시점 회전 원본 Look_000.png부터 Look_089.png까지 확인하세요.')
    encode(target, '-framerate', 15, '-i', directory / 'Look_%03d.png', '-an')


def bounce(source, target):
    directory = source / 'film'
    if sorted(f.name for f in directory.glob('Bounce_*.png')) != [f'Bounce_{i:03}.png' for i in range(60)]:
        raise ValueError('연쇄 타격 원본 Bounce_000.png부터 Bounce_059.png까지 확인하세요.')
    # 같은 프레임을 정상 속도와 1/3 속도로 한 번씩 재생한다.
    encode(target, '-framerate', 30, '-i', directory / 'Bounce_%03d.png',
           '-filter_complex', '[0:v]split[base][slow];[slow]setpts=3*PTS[detail];'
           '[base][detail]concat=n=2:v=1:a=0,fps=30', '-an')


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
    cli.add_argument('--release', choices=['036', '037', '038', '039', '040', '041', '042', '043', '044', '045', '046', '055', '056', '057', '058', '059', '060'], required=True)
    cli.add_argument('--previous', type=Path, help='직전 버전의 촬영 원본 폴더')
    args = cli.parse_args()
    if args.previous and args.release not in ('038', '040', '041', '042', '043', '044', '045', '046', '055', '056', '057', '058', '059', '060'):
        cli.error('--previous는 0.38, 0.40, 0.41, 0.42, 0.43, 0.44, 0.45, 0.46, 0.55, 0.56, 0.57, 0.58, 0.59, 0.60 비교에만 사용할 수 있습니다.')
    args.destination.mkdir(parents=True, exist_ok=True)
    prefix = args.destination / ('WPTT' + args.release)
    if args.release == '060':
        interiors(args.source, prefix.with_name(prefix.name + '_Interiors.mp4'))
    if args.release in ('055', '056', '057', '058', '059', '060'):
        review(args.source, prefix.with_name(prefix.name + '_Run.mp4'), args.release)
        if args.previous:
            action_compare(args.previous, args.source, prefix.with_name(prefix.name + '_Compare.mp4'), args.release)
        sys.exit(0)
    counts = {'036': (43, 50, 43), '037': (104, 50, 80), '038': (132, 50, 90), '039': (132, 50, 90)}
    counts['046'] = counts['045'] = counts['044'] = counts['043'] = counts['042'] = counts['041'] = counts['040'] = counts['039']
    if args.release == '046':
        halls(args.source, prefix.with_name(prefix.name + '_Halls.mp4'))
    if args.release in ('045', '046'):
        close_ups(args.source, prefix)
    if args.release in ('044', '045', '046'):
        powers(args.source, prefix)
        if args.previous:
            overview(args.previous, args.source, prefix.with_name(prefix.name + '_Overview.mp4'), args.release)
    if args.release in ('043', '044', '045', '046'):
        specials(args.source, prefix)
    if args.release in ('042', '043', '044', '045', '046'):
        parade(args.source, prefix.with_name(prefix.name + '_Parade.mp4'))
        for key, count in (('Act', 126), ('Start', 45), ('Finish', 54)):
            encode(prefix.with_name(prefix.name + '_' + key + '.mp4'),
                   *sequence(args.source, key + '_', count, 15), '-an')
    if args.release in ('041', '042', '043', '044', '045', '046'):
        upper_routes(args.source, prefix.with_name(prefix.name + '_Ride.mp4'))
        encode(prefix.with_name(prefix.name + '_Chase.mp4'), *sequence(args.source, 'Chase_', 45, 15), '-an')
    if args.release in ('040', '041', '042', '043', '044', '045', '046'):
        bounce(args.source, prefix.with_name(prefix.name + '_Bounce.mp4'))
    if args.release in ('039', '040', '041', '042', '043', '044', '045', '046'):
        mouse_look(args.source, prefix.with_name(prefix.name + '_Mouse.mp4'))
    runs(args.source, prefix.with_name(prefix.name + '_Run.mp4'), counts[args.release])
    awards(args.source, prefix.with_name(prefix.name + '_Awards.mp4'), args.release != '036')
    if args.previous and args.release in ('042', '043', '044', '045', '046'):
        compare(args.previous, args.source, prefix.with_name(prefix.name + '_Courses.mp4'), counts, args.release)
    if args.previous and args.release in ('041', '042', '043', '044', '045', '046'):
        action_compare(args.previous, args.source, prefix.with_name(prefix.name + '_Compare.mp4'), args.release)
    elif args.previous:
        compare(args.previous, args.source, prefix.with_name(prefix.name + '_Compare.mp4'), counts, args.release)
