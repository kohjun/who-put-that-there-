# Who Put That There? 구조

## 의존 방향

- `Assets/_Project/Scripts/WhoPutThatThere.asmdef`는 런타임 코드다. UnityEditor는 참조하지 않는다. 온라인 어댑터에서만 Unity Transport, Collections, Core, Authentication과 Multiplayer Services API를 사용한다.
- `Scripts/Network`의 방·전송·패킷과 RunnerPose는 순수 C#으로 작성했다. 좌표는 System.Numerics.Vector3를 사용하고 PlayerMotor에서 변환한다.
- `Editor/WhoPutThatThere.Editor.asmdef`는 런타임과 URP를 참조한다. 씬을 직접 생성하는 코드는 플레이어 빌드에 들어가지 않는다.
- `Tests/Editor`와 `Tests/PlayMode`는 별도 테스트 어셈블리다. 실제 생성 프리팹을 읽는 PlayMode 검사는 에디터에서만 실행한다.

## 생성 경로

`ProjectSetup.Setup`이 필수 폴더, 한글 폰트, URP 렌더러와 파이프라인, Product Name을 준비한다. 기존 URP 설정이 있으면 존중하고 다른 파이프라인이라면 중단한다. 임시 추가 씬에서 캐릭터와 맵을 각각 조립해 프리팹으로 저장한다. `Art`는 색상별 Lit 머티리얼을 공유하고 기본 도형의 콜라이더를 제거한다. 실제 지면에만 BoxCollider를 다시 붙인다.

`CharacterBuilder`가 캡슐 아래의 별도 시각 모델을 만들고 `SkyFactoryBuilder`가 구역별 발판과 배경을 만든다. `RaceCourse`가 출발 Transform, 결승 BoxCollider, 추락 높이를 보관한다. 생성한 SkyFactory 씬은 프리팹 두 개, 로컬 입력, 메인 카메라와 AudioListener, 방향광, SoloTrial과 HUD를 연결한다. 빌드 목록에 씬을 등록하고 `ProjectValidator`가 필수 연결, URP, 폰트와 입력 모드를 검사한다. 재실행 시 기존 파일을 그대로 사용한다. 새 URP 렌더러에 패키지의 PostProcessData와 기본 리소스를 연결한다. 기존 파이프라인은 기본 렌더러 인덱스와 참조를 검사한다. Setup은 씬을 만들기 전에 플레이어와 맵 프리팹을 확인한다. 씬의 SoloTrial과 TrialHud는 같은 오브젝트에 있어야 한다. 장치 표식은 자신의 프리팹 안에 있어야 하며 발판 충돌체는 확정된 복제본이 생성한다.

## 혼자 연습의 한 프레임

1. `LocalPlayerInput`이 키보드와 마우스를 읽어 `RaceCamera.Look`의 수평각 기준으로 월드 방향을 계산한다. 점프와 다이빙은 누른 순간만 `PlayerCommand`에 담는다.
2. `PlayerMotor.Simulate`가 한 프레임을 최대 1/60초 간격으로 나눠 보정한다. 발판의 로컬 접점을 월드로 변환해 탑승 이동을 적용하고, SphereCast로 경사와 접지를 판단한다. CharacterController.Move가 충돌을 해결한다. 2번 레이어는 플레이어끼리의 충돌과 바닥·카메라 검사에서 제외한다. 지형은 Default다.
3. 지면에서 떨어진 직후의 점프 허용 시간과 착지 직전의 입력 보관 시간을 분리한다. `PlayerSurface`가 있으면 가속과 제동 배율을 사용한다. `ApplyKnockback`은 외부 속도 변화와 기절 시간을 주입한다. 이 두 확장점은 장치 구현 전에도 테스트할 수 있다.
4. 실행 순서 30의 `SoloTrial`이 캡슐 중심의 이전·현재 위치로 결승선 통과를 확인한다. `TrialClock`은 Unity에 의존하지 않고 Ready → Running → Finished와 세션 최고 기록을 관리한다. 리스폰은 모터와 카메라 위치를 동시에 초기화한다. 재도전은 현재 기록과 추락 횟수도 초기화한다.
5. `RunnerVisual`은 LateUpdate에서 속도와 상태에 맞춰 자세, 태엽, 눈, 착지 변형을 바꾼다. SetTint는 MaterialPropertyBlock을 사용한다. `RaceCamera`는 상하각을 제한하고 장애물 앞에서 즉시 거리를 좁힌 후 천천히 복귀한다. 급강하·넉백 중에는 시선을 돌리지 않고 추적점과 실제 중심점 사이의 거리를 `maxFollowLag`(기본 1m) 이내로 유지한다.
6. `TrialHud`는 IMGUI로 상태를 읽어 시간, 추락 횟수, 코스 진행률과 안내를 그린다. 진행률은 경로의 실제 길이 대신 출발점에서 결승까지의 수평축에 투영한 값이다. 한국어 문구는 `TrialText`에 모은다.

완주 시 혼자 연습과 멀티플레이 호스트 모두 PlayerMotor.SettleAtGoal로 수평 속도와 예약 점프를 초기화하고 결승 영역 위에 착지시킨다. 탑승 위치는 마지막 지지 콜라이더가 여전히 활성 상태일 때만 적용한다.

### 이동 발판에서 이탈할 때

`PlayerMotor.FollowSupport`는 이전 틱의 지지점에서 이번 틱까지 캡슐이 실제로 이동한 수평 거리를 시간으로 나눈다. 상한을 적용하고 전달 비율을 곱한다. 지면 보정과 단차의 수직 변위는 제외한다. 급경사 옆면이 먼저 검출되면 발 중앙에서 아래로 한 번 더 검사해 걸을 수 있는 바닥을 찾는다.

- 점프·다이빙·가장자리 이탈 시 이미 운반한 거리만큼 다시 이동하지 않도록 속도만 넘긴다. 공중에서는 기존 `RunnerPose.Planar`가 이 값을 유지하므로 예측 재실행에 새 패킷 필드가 필요 없다.
- 계속 같은 발판에 서 있으면 해당 틱의 `SupportMomentum`만 보관한다. `NetworkRace`가 이를 호스트의 `DeviceSimulation.Resolve`에 전달한다. 망치가 지면에서 들어 올릴 때만 한 번 더하며 수평 타격에는 접지를 유지한다. 점프 발판은 자체 속도를 정하고 포털이 마지막에 속도를 초기화한다. 자세 복원 시 이전 지지점과 임시 속도를 비운다.

