"""Unity 0.34와 0.35의 같은 시점 사진을 비교하는 오프라인 페이지와 원본 묶음."""
import argparse
import base64
from html import escape
import json
from pathlib import Path
import zipfile

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
FONTS = ROOT / 'Assets/_Project/Art/Fonts'
TRACKS = (
    '사탕 조립소', '태엽 시계탑', '비눗방울 만', '한밤의 작업장', '구름 특급', '고철 산맥',
    '천공 도약탑', '용광로 급강하', '사탕 교차전', '태엽 대회전', '하늘 환승역', '와르르 빌딩숲',
)


def shots():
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
    yield '로봇 표정', '윙크', '14_Wave', False
    yield '로봇 표정', '환호', '15_Cheer', False


def encoded(file):
    return base64.b64encode(file.read_bytes()).decode('ascii')


def generate(before, after, directory):
    # 원본은 편집하지 않고 목록에 있는 PNG만 검증해 묶는다.
    data = {}
    files = {}
    for group, name, key, pair in shots():
        images = []
        for version, folder in [('034', before), ('035', after)]:
            if version == '034' and not pair:
                continue
            file = folder / (key + '.png')
            with Image.open(file, formats=['PNG']) as image:
                if image.size != (1280, 720):
                    raise ValueError(f'{file} 크기를 확인하세요. 1280×720만 지원합니다.')
                image.verify()
            images.append(encoded(file))
            files[version + '/' + file.name] = file
        data.setdefault(group, []).append([name, key, images])

    template = Path(__file__).with_suffix('.html.in').read_text(encoding='utf-8')
    page = template.replace('FONTB64', encoded(FONTS / 'Pretendard-Bold.ttf'))
    page = page.replace('FONTOFL', escape((FONTS / 'OFL.txt').read_text(encoding='utf-8')))
    page = page.replace('ALBUMDATA', json.dumps(data, separators=(',', ':'), ensure_ascii=False))
    directory.mkdir(parents=True, exist_ok=True)
    output = directory / 'WhoPutThatThere035'
    output.with_suffix('.html').write_text(page, encoding='utf-8')
    with zipfile.ZipFile(output.with_suffix('.zip'), 'w') as archive:
        for name, source in files.items():
            archive.write(source, name)
    print(f'원본 사진 {len(files)}장, 화면 {sum(map(len, data.values()))}개')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('before', type=Path, help='0.34 PNG 폴더')
    parser.add_argument('after', type=Path, help='0.35 PNG 폴더')
    parser.add_argument('directory', type=Path, help='HTML과 ZIP을 기록할 폴더')
    args = parser.parse_args()
    generate(args.before, args.after, args.directory)
