"""Unity 두 버전의 같은 시점 사진을 비교하는 오프라인 페이지와 원본 묶음."""
import argparse
import base64
from html import escape
import json
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[2]
FONTS = ROOT / 'Assets/_Project/Art/Fonts'
TRACKS = (
    '사탕 조립소', '태엽 시계탑', '비눗방울 만', '한밤의 작업장', '구름 특급', '고철 산맥',
    '천공 도약탑', '용광로 급강하', '사탕 교차전', '태엽 대회전', '하늘 환승역', '와르르 빌딩숲',
)


VERSIONS = ('034', '035', '036', '037', '038', '039', '040', '041', '042', '043', '044', '045', '046', '047', '048', '055', '056', '057', '058', '059', '060')


def shots(release="035"):
    # 0.39부터는 앞선 버전과 같은 48개 장면을 모두 비교할 수 있다.
    version = int(release)
    yield '레이스 HUD', 'Sky Factory', '05_Race', True
    for index, track in enumerate(TRACKS):
        yield '출발 시점', track, f'{20 + index}_Drive', True
        yield '지형 보기', track, f'{40 + index}_Course', True
    for key, label in (
        ('01_Menu', '메인 메뉴'), ('02_Lobby', '대기실'), ('03_Shop', '장치 상점'),
        ('04_Editor', '맵 에디터'), ('06_Result', '최종 결과'), ('07_Settings', '설정'),
        ('08_LobbyFull', '16인 대기실'), ('09_ResultFull', '16인 결과'), ('10_Confirm', '종료 확인'),
    ):
        yield '메뉴와 결과', label, key, True
    yield '로봇 표정', '윙크', '14_Wave', version >= 36
    yield '로봇 표정', '환호', '15_Cheer', version >= 36
    if version >= 42:
        for index, label in ((7, '손 흔들기'), (31, '환호와 점프'), (63, '고개 숙이기'),
                             (80, '승리 도약'), (96, '승리 손짓'), (113, '승리 인사')):
            yield '로봇 표정', label, f'film/Act_{index:03}', True
    if version >= 36:
        for key, label in (
            ('16_Lift', '시상대 등장'), ('17_Awards', '트로피 수여'),
            ('18_AwardsFull', '16인 시상식'), ('19_Combo', '연쇄 타격'),
            ('11_Shop', '장치 상점 2쪽'), ('12_Shop', '장치 상점 3쪽'),
        ):
            yield '추가 장면', label, key, version >= 37
    if version >= 37:
        for i, label in enumerate(('시계탑 나선', '방울 섬', '작업장 곡선'), start=1):
            yield '새 지형', label, f'6{i}_Route', True
    if version >= 38:
        for i, label in enumerate(('나선 경사로', '원형 섬', '곡선 도로'), start=4):
            yield '지형 편집', label, f'6{i}_Panel', version >= 39
    if version >= 41:
        for key, label in (
            ('Bounce_000', '가속 발판'), ('Bounce_004', '범퍼 충돌'), ('Bounce_007', '회전'),
            ('Bounce_011', '낙하'), ('Bounce_016', '착지'), ('Bounce_024', '회복'),
            ('Chase_009', '질주'), ('Chase_016', '점프'), ('Chase_023', '다시 착지'),
        ):
            yield '물리 반응', label, 'film/' + key, True
        for index, label in enumerate(TRACKS[-3:]):
            yield '상층 경로', label + ' 전경', f'6{index + 7}_Transit', version >= 42
            yield '상층 경로', label + ' 탑승', f'film/Ride{index}_013', version >= 42
    if version >= 42:
        for key, label in (('Start_006', '출발선 정면'), ('Start_021', '출발선 측면'), ('Start_041', '출발 준비'),
                           ('Finish_006', '결승선 접근'), ('Finish_026', '완주와 관전'), ('Finish_040', '결승선 측면')):
            yield '출발과 결승', label, 'film/' + key, True
        for index, label in enumerate(('Sky Factory', *TRACKS)):
            yield '공중 모형', label, f'film/Parade{index:02}_000', version >= 43
    if version >= 43:
        yield '의상 세트', '꾸미기', '74_Outfit', version >= 44
        for i, name in enumerate(('조종사', '복어', '기관사')):
            for frame in (10, 37):
                action = ('눈물 닦기' if frame == 10 else '재도전') if i == 1 else ('도약' if frame == 10 else '착지')
                yield '의상 세트', name + ' ' + action, f'film/Set{i}_{frame:03}', version >= 44
        for key, label in (('Bell_004', '마스코트 접근'), ('Bell_016', '응원 발판'), ('Bell_022', '응원 점프'),
                           ('Reef_009', '산호길 입구'), ('Reef_033', '산호길 중앙'),
                           ('Dial_009', '태엽길 입구'), ('Dial_033', '태엽길 중앙')):
            yield '응원과 샛길', label, 'film/' + key, version >= 44
    if version >= 44:
        yield '응원과 샛길', '공중에서 한 번 더', 'film/Bell_029', True
        yield '응원과 샛길', '두 번째 도약 후', 'film/Bell_036', True
        for i, label in enumerate(('Sky Factory', *TRACKS)):
            yield '작업장', label, f'film/Works{i:02}_000', version >= 45
        for key, label in (('Clock', '태엽 시계탑'), ('Comet', '한밤의 작업장'), ('Depart', '하늘 환승역')):
            for n, step in ((17, '발동'), (27, '도약')):
                yield '맵별 능력', label + ' ' + step, f'film/{key}_{n:03}', version >= 45
    if version >= 45:
        for key, label, frames in (('Brace', '범퍼 반동', (4, 8, 13, 20)),
                                   ('Boot', '나선 주행', (10, 27, 48)),
                                   ('Pack', '단체 출발', (5, 12))):
            for n in frames:
                yield '근접 주행', f'{label}  {n + 1}프레임', f'film/{key}_{n:03}', version >= 46
    if version >= 46:
        for i, hall in enumerate(('과자 가마', '변전소', '우편물 분류역')):
            for n, step in ((2, '외관'), (14, '입구'), (23, '실내')):
                yield '두 층의 길', hall + ' ' + step, f'film/Hall{i}_{n:03}', version >= 47
    if version >= 47:
        for key, name in (('75_Help', '도움말'), ('76_Entry', '첫 출발'),
                          ('77_Half', '절반 남은 시계'), ('78_Finish', '주행 12명, 완주 4명')):
            yield '새 화면', name, key, version >= 48
    if version >= 48:
        yield '메뉴와 결과', '방 만들기와 참가', '79_Room', version >= 49
        yield '메뉴와 결과', '순위표', '80_Board', version >= 49


