# Who Put That There? 플레이 촬영

## 0.59 촬영본 대조

[0.58 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53290905733)을 `TestResults/before`에, [0.59 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53295019670)을 `TestResults/after`에 둔다. 두 폴더의 `film` 디렉터리와 파일명은 그대로 유지한다. 저장소 루트에서 실행한다.

```sh
python3 -B Tools/Capture/CheckHud.py TestResults/after
python3 -B Tools/Capture/CheckOutlines.py --release 059 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/CheckFinish.py --photos TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 059 --highlights TestResults/before TestResults/after TestResults/Review059
python3 -B Tools/Capture/Routes.py --release 059 --previous TestResults/before TestResults/after TestResults/Review059
```

- 비교 도구는 같은 파일명과 카메라를 갖는 47쌍을 모은다. 이 중 9쌍은 1920×1080이다. 93~99번의 같은 틱 대조는 아래 0.58 표를 사용한다. 뷰어 첫 사진은 93번이다.
- 번호 00~12 뒤에 `_Course.png`가 붙은 사진은 Sky Factory와 아래 코스 순서대로 촬영한 대형 건물이다. 가동부와 외벽만 카메라에 보이게 한 뒤 레이어와 카메라를 복구한다. `13_Course.png`는 `96_Course.png`와 같은 순간의 비눗방울 만 반대 시점이다. 이 14장은 0.59 전용이며 전후 비교 대상에서 뺐다.
- `Routes.PERFORMANCE`는 11구간을 연결한다. 인사, 단체 출발, 나선 달리기, 범퍼, 회복, 세 종류의 주행면, 산호길, 도약과 추적 시점이 포함된다. 30Hz인 `Bounce`와 `Brace`에서는 원본 60장씩을 모두 쓴다. 나머지 635장은 15Hz이므로 한 장당 두 프레임을 쓴다. 1,390프레임, 약 46.33초다. 오디오와 생성 프레임은 없다.
- `ProfileGrid`는 16슬롯 접속 상태에서 추가 틱을 진행하지 않고 같은 틱을 두 해상도로 그린다. 동기식 읽기 비용을 포함한다. [측정 조건](../../GITHUB_ACTIONS.md#059-코스-건물과-16인-렌더링-측정)을 참고한다.

## 0.58 주행과 로봇 비교

[이전 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/53287332443)을 `TestResults/before`, [현재 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/53290905733)을 `TestResults/after`에 둔다. 두 폴더 모두 `film`을 유지한다. 저장소 루트에서 다음 명령을 실행한다.

```sh
python3 -B Tools/Capture/CheckFinish.py --photos TestResults/after --previous TestResults/before
python3 -B Tools/Capture/CheckHud.py TestResults/after
python3 -B Tools/Capture/CheckOutlines.py --release 058 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 058 --highlights TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 058 --previous TestResults/before TestResults/after TestResults/review
```

- 전후 비교는 같은 이름의 40쌍이다. HTML을 열면 나선형 경사로부터 보인다. ZIP은 버전별 폴더에 80개 원본을 담는다. `81_Drive`와 `82_Course`는 양쪽 1080p, 나머지는 양쪽 720p다.
- `--photos`는 0.58의 1080p 원본 일곱 장을 같은 틱의 720p 원본과 대조한다. 각 화면을 160×90으로 줄이고 HUD가 없는 중앙 80×50 영역의 RGB 평균 절대 차이가 가장 작은 조합이 아래 표와 일치하는지 본다. 구도가 뒤바뀌었는지 확인하는 검사다.
- `UiReel.Tune`으로 수정한 사본에는 21~23, 41~43, 81~83과 95~97이 포함된다. 93~99는 HUD를 제외했다. [주행 영상](../Art/Direction/WPTT058Run.mp4)과 [전후 영상](../Art/Direction/WPTT058Review.mp4)은 초당 15장으로 635장씩 연결했다. 영상은 무음이며 프레임을 추가하거나 보간하지 않는다.

| 1080p 카메라 | 같은 순간의 720p 화면 |
| --- | --- |
| 93_Wave | 14_Wave |
| 94_Cheer | 15_Cheer |
| 95_Course | film/Run1_059 |
| 96_Course | film/Run2_020 |
| 97_Course | film/Run3_062 |
| 98_Course | film/Pack_012 |
| 99_Drive | 27_Drive |

## 0.57 주행면과 구조물 비교

[이전 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/53170923866)을 `TestResults/before`, [현재 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/53287332443)을 `TestResults/after`에 둔다. 두 폴더 모두 `film`을 유지한다. 저장소 루트에서 다음 명령을 실행한다.

```sh
python3 -B Tools/Capture/CheckFinish.py TestResults/after --previous TestResults/before
python3 -B Tools/Capture/CheckHud.py TestResults/after
python3 -B Tools/Capture/CheckOutlines.py --release 057 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 057 --highlights TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 057 --previous TestResults/before TestResults/after TestResults/review
```

| 720p Game View | 평균색 | 인쇄만 | 평균색에 상세 마감 | 인쇄와 마감 |
| --- | --- | --- | --- | --- |
| 사탕 조립소 | 84 | 85 | 86 | 20 |
| 비눗방울 만 | 87 | 88 | 89 | 22 |
| 한밤의 작업장 | 90 | 91 | 92 | 23 |

- 모두 `번호_Drive.png`다. 각 행은 같은 틱의 같은 카메라다. 평균색은 인쇄판을 1×1로 축소한 값이며 기본 조명과 주광 그림자는 유지한다. 상세 마감은 법선, 틈새 차폐, 볼록부 잉크와 광택을 묶어 켠다. `CheckFinish`는 아래쪽 x 128~1151, y 600~719에서 실제 픽셀이 바뀌는지 확인한다. 명도 폭은 감마 부호화 RGB에 0.2126, 0.7152, 0.0722를 곱해 구한 값의 95백분위와 5백분위 차이다. 카메라 각도와 바닥 표식의 영향도 받는다.
- 비교 페이지는 Unity 원본 사진 32쌍을 묶는다. 81과 82는 UI를 제외한 1080p 사진이다. 21~23, 41~43, 81~83은 `UiReel.Tune`으로 크기와 경사를 바꾼 맵 에디터 사본이다. 84~92는 전후 비교에 사용하지 않는다.
- 영상 열 구간은 자동 입력으로 촬영한 실제 PlayMode 화면이다. `Run1`~`Run3`은 편집 사본을 따라가는 외부 카메라다. 각 구간 시작 때 주자를 배치하고 실제 이동 명령을 넣는다. `Chase`는 기본 추적 시점이다. 단체 출발은 자동 참가자가 있는 로컬 방이다. 양쪽 581장을 각각 15fps로 재생한다. 영상에는 소리, 보간, 화면 색 보정이 없다.

## 0.56 비눗방울 만 전후 비교

두 촬영의 `gallery/` 브랜치에서 PNG와 `film/`을 내려받는다. 0.55는 `TestResults/before`, 0.56은 `TestResults/after`에 둔다. 원본 경로는 [화면 검토 기록](../../DESIGN_REVIEW.md)에서 확인한다.

```sh
python3 -B Tools/Capture/CheckHud.py TestResults/after
python3 -B Tools/Capture/CheckOutlines.py --release 056 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 056 --highlights TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Compare035.py --release 056 --gallery TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 056 --previous TestResults/before TestResults/after TestResults/review
```

- `--highlights`에 1080p 카메라 사진 2쌍과 720p 게임 화면 30쌍을 넣었다. 공식 13개 코스의 주행 시점과 세 장치 진열 화면, 맵 에디터, 결과 화면까지 대조할 수 있다. 비교 모드에서는 경계선을 끌어 두 버전을 대조한다. 출발 화면은 카메라 기본 구도가 바뀌었고 전경은 같은 카메라를 사용한다.
- 전체 화면 비교와 윤곽선 검사는 기존 720p 147개 시점을 유지한다. `--gallery`는 현재 버전의 메뉴와 게임 화면 16장이다.
- 비교 영상의 왼쪽은 0.55, 오른쪽은 0.56이다. 같은 자동 입력과 촬영 순서로 아래 아홉 구간을 재생한다. 게임 화면은 별도로 색 보정하지 않는다.

## 0.55 주행과 전시 비교

[0.48 촬영본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53142986044)을 `TestResults/before`에 둔다. [0.55 촬영](../../GITHUB_ACTIONS.md#055-비눗방울-만-촬영) 결과를 `TestResults/after`에 둔다. 두 폴더에 각각 번호 PNG와 `film` 하위 폴더가 필요하다. 명령은 저장소 루트에서 실행한다. Python 3, Pillow, NumPy, FFmpeg의 libx264와 drawtext를 사용한다.

```sh
python3 -B Tools/Capture/CheckHud.py TestResults/after
python3 -B Tools/Capture/CheckOutlines.py --release 055 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 055 --highlights TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Compare035.py --release 055 --gallery TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 055 --previous TestResults/before TestResults/after TestResults/review
```

- `--highlights`는 같은 위치의 21쌍, 옵션을 빼면 147쌍을 보여 준다. `--gallery`에는 최신 버전의 메뉴와 주행 화면 16장만 들어간다. 오프라인 HTML과 원본 PNG ZIP으로 저장한다.
- `WPTT055_Compare.mp4`는 왼쪽 0.48, 오른쪽 0.55다. `WPTT055_Run.mp4`는 새 화면 한 쪽만 담는다. 산호길 4초, 복어 발판 3.2초, 단체 출발 1.6초, 범퍼 2초, 회복 2초, 나선 주행 4초, 한밤의 작업장 3.2초, 결승 3.6초, 표정과 승리 동작 8.4초를 이어 붙인다.
- 실제 Unity PlayMode의 자동 입력과 근접 촬영을 섞은 32초 기록이다. 범퍼와 회복은 초당 30장, 그 외 구간은 초당 15장을 같은 속도로 재생한다. 무음이며 게임 실행 속도 측정이나 인터넷 실전 녹화로 해석하지 않는다.
- 별도 1080p 사진은 구 버전에 짝이 없으므로 720p 전후 비교에 섞지 않는다.

## 0.48 홈과 메뉴 모음

[UI 촬영](../../GITHUB_ACTIONS.md#048-홈과-순위표-촬영)에서 만든 한글 PNG를 `TestResults/after`에 모은다. 홈부터 시작해 방 만들기와 참가, 대기실, 로봇 꾸미기, 설정, 도움말, 종료 확인, 장치 상점, 맵 편집, 출발, 주행, Tab 순위표, 시상식과 결과를 포함한다. 대기실과 결과는 각각 4명과 16명 화면이 있다.

```sh
python3 -B Tools/Capture/Compare035.py --release 048 --gallery TestResults/after TestResults/review
```

- `WhoPutThatThere048UI.html`은 원본 16장과 프리텐다드, 폰트 라이선스가 포함된 한 파일이다. 메뉴를 누르거나 방향키로 이동한다. `#80_Board`처럼 주소 끝에 화면을 지정할 수 있다. `WhoPutThatThere048UI.zip`에는 같은 PNG 16장만 들어간다. 이전 버전이나 `film` 폴더 없이 생성할 수 있다.
- `79_Room`은 테스트 닉네임을 설정한 방 접속 화면이다. `80_Board`는 에디터에서만 Tab과 같은 표시 경로를 호출한다. 두 화면 모두 실제 `MultiplayerHud`를 사용한다.
- `film/Pack_012`는 자동 주자들이 실제로 함께 점프한 장면이다. 이 검사 후에는 `77_Half`, `78_Finish`의 배경에서 주자들이 겹치지 않도록 자동 참가자들을 출발 격자에 다시 놓는다. 결승 이동과 방 시계 가속은 0.47과 같다. 실제 주행 중 플레이어 간 충돌 규칙은 바뀌지 않았다.
- 윤곽선 검사는 아래 0.47 절의 `CheckOutlines.py`에서 `--release 048`을 사용하고 이전 원본에 0.47의 `film` 폴더를 포함한다.

## 0.47 주행 화면과 도움말

이전 원본은 [0.46 갤러리](https://github.com/kohjun/who-put-that-there-/tree/gallery/53133845611), 새 원본은 `capture_ui`로 촬영한다. 원본을 각각 `TestResults/before`와 `TestResults/after`에 넣고 `film` 하위 폴더를 유지한다. 저장소 루트에서 Pillow와 NumPy가 설치된 Python으로 실행한다.

```sh
python3 -B Tools/Capture/CheckHud.py TestResults/after
python3 -B Tools/Capture/CheckOutlines.py TestResults/after --release 047 --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 047 --highlights TestResults/before TestResults/after TestResults/review
```

- `film/Pack_012`는 16슬롯의 출발 13번째 프레임이다. `77_Half`는 방장과 참가자 모두의 시계를 앞당겨 찍는다. `78_Finish`는 네 주자를 결승선으로 이동시킨 뒤 호스트가 완주를 판정한 장면이다. 시계는 600초 기준으로 거의 전부, 절반, 추격 제한 90초 이내 순서로 줄어든다. 실제 10분을 달린 기록이나 16명의 사용자 시험으로 간주하지 않는다.
- `75_Help`와 `76_Entry`를 포함한 4장의 신규 화면은 이전 원본이 없어 단독으로 표시한다. 나머지 8개 장면은 전후를 나란히 비교할 수 있다. `CheckHud.py`는 1280×720 원본에서 게이지의 색 면적, 주자와 깃발 위치 및 숫자 영역의 변화, 예전 하단 막대를 검사한다. 숫자 자체는 게임의 슬롯 집계와 대조한다.
- `UiReel`은 메뉴와 주행 HUD에서 한영 글자 영역을 측정한다. 랩 시험 주행은 화면에 아무 문구도 없을 수 있어 `MultiplayerHud.PaintedPractice` 호출을 함께 확인한다. 출발 안내에는 맵명과 카운트다운이 있어야 한다.

## 0.46 단체 점프와 실내 주행

[0.45 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53002478837)을 `TestResults/before`, [0.46 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53133845611)을 `TestResults/after`에 준비한다. 각각의 `film` 폴더를 유지한다.

```sh
python3 -B Tools/Capture/Compare035.py --release 046 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/CheckOutlines.py --release 046 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Routes.py --release 046 TestResults/after TestResults/review --previous TestResults/before
```

- `Compare`는 두 버전의 단체 출발, 범퍼 근접 촬영, 나선 주행, 점프와 착지를 좌우로 맞춘다. `Overview`는 단체 출발, 범퍼, 나선 주행을 순서대로 대조한 뒤 새 실내 세 곳을 보여 준다. 범퍼만 0.5배속이다. `Brace`는 같은 장면을 정상 속도로 재생한다.
- `Halls`는 세 실내를 순서대로 보여 준다. 건물 중심보다 10m 앞에서 주자를 출발시킨다. 처음 6장은 건물 외관을 보여 주고 이후에는 캐릭터를 뒤에서 따라간다. 편집 모드에서 주행 시험을 켜고 실제 이동 명령을 넣었다. 변전소는 첫 단차를 뛰어넘는다. 한밤의 작업장 촬영본은 편집 예제의 본선 곡선 도로와 후속 지형을 3m 높였다. `RecordHall`은 해당 레이아웃에서 실제 바닥과 지붕을 찾는다.
- `Compare035.py`에 `--highlights`를 더하면 18개 장면만 별도 HTML과 ZIP으로 만든다. 전체 모음과 다른 파일명을 쓴다.
- 사진은 132쌍과 새 건물 9장이다. 처음 촬영한 장소는 이전 버전 사진을 합성하지 않고 한 장만 표시한다. 영상은 고정 틱의 무음 녹화다. 참가자는 자동 입력을 사용했다.

## 0.45 접지와 공방 거리 비교

[0.44 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52934037761)은 `TestResults/before`, [0.45 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53002478837)은 `TestResults/after`에 둔다. 촬영 원본의 `film` 폴더를 유지한다.

```sh
python3 -B Tools/Capture/Compare035.py --release 045 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/CheckOutlines.py --release 045 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Routes.py --release 045 TestResults/after TestResults/review --previous TestResults/before
```

- `Overview`와 `Compare`에서 범퍼 장면은 0.5배속이다. `Brace`는 같은 물리 틱의 측면 근접 촬영으로 초당 30장이다. `Boot`는 `Run1` 초반 60장과 같은 틱의 경사로 주행이다. `Pack`은 로컬 TCP 참가자 15명이 방장 앞에서 달리며 첫 틈을 넘는 모습이다. `Boot`와 `Pack`은 초당 15장이다.
- 도감은 게임에서 사용하는 모델과 조명을 유지하고 다른 지형을 화면에서 제외한다. 정상 주행에서는 모든 지형을 표시한다. HTML과 ZIP에는 원본 사진 123쌍과 0.45에서 처음 촬영한 9장이 들어간다. 영상은 프레임을 이어 붙인 무음 기록이며 실제 GPU 성능과 별개다.

## 0.44 능력과 작업장 비교

[0.43 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52911354628)을 `TestResults/before`에, [0.44 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52934037761)을 `TestResults/after`에 둔다. 양쪽 모두 `film` 폴더를 포함한다. 저장소 루트에서 다음과 같이 실행한다.

```sh
python3 -B Tools/Capture/Compare035.py --release 044 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/CheckOutlines.py --release 044 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Routes.py --release 044 TestResults/after TestResults/review --previous TestResults/before
```

- `Overview`에는 비눗방울 만 점프와 범퍼의 전후 비교, 새 능력 세 가지와 작업장 네 곳이 나온다. 상단에 버전을 표기하고 범퍼 장면만 절반 속도로 재생한다.
- `Compare`와 `Courses`는 과거와 현재를 왼쪽, 오른쪽에 배치한다. 각 코스의 첫 입력을 맞추고 비눗방울 만 응원에서는 새 버전에서만 두 번째 점프를 누른다. `Powers`는 동작 4개, `Works`는 작업장 4곳을 한 화면씩 보여 준다.
- HTML과 ZIP은 같은 화면 104쌍과 0.44에 처음 기록한 사진 19장이다. `Bell`은 점프 중 실제 로봇을 따라간다. `Works`는 촬영 중에 카메라에 작업장의 본체와 가동부만 보이게 하고 마치면 렌더링 레이어와 시점을 복구한다. `Parade`는 HUD 없이 공중 모형에 접근한다. 일반 주행에서는 모든 지형을 유지한다. 장치 실험실의 시험 주행, 테스트용 참가자, 정해진 입력과 촬영 각도를 사용한다. 네트워크 오류나 프레임 속도를 영상만으로 판단하지 않는다.

## 0.43 도료와 갈림길 비교

[0.42 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/52900205398)과 [0.43 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/52911354628)에서 `film`을 포함한 전체 원본을 각각 `TestResults/before`와 `TestResults/after`에 둔다. 신규 장면에는 이전 사진이 없으므로 이번 버전만 표시한다.

```sh
python3 -B Tools/Capture/Compare035.py --release 043 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/CheckOutlines.py --release 043 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Routes.py --release 043 TestResults/after TestResults/review --previous TestResults/before
```

- `Compare`와 `Courses`는 0.42, 0.43 순으로 좌우에 둔다. 변경 전후 88쌍과 의상, 발판, 우회로 사진 14장은 HTML과 ZIP에서 확인한다.
- `Highlights`는 출발선, 응원 발판, 두 갈림길, 결승과 세 가지 의상을 모은 27.4초 영상이다. 코스마다 따로 촬영한 장면을 이어 붙였다.
- `Bypass`는 비눗방울 만의 산호길과 태엽 대회전의 우회로다. 주자를 곡선 입구 직전에 둔 뒤 `TrackDriver`가 현재 위치를 읽고 게임의 이동 입력을 보낸다. 끝에 도달했으며 추락 횟수가 같아야 통과한다.
- `Cheer`에서는 복어 발판 약 5.7m 앞에서 시작해 달리고 점프한다. 호스트의 발동 기록과 실제 발 높이를 검사한다. 두 주행 영상은 30Hz 이동 중 매 두 번째 프레임을 기록하고 초당 15장씩 재생한다.
- `Wardrobe`에서는 같은 주행 로봇에 세트를 바꿔 입히고 조종사와 기관사는 승리, 복어는 실패 동작을 직접 호출한다. 자동 촬영 카메라와 로컬 연습 참가자를 사용한다. 실제 Relay 검사는 별도 실행한다. 촬영 영상은 모두 무음이다.

## 0.42 출발과 완주 비교

[0.41 기준 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/52896092489)을 `TestResults/before`에, [0.42 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/52900205398)을 `TestResults/after`에 둔다. 두 폴더 모두 `film`이 있어야 한다. 0.41 최초 촬영에는 `Act`, `Start`, `Finish`가 없다. [게임 빌드 없이 테스트만 실행하기](../../GITHUB_ACTIONS.md#게임-빌드-없이-테스트만-실행하기)를 따른다.

```sh
python3 -B Tools/Capture/Compare035.py --release 042 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/CheckOutlines.py --release 042 TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Routes.py --release 042 TestResults/after TestResults/review --previous TestResults/before
```

- `WPTT042_Compare.mp4`에 손짓, 환호, 인사와 승리 자세, 카운트다운, 범퍼 충돌과 완주 직후 모습을 순서대로 배치한다. `WPTT042_Courses.mp4`는 시계탑, 비눗방울 만과 한밤의 작업장 주행 비교다. `Act`, `Start`, `Finish`는 새 버전만 보는 원본 영상이다. 비교 영상과 근접 촬영은 무음이다.
- `UiReel.FilmRace`에서 네 자리를 로컬 TCP로 연결한다. 결승 광장 104.8m 지점에서 출발해 직진과 달리기 명령을 보낸다. 완주 순위가 1위로 확정되어야 한다. 나머지 세 명은 관전과 시상식을 확인하는 연습 참가자다. `RecordAct`에서 손짓과 환호는 실험실 캐릭터에 게임의 동작을 재생한다.
- `Parade00`부터 `Parade12`까지는 촬영용 렌즈로 주행 중인 맵의 새 모형을 가까이서 본 장면이다. `WPTT042_Parade.mp4`에서 네 종의 움직임을 볼 수 있다. 근접 촬영에는 HUD가 없다. `20_Drive`부터 `31_Drive`까지의 평상시 주행 시점과 구분한다.
- HTML과 PNG 모음에는 대응 장면 75쌍과 새 모형 13장이 들어간다. 모형 탭에서는 이전 사진과 겹쳐 보는 기능을 끄고 다른 탭으로 돌아가면 기존 비교 방식을 복원한다. `CheckOutlines.py`는 긴 남색 띠를 세며 문구 잘림은 별도로 Game View 측정 결과를 확인한다.

## 0.41 위치와 시간을 맞춘 비교

0.40의 [추가 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/52774426047) 원본을 `TestResults/before`에, 0.41의 촬영 원본을 `TestResults/after`에 둔다. 각 폴더의 `film`도 필요하다. 0.40의 처음 촬영본에는 `Chase`와 `Machine`이 없다. [Unity 테스트와 촬영](../../GITHUB_ACTIONS.md#게임-빌드-없이-테스트만-실행하기)으로 다시 촬영할 수 있다.

```sh
python3 -B Tools/Capture/Compare035.py --release 041 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 041 TestResults/after TestResults/review --previous TestResults/before
python3 -B Tools/Capture/CheckOutlines.py --release 041 TestResults/after --previous TestResults/before
```

- `WPTT041_Compare.mp4`에서 가속 발판과 범퍼의 연쇄를 정상 속도와 3분의 1 속도로 재생한다. 그 뒤 실제 추적 카메라와 움직이는 세 코스의 전경을 이전 버전과 나란히 볼 수 있다. 초당 30틱으로 진행하며 `Bounce`는 매 틱, `Chase`는 2틱마다, `Machine`은 3틱마다 기록한다.
- `WPTT041_Ride.mp4`는 새 경로에 실제 로봇을 태운 장면이다. 지지면에 시작점을 한 번 맞춘 뒤 입력 없이 96틱을 진행한다. 나머지 움직임은 호스트와 충돌체가 처리한다. 2틱마다 한 장씩 촬영한다. `67_Transit`부터 `69_Transit`은 높은 곳에서 바라본 경로 전경이다.
- `WPTT041_Chase.mp4`만 실제 `RaceCamera`가 따라가는 질주 영상이다. 나머지 탑승과 연쇄 타격은 비교용 렌즈로 촬영했다. 자동 입력·정해진 출발점으로 재현한 장면이고 코스 전체의 수동 완주를 대신하지 않는다. 시상식 외 영상은 무음이다.
- `WhoPutThatThere041.html`은 57쌍과 상층 전용 6장을 포함한다. **물리 반응**에서 **겹쳐 보기**를 누르면 경계를 움직일 수 있다. **상층 경로**는 0.41 전용이므로 이전 버전 버튼이 비활성화된다. ZIP에는 게임 실행 파일 없이 원본 120장이 들어간다.

## 0.40 연쇄 타격과 주행 비교

[테스트만 실행하기](../../GITHUB_ACTIONS.md#게임-빌드-없이-테스트만-실행하기)에서 `capture_ui`를 켠다. 0.39의 원본과 `film`을 `TestResults/before`에, 0.40의 원본과 `film`을 `TestResults/after`에 각각 둔다. 저장소 루트에서 Python 3, Pillow, NumPy와 한글 폰트 그리기를 지원하는 FFmpeg로 실행한다.

```sh
python3 -B Tools/Capture/Compare035.py --release 040 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 040 TestResults/after TestResults/review --previous TestResults/before
python3 -B Tools/Capture/CheckOutlines.py --release 040 TestResults/after --previous TestResults/before
```

- `WhoPutThatThere040.html`의 **겹쳐 보기**에서 흰 선을 움직이면 같은 화면의 왼쪽은 0.39, 오른쪽은 0.40이다. ZIP에는 양쪽 게임 화면의 원본 PNG만 들어간다. 파일을 내려받아 브라우저에서 오프라인으로 연다.
- `WPTT040_Bounce.mp4`는 실험실의 가속 발판에서 출발해 범퍼에 맞는 60프레임이다. 호스트에서 첫 접촉과 다음 접촉이 순서대로 한 초 이내에 기록돼야 한다. 시작 위치와 촬영 렌즈만 지정하며 밀리는 힘은 실제 장치가 준다. `Bounce_000.png`에서 `Bounce_059.png`까지 초당 30장으로 한 번, 같은 장면을 3분의 1 속도로 한 번 재생한다.
- `WPTT040_Run.mp4`에는 태엽 시계탑, 비눗방울 만과 한밤의 작업장의 시험 주행을 담는다. `WPTT040_Compare.mp4`는 두 버전의 코스와 시작 입력을 맞춘다. `WPTT040_Mouse.mp4`는 [시점 회전](#039-실제-주행-카메라)을 보여 준다. 모두 무음이다. `WPTT040_Awards.mp4`만 시상식 효과음을 게임 시간에 맞춰 따로 넣는다.
- 고정 입력을 쓰는 에디터 시험이다. 사람이 조작한 인터넷 경기와 구분한다. `CheckOutlines.py`는 사진에서 긴 남색 선을 검사하며, 전체 글자 및 가독성은 UI 측정과 화면 검토를 병행한다.

## 게임 UI 촬영

[게임 빌드 없이 테스트만 실행하기](../../GITHUB_ACTIONS.md#게임-빌드-없이-테스트만-실행하기)에서 `capture_ui`를 선택한다. `UiReel.cs`가 PlayMode 테스트에 들어간다. 일반 Play와 기존 `capture`에는 추가되지 않는다.

1. Sky Factory 씬을 열고 타이틀·설정·종료 확인과 사탕 조립소를 편집하는 화면을 촬영한다.
2. 로컬 TCP 방에서 테스트용 주자들을 연결한다. 4명은 대기실, 설치 코인 상점, 주행과 최종 결과를 확인한다. 16명은 긴 닉네임을 포함한 명단과 결과를 확인한다. 실제 사람이 참가한 경기나 네트워크 부하 시험은 아니다.
3. 한 라운드 옵션을 사용한다. 대기 시간을 앞당기고 실제 결승 판정 구역으로 주자를 한 명씩 옮긴다. 점수와 순위는 기존 호스트 판정이다.
4. Unity 6000.0.75f1의 `EditorGUIUtility.RenderPlayModeViewCamerasInternal`을 호출한다. 테스트 환경의 기본 표시 영역은 640×480이다. Sky Factory를 활성 씬으로 지정해 태양과 환경광을 초기화하고 글꼴 아틀라스가 채워지기를 기다린다. 현재 게임 카메라와 미리보기 카메라를 먼저 렌더한 뒤 같은 1280×720 대상에 게임 뷰의 IMGUI를 그려 `ReadPixels`로 PNG를 저장한다. 에디터를 교체한다면 내부 메서드와 매개변수를 확인한다. `WaitForEndOfFrame`은 에디터 배치 모드에서 사용할 수 없다.
5. `TestResults/UiCapture`에는 한국어 PNG와 해당 실행의 문구 수, 글꼴, 영역 초과·겹침 기록이 남는다. 영문은 같은 게임 상태에서 언어를 전환해 측정한다. 글자 상자는 스타일 정렬과 실측 폭·높이 기준이다. 글자 윤곽이나 3D 오브젝트 가림은 직접 확인한다. 영역 초과는 폭 또는 높이가 1px 넘게 클 때, 겹침은 두 축 모두 2px보다 깊게 포개질 때 기록한다. 한글 입력기 조합창과 시스템 입력 커서는 이 측정에 들어가지 않는다. 텍스트 원문, 참가 코드나 외부 계정 데이터를 진단 기록에 쓰지 않는다.
6. GitHub 작업 요약에서 `UI views`는 언어·인원·페이지별 측정 횟수, `labels`는 중복을 포함한 전체 문구 수, `warnings`는 위 기준을 넘긴 횟수다. 첫 상점 페이지 뒤의 카드들과 16석 레이스도 측정한다. 한국어 화면만 공개한다. 시상식 프레임은 문구 측정 횟수에서 제외한다. 글꼴 오류나 필수 화면 누락은 검사를 실패시킨다. 겹침 기록은 별도 경고이므로 통과 여부와 함께 확인한다.

### 0.39 실제 주행 카메라

게임 빌드 없이 `capture_ui`를 실행한다. [원본 보관](../../GITHUB_ACTIONS.md#곡면-코스-촬영) 브랜치의 PNG와 `film`을 `TestResults/after` 아래에 둔다. 저장소 루트에서 다음 명령으로 무음 영상 `WPTT039_Mouse.mp4`, 주행 영상과 시상식 영상을 만든다.

```sh
python3 -B Tools/Capture/Routes.py --release 039 TestResults/after TestResults/review
```

- `UiReel.RecordMouseLook`은 Sky Factory에서 정지한 로봇을 중심으로 오른쪽 60도, 왼쪽 60도, 정면, 위 16도, 아래 18도, 정면 순으로 돌린다. 실제 `LocalPlayerInput`에 에디터 전용 상대 이동값을 한 프레임씩 넣는다. 렌즈를 직접 배치하지 않고 `RaceCamera.LateUpdate`가 회전을 적용한 뒤 위치와 각도를 확인한다.
- `Look_000.png`부터 `Look_089.png`까지 15fps로 기록한다. 마우스 하드웨어, OS 창 전환, 멀티플레이 지연은 수동 확인이 필요하다. `Run1`부터 `Run3`은 지형을 보이기 위한 별도의 촬영 시점이다.

### 0.38 지형 편집과 주행 비교

0.37의 [원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52704545450)을 `TestResults/before`에, 0.38의 촬영 원본을 `TestResults/after`에 준비한다. 각 폴더에 PNG와 `film`이 있어야 한다. Python 3.10 이상과 Pillow, FFmpeg를 사용한다. 별도 윤곽선 검사는 NumPy가 필요하다.

```sh
python3 -B Tools/Capture/CheckOutlines.py TestResults/after --previous TestResults/before
python3 -B Tools/Capture/Compare035.py --release 038 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 037 TestResults/before TestResults/review
python3 -B Tools/Capture/Routes.py --release 038 TestResults/after TestResults/review --previous TestResults/before
```

- `CheckOutlines.py`는 게임 UI의 남색(#11294E) 중 두께 2~4px, 길이 60px 이상인 선을 센다. 대기실 2장, 설정 1장, 장치 상점 3장에만 해당 선이 있어야 한다. 짧거나 둥근 선과 다른 색은 이 검사로 판별할 수 없어 원본도 열어 확인한다.
- `WhoPutThatThere038.html`에서 **새 지형**의 고정 시점 사진 3쌍과 **메뉴와 결과**의 윤곽선을 비교한다. **지형 편집**은 새 조절부가 보이는 최신 버전만 제공한다. ZIP은 45쌍과 편집 화면 3장으로 구성한다.
- `UiReel.Tune`은 촬영용으로 복제한 세 코스의 조각을 편집하고 이어지는 길의 높이와 위치를 맞춘다. 기본 코스와 저장한 맵은 바꾸지 않는다. `64_Panel`에서 `66_Panel` 순으로 나선, 섬, 도로의 수치를 확인한다.
- `WPTT038_Run.mp4`는 태엽 시계탑 132장, 비눗방울 만 50장, 한밤의 작업장 90장을 순서대로 15fps로 재생한다. 아래와 같이 F5 자동 주행과 촬영용 카메라를 사용한다. 목소리나 게임 소리는 녹음하지 않는다.
- 저장소 루트에서 `--previous`를 주면 `WPTT038_Compare.mp4`도 만든다. 각 구간의 첫 입력을 동기화하고 먼저 끝난 영상은 마지막 화면에서 기다린다. 상단 자막은 게임 영역 바깥에 넣는다. FFmpeg에 `drawtext`가 필요하다.

### 0.37 주행 전후 비교

- 0.36 촬영용 커밋 `d21a2e5`와 새 버전의 `capture_ui` 원본을 각각 `TestResults/before`, `TestResults/after`에 푼다. 두 폴더 모두 PNG와 `film`이 필요하다. 결과를 별도 폴더에 기록한다. 같은 이름의 파일은 덮어쓴다.
- `61_Route`부터 `63_Route`는 태엽 시계탑, 비눗방울 만, 한밤의 작업장의 고정 시점이다. `UiReel.RecordRun`이 F5 시험 주행에 들어가 시작 지점만 맞추고 30Hz 이동 입력을 보낸다. 카메라 위치와 각도는 촬영용이다. 시계탑에서는 로봇을 가리지 않도록 회전한다.
- `Run1`, `Run2`, `Run3`은 차례로 0.36에서 43, 50, 43장, 0.37에서 104, 50, 80장이다. 15fps로 재생한다. 두 주행 영상은 무음이다. 시상식 영상은 실제 시상 프레임 뒤에 결과 창을 1.8초 보여 준다. 0.37은 첫 프레임의 시각을 기준으로 전용 효과음을 다시 합성한다. Unity의 실시간 출력 녹음은 포함되지 않는다.
- Python 3.10 이상과 Pillow, FFmpeg가 있는 환경에서 저장소 루트에서 실행한다.

```sh
python3 -B Tools/Capture/Compare035.py --release 037 TestResults/before TestResults/after TestResults/review
python3 -B Tools/Capture/Routes.py --release 036 TestResults/before TestResults/review
python3 -B Tools/Capture/Routes.py --release 037 TestResults/after TestResults/review
```

`WhoPutThatThere037.html`의 **새 지형**에서 세 장면을 겹쳐 본다. 왼쪽이 변경 전이다. `WhoPutThatThere037.zip`에는 45쌍의 PNG만 넣는다.

### 0.36 시상식과 연쇄 타격

- 0.35의 36개 화면과 상점 두 페이지(11, 12), 시상대와 수상 장면(16~18), 가속 발판에 이어 범퍼에 맞는 장면(19)을 저장한다. `13_RaceFull`은 글자 영역만 검사한다.
- 4인 경기 마지막 정산 중에 `Time.captureDeltaTime`과 호스트의 `CaptureInterval`을 1/15초로 맞춘다. 참가자도 동일하게 진행한다. 연쇄 장면에서는 30Hz 네트워크 틱 하나씩 진행한다. `Time.unscaledDeltaTime`은 GPU 대기와 PNG 쓰기 시간을 포함하므로 촬영에 쓰지 않는다. `film/FrameNNN_MMMM.png`에서 NNN은 연속 번호, MMMM은 호스트 정산 시계의 밀리초다. 장면 촬영 후 원래 시간 설정으로 복귀한다. 16인 경기는 정지 화면만 기록한다. 두 경기 모두 자동 참가자를 사용한다.
- 저장소 루트에서 아래 명령을 실행한다. Python 3.10 이상과 Pillow가 필요하다. `--release 036`을 생략하면 기존 0.34와 0.35 조합을 사용한다.

```sh
mkdir -p TestResults/035 TestResults/036
git fetch --no-tags origin refs/heads/gallery/52694101471
git archive FETCH_HEAD | tar -xf - -C TestResults/035
git fetch --no-tags origin refs/heads/gallery/52700734807
git archive FETCH_HEAD | tar -xf - -C TestResults/036
python3 -B Tools/Capture/Compare035.py --release 036 TestResults/035 TestResults/036 TestResults
```

`WhoPutThatThere036.html`의 **겹쳐 보기**에서 같은 장면의 경계를 움직인다. **추가 장면**은 0.36에만 있다. `WhoPutThatThere036.zip`에는 전후 정지 화면 78장이 들어간다. 시상식 연속 사진은 따로 둔다.

[검사 #54](https://github.com/kohjun/who-put-that-there-/actions/runs/52700734807)에서는 67ms부터 6,933ms까지 66~67ms 간격으로 104장을 저장했다. 아래 명령은 4인 시상식 뒤에 같은 경기의 최종 순위 사진을 1.8초간 붙인다. 소리는 포함하지 않는다. 촬영 시계를 바꾸면 먼저 사진 이름의 간격을 확인한다.

```sh
cd TestResults/036
ffmpeg -framerate 15 -pattern_type glob -i 'film/Frame*.png' -loop 1 -framerate 15 -t 1.8 -i 06_Result.png -filter_complex '[0:v][1:v]concat=n=2:v=1:a=0,format=yuv420p' -an -c:v libx264 -preset fast -crf 16 -movflags +faststart WPTT036_Awards.mp4
```

### 0.35 코스와 표정 비교

- `01_Menu`~`10_Confirm`은 이전과 같은 메뉴·설정·대기실·상점·에디터·4인 레이스·결과와 16명 표시를 기록한다. `05_Race`가 Sky Factory다.
- `20_Drive`~`31_Drive`는 맵 편집기의 `ToggleLabPlay`로 실제 시험 주행을 시작한 후 주자를 따라가는 카메라로 촬영한다. `40_Course`~`51_Course`는 같은 장면에서 옆면과 높이가 보이는 고정 좌표로 렌즈를 옮겨 촬영한다. 순서는 일반 6개, 도전 3개, 움직이는 지형 3개다. 원래 위치·회전·화각은 즉시 복원한다.
- `14_Wave`와 `15_Cheer`는 0.35부터 추가했다. 사탕 조립소와 비눗방울 만에서 주자의 앞쪽으로 카메라를 옮겨 F6과 F7에 연결된 연출을 지정된 시점에 재생한다. 주행 모델의 눈과 들어 올린 오른팔이 연속 3프레임 일치하는지 확인한다. 시상식은 무대가 준비된 뒤 0.53초 이상 경과한 시점에서 촬영한다.
- 코스와 카메라의 좌표는 전후에 맞췄다. 엔진 시각에 따른 동작, 깃발·구름·열차 위치와 포트는 실행마다 다르다. 배치 모드에서는 포커스가 없어 주행 재개 안내가 보일 수 있다. 사진은 출발 시점과 연출된 장면이므로 코스 완주 검사는 주행 테스트 결과를 확인한다.

[변경 전후 사진](../../DESIGN_REVIEW.md#같은-위치에서-비교하기)을 한 화면에서 비교할 수 있다. Python 3.10 이상과 Pillow로 아래 명령을 저장소 루트에서 실행한다. Windows에서도 Git Bash에서 같은 명령을 쓸 수 있다.

```sh
git fetch --no-tags origin refs/heads/gallery/52691557928
mkdir -p TestResults/034 TestResults/035
git archive FETCH_HEAD | tar -xf - -C TestResults/034
git fetch --no-tags origin refs/heads/gallery/52694101471
git archive FETCH_HEAD | tar -xf - -C TestResults/035
python3 -B Tools/Capture/Compare035.py TestResults/034 TestResults/035 TestResults
```

`TestResults/WhoPutThatThere035.html`을 브라우저로 열고 **겹쳐 보기**를 누른다. 경계를 끌거나 선택 후 방향키로 움직인다. 출발 시점과 지형 보기 사이를 이동하면 같은 코스가 선택된다. 표정 두 장은 변경 후에만 있다. 함께 생성하는 `WhoPutThatThere035.zip`에는 두 버전의 원본 PNG 70장만 넣는다. 다시 실행하면 같은 이름의 결과물을 교체한다.

## 플레이 영상 촬영

Unity Editor의 PlayMode 전용 촬영 도구다. 플레이어 빌드나 계정 로그인이 필요 없다. 원본은 게임 카메라의 실제 URP 렌더링이고, 한글 상태와 순위 표식은 별도 파일로 합성한다. 영상에 나오는 로봇 세 명은 사람이 직접 플레이한 온라인 매치가 아니다. 실제 로컬 호스트와 클라이언트 두 명이 장치를 설치하고, 이후 미리 정한 이동 입력을 호스트 시뮬레이션에 넣는다. 컷 사이에 시작 위치와 카메라가 바뀐다.

## 촬영 절차

1. 저장소 루트의 SETUP.md에 따라 Sky Factory 씬과 프리팹을 생성하고 Validate Project를 통과한다.
2. 이 폴더의 FactoryReel.cs를 Assets/_Project/Tests/PlayMode/에 임시 복사한다. Unity의 Window > General > Test Runner > PlayMode에서 `FactoryReel`의 네 검사를 실행한다. `CaptureProgrammedPlay`가 영상과 51장을, `CaptureCourseTraps`가 함정 영상과 12장을, `CaptureTrapPairs`가 2인 상호작용 영상과 13장을, `MeasureCameraCosts`가 성능 비교 사진 6장과 계측 로그를 남긴다. 각각 따로 실행할 수도 있다. Linux 무인 실행 시 Xvfb와 OpenGL Core를 지원하는 그래픽 드라이버가 필요하다. Unity 실행 옵션으로 `-force-glcore -screen-width 1280 -screen-height 720`을 사용한다. `-nographics`에서는 촬영할 수 없다.
3. 완료 후 임시로 복사한 스크립트를 Unity Project 창에서 제거한다. 촬영 원본과 투영 좌표, 실제 순위 등은 저장소 루트 TestResults/Capture/raw와 frames.txt에 남는다. 재촬영하면 같은 이름의 파일은 덮어쓴다.
4. Python 3.10 이상, Pillow 10 이상과 ffmpeg가 있는 환경에서 아래 명령을 저장소 루트 기준으로 실행한다. 첫 명령은 게임의 한글 폰트로 촬영용 표식을 입히며 원본을 유지한다. 두 번째 명령은 30Hz 주행을 초당 24프레임으로 재생하는 무음 영상이다. 세 번째와 네 번째 명령은 각각 코스 함정과 상호작용 촬영본을 30fps로 연결한다.

```sh
python3 Tools/Capture/Caption.py TestResults/Capture
ffmpeg -framerate 24 -start_number 0 -i TestResults/Capture/film/%04d.jpg -frames:v 883 -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart TestResults/Capture/FactoryReel.mp4
ffmpeg -framerate 30 -i TestResults/Capture/raw/traps/%04d.jpg -frames:v 720 -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart TestResults/Capture/CourseTraps033.mp4
ffmpeg -framerate 30 -i TestResults/Capture/raw/pairs/%04d.jpg -frames:v 780 -c:v libx264 -crf 16 -pix_fmt yuv420p -g 60 -sc_threshold 0 -movflags +faststart TestResults/Capture/TrapPairs033.mp4
```

`CaptureTrapPairs`는 같은 로컬 TCP 방의 호스트가 각 공식 코스의 첫 함정에 걸리도록 배치한다. 참가자는 미리 정한 시점에 단발 입력 한 개를 소켓으로 보낸다. 호스트의 판정, 전송한 명령의 확인 번호와 참가자가 받은 결과를 대조한다. 60프레임씩 13컷이며 0부터 세어 18번째 프레임에 행동하도록 하고 22번째 프레임을 원본 사진으로 남긴다. 방울 밀치기는 촬영 후 양쪽의 실제 낙하 횟수도 비교한다.

| 사진 | 구조·방해 촬영 순서 |
| --- | --- |
| 29~30 | 비눗방울 만에서 구조와 밀치기를 각각 한 번 보여 준다. |
| 31~35 | 엿가락 새총, 시계 풀기, 옆 감전, 순풍, 자석 반발 순이다. |
| 36~41 | 상승 기류, 추가 분출, 튕김 멈추기, 회전 던지기, 선로 되돌리기, 이중 타격 순이다. |


한국어 편집본을 별도로 만들려면 저장소 루트에서 아래처럼 실행한다. ffmpeg에 drawtext와 libx264가 필요하다. `PairReel.py`는 원본 780프레임을 확인하고 같은 30fps로 유지한다. 각 컷에 눌러야 할 키를 표시하고 예정된 작동 시점에 색을 바꾼다. 소리는 게임의 함정별 음원과 구조·방해 효과음을 촬영 스크립트의 시각에 맞춰 후처리한다. 게임의 HUD와 실제 사운드 믹스는 직접 주행해서 비교한다.

```sh
python3 Tools/Capture/PairReel.py TestResults/Capture/TrapPairs033.mp4 TestResults/Capture/TrapPairs033-KO.mp4
```

### 오프라인 장면 가이드

위 명령과 같은 원본 MP4와 `raw` 폴더의 29~41번 사진을 사용한다. Python 3과 ffmpeg, ffprobe가 필요하다. 게임 프로젝트는 이 도구에 의존하지 않는다.

```sh
python3 -B Tools/Capture/PairGuide.py TestResults/Capture TestResults/Capture/WhoPutThatTherePairGuide033.html
```

- [촬영 브랜치](https://github.com/kohjun/who-put-that-there-/tree/gallery/52680622694)에서 파일을 받아도 된다. 그 경우 첫 인수를 해당 폴더 경로로 지정한다. `PairGuide.py`는 60프레임마다 키 프레임이 있는 원본 영상에서 13개 구간을 재인코딩 없이 추출한다. 각 구간의 시작 시각, 길이와 해상도를 확인한다.
- `PairGuide.html.in`에 영상, 사진과 [기획서의 구조·방해 설명](../../GAME_DESIGN.md#친구를-구하거나-방해하기), 게임과 동일한 Pretendard Bold 원본과 OFL 고지를 포함한다. 완성된 HTML 파일만 브라우저에서 열 수 있다.
- **전체**, **구조**, **방해** 중 하나를 고르고 목록의 행을 누른다. 방향키로 이동하거나 **0.5배속 재생** 또는 **사진 보기**를 선택한다. 주소의 `#scene=BubbleShove&filter=push&view=slow`처럼 장면과 필터, 표시 형식을 기록한다. 브라우저가 동작 줄이기를 요청하면 기본으로 사진을 연다. 주소에 로컬 파일 경로가 들어가므로 다른 PC에서는 HTML 파일 자체를 복사한다.

`CaptureCourseTraps`는 실험실에서 [코스별 첫 함정](../../LEVEL_RESEARCH.md#코스-함정-위치) 위로 한 명을 옮기고 2초씩 촬영한다. 원본 17~28번은 호스트가 해당 함정의 피격 효과를 기록한 순간이다. 하강 기류는 18틱에 뛰고, 방울 감옥은 39·43·47틱에 점프한다. HUD는 숨기며 게임 오디오를 녹음하지 않는다. 편집본과 별도로 위 명령으로 만든 무음 영상을 남긴다.


| 프레임 | 컷 | 대표 사진 |
| --- | --- | --- |
| 0–47 | 설치 미리보기와 호스트의 설치 확정 | 01_Build, 01_Placed |
| 48–103 | 주자가 자신의 회전 망치에 맞는 순간과 직후 | 02_Contact, 02_Impact, 02_Knockback |
| 104–162 | 결승 지점 주행과 세 명의 순위, 승리 동작 | 03_Gate, 03_Sprint, 03_Leaders, 03_Cheer |
| 163–282 | 추가 공식 코스 여섯 곳을 각 20프레임씩 촬영 | 04_Candy ~ 09_Scrap, 각 Run 버전 |
| 283–342 | 도전 코스 3개, 전경과 근경 | 10_Spire ~ 12_Crossfire, 각 Run 버전 |
| 343–522 | 태엽 대회전 승선과 첫 광장 | 13_Rotor |
| 523–702 | 하늘 환승역 첫 열차 | 14_Train |
| 703–882 | 와르르 빌딩숲 경고와 추락 | 15_Tower |

마지막 세 컷은 실험실의 단독 주자다. 회전교와 열차는 완주 테스트와 같은 `KineticPilot`의 도입부를 찍는다. 빌딩에서는 첫 옥상에 머물러 붕괴를 기다린다. 각각 Board, 기본, Ride, Action의 네 장을 남긴다. 전체 영상은 약 36.79초다. 기존 구도 39장과 분기 지점 12장(이름이 `Route`로 끝남)을 각각 원본과 자막판으로 남긴다. `raw/16_*` 6장은 성능 비교 전용 원본이다. 모두 합해 JPG 108장을 기록한다.

### 같은 시점의 렌더링 비용 비교

`CompareRendering`은 회전교·열차·빌딩 순서로 지형과 카메라를 고정한다. 기구를 같은 152틱 위치에 놓고 기본(Full)과 성능 우선(Eco)을 번갈아 먼저 측정한다. 셰이더의 시간 기반 구름과 물결은 흐를 수 있다. 1280×720 단일 샘플 RenderTexture에 5회 예열 후 20회씩 따로 렌더링하고 한 픽셀을 CPU로 읽어 완료를 기다린다. `WPTT Render` 로그에서 P50과 P95를 ms로 읽는다. HUD·녹화·사진 저장을 제외한 단일 카메라의 동기 렌더링 시간이다. 느린 소프트웨어 렌더러(SW)나 특정 GPU의 한 번 측정한 값으로 실제 PC의 FPS를 추산하지 않는다.

사진은 1600×900, 영상 프레임은 960×540이며 JPEG 품질은 97이다. 비어 있는 사진, 망치 미피격, 완주자 수 불일치, 접속 시간 초과는 테스트 실패로 기록한다. 촬영용 오버레이는 게임 HUD 검증을 대신하지 않는다.

`CaptureProgrammedPlay`에서 CPU로 읽은 픽셀을 직접 JPEG로 변환한다. 텍스처를 다시 업로드하지 않는다. CI에서는 기존 영상 883프레임, 함정 720프레임, 2인 780프레임과 원본 82장을 확인하고 구간별 파일 저장 간격을 남긴 후에만 편집을 진행한다. 이 간격에는 주행·렌더링·인코딩·저장이 모두 들어간다. 이전에 저장 시간이 길었던 `0709.jpg`와 3초 넘게 걸린 영상 프레임은 `WPTT JPG`로 카메라 렌더 호출, 픽셀 읽기와 동기화, JPEG 인코딩과 파일 쓰기를 각각 ms로 기록한다.

### 소리 넣기

저장소 루트에서 `python3 Tools/Capture/Mix.py TestResults/Capture`를 실행한다. 이때 무음 MP4의 파일명은 `FactoryReel.mp4`로 맞춘다. frames.txt에서 설치 확정, 첫 피격과 첫 완주 프레임을 읽고 같은 프로젝트의 구름 특급 음악과 효과음을 입힌다. 소리 있는 사본은 WhoPutThatThere033.mp4에 기록한다. 영상·사진은 연출된 PlayMode 기록이며, UI 표식과 음향은 검토용 후처리다. 수동 Actions로 공개 촬영할 때는 [실행 안내](../../GITHUB_ACTIONS.md#playmode-영상과-스크린샷)를 따른다.
