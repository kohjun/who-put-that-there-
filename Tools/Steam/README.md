# Who Put That There? SteamPipe 사전 검사

기존 Windows x64 Mono 플레이어를 읽어 SteamPipe 미리보기 폴더를 준비한다. Python 3.10 이상에서 표준 라이브러리만 사용한다. 이 명령은 Unity, 게임, SteamCMD를 실행하지 않으며 로그인, 결제, 업로드, 브랜치 변경을 하지 않는다. **게임 빌드는 소유자가 허용할 때까지 보류한다.**

## 지금 실행할 수 있는 검사

저장소 루트에서 `python3 -B -m unittest Tools.CI.test_steam`을 실행한다. Windows PowerShell에서는 `python3` 대신 `py -3`을 쓸 수 있다. 테스트는 실행할 수 없는 짧은 모의 파일을 임시 폴더에 만들고 정리한다. 실제 Steam 계정과 App ID는 필요 없다.

## 나중에 릴리스 후보를 준비할 때

1. [Steamworks 파트너 사이트](https://partner.steamgames.com/)에 발급 계정으로 들어간다. **Apps & Packages → All Applications**에서 대상 앱과 App ID를 확인한다. **Edit Steamworks Settings → SteamPipe → Depots**에서 Windows용 Depot ID를 확인한다. 앱 ID에 임의로 1을 더해 추측하지 않는다.
2. **Installation → General Installation**에서 Windows 실행 옵션의 **Executable**을 `WhoPutThatThere.exe`로 맞춘다. 게임 파일을 디포 최상위에 놓는 구성이다. Steam Playtest를 별도 앱으로 운영하면 해당 앱과 디포가 맞는지도 확인한다.
3. Steam 초대를 넣은 후보는 **Tools → Who Put That There? → Check Steam Setup**을 통과한 프로젝트의 `Builds/Windows64_…` 플레이어 폴더를 사용한다. 일반 [UGS 릴리스 후보](../../GITHUB_ACTIONS.md#게임-빌드가-허용된-경우)를 검사하려면 **UGS** ZIP을 비어 있는 폴더에 전부 푼다. 일반 UGS 후보에는 Steam 초대 어댑터가 없다.
4. 같은 버전의 저장소를 열고 프로젝트 루트에서 아래 PowerShell 예를 실행한다. `$player`에는 EXE가 바로 보이는 폴더를, `$preview`에는 아직 존재하지 않는 새 폴더를 지정한다. 상위 폴더는 먼저 준비한다. 숫자 ID와 공개 Project ID만 사용한다.

```powershell
$player = 'C:\WPTT\WindowsPlayer'
$preview = 'C:\WPTT\SteamPreview'
$app = Read-Host 'Steam App ID'
$depot = Read-Host 'Windows Depot ID'
$project = Read-Host 'Unity Cloud Project ID'
py -3 Tools/Steam/prepare.py check $player --app-id $app --project-id $project
```

첫 검사가 통과하면 아래 두 명령을 차례대로 실행한다. 오류가 나면 원본을 보존하고 안내에 따라 경로와 버전을 확인한다.

```powershell
py -3 Tools/Steam/prepare.py stage $player $preview --app-id $app --depot-id $depot --project-id $project
py -3 Tools/Steam/prepare.py verify $preview --app-id $app --depot-id $depot --project-id $project
```

- `check`는 Windows x64 PE 헤더, Mono, 게임 어셈블리, 시작 씬, 기본 디버그 옵션과 사용 고지를 검사한다. `--project-id`를 지정하면 UGS 어셈블리와 `globalgamemanagers`의 공개 UUID도 확인한다. 로컬 ZIP의 파일 구조만 볼 때는 `py -3 Tools/Steam/prepare.py check $player --local`을 쓴다. 로컬 검사 결과로 인터넷 접속 여부를 판단할 수 없다.
- `stage`는 임시 폴더에 복사하고 원본 대조를 통과한 경우에만 지정한 위치로 옮긴다. 원본에 없는 `ThirdPartyNotices/Pretendard-OFL.txt`는 저장소의 [OFL.txt](../../Assets/_Project/Art/Fonts/OFL.txt)에서 복사한다. 구 버전의 Noto Sans KR 고지가 이미 있을 때에는 원본과 대조해 유지한다. 기존 폴더를 덮어쓰지 않는다. 재실행은 다른 새 경로를 지정한다.
- `verify`는 앱·디포 번호와 미리보기 설정을 다시 생성해 비교하고 전체 대상 파일의 SHA-256과 이름을 `SHA256SUMS`와 대조한다. 검사 후 변경 여부를 확인하는 용도다. 플레이어 출처, 실행 성공 여부와 앱 소유권은 별도 확인해야 한다.

## 생성되는 폴더와 업로드 전 주의점

| 경로 | 역할 |
| --- | --- |
| `content/` | Windows 플레이어와 라이선스. 디포에 연결되는 유일한 폴더 |
| `scripts/app_build.vdf` | 단일 Windows 디포, `Preview 1`과 상대 경로를 사용하는 미리보기용 설정 |
| `output/` | 향후 SteamPipe 미리보기에서 사용할 캐시와 결과 폴더 |
| `SHA256SUMS` | 스테이징 시점의 파일 목록과 검사용 해시 |

- 임의의 설정·라이선스 키 파일, `steam_appid.txt`, 테스트 어셈블리, 링크, 이름 중복, 알 수 없는 파일이 섞이면 중단한다. 진단용 `.pdb`·`.mdb` 및 Unity의 `*_DoNotShip`, `*_BackUpThisFolder_ButDontShipItWithYourGame`은 원본에 남겨 둔다. 규칙은 현재 Unity와 패키지 구성을 대상으로 한다. 새 런타임 파일이 필요하면 패키지와 출처를 검토하고 `prepare.py`의 허용 목록과 테스트를 함께 갱신한다.
- Steamworks.NET이 포함된 경우 `--app-id`와 루트 `WpttSteamAppId.txt`가 일치해야 한다. 루트 `Steamworks.NET-LICENSE.txt`에는 2025.165.0 MIT 고지 원문이 필요하다. `WhoPutThatThere_Data` 아래의 `Managed/Assembly-CSharp.dll`, `Managed/com.rlabrecque.steamworks.net.dll`, `Plugins/x86_64/steam_api64.dll`도 함께 확인한다. 패키지가 생성한 `Plugins/Steamworks.NET.txt`가 있으면 버전을 대조한다. 연동 없이 UGS만 사용하는 플레이어도 별도로 확인할 수 있다.
- 미리보기에는 자동 활성화 명령인 `SetLive`가 없다. 실제 로그인, SteamPipe 미리보기 실행, 비공개 업로드 및 테스트 브랜치 배정은 나중에 소유자가 별도로 승인한 후 수행한다. 출력 폴더와 계정 자료는 저장소에 넣지 않는다. [SteamPipe 공식 안내](https://partner.steamgames.com/doc/sdk/uploading)와 [테스트 브랜치 안내](https://partner.steamgames.com/doc/store/application/branches)를 참고한다.
