# Who Put That There? 구조

## 0.36 코스 지형과 시상식

- `CourseSkyline`과 `DistrictPanorama`에서 기존 배경 조형 한 자리를 `LandmarkBerth`가 고른 코스별 모델에 배정한다. `LandmarkMesh`는 꼭짓점과 색상, 법선을 합친다. 스카이라인의 렌더러 수를 유지한다.
- `CourseSeams`가 같은 높이에서 맞닿은 방향과 변형 정보를 구한다. `CourseTileMesh`에서 `CourseIslands`의 주제별 단면을 여러 높이에 쌓고 `CourseMould`로 모서리를 둥글게 만든다. `DeckCoating`은 실제 치수에 맞춰 인쇄한다. 코스 파일, 호스트 충돌체와 설치 검사는 유지한다.
- `WindupInk`는 가까운 로봇에만 외곽을 덧그린다. `RunnerShade`는 발아래 지지면을 따라간다. `ImpactCascade`가 마지막 장치 틱과 맵 함정 진입을 읽어 일회성 연쇄 효과를 만들고 `CameraReaction`은 내 주자의 충격에 반응한다. 점수 계산과 별도로 관리한다.
- `DeviceDisplay`는 상점의 실제 `DeviceView`를 충돌 없이 하나의 768×768 텍스처에 3×3으로 렌더링한다. 카드가 자기 칸을 잘라 쓰고 회전하는 동안 최대 초당 30회 갱신한다. 그래픽 장치를 쓸 수 없으면 기존 아이콘을 표시한다.
- `MatchHud.ShowAwards`는 최종 라운드의 `RoundResult`에서만 열리고, `AwardShow`는 `RoomSession.Remaining`으로 승강대와 명패의 좌표를 계산한다. `Showroom`의 로봇과 `TrophyStage`의 트로피를 같은 1280×720 무대에 그린다. `AwardHud`가 내 순위와 종이 조각을 덧그린다. 건너뛰기는 해당 `RaceId`만 기억한다. `FinalResult`를 받으면 기존 결과 화면으로 넘어간다.
- 로컬 에디터 촬영 중에만 `UiReel`이 `LocalMultiplayer.CaptureInterval`을 지정한다. 평소에는 0이고 플레이어 코드에는 포함되지 않는다. 일반 대전과 온라인 방에서는 기존 시간 측정을 사용한다.

## 0.35 지형과 로봇 연출

- `CourseTerrain.ProfileFor`는 현재 코스의 움직이는 장치, 출발·결승의 높이 차와 거리를 검사한다. 테마와 조합해 도전·교통·기본 코스의 모양을 구분한다. 제목과 언어에 의존하지 않는다. `CourseTileMesh`의 `CourseDeckDetail.cs`는 단면과 보강재를, `CourseSigns.cs`는 출발과 도착 표장을 만든다. 기존 4개 서브메시와 개별 조각의 물리 크기를 유지한다.
- `DeckPrint.Sample`은 테마와 지형 유형별로 안료와 압인 높이를 분리한다. 시계판, 물결, 사탕 띠는 한 픽셀의 네 지점을 평균해 128×128 텍스처에서 곡선의 계단 현상을 줄인다. `DeckCoating`에서 경계를 감아 이웃 높이를 읽고 법선 지도를 만든다. 두 텍스처는 테마·유형별로 한 벌, 도료는 원래 재질까지 구분해 캐시한다. 게임 중 성능 우선으로 전환하면 법선 효과만 끈다. 원래 URP 재질과 저장한 맵의 색 값은 유지한다.
- `FactoryDocks`는 기본 맵에서 `DispatchLine` 장식을 하나의 추가 메시로 묶는다. `DeckDetails`와 함께 숨기고 해제한다. 카메라와 게임 레이에 영향을 주는 충돌체를 만들지 않는다.
- `RobotAct`는 현재 동작의 경과 시간과 기절·함정 상태를 자세와 표정으로 변환한다. `WindupRig`가 기존 눈에 `WindupFace`의 공유 메시를 적용한다. 이동 모터나 방 패킷에 감정 값을 기록하지 않는다. `Showroom`의 시상식은 로컬 진입 시점을 기준으로 재생한다.
- `ToyUi`가 창과 계기판의 가장자리를, `ToyControls`가 버튼의 포커스와 눌림을, `ToyMarks`가 모드 그림과 시상대 표시를 그린다. 입력은 기존 `MenuFocus`와 `GUI.Button`이 처리한다. 눌림과 복귀는 내부 표면에만 적용한다.

## 0.34 화면 표시와 검증

`RoomLayout`, `BuildHud.ShopLayout`, `MatchHud.BoardLayout`이 각각 메뉴·상점·순위의 표시와 클릭에 쓸 좌표를 만든다. `OutfitPreview`는 한 명, `Showroom`은 대기실이나 시상대의 주자를 렌더한다. 미리보기의 회전판은 `Showroom.Plinth`가 만들어 해제한다. 플레이어의 이동·장치 충돌에는 관여하지 않는다.

`UiLabel`은 기존 IMGUI 스타일에서 폭과 줄 높이를 확인한다. `MultiplayerHud`는 주행 중 그리는 패널을 해당 프레임의 `RaceNameplates`에 등록한다. 상호작용 대상부터 이름표 자리를 확보한다. 빈 공간이 멀면 그 프레임의 이름표를 생략한다. 점수판을 열면 이름표를 그리지 않는다. 게임 상태나 방 통신을 바꾸지 않는다.

`Tools/Capture/UiReel.cs`는 직접 선택한 촬영 검사에서만 PlayMode 테스트에 넣는다. 에디터용 측정 콜백은 `Repaint`가 끝나면 해제한다. 배포용 코드에는 에디터 API와 저장 경로를 넣지 않는다.

## 의존 방향

- `Assets/_Project/Scripts/WhoPutThatThere.asmdef`는 런타임 코드다. UnityEditor는 참조하지 않는다. 온라인 어댑터에서만 Unity Transport, Collections, Core, Authentication과 Multiplayer Services API를 사용한다.
- `Scripts/Network`의 방·전송·패킷과 RunnerPose는 순수 C#으로 작성했다. 좌표는 System.Numerics.Vector3를 사용하고 PlayerMotor에서 변환한다.
- `Editor/WhoPutThatThere.Editor.asmdef`는 런타임과 URP를 참조한다. 씬을 직접 생성하는 코드는 플레이어 빌드에 들어가지 않는다.
- `Tests/Editor`와 `Tests/PlayMode`는 별도 테스트 어셈블리다. 실제 생성 프리팹을 읽는 PlayMode 검사는 에디터에서만 실행한다.

## 화면과 입력