### 단차, 매달리기와 공중 조작

- `PlayerMotor.Awake`가 `CharacterController.stepOffset`을 `stepHeight`로 맞춘다. 공중 조향은 수평 속도와 입력 방향의 내적으로 `airTurnBoost`를 적용한다. 무입력 감속과 순방향 가속에는 이 값을 더하지 않는다.
- `LedgeProbe.Find`는 손이 닿는 윗면, 정면 벽과 안쪽 착지점이 같은 고정 충돌체인지 검사한다. 장치·Rigidbody는 제외하고 캡슐이 들어갈 공간도 확인한다. 하강 중 입력이 있을 때만 새로 잡는다. 붙잡은 뒤에는 위치와 회전으로 지지면을 다시 찾으므로 호스트와 참가자가 Unity 오브젝트 ID를 공유하지 않는다.
- `RunnerPose.Ledge`가 양수면 남은 매달림 시간, 음수면 재시도 대기 시간이다. `PlayerMotor.Hang`은 점프와 전진 유지에 도약 속도를 부여해 기존 이동·충돌 루프로 되돌린다. 놓기, 시간 초과, 바람, 지형 소실도 매달림을 끝낸다. `TryAirJump`의 선택형 벽 차기와 공중 점프는 `RunnerPose.AirJumpUsed`를 공유한다. 두 기능의 설정은 모든 실행본에서 같은 프리팹을 사용한다.
- `RunnerMotion`의 `StepRise`, `HardLanding`, `KnockTilt`는 단차를 오를 때의 높이 보정, 큰 낙하 후 몸 굽히기, 피격과 회복 중의 기울기를 제어한다. `RunnerVisual`이 팔을 뻗는 자세와 관절 물리를 화면에 섞는다. 기절 종료 직전 0.1초 동안 관절 물리 비중을 줄인다. 실제 캡슐과 지면 판정은 모터가 계속 처리한다.

### 경사 이동과 캐릭터 반응

- `PlayerMotor.GroundVelocity`는 경사면 법선으로 높이 성분을 구해 수평 입력 방향과 접선 속력 크기를 보존한다. 지상 이동 직후 바닥을 놓치면 바로 아래 걸을 수 있는 내리막만 제한 거리 내에서 다시 찾는다. 착지한 세부 스텝에서 점프 유예를 갱신한다.
- 기절·다이빙 회복 중에는 지상 마찰과 얼음 배율을 적용한다. 조작 불가 중 벽에 막힌 수평 속도 성분을 제거하고 나머지 미끄러짐은 유지한다. 다이빙 종료 후 남은 틱 시간은 회복에 쓴다.
- `RunnerMotion`은 프레임마다 마지막 `RunnerPose`로 보폭, 가감속, 선회, 경사, 낙하 직후의 압축·반동과 충격 방향을 계산한다. `RunnerVisual`이 관절과 밑창, `ImpactRig`가 기절 자세를 담당한다. 예측을 재계산하는 동안 같은 충격을 중복 적용하지 않는다. 모터의 자세·스냅샷에는 연출용 값을 추가하지 않는다.

## 코스 제작

1. `PauseMenu`에서 `LocalMultiplayer.OpenLab`으로 들어간다. `RoomSession.StartLab`은 연결을 열지 않고 한 명을 생성한다. 장치 25종과 시간 제한 없는 Building 상태에서 `SetLabPlaying`으로 Racing에 들어간다. 주행과 재시작 시 RaceId를 바꿔 기존 장치 효과를 정리하고 같은 `NetworkRace`와 `DeviceSimulation`으로 시험한다.
2. `BuildController`와 `BuildFlight`가 설치 카메라의 두 투영 방식, 비행 속도 보간, 숨긴 층과 장치 조준을 관리한다. 설치 종료 시 원래 카메라와 클리핑 거리를 복원한다. `WorkshopControls`가 입력을, `WorkshopHud`가 도구함과 파일 창을 맡는다. `CourseWorkshop`은 직전 코스 사본으로 최대 40회의 실행 취소와 다시 실행을 지원한다. 저장 시점을 기억하고 되돌린 뒤 새로 편집하면 이전 분기의 복원 목록을 비운다. `CourseLibrary`는 파일명을 슬롯 번호로만 결정하고 임시 파일 기록이 끝나면 교체한다.
3. `CourseLayout`은 종류, 중심 좌표, 높이, 회전, 치수, 색상 번호, 장치와 이름을 가진다. `CourseTerrain`과 `CourseTileMesh`가 실제 상판 메시와 충돌체를 만들고 이전 `RaceCourse`의 출발·결승 참조를 교체한다. 원래 코스에 돌아갈 때 숨겼던 객체와 참조를 복구한다. 실제 지형은 `BuildField`를 생성한 것과 같은 치수를 쓴다. 장치 높이와 겹침 여부는 새 지형에서 다시 계산한다.
4. 저장과 방 전송은 같은 `CourseCodec`을 쓴다. 기본 지형은 형식 1, 구조물·장식은 형식 2, 크기·벽·난간·체크포인트와 0.13.0 장치는 형식 3으로 보존한다. 이전 파일은 그 버전의 범위와 겹침 규칙을 검사한다. 확장 영역, 다층 구조, 색상, 자유 게이트 또는 신규 장치가 포함되면 형식 4로 저장한다. WPTT 헤더와 UTF-8 이름 뒤에 최대 160조각과 사전 장치 160개를 기록한다. 장치 설정은 별도 메시지로 전달하며 경로와 실행 코드는 전달하지 않는다.
5. 방장의 `SelectCourse`는 대기실에서만 허용된다. `RoomCourse`가 지형과 장치를 검증한 뒤 달라진 코스를 동기화하고 참가자 준비를 해제한다. 늦게 들어온 플레이어는 명단보다 먼저 코스를 받는다. 저장 맵은 상대 PC에 자동 기록하지 않는다. 설치 목록은 중립 장치(Owner −1, Round 0) 뒤에 각 라운드 승인분을 이어 붙인다. 장치 귀속은 16비트이며 65535가 귀속 없음이다.

