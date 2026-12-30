# Who Put That There? · 에셋 선정과 사용 권리

[아트 디렉션](ART_DIRECTION.md) · [그림으로 보는 제작 가이드](Tools/Art/Direction/WhoPutThatThereArtGuide.pdf) · [출시 준비](STEAM_RELEASE.md)

최초 에셋 조사는 2026년 12월 29일 게임 코드 `5f6a611`, Unity 6000.0.75f1, URP 17.0.4를 기준으로 진행했다. 12월 30일에 [0.31.0 지형과 환경 그래픽](#0310-지형과-환경-그래픽)의 기술 출처와 적용 범위를 대조했다.

- **0.24 게임에 사용**한 배경은 Kay Lousberg의 Space Base Bits 1.0 모델 4종과 공용 텍스처다. [KayKit 고지](Tools/Art/KayKitSpaceBaseLicense.txt)와 [해시와 출처](Tools/Art/Direction/Sources.tsv)를 보관한다. 효과음은 Kenney 16개와 SoundKit 4개를 편집·합성해 [게임용 51종](Tools/Audio/SFX/README.md)으로 만들었다. 가져온 자료에는 각각 CC0 1.0이 명시돼 있다. [게임 음악 4곡과 추가 리듬](Tools/Audio/README.md)은 프로젝트에서 작곡하고 합성했다. 아래 외부 음악 후보는 사용하지 않았다.
- **0.21~0.23 게임에 사용**한 캐릭터는 프로젝트의 `WindupStudy.blend`를 직접 변환한 것이다. 장식, 장치 금형, 효과 메시와 셰이더도 직접 작성했다. 이번 런타임에 외부 캐릭터·효과 팩·음원을 추가하지 않았다. [검토용 이미지와 효과 영상](ART_DIRECTION.md#게임용-모델과-효과)은 개발 자료로만 둔다.
- **시안에 사용**한 외부 자료는 KayKit 배경 부품 4개와 아틀라스, Kenney 원호 마스크 1개다. 로봇 두 대와 망치, 발판은 프로젝트 전용 모델이다. 0.24에는 KayKit 파일만 포함했다. Kenney 원호 마스크는 시안 전용이다.
- **우선 시험** 대상은 제작 목적과 라이선스를 확인했다. 채택하지 않은 음향 후보는 설명과 목록만 검토했다. 실제 음원, 원곡·녹음 권리자와의 일치, 루프 이음새, 스트리밍 자동 권리 주장 여부는 채택 전에 확인한다.
- **참고·보류** 후보는 아래 이유가 해소될 때까지 게임에 넣지 않는다. 코드가 공개돼 있다는 사실만으로 안에 든 미술·음악 파일의 권리가 정해지지는 않는다.

## 커뮤니티에서 확인한 제작 경험

X와 Reddit부터 조사했다. 이 클라우드의 외부망 정책으로 원문은 HTTP 403이었다. 아래 두 건은 공개 개발 토론에 남은 인용과 링크까지만 확인했다. 조회수, 추천 수, 커뮤니티의 전반적인 평가를 추정하지 않았다.

| 근거 | 실제로 확인한 내용 | 이 프로젝트에 적용할 결정 |
| --- | --- | --- |
| [Reddit r/godot 글](https://www.reddit.com/r/godot/comments/1azn4oj/ressource_import_script_to_apply_override/)의 [코드 인용](https://github.com/godotengine/godot-proposals/issues/7858#issuecomment-2205242082)과 [후속 적용](https://github.com/godotengine/godot-proposals/issues/7858#issuecomment-2701643164) | 재질 교체를 임포트 시점에 처리하는 예시와 수백 개 GLB를 다루는 개발자의 후속 사례를 읽었다. | 소품마다 재질을 복제하지 않고 공용 재질과 아틀라스에 매핑한다. Godot용 코드를 이식하지 않는다. |
| [X @KenneyNL 링크](https://x.com/KenneyNL/status/1899857660985389482)를 남긴 [같은 토론의 댓글](https://github.com/godotengine/godot-proposals/issues/7858#issuecomment-2727787638) | 게시물 주소가 공유된 사실만 확인했다. | 작성자의 주장이나 라이선스 근거로 쓰지 않았다. |

다음은 개발자들이 공개한 사례로 본문을 직접 확인했다.

| 분야 | 공개 기록 | 판단에 미친 영향 |
| --- | --- | --- |
| 캐릭터 | [Unity 개발 사례 #29](https://github.com/Isma-LB/uol-fp-nested-worlds/pull/29)에서 Quaternius 리그를 고치고 Blender에서 대기·주행을 새로 만들었다. | 범용 팩 적용에도 리그와 보폭 조정이 든다. 짧은 팔다리와 움직이는 태엽은 고유 비율을 우선한다. |
| VFX | [Godot 공식 데모 #522](https://github.com/godotengine/godot-demo-projects/pull/522)에서 Kenney 파티클을 플립북으로 가공했다. | 흑백 마스크만 골라서 색·발동 시간은 장치별로 만든다. |
| 효과음 | [Retrowars의 시안](https://github.com/retrowars/retrowars/issues/41#issuecomment-1125531790)과 [청취 피드백](https://github.com/retrowars/retrowars/issues/41#issuecomment-1125897482)에 반복음의 피치 변형과 잘 안 들리는 추진음에 대한 의견이 남았다. | 설치음은 4개 변형을 번갈아 재생한다. 위험을 알리는 소리의 크기와 높이는 일정하게 둔다. |
| 음악 | [음악·효과음 분리와 루프 편집](https://github.com/retrowars/retrowars/issues/41#issuecomment-1144894371), [메뉴에 음악과 UI 효과음을 구별해 넣은 사례](https://github.com/coffeebeats/godot-project-template/pull/257) | 결과 화면과 경주를 부드럽게 전환하고, 10분간 반복해도 피로하지 않은지 시험한다. |
| 동기화 | [Mirror의 Unity 데모 #3836](https://github.com/MirrorNetworking/Mirror/pull/3836)에서 발소리와 동작에 전용 통신을 줄였다. | 이미 전달된 타격 정보와 자세를 먼저 쓴다. 같은 이벤트가 보정 때 다시 울리지 않도록 한다. 네트워크 패키지 교체는 필요 없다. |
| 권리 | [Godot 공식 데모 #476](https://github.com/godotengine/godot-demo-projects/pull/476)의 에셋 저작권 표기 정정 | 사이트 하단 표기보다 해당 배포판의 파일별 권리 문구를 확인한다. |

## 모델과 배경 후보

| 자료와 배포 기록 | 용도 및 채택 판단 | 상업용·재배포 근거 |
| --- | --- | --- |
| [KayKit Space Base Bits 1.0](https://github.com/KayKit-Game-Assets/KayKit-Space-Base-Bits-1.0/tree/6dfbcac9927d06283752c4defd4882cfe0d29666) | **0.24 게임과 시안에 사용.** 하역장·화물·터빈을 원경에만 배치한다. 하나의 1024×1024 그라디언트 아틀라스를 공유한다. | [무료판 에셋의 CC0 고지](https://github.com/KayKit-Game-Assets/KayKit-Space-Base-Bits-1.0/blob/6dfbcac9927d06283752c4defd4882cfe0d29666/addons/kaykit_space_base_bits/Assets/LICENSE.txt)에서 상업 사용과 선택 표기 확인. EXTRA·SOURCE 제외. |
| [Quaternius Universal Animation Library](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/packs/universalanimationlibrary.html) | **동작 참고 1순위.** [Standard 도표](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/assets/images/fullres/universalanimationlibrary/standard.jpg)에 질주, 점프 시작·공중·착지, 머리·가슴 피격과 댄스가 있다. 전체 팩 120+를 무료판 수치로 쓰지 않는다. 현재 관절과 Humanoid 리그의 연결 작업이 필요하다. | 제작자 페이지에 CC0 표시. 원본 Standard 압축 내 TXT는 도입 시 대조한다. |
| [Quaternius Animated Robot Pack](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/packs/animatedrobot.html) | **관절 참고.** FBX·OBJ·Blend 로봇 1개. 큰 안전모와 태엽이 잘 보이도록 주인공은 자체 제작한다. | 해당 페이지 CC0. 원본 파일과 TXT 미수령. |
| [KayKit Adventurers 1.0](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0/tree/672074b73ba276876a19e8816ecdc5241817ab47) | **보류.** 무료판에 리그 캐릭터 4명·동작 75개. 판타지 의상과 긴 팔다리를 전환하는 비용이 크다. | [팩 내 CC0](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0/blob/672074b73ba276876a19e8816ecdc5241817ab47/addons/kaykit_character_pack_adventures/LICENSE.txt). 추가 캐릭터는 제외한다. |
| [Quaternius Platformer Game Kit](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/packs/ultimateplatformer.html) | **예비.** 112개 모델의 세트. 발판·장치 외곽이 기존 판정과 달라질 수 있어 형태 참고에 한정한다. | 제작자 페이지 CC0. 파일별 고지는 추가 확인한다. |
| [KayKit Prototype Bits](https://github.com/KayKit-Game-Assets/KayKit-Prototype-Bits-1.0/tree/bb159596f4f5106b663741d002c8eb45c80c0f41) | **예비.** 상자·팔레트와 동선 시험에 쓸 수 있지만 기존 에디터의 모듈과 중복된다. | [무료판 CC0](https://github.com/KayKit-Game-Assets/KayKit-Prototype-Bits-1.0/blob/bb159596f4f5106b663741d002c8eb45c80c0f41/addons/kaykit_prototype_bits/Assets/LICENSE.txt). |
| [Poly Haven](https://github.com/Poly-Haven/polyhaven.com/blob/0d6a4c754d5eac1da07f3b0b0cde42fd6a909686/public/locales/en/license.json) | **보류.** 재질을 같은 조명 아래 비교할 때만 HDRI를 검토한다. 실제 배경은 단순한 하늘과 구름으로 유지한다. | 공식 약관의 HDRI·텍스처·모델은 CC0. 사이트 UI나 로고는 해당하지 않는다. |

**Quaternius 주의 사항.** [제작자 FAQ](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/faq.html)는 각 팩 상세와 압축 내부의 TXT를 확인하도록 안내한다. [QAL 1.0](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/license.html)은 완성 게임 내 사용·수정·상업 배포를 허용하지만 원본 및 수정본을 독립 에셋으로 재배포하는 것은 금지한다. 공개 GitHub의 원본 FBX·텍스처와 사용자가 내려받는 맵 재료에는 QAL 자료를 넣지 않는다. 표기가 서로 다르면 확인될 때까지 보류한다.

## 0.31.0 지형과 환경 그래픽

아래 네 저장소에서 기법을 조사하고 해당 커밋의 소스와 라이선스를 확인했다. 게임용 메시, 무늬, 흐름 데이터와 셰이더는 프로젝트에서 직접 작성했다. 외부 소스 파일, 라이브러리, 원본 텍스처는 추가하지 않았다.

| 확인한 소스 | 라이선스 원문 | 게임에서 적용한 범위 |
| --- | --- | --- |
| [three.js · RoundedBoxGeometry](https://github.com/mrdoob/three.js/blob/33f7dedd58bd75e16e468e7c84cd7fa6a70ee888/examples/jsm/geometries/RoundedBoxGeometry.js) | [MIT · three.js 기여자](https://github.com/mrdoob/three.js/blob/33f7dedd58bd75e16e468e7c84cd7fa6a70ee888/LICENSE) | 모서리 반지름과 표면 좌표의 관계를 참고했다. `CourseMould`는 외곽선을 층별로 이어 곡면을 만들고 큐브의 배율을 적용하기 전 실제 길이로 UV를 계산한다. |
| [Crest · Ocean.shader](https://github.com/wave-harmonic/crest/blob/03cad6837584918bfcc9c8cb54b8888b987178cc/crest/Assets/Crest/Crest/Shaders/Ocean.shader) | [MIT · Wave Harmonic과 기여자](https://github.com/wave-harmonic/crest/blob/03cad6837584918bfcc9c8cb54b8888b987178cc/LICENSE) | 물결의 기울기와 시선 각도에 따른 프레넬 반사를 참고했다. 비눗방울 만에서는 하늘색과 주광 방향으로 반사를 근사한다. 별도 반사 카메라나 주변 물체의 실시간 반사는 사용하지 않는다. |
| [Roystan · ToonWater](https://github.com/IronWarrior/ToonWaterShader/blob/8fb92c3de358399b7d0144c93713b068524eadd7/Assets/Shaders/ToonWater.shader) | [Unlicense · 퍼블릭 도메인 선언](https://github.com/IronWarrior/ToonWaterShader/blob/8fb92c3de358399b7d0144c93713b068524eadd7/LICENSE) | 흐름에 따라 무늬를 휘고 포말의 경계를 부드럽게 만드는 기법을 참고했다. `DistrictSea.shader`는 화면 깊이를 읽지 않고 두 중심점까지의 거리 차와 픽셀 폭을 사용한다. |
| [Stefan Gustavson·Ian McEwan · psrdnoise2](https://github.com/stegu/psrdnoise/blob/419175a270862ce7ae692038fafafb42ec0427e9/src/psrdnoise2.glsl) | [파일 내 MIT 고지](https://github.com/stegu/psrdnoise/blob/419175a270862ce7ae692038fafafb42ec0427e9/src/psrdnoise2.glsl#L5-L25) | 주기 경계와 기울기로 흐름을 만드는 원리를 참고했다. `DistrictSea`는 네 크기의 격자 높이를 합쳐 인접 표본의 차로 기울기를 구한다. 원본의 심플렉스 노이즈 함수는 포함하지 않았다. |

[상판과 배경의 제작 기준](ART_DIRECTION.md#0310-장난감-표면과-하늘-아래-풍경)을 따른다. `DeckCoating`은 테마별 128×128 인쇄와 요철 지도를 공유한다. `DistrictSea`는 같은 크기의 흐름 지도 한 장에 기울기, 높이, 경계 값을 담는다. 외부 코드를 직접 도입하는 경우에는 해당 버전의 고지와 재배포 조건을 다시 확인한다.

### 0.31.0 동작과 성능

- [SuperTuxKart 경로 설계와 Celeste 64의 움직이는 블록](LEVEL_RESEARCH.md)은 지름길의 위험 대비, 탑승 지형 사이의 환승과 두 이동 주기의 조합에 참고했다. 자료별 라이선스와 각 코스 적용 사례를 연결했다.
- [Kvant/Spray, Camera-Shake, jsfxr의 참고 위치](Tools/Audio/README.md#0310-동적-지형과-착지-효과음)는 파편을 다시 그리는 방법, 충격 방향과 반응 시간의 분리, 짧은 기계음의 합성에 활용했다. 새 파일 7개는 `Transit.py`에서 직접 합성한 파형이다.
- [Godot Viewport의 3D 배율](https://github.com/godotengine/godot/blob/4c311cbee68c0b66ff8ebb8b0defdd9979dd2a41/doc/classes/Viewport.xml#L386-L391)과 [MIT 고지](https://github.com/godotengine/godot/blob/4c311cbee68c0b66ff8ebb8b0defdd9979dd2a41/LICENSE.txt)를 확인했다. 게임을 그리는 내부 해상도와 표시 해상도를 분리하는 원리를 `VisualBudget`에 적용했다. 3D 배율이 100%에서 75%로 바뀌면 목표 픽셀 수가 약 44% 줄어든다. 실행 시간은 기기와 장면에 따라 달라진다.
- [Mesa 24.3.4의 소프트웨어 텍스처 샘플링](https://github.com/chaotic-cx/mesa-mirror/blob/mesa-24.3.4/src/gallium/auxiliary/gallivm/lp_bld_sample_soa.c#L2189-L2497)과 [MIT 계열 파일 고지](https://github.com/chaotic-cx/mesa-mirror/blob/mesa-24.3.4/src/gallium/auxiliary/gallivm/lp_bld_sample_soa.c#L1-L22)를 확인했다. 화면 미분값으로 정한 타원 영역 안에서 여러 텍셀을 읽는 경로를 살펴봤다. 경사면에서 읽는 비용을 제한하기 위해 상판과 흐름 지도의 밉맵 보간은 유지하면서 개별 필터 설정을 시험했다. 러너에 설치된 드라이버 버전을 이 소스 버전으로 단정하지 않는다.
- 엔진 구현은 [URP의 카메라 설정](https://github.com/Unity-Technologies/Graphics/blob/52dcb5726277b769559de8bf0155f7b021bea913/Packages/com.unity.render-pipelines.universal/Runtime/UniversalRenderPipeline.cs#L1415-L1432), 측정 순서는 [Unity 성능 테스트의 예열과 표본 분리](https://github.com/needle-mirror/com.unity.test-framework.performance/blob/1f3356ce2977d17e02feb92465dc74eee2997e16/Runtime/Measurements/MethodMeasurement.cs#L115-L160)를 대조했다. 이 두 자료에는 [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license)가 적용된다. 측정 코드는 자체 작성했고 의존 패키지를 추가하지 않았다.

## 효과와 오픈소스

| 자료 | 선택한 부분 | 권리와 통합 비용 |
| --- | --- | --- |
| [Kenney Particle Pack 1.1](https://github.com/Calinou/kenney-particle-pack/tree/ab7086639ee73be31abd87feb21bf1402d4e8144) | **시안에 사용.** `slash_01.png`의 밝기를 망치 풍압의 불투명도로 썼다. `spark_02.png`는 전기 바닥용으로 검토했다. 모두 512×512. | [재배포본에 포함된 Kenney Vleugels의 CC0 고지](https://github.com/Calinou/kenney-particle-pack/blob/ab7086639ee73be31abd87feb21bf1402d4e8144/addons/kenney_particle_pack/LICENSE.txt)와 공식 Godot 데모 #522를 대조했다. Godot 전용 코드·샘플은 제외한다. |
| [Cyanilux Shader Graph Custom Lighting](https://github.com/Cyanilux/URP_ShaderGraphCustomLighting/tree/92b8718f8537a45a831d14b87099879bf006c885) | **조명 시험 1순위.** [17.0.0 매니페스트](https://github.com/Cyanilux/URP_ShaderGraphCustomLighting/blob/92b8718f8537a45a831d14b87099879bf006c885/package.json)와 Unity 6000.0용 README 확인. 불투명 로봇 외장과 안개를 시험한다. | [MIT](https://github.com/Cyanilux/URP_ShaderGraphCustomLighting/blob/92b8718f8537a45a831d14b87099879bf006c885/LICENSE). [Forward+ 수정](https://github.com/Cyanilux/URP_ShaderGraphCustomLighting/issues/26#issuecomment-3053783030)과 [반투명 그림자 한계](https://github.com/Cyanilux/URP_ShaderGraphCustomLighting/issues/30#issuecomment-3356765910)가 있다. 설치 미리보기와 섬광은 그림자를 끄고 중첩 서브그래프 키워드를 점검한다. |
| [Keijiro NoiseShader 3.0.1](https://github.com/keijiro/NoiseShader/blob/550100d4a74de1ba90eb1b8e90f25f9dbeec28d2/Packages/jp.keijiro.noiseshader/package.json) | **예비.** HLSL 주기 노이즈로 포털과 용암의 타일 경계를 숨길 때만 사용한다. 현재 마스크·UV 이동으로 충분하면 추가하지 않는다. | [패키지 MIT 고지](https://github.com/keijiro/NoiseShader/blob/550100d4a74de1ba90eb1b8e90f25f9dbeec28d2/Packages/jp.keijiro.noiseshader/LICENSE)에 Ashima Arts와 Stefan Gustavson이 명시돼 있다. 최소 Unity 2022.3, 필수 추가 패키지 없음. |
| [GG Camera Shake](https://github.com/gasgiant/Camera-Shake/tree/dc226bd11666fe69f43f27e8adbaa5c3bd5232ea) | **보류.** 방향성 진동 구현을 참고하되 3인칭 카메라 충돌, 멀미, 접근성 옵션을 먼저 점검한다. | [MIT](https://github.com/gasgiant/Camera-Shake/blob/dc226bd11666fe69f43f27e8adbaa5c3bd5232ea/LICENSE), Ivan Pensionerov. 기존 카메라와 결합한 실기 검사는 수행하지 않았다. |

## 음악과 효과음

**Soundza SoundKit의 고정판 `395f93a`**에서 [배포자 원문](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/README.md)과 [오디오 전용 라이선스](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/LICENSE-AUDIO), [항목별 목록](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry.json)을 대조했다. `registry/soundza/sounds/` 항목 250개는 음악 25개와 효과음 225개로 구성된다. 이 경로와 해당 항목이 연결한 음향에 한해 제작자가 CC0로 공개했고 배포자의 편집도 CC0라는 고지다. [후속판](https://github.com/soundza/soundkit/blob/c9ec55f61fcbc784f1f0d1390c7a6f79b0e68cd4/registry.json)의 해당 경로 항목은 297개로 늘어 이번 선정에서는 고지와 수량이 일치하는 버전을 썼다. 일반 Soundza 검색 결과, 예제 프로젝트, 서비스 전체에 같은 조건을 적용하지 않는다.

### BGM 후보 기록 · 게임 미사용

아래 곡은 배포자 기준 MP3, `ai=false`다. 음원 자체를 받거나 재생하지 않았다. 곡 이름 링크는 곡별 메타데이터이며, 설명에 적힌 분위기로 1차 선별했다. 타이틀과 대기실에는 자체 제작한 〈구름 위 출근길〉을 쓴다.

| 장면 | 곡명과 출처 | 길이·루프 표기 | 선정 이유와 확인할 위험 |
| --- | --- | --- | --- |
| 대기실·맵 편집 | [Sand Castles](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/sand-castles.ts) | 71.111초 · 가능 | 선율 움직임이 적은 따뜻한 신스. 장시간 편집 중 반복 피로도와 버튼음 간섭을 확인한다. |
| 설치 30초 | [Happy Adventure](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/happy-adventure.ts) | 46.811초 · 가능 | 통통 튀는 8비트 리듬. 조기 종료에도 끊기는 인상이 없도록 카운트다운 직전에 페이드한다. |
| 일반 레이스 | [Flowerbed Fields](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/flowerbed-fields.ts) | 105.931초 · 가능 | 밝고 빠른 게임 음악. 10분 동안 약 5.7회 분량이다. 반복 이음새와 금속성 경고음 대역을 먼저 검사한다. |
| 마지막 1분 | [The Power Of The Beat](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/power-of-the-beat.ts) | 161.646초 · 비루프 | 타악기가 선명한 하우스 후보. 최대 60초 구간만 비교한다. 곡 전환이 이질적이면 기존 레이스 음악의 리듬을 강화하는 방향으로 바꾼다. |

[Beatscribe의 직접 배포](https://github.com/Beatscribe/homebrew_vgm/blob/5a82f88b87bb442499685c494b7a96278121b4c7/README.md)에도 CC0 고지가 있다. `NES/wav/level_start.wav`와 `NES/wav/victory.wav`는 경기 시작·완주용 예비 팡파르다. 게임 고유 효과음을 가리거나 전체 분위기가 8비트 쪽으로 치우치면 쓰지 않는다.

### SFX 우선 시험

| 배포처 | 선별 파일 | 적용 기준 |
| --- | --- | --- |
| [Kenney City Builder의 효과음](https://github.com/KenneyNL/Starter-Kit-City-Builder/tree/4535092b740b378b700efd9df9e27a631815b84a/sounds) · [고지](https://github.com/KenneyNL/Starter-Kit-City-Builder/blob/4535092b740b378b700efd9df9e27a631815b84a/README.md) | `placement-a~d`, `removal-a~d`, `rotate`, `toggle` 등 11개 OGG 중 10개 | 건설·삭제·회전·전환을 구분한다. `ambience`는 공장 환경에 맞는지 확인하기 전까지 보류한다. |
| [Kenney 3D Platformer의 효과음](https://github.com/KenneyNL/Starter-Kit-3D-Platformer/tree/3fa8a04b1c01ab23db43123d4ce814a34c3fc7f0/sounds) · [고지](https://github.com/KenneyNL/Starter-Kit-3D-Platformer/blob/3fa8a04b1c01ab23db43123d4ce814a34c3fc7f0/README.md) | `jump`, `land`, `walking`, `fall`, `break`, `coin` 6개 OGG | 걷기·착지와 가짜 바닥 붕괴, 코인 안내. 도약과 설치 승인을 혼동하지 않게 분리한다. |
| [SoundKit 바람음](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/fast-metal-whoosh.ts) | `fast-metal-whoosh` · 326ms WAV | 망치가 접근할 때만. 메타데이터상 강조 지점은 109ms라 예상 통과 시점과 맞춘다. |
| [금속 충격](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/metal-hammer-hit-1.ts) · [짧은 팝](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/low-bubble-pop.ts) | `metal-hammer-hit-1` 2,035ms · `low-bubble-pop` 174ms WAV | 충격음 강조 지점 11ms. 긴 잔향은 짧게 정리하고, 팝은 선택적으로 겹쳐 장난감 느낌을 낸다. |
| [파티 폭죽](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/registry/soundza/sounds/party-popper-pop-with-air-rush.ts) | `party-popper-pop-with-air-rush` 610ms WAV | 결승 통과용. 동시에 여럿이 들어올 때 같은 소리가 중복 증폭되지 않게 한다. |

Kenney의 고지는 배포된 효과음을 CC0로 분리한다. Godot 소스는 MIT이며 이번 후보는 음향 파일만이다. SoundKit의 웹 코드도 별도 MIT다. 게임에서는 기존 오디오 경로를 유지한다.

## 배포와 증빙 기준

| 조건 | 상업용 게임·편집 | 공개 저장소에 원본 또는 수정본 포함 | 표기와 주의점 |
| --- | --- | --- | --- |
| [CC0 1.0 전문](https://github.com/spdx/license-list-data/blob/67703f3a37fea2bb626dd88c4ac8adb7f8113209/text/CC0-1.0.txt) | 허용 | 허용 | 저작자 표기는 선택 사항이다. 출처·권리 고지는 보관한다. 제삼자 상표·특허·초상 등은 별도다. |
| [MIT 전문](https://github.com/spdx/license-list-data/blob/67703f3a37fea2bb626dd88c4ac8adb7f8113209/text/MIT.txt) | 허용 | 허용 | 복제본 또는 상당 부분에 해당 저작권 및 허락 고지를 보존한다. 실제로 쓰는 각 패키지의 전문을 소스와 배포 고지에 포함한다. |
| [QAL 1.0](https://github.com/Quaternius/quaternius.github.io/blob/554658aa3cac18bbb6523de03323d99c3c3ca262/license.html) | 완성품에 포함 가능 | 독립 에셋 재배포 금지 | 원본과 수정본, 추출 가능한 에셋 번들 모두 공개 대상에서 제외한다. |
| 파일별 권리자나 배포 조건을 확인할 수 없는 자료 | 보류 | 보류 | 무료라는 소개, 댓글 또는 미러 설명만으로 도입하지 않는다. |

1. 최종 도입 전 파일별로 출처·원작자·버전·저작권 고지·파일 해시·변경 내역·사용 장면·상업 배포/원본 공개 여부를 기록한다. 음악은 곡과 녹음, 샘플 권리도 대조한다. Git 커밋을 고정해도 외부 음원 링크의 내용은 바뀔 수 있다.
2. [시안에서 대조한 파일과 해시](Tools/Art/Direction/Sources.tsv)를 기준으로 재현한다. 에셋의 이미지·파일과 소개 사이트의 스크린샷·브랜드 로고는 별도로 취급한다. 프로젝트의 Blender 캐릭터·마크에는 배경 팩의 CC0가 적용되지 않는다.
3. 공개 맵 공유 코드는 조각과 장치 식별자 및 배치값만 사용한다. 외부 모델·오디오 파일을 맵에 내장하지 않는다.
4. 새 MIT 코드나 배포 고지를 추가할 때 [SteamPipe 검사기](Tools/Steam/README.md)의 허용 목록과 파일 검사를 함께 갱신한다. 현재 검사기가 임의 고지를 자동 포함한다고 가정하지 않는다. 실제 채택한 자산의 제작 이력과 AI 사용 내역은 Steam 제출 전에 다시 대조한다.

## 검증의 경계

제작자의 웹사이트 원본 저장소, 팩 내부 라이선스, 고정 커밋의 파일 목록과 공개 개발 토론을 확인했다. X·Reddit·itch.io·kenney.nl·quaternius.com 등 일부 웹사이트 직접 접근은 제한됐다. 제작자의 GitHub 원본과 제삼자가 보존한 고지는 각각 구분했다. 캐릭터 동작의 리타기팅, 셰이더 설치, Unity 임포트·GPU 부하, 멀티플레이 동시 효과, 음원 청음·재생과 권리 주장 실험은 이번 조사에 포함하지 않았다.