- `ProjectSetup.FontPath`는 [Pretendard Bold 원본](DESIGN_REVIEW.md#글꼴과-배포)을 참조한다. `TrialHud`가 같은 Font 참조를 로컬 입력, 메뉴, 대기실과 설치 HUD에 넘긴다. 메뉴에서 측정한 닉네임은 화면용으로만 보관한다. 기존 맵 파일 형식과 이름 전송은 변경하지 않는다.

- `RoomLayout`이 1056 기준 폭과 대기실 영역을 정의한다. `RoomLayout.Choice`는 화면에 코스와 함정 이름만 준비하고 선택할 때만 지형을 생성한다. `RoomLayout.Placeholder`는 180ms 이상 걸리는 방 연결과 로봇 미리보기의 자리를 확보한다.
- `MultiplayerHud.ControlFill`은 포인터 피드백에 쓸 색만 계산한다. `MenuFocus`는 직전 Repaint의 조작 가능한 사각형을 재사용한다. 이전 버튼이나 값 감소 버튼이 활성화돼도 사용자가 선택한 동작이 유지된다. `CourseShelf`는 두 화면의 번호와 미니맵, 슬롯 유효성을 공유한다.
- `MultiplayerHud`가 멀티플레이 폼을 표시할 때 `OutfitPreview`의 로봇 한 대를 사용한다. 페인트를 바꾸면 모델의 속성만 갱신한다. 꾸미기, 연결, 대기실로 이동하거나 HUD가 비활성화되면 프리뷰와 카메라를 반환한다. 그래픽 장치를 쓸 수 없을 때는 `WindupBadge`가 태엽 로고를 표시한다.
- `MatchHud.Inspect`는 호스트가 정산한 주자별 `ScoreBreakdown`을 표시한다. 결과에서 선택한 주자가 나가면 자기 내역으로 돌아간다. `ReportHud`는 표의 열과 언어만 바꾸며 내보내기 형식은 `RoomReport.ToTsv`가 유지한다.
- 메뉴에서 돌아온 한 프레임에는 `LocalPlayerInput.RecordMovement`가 이동과 달리기만 보존한다. 대기실의 뒤로 가기는 주행 입력이 꺼져 있어도 `MultiplayerHud`가 처리한다.

## 0.33 주자 간 상호작용

- `LocalPlayerInput.CommandBuffer`에서 버튼을 누른 순간만 보관하고 `PlayerCommand`와 `MoveButtons.Rescue` 또는 `Shove`로 전달한다. 기존 입력 한 바이트의 32·64 비트를 사용한다. 클라이언트는 상대나 밀어낼 속도를 지정하지 않는다. 누락된 입력을 보완할 때 이동·달리기만 반복한다.
- `NetworkRace.HostStep`에서 모든 주자의 해당 틱 이동·장치 충돌을 처리한다. 호스트의 `TrapInteraction.Record`는 행동 버튼을 최대 8틱 동안 보관한다. 복귀하거나 순간이동하면 해당 입력을 버린다. `Resolve`는 거리와 자격을 비교한 뒤 `NetworkRace.ClearPath`에서 몸통 사이의 지형 가림을 확인한다. 동시에 같은 주자를 선택한 경우 구조, 거리, 슬롯 순으로 결정한다. 한 틱의 후보를 확정한 뒤 속도를 바꿔 슬롯 처리 순서에 따른 연쇄를 막는다.
- `MapTrapRules.React`는 주자의 상태와 속도를 정한다. 밀린 방울은 `RunnerPose.TrapPushed`와 수평 속도로 이동을 이어 간다. 기존 모터와 참가자 보정이 `Advance`를 사용한다. 확정한 입력을 재실행해도 상대를 다시 밀지 않는다. 첫 판정 틱에 스냅샷을 보낸다.
- `RoomPlayer.Contact`에는 24틱 동안 누가 어떤 함정에 어떻게 개입했는지 남긴다. `TrapActionHud`, `DeviceSignals`, `RunnerVisual`과 `RaceAudio`가 이 상태를 읽는다. 주자가 퇴장해도 이미 바뀐 속도는 보존하고 연결선을 정리한다. `ActionCooldown`은 행동한 사람에게만 적용하며 함정 재진입 보호와 분리한다.

## 0.32 코스 함정

1. `TileKind.Taffy`부터 `Wreck`까지의 조각을 고정된 상판 위에 배치한다. `CourseLayout`은 상판과 겹침을 확인하고 `BuildField`는 모델보다 넓은 발동 반경까지 장치 설치에서 제외한다. 코스 타일 160개 예산에 포함되며 플레이어 장치 번호나 소유권은 부여하지 않는다.
2. `DeviceSimulation`은 맵이 확정될 때 함정 번호만 모아 둔다. 호스트는 각 틱에서 출발·도착 위치를 잇는 선분과 발동 원기둥의 최초 교차를 계산한다. `MapTrapRules`가 30Hz 기준 예고·발동·휴식, 지속 시간, 주자별 보호 시간을 정의한다. `CourseTerrain`과 `MapTrapModel`은 같은 시계를 사용한다.
3. `RunnerPose`에 조각 번호와 남은 시간을 기록하고 접촉 틱에 상태를 전송한다. 참가자는 번호로 함정 종류를 복원하고 `CourseDevices.Move → PlayerMotor.AdvanceTrap`에서 호스트와 같은 입력을 다시 적용한다. 위치 변경은 기존 모터의 바닥·벽·천장 충돌을 통과한다. `RoomSnapshot`은 함정·보호 비트 동시 설정, 잘못된 조각, 0 또는 최대치를 넘긴 잔여 시간을 거절한다.
4. `DeviceSignals`와 `MapTrapSignals`가 보간 중인 로봇을 따라간다. `BubbleShells`는 피격 때 구체를 표시하고 해제 때 숨긴다. HUD와 `RaceAudio`는 같은 주자 상태를 읽는다. `WorkshopControls.Palette.Traps`에는 별도 페이지 번호를 둬 장치 탭의 현재 위치를 유지한다.

## 0.31 코스와 화면 처리

- 공식 코스 생성기는 본선 배치 후 `CourseAttractions`에서 경로를 확장한다. 지도 교환 때 `CourseCodec`으로 직렬화한 실제 지형과 장치를 보낸다. 수신자와 저장 파일에 분기를 다시 추가하지 않는다. 사용자 맵의 경로와 프로토콜을 유지한다.
- `CourseMould`와 `CourseTileMesh`는 충돌체와 별도로 상판과 몰딩의 정점, 법선과 UV를 만든다. `DeckCoating`과 `FactoryPanels`가 테마의 표면을 입힌다. Setup이 `SurfaceVariants.Prepare`로 URP Lit의 `_NORMALMAP` 키워드가 켜진 기준 재질과 법선 텍스처를 준비한다. 이름이 같은 기존 생성물은 유지한다.
- `FactorySky`와 `DistrictSea`는 방향광과 시간, 테마를 이용한다. 하늘빛이 비치는 효과는 셰이더에서 계산한다. 반사용 카메라와 네트워크 메시지를 더 만들지 않는다. `VisualBudget`은 성능 우선을 적용할 때만 URP 에셋을 복제하며 해제하면 원래 품질 설정으로 돌린다. `FrameMeter`의 180개 표본은 F9를 켠 동안에만 갱신한다.
- `KineticMotion`이 제공하는 탑승면과 `KineticModel`이 만드는 차체 진동·먼지·파편을 분리했다. 렌더링 때 같은 틱에서 효과를 복원한다. `TransitSound`는 재예측한 틱에서 중복 재생을 막고 소리마다 가까운 발생 위치를 고른다. `RunnerMotion`이 낙하 속도와 충격 방향을 표시 동작에 전달한다. `CameraReaction`은 화면을 최대 12cm 옮기며 벽이나 급격한 위치 변경에 대응한다.
- [접속과 성능 검사](GITHUB_ACTIONS.md)는 명시적으로 켠 경우에만 외부 서비스나 촬영을 사용한다. 열차 위의 서버 위치와 두 참가자에게 전달된 스냅샷은 동일한 150틱에서 대조한다.

## 생성 경로

`ProjectSetup.Setup`이 필수 폴더, 한글 폰트, URP 렌더러와 파이프라인, Product Name을 준비한다. 기존 URP 설정이 있으면 존중하고 다른 파이프라인이라면 중단한다. 임시 추가 씬에서 캐릭터와 맵을 각각 조립해 프리팹으로 저장한다. `Art`는 색상별 Lit 머티리얼을 공유하고 기본 도형의 콜라이더를 제거한다. 실제 지면에만 BoxCollider를 다시 붙인다.

`CharacterBuilder`가 캡슐 아래의 별도 시각 모델을 만들고 `SkyFactoryBuilder`가 구역별 발판과 배경을 만든다. `RaceCourse`가 출발 Transform, 결승 BoxCollider, 추락 높이를 보관한다. 생성한 SkyFactory 씬은 프리팹 두 개, 로컬 입력, 메인 카메라와 AudioListener, 방향광, SoloTrial과 HUD를 연결한다. 빌드 목록에 씬을 등록하고 `ProjectValidator`가 필수 연결, URP, 폰트와 입력 모드를 검사한다. 재실행 시 기존 파일을 그대로 사용한다. 새 URP 렌더러에 패키지의 PostProcessData와 기본 리소스를 연결한다. 기존 파이프라인은 기본 렌더러 인덱스와 참조를 검사한다. Setup은 씬을 만들기 전에 플레이어와 맵 프리팹을 확인한다. 씬의 SoloTrial과 TrialHud는 같은 오브젝트에 있어야 한다. 장치 표식은 자신의 프리팹 안에 있어야 하며 발판 충돌체는 확정된 복제본이 생성한다.

## 태엽 로봇과 장치 표시

- **모델 변환을 맡은** `Tools/Art/ExportWindup.py`는 Blender 원본의 주황 로봇을 중립 자세로 펴고 좌표·법선·삼각형 순서를 Unity로 변환한다. `Models/Windup.bytes`에 WPT1 헤더, 15개 관절과 15개 메시를 저장한다. `WindupBaker.Ensure`가 Setup 때 바인드 포즈와 메시, 12색 팔레트와 재질을 `ScriptableObjects/Resources/Windup023.asset` 하나에 저장한다. 원본 해시나 참조가 다르면 기존 파일을 덮어쓰지 않고 오류를 알린다.
- **관절 동작을 담당하는** `WindupRig`의 몸통·머리·태엽과 좌우 어깨·팔꿈치·손목·엉덩이·무릎·발목은 같은 관절 계층을 공유한다. 각 기계 부품이 휘지 않도록 정점마다 한 관절에 가중치 1을 준다. 본체와 작업복은 화면 높이 비율 11.5%를 기준으로 9,718 / 3,826 삼각형을 사용한다. 바이저·표정·배지·안테나 및 선택 장식은 별도다. `RunnerVisual`이 보폭과 충격을 계산하고 `ImpactRig`에서 받은 물리 회전에 손발의 회복 동작을 더한다. 발바닥 기준점은 접지 보정에만 쓰며 콜라이더를 추가하지 않는다.
- **꾸미기 화면**에서 `OutfitMenu`는 임시 외형을 보관한다. `OutfitPreview`의 모터 없는 복제본에서 회전·동작을 확인하고 저장하면 `WhoPutThatThere.Outfit`을 갱신한다. `WindupWardrobe`는 기존 `Windup023`을 유지하며 새 부품 9개를 처음 요청할 때 각각 한 번 만들어 두 LOD와 미리보기에서 공유한다.
- **외형 번호**는 `RoomOutfit.Encode`가 머리 8종 × 눈 5종 × 작업복 6종을 1바이트로 지정한다. 기존 0–35는 그대로다. 36–71은 새 머리와 기존 눈·작업복, 72–119는 모든 머리와 새 눈·기존 작업복, 120–239는 새 작업복 조합이다. 240 이상은 거절한다. 번호는 `Hello`와 명단으로만 전송한다. 방장이 정하는 색상은 독립적이다.
- **동작**은 `RobotAct.Key`가 읽고 `RobotAct.Sample`이 경과 시간으로 관절·얼굴 값을 계산한다. `RoomSession`의 `RoomGestures.cs`에서는 인사, 환호, 꾸벅 요청만 받는다. 호스트가 연결 슬롯, 경기 번호, 대기실·레이스 단계, 주자의 완료 여부와 2초 간격을 확인하고 `Packet.Gesture`로 슬롯을 붙여 배포한다. 수신 시각부터 1.75초간 재생한다. 명단 갱신은 동작을 유지하고 경기나 단계가 바뀌면 무효화한다. 승리와 패배는 판정 결과로 정한다. `RunnerVisual`은 지상 동작에만 합성하고 모터, 캡슐과 자세 패킷을 바꾸지 않는다.
- **장치 외형**은 `DeviceView.Spawn`이 생성한 복제본에 `ToyDeviceShell`이 둥근 금형과 `ToyDeviceDesign`의 종별 장식을 붙인다. 같은 종류끼리 메시를 공유한다. 예고·붕괴·회전은 기존 축을 따르며 설치 외곽선은 `ToyPlacementGuide`에서 교체한다.
- **시각 효과**는 `RacePresentation → DeviceSignals → DeviceStrokes → SignalMesh` 순으로 그린다. 반복 궤적은 표시 틱, 접촉은 호스트가 확정한 장치와 틱, 지뢰·용암·가짜 바닥은 장치 발동 기록을 쓴다. 주자별 접촉 두 건을 보관하며 재수신을 무시한다. 보호와 접촉부터 그리고 카메라 주변 28m 내 장치 최대 48개의 반복 연출을 추가한다. URP 투명 메시의 한도는 사각형 2,048개다. 이 한도는 충돌 판정 수에 영향을 주지 않는다.

## 혼자 연습의 한 프레임

1. `LocalPlayerInput`이 키보드·마우스와 `ControllerInput`의 Windows XInput 축을 읽어 `RaceCamera.Look`의 수평각 기준으로 월드 방향을 계산한다. 점프와 다이빙은 누른 순간만 `PlayerCommand`에 담는다.
2. `PlayerMotor.Simulate`가 한 프레임을 최대 1/60초 간격으로 나눠 보정한다. 발판의 로컬 접점을 월드로 변환해 탑승 이동을 적용하고, SphereCast로 경사와 접지를 판단한다. CharacterController.Move가 충돌을 해결한다. 2번 레이어는 플레이어끼리의 충돌과 바닥·카메라 검사에서 제외한다. 지형은 Default다.
3. 지면에서 떨어진 직후의 점프 허용 시간과 착지 직전의 입력 보관 시간을 분리한다. `PlayerSurface`가 있으면 가속과 제동 배율을 사용한다. `ApplyKnockback`은 외부 속도 변화와 기절 시간을 주입한다. 이 두 확장점은 장치 구현 전에도 테스트할 수 있다.
4. 실행 순서 30의 `SoloTrial`이 캡슐 중심의 이전·현재 위치로 결승선 통과를 확인한다. `TrialClock`은 Unity에 의존하지 않고 Ready → Running → Finished와 세션 최고 기록을 관리한다. 리스폰은 모터와 카메라 위치를 동시에 초기화한다. 재도전은 현재 기록과 추락 횟수도 초기화한다.
5. `RunnerVisual`은 LateUpdate에서 속도와 상태에 맞춰 자세, 태엽, 눈, 착지 변형을 바꾼다. SetTint는 MaterialPropertyBlock을 사용한다. `RaceCamera`는 상하각을 제한하고 장애물 앞에서 즉시 거리를 좁힌 후 천천히 복귀한다. 급강하·넉백 중에는 시선을 돌리지 않고 추적점과 실제 중심점 사이의 거리를 `maxFollowLag`(기본 1m) 이내로 유지한다.
6. `TrialHud`는 IMGUI로 상태를 읽어 시간, 추락 횟수, 코스 진행률과 안내를 그린다. 진행률은 경로의 실제 길이 대신 출발점에서 결승까지의 수평축에 투영한 값이다. 기본 문구는 `TrialText`에서 읽고 현재 언어에 맞춰 표시한다.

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

`LayerFilter`는 전체, 기준 높이 이하, 현재 한 층(기준 높이보다 1m 낮은 경계 제외)의 표시·클릭·드래그·연결 조건을 통일한다. 포털 입구와 출구는 각자 높이에서 보인다. `CourseLayers`는 레이아웃 교체와 장치 수 변화 시 층별 범위와 개수를 갱신한다. `CourseTerrain`은 같은 순번의 동일 조각을 유지하고 `CourseDevices.RefreshWorkshop`은 장치 종류와 포털 색상이 같으면 뷰를 재사용한다. 필터는 편집 시에만 쓰며 저장과 설치 검증은 전체 맵을 대상으로 한다. 층 필터 자체는 저장하지 않는다.

1. `PauseMenu`에서 `LocalMultiplayer.OpenLab`으로 들어간다. `RoomSession.StartLab`은 연결을 열지 않고 한 명을 생성한다. 장치 25종과 시간 제한 없는 Building 상태에서 `SetLabPlaying`으로 Racing에 들어간다. 주행과 재시작 시 RaceId를 바꿔 기존 장치 효과를 정리하고 같은 `NetworkRace`와 `DeviceSimulation`으로 시험한다.
2. `BuildController`와 `BuildFlight`가 설치 카메라의 두 투영 방식, 비행 속도 보간, 숨긴 층과 장치 조준을 관리한다. 설치 종료 시 원래 카메라와 클리핑 거리를 복원한다. `WorkshopControls`가 입력을, `WorkshopHud`가 도구함과 파일 창을 맡는다. `CourseWorkshop`은 직전 코스 사본으로 최대 40회의 실행 취소와 다시 실행을 지원한다. 저장 시점을 기억하고 되돌린 뒤 새로 편집하면 이전 분기의 복원 목록을 비운다. `CourseLibrary`는 파일명을 슬롯 번호로만 결정하고 임시 파일 기록이 끝나면 교체한다.
3. `CourseLayout`은 종류, 중심 좌표, 높이, 회전, 치수, 색상 번호, 장치, 이름과 `Theme`을 가진다. `CourseTerrain`과 `CourseTileMesh`가 실제 상판 메시와 충돌체를 만들고 이전 `RaceCourse`의 출발·결승 참조를 교체한다. 원래 코스에 돌아갈 때 숨겼던 객체와 참조를 복구한다. 실제 지형은 `BuildField`를 생성한 것과 같은 치수를 쓴다. 장치 높이와 겹침 여부는 새 지형에서 다시 계산한다.
4. 저장과 방 전송은 같은 `CourseCodec`을 쓴다. 기본 지형은 형식 1, 구조물·장식은 형식 2, 크기·벽·난간·체크포인트와 0.13.0 장치는 형식 3으로 보존한다. 이전 파일은 그 버전의 범위와 겹침 규칙을 검사한다. 확장 영역, 다층 구조, 색상, 자유 게이트 또는 신규 장치가 포함되면 형식 4로 저장한다. 배경 테마 코스는 형식 5, 테마와 관계없이 움직이는 지형이 있으면 형식 6을 쓴다. 어떤 코스든 고유 함정을 포함하면 형식 7을 우선한다. WPTT 헤더와 UTF-8 이름 뒤에 최대 160조각과 사전 장치 160개를 기록한다. 장치 설정은 별도 메시지로 전달하며 경로와 실행 코드는 전달하지 않는다.
5. 방장의 `SelectCourse`는 대기실에서만 허용된다. `RoomCourse`가 지형과 장치를 검증한 뒤 달라진 코스를 동기화하고 참가자 준비를 해제한다. 늦게 들어온 플레이어는 명단보다 먼저 코스를 받는다. 저장 맵은 상대 PC에 자동 기록하지 않는다. 설치 목록은 중립 장치(Owner −1, Round 0) 뒤에 각 라운드 승인분을 이어 붙인다. 장치 귀속은 16비트이며 65535가 귀속 없음이다.

### 공식 코스와 테마

- `OfficialCourses.Create`가 새 지형, 체크포인트와 중립 장치를 만든다. `Route`는 광장 좌표와 너비를 받아 경사로, 계단과 평지를 연결한다. `Ribbon`, `TwinClocks`, `NightShift`, `Railway`, `Quarry`에 서로 다른 지름길과 복구 동선을 더했다. `Archipelago`는 섬과 복귀 구역을 독립적으로 만든다. 기존 `CourseRoutes.Tower`는 200m 예제 코스로 남는다. 모두 기존 `CourseTerrain`과 `BuildField`를 거친다. 공식 코스마다 별도 씬을 생성하지 않는다.
- `ChallengeCourses.Create`는 도약탑과 용광로의 지역별 진행 축을 바꾸며, 교차전은 지상 다섯 레인에 고가 횡단로 두 곳을 더한다. 일반 6종과 도전 3종은 기존 형식 5로 좌표와 장치를 직접 보낸다. 클라이언트가 제목으로 지형을 다시 생성하지 않는다.
- `CourseTileTrim`은 상판·측면·하부와 광장 화살표를 기존 4개 재질 슬롯에 그린다. `CourseTerrain`은 크기와 테마에 맞춘 메시를 재사용한다. 기존 규격의 충돌체와 설치 판정은 유지한다. `ClockworkHeart`는 96m 시계탑의 중앙 안전 반경 9m를 확인하고 지형 편집이나 설치 중에는 숨긴다.

- `WorkshopHud`의 새 맵은 `CourseWorkshop.Change`로, `MultiplayerHud.DrawCoursePicker`의 방장 선택은 `RoomSession.SelectCourse`로 들어간다. 두 경로 모두 `ResolveCourse`에서 전체 지형과 사전 장치를 다시 검사한다. `CourseLayout.Clone`은 테마를 보존하며 대기실 중복 검사에는 테마를 포함한다. 제목만 보고 테마를 추론하지 않는다.
- `RacePresentation`이 현재 방의 레이아웃을 `SkyFactoryMotion.Tick`에 넘긴다. `DistrictModels`가 테마별 고정·가동 메시를 만들고 `CourseSkyline`이 각각 두 메시와 8색 재질을 공유하는 테마역 여섯 곳을 코스 경계 밖에 배치한다. 충돌체를 만들지 않으며 설치 때는 숨긴다. 테마 전환과 종료 때 전용 메시, 재질, 텍스처와 오브젝트를 해제한다. `FactoryDaylight`는 테마에 맞춰 하늘, 안개, 주변광과 태양을 조정하고 한밤의 작업장에서만 별을 켠다.

### 움직이는 지형과 재동기화

- `KineticCourses.Create`가 회전교·열차·빌딩과 고정 역, 체크포인트와 중립 장치를 만든다. `CourseLayout`은 최대 12개를 허용한다. 회전교는 32×32m, 열차는 8×46m, 빌딩은 10×10m를 예약한다. `BuildField`에서도 움직일 구역을 막아 고정 지형에만 장치를 승인한다.
- `KineticMotion`이 타일 방향과 30Hz 레이스 틱으로 각도·이동량·붕괴를 계산한다. `NetworkRace.AdvanceCourse`는 지형과 장치를 옮기고 물리 변환을 동기화한 후 모터를 실행한다. `KineticDeck`은 탑승 판정용 키네마틱 물체와 보간용 모델을 분리한다. 붕괴 중에는 지지면을 끄고 모터의 중력으로 떨어뜨린다. 무너지는 조각에 별도의 물리 판정을 두지 않는다.
- 참가자는 호스트 스냅샷의 틱으로 발판을 되감고 원격 주자의 접점을 기록한 뒤 자신의 자세를 복원한다. 미확인 입력마다 한 틱씩 지형과 모터를 재실행한다. 두 자세가 같은 발판 위에 있으면 `RiderBlend`가 발판 기준 위치를 보간해서 현재 화면의 발판 위에 그린다. 공중, 복귀와 발판 변경 시 이전 기준을 버린다. 호스트 충돌 판정과 입력 패킷은 이 표시 보정과 독립적이다.
- `CourseTerrain.PresentSurfaces`가 모델과 효과를 갱신한다. `KineticModel`은 같은 구조의 부품 메시와 팔레트를 공유하며, 마지막 사용자가 나갔을 때 해제한다. `DistrictPanorama`는 하층 구름, 도시, 랜드마크와 비행선을 배치한다. `DeviceSignals.Landing`은 주자 아래 최대 16m까지 실제 표면을 조회한다.

### 다층 코스와 형식 4~6

- 형식 6은 코스 함정 없이 움직이는 지형이 있을 때에만 사용하며 기본 테마 0도 허용한다. 상태 패킷에 매 프레임 변환을 넣지 않는다. 방에는 같은 통신 버전의 클라이언트만 들어올 수 있다. 형식 1~5의 저장 맵은 그대로 읽는다.

- 조각당 8바이트를 쓴다. 종류 1바이트, X·Z 각각 부호 있는 16비트, 높이에서 최저 높이 −2m를 뺀 값 1바이트, 방향 2비트와 색상 3비트를 합한 1바이트, 폭·길이 각 4비트다. 치수 0은 기본값, 나머지는 2m 단위다. 색상은 0이 기본, 1~7이 공용 팔레트다. 색만 바뀐 조각은 메시와 충돌체를 그대로 재사용한다.
- 형식 4~6의 사용자 장치 좌표는 X·Y·Z를 0.5m 단위 부호 있는 16비트로 기록한다. 포털은 입구·출구와 종류·회전을 합쳐 14바이트다. 최장 한글 이름과 최대 조각, 포털 160쌍을 넣으면 형식 4는 3,589바이트, 형식 5는 3,590바이트다. 코스 상한은 3,600바이트이고 패킷 상한은 4,096바이트다. Sky Factory와 이전 슬롯은 실수 높이를 보존한다.
- 형식 5는 사용자 지형 플래그 바로 뒤, 이름 길이 앞에 `CourseTheme` 1바이트를 넣는다. 값은 Candy 1, Clockwork 2, Bubble 3, Midnight 4, Express 5, Scrap 6이다. 다른 번호나 고정 지형을 지정한 형식 5는 거절한다. 형식 1~4는 Sky 0으로 복원한다.
- `CourseTile.SeparateLayer`는 아래 조각의 가장 높은 끝과 위 조각의 하부 구조를 대조한다. 기본 간격은 5m이며 철골, 피스톤, 결승 아치에는 여유를 더 둔다. 사용자 코스는 X·Z 각각 −256~256m, 지면 높이 −2~200m, 출발·결승 높이 0~200m 범위다. `CourseTerrain`은 두 광장의 높이와 회전을 실제 출발 변환과 결승 판정 상자에 적용한다. 고정 Sky Factory는 기존 경계를 유지한다.
- `BuildField`는 배치와 포털 출구를 별도로 검사한다. 미리보기와 구형 파일은 요청 높이에 가장 가까운 지지면으로 보정한다. 사용자 코스의 설치 확정은 호스트가 계산한 높이와 요청 높이가 일치해야 한다. 겹친 층의 기둥들을 함께 평균 내지 않도록 먼저 층을 고른다. `BuildController.BridgePoint`는 코스가 바뀔 때만 상판과 가능한 중간 높이를 모은 뒤 매 프레임 해당 후보에만 광선을 투영한다.
- `CourseTerrain.SetCeiling`은 기준 높이보다 높은 조각의 메시와 충돌체를 함께 숨긴다. 드래그, 클릭과 연결도 같은 높이 제한을 적용한다. 주행 전에 전체 층을 복원한다. 지형을 옮기거나 지워서 남은 장치가 5m 이상 다른 층으로 이동하게 되면 `KeepsDeviceLayers`가 편집을 거절한다. 함께 선택한 장치에는 먼저 높이 이동량을 반영한다.

### 맵 보관과 검증

- `CourseLibrary`는 기존 슬롯 1~6의 파일명을 유지하며 30개까지 지원한다. `CourseShelf`는 창을 열 때 파일을 읽고 `CourseMiniMap`은 캐시된 타일과 장치에서 미리보기와 현재 지도 좌표를 계산한다.
- `CourseWorkshop.RecordClear`는 F5 주행 종료 직전 완주자의 지형·장치 사본을 이름과 분리해 보관한다. 복사 버튼을 누르면 테마를 포함해 비교한다. 형식 1~4에는 `WPTT4-`, 형식 5에는 `WPTT5-`, 형식 6에는 `WPTT6-`, 형식 7에는 `WPTT7-`를 붙여 코스 바이트를 Base64로 공유한다. 접두사와 실제 형식이 다르면 가져오기를 거절한다. 명시적 붙여넣기에서만 클립보드를 읽는다. 길이·형식·코스·장치를 검증한 뒤 편집 이력 한 단계로 반영한다. 이 검사는 로컬 편집 도우미이며 파일과 방 전송은 기존대로 작동한다.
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
- `CourseSelection`은 회전 기준점용 순서 목록과 지형·장치 번호별 선택 여부를 함께 유지한다. 드래그 프리뷰와 화면 윤곽선은 선택 항목마다 목록을 검색하지 않고 번호로 확인한다. `CourseTile.Overlaps`는 최대 폭보다 멀리 있는 쌍을 먼저 제외한다.
- `Compose`는 원본 중심을 기준으로 각 묶음을 같은 각도로 돌리고 첫 간격에 순번을 곱해 최대 16개를 복사한다. 포털 입구와 출구에 같은 변환을 적용한다. `CopyLimit`은 원본을 제외한 남은 슬롯 수로 계산한다. `CourseWorkshop.PreviewGroup`은 반복 중 장치가 다른 층으로 밀리는지도 검사한다. 카메라 뒤의 교점은 허용하지 않는다.
- 원본, 위치, 회전, 높이, 복사 개수가 달라지면 후보를 다시 만든다. `RoomSession.TryPreviewLayout`과 실제 적용 경로가 같은 `ResolveCourse`를 써서 바닥을 바꾼 뒤 장치 높이·경로·간격과 출구를 다시 검사한다. `SelectionHud.cs`는 사용 중인 카메라에 투영한 설치 면적과 방향을 그린다. 미리보기가 충돌체나 원본을 변경하지 않는다.
- 최종 확정만 `CourseWorkshop.Change`를 거친다. `RoomSession.ApplyCourse`가 지지면과 장치의 층을 확인한 뒤에만 배치를 교체한다. 이전 맵은 성공한 경우에만 이력 하나로 남긴다. 구버전 맵을 읽을 때는 높이 보정을 허용한다. 선택, 미리보기, 실행 취소 기록은 편집기 안에만 남으며 완성된 코스의 배치만 저장하고 전송한다.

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

- `BuildHud.DrawHeader`는 방 시계에서 남은 초를 올림해 표시한다. 같은 클래스의 `CreditShop.cs`는 잔액과 지급액이 바뀔 때 지갑 표시를 갱신한다. 설치 코인 모드에서 목록 버튼이나 Tab은 `BuildController.ClearPreview`로 현재 미리보기를 취소한다. 선택, 취소와 목록 필터 변경으로는 설치 요청이나 코인 차감이 발생하지 않는다.
- `DeviceShelf`는 호스트가 보낸 장치 배열을 재정렬하지 않고 화면 슬롯에 해당하는 원래 인덱스만 보관한다. 분류, 구매 가능 필터, 배열, 잔액이 달라질 때 다시 계산한다. 빈 페이지는 1쪽으로 유지하고 유효하지 않은 슬롯은 −1로 돌려준다. 클릭과 숫자 키가 이 매핑을 공유하고 최종 가격과 승인은 기존 방장 처리를 거친다. 필터와 페이지는 클라이언트 UI에만 있다.
- `DeviceIcons`는 `Resources/UI/DeviceIcons.png`를 처음 그릴 때 한 번 읽고 192픽셀 정사각형 25칸으로 나누어 그린다. SVG 원본은 위에서부터 행 순서대로, 텍스처 좌표는 아래쪽이 원점이다. `Tools/CI/test_device_icons.py`에서 열거형과 SVG의 그룹 순서·PNG 규격을, `SetupTests`에서 실제 가져오기와 각 그림의 위치를 확인한다.

- `RoomOptions.cs`의 `MatchOptions.Default`는 3라운드, 600초, 설치 30초, 설치 코인 8개, 재도전, 마지막 60초 강화, 연속 타격과 첫 완주 후 시간 단축을 사용한다. `Classic`은 5라운드, 90초, 카드와 탈락 모드다. `MatchOptionsHud`는 사본을 편집한다. 방장이 대기실에서 적용한 변경만 준비를 해제하며 RaceId를 증가시킨다. 모든 참가자는 명단에서 같은 설정을 수신한다. 호스트의 시계는 double로 누적하며 막판 강화 시작 여부는 스냅샷과 같은 float 정밀도로 비교한다.
- `RoomBuilding`은 개인별 Deal로 설치 코인 대전에는 25종 목록, 카드전과 연습에는 서로 다른 3장을 보낸다. 호스트가 요청을 검증하고 `RecordApproval`에서 승인 때만 잔액을 차감한다. 포털은 한 쌍 단위다. 거절하면 예산은 그대로다. 잔액이 최소 가격 미만이거나 설치 완료를 누르면 그 슬롯은 완료다. 마감은 명단과 호스트의 시계 패킷을 따르며 카드 수신 시 연장하지 않는다.
- `BuildController`는 로컬 카메라를 설치용 직교 시점 또는 원근 비행 시점으로 전환한다. `SkyBuildField.Read`가 실제 BoxCollider에서 지지면을 읽는다. `BuildField`가 0.5m 격자와 전체 면적, 왕복 경로, 보호 구역, 간격, 포털 입출구를 검사한다. 입구 미리보기는 공간을 점유하지 않는다. 출구 확정 전까지 입구를 재검사한다. `BuildGuides`는 커서 근처 9×9 칸의 유효한 중심과 경로를 그린다. 높이가 다른 상판 사이의 발판은 이동하는 전체 면적에서 가장 가까운 상판 높이, 동거리라면 두 극값의 중간 높이를 쓴다. 같은 층의 망치와 포털 출구는 수평 거리로 분리한다.
- 호스트는 RaceId와 연결 슬롯, 배부 카드, 잔액, 완료 여부, 좌표를 확인하고 높이와 소유자를 결정한다. 요청의 처리 순서대로 면적을 예약하고 Accepted를 전체에, Denied는 요청자에게만 전송한다. 전원 설치 또는 건너뛰기, 시간 만료, 퇴장을 처리한다.
- `DevicePrefabBuilder`, `FactoryDeviceArt`, `HazardDeviceArt`가 프리팹 25종과 Resources/Devices 정의 에셋을 생성한다. `CourseDevices`가 실제 모델과 움직이는 발판·가짜 바닥·점멸 발판의 충돌체를 만들고 물리 위치를 동기화한다. 편집 중 `SetCeiling`은 포털 입구와 출구의 높이를 각각 검사하며 주행을 시작하면 모든 층을 다시 표시한다. 포털의 승인 순번마다 같은 쌍의 색을 정한다. 설치 전환 시 `LocalMultiplayer`는 카메라를 복구하고 이전 RaceId의 미리보기와 표시 객체를 정리한다. 기본 예산에서 16명 × 3라운드 × 4개까지 추가한다. 최대 설정에서는 사전 장치 160개와 16명 × 5라운드 × 5개를 합쳐 최대 560개다.
- `DeviceEffects.At`은 공통 틱으로 왕복 위치, 회전 각도, 경고와 붕괴를 계산한다. 클라이언트는 보정 틱에서 발판 접점을 복원하고 미승인 입력마다 발판 위치도 다시 계산한다. 관전 중에는 마지막 수신 시점 이후 최대 한 전송 간격까지 장치를 갱신한다. 가짜 바닥·지뢰 발동 틱과 순간이동 일련번호를 상태에 포함해 출구까지 보간하는 현상을 방지한다.
- `FactoryHazards.Active`가 압축기·전기 바닥·레이저·점멸 발판의 활성 구간과 경고 시점을 계산한다. `FactoryView`가 발동부를 움직이고 `PlatformView`가 점멸 발판의 충돌체를 켜고 끈다. 탄성 벽·이동 벽은 로봇의 경로와 장치의 상대 이동을 검사해 반동을 주며, 맵 에디터의 고정 벽과는 별개다.
- `DeviceSimulation`은 이동 전 얼음의 마찰 배율과 끈끈이 바닥의 입력 속도 배율을 설정하고 이동 후 접촉 장치와 영향을 준 틱을 기록한다. 이동 전 `EnvironmentVelocity`로 바람·컨베이어·원판·블랙홀의 속도를 합쳐 초속 24m로 제한한다. 모터가 외력을 캡슐 충돌과 함께 처리한다. 같은 틱은 바닥과 지뢰 발동 → 점프 또는 가속 발판 → 타격 → 포털 순으로 처리한다. 라운드 시작 시 타격 장치의 인덱스를 효과 순서대로 정렬한다. 발사 전의 접지를 기준으로 전기·바나나를 검사한 뒤 넉백을 합산하므로 먼저 설치한 레이저가 같은 틱의 바닥 타격을 지우지 않는다. 첫 발판과 포털보다 용암에 먼저 진입하면 타격 합성을 중단한다. 호스트의 `NetworkRace`는 `LethalHit(tick, slot)`을 확인하고 일반 추락과 같은 복귀 또는 탈락 경로를 적용한다. 포탄과 진자는 위치를 따로 전송하지 않고 틱에서 구한다. `DeviceImpact.SweptBall`이 두 틱 사이 구와 캡슐의 상대 이동을 검사한다. 호스트는 탑승 이동 전과 모터 이동 후의 실제 발 위치를 비교한다. 한 틱에 여러 장치를 통과하면 점프·가속 발판 중 처음 진입한 하나와 첫 포털만 작동한다. 망치는 이동 선분과 회전을 함께 검사한다. 발사 속도에 타격 속도를 더하고 마지막 타격에 귀속한다. 쿨다운은 개인별이며 포털 쿨다운은 모든 쌍에 공통이다. 소유자도 동일하게 판정한다. `MultiplayerHud`는 내 로봇 또는 관전 대상의 최근 접촉과 설치자를 2초 동안 보여 준다. 연습과 기본 대전에서 리스폰하면 표시용 접촉을 지운다.

### 장치 후보와 정밀 판정

- `DeviceSimulation`이 설치 목록이 확정될 때 `DeviceGrid`를 만든다. 장치가 13개 이상이면 16m 정육면체마다 접촉 후보와 타격 후보를 나눈다. 왕복 이동과 회전 범위, 로봇 반경, 틱 사이 이동 여유를 포함한다. 지뢰는 두 목록에 모두 들어간다.
- 접촉 순번과 기존 타격 우선순위, 같은 순위 안에서의 설치 순서를 유지한다. 이동 전 바닥 효과는 현재 셀을 조회한다. 선분의 어느 한 축이라도 2m를 초과하는 넉백·좌표 보정이나 장치가 12개 이하인 맵은 전체 목록을 검사한다. 최종 판정과 효과는 같은 함수를 사용한다.
- 회전 톱날은 `FactoryHazards.ClipDisc`에서 수평 이동선이 원 안에 머무는 구간과 높이 구간을 교차한다. 첫 진입점을 기준으로 밀어내는 방향을 잡고, 이미 안에 있던 로봇이 빠져나갈 때는 끝점으로 확인한다.

### 경기와 점수

`RoomMatch`가 호스트의 경과 시간으로 전이를 결정한다. StartRace는 시간 제한이 없는 연습 레이스다. StartMatch의 기본은 3라운드이며 매번 설치 → 3초 카운트다운 → 최대 600초 레이스 → 7초 결과를 거친다. RoomSession.Round는 화면에 표시하는 라운드, RaceId는 이전 준비 메시지, 입력과 설치 요청을 걸러내는 증가 번호다. 점수와 장치는 다음 라운드까지 남고 귀속 기록과 충돌 대기 시간은 비운다.

`RoomCheckpoint`는 지면에 닿은 캐릭터가 평지의 체크포인트 좌표와 높이 범위에 있을 때만 개인 복귀점을 저장한다. 추락 시 `NetworkRace`는 그 좌표와 회전으로 모터를 초기화한다. 저장점이 없으면 원래 출발 칸을 쓴다. `Respawns`가 바뀌면 원격 보간과 로컬 예측을 새 위치에 맞춘다. 연습 중 T는 저장점을 지우고 출발점으로 돌아간다. `EliminationRace`인 경우에만 추락 시 탈락하고 유효 시간 안이면 EliminatedBy에 장치 순번을 보관한다.

`RoomSession.RecordHit`은 장치별 16비트 마스크로 상대의 첫 유효 타격을 기록한다. 재도전에는 유지하고 새 라운드에서 비운다. `HitPoints`는 현재 라운드의 잠정 점수이며 `ScoreRules.Settle`이 완주·탈락 보너스와 더해 한 번만 누적한다. `MatchSettings.Scores.Hit`과 `HitCap`이 지급액과 상한이다. 타격 자체는 탈락 판정과 독립적이다.

설치 코인 대전은 `RoomSession.kindAwards`에 설치자·피격자·종류 순서로 실제 지급액을 기록한다. `ScoreRules.HitAward`가 연속 적중을 합친 뒤 전체 잔여점수와 종류별 잔여점수 안에서 지급한다. `HitKindCap`이 0이거나 카드 방식이면 종류별 상한은 적용하지 않는다. 복귀 시 남겨 두고 매 라운드와 재경기에서 초기화한다. 호스트의 `RoomReport`는 전체 상한을 적용하고도 종류별 제한 때문에 줄어든 타격만 `limited_hits`로 센다. 적중·연속 횟수와 실제 획득 점수를 구분한다. 기존 패킷으로 호스트가 확정한 점수만 전송한다.

호스트는 피해자별로 직전 득점자와 틱을 보관한다. `Combos`가 켜지면 설정한 시간(기본 90틱) 안에 같은 설치자가 다른 장치로 얻은 점수에 `ScoreRules.Combo`를 더하고 `HitCap`으로 제한한다. 낙하·용암 복귀는 연쇄를 끊고 기본 60틱간 `ProtectedUntil`로 추가 공격을 차단한다. 호스트와 예측 모터는 복귀 보호 중 마찰·바람·흡입을 건너뛰며 포털과 두 종류의 발사대는 사용할 수 있다.

`ShortFinish`는 첫 완주에서만 기존 마감과 현재 시각에 `MatchOptions.FinishLimit(Layout)`을 더한 시각 중 빠른 쪽을 쓴다. 자동 모드는 시작·결승의 가로 거리와 높이 차에서 90~180초를 추정한다. `FinishSeconds`, `RecoverySeconds`, `ComboSeconds`는 명단에서 각각 1바이트로 전달하고 수신 시 허용 범위와 간격을 검증한다. 결과가 발생한 틱에 호스트가 남은 시간을 포함한 스냅샷을 보낸다. 마지막 1분 동안 호스트와 예측 모터는 방 시계의 `BoostActive`를 읽는다. `PlayerMotor`의 목표 속도와 점프 높이에만 배율을 적용하므로 프리팹, 발판의 발사력과 넉백은 바뀌지 않는다.

완주·탈락자의 입력은 무시하고 LocalMultiplayer가 남은 로봇의 표시 위치로 관전 카메라를 옮긴다. 전원 판정 완료 또는 시간 초과 시 ScoreRules.Settle이 라운드 시작 전 점수를 기준으로 계산한다. RoomSession.SpectatorTarget은 달리는 슬롯만 순환한다. 대상이 바뀌거나 순간이동하면 카메라를 새 위치에 맞춘다. 호스트가 누적 점수 내림차순과 슬롯 오름차순으로 순위를 정하고 Standings와 각 슬롯의 점수, 탈락 근거를 전송한다. RoundResult와 FinalResult 명단에만 TimedOut과 ScoreBreakdown 여섯 항목을 추가한다. RoundScore는 항목 합계다. MatchHud가 결과를 보여준다. Rematch는 같은 연결로 새 게임을 열고 ReturnToLobby는 준비 상태까지 초기화한다.

FinishCount는 이번 경기에 확정된 완주자 수다. 마지막으로 전송한 순위보다 먼저 퇴장 처리가 일어나면 해당 완주 순서를 기존 명단에 실어 알린 뒤 퇴장을 알린다. 경기 중 나간 슬롯의 점수와 완주·탈락 판정은 호스트가 별도로 보관해 ScoreRules.Settle에 넘긴다. 점수는 현재 참가자에게만 지급하고 퇴장 기록은 정산 직후 비운다. 0.8.4는 이전 0.8.3의 패킷 형식을 유지한다.

### 인터넷 전송

- `IRoomTransport`는 Poll에서만 연결·수신·종료를 알리는 메시지 경계다. 로컬은 LoopbackTransport를 유지한다. 인터넷은 `RelayRoomAccess`에서 UGS 초기화와 익명 인증, 최대 15명이 추가되는 할당 생성 또는 코드 참가를 수행한다.
- `RelayRoomTransport`는 DTLS와 Unity Transport의 분할·신뢰 순서 파이프라인을 쓴다. Relay 바인딩 후 코드를 표시한다. 네트워크 준비가 끝나면 RoomSession.OpenOnline이 로컬과 같은 입장과 방 규칙을 적용한다. 테마, 외형과 동작 패킷을 동일하게 해석하도록 프로토콜 0x57501700만 받는다.
- RoomConnection의 ConnectOnlineAsync는 요청마다 취소 토큰을 만든다. Poll에서 전체 45초, 드라이버에서 바인딩 15초를 제한한다. 취소된 호출이 늦게 끝나면 이전 연결만 폐기한다. 초기화와 익명 로그인은 진행 중인 작업을 공유한다.
- Relay 바인딩을 확인한 첫 업데이트의 이벤트부터 읽는다. 전송 큐 포화 시 RoomOutbox가 연결당 최대 32KiB 또는 128개의 복사본을 순서대로 보관하고 Poll마다 최대 16개를 재시도한다. 큰 메시지의 모든 조각이 이미 신뢰 채널에 있으면 UTP 재전송에 맡긴다. 한도 초과나 복구 불가능한 전송 실패는 해당 연결에서 처리한다.
- LocalPairLauncher.RunOnlinePair는 프로젝트 ID와 로컬 플랫폼을 확인하고 두 창의 인터넷 탭만 연다. WPTT_LOCAL_PLAYER 빌드의 -wpttOnlineGuest 옵션은 별도 익명 프로필로 시작한다. 참가 코드를 인자로 넘기지 않는다. CheckOnlineSetup은 프로젝트 연결 형식과 로컬 참조 검사만 수행한다.
- 대기실과 세션 상태는 호스트가 관리한다. 기본 연결에는 별도 Lobby 서비스, 외부 매칭 서버, 호스트 이전, Steamworks 의존성이 없다. 접속 취소 또는 연습 복귀 시 늦게 도착한 연결을 폐기한다. 프로토콜은 클라이언트가 위치·점수·판정을 지정하지 못하게 한다.

### 대전 기록과 연결 관찰

- `RoomReport`는 방장만 생성한다. 설치 시작 시 지급액, 승인 시 비용, 출발 시 인원, 순위 확정·복귀 시 시각과 횟수, `RecordHit`에서 중복 검사와 상한 적용 후 타격 수와 실지급 점수를 기록한다. 추격 시간으로 마감이 달라져도 첫·마지막 완주 시각은 호스트 경과 시간으로 유지한다. `ReportHud`가 최종 화면에서만 표를 만든다. 재경기·대기실 복귀·퇴장으로 초기화한다.
- `RunnerCorrection`은 참가자의 대전 캐릭터에만 임시 표시 기준점을 만든다. 호스트가 보낸 자세 복원과 미확인 입력 재적용 직후 모델·카메라가 이 기준점을 따른다. 실제 캡슐은 즉시 보정한다. 월드 좌표로 보관한 차이는 기본 최대 0.85m, 세로 0.15m에 제한하고 0.05초마다 약 37%로 줄인다. 지형이 가로막거나 완주·포털·복귀가 발생하면 즉시 맞춘다. 대전이 끝나면 원래 부모와 형제 순서를 복원한다.
- `RoomTiming`은 참가자 입력 순번을 최근 120개까지 기록하고 새 확인 순번당 한 번씩 평균을 낸다. 스냅샷 수신 간격과 예측 재실행 전후 최대 거리도 라운드 단위로 갱신한다. `MaxCorrectionCm`은 실제 모터 위치 차이, `MaxVisualStepCm`은 그 순간 표시 위치에 즉시 적용한 최대 차이다. 두 값의 최댓값은 서로 다른 프레임에서 나올 수 있다. 추가 패킷은 보내지 않는다.
- 수동 Relay CI에서만 `LiveRelayTests.cs`를 테스트 어셈블리에 넣는다. 방장은 실제 게임 인증 경로를 사용하고 참가자는 별도 `IUnityServices`와 익명 프로필로 인증한다. 같은 에디터 안에서 서로 다른 전송 드라이버가 실제 Relay를 거친다. 일반 전송 검사는 승인과 정산을 확인한다. 지연 주행 검사는 접속 전 양쪽 송신에 지연·변동·손실을 설정하고 실제 두 캐릭터를 30Hz로 진행하며 종료 시 설정을 되돌린다. `TcpCourseMatchTests`에서는 네 코스의 동작을 독립적으로 재현한다.

## Phase 7 · 로컬 연출과 메뉴

- `SoloTrial.Start`가 기존 씬에 PauseMenu, RaceAudio, GameMusic, RacePresentation을 연결한다. PC 빌드의 첫 화면만 제목 메뉴다. PauseMenu가 LocalPlayerInput보다 먼저 Esc를 처리하고 보관된 입력을 비운다. 혼자 연습에서는 닫을 때 기존 timeScale을 복원한다. 대전에서는 빈 입력으로 네트워크 틱을 유지하고 경기 종료나 연결 해제 시 메뉴를 닫는다.
- `UiLanguage`는 표시할 때 한국어와 영어를 고른다. 설정 취소 시 이전 선택을 복원하고 저장 시 `WhoPutThatThere.English`에 기록한다. 사용자 이름과 저장한 맵 이름은 변환하지 않는다. `ControllerInput`은 두 스틱에 반경 0.18의 데드존을 적용한다. 이동은 WASD 입력이 없을 때 스틱 값을 사용한다. `MenuFocus`는 주요 메뉴에서 Repaint 중 활성 버튼의 순서를 세며 한 프레임에 한 번만 패드 입력을 처리한다.
- `Showroom`은 별도 카메라와 1024×448 렌더 텍스처에 최대 네 로봇을 표시한다. 대기실은 전체 명단과 네 명 단위 미리보기를 함께 보여준다. `MatchHud`는 정산표 위에 공간이 있으면 `Standings`의 상위 세 자리를 2·1·3위 순으로 배치한다. 두 명 이하면 기존 순서를 유지한다. 실제 주행 캐릭터를 옮기지 않는다.
- `GamePreferences`가 PlayerPrefs의 WhoPutThatThere 접두사로 감도, 상하 반전, 전체·배경 음악·효과음과 PC 화면 설정을 보관한다. `RaceOrder`는 완주 순위를 우선하고 진행 중에는 Sky Factory에서 +Z, 사용자 맵에서는 출발점부터 결승점까지의 3차원 축에 투영한 좌표를 사용한다. 동률이면 슬롯 번호순이다. 이 순위는 점수 판정에 쓰지 않는다.
- `RunnerVisual`은 보폭·태엽·선회와 충격 후 복원을 처리한다. 첫 기절 시 `ImpactRig`가 독립된 기준 몸체에 충돌체가 없는 Rigidbody 5개를 CharacterJoint로 연결한다. 표시용 회전만 모델에 섞고 회복하면 물리 오브젝트를 비활성화한다. 원격 로봇도 각 화면에서 따로 계산한다.
- `RunnerMotion`은 점프·추가 도약·회복 전환을 한 번만 적용하고, `RunnerVisual`이 몸통·무릎·태엽과 안테나의 잔진동을 조절한다. `ImpactRig`는 연속 피격 때 직전 관절 각속도의 32%를 잇는다. 게임 판정용 속도는 바꾸지 않는다.
- `CharacterBuilder`와 `RunnerVisual.Awake`가 같은 `RunnerSignal.Attach`를 쓴다. 기본 로봇의 기존 구형 메시와 재질을 공유한다. 장식이 있는 복제본에는 기존 부품을 다시 연결한다. 구형 프리팹은 실행 인스턴스에서만 조립하며 필요한 부품이 없는 교체 모델에는 붙이지 않는다.
- 타이틀의 `OutfitPreview`는 비정지 시간으로 움직인다. 미리보기를 사용할 수 없으면 `WindupBadge`를 그린다. `TrialHud`는 결승 판정까지 진행률을 99%로 제한하고 `RecoveryStatus`는 서버의 경기 번호와 참가자별 스냅샷에서 복귀 위치·높이·보호 시간을 구한다. 두 UI 모두 점수, 권한과 패킷 형식을 바꾸지 않는다.
- `SkyFactoryMotion`은 충돌체가 없는 장식 그룹을 캐시한다. `RaceParticles`는 이동 48칸과 완주 색종이 80칸, 동적 메시를 재사용한다. `FactoryDocks`는 원본 코스에서만 KayKit 모델과 공용 선체, 상판 표식을 그린다. `FactoryDaylight`는 기본 카메라, 태양, 하늘 설정이 맞을 때만 하늘과 광원을 변경한다. 설치 중 안개를 끄고 해제 시 원래 설정을 복원한다.
- `GameMusic`은 솔로 시계와 방 상태, `BoostActive`를 읽는다. 기본 5개 채널을 유지하고 `SelectTour`가 주행 채널의 클립을 `Resources/Tours/{CourseTheme}`에서 선택한다. 테마별 32마디 루프는 64마디 강화 타악기 한 주기에 두 번 돈다. 원본 하늘이나 클립이 없는 코스는 기본 주행곡으로 돌아간다. 전환 시 전력 합을 정규화하고 레이스·강화는 같은 DSP 시각으로 예약한다. 카운트다운, 주행 중 메뉴와 주요 알림에서는 음악 음량을 낮춘다. `GamePreferences`의 기존 Volume은 전체 음량이고 Music, Effects는 각 채널의 독립 배율이다.
- `RaceAudio`는 `SfxBank`의 모노 WAV 58개와 기존 `EffectSamples` 대체 경로를 쓴다. `DeviceSound`는 호스트가 확정한 접촉과 발동 틱을 읽고, 접근 예고는 장치 주기로 계산한다. `SfxVoices`는 12개 채널에서 중요도와 70ms 이내의 중복을 비교한다. 관전 대상과 본인은 중앙, 주변 주자는 위치 기반으로 들리며 위험 예고는 10m, 다른 주자는 16m 안에서 시작한다. 렌더 프레임의 상태 변화를 기준으로 재생해 예측을 다시 계산할 때 효과음을 반복하지 않는다.

## Phase 8 · 패킷과 플랫폼

- `RoomSnapshot`은 프로토콜 `0x57501700`을 사용한다. 플레이어당 16비트로 기본값과 다른 필드를 표시한다. 장치 발동 틱은 8개마다 1바이트를 먼저 보내고 발동 기록이 있는 장치에만 값을 붙인다. 누락된 필드를 기본값으로 되돌리므로 직전 패킷이 없어도 현재 상태를 복원한다. 좌표는 32비트 정밀도를 유지하고 수신 스트림과 BinaryReader를 재사용한다.
- 주자마다 타격 점수 2바이트, 체크포인트 순번+1(없으면 0) 1바이트, 복귀 보호 종료 틱 2바이트, 매달림·공중 도약·코스 함정 상태 비트 1바이트를 기록한다. 함정에 걸리면 조각 번호와 남은 틱 2바이트, 해제 직후에는 보호 시간 1바이트가 추가된다. 타이머가 0이 아닐 때만 실수 4바이트를 더 보낸다. 방울이 밀렸는지는 기존 상태 비트에 포함한다. 피격자에게 행동 주체와 방해 여부, 함정 종류, 남은 표시 시간 3바이트와 행동한 주자에게 재사용 대기 1바이트를 선택적으로 기록한다. 주자 1명당 28~107바이트다. 장치 560개가 전부 발동하고 모든 주자 필드를 넣은 보수적 크기는 13 + 70 + 560 × 4 + 16 × 107 = 4,035바이트다. 방 버전이 다른 상대는 최초 연결에서 거절한다.
- `Platform/RoomInvite`가 공백을 정리하고 영문·숫자 1~16자 코드를 검사한다. `DesktopInvites`는 복사·붙여넣기를, `LocalMultiplayer.PresentInvite`는 연결 전 입력란 채우기만 담당한다. Steam 초대도 같은 메서드로 전달한다.
- `Tools/RoomSmoke.cs`, `DeviceSmoke.cs`, `MatchSmoke.cs`, `CreditSmoke.cs`는 독립 Mono 프로세스 간 TCP로 장치·입력 승인·점수를 대조한다. `VerifyWindows.cmd`는 `Tools/VerifyWindows.ps1`를 호출해 에디터에서 생성과 검사를 반복하고 두 모드의 XML이 모두 통과한 경우에만 `WindowsBuild.Create`를 호출한다. 이 메서드는 SkyFactory 씬을 StrictMode로 빌드하고 실행 파일, UnityPlayer.dll과 데이터 폴더의 존재를 확인한다.

### 선택형 Steam 초대와 배포 준비

- `Scripts/Platform/SteamParty.cs`는 `ISteamLobby`를 통해 초대와 만료, 로비 종료를 처리한다. `Assets/_Project/Steam/SteamDesktop.cs`는 선택 패키지를 참조할 수 있는 Assembly-CSharp에서 Windows 플레이어 전용 기호 `WPTT_STEAMWORKS`로 분리한다. Unity 에디터와 로컬 두 창 검사에는 포함하지 않는다.
- 방장이 UGS 대기실에서 요청하면 비공개 Steam 로비를 만든다. 참가 코드는 프로토콜 버전별 키를 사용해 방장 멤버 데이터에 둔다. 실행 중 콜백과 시작 인자 `+connect_lobby`는 로비 번호만 넘긴다. 초대를 확인하면 방장 코드를 받아 임시 로비를 떠나고 입력란에 채운다. 접속은 사용자가 직접 확정한다. 초대는 120초, 요청은 12초 뒤 만료되며 뒤늦은 성공 응답의 로비를 정리한다.
- `Editor/SteamSetup.cs`는 선택 패키지·App ID·UGS·Windows 설정과 파일을 확인한다. `Tools/Steam/prepare.py`는 기존 후보의 파일을 검사하고 별도 폴더에 미리보기 전용 VDF와 파일 목록을 만든다. SteamCMD 실행과 업로드는 하지 않는다. [설치 및 인수 절차](STEAM_RELEASE.md)

### 네트워크 검사 시계와 오픈소스 활용

- `Tools/RoomSmoke.Wait`는 `Poll(0)`으로 소켓을 처리하며 실시간 12초 제한은 `Stopwatch`로 잰다. 대전 시간은 `MatchSmoke`와 `CreditSmoke`에서 명시적으로 전진한다. 한 번의 수신에 여러 상태가 도착할 수 있어 `ObserveCreditRoster`는 각각의 명단을 적용한 직후 정산 순서와 전원의 점수를 검증한다. 실제 게임의 시간 처리에는 적용하지 않는다. 예상하지 않은 퇴장과 응답 지연을 구분한다.
- [Toxiproxy 2.13.0](https://github.com/Shopify/toxiproxy/releases/tag/v2.13.0) 갱신 시 Linux amd64 바이너리 SHA-256과 [양방향 설정](https://github.com/Shopify/toxiproxy/issues/655)을 확인한다. `Tools/ToxiproxySmoke.py`에서 별도 프로세스로 실행하는 MIT 라이선스 시험 도구다. 게임과 ZIP에 배포하지 않는다.
- `Run Online Pair With Lag`는 Unity Transport 2.7.5의 `WithNetworkSimulatorParameters`를 사용한다. 에디터는 Play 종료 시 플래그를 지운다. 시험용 참가자는 `WPTT_LOCAL_PLAYER` 빌드에서만 두 인자의 조합을 검사한다. 배포 빌드에는 이 설정 호출을 컴파일하지 않는다.
- [OpenKCC의 지지점 속도](https://github.com/nicholas-maltbie/OpenKCC/blob/v1.5.0/Packages/com.nickmaltbie.openkcc/OpenKCC/Character/KCCMovementEngine.cs#L250-L275)와 [이동 발판 사례](https://github.com/nicholas-maltbie/OpenKCC/issues/19)를 참고해 기존 모터에서 관성을 계산한다. [OutlineFx의 렌더 타깃 조건](https://github.com/NullTale/OutlineFx/blob/934eb46689eb71c1ded0bced36a53659c16de7c1/Runtime/OutlineFx.Pass.cs#L97-L102)과 [RuntimeTransformHandle의 직교 카메라 사례](https://github.com/pshtif/RuntimeTransformHandle/issues/23)를 검토해 현재 직교 설치 화면에서 직접 윤곽선을 그린다. 세 패키지의 코드나 에셋을 포함하지 않았으며 기존 URP 렌더러를 유지한다.

## GitHub Actions와 Windows 빌드

- `Tools/CI/WorkshopSmoke.cs`는 선택형 .NET 검사다. 일반 검사를 통과한 뒤 `workshop` 인자를 주면 구매 순서를 제외한 중복 조합을 탐색하고 다층 코스의 승인·저장·공유 바이트를 비교한다.
- `.github/workflows/unity-windows.yml`의 checks 작업은 `Tools/CI/checks.sh`를 실행한다. .NET 8에서 NUnit 패키지 버전과 해시를 고정해 기존 LogicTestRunner와 RoomSmoke를 한 번에 컴파일한다. 인자 없는 CiChecks는 NUnit, 인자가 있는 CiChecks는 각 TCP 프로세스의 진입점이다. `WPTT_CHECKS_DLL`이 없으면 RunRoomSmoke는 기존 Unity 동봉 Mono로 컴파일한다.
- 인증 값은 main push 또는 main 수동 실행의 GameCI 단계에서만 주입한다. PR에서는 독립 검사만 수행한다. 라이선스를 사용하는 작업은 같은 동시 실행 그룹에서 하나씩 실행한다. 검사와 Unity 작업의 GitHub 토큰은 저장소 내용을 읽기만 한다.
- 같은 Ubuntu VM 안에서 Windows Mono 에디터 이미지를 재사용한다. `ProjectSetup.Setup`과 내부 `ProjectValidator.Check`가 씬, 프리팹, 장치, 설정을 준비한다. Test Runner의 all 모드는 PlayMode와 EditMode를 각각 실행한다. `Tools/CI/verify.py`에서 두 XML 집계와 게임 어셈블리를 대조한다. main push 또는 수동 `build_windows`를 선택하고 검사를 통과한 경우에만 `WindowsBuild.Create`가 실행된다. 로컬 Windows 명령의 별도 Setup 반복 검사도 유지한다.
- 수동 촬영은 `capture=true`, `build_windows=false`일 때만 `Tools/Capture/FactoryReel.cs`를 PlayMode 테스트에 복사한다. SkyFactory 씬과 로컬 방에서 지정한 출발 위치·이동 입력·촬영 카메라로 장면을 재현한다. 원본 프레임과 후처리 결과를 구분한다. main 수동 촬영에서만 별도 `media` 작업에 저장소 쓰기 권한을 부여한다. 이 작업은 승인된 파일명, 크기와 MIME 유형의 JPEG·MP4만 `gallery/<실행 번호>` 브랜치로 보낸다.
- `Builds/Windows64_*` 중 이번 작업이 생성한 폴더 하나만 허용한다. PE x64 실행 파일과 UnityPlayer, Mono·게임 어셈블리, 데이터를 확인해 별도 출력 폴더에 복사한다. 디버그 백업은 제외하고 한글 폰트 고지를 추가한다. 리포트와 플레이어는 서로 다른 아티팩트다. Unity가 생성한 에셋은 저장소로 자동 커밋하지 않는다.
- `Tools/CI/cloud.py`가 수동 입력 `project_id` 또는 저장소 변수 `UNITY_PROJECT_ID`를 확인한다. 검사가 끝난 CI 작업 공간의 생성된 PlayerSettings에만 적용한다. `WindowsBuild.Create`에서 `Application.cloudProjectId`, 패키징 후 `globalgamemanagers`를 대조한다. 공개 ID가 없으면 Local, 있으면 UGS로 ZIP을 구분하며 서비스 활성화와 실제 접속은 별개다.

## 도전 코스와 함정 판정

`ChallengeCourses.Create(0~2)`는 기존 Clockwork·Scrap·Candy 테마 위에 새로운 타일·중립 장치를 배치한다. 선택 번호는 저장하지 않는다. 호스트는 검증된 실제 배치를 참여자에게 보낸다. 맵 제작은 기존 교체·실행 취소·완주 후 공유 흐름을 쓴다. 새 도전 코스를 더하면 WorkshopText, 두 선택 창, 실제 전송과 지형 완주 검사, 촬영 컷 수와 믹스 길이를 함께 확인한다.

`FactoryHazards`가 먼저 이동 구간을 자른 뒤 `DeviceImpact.RoundCorners`가 둥근 모서리의 첫 교차와 접촉면 법선을 계산한다. 범퍼의 접촉 이력은 같은 장치, 같은 슬롯에만 적용된다. 원래 소유권, 타격 점수와 발동 틱 형식은 유지한다. `HazardWarnings`는 작동 로직이 쓰는 시간·속도와 크기로 예고를 그린다. 메시가 새 충돌체나 네트워크 이벤트를 만들지 않는다.