### 다층 코스와 형식 4

- 조각당 8바이트를 쓴다. 종류 1바이트, X·Z 각각 부호 있는 16비트, 높이에서 최저 높이 −2m를 뺀 값 1바이트, 방향 2비트와 색상 3비트를 합한 1바이트, 폭·길이 각 4비트다. 치수 0은 기본값, 나머지는 2m 단위다. 색상은 0이 기본, 1~7이 공용 팔레트다. 색만 바뀐 조각은 메시와 충돌체를 그대로 재사용한다.
- 형식 4의 사용자 장치 좌표는 X·Y·Z를 0.5m 단위 부호 있는 16비트로 기록한다. 포털은 입구·출구와 종류·회전을 합쳐 14바이트다. 최장 한글 이름과 최대 조각, 포털 160쌍을 모두 넣어도 3,589바이트다. 코스 상한은 3,600바이트이고 패킷 상한은 4,096바이트다. Sky Factory와 이전 슬롯은 실수 높이를 보존한다.
- `CourseTile.SeparateLayer`는 아래 조각의 가장 높은 끝과 위 조각의 하부 구조를 대조한다. 기본 간격은 5m이며 철골, 피스톤, 결승 아치에는 여유를 더 둔다. 사용자 코스는 X·Z 각각 −256~256m, 지면 높이 −2~200m, 출발·결승 높이 0~200m 범위다. `CourseTerrain`은 두 광장의 높이와 회전을 실제 출발 변환과 결승 판정 상자에 적용한다. 고정 Sky Factory는 기존 경계를 유지한다.
- `BuildField`는 배치와 포털 출구를 별도로 검사한다. 미리보기와 구형 파일은 요청 높이에 가장 가까운 지지면으로 보정한다. 사용자 코스의 설치 확정은 호스트가 계산한 높이와 요청 높이가 일치해야 한다. 겹친 층의 기둥들을 함께 평균 내지 않도록 먼저 층을 고른다. `BuildController.BridgePoint`는 코스가 바뀔 때만 상판과 가능한 중간 높이를 모은 뒤 매 프레임 해당 후보에만 광선을 투영한다.
- `CourseTerrain.SetCeiling`은 기준 높이보다 높은 조각의 메시와 충돌체를 함께 숨긴다. 드래그, 클릭과 연결도 같은 높이 제한을 적용한다. 주행 전에 전체 층을 복원한다. 지형을 옮기거나 지워서 남은 장치가 5m 이상 다른 층으로 이동하게 되면 `KeepsDeviceLayers`가 편집을 거절한다. 함께 선택한 장치에는 먼저 높이 이동량을 반영한다.

### 맵 보관과 검증

- `CourseLibrary`는 기존 슬롯 1~6의 파일명을 유지하며 30개까지 지원한다. `CourseShelf`는 창을 열 때 파일을 읽고 `CourseMiniMap`은 캐시된 타일과 장치에서 미리보기와 현재 지도 좌표를 계산한다.
- `CourseWorkshop.RecordClear`는 F5 주행 종료 직전 완주자의 지형·장치 사본을 이름과 분리해 보관한다. 복사 버튼을 눌렀을 때만 비교하고 `WPTT4-`와 코스 바이트의 Base64를 클립보드에 쓴다. 명시적 붙여넣기에서만 클립보드를 읽는다. 길이·형식·코스·장치를 검증한 뒤 편집 이력 한 단계로 반영한다. 이 검사는 로컬 편집 도우미이며 파일과 방 전송은 기존대로 작동한다.
- 겹친 상판 사이에 다리를 놓을 때는 보정한 높이를 다시 요청해 같은 높이가 나오는지 확인한다. 반복할 때 층이 계속 바뀌는 위치를 거절해 파일·호스트·클라이언트의 재검사 결과를 일치시킨다.

### 구조물과 장식

- 기존 `TileKind` 0~5를 유지하고 구조물 6~9, 장식 10~13, 벽 14, 난간 15, 체크포인트 16을 사용한다. `CourseTile`은 1m 격자, 90도 회전, 정수 높이를 유지한다. 경사로와 계단은 낮은 쪽이 기준 높이고 로컬 +Z 끝이 2m 높다. `CourseTerrain`에서 회전시킨 별도 BoxCollider의 윗면에 메시를 맞춘다. 계단의 열 디딤판은 각 중앙에서 연속 경사면과 만난다.
- `CourseTile.Sized`는 회전 전 치수를 보관하며 `Width`와 `Depth`는 회전 후 점유 면적이다. `CourseTerrain`은 종류와 치수로 메시를 구분한다. `CourseConnection.TrySnap`은 평지의 변과 경사 양 끝에서 카메라 광선을 해당 높이에 투영해 후보를 찾는다. 위치 확정과 묶음 편집은 동일한 설치 검증을 거치며 실패 시 원본과 실행 취소 기록을 유지한다.
- 벽·난간은 평지에 고정되는 충돌체다. 체크포인트는 접지 조건을 가진 통과 표식이다. 세 종류 모두 지지면에서 벗어날 수 없다. `CourseRoutes`는 일반 코스 조각으로 오르막·내리막·직선과 200m 태엽 나선탑을 생성한다.
- `WorkshopShapes.cs`는 기존 `CourseTileMesh`와 같은 네 재질로 구조물과 장식을 만든다. 장식의 콜라이더는 꺼 둔다. 선택할 때만 메시의 로컬 경계에 광선을 쏜다. 바람개비 날개는 메시를 공유하며 `LocalMultiplayer`의 갱신에서 회전한다.
- 같은 층에서 바닥과 장식이 겹치면 장식 전체가 같은 높이의 평평한 상판 안에 있는지 검사한다. 바닥 밖의 공중 장식도 허용한다. `BuildField.Exclude`로 해당 층의 경사로·계단·장식·벽·난간·체크포인트·출발·결승 영역을 예약한다. 평평한 상판이 필요한 장치와 이동 경로·포털 출구 검사가 같은 영역을 제외한다.

### 선택과 미리보기

