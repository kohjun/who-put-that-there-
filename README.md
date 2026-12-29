# Who Put That There? · 누가 여기다 놨어?

**Build together. Regret together.** 함께 만들고, 함께 후회하세요.

Sky Factory나 직접 만든 코스에서 모두가 장치를 하나씩 설치한 뒤 직접 통과하는 3D 멀티플레이 파티게임입니다. 설치한 장치는 5라운드 동안 남고, 설치한 본인에게도 작동합니다.

## Windows에서 게임 실행하기

1. GitHub에 로그인하고 [Unity Windows 실행 목록](https://github.com/kohjun/who-put-that-there-/actions/workflows/unity-windows.yml)을 엽니다.
2. **Unity 테스트 및 Windows x64** 작업까지 성공한 실행을 고릅니다. **Summary → Artifacts**에서 `WhoPutThatThere-Windows-x64-…` ZIP을 받습니다. 빌드는 7일간 보관합니다.
3. Windows에서 ZIP의 **압축을 모두 풀고** `WhoPutThatThere.exe`를 실행합니다. DLL과 데이터 폴더도 같은 위치에 둡니다.

**Code → Download ZIP**에는 Unity 프로젝트 소스가 들어 있습니다. 독립 검사만 통과하고 Unity 작업이 건너뛰어진 경우에는 다운로드할 EXE가 없습니다. 저장소 관리자는 [Unity 라이선스와 빌드 설정](GITHUB_ACTIONS.md)을 확인해 주세요. 계정 정보와 라이선스 파일을 공개 저장소나 이슈에 올리지 마세요.

## 나만의 코스 만들기

- **장치 실험실**에서 **F5**를 누르면 여섯 가지 장치를 바로 시험할 수 있습니다. 다시 **F5**를 누르면 배치를 유지한 채 편집으로 돌아갑니다.
- **맵 만들기 → 새 맵 → 빈 맵**에서 시작하거나 기본 예제 **구름 조립 라인**을 수정하세요. **지형**에서 바닥과 다리를 놓고 **장치**에서 경로에 변화를 주세요. **저장**으로 원하는 슬롯에 보관합니다.
- **V**를 눌러 바닥을 고르고 **Shift+클릭**으로 그 위의 장치를 추가하세요. **C**로 구간을 복사하고 **R**로 돌린 뒤 초록색 자리에서 클릭하면 한 번에 놓입니다. **M**은 이동, **Ctrl+Z**는 실행 취소, **Ctrl+Y**는 다시 실행입니다. [편집 조작 보기](SETUP.md#장치-실험실과-맵-만들기)
- **멀티플레이 → 방 만들기 → 대기실 → 맵 선택**에서 방장이 고른 맵을 모두에게 자동 전송합니다. 친구가 같은 버전의 게임을 받으면 맵 파일을 따로 보내지 않아도 됩니다.

**인터넷 방은 이름에 `-UGS-`가 들어간 ZIP을 사용하세요.** `-Local-`은 혼자 연습, 맵 제작과 같은 PC의 두 창 연결을 지원합니다. [소유자의 Unity Cloud 설정](GITHUB_ACTIONS.md#인터넷용-zip-만들기)을 마치고 새 빌드를 받아야 인터넷 방을 열 수 있습니다.

## Unity에서 시작하기

Unity Hub에서 **Unity 6000.0.75f1**로 저장소 루트를 열고 패키지 복원이 끝나면 **Tools → Who Put That There? → Setup Project → ▶ Play** 순서로 진행합니다. 에디터의 Play를 멈추고 **Tools → Who Put That There? → Run Local Pair**를 누르면 같은 PC에서 두 창 접속을 시험할 수 있습니다.

- WASD로 이동하고 마우스로 시점을 돌립니다. Space로 점프하고 왼쪽 Shift로 달리며 왼쪽 Ctrl로 다이빙합니다.
- [설치 및 멀티플레이 안내](SETUP.md) · [게임 규칙](GAME_DESIGN.md) · [검증 범위와 알려진 문제](KNOWN_ISSUES.md)
