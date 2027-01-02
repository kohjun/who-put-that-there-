# Who Put That There? GitHub Actions 실행 안내

## 0.60 통과 구간과 화면 측정

**Actions → Unity Windows → Run workflow → main**에서 **Unity 테스트 통과 후 Windows x64 빌드**를 끄고 `capture_ui`만 체크한다. `test_relay`와 `capture`는 끈다. 이 조합은 Unity 에디터에서 두 테스트 어셈블리를 실행하고 Play Mode 이미지를 저장한다. 명령줄에서는 다음과 같다.

```sh
gh workflow run unity-windows.yml --ref main -f build_windows=false -f capture=false -f test_relay=false -f capture_ui=true
```

- `WPTT Grid`에 드라이버와 텍스처 메모리의 Unity 계측값을 추가했다. 0 또는 음수는 `NA`다. 항목 간 중복이 있을 수 있어 더하거나 기기의 전체 그래픽 메모리 사용률로 읽지 않는다. 16슬롯을 연결한 하나의 에디터에서 두 해상도의 버퍼를 모두 유지한 상태다.
- 13개 코스 각각 입구와 내부를 1080p로 찍고 30Hz의 2초 주행을 따로 저장한다. `Game-UI` 아티팩트에는 단일 폴더로, `gallery/<실행 번호>` 브랜치에는 연속 프레임이 `film` 폴더로 나뉘어 저장된다. [캡처 검증](Tools/Capture/README.md#060-촬영본-대조)에서 원본 파일 누락과 규격을 별도로 확인한다.
- Unity 검사에 실패해도 부분 사진이 보관될 수 있다. 사진 존재와 테스트 결과를 분리해서 확인한다. **두 테스트 어셈블리의 실제 실행과 통과 확인**에서 EditMode와 PlayMode를 모두 확인하고 **Windows x64 빌드**는 건너뛴 것을 확인한다.

## 0.59 코스 건물과 16인 렌더링 측정

**Actions → Unity Windows → Run workflow**에서 브랜치 **main**을 선택한다. 기본 체크된 **Unity 테스트 통과 후 Windows x64 빌드**를 해제한다. `capture_ui`만 켜고 `capture`, `test_relay`, `build_windows`를 끈다. 작업명에 Windows가 있어도 빌드 단계가 **Skipped**인지 별도로 확인한다.

- `WPTT Grid`는 16슬롯이 연결된 한 방에서 일반과 성능 우선을 각각 기록한다. 틱마다 1280×720과 1920×1080을 순서대로 그린다. 각 조건은 준비 5회 후 20회다. 동기식 픽셀 읽기를 포함하므로 초당 프레임 수나 GPU 단독 시간으로 환산하지 않는다. `SW`는 소프트웨어 렌더링을 뜻한다.
- 기존 사진 번호를 유지한다. `00_Course`부터 `12_Course`는 건물 분리 촬영이고 `13_Course`는 비눗방울 만의 추가 측면 구도다. 대응하는 이전 사진이 없는 14장은 전후 비교에서 제외한다. [원본과 비교 절차](Tools/Capture/README.md#059-촬영본-대조)를 참고한다.

## 0.58 지형과 캐릭터 촬영

**Actions → Unity Windows → Run workflow**에서 `main`과 `capture_ui`만 선택하고 `build_windows`, `capture`, `test_relay`는 끈다. [Unity 검사 기록](https://github.com/kohjun/who-put-that-there-/actions/runs/53290905733)과 [원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53290905733)을 참고한다. [검사 명령](Tools/Capture/README.md#058-주행과-로봇-비교)으로 같은 순간의 720p와 1080p, 직전 버전과의 차이를 따로 확인할 수 있다. 실제 GPU 시간은 [에디터에서 기록](SETUP.md#프레임과-위치-보정-기록하기)한다.

## 0.57 마감 비교 촬영

**Actions → Unity Windows → Run workflow**에서 브랜치 `main`을 고른다. `capture_ui`만 켜고 `capture`, `build_windows`, `test_relay`를 끈다. [0.57 실행](https://github.com/kohjun/who-put-that-there-/actions/runs/53287332443)에서는 [촬영 브랜치](https://github.com/kohjun/who-put-that-there-/tree/gallery/53287332443)에 720p 대조군 9장을 포함해 PNG 2,018장을 기록했다. 같은 틱에서 재질만 바꾼 84~92번 화면과 20, 22, 23번 원본을 [마감 검사기](Tools/Capture/README.md#057-주행면과-구조물-비교)로 확인한다. 이전 실행의 81~83번 촬영 조건도 유지한다.

## 0.55 비눗방울 만 촬영

**Actions → Unity Windows → Run workflow**에서 `capture_ui`만 켜고 `build_windows`, `capture`, `test_relay`를 끈다. **Unity 테스트 및 Windows x64**는 테스트와 빌드가 공유하는 작업 이름이다. EXE가 필요한 경우에만 별도로 빌드를 허용한다.

[기존 720p 촬영](#048-홈과-순위표-촬영)에 다음 카메라 원본을 추가했다. 세 장은 UI를 합성하지 않는다. `Photo` 알림에서 요청한 MSAA 샘플 수와 렌더 타깃의 실제 설정, 색 공간과 렌더 스케일을 확인한다. 장치와 URP가 지원하는 샘플 수에 따라 결과가 같을 수 있다.

| 파일 | 위치 | 해상도 | MSAA 요청값 |
| --- | --- | --- | --- |
| `81_Drive.png` | 출발 주행 카메라 | 1920×1080 | 4 |
| `82_Course.png` | 항구 전경 카메라 | 1920×1080 | 4 |
| `83_Drive.png` | 81과 같은 프레임 | 1920×1080 | 2 |

[#91](https://github.com/kohjun/who-put-that-there-/actions/runs/53160011760)의 소프트웨어 렌더러는 2배 요청도 4배로 처리했다. [공개 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53160011760)에서 81번과 83번은 같은 이미지다.

[비교 영상과 HTML 만들기](Tools/Capture/README.md#055-주행과-전시-비교)

## 0.48 홈과 순위표 촬영

**Actions → Unity Windows → Run workflow**에서 `capture_ui`만 켠다. `build_windows`, `capture`, `test_relay`는 끈다. `79_Room`은 방 만들기와 참가 화면, `80_Board`는 대전 중 Tab으로 여는 전체 순위표다. 두 화면의 한글과 영어 표시를 검사하고 한글 원본을 보관한다. [화면 모음 만들기](Tools/Capture/README.md#048-홈과-메뉴-모음)

`UiReel`은 출발 때 코스명과 카운트다운만 있는지, 주행 시 예상한 닉네임만 한 번씩 왼쪽 위 서수 다음에 그려지는지, 16명 순위표에 `16th`가 있는지 검사한다. 이 검사는 이름이 서로 다른 자동 참가자를 사용한다.

## 0.47 화면 검증

**Actions → Unity Windows → Run workflow**에서 **capture_ui**만 켠다. **build_windows**, **capture**, **test_relay**는 끈다. 설치한 에디터와 Test Runner로 진행하며 플레이어는 만들지 않는다. `Game-UI-실행번호`에 도움말, 카운트다운, 절반 남은 시계, 4명 완주 장면이 포함된다. 한글과 영어의 실제 텍스트 영역은 UI 측정 결과에서 확인한다. [촬영 조건](Tools/Capture/README.md#047-주행-화면과-도움말)

## 0.46 실내와 입력 확인

**Actions → Unity Windows → Run workflow**에서 `build_windows`와 `capture`를 끈 채 별도의 두 실행을 시작한다. 한 번에 하나의 Unity 작업만 라이선스를 사용하므로 두 번째 실행의 Unity 단계는 대기할 수 있다.

- `test_relay`만 켜면 UGS 인증과 Relay 경유 동기화를 시험한다. 네트워크가 불규칙하게 입력을 전달할 때의 영향을 재현하려면 별도로 `bash Tools/RunLogicTests.sh --measure-inputs`를 실행한다. 인터넷 실측 수치와 단순 직진 실험의 틱 수를 분리한다. `WPTT Relay 주행`에서 `최대 시점`은 캡슐 보정 최댓값의 시점이다. `화면 최대 시점`은 즉시 표시 이동이 최대인 순간이며 해당 시점의 캡슐 보정과 모델이 즉시 이동한 수직 거리를 기록한다. 두 시점이 다를 수 있다.
- `capture_ui`만 켜면 `Hall0`, `Hall1`, `Hall2`를 각 36장씩 찍는다. 각 주자가 건물 중심에서 10m 앞에서 시작해 30Hz로 72틱을 달리고 중심보다 6m 이상 전진해 출구를 지나는지 검사한다. 0.45와 공통으로 찍는 `Pack`, `Boot`와 `Brace`도 비교한다. [원본과 재생 방법](Tools/Capture/README.md#046-단체-점프와-실내-주행)을 참고한다.

## 0.45 접지와 단체 주행 촬영

**Actions → Unity Windows → Run workflow**에서 `build_windows`와 `capture`를 끈다. 두 검사를 별도로 실행한다.

1. `test_relay`만 켜고 연결된 프로젝트 ID를 쓴다. 최대 보정이 관측된 시점의 호스트 틱 차이, 입력 확인 증가량, 대기열과 높이 차를 `WPTT Relay 주행`에서 확인한다. 가장 긴 수신 간격을 기록한 시점과 다를 수 있다.
2. `capture_ui`만 켜고 프로젝트 ID는 비워 둔다. 작업장 13곳의 외곽을 포함한 도감과 `Brace` 60장, `Boot` 60장, `Pack` 24장을 검사한다. 원래 주행과 근접 촬영은 같은 틱에 이뤄진다. 16인 정지 화면 측정을 끝낸 뒤 별도로 15개 로컬 TCP 참가자가 달리기와 점프 명령을 보낸다. 호스트에서 참가자별 입력 확인, 전진과 이륙, 리스폰 없이 첫 발판 착지를 검사한다.

`python3 Tools/Capture/Compare035.py --release 045 이전폴더 이번폴더 출력폴더`로 비교 페이지와 사진 묶음을 만들 수 있다. 두 폴더 모두 촬영 PNG와 `film` 하위 폴더가 있어야 한다. 새 근접 장면에는 이전 화면을 대신 넣지 않는다. `python3 Tools/Capture/Routes.py 이번폴더 출력폴더 --release 045 --previous 이전폴더`로 영상도 생성한다.

### 입력 대기열만 다시 검사하기

`bash Tools/RunLogicTests.sh --measure-inputs`는 Unity 6.0의 Mono와 Roslyn을 사용한다. 16개 고정 시드로 묶음당 최대 3, 6, 12, 24개의 입력을 전달한다. 6,000틱씩 달리며 90틱마다 방향을 바꾸고 임의 간격으로 서로 다른 단발 동작을 누른다. 단발 입력이 누락·중복되거나 순서가 바뀌면 실패한다. P95는 각 명령이 호스트 대기열에 들어온 때부터 소비될 때까지의 대기 틱 수다. 직진 실험은 등속과 미확인 입력 8개를 가정하며 40틱마다 입력이 한꺼번에 도착한다. 500틱 중 처음 20틱은 집계하지 않는다.

## 0.44 능력과 16인 화면 측정

**Actions → Unity Windows → Run workflow**에서 `build_windows`와 `capture`를 끈다. 실제 접속은 `test_relay`만 켜고 연결된 프로젝트 ID를 사용한다. 촬영은 별도 실행에서 `capture_ui`만 켠다. 같은 라이선스를 써서 한 번에 한 실행만 Unity에 진입한다.

- Relay 열차 검사는 호스트와 참가자 둘이 같은 발동 틱을 받는지, 최대 시간차 부근에서 두 주자가 실제로 열차에 남아 있는지, 세 세션이 같은 위치를 보는지와 탑승자 캡슐의 재예측을 확인한다. 지연 주행 검사는 보정 거리의 중앙값, 95백분위와 중복 추정 횟수를 남긴다. 200cm 이상은 분포의 마지막 구간으로 모으고 최대치는 별도로 기록한다.
- 촬영 검사는 `Bell`, `Clock`, `Comet`과 `Depart` 각각 48프레임과 `Works00`부터 `Works12`까지의 작업장을 확인한다. 공중 재도약과 다이빙은 모터 상태를 검사한다. `WPTT Grid`는 1280×720 카메라를 렌더한 뒤 한 픽셀을 읽을 때까지 걸린 시간이다. 16개 슬롯의 접속을 측정 전후에 확인한다. UI·인코딩은 제외한다. 기기 종류와 화질을 구분하고 표본을 게임 전체 FPS로 환산하지 않는다.

## 0.43 인터넷 접속과 의상 촬영

두 작업은 각각 [게임 빌드 없이 테스트만 실행하기](#게임-빌드-없이-테스트만-실행하기)를 따른다. 두 실행 모두 `build_windows`와 `capture`를 끈다.

- **Relay** 검사에서는 `test_relay`만 켠다. [실제 Relay 접속 검사](#실제-relay-접속-검사)의 3인 열차 주행이 끝나면 호스트에서 참가자 한 명을 발판 위로 옮긴다. 실제 접지 판정 뒤 호스트와 두 참가자가 받은 발동 틱이 모두 일치해야 한다. 세 프로필은 같은 러너에 있다.
- **촬영**은 `capture_ui`만 켠다. 74번 의상 화면, 의상별 48장, 복어 발판 48장과 두 코스의 갈림길 각 60장을 추가로 확인한다. 점프 중 효과가 보이는 첫 장면을 한국어와 영어로 측정한다. #73 이후 집계식에서 `Bell_` 뒤 세 자리 번호가 있는 프레임과 `En` 표기도 포함한다. [비교 자료 재생성](Tools/Capture/README.md#043-도료와-갈림길-비교)에서 두 버전의 촬영 경로를 확인한다.

## 0.42 로봇과 퍼레이드 촬영

[테스트만 실행하는 절차](#게임-빌드-없이-테스트만-실행하기)에서 `capture_ui`만 켠다. Windows 빌드와 Relay 검사는 끈다. 실제 게임의 입력, GUI와 카메라를 쓰는 `UiReel`에만 1,200초를 허용한다. 출발과 완주의 네 시점은 한영 문구를 측정한다. `Start_`와 `Finish_`로 시작하는 이름은 프레임이고 70~73번은 대응하는 영어 측정용 이름이다.

원본 공개 전에 손짓과 환호 126장, 출발 45장, 결승 54장, 퍼레이드 모형 13종의 근접 화면을 검사한다. 뻐꾸기 집, 복어, 회전목마와 철거 박쥐는 각각 24장씩 연속 촬영한다. [동영상과 사진 모음 생성](Tools/Capture/README.md#042-출발과-완주-비교)에서 이전 버전에 추가한 기준 사진도 함께 확인한다.

## 0.41 고가 경로와 질주 촬영

**Run workflow**에서 `capture_ui`만 켠다. **build_windows**, **capture**, **test_relay**는 모두 끈다. `UiReel`은 기존 시점·연쇄·시상식과 함께 질주 45장, 지형 세 곳 각 30장, 상층 지지면 세 곳 각 48장을 확인한다. 상층 전경 원본 세 장도 필요하다. 촬영이 길어져 이 검사에만 900초를 허용한다. 시간 제한과 게임의 레이스 시간은 독립적이다.

[촬영 기준과 파일 구성](Tools/Capture/README.md#041-위치와-시간을-맞춘-비교)에서 실행 간 차이와 비교 영상을 만드는 방법을 확인한다.

## 0.40 연쇄 타격 촬영

**Run workflow**에서 `capture_ui`만 선택하고 `build_windows`, `test_relay`와 `capture`는 해제한다. 에디터 시험에서 가속 발판과 범퍼가 차례대로 발동해야 한다. 원본 보관 전 `Bounce_000.png`부터 `Bounce_059.png`까지 확인하고 `gallery/실행번호` 브랜치의 `film`에 함께 저장한다. [비교 화면과 영상 만들기](Tools/Capture/README.md#040-연쇄-타격과-주행-비교)에서 0.39와 함께 확인할 수 있다.

## 곡면 코스 촬영

[게임 빌드 없이 테스트만 실행하기](#게임-빌드-없이-테스트만-실행하기)에서 `build_windows=false`와 `capture_ui=true`를 함께 지정한다. `capture=false`와 `test_relay=false`로 실행해도 시험 주행 세 곳과 시상식이 포함된다. `Run1_000.png` 등 코스별 프레임과 `Frame000_*.png`는 원본 브랜치의 `film` 아래에 저장한다. 0.39의 `Look_000.png`부터 `Look_089.png`는 [실제 주행 카메라](Tools/Capture/README.md#039-실제-주행-카메라)로 수평과 수직 회전을 재현한 원본이다. 0.38부터 `64_Panel.png`에서 `66_Panel.png`까지 세 편집 화면도 필수로 검사한다. [비교 자료 제작](Tools/Capture/README.md#038-지형-편집과-주행-비교)에서 영상과 대조용 HTML을 만드는 명령을 확인한다.

## 게임 빌드 없이 테스트만 실행하기

현재 개발 중에는 Windows 플레이어 빌드를 보류한다. 기본 워크플로는 일반 main push에서 Windows 빌드까지 실행하므로 코드를 올릴 때 커밋 제목에 `[skip ci]`를 넣는다. 아래 수동 실행은 건너뛰기 표시가 있어도 동작한다.

1. **Actions → Unity Windows → Run workflow → Branch → main**을 고른다.
2. 기본으로 선택된 **Unity 테스트 통과 후 Windows x64 빌드** 체크를 **해제**한다. Project ID는 비워 둔다. **Run workflow**를 누른다. CLI에서는 `gh workflow run unity-windows.yml --ref main -f build_windows=false -f test_relay=false`를 쓴다.
3. 독립 검사에서 기본 설치 코인 대전과 클래식 카드전을 모두 시험한다. 그다음 Unity Editor의 **Setup Project**, **Validate Project**, EditMode와 PlayMode를 실행한다. GameCI가 설정 단계에서 호출하는 메서드는 `ProjectSetup.Setup`이다. 이 메서드는 에디터용 씬과 프리팹을 준비한다.
4. Windows용 Cloud 설정, **Windows x64 Mono 빌드**, 실행 파일 검사, 플레이어 ZIP 보관은 모두 건너뛰어야 한다. 결과물은 테스트 XML만 생긴다. 기존 게임 ZIP은 변경되지 않는다.

### 실제 UI를 포함한 원본 사진

**Actions → Unity Windows → Run workflow**에서 Windows 빌드를 끄고 **게임 빌드 없이 연출한 게임 UI 원본을 gallery 브랜치에 공개**만 선택한다. 기존 게임 영상 촬영과 Relay 검사를 동시에 선택할 수 없다. Project ID는 비워 둔다.

```sh
gh workflow run unity-windows.yml --ref main -f build_windows=false -f test_relay=false -f capture=false -f capture_ui=true
```

[Game View 촬영 순서](Tools/Capture/README.md#게임-ui-촬영)를 따른다. **UI 글꼴과 글자 영역 측정 결과**에서 문구 수, 영역 초과·겹침 경고와 화면별 측정 수를 확인한다. 프리텐다드 누락은 PlayMode 검사에서 실패한다. 0.36은 [촬영 목록](Tools/Capture/README.md#036-시상식과-연쇄-타격)의 한국어 화면 42개를 검사한다. 시상식 연속 사진은 공개 브랜치의 `film/`에 별도로 둔다. 사진은 **Artifacts → Game-UI-실행번호**에 14일 보관한다. 원본 PNG만 `gallery/<run ID>`에 공개한다. 촬영 결과와 테스트 통과 여부를 따로 확인한다.

### PlayMode 영상과 스크린샷

촬영은 기본으로 꺼져 있다. 수동 실행에서 **Windows x64 빌드**를 해제하고 **게임 빌드 없이 로컬 PlayMode 장면을 촬영해 저장소의 gallery 브랜치에 공개**를 선택하면 [촬영용 검사](Tools/Capture/README.md)를 추가한다. 공개 저장소이므로 테스트용 이름과 게임 데이터만 사용한다. 비공개 촬영은 로컬 에디터에서 진행한다.

`gh workflow run unity-windows.yml --ref main -f build_windows=false -f test_relay=false -f capture=true`로도 실행할 수 있다. Unity 6의 내장 Image Conversion 모듈과 그래픽 장치가 필요하다. 이 경로는 PlayMode에서 프레임을 저장하므로 `-nographics`를 쓰지 않는다.

글꼴은 `Pretendard-Bold.ttf`의 기존 씬 참조와 한글 표시를 EditMode에서 검사한다. 향후 Windows 빌드를 허용하면 `ThirdPartyNotices/Pretendard-OFL.txt`를 포함한다.

0.33 촬영에서는 기존 883프레임과 사진 51장, 각 사진의 원본 및 그래픽 비교용 원본 6장에 코스 함정 720프레임과 원본 12장, 2인 구조·방해 780프레임과 원본 13장을 추가한다. 세 영상의 프레임 수와 원본 82장을 검사한다. 로그의 `WPTT Render` 6행은 [측정 조건](Tools/Capture/README.md#같은-시점의-렌더링-비용-비교)에 따른다. 음향이 포함된 `WhoPutThatThere033.mp4`와 무음 `FactoryReel.mp4`, 무음 함정 영상 `CourseTraps033.mp4`, 2인 상호작용 무음 영상 `TrapPairs033.mp4`도 함께 올린다. 원본, 자막 있는 JPG, MP4는 **Actions → 실행 결과 → Artifacts → Factory-Reel-실행번호**에 14일간 보관한다. 이름의 번호는 URL 끝의 run ID다. 그 뒤 별도 작업이 Unity 시크릿과 체크아웃 없이 파일 이름과 형식, 크기를 확인하고 미디어만 독립된 `gallery/<run ID>` 브랜치로 올린다. main에는 결과물을 커밋하지 않는다. 같은 실행을 다시 시도하면 이미 게시한 브랜치를 강제로 덮어쓰지 않는다. 새 브랜치가 필요하면 새 Run workflow를 시작한다.

### 움직이는 코스의 방 검사

저장소 루트의 `bash Tools/CI/checks.sh`는 `Tools/CI/KineticSmoke.cs`도 실행한다. 한 프로세스 안에서 실제 루프백 TCP로 방장 포함 2개와 16개의 세션을 연결한다. 코스 교체, 준비 초기화, 12종 동시 피격과 점프 입력에 따른 주자별 상태 전송, 24개 구조·방해 행동을 보낸 뒤 쌍별 속도·판정·만료, 지형에 겹치는 설치 거절, 출발대의 설치 승인과 코인, 틱 수신, 3라운드 정산과 복귀를 검사한다. 단독 재실행은 .NET 8에서 `dotnet Tools/CI/bin/Release/net8.0/Checks.dll kinetic`을 사용한다. 시계와 결승 입력을 합성하므로 Unity 탑승 판정과 별개다. Unity의 **Window → General → Test Runner → PlayMode**에서는 `KineticRaceTests`로 주행과 탑승 동기화를 확인한다.

### Steam 검사 범위

일반 워크플로는 기본 UGS·로컬 경로와 Steam 초대 처리의 모의 테스트를 실행한다. Steam 계정, Steamworks.NET과 App ID는 필요 없다. Windows 출력을 선택해도 로컬 전용 Steam 초대 설정이나 디포 업로드를 자동 적용하지 않는다. [Steam 출시 준비](STEAM_RELEASE.md)에 별도 설정과 사전 검사를 정리했다. Steam 인증 정보는 GitHub에 등록하지 않는다.

### 실제 Relay 접속 검사

일반 테스트와 PR은 Unity Gaming Services에 접속하지 않는다. 실제 인터넷 방을 시험할 때만 아래 옵션을 켠다. 연결한 프로젝트의 익명 인증과 Relay 트래픽 사용량이 발생한다.

1. GitHub 저장소의 **Actions → Unity Windows → Run workflow → main**에서 **Unity 테스트 통과 후 Windows x64 빌드**를 해제한다.
2. **실제 UGS 익명 인증과 2·3인 Relay 대전 검사**를 체크한다. 2인 검사 2개와 별도의 3인 검사를 실행한다. **공개 Unity Cloud Project ID**에는 소유자가 연결한 프로젝트의 UUID를 입력한다. 저장소의 **Settings → Secrets and variables → Actions → Variables**에 `UNITY_PROJECT_ID`가 있으면 입력란을 비워도 된다. API 키나 계정 토큰은 넣지 않는다.
3. **Run workflow**를 누른다. CLI에서 저장소 변수를 사용한다면 `gh workflow run unity-windows.yml --ref main -f build_windows=false -f test_relay=true`를 실행한다. 요청한 프로젝트가 없거나 연결된 기존 ID와 다르면 실패한다.
4. `cloud.py configure`는 이번 작업의 일회성 에디터 프로젝트에 ID를 적용한다. `LiveRelayTests.cs`는 이 실행에서만 PlayMode에 들어간다. 익명 인증, 방 만들기, 코드 참가, 준비, 설치·입력·상태 전송, 3라운드 정산, 재경기와 퇴장을 검사한다. 참가 코드는 메모리에서만 전달한다.
5. **Relay 대전의 실제 실행 확인**에서 XML 내 `TwoProfilesCompleteRelayMatch`, `DriveRelayWithDelayAndLoss`, `ThreeProfilesRideSkyrail` 통과 여부를 확인한다. **통과한 TCP 주행과 Relay 입력 확인 시간**에는 성공한 검사에서 읽은 주행 및 응답 시간이 표시된다. 첫 검사는 시험용 자세와 결승 판정으로 명령 왕복을 확인한다. 두 번째 검사는 양쪽 송신에 100ms 지연, 20ms 변동과 1% 손실을 설정하고 직선 조립장에서 실제 캐릭터 두 명이 입력으로 달린다. 세 번째 검사는 한 에디터에서 세 프로필로 접속한다. 방장이 하늘 환승역을 선택한 뒤 마지막 참가자가 들어온다. 참가자 두 명이 얼음을 동시에 설치하면 세션마다 장치 목록을 대조한다. 레이스 시작 후 주자 셋을 열차 위로 한 번 옮긴다. 호스트 모터가 150틱 동안 운행한 뒤 두 참가자가 받은 탑승 위치와 한 명이 퇴장한 뒤의 경기 상태를 검사한다. `TcpCourseMatchTests`는 외부 서비스 없이 네 코스의 모터와 충돌체를 확인한다. 서로 다른 PC에서 직접 조작한 결과와 구분한다.
6. 연결 단계에서 실패하면 **실패한 Unity 컴파일 및 테스트 진단**에서 실패 단계를 확인한다. 인증은 Unity Cloud의 프로젝트 및 Authentication, 방 개설·코드 참가는 Relay 설정과 사용량, DTLS 바인딩은 러너의 외부 UDP 통신을 확인한다. 일반 검사에서 서비스를 사용하지 않으려면 두 체크를 모두 해제한다.

## 게임 빌드가 허용된 경우

전체 실행에서는 Unity 컴파일, EditMode와 PlayMode 검사, Windows x64 빌드를 순서대로 통과한 ZIP을 받는다. 워크플로 이름은 **Unity Windows**다. GitHub가 제공하는 Ubuntu VM에서 Unity 6000.0.75f1과 Windows Build Support (Mono)가 들어 있는 GameCI 이미지를 사용한다. 집 PC는 빌드 중 켜 둘 필요가 없다.

## 1. 저장소에 처음 올리기

GitHub **Code** 탭의 `main` 최상위에 `.github/workflows/unity-windows.yml`, `Assets`, `Packages`, `ProjectSettings`, `Tools`가 이미 있으면 2번으로 간다.

1. 상용 소스 공개 여부를 결정한다. 공개 저장소의 소스와 실행 로그는 공개되고 읽기 권한이 있는 로그인 사용자는 빌드도 받을 수 있다. 기존 빈 저장소를 비공개로 전환하려면 **Settings → General → Danger Zone → Change repository visibility → Change visibility → Make private**에서 GitHub의 확인 절차를 마치고 상단 **Private** 표시를 확인한다.
2. [GitHub Desktop](https://desktop.github.com/)에 로그인한다. **File → Clone repository… → URL**에서 자신의 빈 저장소 URL을 입력하고 새 폴더에 **Clone**한다. 이 프로젝트의 기존 주소는 `https://github.com/kohjun/who-put-that-there-.git`이다.
3. ZIP의 압축을 풀고 `WhoPutThatThere` **안의 모든 파일과 폴더**를 방금 복제한 폴더 바로 아래에 복사한다. 탐색기 **보기 → 표시 → 숨긴 항목**을 켜고 `.github`, `.gitattributes`, `.gitignore`도 포함한다. 복제한 폴더의 `.git`은 그대로 둔다. `WhoPutThatThere/Assets`처럼 한 단계 더 중첩되면 워크플로를 찾지 못한다.
4. GitHub Desktop의 **Changes**에서 위 파일, `Tools/CI/Checks.csproj`, `Tools/CI/packages.lock.json`을 확인한다. `.ulf`, `.alf`, 계정 정보, `Library`, `Builds`는 포함하면 안 된다. 현재 브랜치를 `main`으로 맞춘 뒤 **Summary**에 첫 커밋 설명을 쓰고 **Commit to main** 다음 **Publish branch** 또는 **Push origin**을 누른다.
5. GitHub **Code** 탭에서 `.github/workflows/unity-windows.yml`을 확인한다. 첫 push 때 Unity 인증 항목이 모두 비어 있으면 독립 검사만 실행된다. 계정 등록 후 4번 절차로 전체 실행을 시작한다.

## 2. Actions 허용 및 비용 확인

- [저장소 Settings → Actions → General](https://github.com/kohjun/who-put-that-there-/settings/actions)에서 **Actions permissions**를 확인한다. 기본 설정으로 액션을 실행할 수 있으면 그대로 둔다. 조직이 선별 허용을 사용한다면 GitHub 소유 액션인 `actions/checkout`, `actions/setup-dotnet`, `actions/upload-artifact`와 워크플로에 고정한 `game-ci/unity-builder`, `game-ci/unity-test-runner`를 허용한다. 조직 정책이 막으면 관리자 확인이 필요하다.
- **Workflow permissions**는 **Read repository contents and packages permissions**로 충분하다. 별도 GitHub 토큰과 PR 쓰기 권한은 필요 없다. 포크 PR에 비밀 값 전송을 허용하지 않는다. 워크플로와 게임 코드를 신뢰하는 사람에게만 쓰기 권한을 준다. 다른 사람의 변경을 `main`으로 병합하기 전에 실행 코드와 워크플로도 검토한다.
- 비공개 저장소는 계정의 Actions 실행 시간과 아티팩트 저장량을 사용한다. 계정 **Settings → Billing and licensing → Usage**와 **Budgets and alerts**에서 잔여량과 한도를 확인한다. Windows 작업은 실행당 최대 90분, 독립 검사는 최대 15분이다. 기본 보관 기간은 7일이다.

## 3. Unity 인증을 GitHub에 한 번 등록하기

[GameCI 공식 활성화 절차](https://game.ci/docs/github/activation/)에 따라 본인 계정과 사용 조건에 맞는 한 가지 방식을 고른다. Unity 로그인 정보는 GitHub의 **Repository secrets**에서만 입력한다. 채팅, 코드, 커밋, Issues, Variables, 수동 실행 입력란에 남기지 않는다.

### Unity Personal을 쓸 때

1. [Unity Hub](https://unity.com/download)에 Unity ID로 로그인한다. **톱니바퀴 Preferences → Licenses → Add → Get a free personal license**를 선택하고 약관과 계정 자격을 확인한다. 이미 목록에 Personal이 있어도 파일이 없다면 Add 절차를 확인한다. 클라우드 빌드만을 위해 로컬 Editor나 Windows 모듈을 설치할 필요는 없다.
2. Windows에서 **Win + R**을 눌러 `%ProgramData%\Unity`를 연다. `Unity_lic.ulf`를 메모장으로 열고 **Ctrl+A → Ctrl+C**로 XML 전체를 복사한다. macOS는 `/Library/Application Support/Unity/Unity_lic.ulf`, Linux는 `~/.local/share/unity3d/Unity/Unity_lic.ulf` 경로다. 경로, 파일명, Base64로 변환한 문자열을 붙이면 인증에 실패한다.
3. [저장소 Settings → Secrets and variables → Actions](https://github.com/kohjun/who-put-that-there-/settings/secrets/actions)에서 **Secrets → Repository secrets → New repository secret**을 누른다. 아래 표의 이름을 **Name**, 값을 **Secret**에 입력하고 **Add secret**을 각각 누른다. 일반 텍스트 변수인 **Variables**에는 등록하지 않는다.

| Name | Personal | 시리얼을 사용하는 Pro |
| --- | --- | --- |
| `UNITY_LICENSE` | 방금 복사한 .ulf 전체 | 등록하지 않음 |
| `UNITY_EMAIL` | 해당 Unity ID의 로그인 이메일 | 시리얼에 할당된 Unity ID의 로그인 이메일 |
| `UNITY_PASSWORD` | 같은 Unity 계정의 비밀번호 | 같은 Unity 계정의 비밀번호 |
| `UNITY_SERIAL` | 등록하지 않음 | 할당받은 Unity 시리얼 |

4. Personal은 위 세 항목을 등록한 뒤 GameCI 안내에 따라 Hub에서 로그아웃해 로컬 사용 좌석을 반환한다. 작업 중인 프로젝트를 먼저 저장하고 에디터를 닫는다. 인증 파일을 복사한 클립보드도 비운다. 계정 정책이 자동 로그인을 제한하면 관리자 또는 Unity 지원에 확인한다. 보안 설정을 낮추지 않는다.

### Pro 시리얼을 쓸 때

[Unity 구독 관리](https://id.unity.com/en/subscriptions)에서 사용 자격과 할당된 시리얼을 확인하고 표의 Pro 열 세 항목만 등록한다. 로컬에서 해당 좌석을 점유 중이면 **Unity Hub → Preferences → Licenses → 해당 라이선스 → Return license**로 먼저 반환한다. Personal과 Pro 방식을 바꿀 때는 이전 방식의 Secret을 지운다. 별도 라이선스 서버는 이 구성의 대상에서 제외했다.

## 인터넷용 ZIP 만들기

이미 Unity 라이선스 등록과 로컬 빌드에 성공한 경우 아래 절차만 추가한다. Unity Cloud의 **Project ID**는 게임에 들어가는 공개 식별자다. 계정 비밀번호, API 키, 서비스 계정 정보, 조직 ID, 프로젝트 이름, Relay의 임시 방 코드를 여기에 넣지 않는다.

1. 소유자가 [Unity Cloud](https://cloud.unity.com/)에 로그인한다. 조직을 선택하고 **Projects → New project**에서 `WhoPutThatThere`를 만들거나 기존 게임 프로젝트를 연다. **Project settings**의 **Project ID**를 복사한다. 하이픈을 포함한 UUID 형식이다. 조직 선택과 이용 약관, 해당 프로젝트의 연령·개인정보 관련 질문은 소유자가 직접 판단한다.
2. 같은 프로젝트에서 **Products → Gaming Services → Multiplayer → Relay**를 열고 **Get started** 또는 **Set up Relay**가 나타나면 사용 조건과 비용을 확인하고 시작한다. [Relay 대시보드](https://dashboard.unity3d.com/relay)에서도 프로젝트를 선택할 수 있다. **Gaming Services → Authentication**에서 기본 환경을 확인한다. 게임은 익명 로그인으로 연결하므로 외부 로그인 제공자나 Steam 키를 추가할 필요가 없다.
3. [GitHub의 Actions 변수](https://github.com/kohjun/who-put-that-there-/settings/variables/actions)에서 **Settings → Secrets and variables → Actions → Variables → New repository variable**을 누른다. **Name**에 `UNITY_PROJECT_ID`, **Value**에 복사한 Project ID를 넣고 **Add variable**을 누른다. 입력란이 **Name / Secret**이면 **Variables** 탭으로 옮긴다. 기존 라이선스 Secrets는 유지한다.
4. [Unity Windows](https://github.com/kohjun/who-put-that-there-/actions/workflows/unity-windows.yml)에서 **Run workflow → main**을 선택하고 **Windows x64 빌드** 체크를 유지한다. 변수를 저장했다면 Project ID 입력란은 비워 둔다. 한 번만 사용할 때는 3단계를 생략하고 수동 실행의 **이번 빌드만 사용할 공개 Unity Cloud Project ID**에 UUID를 넣을 수 있다. 이 입력이 저장된 변수보다 우선한다. **Run workflow**를 누른다. 변수 등록으로 기존 ZIP이 바뀌거나 빌드가 자동 실행되지는 않는다.
5. 성공한 실행의 **Summary → Artifacts**에서 `WhoPutThatThere-Windows-x64-UGS-…`를 내려받는다. ZIP 전체를 친구에게 전달하고 양쪽 모두 압축을 푼다. 방장이 **멀티플레이 → 인터넷 → 닉네임과 색상 → 인터넷 방 만들기 → 맵 선택 → 코드 복사**를 누른다. 친구는 **인터넷 → 닉네임과 색상 → 붙여넣기 → 코드로 참가 → 준비**를 누른다. 이후 방장이 **3라운드 대전**을 시작한다. 시작 전에 **대전 설정**을 바꾸면 참가자가 다시 준비해야 한다.

ID를 비우면 `-Local-` 빌드로 구분된다. UUID 형식이나 Unity 에디터와 최종 Windows 설정이 일치하지 않으면 배포가 중단된다. `-UGS-` 표시는 지정한 ID가 포함됐다는 뜻이다. 해당 프로젝트의 소유권이나 Relay 이용 권한은 로그인과 방 생성으로 별도 확인한다. 실제 플레이어가 인터넷 버튼을 누를 때 UGS 요청이 발생한다.

## 4. 실행하고 결과 받기

1. [GitHub Actions](https://github.com/kohjun/who-put-that-there-/actions)에서 왼쪽 **Unity Windows → Run workflow**를 연다. **Branch**에서 **main**을 선택한다. **Unity 테스트 통과 후 Windows x64 빌드** 체크를 유지하고 초록색 **Run workflow**를 누른다. 체크를 해제하면 Unity 테스트까지만 실행한다. Secrets 변경만으로 새 실행이 시작되지는 않는다.
2. 새 실행을 열어 **C# 및 로컬 멀티플레이 검사**와 **Unity 테스트 및 Windows x64** 두 작업을 확인한다. 회색으로 건너뛴 작업은 통과 건수에 넣지 않는다. Unity는 생성된 작업 폴더에서 Setup Project와 내부 Validate Project를 실행한다. 씬이나 프리팹을 미리 만들 필요가 없다.
3. 실행 **Summary → Artifacts**에서 `Unity-Tests-실행번호-시도번호`에 해당하는 결과 XML과 `WhoPutThatThere-Windows-x64-Local-…` 또는 `WhoPutThatThere-Windows-x64-UGS-…`를 내려받는다. 게임 ZIP은 **압축 풀기**로 모두 해제하고 **WhoPutThatThere.exe**를 실행한다. `UnityPlayer.dll`, `WhoPutThatThere_Data`, `MonoBleedingEdge`, 폰트 고지는 함께 보관한다.
4. 같은 버전으로 Windows에서 직접 한글, 입력, 3D 화면, 소리, 실행 종료와 두 창 접속을 확인한다. 현재 제공되는 빌드는 코드 서명과 Steam 배포 전 시험용이다. [SETUP.md](SETUP.md)의 UGS 연결을 적용한 프로젝트 설정이 빌드에 들어가야 인터넷 대전이 가능하다. 로컬 방은 UGS가 필요 없다.

| 이벤트 | 실행 범위 |
| --- | --- |
| `main` 대상 PR | Unity 인증 없이 .NET 8, NUnit, TCP, 검증 도구 테스트 |
| `main` push · 등록 전 | 독립 검사만 실행하고 Summary에 Unity 미실행을 표시 |
| `main` push · 등록 후 | 독립 검사 → Unity 컴파일·프로젝트 생성 → PlayMode 및 EditMode → Windows x64 ZIP |
| 수동 실행 | `main`만 허용. 인증이 없거나 불완전하면 오류로 중단. Windows 빌드는 체크박스로 선택 |

자동 검사에서는 일반 TCP 방과 모의 대전을 실행한다. [Toxiproxy 지연 시험](SETUP.md#toxiproxy로-로컬-tcp-지연-재현)과 [Relay 두 창 지연 시험](SETUP.md#relay-지연과-손실-시험)은 개발자가 별도 실행한다. UGS ZIP 생성 성공은 지정한 프로젝트 ID가 포함됐음을 뜻한다. 실제 인터넷 대전 결과는 별도로 기록한다.

## 5. 실행이 실패하면

- **Unity Windows가 안 보임** — 기본 브랜치 `main`의 최상위 경로, Actions 허용 정책과 첫 push 성공 여부를 확인한다. GitHub 웹 업로드에서 숨긴 폴더가 빠질 수 있다.
- **인증 오류 / 198 / No valid Unity Editor license** — Secrets가 통합 이름 그대로 3개인지, 해당 계정의 .ulf 전체 또는 Pro 시리얼인지 확인한다. 사용 중인 좌석과 조직의 인증 정책을 확인한다. 정상 종료 때 GameCI가 반환을 요청한다. 실행을 강제 취소한 후에는 좌석 상태를 확인한다.
- **이미지 다운로드 실패** — Docker Hub 요청 제한, 네트워크 또는 디스크 용량을 확인한다. 임시 제한이 해제되면 실행 화면 **Re-run jobs → Re-run failed jobs**를 누른다. 버전을 바꿀 때는 이미지 해시도 함께 갱신한다.
- **컴파일 / 패키지 오류** — 처음 빨간색으로 표시된 단계에서 첫 `error CS`나 UPM 오류를 찾는다. GitHub VM의 패키지 복원은 로컬 Library에 의존하지 않는다.
- **테스트 실패 / Windows ZIP 누락** — 실행 로그 및 생성된 XML에서 실패 항목을 찾는다. 결과 누락, 0건, 건너뜀, 모드가 다른 어셈블리, 잘못된 x64 파일과 필수 DLL 누락은 빌드를 차단한다. 첫 단계가 중단되면 결과 XML이 생기지 않을 수 있다. 빌드가 꺼진 수동 실행도 확인한다.
- **민감한 정보** — 로그를 공유하기 전에 계정 정보, 시리얼과 토큰을 가린다. 값이 노출되면 즉시 교체하고 이전 실행 로그와 산출물 접근 범위를 확인한다.

로컬에서 GitHub의 첫 작업을 재현하려면 Linux, .NET 8 SDK, Python 3.9 이상이 있는 환경의 프로젝트 루트에서 `bash Tools/CI/checks.sh`를 실행한다. Windows 에디터로 전체 검증하는 기존 `VerifyWindows.cmd` 사용법은 [SETUP.md](SETUP.md)에 있다.