- `CourseDrag`는 마우스를 누른 시점의 Shift·Alt 상태를 유지하고 카메라가 투영한 중심으로 사각형에 포함되는 대상을 고른다. 작은 이동은 클릭으로 처리한다. 마우스를 놓기 전까지 미리보기와 실제 선택을 분리한다. 포커스 손실·우클릭·Esc·UI 진입·코스 변경 시 미확정 선택을 버린다.

- `WorkshopSelection.cs`에서 카메라의 광선으로 장치와 바닥을 구분한다. `CourseSelection`은 선택한 번호를 보관한다. 첫 지형 또는 첫 장치를 기준으로 회전하고 포털의 두 좌표를 같이 변환한다. 복제본은 원본 목록 순서대로 끝에 추가한다. 출발·결승은 대상에서 제외한다.
- 원본, 위치, 회전, 높이가 달라지면 후보를 다시 만든다. `RoomSession.TryPreviewLayout`과 실제 적용 경로가 같은 `ResolveCourse`를 써서 바닥을 바꾼 뒤 장치 높이·경로·간격과 출구를 다시 검사한다. `SelectionHud.cs`는 사용 중인 카메라에 투영한 설치 면적과 방향을 그린다. 미리보기가 충돌체나 원본을 변경하지 않는다.
- 최종 확정만 `CourseWorkshop.Change`를 거친다. 선택, 미리보기, 실행 취소 기록은 편집기 안에만 남으며 완성된 코스의 배치만 저장하고 전송한다.

## 멀티플레이

### 시작과 종료

SoloTrial이 F2를 감지하면 같은 오브젝트에 LocalMultiplayer와 MultiplayerHud를 한 번 추가한다. 기존 씬을 유지하되 Setup Project로 장치와 점수 에셋을 추가해야 한다. 연습 진행과 HUD를 끄고 LocalPlayerInput을 외부 시뮬레이션 모드로 바꾼다. 대기실에서 커서를 풀고 게임 창이 비활성이어도 소켓 처리를 계속한다. 혼자 연습으로 복귀할 때 원래 입력과 HUD를 다시 켜고 세션 최고 기록을 유지한 채 출발점으로 돌아온다.

- **LocalMultiplayer**가 방의 변화, 창 포커스와 틱을 관리한다. 레이스 때 기존 로컬 로봇과 카메라를 사용한다. **NetworkRace**는 같은 맵 위에 원격 로봇을 복제한다. 복제본은 비활성 부모 아래에서 입력을 끄고 제거한 후 표시한다. Client에서는 원격 캡슐도 끈다.
- **RoomSession**이 Menu → Connecting → Lobby → Building → Countdown → Racing → RoundResult → FinalResult 상태를 관리한다. Host는 Lobby로 바로 들어간다. 슬롯 0은 방장, 1~15는 참가자다. 연결 ID와 슬롯은 별개다. 퇴장한 슬롯만 비워 남은 플레이어를 재배치하지 않는다. 재시작할 때 RaceId를 증가시켜 이전 경기 입력을 폐기한다.
- **LoopbackTransport**는 IPv4 127.0.0.1 전용 TCP다. 메인 스레드의 Poll에서 연결·수신·송신을 진행하며 비차단 소켓을 사용한다. 프레임은 2바이트 big-endian 길이와 최대 4096바이트 본문이다. 송신 대기열은 연결당 32KiB다. 대기 연결을 포함한 소켓 수와 경기 인원 상한을 따로 제한한다.
- **RoomProtocol**은 최초 접속 시 버전을 대조한다. 방 목록, 준비, 입장 거절, 입력, 상태, 생존 확인을 구분한다. 연결 후 참가 완료 전에는 로컬 5초 또는 인터넷 15초, 참가 후에는 12초를 기준으로 무응답을 정리한다. 유효한 통신이 있으면 기준 시각을 갱신한다. Unity의 비배속 프레임 시간으로 검사한다.

### 로컬 두 창을 자동으로 연결하는 경로

1. `LocalPairLauncher.Run`과 `RunDevicePair`가 현재 PC와 같은 빌드 대상을 확인하고 `LocalPlayerBuild.Create`로 저장된 SkyFactory 씬을 빌드한다. 빌드 경로와 실행 모드는 에디터 SessionState에 한 번만 보관한다. Play 진입 후 SoloTrial의 시작을 기다린 뒤 경로를 비운다.
2. 에디터에서 `LocalMultiplayer.OpenLocalPair(0, withDevices)`가 실제 127.0.0.1 소켓을 연다. 포트 0을 넘겨 운영체제가 빈 포트를 할당한다. 그 소켓을 유지한 채 새 빌드에 `-wpttLocalJoin`과 할당된 포트 번호를 인자로 넘겨 실행한다.
3. 로컬 플레이어 빌드에만 `WPTT_LOCAL_PLAYER`를 지정한다. 숫자 포트 1024~65535 하나를 받았을 때만 타이틀과 저장된 전체 화면 설정을 건너뛰고 참가한다. 키보드, 감도, 효과음 설정과 수동 실행 흐름은 유지한다.
4. `LocalPair`가 첫 대기실에서 한 번만 참가자 준비를 요청한다. 두 명의 준비를 확인하면 방장이 일반 연습은 `StartLocalPractice`로 Racing부터, 장치 연습은 `StartRace`로 Building부터 시작한다. 참가자에게 별도 시작 권한이나 장치 목록을 인자로 주지 않는다. 방장은 45초 뒤 자동 시작 대기를 끝내고 대기실을 유지한다.
5. 에디터 메뉴와 무관하게 준비된 로컬 방장은 같은 방식으로 2~16명 연습을 시작할 수 있다. F3으로 돌아간 뒤에는 기존 수동 준비·시작 흐름을 사용한다. 같은 소켓으로 장치 연습 또는 대전을 시작할 수 있다.

### 입력과 상태 전파