def interfaces(release):
    # 같은 버전의 실제 메뉴를 모은다. 이전 버전 사진으로 비어 있는 화면을 채우지 않는다.
    for key, name in (
        ('01_Menu', '홈'), ('79_Room', '멀티플레이'), ('02_Lobby', '대기실'),
        ('08_LobbyFull', '16인 대기실'), ('74_Outfit', '꾸미기'), ('07_Settings', '설정'),
        ('75_Help', '도움말'), ('10_Confirm', '종료 확인'), ('03_Shop', '장치 상점'),
        ('04_Editor', '맵 편집'), ('76_Entry', '출발'), ('05_Race', '레이스'),
        ('80_Board', '순위표'), ('17_Awards', '시상식'), ('06_Result', '최종 결과'),
        ('09_ResultFull', '16인 결과'),
    ):
        if int(release) < 48 and key in ('79_Room', '80_Board'):
            continue
        yield '게임 화면', name, key, False


def encoded(file):
    return base64.b64encode(file.read_bytes()).decode('ascii')


# 0.58부터 양쪽에 같은 카메라의 원본이 있는 사진만 고해상도 비교에 쓴다.
PHOTOS = (
    ('인사', '93_Wave'), ('환호', '94_Cheer'), ('단체 출발', '98_Course'),
    ('태엽 시계탑', '95_Course'), ('비눗방울 만', '96_Course'),
    ('한밤의 작업장', '97_Course'), ('용광로 급강하', '99_Drive'),
)
FULL_HD = {'81_Drive', '82_Course', *(key for _, key in PHOTOS)}


