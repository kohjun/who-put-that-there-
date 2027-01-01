using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 별도 카메라 한 대로 대기실 세트와 시상대를 그린다. 실제 주자의 상태는 건드리지 않는다.
    internal sealed class Showroom : System.IDisposable
    {
        // 실제 플레이어와 분리한 촬영 세트다. 한 카메라의 받침 네 개는 같은 메시와 도료를 쓴다.
        internal sealed class Plinth : System.IDisposable
        {
            private readonly Mesh mesh, disc;
            private readonly Material enamel, shadow;
            private readonly Texture2D palette;

            // 홈의 회전대 뒤에 태엽식 발사 게이트를 세운다. 실루엣과 이름에 닿지 않게
            // 화면 안쪽으로 기울인 채 받침과 같은 메시, 같은 8색 재질에 합친다.
            internal static void LaunchHoop(ToyMould m)
            {
                var center = new Vector3(0, .74f, -.82f);
                var facing = new Vector3(90, 0, 0);
                m.Ring(0, center, 1.014f, .818f, .114f, facing, 64);
                m.Bezel(1, center + Vector3.forward * .056f, 1.01f, .817f, .041f, facing, 64);
                m.Bezel(4, center + Vector3.forward * .097f, .932f, .825f, .023f, facing, 64);
                for (int i = 0; i < 20; i++)
                {
                    float angle = 18 * i;
                    var direction = Quaternion.Euler(0, 0, angle) * Vector3.up;
                    if (direction.y < -.73f) continue;
                    bool hub = i % 5 == 0;
                    var anchor = center + direction * .958f;
                    if (hub)
                    {
                        m.Ring(0, anchor, .164f, 0, .216f, facing, 20);
                        m.Bezel(5, anchor + Vector3.forward * .108f, .153f, 0, .044f, facing, 20);
                        m.Oval(1, anchor + Vector3.forward * .14f, new Vector3(.081f,.044f,.027f), 12, 5);
                    }
                    else
                    {
                        m.Box(i % 2 == 0 ? 6 : 7, anchor + Vector3.forward * .099f,
                            new Vector3(.122f, .074f, .028f), new Vector3(0, 0, angle), true);
                    }
                }
            }

            internal Plinth(bool cover = false)
            {
                var mould = new ToyMould();
                if (cover) LaunchHoop(mould);
                // 흰색 회전판을 하늘색 드럼 위에 얹고 움푹 들어간 틈과 작은 금속 고정구를 둔다.
                mould.Ring(3, Vector3.down * .104f, .63f, 0, .06f, sides: 48);
                mould.Ring(6, Vector3.down * .10f, .666f, .615f, .03f, sides: 48);
                mould.Ring(0, Vector3.down * .079f, .679f, 0, .059f, sides: 48);
                mould.Ring(3, Vector3.down * .046f, .654f, 0, .024f, sides: 48);
                mould.Ring(1, Vector3.down * .03f, .69f, 0, .025f, sides: 48);
                mould.Bezel(1, Vector3.down * .018f, .69f, 0, .018f, sides: 48);
                for (int i = 0; i < 12; i++)
                {
                    var turn = new Vector3(0, i * 30f, 0);
                    var at = Quaternion.Euler(turn) * new Vector3(0, -.079f, .678f);
                    mould.Box(4, at, new Vector3(.092f, .025f, .014f), turn);
                }
                var shape = Resources.Load<Shader>("VFX/WindupShade");
                if (shape && shape.isSupported)
                {
                    disc = StandShadow.Disc();
                    shadow = new Material(shape) { name = "StandShadow" };
                    shadow.EnableKeyword("_WINDUP_STAND");
                }
                else mould.Oval(2, Vector3.zero, new Vector3(.44f, .007f, .31f), 24, 4);
                mesh = mould.Finish("WindupStand");
                palette = new Texture2D(8, 1, TextureFormat.RGBA32, false)
                    { name = "StandPalette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                palette.SetPixels(new Color[] { ToyUi.Blue, MultiplayerHud.Paper, new Color32(132, 171, 196, 255),
                    new Color32(34, 73, 121, 255), new Color32(144, 246, 247, 255),
                    MultiplayerHud.Gold, new Color32(255, 79, 131, 255), MultiplayerHud.Mint });
                palette.Apply(false, true);
                enamel = new Material(StageEnamel.Select()) { name = "StandEnamel" };
                enamel.SetTexture("_BaseMap", palette);
                enamel.SetFloat("_Smoothness", .24f);
            }

            internal StandShadow Place(Transform parent, RunnerVisual model)
            {
                var baseObject = new GameObject("WindupStand");
                baseObject.transform.SetParent(parent, false);
                baseObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var display = baseObject.AddComponent<MeshRenderer>();
                display.sharedMaterial = enamel;
                display.shadowCastingMode = ShadowCastingMode.Off;
                display.receiveShadows = false;
                return shadow ? new StandShadow(parent, model, shadow, disc) : null;
            }

            public void Dispose()
            {
                if (shadow) Object.Destroy(shadow);
                if (disc) Object.Destroy(disc);
                Object.Destroy(enamel);
                Object.Destroy(palette);
                Object.Destroy(mesh);
            }
        }

        internal static readonly Color Sky = new Color32(79, 194, 255, 255);
        private const int PreviewLayer = 2; // Unity 기본 Ignore Raycast 레이어. 복제한 외장에만 지정한다.

        internal static void PrepareRobot(RunnerVisual robot)
        {
            robot.PreparePreview();
            foreach (var surface in robot.GetComponentsInChildren<Renderer>(true))
                surface.gameObject.layer = PreviewLayer;
        }

        // 단체 무대와 개인 무대는 서로 반대쪽에서 촬영한다. 배경과 받침을 제외한 외장에만
        // 카메라 쪽에서 빛을 보탠다. 가장 긴 사거리도 7.5m라 16m 이상 떨어진 옆 무대에 닿지 않는다.
        internal static void AddFill(Transform parent, bool lineup)
        {
            var light = new GameObject("PreviewFill").AddComponent<Light>();
            var t = light.transform;
            t.SetParent(parent, false);
            t.localPosition = lineup ? new Vector3(-.46f, 1.77f, .74f) : new Vector3(.79f, 1.84f, 2.8f);
            var aim = lineup ? new Vector3(0, .18f, 5) : Vector3.up;
            t.localRotation = Quaternion.LookRotation(aim - t.localPosition);
            light.type = LightType.Spot;
            light.cullingMask = 1 << PreviewLayer;
            light.shadows = LightShadows.None;
            light.color = new Color32(255, 249, 239, 255);
            light.range = lineup ? 7.5f : 4.4f;
            light.intensity = lineup ? 5.9f : 3.15f;
            light.spotAngle = lineup ? 92f : 76f;
            light.innerSpotAngle = lineup ? 70f : 46f;
        }

        // 옷장과 단체 사진에만 청색 후광 조명을 추가한다. 로봇을 제외한 코스와 UI,
        // 장치 진열대의 조명에는 영향을 주지 않는다.
        internal static void LightPortrait(Transform parent, bool lineup)
        {
            AddFill(parent, lineup);
            if (VisualBudget.Economy) return;
            var edge = new GameObject("PreviewRim").AddComponent<Light>();
            edge.transform.SetParent(parent, false);
            edge.transform.localPosition = lineup ? new Vector3(1.2f, 1.83f, 7.2f) : new Vector3(-1.4f, 2.25f, -1.2f);
            var aim = lineup ? new Vector3(0, .16f, 5) : Vector3.up;
            edge.transform.localRotation = Quaternion.LookRotation(aim - edge.transform.localPosition);
            edge.type = LightType.Spot;
            edge.cullingMask = 1 << PreviewLayer;
            edge.shadows = LightShadows.None;
            edge.color = new Color32(161, 216, 255, 255);
            edge.range = lineup ? 6.8f : 4.1f;
            edge.intensity = lineup ? 5.2f : 3.6f;
            edge.spotAngle = lineup ? 128f : 72f;
            edge.innerSpotAngle = lineup ? 106f : 48f;
        }

        private static readonly System.Collections.Generic.HashSet<int> Occupied = new System.Collections.Generic.HashSet<int>();
        private int berth = -1;
        private readonly Plinth plinth;
        private readonly GameObject stage;
        private readonly RunnerVisual template;
        private readonly RunnerVisual[] cast = new RunnerVisual[4];
        private readonly StandShadow[] shadows = new StandShadow[4];
        private readonly int[] paint = new int[4];
        private readonly int[] outfits = new int[4];
        private TrophyStage theatre;
        private float podiumStart;
        private RoomState lastScene;
        private readonly Camera camera;
        private readonly RenderTexture image;

        private readonly RaceAudio audio;
        private CeremonySound sounds;
        private int[] prizeOrder;
        internal AwardCamera Shot { get; private set; }
        internal PrizeCard FirstPrize { get; private set; }
        internal PrizeCard SecondPrize { get; private set; }

        internal Showroom(PlayerMotor source, RaceAudio sound = null)
        {
            audio = sound;
            if (!source || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            template = source.GetComponentInChildren<RunnerVisual>(true);
            if (!template) return;
            image = DisplaySamples.Create(1024, 448, "RobotLineup");
            if (!image.Create()) return;
            plinth = new Plinth();
            stage = new GameObject("Showroom");
            // 한 에디터에서 두 클라이언트를 실행해도 서로의 무대가 보이지 않게 한다.
            int slot = 0;
            while (!Occupied.Add(slot)) ++slot;
            berth = slot;
            stage.transform.position = new Vector3(20 * slot, 3000, 0);
            camera = new GameObject("ShowroomCamera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.orthographic = true;
            camera.orthographicSize = 1.35f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            camera.targetTexture = image;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 16;
            LightPortrait(stage.transform, true);
        }

        internal static int StageSlot(bool podium, int col, int count)
        {
            if (count == 3 && podium && col < 2) return 1 - col;
            return col;
        }

        // 중간 라운드에서는 미완주도 장면에 반영한다. 마지막 시상식과 최종 결과는 누적 순위가 우선이다.
        internal static RobotGesture ResultPose(bool retry, int rank, float elapsed, out float age)
        {
            age = Mathf.Max(0, elapsed);
            if (retry)
            {
                if (age < RobotAct.DefeatDuration) return RobotGesture.Defeat;
                age -= RobotAct.DefeatDuration;
            }
            else if (rank == 0) return RobotGesture.Victory;
            age = Mathf.Repeat(Mathf.Max(0, age - rank * .21f), RoomSession.GestureDuration + .45f);
            return RobotGesture.Cheer;
        }

        internal void PrepareAwards(RoomSession room, float age)
        {
            if (prizeOrder != room.Standings)
            {
                prizeOrder = room.Standings;
                var first = SpecialPrize.Pick(room.Players, prizeOrder);
                FirstPrize = new PrizeCard(first);
                SecondPrize = first.Kind == PrizeKind.None ? default :
                    new PrizeCard(SpecialPrize.Pick(room.Players, prizeOrder, first));
            }
            int count = Mathf.Min(3, room.Standings.Length);
            int prizes = !FirstPrize.Present ? 0 : SecondPrize.Present ? 2 : 1;
            if (audio)
            {
                while (sounds.Advance(age, count, prizes, out var cue, out var gain))
                    audio.PlayAward(cue, gain);
            }

            Shot = new AwardCamera(age);
            if (!stage) return;
            theatre ??= new TrophyStage(stage.transform);
            camera.targetTexture = theatre.Screen;
            theatre.Pose(count, age);
            Arrange(room, new Rect(0, 0, 1280, 720), room.Standings, 0, age);
            camera.transform.SetLocalPositionAndRotation(Shot.Position, Shot.Rotation);
            camera.orthographicSize /= Shot.Zoom;
        }

        internal void DrawAwards(Rect scene)
        {
            if (theatre != null && Event.current.type == EventType.Repaint)
                GUI.DrawTexture(scene, theatre.Screen, ScaleMode.StretchToFill, false);
        }

        internal void FinishAwards()
        {
            sounds = default;
            prizeOrder = null;
            if (theatre == null) return;
            camera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            camera.targetTexture = image;
            theatre.Dispose();
            theatre = null;
            lastScene = RoomState.Menu;
        }

        internal void PrepareResults(RoomSession room)
        {
            if (!stage) return;
            var layout = new MatchHud.BoardLayout(1280, 720, room.Standings.Length, true);
            Arrange(room, layout.Robots, room.Standings, 0);
        }

        internal void PrepareLobby(RoomSession room, int first)
        {
            if (stage) Arrange(room, RoomLayout.Lineup(room.Count > 4), null, first);
        }

        internal void Draw(RoomSession room, Rect bounds, int[] places, int first)
        {
            if (!stage || Event.current.type != EventType.Repaint) return;
            // 순위는 정산 화면에서 확정하고, 대기실의 프리뷰는 LateUpdate에서 갱신한다.
            if (places != null) Arrange(room, bounds, places, first);
            GUI.DrawTexture(bounds, image, ScaleMode.StretchToFill, false, 0, Color.white, 0, 14);
        }

        private void Arrange(RoomSession room, Rect bounds, int[] places, int first, float awardAge = -1)
        {
            bool show = awardAge >= 0;
            bool result = places != null;
            // 시상대에 들어온 때부터 예비 동작과 도약을 보여 준다. 이전 방의 재생 위치를 이어받지 않는다.
            if (result && room.State != lastScene) podiumStart = Time.unscaledTime;
            lastScene = room.State;
            int count = result ? Mathf.Min(3, places.Length) : Mathf.Min(4, room.Count - first);
            if (count <= 0) return;
            int n = 0, seen = 0;
            float span = show ? 12.8f : Mathf.Max(5.3f, 1.65f * count);
            camera.orthographicSize = span * .5f * bounds.height / bounds.width;
            camera.aspect = bounds.width / bounds.height;
            for (int i = 0; i < room.Players.Length; ++i)
            {
                if (n == count) break;
                int rank = StageSlot(result, n, count);
                int slot = result ? places[rank] : i;
                var player = room.Players[slot];
                if (player == null || (!result && seen++ < first)) continue;
                var bot = cast[n];
                if (!bot)
                {
                    var stand = new GameObject("Stand").transform;
                    stand.SetParent(stage.transform, false);
                    bot = cast[n] = Object.Instantiate(template, stand, false);
                    bot.gameObject.SetActive(true);
                    PrepareRobot(bot);
                    shadows[n] = plinth.Place(stand, bot);
                    paint[n] = outfits[n] = -1;
                }
                if (!bot.transform.parent.gameObject.activeSelf) bot.transform.parent.gameObject.SetActive(true);
                if (paint[n] != player.Color) bot.SetTint(RunnerColors.Get(paint[n] = player.Color));
                if (outfits[n] != player.Outfit)
                {
                    bot.SetOutfit(player.Outfit);
                    outfits[n] = player.Outfit;
                }
                if (show)
                {
                    var position = AwardShow.Position(rank, count, awardAge);
                    var stand = bot.transform.parent;
                    stand.SetLocalPositionAndRotation(position, Quaternion.Euler(6, 0, 0) *
                        Quaternion.Euler(0, 180 + position.x * 3, 0));
                    stand.localScale = Vector3.one * (rank == 0 ? 1.01f : .94f);
                    float poseTime = Mathf.Max(0, awardAge - (rank == 0 ? 1.36f : rank == 1 ? .85f : .4f));
                    if (rank != 0) poseTime = Mathf.Repeat(poseTime, RoomSession.GestureDuration + .39f);
                    bot.PreviewPose(rank == 0 ? RobotGesture.Victory : RobotGesture.Cheer, poseTime);
                    shadows[n]?.Follow();
                    n++;
                    continue;
                }
                float x = (n + .5f - count * .5f) * span / count;
                // 머리 장식과 승리 점프의 여백을 남기고 양옆 두 자리를 살짝 내린다.
                float height = result && rank != 0 ? -.14f * camera.orthographicSize : 0;
                float size = Mathf.Min(span / (count * 1.69f), camera.orthographicSize * (result ? .69f : .75f));
                bot.transform.parent.SetLocalPositionAndRotation(new Vector3(x, -.96f * size + height, 5),
                    Quaternion.Euler(8, 0, 0) * Quaternion.Euler(0, 180 + x * 5, 0));
                bot.transform.parent.localScale = Vector3.one * size;
                var gesture = room.Gesture(slot, out float age);
                if (result)
                {
                    bool round = room.State == RoomState.RoundResult && room.Round < room.Options.Rounds;
                    float elapsed = round ? AwardShow.Age(room.Remaining) : Time.unscaledTime - podiumStart;
                    gesture = ResultPose(round && player.FinishPlace == 0, rank, elapsed, out age);
                }
                // 대기 동작의 시점만 나눈다. 실제 손짓과 순위 연출은 정해진 시계를 따른다.
                if (gesture == RobotGesture.Idle) age += slot * .73f;
                bot.PreviewPose(gesture, age);
                shadows[n]?.Follow();
                n++;
            }
            for (int i = n; i < 4; i++)
                if (cast[i] && cast[i].transform.parent.gameObject.activeSelf) cast[i].transform.parent.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            FinishAwards();
            if (berth >= 0)
            {
                Occupied.Remove(berth);
                berth = -1;
            }
            if (stage)
            {
                stage.SetActive(false);
                camera.targetTexture = null;
                Object.Destroy(stage);
            }
            plinth?.Dispose();
            if (!image) return;
            image.Release();
            Object.Destroy(image);
        }
    }
}