1. LocalPlayerInput이 카메라 기준 이동을 월드 방향으로 바꾸고 점프·다이빙을 다음 틱까지 보관한다. 서로 다른 프레임에서 누른 점프와 다이빙은 방향과 함께 최대 두 건을 차례로 전달한다. 포커스를 잃으면 보관한 조작을 비운다. 원격 복제본은 활성화 전에 카메라, AudioListener와 입력을 끄고 전역 커서 상태를 건드리지 않는다. 기존 연습 모드에서는 프레임별 직접 이동을 유지한다.
2. 초당 30틱으로 MoveInput의 순번, 방향, 버튼을 보낸다. 호스트는 송신 연결에 맞는 슬롯만 사용한다. 입력 순서, 유한한 좌표 범위와 버튼을 검사하고 지연된 명령을 한 틱에 여러 번 실행하지 않는다. 새 입력이 없으면 최대 세 틱 동안 방향과 달리기만 유지한다. 여러 틱이 밀리면 같은 이동을 압축하되 최근 여섯 틱의 방향 전환과 서로 다른 틱의 점프·다이빙·복귀는 합치지 않는다.
3. 호스트가 모든 PlayerMotor를 전진시키고 낙하, 수동 복귀, 결승 순서를 판정한다. 두 틱마다 한 번씩 모든 슬롯의 이동 상태와 처리한 명령 순번, 복귀 일련번호, 추락 횟수, 완주 순위를 한 프레임에 담아 배포한다. 대전의 완주·탈락·추락 복귀 또는 `DeviceSimulation.LastActivationTick`이 기록된 틱에는 정규 전송 사이에도 보낸다. 새 붕괴 경고·발사·타격·순간이동이 여러 건이어도 한 틱에 한 번만 보낸다. 단순 접지와 재사용 대기 중인 접촉은 추가 전송하지 않는다. 대기실 정보는 참여자나 상태가 바뀔 때 갱신한다.
4. 참가자는 자신의 이동을 먼저 예측한다. 호스트의 RunnerPose로 되돌린 후 아직 확인되지 않은 명령만 다시 적용한다. 재실행 이력은 최대 30틱이다. 원격 로봇은 두 상태 사이에서 위치와 수평각을 보간하고 속도·접지·다이빙·기절을 RunnerVisual에 전달한다. 호스트도 원격 캐릭터의 모델을 틱 사이에서 보간한다. 리스폰은 보간을 건너뛴다.
5. 퇴장 시 해당 원격 모델을 제거한다. 방장 종료 시 연결과 예측 이력은 폐기한다. F3으로 대기실에 복귀할 때는 소켓과 닉네임을 유지한다. LocalMultiplayer는 설치 카메라와 관전, 일시정지 및 입력을 퇴장 프레임에 정리한다. 참가자의 연습 복귀 키 T는 즉시 카메라에 반영하고 같은 명령을 호스트가 확인할 때 다시 시점을 초기화하지 않는다.
6. 준비 버튼은 직전 요청 값을 반전한다. 화면과 시작 조건에는 호스트가 확정한 준비 상태를 쓴다. Publish는 마지막 틱보다 큰 값만 보낸다. 결과 화면까지 해당 경기의 마지막 SnapshotTick을 유지한다.

### 설치와 장치 판정

- `RoomOptions.cs`의 `MatchOptions.Default`는 3라운드, 600초, 설치 30초, 설치 코인 8개, 재도전, 마지막 60초 강화, 연속 타격과 첫 완주 후 시간 단축을 사용한다. `Classic`은 5라운드, 90초, 카드와 탈락 모드다. `MatchOptionsHud`는 사본을 편집한다. 방장이 대기실에서 적용한 변경만 준비를 해제하며 RaceId를 증가시킨다. 모든 참가자는 명단에서 같은 설정을 수신한다. 호스트의 시계는 double로 누적하며 막판 강화 시작 여부는 스냅샷과 같은 float 정밀도로 비교한다.
- `RoomBuilding`은 개인별 Deal로 설치 코인 대전에는 25종 목록, 카드전과 연습에는 서로 다른 3장을 보낸다. 호스트가 요청을 검증하고 `RecordApproval`에서 승인 때만 잔액을 차감한다. 포털은 한 쌍 단위다. 거절하면 예산은 그대로다. 잔액이 최소 가격 미만이거나 설치 완료를 누르면 그 슬롯은 완료다. 마감은 명단과 호스트의 시계 패킷을 따르며 카드 수신 시 연장하지 않는다.
- `BuildController`는 로컬 카메라를 설치용 직교 시점 또는 원근 비행 시점으로 전환한다. `SkyBuildField.Read`가 실제 BoxCollider에서 지지면을 읽는다. `BuildField`가 0.5m 격자와 전체 면적, 왕복 경로, 보호 구역, 간격, 포털 입출구를 검사한다. 입구 미리보기는 공간을 점유하지 않는다. 출구 확정 전까지 입구를 재검사한다. `BuildGuides`는 커서 근처 9×9 칸의 유효한 중심과 경로를 그린다. 높이가 다른 상판 사이의 발판은 이동하는 전체 면적에서 가장 가까운 상판 높이, 동거리라면 두 극값의 중간 높이를 쓴다. 같은 층의 망치와 포털 출구는 수평 거리로 분리한다.
- 호스트는 RaceId와 연결 슬롯, 배부 카드, 잔액, 완료 여부, 좌표를 확인하고 높이와 소유자를 결정한다. 요청의 처리 순서대로 면적을 예약하고 Accepted를 전체에, Denied는 요청자에게만 전송한다. 전원 설치 또는 건너뛰기, 시간 만료, 퇴장을 처리한다.
- `DevicePrefabBuilder`, `FactoryDeviceArt`, `HazardDeviceArt`가 프리팹 25종과 Resources/Devices 정의 에셋을 생성한다. `CourseDevices`가 실제 모델과 움직이는 발판·가짜 바닥·점멸 발판의 충돌체를 만들고 물리 위치를 동기화한다. 편집 중 `SetCeiling`은 포털 입구와 출구의 높이를 각각 검사하며 주행을 시작하면 모든 층을 다시 표시한다. 포털의 승인 순번마다 같은 쌍의 색을 정한다. 설치 전환 시 `LocalMultiplayer`는 카메라를 복구하고 이전 RaceId의 미리보기와 표시 객체를 정리한다. 기본 예산에서 16명 × 3라운드 × 4개까지 추가한다. 최대 설정에서는 사전 장치 160개와 16명 × 5라운드 × 5개를 합쳐 최대 560개다.
- `DeviceEffects.At`은 공통 틱으로 왕복 위치, 회전 각도, 경고와 붕괴를 계산한다. 클라이언트는 보정 틱에서 발판 접점을 복원하고 미승인 입력마다 발판 위치도 다시 계산한다. 관전 중에는 마지막 수신 시점 이후 최대 한 전송 간격까지 장치를 갱신한다. 가짜 바닥·지뢰 발동 틱과 순간이동 일련번호를 상태에 포함해 출구까지 보간하는 현상을 방지한다.
- `FactoryHazards.Active`가 압축기·전기 바닥·레이저·점멸 발판의 활성 구간과 경고 시점을 계산한다. `FactoryView`가 발동부를 움직이고 `PlatformView`가 점멸 발판의 충돌체를 켜고 끈다. 탄성 벽·이동 벽은 로봇의 경로와 장치의 상대 이동을 검사해 반동을 주며, 맵 에디터의 고정 벽과는 별개다.
- `DeviceSimulation`은 이동 전 얼음의 마찰 배율과 끈끈이 바닥의 입력 속도 배율을 설정하고 이동 후 접촉 장치와 영향을 준 틱을 기록한다. 이동 전 `EnvironmentVelocity`로 바람·컨베이어·원판·블랙홀의 속도를 합쳐 초속 24m로 제한한다. 모터가 외력을 캡슐 충돌과 함께 처리한다. 같은 틱은 바닥과 지뢰 발동 → 점프 또는 가속 발판 → 타격 → 포털 순으로 처리한다. 라운드 시작 시 타격 장치의 인덱스를 효과 순서대로 정렬한다. 발사 전의 접지를 기준으로 전기·바나나를 검사한 뒤 넉백을 합산하므로 먼저 설치한 레이저가 같은 틱의 바닥 타격을 지우지 않는다. 첫 발판과 포털보다 용암에 먼저 진입하면 타격 합성을 중단한다. 호스트의 `NetworkRace`는 `LethalHit(tick, slot)`을 확인하고 일반 추락과 같은 복귀 또는 탈락 경로를 적용한다. 포탄과 진자는 위치를 따로 전송하지 않고 틱에서 구한다. `DeviceImpact.SweptBall`이 두 틱 사이 구와 캡슐의 상대 이동을 검사한다. 호스트는 탑승 이동 전과 모터 이동 후의 실제 발 위치를 비교한다. 한 틱에 여러 장치를 통과하면 점프·가속 발판 중 처음 진입한 하나와 첫 포털만 작동한다. 망치는 이동 선분과 회전을 함께 검사한다. 발사 속도에 타격 속도를 더하고 마지막 타격에 귀속한다. 쿨다운은 개인별이며 포털 쿨다운은 모든 쌍에 공통이다. 소유자도 동일하게 판정한다. `MultiplayerHud`는 내 로봇 또는 관전 대상의 최근 접촉과 설치자를 2초 동안 보여 준다. 연습과 기본 대전에서 리스폰하면 표시용 접촉을 지운다.