def highlights(release):
    if release in ('059', '060'):
        for label, key in PHOTOS:
            yield '근접 비교', label, key, True
        yield from highlights('058')
        return
    if release == '058':
        for label, key in (
            ('출발 광장', '05_Race'), ('단체 출발', 'film/Pack_012'),
            ('태엽 시계탑', 'film/Run1_059'), ('원형 섬', 'film/Run2_020'),
            ('산호길', 'film/Reef_030'), ('공중 도약', 'film/Bell_022'),
            ('한밤의 작업장', 'film/Run3_062'), ('와르르 빌딩숲', 'film/Chase_016'),
        ):
            yield '주행', label, key, True
        for label, key in (
            ('인사', '14_Wave'), ('환호', '15_Cheer'), ('달리기', 'film/Boot_010'),
            ('범퍼 반동', 'film/Brace_008'), ('균형 회복', 'film/Brace_020'), ('두 팔 펼치기', 'film/Act_036'),
        ):
            yield '로봇', label, key, True
        for group, label, key, pair in highlights('057'):
            if group != '주행 장면':
                yield group, label, key, pair
        return
    if release == '057':
        yield '비눗방울 만', '출발대 1080p', '81_Drive', True
        yield '비눗방울 만', '전경 1080p', '82_Course', True
        for group, label, key, pair in shots(release):
            if group in ('출발 시점', '지형 보기'):
                if key[:2] in ('21', '22', '23', '41', '42', '43'):
                    label += ' (편집본)'
                yield group, label, key, pair
        for label, key in (
            ('Sky Factory', '05_Race'), ('단체 출발', 'film/Pack_012'),
            ('과자 가마', 'film/Hall0_014'), ('태엽 시계탑 나선', 'film/Run1_059'),
            ('비눗방울 만 산호길', 'film/Reef_030'), ('한밤의 작업장', 'film/Run3_062'),
        ):
            yield '주행 장면', label, key, True
        return
    if release in ('055', '056'):
        groups = {
            '비눗방울 만': ('22_Drive', '42_Course', 'film/Reef_009', 'film/Reef_033', 'film/Bell_016'),
            '장치와 반동': ('03_Shop', '11_Shop', '12_Shop', '19_Combo', 'film/Brace_008'),
            '태엽 로봇': ('01_Menu', '02_Lobby', '74_Outfit', 'film/Pack_012', '17_Awards'),
            '다른 코스': ('05_Race', '20_Drive', '21_Drive', '23_Drive', '24_Drive', '25_Drive'),
        }
    elif release == '047':
        groups = {
            '레이스': ('film/Pack_012', '05_Race', 'film/Finish_026', 'film/Start_006'),
            '설치와 편집': ('03_Shop', '04_Editor', '64_Panel', '22_Drive'),
            '새 화면': ('75_Help', '76_Entry', '77_Half', '78_Finish'),
        }
    if release == '056':
        groups['고저차와 이동 지형'] = tuple(f'{index}_Drive' for index in range(26, 32))
        groups['편집과 결과'] = ('04_Editor', '07_Settings', '06_Result')
        # HUD가 없는 카메라 사진은 양쪽에 모두 같은 해상도의 원본이 있는 버전부터 비교한다.
        yield '비눗방울 만', '출발대 1080p', '81_Drive', True
        yield '비눗방울 만', '전경 1080p', '82_Course', True
    if release in ('047', '055', '056'):
        items = {key: (label, pair) for _, label, key, pair in shots(release)}
        for group, keys in groups.items():
            for key in keys:
                label, pair = items[key]
                yield group, label, key, pair
        return
    if release != '046':
        raise ValueError('주요 장면 모음은 0.46, 0.47, 0.55, 0.56, 0.57, 0.58에서 지원합니다.')
    names = {'Pack': '단체 출발', 'Brace': '착지와 주행', 'Boot': '착지와 주행',
             'Hall0': '새 건물', 'Hall1': '새 건물', 'Hall2': '새 건물'}
    for _, name, key, paired in shots(release):
        part = Path(key).name.split('_')[0]
        if part in names:
            yield names[part], name, key, paired


