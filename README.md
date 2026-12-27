# Who Put That There? · 누가 여기다 놨어?

**Build together. Regret together.** 함께 만들고, 함께 후회하세요.

Sky Factory에서 모두가 장치를 하나씩 설치한 뒤 직접 통과하는 3D 멀티플레이 파티게임입니다. 설치한 장치는 5라운드 동안 남고, 설치한 본인에게도 작동합니다.

## Windows에서 게임 실행하기

1. GitHub에 로그인하고 [Unity Windows 실행 목록](https://github.com/kohjun/who-put-that-there-/actions/workflows/unity-windows.yml)을 엽니다.
2. **Unity 테스트 및 Windows x64** 작업까지 성공한 실행을 고릅니다. **Summary → Artifacts**에서 `WhoPutThatThere-Windows-x64-…` ZIP을 받습니다. 빌드는 7일간 보관합니다.
3. Windows에서 ZIP의 **압축을 모두 풀고** `WhoPutThatThere.exe`를 실행합니다. DLL과 데이터 폴더도 같은 위치에 둡니다.

**Code → Download ZIP**에는 Unity 프로젝트 소스가 들어 있습니다. 독립 검사만 통과하고 Unity 작업이 건너뛰어진 경우에는 다운로드할 EXE가 없습니다. 저장소 관리자는 [Unity 라이선스와 빌드 설정](GITHUB_ACTIONS.md)을 확인해 주세요. 계정 정보와 라이선스 파일을 공개 저장소나 이슈에 올리지 마세요.

## Unity에서 시작하기

Unity Hub에서 **Unity 6000.0.75f1**로 저장소 루트를 열고 패키지 복원이 끝나면 **Tools → Who Put That There? → Setup Project → ▶ Play** 순서로 진행합니다. 에디터의 Play를 멈추고 **Tools → Who Put That There? → Run Local Pair**를 누르면 같은 PC에서 두 창 접속을 시험할 수 있습니다.

- WASD로 이동하고 마우스로 시점을 돌립니다. Space로 점프하고 왼쪽 Shift로 달리며 왼쪽 Ctrl로 다이빙합니다.
- [설치 및 멀티플레이 안내](SETUP.md) · [게임 규칙](GAME_DESIGN.md) · [검증 범위와 알려진 문제](KNOWN_ISSUES.md)