### 경기와 점수

`RoomMatch`가 호스트의 경과 시간으로 전이를 결정한다. StartRace는 시간 제한이 없는 연습 레이스다. StartMatch의 기본은 3라운드이며 매번 설치 → 3초 카운트다운 → 최대 600초 레이스 → 7초 결과를 거친다. RoomSession.Round는 화면에 표시하는 라운드, RaceId는 이전 준비 메시지, 입력과 설치 요청을 걸러내는 증가 번호다. 점수와 장치는 다음 라운드까지 남고 귀속 기록과 충돌 대기 시간은 비운다.

`RoomCheckpoint`는 지면에 닿은 캐릭터가 평지의 체크포인트 좌표와 높이 범위에 있을 때만 개인 복귀점을 저장한다. 추락 시 `NetworkRace`는 그 좌표와 회전으로 모터를 초기화한다. 저장점이 없으면 원래 출발 칸을 쓴다. `Respawns`가 바뀌면 원격 보간과 로컬 예측을 새 위치에 맞춘다. 연습 중 T는 저장점을 지우고 출발점으로 돌아간다. `EliminationRace`인 경우에만 추락 시 탈락하고 유효 시간 안이면 EliminatedBy에 장치 순번을 보관한다.

`RoomSession.RecordHit`은 장치별 16비트 마스크로 상대의 첫 유효 타격을 기록한다. 재도전에는 유지하고 새 라운드에서 비운다. `HitPoints`는 현재 라운드의 잠정 점수이며 `ScoreRules.Settle`이 완주·탈락 보너스와 더해 한 번만 누적한다. `MatchSettings.Scores.Hit`과 `HitCap`이 지급액과 상한이다. 타격 자체는 탈락 판정과 독립적이다.

호스트는 피해자별로 직전 득점자와 틱을 보관한다. `Combos`가 켜지면 90틱 안에 같은 설치자가 다른 장치로 얻은 점수에 `ScoreRules.Combo`를 더하고 `HitCap`으로 제한한다. 낙하·용암 복귀는 연쇄를 끊고 60틱간 `ProtectedUntil`로 추가 공격을 차단한다. 호스트와 예측 모터는 복귀 보호 중 마찰·바람·흡입을 건너뛰며 포털과 두 종류의 발사대는 사용할 수 있다.

`ShortFinish`는 첫 완주에서만 기존 마감과 현재 시각 + 90초 중 빠른 쪽을 쓴다. 결과가 발생한 틱에 호스트가 남은 시간을 포함한 스냅샷을 보낸다. 마지막 1분 동안 호스트와 예측 모터는 방 시계의 `BoostActive`를 읽는다. `PlayerMotor`의 목표 속도와 점프 높이에만 배율을 적용하므로 프리팹, 발판의 발사력과 넉백은 바뀌지 않는다.

완주·탈락자의 입력은 무시하고 LocalMultiplayer가 남은 로봇의 표시 위치로 관전 카메라를 옮긴다. 전원 판정 완료 또는 시간 초과 시 ScoreRules.Settle이 라운드 시작 전 점수를 기준으로 계산한다. RoomSession.SpectatorTarget은 달리는 슬롯만 순환한다. 대상이 바뀌거나 순간이동하면 카메라를 새 위치에 맞춘다. 호스트가 누적 점수 내림차순과 슬롯 오름차순으로 순위를 정하고 Standings와 각 슬롯의 점수, 탈락 근거를 전송한다. RoundResult와 FinalResult 명단에만 TimedOut과 ScoreBreakdown 여섯 항목을 추가한다. RoundScore는 항목 합계다. MatchHud가 결과를 보여준다. Rematch는 같은 연결로 새 게임을 열고 ReturnToLobby는 준비 상태까지 초기화한다.

