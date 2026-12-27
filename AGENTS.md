# Who Put That There? 개발 규칙

공식 한국어명은 **누가 여기다 놨어?**, 식별자는 `WhoPutThatThere`, 약칭은 WPTT다. 메뉴와 Product Name은 영문명, 기본 UI와 개발 보고는 한국어를 쓴다. 경로와 C# 네임스페이스에는 공백이나 물음표가 들어가지 않는 식별자를 쓴다.

## 작업 순서

1. 이 문서와 GAME_DESIGN.md, ARCHITECTURE.md, DEVELOPMENT_PLAN.md, SETUP.md, GITHUB_ACTIONS.md, CHANGELOG.md, KNOWN_ISSUES.md를 읽고 현재 단계와 검증 범위를 확인한다.
2. 저장소 루트가 Unity 프로젝트다. 기존 체크아웃과 사용자 변경 사항을 확인하고 별도 요청이 없는 한 worktree를 만들지 않는다. 대규모 삭제, 패키지 업그레이드, 렌더러나 입력 설정 교체는 영향부터 확인한다.
3. 한 번에 플레이 가능한 한 단계씩 개발한다. 별도 요청 없이 다음 단계용 서비스나 인증을 필수 의존성으로 도입하지 않는다. 외부 캐릭터, 맵, UI, 음원 복제를 금지하고 에셋 출처와 라이선스를 남긴다.
4. 에디터가 있으면 Setup Project, Validate Project, 테스트, 실제 플레이 순으로 확인한다. 에디터가 없으면 가능한 컴파일과 정적 검사를 실시한다. 실행한 테스트 수, 실패, 미실행 항목을 구분한다. 플레이 인원과 네트워크 성능을 추정으로 인증하지 않는다.
5. 변경 사항을 검토하고 관련 문서의 현재 상태, 실행 방법, 알려진 문제를 함께 갱신한다. 사용자 안내에는 정확한 메뉴와 버튼을 적는다.

## 코드와 에셋

- Unity 6.0 LTS, C# 9 호환, PascalCase 타입과 공개 멤버, camelCase 비공개 필드, 한 클래스에 한 책임. 주요 판단에 한국어 주석을 남긴다.
- 런타임은 `Assets/_Project/Scripts`, 에디터 도구는 `Editor`, 테스트는 `Tests`로 분리한다. MonoBehaviour와 파일명은 일치시킨다. 런타임에서 UnityEditor에 의존하지 않는다.
- 입력, 명령, 물리, 진행 규칙, 비주얼을 분리한다. 카메라와 키보드는 소유자 한 명만 제어한다. 멀티플레이 판정의 최종 권한은 호스트에 둔다. 이동 계수는 Inspector, 장치와 점수는 DeviceDefinition과 MatchSettings 에셋에서 관리한다.
- 같은 PC의 TCP 루프백과 외부의 UGS Relay는 IRoomTransport를 공유한다. 순서 보장과 메시지 한도 4096바이트를 지킨다. 네트워크 변경 시 패킷·장치·정산·다섯 라운드 회귀 검사를 실행한다. 별도 프로세스에서의 데이터 전달, Unity 물리·화면 검증, 실제 사람을 동반한 인원 검증을 구분한다.
- 입력 패킷에 플레이어 슬롯이나 위치를 추가해 신뢰하지 않는다. 호스트가 소켓과 슬롯을 대응시킨다. 패킷 형식 변경 시 RoomProtocol.Version과 양쪽 테스트를 함께 갱신한다. 루프백 전송 계층을 외부 인터넷에 개방하지 않는다.
- 프레임마다 검색, LINQ, 불필요한 할당과 RPC를 피한다. 전역 싱글턴과 사용하지 않는 추상화를 만들지 않는다.
- 에셋 이동 시 .meta도 함께 보존한다. 직렬화 필드 이름 변경 시 FormerlySerializedAs를 검토한다. 생성기는 사용자가 편집한 씬, 프리팹, 머티리얼을 덮어쓰지 않는다.
- 첫 Unity 실행 후 생성한 씬, 프리팹, 설정, .meta, Packages/packages-lock.json은 실제 검증 후 함께 버전 관리한다. Library, Temp, 빌드 출력, 개인 설정과 비밀 값은 제외한다.


## 멀티플레이 인수 규칙