def generate(before, after, directory, release='035', compact=False, gallery=False):
    from PIL import Image

    previous = VERSIONS[VERSIONS.index(release) - 1]
    # 원본은 편집하지 않고 목록에 있는 PNG만 검증해 묶는다.
    data = {}
    files = {}
    selection = interfaces if gallery else highlights if compact else shots
    for group, name, key, pair in selection(release):
        images = []
        for version, folder in [(previous, before), (release, after)]:
            if version == previous and not pair:
                continue
            file = folder / (key + '.png')
            with Image.open(file, formats=['PNG']) as image:
                expected = (1920, 1080) if key in FULL_HD else (1280, 720)
                if image.size != expected:
                    raise ValueError(f'{file} 크기를 확인하세요. {expected[0]}×{expected[1]} 원본이 필요합니다.')
                image.verify()
            images.append(encoded(file))
            files[version + '/' + file.name] = file
        data.setdefault(group, []).append([name, Path(key).name, images])

    layout = 'InterfaceGallery.html.in' if gallery else 'Compare035.html.in'
    template = Path(__file__).with_name(layout).read_text(encoding='utf-8')
    template = template.replace('OLDTAG', previous).replace('NEWTAG', release)
    template = template.replace('OLDVER', '0.' + previous[1:]).replace('NEWVER', '0.' + release[1:])
    if release in ('059', '060') and compact:
        template = template.replace('22_Drive-1', '93_Wave-1')
    elif release == '058' and compact:
        template = template.replace('22_Drive-1', 'Run1_059-1')
    elif release == '057' and compact:
        template = template.replace('22_Drive-1', '81_Drive-1')
    elif release == '056' and compact:
        template = template.replace('22_Drive-1', '81_Drive-2')
    elif release in ('055', '056'):
        template = template.replace('22_Drive-1', '22_Drive-2')
    elif int(release) >= 48:
        template = template.replace('22_Drive-1', '01_Menu-2')
    elif release == '047':
        template = template.replace('22_Drive-1', 'Pack_012-2')
    elif release == '046':
        template = template.replace('22_Drive-1', 'Pack_012-1')
    elif release == '045':
        template = template.replace('22_Drive-1', 'Works11_000-1')
    elif release == '044':
        template = template.replace('22_Drive-1', 'Bell_029-1')
    elif release == '043':
        template = template.replace('22_Drive-1', 'Act_007-1')
    elif release == '042':
        template = template.replace('22_Drive-1', '14_Wave-2')
    elif release == '041':
        template = template.replace('22_Drive-1', 'Bounce_007-2')
    elif release == '040':
        template = template.replace('22_Drive-1', '05_Race-2')
    elif int(release) >= 37:
        template = template.replace('22_Drive-1', '61_Route-1')
    page = template.replace('FONTB64', encoded(FONTS / 'Pretendard-Bold.ttf'))
    page = page.replace('FONTOFL', escape((FONTS / 'OFL.txt').read_text(encoding='utf-8')))
    page = page.replace('ALBUMDATA', json.dumps(data, separators=(',', ':'), ensure_ascii=False))
    directory.mkdir(parents=True, exist_ok=True)
    suffix = 'UI' if gallery else 'Highlights' if compact else ''
    output = directory / ('WhoPutThatThere' + release + suffix)
    output.with_suffix('.html').write_text(page, encoding='utf-8')
    with zipfile.ZipFile(output.with_suffix('.zip'), 'w') as archive:
        for name, source in files.items():
            archive.write(source, name)
    print(f'원본 사진 {len(files)}장, 화면 {sum(map(len, data.values()))}개')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--release', choices=VERSIONS[1:], default='035', help='비교할 새 버전')
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument('--gallery', action='store_true', help='홈을 첫 화면으로 현재 버전의 메뉴와 주행 화면만 모으기')
    mode.add_argument('--highlights', action='store_true', help='해당 버전의 주요 변경 장면만 모으기')
    parser.add_argument('before', type=Path, nargs='?', help='이전 버전 PNG 폴더. --gallery에서는 생략')
    parser.add_argument('after', type=Path, help='새 버전 PNG 폴더')
    parser.add_argument('directory', type=Path, help='HTML과 ZIP을 기록할 폴더')
    args = parser.parse_args()
    if args.highlights and args.release not in ('046', '047', '055', '056', '057', '058', '059', '060'):
        parser.error('--highlights 옵션은 --release 046, 047, 055, 056, 057, 058, 059, 060에서 지원합니다.')
    if args.gallery and (int(args.release) < 47 or args.before is not None):
        parser.error('--gallery에는 047 이상 버전과 촬영 원본, 출력 폴더만 지정하세요.')
    if not args.gallery and args.before is None:
        parser.error('비교할 이전 버전 PNG 폴더가 필요합니다.')
    generate(args.before, args.after, args.directory, args.release, args.highlights, args.gallery)