FinishCount는 이번 경기에 확정된 완주자 수다. 마지막으로 전송한 순위보다 먼저 퇴장 처리가 일어나면 해당 완주 순서를 기존 명단에 실어 알린 뒤 퇴장을 알린다. 경기 중 나간 슬롯의 점수와 완주·탈락 판정은 호스트가 별도로 보관해 ScoreRules.Settle에 넘긴다. 점수는 현재 참가자에게만 지급하고 퇴장 기록은 정산 직후 비운다. 0.8.4는 이전 0.8.3의 패킷 형식을 유지한다.

### 인터넷 전송

- `IRoomTransport`는 Poll에서만 연결·수신·종료를 알리는 메시지 경계다. 로컬은 LoopbackTransport를 유지한다. 인터넷은 `RelayRoomAccess`에서 UGS 초기화와 익명 인증, 최대 15명이 추가되는 할당 생성 또는 코드 참가를 수행한다.
- `RelayRoomTransport`는 DTLS와 Unity Transport의 분할·신뢰 순서 파이프라인을 쓴다. Relay 바인딩 후 코드를 표시한다. 네트워크 준비가 끝나면 RoomSession.OpenOnline이 로컬과 같은 입장과 방 규칙을 적용한다. 새 조각을 해석하지 못하는 클라이언트의 접속을 방지하기 위해 프로토콜 0x57501100만 받는다.
- RoomConnection의 ConnectOnlineAsync는 요청마다 취소 토큰을 만든다. Poll에서 전체 45초, 드라이버에서 바인딩 15초를 제한한다. 취소된 호출이 늦게 끝나면 이전 연결만 폐기한다. 초기화와 익명 로그인은 진행 중인 작업을 공유한다.
- Relay 바인딩을 확인한 첫 업데이트의 이벤트부터 읽는다. 전송 큐 포화 시 RoomOutbox가 연결당 최대 32KiB 또는 128개의 복사본을 순서대로 보관하고 Poll마다 최대 16개를 재시도한다. 큰 메시지의 모든 조각이 이미 신뢰 채널에 있으면 UTP 재전송에 맡긴다. 한도 초과나 복구 불가능한 전송 실패는 해당 연결에서 처리한다.
- LocalPairLauncher.RunOnlinePair는 프로젝트 ID와 로컬 플랫폼을 확인하고 두 창의 인터넷 탭만 연다. WPTT_LOCAL_PLAYER 빌드의 -wpttOnlineGuest 옵션은 별도 익명 프로필로 시작한다. 참가 코드를 인자로 넘기지 않는다. CheckOnlineSetup은 프로젝트 연결 형식과 로컬 참조 검사만 수행한다.
- 대기실과 세션 상태는 호스트가 관리한다. 별도 Lobby 서비스, 외부 매칭 서버, 호스트 이전, Steamworks 의존성은 없다. 접속 취소 또는 연습 복귀 시 늦게 도착한 연결을 폐기한다. 프로토콜은 클라이언트가 위치·점수·판정을 지정하지 못하게 한다.

## Phase 7 · 로컬 연출과 메뉴

- `SoloTrial.Start`가 기존 씬에 PauseMenu, RaceAudio, RacePresentation을 연결한다. PC 빌드의 첫 화면만 제목 메뉴다. PauseMenu가 LocalPlayerInput보다 먼저 Esc를 처리하고 보관된 입력을 비운다. 혼자 연습에서는 닫을 때 기존 timeScale을 복원한다. 대전에서는 빈 입력으로 네트워크 틱을 유지하고 경기 종료나 연결 해제 시 메뉴를 닫는다.
- `GamePreferences`가 PlayerPrefs의 WhoPutThatThere 접두사로 감도, 상하 반전, 효과음과 PC 화면 설정을 보관한다. `RaceOrder`는 완주 순위를 우선하고 진행 중에는 Sky Factory에서 +Z, 사용자 맵에서는 출발점부터 결승점까지의 3차원 축에 투영한 좌표를 사용한다. 동률이면 슬롯 번호순이다. 이 순위는 점수 판정에 쓰지 않는다.
- `RunnerVisual`은 보폭·태엽·선회와 충격 후 복원을 처리한다. 첫 기절 시 `ImpactRig`가 독립된 기준 몸체에 충돌체가 없는 Rigidbody 5개를 CharacterJoint로 연결한다. 표시용 회전만 모델에 섞고 회복하면 물리 오브젝트를 비활성화한다. 원격 로봇도 각 화면에서 따로 계산한다.
- `SkyFactoryMotion`은 충돌체가 없는 장식 그룹을 캐시한다. `RaceParticles`는 96개 슬롯과 동적 메시를 재사용한다. `RaceAudio`는 `EffectSamples`로 32kHz 모노 클립 12개를 만들어 둔다. 렌더 프레임의 상태 변화를 기준으로 재생해 예측을 다시 계산할 때 효과음을 반복하지 않는다.

## Phase 8 · 패킷과 플랫폼

- `RoomSnapshot`은 프로토콜 `0x57501100`을 사용한다. 플레이어당 16비트로 기본값과 다른 필드를 표시한다. 장치 발동 틱은 8개마다 1바이트를 먼저 보내고 발동 기록이 있는 장치에만 값을 붙인다. 누락된 필드를 기본값으로 되돌리므로 직전 패킷이 없어도 현재 상태를 복원한다. 좌표는 32비트 정밀도를 유지하고 수신 스트림과 BinaryReader를 재사용한다.
- 주자마다 타격 점수 2바이트, 체크포인트 순번+1(없으면 0) 1바이트, 복귀 보호 종료 틱 2바이트, 매달림 타이머 유무와 공중 도약 사용 여부 1바이트를 기록한다. 타이머가 0이 아닐 때만 실수 4바이트를 더 보낸다. 주자 1명당 28~101바이트다. 장치 560개가 전부 발동하고 모든 주자 필드를 넣은 보수적 크기는 13 + 70 + 560 × 4 + 16 × 101 = 3,939바이트다. 방 버전이 다른 상대는 최초 연결에서 거절한다.
- `Platform/RoomInvite`가 공백을 정리하고 영문·숫자 1~16자 코드를 검사한다. `DesktopInvites`는 복사·붙여넣기를, `LocalMultiplayer.PresentInvite`는 연결 전 입력란 채우기만 담당한다. 향후 Steam 초대도 이 메서드에 넘길 수 있다. Steamworks SDK와 앱 ID 의존성은 없다.
- `Tools/RoomSmoke.cs`, `DeviceSmoke.cs`, `MatchSmoke.cs`, `CreditSmoke.cs`는 독립 Mono 프로세스 간 TCP로 장치·입력 승인·점수를 대조한다. `VerifyWindows.cmd`는 `Tools/VerifyWindows.ps1`를 호출해 에디터에서 생성과 검사를 반복하고 두 모드의 XML이 모두 통과한 경우에만 `WindowsBuild.Create`를 호출한다. 이 메서드는 SkyFactory 씬을 StrictMode로 빌드하고 실행 파일, UnityPlayer.dll과 데이터 폴더의 존재를 확인한다.