- F2에서 혼자 연습, 연습 레이스, 5라운드 대전 간 전환을 보존한다. 로컬 방에서 UGS 인증을 요구하지 않는다. 인터넷 서비스는 사용자가 인터넷 방 버튼을 눌렀을 때만 시작한다.
- 장치 추가 시 DeviceKind, DeviceSpec, 배치 검증, 효과, 시각화, 카드 문구, 생성기와 테스트를 같이 확인한다. 장치 순번은 경기 내 모든 스냅샷의 참조다. 퇴장자 장치를 중간에 삭제하거나 재배열하지 않는다.
- Linux에 Unity 6.0이 있으면 저장소 루트에서 `bash Tools/RunLogicTests.sh`로 순수 테스트를 실행한다. 다른 경로는 환경 변수 UNITY_EDITOR_DATA에 Editor/Data 경로를 넣는다. 에디터 Test Runner와 실기 검증은 별개다.
- 장치 변경 시 `bash Tools/RunRoomSmoke.sh 2 devices`로 양쪽의 6종 설정과 본인·상대 판정을 비교한다. Unity에서는 **Run Device Pair**와 **Run Local Pair**를 각각 실행한다. 접속 직후 장치 연습은 카드부터, 기본 연습은 빈 맵부터 시작한다. 배치 검사와 미리보기는 같은 BuildField를 사용한다.
- 장치·점수 에셋이 없는 이전 버전도 Setup Project로 업그레이드 가능해야 한다. 생성 도구가 참조 누락을 발견하면 원본을 보존하고 해당 경로와 필드를 보고한다.
- 준비·대전·정산 변경 시 응답 전 준비 취소, 완주·탈락 직후 퇴장, 중복 틱, 다음 라운드 초기화에 대한 테스트를 유지한다. `bash Tools/RunRoomSmoke.sh 2 match`와 `bash Tools/RunRoomSmoke.sh 16 match`로 모의 온라인 대전과 재경기를 확인한다. 실제 UGS 시험은 소유자가 연결한 프로젝트에서 **Check Online Setup → Run Online Pair**로 별도 진행한다. 참가 코드나 토큰을 프로세스 인자에 넣지 않는다.
- 컴포넌트 검색 위치나 직렬화 필드를 바꾸면 ProjectSetup, ProjectValidator와 SetupTests를 함께 확인한다. 잘못된 연결을 재현할 때는 원본을 바꾸지 않고 미리보기 씬이나 복제본에서 검사한다.
- 클라우드 설치 경로, 인증 값, 사용자의 서비스 프로젝트 설정을 코드에 복사하지 않는다. Relay 참가 코드는 일시적이며 저장소와 로그에 기록하지 않는다.

## 연출과 배포 전 검사

- 연출은 이동 캡슐이나 호스트 판정을 바꾸지 않는다. 기절 관절과 파티클, 효과음은 로컬에서만 갱신한다. 시간 정지는 혼자 연습에서만 허용한다. 대기실·설치·레이스 간 입력 소유권과 창 포커스를 점검한다.
- 로컬 접속 및 조작 변경 시 Run Local Pair와 수동 준비 경로를 모두 확인한다. 전송 형식이나 라운드 변경 후에는 `bash Tools/RunRoomSmoke.sh 2`와 `bash Tools/RunRoomSmoke.sh 16`도 실행한다. 전체 Unity 검사는 활성화된 Windows 에디터에서 프로젝트를 닫고 `VerifyWindows.cmd`로 수행할 수 있다. 로그와 XML에 누락된 단계는 미검증으로 남긴다.
- 배포 준비 시 두 창을 같은 버전으로 맞추고 참가자 관점에서도 시험한다. 초대 코드는 버튼을 눌러 읽고 명시적 참가 동작으로 연결한다. Steam 초대에 대응할 때도 서비스 초기화와 방 판정을 플랫폼 코드에 복제하지 않는다.
- GitHub Actions 변경 시 `bash Tools/CI/checks.sh`와 actionlint를 실행한다. 순수 테스트의 소스 목록을 변경하면 `Tools/RunLogicTests.sh`와 `Tools/CI/Checks.csproj`를 같이 확인한다. Unity 에디터 버전 변경 시 워크플로의 버전 검사, windows-mono 이미지 및 digest를 같이 갱신한다.
- PR에서 Unity 인증을 사용하는 코드를 실행하지 않는다. .ulf·.alf와 자격 증명, 캐시·로그를 커밋하거나 배포하지 않는다. 테스트 XML과 Windows ZIP은 각 실행의 생성물만 보관한다.
