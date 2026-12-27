# Who Put That There? 실행 안내

온라인 대전을 시작하려면 먼저 [처음 열기](#처음-열기)를 마친 뒤 [친구와 인터넷으로 플레이하기](#친구와-인터넷으로-플레이하기)로 이동한다. 계정 연결을 미뤄도 **Run Local Pair → F3 → 참가자 준비 → 방장 5라운드 대전**으로 같은 PC에서 대전 규칙을 확인할 수 있다.

## GitHub에서 자동으로 컴파일·테스트·Windows 빌드하기

[GitHub Actions 설정 안내](GITHUB_ACTIONS.md)를 따라 프로젝트를 main에 올리고 Unity 계정용 Repository secrets 3개를 직접 등록한다. **Actions → Unity Windows → Run workflow → main**에서 Windows 빌드 체크 후 실행한다. 이후 main에 push하면 전체 과정이 자동으로 진행된다. 인증 항목을 하나도 등록하지 않은 push와 PR은 독립 검사만 수행한다. 인터넷 방을 시험하려면 아래의 UGS 연결도 별도로 확인한다.

## 기존 프로젝트를 업데이트할 때

이 압축본은 Unity 소스 프로젝트다. 씬과 프리팹은 첫 Setup 때 만들며 실행 파일은 빌드 후에 생긴다. 0.8.4는 0.8.3과 통신 형식이 같지만 준비·퇴장·정산 처리가 변경됐다. 0.8.2까지의 빌드와는 통신 형식도 다르다. 소스를 갱신하고 **Tools → Who Put That There? → Setup Project**를 한 번 더 실행한다. 이때 기존 씬과 프리팹은 보존하고 누락된 장치 프리팹 6개, 정의 파일 6개와 MatchSettings를 만든다. 모든 참가자는 같은 새 빌드를 사용한다. 새 맵 표식과 증기 장식은 새로 생성한 맵에서 볼 수 있다. 기존 맵을 보존하면서 비교하려면 압축본을 별도 폴더에 푼다.

## 장치 설치를 두 창에서 바로 시험하기

1. 같은 PC의 활성화된 **Unity 6000.0.75f1**에서 아래 **처음 열기** 1~4번을 진행한다. **Tools → Who Put That There? → Setup Project**가 만든 SkyFactory 씬만 열고 저장한다. Play가 꺼져 있는지 확인한다.
2. **Tools → Who Put That There? → Run Device Pair**를 누른다. 참가자용 빌드 생성 후 에디터가 자동으로 Play에 들어가고 참가자 창이 열린다. 로컬 TCP이며 UGS와 참가 코드가 필요 없다. 참가자 빌드가 정상 실행됐지만 자동 시작이 늦어지면 대기실에서 참가자가 **E**로 준비한 뒤 방장이 **연습 레이스**를 클릭한다.
3. 두 창 모두 개인별 무작위 카드 세 장이 뜬다. 선택과 설치에 **두 창이 같은 30초**를 쓴다. 한 창에서 먼저 설치한 뒤 **Alt+Tab**으로 다른 창에 넘어가 설치한다. 시간을 놓쳐도 연습은 시작된다. 방장 **F3** → 참가자 **E** → 방장 **연습 레이스**로 다시 시도할 수 있다.
4. **1·2·3** 또는 카드 클릭으로 고르고 녹색 미리보기에서 좌클릭한다. 포털은 입구와 출구를 모두 클릭한다. 처음에는 넓은 분기 광장 위에 망치나 점프 발판을, 바닥이 없는 틈에는 가짜 바닥이나 움직이는 발판을 놓기 쉽다. 자세한 조작은 아래 **장치 설치와 5라운드 대전**에 있다.
5. 상대 창에서 설치 위치와 방향을 비교하고 각자 자기 장치도 밟아 본다. 최근 장치와 설치자가 왼쪽에 표시된다. 연습 중에는 **T**로 출발점으로 돌아올 수 있다. 라운드가 바뀌어도 장치가 남는지 확인하려면 대기실에서 **5라운드 대전**을 선택한다.

## 장치 없이 두 창에서 이동 확인하기

Unity 6000.0.75f1을 활성화한 PC에서 아래 **처음 열기** 1~4번까지 진행한다. SkyFactory 씬만 열어 저장한 뒤, Play를 멈춘 상태에서 **Tools → Who Put That There? → Run Local Pair**를 누른다. 참가자용 빌드를 새로 만들고 에디터를 Play로 전환한다. 자동 실행 경로의 실제 두 창 검증은 아직 남아 있다.

- 에디터의 **Game** 창은 주황색 **호스트**, 별도로 열리는 960×540 창은 하늘색 **클라이언트**다. 처음 한 번만 참가와 준비를 자동 처리하고 장치가 없는 Sky Factory에서 연습을 시작한다. 로컬 접속에는 UGS 연결과 포트 입력이 필요 없다.
- 두 창을 나란히 놓는다. 호스트 창 안을 클릭해 **W + Space**로 전진·점프하고 다른 쪽에서 주황색 로봇과 이름표를 본다. **Alt+Tab**으로 참가자 창을 선택하고 클릭한다. **D + 왼쪽 Ctrl**로 다이빙하고 호스트 쪽에서 하늘색 로봇의 이동을 확인한다. 카메라는 선택한 창의 마우스로만 돌린다.
- **T**로 자기 출발점에 복귀한다. 호스트의 **F3**으로 모두 대기실에 돌려보낸다. 이후에는 참가자가 **E**로 준비하고 방장이 **장치 없이 연습**, **연습 레이스** 또는 **5라운드 대전**을 직접 고른다.
- 두 창을 끝낼 때는 참가자 창을 닫고 에디터 상단의 **▶ Play**를 다시 누른다. 에디터를 먼저 멈추면 참가자의 방 연결만 종료되고 별도 창은 남는다.
- 다른 운영체제용 빌드 프로필이 선택돼 있으면 **File → Build Profiles → 이 PC의 플랫폼 → Switch Platform**을 누른다. 자동 준비를 기다리는 45초가 지나면 대기실에서 직접 시작할 수 있다. 자동 실행에 실패하면 **Window → General → Console** 확인 후 아래 수동 연결 절차를 사용한다.

## 처음 열기

1. 압축본이라면 먼저 압축을 푼다. Unity Hub의 **Installs → Install Editor**에서 **Unity 6.0 LTS 6000.0.75f1**을 설치한다. 목록에 없으면 **Archive → Download archive**에서 해당 버전의 **Unity Hub** 링크를 사용한다. Hub에 로그인한 뒤 **Preferences → Licenses**에서 유효한 라이선스를 확인한다. 개인 사용 조건을 충족하면 **Add → Get a free personal license**를 선택할 수 있다.
2. **Projects → Add → Add project from disk**를 누른다. 버전에 따라 버튼은 **Open**으로 표시된다. `Assets`, `Packages`, `ProjectSettings`가 나란히 보이는 폴더를 선택한다. 새 템플릿 프로젝트를 만들거나 Assets만 따로 열 필요가 없다.
3. 프로젝트를 열고 최초 패키지 다운로드와 C# 컴파일을 기다린다. 처음에 빈 씬이 보여도 정상이다. 메뉴가 나타나지 않으면 **Window → General → Console**에서 빨간 오류를 먼저 확인한다.
4. 재생을 중지한 상태에서 **Tools → Who Put That There? → Setup Project**를 누른다. 편집 중인 다른 씬을 저장할지 물으면 필요한 작업을 먼저 저장한다. URP 리소스, 색상별 머티리얼, 태엽 로봇과 공장 프리팹, 조명, 카메라, HUD가 연결된 연습 씬과 빌드 목록이 준비된다. Inspector에서 직접 참조를 끌어다 놓을 필요가 없다.
5. **Console**에서 ‘Sky Factory 설정 검사 통과’를 확인한다. 상단 중앙 **▶ Play**를 누르고 **Game** 탭 안을 클릭한다. 캐릭터가 멈춰 있으면 마우스 커서를 다시 잡은 뒤 W를 누른다.
6. 다음부터는 **Tools → Who Put That There? → Open Test Scene** 또는 Project 창의 `Assets/_Project/Scenes/SkyFactory.unity`를 연 뒤 Play를 누른다.

## Windows에서 검사와 빌드를 한 번에 실행하기

1. 위의 Unity Hub 설치와 라이선스 활성화를 마친다. **File → Build Profiles → Windows**에서 x64 대상이 사용 가능한지 확인한다. 필요하면 **Switch Platform**을 누른다. 모듈이 없으면 Unity Hub의 **Installs → 6000.0.75f1 옆 톱니바퀴 → Add modules**에서 필요한 Windows 빌드 지원을 추가한다.
2. 이 프로젝트의 작업을 저장하고 Unity 에디터를 닫는다. 파일 탐색기에서 `Assets`와 같은 위치의 **VerifyWindows.cmd**를 두 번 클릭한다. Windows의 기본 Unity Hub 설치 경로를 사용한다. 에디터 위치가 다르면 해당 폴더에서 PowerShell을 열고 `.\Tools\VerifyWindows.ps1 -UnityPath "D:\Unity\6000.0.75f1\Editor\Unity.exe"`의 경로를 바꿔 실행한다. 테스트만 실행하려면 끝에 `-SkipBuild`를 추가한다.
3. Setup 두 번 → Validate → EditMode → PlayMode → Windows x64 빌드 순이다. 실패하면 이후 단계를 중지한다. `TestResults/날짜_시간/`에서 해당 단계의 로그와 테스트 XML을 확인한다. 198은 **Unity Hub → Preferences → Licenses**에서 활성화 상태를 확인해야 하는 오류다.
4. 성공하면 `Builds/Windows64_날짜_시간/WhoPutThatThere.exe`를 실행한다. 폴더의 DLL과 데이터 폴더를 함께 유지한다. **혼자 연습**으로 시작하거나 **멀티플레이**로 방에 들어간다. 인터넷용 빌드는 아래 UGS 연결 후 다시 만든다.

PowerShell 실행 정책이 스크립트를 차단하면 에디터 메뉴로 같은 검사를 진행할 수 있다. **Tools → Who Put That There? → Setup Project** 두 번 → **Validate Project** → **Window → General → Test Runner**에서 **EditMode**와 **PlayMode** 각각 **Run All** → **Tools → Who Put That There? → Build Windows x64** 순서다. 이 클라우드에서는 실제 Windows 빌드를 실행하지 못했다.

## 조작

| 입력 | 기능 |
| --- | --- |
| W A S D | 카메라 수평 방향 기준 이동 |
| 마우스 | 3인칭 시점 회전 |
| Space | 점프. 착지 직전 입력과 발판 끝을 조금 지난 입력도 허용 |
| 왼쪽 Shift 누르기 | 달리기 |
| 왼쪽 Ctrl | 지상 또는 공중에서 한 번 다이빙. 직후 회복 시간 적용 |
| T | 출발점으로 복귀하고 현재 기록 초기화. 세션 최고 기록 유지 |
| F2 | 혼자 연습에서 멀티플레이 메뉴 열기 |
| E | 대기실에서 참가자 준비 또는 취소. 설치 중에는 시점 회전 |
| Esc | 혼자 연습은 일시정지, 멀티 레이스는 시간과 물리가 계속 진행되는 메뉴. 설치 중에는 취소 |
| 좌클릭 | 포커스를 잃은 뒤 조작을 다시 시작. 설치 중에는 확정 |

**Esc → 설정 → 저장하고 적용**으로 마우스 감도, 카메라 상하 반전, 효과음 크기를 저장한다. PC 빌드에서는 해상도와 전체 화면도 바꿀 수 있다. **계속하기**로 복귀한다. 빌드에서 **게임 종료**를 누르면 확인 화면이 열린다. 에디터에서는 상단 **▶ Play**를 다시 눌러 종료한다.

주황색 화살표를 따라 노란 띠 직전에서 점프한다. 첫 연습은 Shift 없이 걷는 속도로도 가능하도록 설계했다. 분기점 왼쪽 민트 발판을 따라가면 분기 안에서는 뛰어넘을 틈이 없다. 합류 후 가운데로 돌아와 마지막 두 틈을 넘어 체크무늬 결승선을 통과한다. 추락하면 자동으로 출발점에서 재개한다.

## 생성 도구와 조정

| 메뉴 | 동작 |
| --- | --- |
| Setup Project | 없는 에셋만 생성하고 테스트 씬 열기·등록·검사를 수행한다. |
| Generate Test Map | SkyFactory 맵 프리팹이 없으면 만들고 Project 창에서 선택한다. |
| Generate Device Prefabs | 누락된 장치와 프리뷰 머티리얼, 정의 에셋을 생성한다. |
| Validate Project | 입력 모드, URP, 씬 등록, 필수 컴포넌트와 참조, 폰트, 머티리얼을 확인한다. |
| Open Test Scene | 생성한 연습 씬을 연다. |
| Check Online Setup | Unity Cloud 프로젝트 ID 형식과 게임 설정을 검사한다. 연결이 없으면 Services 열기를 제공한다. |
| Run Online Pair | 같은 PC에서 에디터와 참가자 빌드의 인터넷 탭을 연다. 방 만들기와 참가 버튼은 직접 누른다. |
| Run Device Pair | 같은 PC에서 두 창을 자동으로 연결하고 개인별 카드 세 장과 장치 설치로 연습을 시작한다. |
| Run Local Pair | 에디터에서 방을 열고 같은 소스로 빌드한 참가자 창 하나를 띄워 장치 없이 연습한다. |
| Build Local Player | 두 번째 창으로 실행할 데스크톱 플레이어를 만든다. |
| Build Windows x64 | 활성 Windows x64 대상으로 빌드하고 실행 파일, UnityPlayer.dll, 데이터 폴더를 확인한다. |

기존 에셋은 재생성으로 덮어쓰지 않는다. 생성 코드 수정 후 기존 맵을 바꾸려면 먼저 사용자 편집과 .meta를 보존하고 별도 복사본에서 마이그레이션을 검토한다.

- **Hierarchy → WhoPutThatThereRunner → Player Motor**에서 이동 속도, 가속·감속, 중력, 점프 높이, 점프 허용 시간, 다이빙과 회복을 조절한다. 기본 걷기 5.8m/s, 달리기 8.6m/s, 점프 높이 1.75m다.
- **RaceCamera → Race Camera**의 Sensitivity, Distance, Min Pitch, Max Pitch로 시점을 조절한다.
- **SkyFactory → Race Course → Fall Y**는 추락 높이이며 기본값은 -9다. **SoloTrial → Trial Hud → Hud Scale**로 UI 크기를 조절한다. Play 중 Inspector에서 바꾼 값은 종료하면 사라진다.

- **Project → Assets → _Project → ScriptableObjects → Resources → Devices**에서 각 장치 에셋의 Spec을 조절한다. Width/Depth는 가로·세로, Travel/Speed는 왕복 거리와 속도, Arm Length/Angular Speed는 회전 반경과 초당 각도다. 각속도를 음수로 두면 역회전한다. Force/Lift는 수평·수직 속도, Stun/Cooldown은 기절·재발동 시간, Delay/Restore는 붕괴 지연·복구 시간, Steering/Braking은 얼음의 방향 전환·제동 배율이다.
- 같은 Resources의 **MatchSettings → Scores**에서 순위별 점수, 실패 점수, 함정 보너스와 상한, 선두·유일 완주 보너스, 자폭 감점, Credit Seconds를 바꾼다. 방장 값을 사용한다.

## 패키지·폰트·외부 서비스

`Packages/manifest.json`에서 URP 17.0.4, Test Framework 1.6.0, Multiplayer Services 1.1.0, Authentication 3.6.1, Services Core 1.16.0, Collections 2.6.5, Unity Transport 2.7.5와 기본 물리·오디오·IMGUI·UI 모듈을 요청한다. Unity 6.0의 패키지 버전은 실제 Editor가 해석한 결과를 **Window → Package Manager → In Project**에서 확인한다. 최초 복원 시 인터넷이 필요할 수 있다. 이 저장소에는 아직 에디터가 생성한 packages-lock.json이 없다.

기존 프로젝트의 Cinemachine 설치가 없어 충돌 거리와 리스폰 스냅을 직접 처리하는 RaceCamera를 사용한다. **Edit → Project Settings → Player → Other Settings → Configuration → Active Input Handling**은 **Input Manager (Old)** 또는 **Both**가 필요하다. 입력 관련 오류가 있을 때만 변경 후 재시작한다. 마우스 축은 ProjectSettings/InputManager.asset에 포함했다.

한글 폰트는 `Assets/_Project/Art/Fonts/NotoSansKR_Bold.ttf`에 포함했다. @expo-google-fonts/noto-sans-kr 0.4.4의 700 Bold 원본과 SIL OFL 1.1 전문(OFL.txt)이다. 글자가 깨지면 Project 창에서 해당 폰트를 선택해 **Inspector → Font Size / Character → Dynamic**, **Include Font Data**와 SoloTrial의 Trial Hud → Font 참조를 확인한다.

## 확인 순서

1. Setup을 두 번 실행해 Hierarchy에 로봇, 카메라, 맵, SoloTrial이 하나씩이고 씬 목록에 중복이 없는지 확인한다. Console 오류가 없어야 한다.
2. **Window → General → Test Runner**에서 **EditMode → Run All**, 이후 **PlayMode → Run All**을 실행한다. 생성한 에셋을 사용하는 테스트가 있으므로 Setup을 먼저 실행한다. 현재 소스 기준 EditMode 164건, PlayMode 56건이다. 이는 작성된 테스트 수다. 실제 실행 결과는 Test Runner 또는 XML에서 확인한다.
3. Game 뷰에서 달리기와 공중 다이빙, 추락 후 시간 유지, 세 갈래 완주, T 재시작, 시점과 한글 표시를 확인한다. 16:9 및 좁은 해상도를 확인하고 Esc 메뉴에서 설정을 바꾼 뒤 재시작해 저장 여부를 확인한다. 효과음과 낙하·완주 연출을 확인한다.
4. 첫 실행 후 에셋과 설정의 Git 변경을 확인한다. 에디터로 실제 검증한 씬·프리팹·머티리얼, 해당 .meta와 패키지 잠금 파일을 보존한다.

### 0.8.4 수정 사항 확인

- **Tools → Who Put That There? → Setup Project** 후 **Validate Project**를 실행한다. 실패하면 **Window → General → Console**에서 맨 처음 발생한 빨간 오류를 선택해 파일명, 오류 코드, 호출 스택을 확인한다. 에디터가 뜨기 전에 198로 종료되면 Hub의 **Preferences → Licenses**에서 활성화를 먼저 확인한다.
- **Renderer List** 오류는 **Edit → Project Settings → Quality**의 현재 단계에 지정된 렌더 파이프라인이나 **Graphics**의 기본 파이프라인 에셋을 선택해 검사한다. Inspector의 기본 Renderer List 항목이 비어 있는지 확인한다. 기존 자산은 자동 덮어쓰기하지 않는다.
- **Open Test Scene**으로 들어가 Hierarchy의 **SoloTrial** 한 곳에 **Solo Trial**과 **Trial Hud**가 있는지 확인한다. 로봇에는 활성화된 **Character Controller**, **Player Motor**, **Local Player Input**이 있어야 한다. 장치 프리팹 원본에는 발판용 Collider를 미리 붙이지 않는다.
- **Play**로 가장자리에서 다이빙하며 결승을 통과한다. 완주 뒤 수평으로 계속 미끄러지지 않고 기록이 남아야 한다. **Run Local Pair**에서는 참가자가 T를 누를 때 카메라가 즉시 한 번만 복귀하는지 본다. **Run Device Pair**에서 설치 도중 방장이 F3을 누르면 3인칭 시점으로 돌아와야 한다.
- 세 창으로 대전할 때는 방장 외 두 참가자를 준비시킨다. 1등이 완주 직후 방을 나가고 한 명만 추가로 완주하면 그 주자는 기본 80점에 단독 보너스 0점이다. 별도 라운드에서 함정에 맞고 유효 시간 내 추락한 주자가 나가도 남은 설치자에게 기본 함정 점수 20점이 남는지 확인한다. 나머지 한 명이 정산 전에 계속 달려야 확인할 수 있다.

## 같은 PC에서 Host와 Client 수동 실행하기

Unity Editor 한 창과 같은 프로젝트에서 만든 데스크톱 빌드 한 창을 사용한다. 로컬 탭에서는 Unity Gaming Services, Steam, Relay 계정, 공유기 설정이 필요 없다. 같은 Unity 프로젝트를 에디터 두 개로 동시에 열지 않는다.

### 테스트 창 준비

1. **Setup Project** 실행 후 Play를 중지하고 변경한 씬을 저장한다. 기존 씬 사용자도 이번에는 Setup Project가 필요하다. 이어서 **Validate Project**를 실행한다.
2. **File → Build Profiles**에서 이 PC의 플랫폼(Windows 64-bit, macOS 또는 Linux 64-bit)이 활성화됐는지 확인한다. 대상이 다르면 해당 플랫폼을 선택해 **Switch Platform**을 누른다. 모듈이 없다면 Hub의 **Installs → 해당 버전의 톱니바퀴 → Add modules**에서 필요한 빌드 모듈을 설치한다.
3. **Tools → Who Put That There? → Build Local Player**를 누른다. 빌드가 끝나면 열리는 폴더에서 `WhoPutThatThere.exe`(Windows), `WhoPutThatThere.app`(macOS), `WhoPutThatThere.x86_64`(Linux) 중 생성된 파일을 실행한다. 결과는 프로젝트의 `Builds/Local_날짜_시간/`에 있다. 실행 파일과 데이터 폴더는 함께 둔다.
4. Unity Editor로 돌아와 **▶ Play → Game**을 누른다. 에디터는 혼자 연습, 빌드는 타이틀 메뉴로 시작한다. 코드나 맵을 수정한 뒤에는 두 번째 창도 다시 빌드해 같은 버전으로 맞춘다.

### 2인 연결

| 순서 | 에디터 창 · Host | 빌드 창 · Client |
| --- | --- | --- |
| 1 | Game 창에서 F2 → 닉네임과 색상 선택 → 포트 7777 → **방 만들기** | 대기 |
| 2 | 대기실에 방장 표시 확인 | **멀티플레이 → 로컬** → 다른 닉네임과 색상 선택 → 같은 포트 7777 → **방 참가하기** |
| 3 | 두 닉네임과 색상 확인 | **준비** 버튼 또는 **E** 누르기 |
| 4 | **장치 없이 연습** 누르기 | 설치 없이 바로 시작 |
| 5 | W로 움직인 뒤 Space로 점프 | 상대 이름표와 점프 확인 |
| 6 | 상대방의 이동 확인 | 창 안을 클릭하고 A 또는 D로 이동한 뒤 왼쪽 Ctrl로 다이빙 |

한 키보드는 포커스가 있는 창 하나를 조작한다. **Alt+Tab**으로 전환하고 Game 화면을 클릭한다. Esc 메뉴가 열려 있으면 **계속하기**를 누른다. 한쪽에서 메뉴를 연 채로도 다른 쪽의 레이스가 진행되는지 확인한다. 시점과 입력은 각 창의 자기 로봇만 제어한다. 게임 창 두 개를 나란히 놓으면 한쪽에서 움직이고 다른 쪽에서 표시를 확인할 수 있다. 3명 이상을 시험할 때는 방장이 출발하기 전에 같은 빌드의 참가자 창을 더 열어 대기실에 표시된 동일 포트로 들어간다. 방장 포함 16슬롯이다. 장치도 함께 시험하려면 방장이 **연습 레이스** 또는 **5라운드 대전**을 선택한 뒤 모두 카드 선택과 설치 또는 건너뛰기를 진행한다.

### 종료와 재시험

- **연습 레이스**에서 **T**는 자기 출발 칸으로 복귀한다. 추락으로 복귀하면 추락 수가 올라가며 결승선 통과 시 호스트가 부여한 순위가 나타난다.
- 방장이 **F3**을 누르면 전원이 대기실로 돌아간다. 참가자가 다시 **준비**를 누르고 방장이 원하는 경기 버튼을 누른다.
- 레이스에서 **F2**를 누르면 해당 창이 방을 나간다. 방장이 나가면 방이 종료된다. 대기실에서는 **방 나가기**를 사용한다. **혼자 연습**으로 돌아가 기존 T 재시작과 시간 기록도 확인한다.
- 두 명 중 참가자가 나가면 방장은 대기실로 돌아간다. 같은 포트로 다시 참가할 수 있다. 세 명 이상에서 한 명이 나가도 두 명 이상 남으면 레이스를 계속한다.
- 접속에 실패하면 두 창이 같은 PC에 있는지, 방장이 대기실에 있는지, 포트 번호가 같은지 확인한다. 이미 사용 중인 포트라면 양쪽을 7778 등 동일한 빈 포트로 바꾼다. 1024~65535 범위를 지원한다. 테스트 중 에디터의 **Pause** 버튼이나 중단점으로 한쪽 처리를 오래 멈추면 연결이 종료될 수 있다.

## 친구와 인터넷으로 플레이하기

### 프로젝트 소유자가 한 번 설정할 항목

1. **Setup Project**를 마치고 Play를 중지한다. Unity Hub와 Editor에서 프로젝트 관리 권한이 있는 Unity 계정에 로그인한다. **Edit → Project Settings → Services**에서 Unity Cloud 프로젝트 연결 상태와 조직을 확인한다. 이미 연결됐다면 같은 프로젝트를 사용한다.
2. 아직 연결되지 않았다면 **Use an existing Unity project ID**를 선택하고 **Organization → Project → Link project ID**로 기존 프로젝트에 연결한다. 새 프로젝트가 필요하면 **Create a Unity project ID → Organization → Create project ID**로 만든다. 에디터 버전에 따라 **Services → General Settings**에 이 항목들이 있다. 연결 후 표시되는 Project ID와 대시보드의 ID가 같아야 한다.
3. [Unity Cloud](https://cloud.unity.com/)에서 해당 조직과 프로젝트를 고르고 **Products → Gaming Services → Multiplayer → Relay**를 연다. 메뉴 구성이 다르면 [Relay 대시보드](https://dashboard.unity3d.com/relay)에서 같은 프로젝트를 고른다. 처음 사용하는 프로젝트라면 **Get started** 또는 **Set up Relay**가 표시될 때 안내를 완료한다. 사용량·무료 한도·과금 조건을 확인한다.
4. **Gaming Services → Authentication** 또는 [Authentication 대시보드](https://cloud.unity3d.com/player-authentication)에서 같은 프로젝트와 기본 환경을 확인한다. 대시보드의 메뉴 명칭은 바뀔 수 있다. 이 버전은 기본 환경의 익명 로그인을 사용한다. Steam, Google 등 외부 제공자 등록이나 클라이언트에 넣을 비밀 키는 필요 없다. 게임이 대기실을 직접 관리하므로 별도의 Lobby 서비스 설정도 필요 없다.
5. **Window → Package Manager → In Project**에서 위 패키지들이 오류 없이 로드됐는지 확인한다. MPS를 사용하므로 별도의 구형 Relay SDK를 추가하지 않는다. **Tools → Who Put That There? → Check Online Setup**을 누른다. 연결이 없다고 나오면 **Services 열기**를 누르고 2단계를 확인한다. 검사가 통과해도 실제 로그인 권한, Relay 이용 가능 여부와 방화벽까지 확인한 것은 아니다.

### 같은 PC에서 실제 Relay 두 창 시험

1. **File → Build Profiles**에서 이 PC의 데스크톱 대상을 선택하고 필요하면 **Switch Platform**을 누른다. **Tools → Who Put That There? → Open Test Scene**으로 SkyFactory 씬 하나만 열고 수정 중인 작업을 저장한다. Play를 누르기 전에 **Tools → Who Put That There? → Run Online Pair**를 실행한다.
2. 참가자 빌드가 끝나면 에디터가 Play로 전환되고 별도 창이 뜬다. 양쪽에서 인터넷 탭을 연다. 참가자 창은 에디터와 다른 익명 인증 프로필을 쓴다. 이 단계에서는 아직 UGS 방을 만들지 않는다.
3. 에디터에서 **인터넷 방 만들기 → 코드 복사**, 참가자 창에서 **붙여넣기 → 코드로 참가 → 준비**를 누른다. 이때부터 실제 서비스를 사용하며 이용량이 발생할 수 있다. 두 창의 이름·색상과 준비 2/2를 확인하고 방장이 **5라운드 대전**을 누른다.
4. 시험에서는 첫 라운드에 한 명을 추락시켜 다른 창의 주자가 관전 화면에 나오는지 확인한다. 한 명만 완주하면 기본 설정에서 그 주자에게 완주 100점과 유일한 탈출 +50점이 합산된다. 2라운드에 이전 장치가 남는지, 5라운드 결과와 누적 순위가 같은지 확인한다. **다시하기**로 점수와 이전 장치가 비워지는지 본 뒤 에디터에서 F3으로 돌아간다. 재시작하려면 참가자가 다시 준비한다.

### 인터넷으로 친구에게 전달할 빌드

1. Play를 중지한다. Windows라면 **File → Build Profiles → Windows**에서 x64를 선택하고 필요하면 **Switch Platform**을 누른다. **Tools → Who Put That There? → Build Windows x64**를 실행한다. 서비스 연결 전에 만든 실행 파일은 다시 빌드한다.
2. **Builds/Windows64_날짜_시간/** 폴더 전체를 압축해 친구에게 전달한다. 양쪽 모두 압축을 풀고 DLL과 데이터 폴더가 함께 있는 위치에서 **WhoPutThatThere.exe**를 실행한다.
3. 다른 운영체제라면 연결된 동일 프로젝트에서 해당 플랫폼으로 전환하고 **Tools → Who Put That There? → Build Local Player**로 빌드한다. 플레이어는 Unity 계정이나 Hub 없이 빌드로 접속한다.

### 방 열기와 참가

- 타이틀에서 **멀티플레이**, 혼자 연습 중이면 **F2**로 들어간다. 방장은 **인터넷 → 닉네임과 색상 → 인터넷 방 만들기**를 누른다. 대기실의 **코드 복사**로 이번 방의 참가 코드를 친구에게 전달한다.
- 친구는 **멀티플레이 → 인터넷 → 닉네임과 색상**에서 참가 코드를 입력하거나 **붙여넣기**를 누른 뒤 **코드로 참가 → 준비**를 선택한다. 클립보드는 붙여넣기를 누를 때만 읽는다. 전원이 준비되면 방장이 **5라운드 대전**을 누른다. 이미 시작한 방에는 새로 입장할 수 없다.
- 접속 진행 문구가 오래 유지되면 **연결 취소**를 누른 뒤 다시 시도한다. 전체 준비 제한은 45초, 그 안에서 Relay 보안 연결 대기는 최대 15초다. 형식이 잘못된 코드를 붙여넣으면 기존 입력을 유지한다. **지우기**로 다시 입력할 수 있다. 코드는 친구에게만 공유하고 클립보드 기록과 화면 공유에 주의한다.
- 코드가 만료됐거나 방장이 종료했다면 방을 새로 만들고 새 코드를 쓴다. 연결 실패 시 Project ID, 서비스 활성화·사용량, 인터넷과 UDP/DTLS 허용 여부, 두 빌드 버전을 차례로 확인한다. 루프백 포트를 외부로 개방하지 않는다. 방장 이전과 진행 중 재접속은 지원하지 않는다.

## 장치 설치와 5라운드 대전

1. 선택부터 확정까지 총 30초다. **1 / 2 / 3** 또는 카드 클릭으로 장치를 고른다. 위치를 찾는 도중에도 숫자 키로 다른 카드로 바꿀 수 있다. 카드를 바꾸면 미확정 포털 입구도 취소된다. WASD로 이동하고 Q/E로 시점을 회전한다. 휠로 확대·축소한다. R로 장치를 90도씩 돌린다.
2. 초록색은 설치 가능, 빨간색은 불가다. 민트색 점은 주변의 유효한 칸, 노란 선은 다른 이동 발판이 이미 차지한 경로다. 망치의 회전 궤도와 점프 발판의 발사 방향도 확인한다. 0.5m 격자에 맞춰 좌클릭으로 확정한다. 우클릭 또는 Esc는 한 단계 취소한다. 포털은 입구와 출구를 차례로 클릭한다. 출구는 3m 이상 떨어지고 망치가 닿지 않는 상판에 둔다. 동시 설치 시 먼저 승인된 위치가 우선이다. 입구를 선점당했다면 안내에 따라 입구부터 다시 고른다. 쌍마다 입구와 출구의 고리 색이 같다.
3. 기본 맵에서 망치·점프 발판·얼음·포털은 중앙 분기 광장 같은 넓은 상판에서 시험한다. 움직이는 발판은 분기 광장과 첫 중앙 피스톤 사이 빈틈에서 R을 한 번 눌러 좌우로 왕복하게 놓는다. 가짜 바닥은 피스톤 사이 틈에 놓는다. 장치가 이미 있거나 설정을 바꿨다면 다른 자리를 고른다.
4. **설치 건너뛰기**를 누르거나 시간이 만료되면 장치 없이 진행한다. 모두 확정하면 조기 출발한다. 대전은 3초 후 출발하며 레이스는 최대 90초다. 설치자도 자기 장치에 영향을 받는다. 추락하면 탈락하며 T로 복귀할 수 없다.
5. 진행 중 순위는 전진 위치에 따른 추정치다. **Tab**을 누르는 동안 누적 순위를 확인한다. 탈락·완주 후 **← / →**로 관전 대상을 바꾼다. 전원 판정이 끝나면 조기 정산한다. 결과 화면에서 추락과 시간 초과, 내 완주·함정·선두·단독·자기 탈락 점수, 누적 순위를 확인한다. 7초 뒤 장치를 유지한 채 다음 라운드로 넘어간다.
6. 다섯 번째 결과 뒤 방장이 **다시하기** 또는 **대기실 복귀**를 고른다. 다시하기는 같은 방에서 장치와 점수를 지우고 1라운드부터 시작한다. 대기실로 복귀하면 참가자가 다시 준비해야 한다. 방장이 나가면 방이 닫힌다.

## 클라우드에서 확인할 수 있는 범위

현재 작업 환경에는 Linux Unity Editor를 `/workspace/Unity/6000.0.75f1/Editor/Unity`에 설치했다. 설치는 이 작업 환경에 속하며 프로젝트 압축본이나 새 환경에는 포함되지 않는다.

- 저장소 루트에서 `bash Tools/RunLogicTests.sh`를 실행하면 Unity 배포본의 Roslyn, NUnit, Mono로 순수 로직과 루프백 소켓을 검사한다. 다른 위치에 설치했다면 `UNITY_EDITOR_DATA=/설치경로/Editor/Data bash Tools/RunLogicTests.sh`를 사용한다. 이 테스트는 씬을 열지 않는다.
- `bash Tools/RunRoomSmoke.sh 2 match`에서 2를 2~16 사이 인원으로 바꿀 수 있다. 온라인 방 분기에서 서비스 할당만 시험용 식별자와 루프백 TCP로 대체한다. 준비, 카드·설치, 카운트다운, 추락·시간 초과, 항목별 정산, 5라운드 최종 순위, 다시하기와 대기실 복귀를 검사한다. 실제 UGS·Relay와 Unity 물리 검증에는 위의 두 창 시험이 필요하다.
- `bash Tools/RunRoomSmoke.sh 2 devices`는 방장과 참가자를 독립 프로세스로 실행한다. 같은 방에서 연습을 반복하며 각 슬롯이 받은 카드로 모든 장치를 한 번 이상 설치한다. 호스트 설정, 승인된 위치와 소유자, 양쪽 슬롯의 접촉 결과, 발동 틱과 자세를 비교한다. 접촉 위치는 시험용으로 지정한다.
- `bash Tools/RunRoomSmoke.sh 2`, `bash Tools/RunRoomSmoke.sh 10`, `bash Tools/RunRoomSmoke.sh 16`으로 한 PC에서 호스트와 참가자를 별도 프로세스로 실행한다. 두 프로세스에서는 자동 참가 경로를, 세 프로세스 이상에서는 수동 준비 경로를 사용한다. 각각 장치 없는 연습 30틱, 대기실 복귀와 재준비 후 다섯 라운드 동안 설치 소유권, 입력 승인과 위치, 점수와 순위를 대조한다. 테스트용 평면, 모의 좌표와 가속 시계를 사용한다.
- 실제 프로젝트 검증은 활성화된 에디터에서 수행한다. 이번 환경의 배치 모드는 라이선스 검사에서 종료 코드 198로 중지됐다. 네트워크 허용 설정만으로 라이선스가 활성화되지는 않는다. 계정 비밀번호나 라이선스를 저장소에 넣지 않는다.