### 네트워크 검사 시계와 오픈소스 활용

- `Tools/RoomSmoke.Wait`는 `Poll(0)`으로 소켓을 처리하며 실시간 12초 제한은 `Stopwatch`로 잰다. 대전 시간은 `MatchSmoke`와 `CreditSmoke`에서 명시적으로 전진한다. 한 번의 수신에 여러 상태가 도착할 수 있어 `ObserveCreditRoster`는 각각의 명단을 적용한 직후 정산 순서와 전원의 점수를 검증한다. 실제 게임의 시간 처리에는 적용하지 않는다. 예상하지 않은 퇴장과 응답 지연을 구분한다.
- [Toxiproxy 2.13.0](https://github.com/Shopify/toxiproxy/releases/tag/v2.13.0) 갱신 시 Linux amd64 바이너리 SHA-256과 [양방향 설정](https://github.com/Shopify/toxiproxy/issues/655)을 확인한다. `Tools/ToxiproxySmoke.py`에서 별도 프로세스로 실행하는 MIT 라이선스 시험 도구다. 게임과 ZIP에 배포하지 않는다.
- `Run Online Pair With Lag`는 Unity Transport 2.7.5의 `WithNetworkSimulatorParameters`를 사용한다. 에디터는 Play 종료 시 플래그를 지운다. 시험용 참가자는 `WPTT_LOCAL_PLAYER` 빌드에서만 두 인자의 조합을 검사한다. 배포 빌드에는 이 설정 호출을 컴파일하지 않는다.
- [OpenKCC의 지지점 속도](https://github.com/nicholas-maltbie/OpenKCC/blob/v1.5.0/Packages/com.nickmaltbie.openkcc/OpenKCC/Character/KCCMovementEngine.cs#L250-L275)와 [이동 발판 사례](https://github.com/nicholas-maltbie/OpenKCC/issues/19)를 참고해 기존 모터에서 관성을 계산한다. [OutlineFx의 렌더 타깃 조건](https://github.com/NullTale/OutlineFx/blob/934eb46689eb71c1ded0bced36a53659c16de7c1/Runtime/OutlineFx.Pass.cs#L97-L102)과 [RuntimeTransformHandle의 직교 카메라 사례](https://github.com/pshtif/RuntimeTransformHandle/issues/23)를 검토해 현재 직교 설치 화면에서 직접 윤곽선을 그린다. 세 패키지의 코드나 에셋을 포함하지 않았으며 기존 URP 렌더러를 유지한다.

## GitHub Actions와 Windows 빌드

- `Tools/CI/WorkshopSmoke.cs`는 선택형 .NET 검사다. 일반 검사를 통과한 뒤 `workshop` 인자를 주면 구매 순서를 제외한 중복 조합을 탐색하고 다층 코스의 승인·저장·공유 바이트를 비교한다.
- `.github/workflows/unity-windows.yml`의 checks 작업은 `Tools/CI/checks.sh`를 실행한다. .NET 8에서 NUnit 패키지 버전과 해시를 고정해 기존 LogicTestRunner와 RoomSmoke를 한 번에 컴파일한다. 인자 없는 CiChecks는 NUnit, 인자가 있는 CiChecks는 각 TCP 프로세스의 진입점이다. `WPTT_CHECKS_DLL`이 없으면 RunRoomSmoke는 기존 Unity 동봉 Mono로 컴파일한다.
- 인증 값은 main push 또는 main 수동 실행의 GameCI 단계에서만 주입한다. PR에서는 독립 검사만 수행한다. 라이선스를 사용하는 작업은 같은 동시 실행 그룹에서 하나씩 실행한다. GitHub 토큰 권한은 contents 읽기로 제한한다.
- 같은 Ubuntu VM 안에서 Windows Mono 에디터 이미지를 재사용한다. `ProjectSetup.Setup`과 내부 `ProjectValidator.Check`가 씬, 프리팹, 장치, 설정을 준비한다. Test Runner의 all 모드는 PlayMode와 EditMode를 각각 실행한다. `Tools/CI/verify.py`에서 두 XML 집계와 게임 어셈블리를 대조하고 성공하면 `WindowsBuild.Create`가 실행된다. 로컬 Windows 명령의 별도 Setup 반복 검사도 유지한다.
- `Builds/Windows64_*` 중 이번 작업이 생성한 폴더 하나만 허용한다. PE x64 실행 파일과 UnityPlayer, Mono·게임 어셈블리, 데이터를 확인해 별도 출력 폴더에 복사한다. 디버그 백업은 제외하고 한글 폰트 고지를 추가한다. 리포트와 플레이어는 서로 다른 아티팩트다. Unity가 생성한 에셋은 저장소로 자동 커밋하지 않는다.
- `Tools/CI/cloud.py`가 수동 입력 `project_id` 또는 저장소 변수 `UNITY_PROJECT_ID`를 확인한다. 검사가 끝난 CI 작업 공간의 생성된 PlayerSettings에만 적용한다. `WindowsBuild.Create`에서 `Application.cloudProjectId`, 패키징 후 `globalgamemanagers`를 대조한다. 공개 ID가 없으면 Local, 있으면 UGS로 ZIP을 구분하며 서비스 활성화와 실제 접속은 별개다.
