# Who Put That There? Steam 출시 준비

## 0.46 친구 대전에서 남길 기록

1. 서로 다른 PC에서 같은 버전으로 접속한다. **F9**를 켜고 첫 단체 점프 직후 **F10**으로 복사한다. 머리 위에 이름표가 없는지, 선두 세 명과 내 순위가 중복되지 않는지, 구조 대상을 구별할 수 있는지, 관전할 때 움직임이 자연스러운지 확인한다.
2. 복층 건물은 두 주자가 서로 다른 층에서 같은 가로 위치에 장치를 놓고 달린다. 위층과 아래층의 타격 대상, 점수, 복귀 위치를 대조한다.
3. **최종 결과 → 경기 분석 → 기록 복사**로 라운드별 결과를 남긴다. 회선별 보정 거리와 즉시 보인 이동을 함께 본다. 기상 연출이 점프나 달리기를 막았는지도 기록한다. 참가 코드와 사용자 정보는 공개하지 않는다.

한 머신의 자동 주행, Relay 경유 테스트와 GPU가 있는 여러 PC의 실제 대전 결과는 분리한다.

## 0.45 실기 측정

동일한 Windows PC에서 같은 맵과 해상도, 카메라, 인원수로 일반과 절약 모드를 비교한다. [F9 측정과 F10 복사](SETUP.md#프레임과-위치-보정-기록하기)를 사용한다. 급한 회전, 여러 명의 동시 피격, 리스폰 전후를 구분한다. 측정한 PC 사양과 관찰한 끊김은 따로 기록한다. 한 에디터의 소프트웨어 렌더링 결과를 최소 사양이나 Steam 권장 사양으로 쓰지 않는다.

**현재는 소스와 검토 자료만 준비한 단계다.** 플레이어 빌드, Steamworks 파트너 등록, 결제, 앱 생성, Steam 로그인, 디포 업로드, 상점 공개를 실행하지 않았다. 게임이 완성되거나 소유자가 요청할 때까지 게임 빌드를 보류한다.

- [한글·영문 상점 소개와 캡슐 이미지 4종](Tools/Steam/Store/README.md)
- [기존 플레이어 점검과 SteamPipe 미리보기 절차](Tools/Steam/README.md)
- [손으로 플레이할 때 확인할 두 PC 테스트](SETUP.md#두-pc의-에디터로-직접-대전하기)
- [자동 검사와 미검증 항목](KNOWN_ISSUES.md)

## 소유자 계정에서 할 일

1. [Steamworks 파트너 사이트](https://partner.steamgames.com/)에서 배포 권한이 있는 Steam 계정으로 로그인한다. 아직 파트너가 아니라면 **Join Steamworks / Steam Direct** 경로에서 계약 주체, 신원, 은행·세금 정보와 등록 수수료를 직접 확인하고 진행한다. 비밀번호, Steam Guard 코드와 금융 정보를 저장소나 대화에 올리지 않는다.
2. **Apps & Packages → All Applications**에서 본인 게임을 선택한다. 처음 등록할 때는 대시보드에서 사용 가능한 앱 등록 권한으로 새 게임을 만든다. 이름은 **Who Put That There?**, 한국어 표기는 **누가 여기다 놨어?**다.
3. 해당 게임의 **App ID**를 기록한다. **Edit Steamworks Settings → SteamPipe → Depots**에서 Windows 디포에 연결한 **Depot ID**를 따로 기록한다. 해당 디포가 테스트 패키지에 포함됐는지 확인한다. Unity Cloud Project ID는 UGS용 UUID이며 Steam의 숫자 ID와 용도가 다르다. Steam Playtest를 사용한다면 해당 테스트 앱에 할당된 번호와 패키지를 사용한다.
4. **Installation → General Installation**에서 Windows 실행 파일을 `WhoPutThatThere.exe`로 지정한다. 실행 인자에 방 코드, 계정, 토큰을 넣지 않는다. 내부 점검은 **SteamPipe → Betas**에서 접근을 제한한 테스트 브랜치와 권한이 있는 계정을 사용한다. 브랜치 접근 제한만으로 소유권이 부여되지는 않는다.
5. **Edit Store Page**에서 설명, 지원 언어, 그래픽, 가격과 출시 예정일을 검토한다. 영어 소개문이 있어도 영어 게임 UI 지원을 표시하지 않는다. 실제 실행으로 확인하기 전에는 최소·권장 사양과 Steam Deck, 컨트롤러, 도전 과제, 창작마당, 클라우드 저장, 동시 인원 수를 확정하지 않는다.
6. **Content Survey**에서는 이 프로젝트에 AI 도구를 사용한 코드, 텍스트와 그래픽의 실제 사용 범위를 최신 설문에 맞춰 확인한다. 이번 작업에는 실행 중 생성형 AI 서비스가 없다. 사용자 맵과 코드 공유, 닉네임, UGS 익명 인증·Relay, 선택적 Steam 로비에서 처리하는 정보와 제삼자 라이선스도 검토한다. 필요한 개인정보 안내, 지원 연락처와 판매 지역별 등급은 운영 주체가 확인한다.
7. 심사 예상 기간과 출시 가능일은 대시보드의 상점·게임 심사 체크리스트에서 확인한다. 아래 참고 링크는 공식 문서 위치다. 이 환경에서는 Steam 파트너 문서가 HTTP 403으로 차단되어 현재 계정의 메뉴 명칭, 최신 제출 조건과 일정은 확인하지 못했다.

[Steam Direct 등록](https://partner.steamgames.com/doc/gettingstarted/onboarding) · [SteamPipe](https://partner.steamgames.com/doc/sdk/uploading) · [심사](https://partner.steamgames.com/doc/store/review_process) · [Steam Playtest](https://partner.steamgames.com/doc/features/playtest)

## Steam 친구 초대를 선택할 때

Steam 친구 초대는 Windows 플레이어 전용 선택 기능이다. 일반 로컬과 UGS 소스에는 Steam SDK 의존성을 추가하지 않았다. 기존 인터넷 방 참가 코드와 클립보드 방식은 유지된다. 아래 설정은 실제 앱이 있고 Steam 초대를 시험할 때만 진행한다.

1. 기존 프로젝트 설정을 보존하려면 Steam 시험용으로 새로 내려받은 별도 작업 폴더를 사용한다. **Unity Hub → Add → Add project from disk**에서 루트를 선택하고 Unity **6000.0.75f1**로 연다.
2. **Edit → Project Settings → Services**에서 소유자의 기존 Unity Cloud 프로젝트에 연결한다. **File → Build Profiles**에서 Windows x64를 활성화하고 **Project Settings → Player → Other Settings → Configuration → Scripting Backend**가 Mono인지 확인한다. 여기서 **Build**는 누르지 않는다.
3. **Window → Package Management → Package Manager → + → Install package from git URL**에서 다음 고정 버전을 사용한다. Git이 설치되어 있어야 한다.

```text
https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#ea51b029a5dbcb47a99d3c1fac930b811672ed32
```

4. Steamworks.NET **2025.165.0**은 에디터에서 개발용 `steam_appid.txt`를 만들거나 정의 기호를 추가할 수 있다. 예제 App ID 480으로 출시하지 않는다. 프로젝트 루트의 `UserSettings/WpttSteamAppId.txt`에 발급받은 게임의 숫자 App ID만 한 줄로 저장한다. 이 파일이 있는 로컬 에디터에서만 향후 **Build Windows x64**가 Steam 기능을 포함한다. GitHub 일반 빌드와 두 창용 로컬 도구는 기존 경로를 사용한다. 패키지를 추가한 작업 폴더에서는 네이티브 DLL도 포함될 수 있으므로 일반 UGS 배포에는 원래 작업 폴더를 쓴다.
5. **Tools → Who Put That There? → Setup Project → Validate Project**를 차례로 실행하고 같은 메뉴의 **Check Steam Setup**을 누른다. 프로젝트 참조, App ID 형식, 패키지 버전과 파일, UGS 연결 여부, Windows 모듈과 Mono 설정을 점검한다. 실제 App ID 소유권과 Relay 사용 권한은 검사할 수 없다.
6. 게임 빌드가 허용된 후에만 **Tools → Who Put That There? → Build Windows x64**로 Steam용 후보를 만든다. `WpttSteamAppId.txt`는 실제 실행 앱 ID를 대조하는 공개 숫자 한 줄이다. Steam 자체의 개발용 `steam_appid.txt`는 배포에서 제외한다. Steamworks.NET MIT 고지, 네이티브 DLL과 관리 어셈블리를 확인하고 [배포 파일 검사](Tools/Steam/README.md)를 실행한다.

### 초대가 동작하는 방식

1. 방장은 **멀티플레이 → 인터넷 → 인터넷 방 만들기**에서 기존 UGS 방을 만든다. 빈자리가 있는 대기실에서 **Steam 초대**를 누른다. 비공개 Steam 로비가 생기고 오버레이에서 친구를 고를 수 있다. 고른 사람에게 초대를 보내는 동작은 방장이 직접 한다.
2. 초대를 수락한 쪽에서 게임 실행 중이면 Steam 콜백, 종료 상태라면 Steam이 전달하는 `+connect_lobby` 번호를 받는다. **멀티플레이 → Steam 초대 확인**에서 방장 멤버의 코드를 가져온 뒤 임시 로비를 나간다. **닉네임 → 코드로 참가**를 누를 때만 게임 서버에 연결한다. 초대는 120초, 로비 확인은 12초까지만 기다린다.
3. 이미 접속한 방이나 진행 중인 경기에서는 다른 초대로 방을 강제로 바꾸지 않는다. 방이 가득 차거나 시작·종료되면 방장의 초대 로비를 정리한다. Steam 오버레이가 꺼졌거나 Steam을 초기화하지 못하면 기존 **코드 복사 / 붙여넣기**로 진행한다.
4. 신뢰하는 사람만 초대한다. 비공개 로비는 초대 전달 수단이다. 참가 코드를 아는 사람은 빈자리가 있는 방에 들어올 수 있다. Steam 계정과 UGS 계정을 연결하거나 Steam 소유권으로 참가자를 인증하는 기능은 없다.

## 공개 전 검증 목록

- [ ] [에셋 선정과 사용 권리](ASSET_RESEARCH.md)와 실제 사용한 파일을 대조하고 배포 고지 및 콘텐츠 설문에 반영한다. [Blender 시안](ART_DIRECTION.md)은 상점의 실제 게임 스크린샷에서 제외한다.

- [ ] Steam 시험 앱과 실제 디포 번호 대조, 새 설치 및 업데이트 후 실행·종료·제거 확인
- [ ] 콜드 스타트 초대, 실행 중 초대, 잘못된 앱, 오버레이 비활성, 취소·만료, 방장 종료 및 참가 코드 대체 경로
- [ ] [효과음 출처](Tools/Audio/SFX/Sources.tsv), [KayKit 사용 내역](Tools/Art/Direction/Sources.tsv), [음악 제작 기록](Tools/Audio/README.md)과 실제 포함 파일 대조. 상점 스크린샷과 트레일러는 최종 Unity 플레이에서 다시 캡처
- [ ] 서로 다른 회선에서 대전과 다시하기, 기본·클래식과 사용자 맵 호환, 체크포인트와 피격 점수 확인
- [ ] 2명과 실제 다인 환경에서 프레임 시간 분포, GPU 부하, 메모리, 입력 지연, 패킷 손실과 장치 밀집 구간 측정
- [ ] 지원 언어와 해상도, 저장 슬롯 보존, 맵 코드 복사, 설정, 개인정보 안내, 상점 이미지 규격, 실제 스크린샷과 트레일러 검토
- [ ] SteamPipe 미리보기 검증 후 별도 승인으로 비공개 디포 업로드, 테스트 브랜치 설치 검증, 이전 버전으로 되돌리기 시험
- [ ] 심사·가격·세금·출시일 확인, 별도 공개 결정

[Steamworks.NET 소스와 라이선스](https://github.com/rlabrecque/Steamworks.NET/tree/ea51b029a5dbcb47a99d3c1fac930b811672ed32/com.rlabrecque.steamworks.net) · [Steam 로비 문서](https://partner.steamgames.com/doc/features/multiplayer/matchmaking)
