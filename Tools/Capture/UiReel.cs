#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WhoPutThatThere.Tests
{
    // 수동 촬영 때만 PlayTests에 추가한다. Game View의 카메라와 IMGUI를 함께 그린다.
    public sealed class UiReel
    {
        private const string Folder = "TestResults/UiCapture";
        private const string Path = "Assets/_Project/Scenes/SkyFactory.unity";
        private readonly List<RoomSession> guests = new List<RoomSession>();
        private readonly List<Rect> lines = new List<Rect>();
        private readonly List<string> warnings = new List<string>();
        private Scene loaded, previousScene;
        private SoloTrial trial;
        private LocalMultiplayer host;
        private bool oldLanguage;
        private int fontErrors, missingPanels;
        private readonly List<string> hudText = new List<string>();
        private RenderTexture target;
        private Camera lens;
        private int viewportWidth, viewportHeight;
        private Texture2D image;
        private MethodInfo render;
        private string shot;

        private void Measure(Rect area, string text, GUIStyle style)
        {
            hudText.Add(text);
            viewportWidth = Screen.width;
            viewportHeight = Screen.height;
            if (!style.font || !style.font.name.Contains("Pretendard")) fontErrors++;
            var content = new GUIContent(text);
            var size = style.CalcSize(content);
            if (style.wordWrap && size.x > area.width)
                size = new Vector2(area.width, style.CalcHeight(content, area.width));
            int align = (int)style.alignment;
            Vector2 origin = area.min + new Vector2((area.width-size.x) * (align%3) / 2f,
                (area.height-size.y) * (align/3) / 2f);
            var bounds = new Rect(GUIUtility.GUIToScreenPoint(origin), Vector2.zero);
            bounds.max = GUIUtility.GUIToScreenPoint(origin + size);
            int index = lines.Count;
            if (size.x > area.width + 1 || size.y > area.height + 1)
                warnings.Add($"{shot} label {index} box {area.width:F0}x{area.height:F0} text {size.x:F0}x{size.y:F0}");
            for (int i = 0; i < index; ++i)
            {
                var b = lines[i];
                if (Mathf.Min(b.xMax, bounds.xMax) - Mathf.Max(b.x, bounds.x) > 2 &&
                    Mathf.Min(b.yMax, bounds.yMax) - Mathf.Max(b.y, bounds.y) > 2)
                    warnings.Add($"{shot} overlap {i} {index}");
            }
            lines.Add(bounds);
        }

        private void Draw()
        {
            var old = RenderTexture.active;
            var previous = lens.targetTexture;
            try
            {
                // 배치 모드의 기본 디스플레이는 640×480이다. 카메라도 Game View와 동일한
                // 전체 크기 버퍼에 그려 이전 화면의 일부가 다음 사진에 남지 않게 한다.
                lens.targetTexture = target;
                RenderTexture.active = target;
                GL.Clear(true, true, Color.black);
                RenderTexture.active = old;
                lens.Render();
                foreach (var camera in Camera.allCameras)
                {
                    if (camera == lens || !camera.targetTexture) continue;
                    if (camera.targetTexture.name is "RobotLineup" or "OutfitPreview" or "TrophyTheatre") camera.Render();
                }
                render.Invoke(null, new object[] { target, 0, new Vector2(-50, -50), false, true });
            }
            finally
            {
                lens.targetTexture = previous;
                RenderTexture.active = old;
            }
        }

        // 720p 비교 시퀀스와 독립적으로, 실제 주행 카메라를 움직이지 않고 고해상도 원본도 보관한다.
        // UI를 합성하지 않고 MSAA 타깃은 단일 샘플로 해소한 다음 읽는다.
        private void Photograph(string name, int samples = 4)
        {
            const int width = 1920, height = 1080;
            var old = RenderTexture.active;
            var previous = lens.targetTexture;
            var frame = DisplaySamples.Create(width, height, name, samples);
            var resolved = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var photo = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                Assert.IsTrue(frame.Create());
                lens.targetTexture = frame;
                lens.Render();
                Graphics.Blit(frame, resolved);
                RenderTexture.active = resolved;
                photo.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                File.WriteAllBytes($"{Folder}/{name}.png", photo.EncodeToPNG());
                // CI 알림 한도에 맞춰 해상도 대조 표본만 요약하고 모든 원본의 값은 감사 파일에 보관한다.
                string group = name[0] is '8' or '9' ? "Photo" : "Study";
                File.AppendAllText(Folder + "/audit.txt", FormattableString.Invariant(
                    $"{group} {name} {width}x{height} target {samples} MSAA {frame.antiAliasing} {QualitySettings.activeColorSpace} scale {VisualBudget.Scale:F2}\n"));
            }
            finally
            {
                lens.targetTexture = previous;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(resolved);
                frame.Release();
                UnityEngine.Object.Destroy(frame);
                UnityEngine.Object.Destroy(photo);
            }
        }

        // 같은 틱에서 평균색, 인쇄 단독, 요철·도막 단독을 비교한다. 20/22/23은 항상 두 기능을 모두 켠 원본.
        private void StudyFinish(int first)
        {
            var paints = new Dictionary<Material, Texture>();
            foreach (var renderer in trial.Course.GetComponentsInChildren<MeshRenderer>())
            {
                var m = renderer.sharedMaterial;
                if (!m || !m.name.StartsWith("Stamped", StringComparison.Ordinal) ||
                    m.shader.name != "WhoPutThatThere/BuoyVinyl" || !m.IsKeywordEnabled("_NORMALMAP") ||
                    !m.IsKeywordEnabled("_METALLICSPECGLOSSMAP")) continue;
                paints[m] = m.GetTexture("_BaseMap");
            }
            Assert.IsNotEmpty(paints, "주행판 도료나 상세 마감이 적용되지 않았습니다.");
            var mean = RenderTexture.GetTemporary(1, 1, 0, RenderTextureFormat.ARGB32);
            var old = RenderTexture.active;
            try
            {
                // 한 코스의 모든 칠은 같은 인쇄판을 쓴다. 마지막 밉 한 픽셀로 색조를 보존한다.
                Texture sheet = null;
                foreach (var entry in paints)
                {
                    if (!sheet) sheet = entry.Value;
                    Assert.AreSame(sheet, entry.Value);
                }
                Graphics.Blit(sheet, mean);
                RenderTexture.active = old;
                for (int mode = 0; mode < 3; ++mode)
                {
                    foreach (var entry in paints)
                    {
                        var m = entry.Key;
                        m.SetTexture("_BaseMap", mode == 1 ? entry.Value : mean);
                        if (mode == 2)
                        {
                            m.EnableKeyword("_NORMALMAP");
                            m.EnableKeyword("_METALLICSPECGLOSSMAP");
                        }
                        else
                        {
                            m.DisableKeyword("_NORMALMAP");
                            m.DisableKeyword("_METALLICSPECGLOSSMAP");
                        }
                    }
                    Save($"{first + mode:D2}_Drive");
                }
            }
            finally
            {
                foreach (var entry in paints)
                {
                    entry.Key.SetTexture("_BaseMap", entry.Value);
                    entry.Key.EnableKeyword("_NORMALMAP");
                    entry.Key.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(mean);
            }
        }

        private void Save(string name, bool publish = true)
        {
            shot = name;
            // 카메라가 다음 렌더에서 사용할 실제 프리뷰 모델과 글꼴 아틀라스를 준비한다.
            Draw();
            lines.Clear();
            hudText.Clear();
            bool painted = false;
            MultiplayerHud.PaintedPractice = () => painted = true;
            UiLabel.Measure = Measure;
            var old = RenderTexture.active;
            try
            {
                Draw();
                // 실험실 시험 주행은 빈 화면, 출발은 맵명과 숫자 한 개가 정상이다.
                bool testRun = host && host.Room.IsLab && host.Room.State == RoomState.Racing;
                int minLabels = host && host.Room.State == RoomState.Countdown ? 2 : 3;
                if (testRun ? !painted : lines.Count < minLabels) missingPanels++;
                if (name is "76_Entry" or "76_EntryEn")
                    Assert.AreEqual(2, lines.Count, "출발 때에는 코스명과 숫자만 표시해야 합니다.");
                if (name is "05_Race" or "05_RaceEn" or "13_RaceFull" or "77_Half" or "77_HalfEn")
                    CheckRaceLabels();
                if (name is "80_Board" or "80_BoardEn")
                    CollectionAssert.Contains(hudText, "16th");
                if (publish)
                {
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    File.WriteAllBytes($"{Folder}/{name}.png", image.EncodeToPNG());
                }
                File.AppendAllText(Folder + "/audit.txt", $"{name} {viewportWidth}x{viewportHeight} labels {lines.Count} fontErrors {fontErrors}\n");
            }
            finally
            {
                MultiplayerHud.PaintedPractice = null;
                UiLabel.Measure = null;
                RenderTexture.active = old;
            }
        }

        // 촬영용 닉네임은 모두 다르다. 화면에 나타난 각 이름이 실제 순위 행에만 있는지 확인한다.
        private void CheckRaceLabels()
        {
            var room = host.Room;
            for (int i = 0; i < room.Players.Length; ++i)
            {
                var player = room.Players[i];
                if (player == null) continue;
                int rank = RaceOrder.Position(room, i);
                int count = hudText.FindAll(t => t == player.Name).Count;
                if (rank > 3 && i != room.LocalSlot)
                {
                    Assert.AreEqual(0, count, shot);
                    continue;
                }
                Assert.AreEqual(1, count, shot);
                int index = hudText.IndexOf(player.Name);
                Assert.Greater(index, 0);
                Assert.AreEqual(MatchText.RankLabel(rank), hudText[index - 1], shot);
                Assert.LessOrEqual(lines[index].xMax, LiveStandings.Right + 1, shot);
            }
        }

        private void Both(string name)
        {
            Save(name);
            UiLanguage.English = true;
            try { Save(name + "En", false); }
            finally { UiLanguage.English = false; }
        }

        private IEnumerator Until(Func<bool> ready)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 35;
            do
            {
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), shot + " " + host.Room.State);
                foreach (var g in guests) g.Poll(Time.unscaledDeltaTime);
                yield return null;
            } while (!ready());
        }

        private void Advance(double seconds)
        {
            foreach (var g in guests) { g.Poll(seconds); g.Poll(0); }
            host.Room.Poll(seconds);
        }

        private void Activate(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != Path) return;
            loaded = scene;
            SceneManager.SetActiveScene(scene);
        }

        // 소프트웨어 렌더러에서 3D 시상식과 90장 시점 검사를 포함한 전체 원본을 기록한다.
        [UnityTest, Timeout(1800000)]
        public IEnumerator CaptureGameViews()
        {
            oldLanguage = UiLanguage.English;
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/audit.txt", "");
            render = typeof(EditorGUIUtility).GetMethod("RenderPlayModeViewCamerasInternal", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(render, "Unity 6 Game View API");
            target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Assert.IsTrue(target.Create());
            image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            previousScene = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(Path);
            if (!scene.isLoaded)
            {
                // 실제 게임처럼 Start에서 이 씬의 하늘, 태양과 환경광을 읽어야 한다.
                SceneManager.sceneLoaded += Activate;
                yield return SceneManager.LoadSceneAsync(Path, LoadSceneMode.Additive);
                SceneManager.sceneLoaded -= Activate;
                scene = loaded;
            }
            yield return null;
            foreach (var root in scene.GetRootGameObjects()) if (root.TryGetComponent(out trial)) break;
            Assert.IsTrue(trial && trial.didStart);
            foreach (var camera in Camera.allCameras)
                if (camera.gameObject.scene == scene && camera.CompareTag("MainCamera")) lens = camera;
            Assert.IsTrue(lens);
            UiLanguage.English = false;
            var menu = trial.GetComponent<PauseMenu>();
            if (!menu.IsOpen) menu.ShowTitle();
            yield return null;
            // 첫 번째 글자 아틀라스와 GPU 작업이 다음 프레임에 반영될 때까지 기다린다.
            Draw();
            yield return null;
            Draw();
            yield return null;
            Both("01_Menu");
            var oldOutfit = trial.Outfit;
            trial.ApplyOutfit(RoomOutfit.Collection(1, 0));
            menu.OpenOutfit();
            yield return null;
            yield return null;
            Both("74_Outfit");
            menu.Close();
            trial.ApplyOutfit(oldOutfit);
            menu.ShowTitle();
            menu.OpenSettings();
            Both("07_Settings");
            menu.Close();
            menu.ShowTitle();
            menu.AskToQuit();
            Both("10_Confirm");
            menu.Close();
            menu.OpenHelp();
            yield return null;
            Both("75_Help");
            menu.Close();
            yield return RecordMouseLook();
            trial.OpenMultiplayer();
            host = trial.GetComponent<LocalMultiplayer>();
            host.GetComponent<MultiplayerHud>().SetLocalPlayer("태엽", 0, 7777);
            yield return null;
            yield return null;
            Both("79_Room");
            host.OpenLab(true);
            yield return null;
            var lab = host.GetComponent<BuildController>().Lab;
            Assert.IsTrue(lab.Replace(OfficialCourses.Create(CourseTheme.Candy), false));
            yield return null;
            yield return null;
            var build = host.GetComponent<BuildController>();
            build.CenterView(new Vector3(-6, 8, 60), 31, -26);
            Both("04_Editor");
            yield return RideCourses();
            yield return RecordPassages();
            host.Leave();
            yield return null;
            yield return PlayRound(false);
            foreach (var guest in guests) guest.Dispose();
            guests.Clear();
            host.Leave();
            yield return null;
            yield return PlayRound(true);
            foreach (var guest in guests) guest.Dispose();
            guests.Clear();
            host.Leave();
            yield return null;
            host.OpenLab(true);
            yield return null;
            yield return CaptureChain();
            Assert.AreEqual(target.width, viewportWidth);
            Assert.AreEqual(target.height, viewportHeight);
            Assert.That(fontErrors, Is.Zero);
            Assert.That(missingPanels, Is.Zero, "Game View IMGUI");
        }

        // 촬영용 앵글을 지정하지 않고 실제 입력과 RaceCamera.LateUpdate를 통과시킨다.
        // 15fps 90프레임. 각 방향의 마지막 두 프레임은 입력을 멈춰 실제 렌즈 각도를 확인한다.
        private IEnumerator RecordMouseLook()
        {
            var input = trial.Runner.GetComponent<LocalPlayerInput>();
            var view = lens.GetComponent<RaceCamera>();
            Assert.IsTrue(input.isActiveAndEnabled && view.isActiveAndEnabled && !input.MenuOpen);
            Assert.Greater(view.Sensitivity, 0f);
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 15;
                for (int i = 0; i < 3; i++)
                {
                    input.ReplayMouse(Vector2.zero);
                    yield return null;
                }
                var origin = lens.transform.eulerAngles;
                var start = trial.Runner.transform.position;
                var last = Vector2.zero;
                int frame = 0;
                var stops = new (int frames, float right, float up)[]
                {
                    (4, 0, 0), (17, 60, 0), (26, -60, 0), (14, 0, 0),
                    (9, 0, 16), (13, 0, -18), (7, 0, 0)
                };
                foreach (var stop in stops)
                {
                    var from = last;
                    var to = new Vector2(stop.right, stop.up);
                    for (int i = 1; i <= stop.frames; ++i)
                    {
                        var angle = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, i / (stop.frames - 2f)));
                        var delta = (angle - last) / view.Sensitivity;
                        if (view.InvertY) delta.y = -delta.y;
                        input.ReplayMouse(delta);
                        last = angle;
                        yield return null;
                        Save($"Look_{frame++:D3}");
                    }
                    var actual = lens.transform.eulerAngles;
                    Assert.That(Mathf.DeltaAngle(origin.y, actual.y), Is.EqualTo(stop.right).Within(.15f));
                    Assert.That(Mathf.DeltaAngle(origin.x, actual.x), Is.EqualTo(-stop.up).Within(.15f));
                    var displacement = trial.Runner.transform.position - start;
                    Assert.Less(new Vector2(displacement.x, displacement.z).magnitude, .05f);
                }
                Assert.AreEqual(90, frame);
            }
            finally { Time.captureDeltaTime = previous; }
        }

        // 첫 발만 가속판에 둔다. 다음 장치까지의 이동, 범퍼 피격과 반동은 실험실 호스트가 계산한다.
        private IEnumerator CaptureChain()
        {
            var track = CourseLayout.Template();
            track.Name = "연쇄 실험실";
            track.Theme = CourseTheme.Midnight;
            track.Devices.Add(new PlacedDevice { Kind = DeviceKind.SpeedPad, Position = new System.Numerics.Vector3(0, 0, 12), Owner = -1 });
            track.Devices.Add(new PlacedDevice { Kind = DeviceKind.Bumper, Position = new System.Numerics.Vector3(0, 0, 14), Owner = -1 });
            Assert.IsTrue(host.GetComponent<BuildController>().Lab.Replace(track, false));
            yield return null;
            yield return null;
            Assert.IsTrue(host.ToggleLabPlay());
            for (int i = 0; i < 5; i++) yield return null;
            var view = lens.GetComponent<RaceCamera>();
            var at = new Pose(lens.transform.position, lens.transform.rotation);
            float fov = lens.fieldOfView;
            float dt = Time.captureDeltaTime;
            try
            {
                // 카메라만 앞쪽으로 옮긴다. 눈과 로봇의 자세는 주행과 같은 LateUpdate에서 그린다.
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                yield return null;
                view.enabled = false;
                var eye = new Vector3(4.3f, 2.6f, 11.1f);
                lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(0, 1.06f, 13.1f) - eye));
                lens.fieldOfView = 45;
                // 무입력 감속을 고려해 패드의 출구 쪽에서 출발한다. 실제 설치 검사와
                // 이동 틱을 통과해야 하며, 두 번째 장치까지 워프하거나 피격을 주입하지 않는다.
                trial.Runner.Respawn(new Vector3(0, .042f, 12.6f), Quaternion.identity);
                Physics.SyncTransforms();
                var player = host.Room.Players[0];
                for (int n = 0; n < 90 && player.LastDevice < 0; n++) yield return null;
                Assert.AreEqual(0, player.LastDevice, "가속 발판");
                int launch = player.LastDeviceTick;
                int impactFrame = 0;
                var impulse = player.Pose.Planar;
                float furthest = player.Pose.Position.Z;
                for (int n = 0; n < 90 && player.LastDevice == 0; n++)
                {
                    CloseShot($"Brace_{impactFrame:D3}", new Vector3(3.55f, 1.1f, 1.25f), .88f);
                    Save($"Bounce_{impactFrame++:D3}");
                    yield return null;
                    furthest = Mathf.Max(furthest, player.Pose.Position.Z);
                }
                Assert.AreEqual(1, player.LastDevice, $"범퍼 출발 {launch} {impulse} 최대 Z {furthest} 위치 {player.Pose.Position} 보호 {player.ProtectedUntil}");
                Assert.That(player.LastDeviceTick - launch, Is.InRange(1, RoomSession.TickRate));
                int contactFrame = impactFrame;
                // 실험실의 원래 30Hz 틱을 그대로 촬영한다. 범퍼를 지난 뒤에는 렌즈만 따라간다.
                while (impactFrame < 60)
                {
                    if (impactFrame == contactFrame + 2) Save("19_Combo");
                    if (impactFrame > contactFrame + 2)
                    {
                        var toward = trial.Runner.transform.position + Vector3.up * .95f - eye;
                        lens.transform.rotation = Quaternion.Slerp(lens.transform.rotation,
                            Quaternion.LookRotation(toward), .32f);
                    }
                    CloseShot($"Brace_{impactFrame:D3}", new Vector3(3.55f, 1.1f, 1.25f), .88f);
                    Save($"Bounce_{impactFrame++:D3}");
                    yield return null;
                }
            }
            finally
            {
                host.CaptureInterval = 0;
                Time.captureDeltaTime = dt;
                lens.fieldOfView = fov;
                lens.transform.SetPositionAndRotation(at.position, at.rotation);
                view.enabled = true;
            }
            Assert.IsTrue(host.ToggleLabPlay());
            yield return null;
            yield return null;
        }

        // 편집기의 실제 F5 주행 경로로 진입한다. 추적 시점과 옆에서 본 같은 지점을
        // 각각 기록해 상판, 높이 차와 옆면을 동일한 렌즈로 비교한다.
        // 에디터에서 시험할 사본에만 적용한다. 출발과 도착 높이에 이어지는 후속 구간과
        // 장치는 같이 옮기되 실제 프리셋과 플레이어의 저장 슬롯은 변경하지 않는다.
        private static CourseTile Tune(CourseLayout map, int i)
        {
            int rise = i == 1 ? 2 : i == 3 ? 3 : 0;
            CourseTile sample = default;
            if (rise != 0)
                map.Tiles.RemoveAll(t => t.Kind == TileKind.Deck && t.X == 0 && t.Length == (i == 1 ? 4 : 2) &&
                    t.Z == (i == 1 ? 18 : 17));
            // 편집 예제의 치수는 원래 본선에만 적용한다. 추가 갈림길은 기본 크기와 방향을 유지한다.
            int originalEnd = map.Tiles.FindLastIndex(t => t.IsTrap);
            for (int index = 0; index < map.Tiles.Count; index++)
            {
                var t = map.Tiles[index];
                if (t.Kind == TileKind.Start) continue;
                if (index > originalEnd && originalEnd >= 0)
                {
                    t.Height += rise;
                    map.Tiles[index] = t;
                    continue;
                }
                if (t.Kind == TileKind.Spiral)
                {
                    t.X = 7;
                    t.Z = 10;
                    sample = t = t.Shaped(20, 20, 7, 8);
                }
                else if (i == 2 && t.Kind == TileKind.RoundIsland)
                {
                    bool round = t.Z == 31 || t.Z == 53;
                    t = round ? t.Shaped(10, 10, -3, 0) : t.Shaped(12, 8, 6, 0);
                    if (t.Z == 20) sample = t;
                }
                else if (t.Kind == TileKind.Curve)
                {
                    t.Z = 9;
                    sample = t = t.Shaped(12, 18, -7, 3);
                }
                else t.Height += rise;
                map.Tiles[index] = t;
            }
            for (int n = 0; n < map.Devices.Count && rise > 0; n++)
            {
                var device = map.Devices[n];
                var lift = System.Numerics.Vector3.UnitY * rise;
                device.Position += lift;
                if (device.Kind == DeviceKind.TeleportPortal) device.Exit += lift;
                map.Devices[n] = device;
            }
            return sample;
        }

        private IEnumerator RideCourses()
        {
            var build = host.GetComponent<BuildController>();
            for (int i = 0; i < OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; ++i)
            {
                int extra = i - OfficialCourses.Count;
                var map = extra < 0 ? OfficialCourses.Create((CourseTheme)(i + 1)) :
                    extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                    KineticCourses.Create(extra - ChallengeCourses.Count);
                var sample = i is >= 1 and <= 3 ? Tune(map, i) : default;
                var lab = build.Lab;
                Assert.IsTrue(lab.Replace(map, false), map.Name);
                if (sample.IsShaped)
                {
                    lab.SetTab(WorkshopControls.Palette.Ground);
                    lab.Choose(6 + (int)sample.Kind - (int)TileKind.RoundIsland);
                    lab.SetShape(sample.Breadth, sample.Length, sample.Bend, sample.Rise);
                    lab.AdjustHeight(sample.Height - lab.Height);
                    Assert.IsTrue(lab.GetShape(out var brush));
                    Assert.AreEqual(sample.ShapeCode, brush.ShapeCode);
                    Assert.AreEqual(sample.SizeCode, brush.SizeCode);
                    build.CenterView(new Vector3(sample.X, sample.Height, sample.Z), 20, -22);
                    yield return null;
                    yield return null;
                    Both($"6{i+3}_Panel");
                    lab.Deselect();
                }
                yield return null;
                yield return null;
                if (i >= 9) host.CaptureInterval = NetworkRace.Step;
                Assert.IsTrue(host.ToggleLabPlay(), map.Name);
                for (int f = 0; f < 5; ++f) yield return null;
                Assert.IsTrue(host.Runner(0), map.Name);
                Assert.AreEqual(RoomState.Racing, host.Room.State);
                Save($"{20+i:D2}_Drive");
                if (i == 7) Photograph("99_Drive");
                if (i is 0 or 2 or 3) StudyFinish(i == 0 ? 84 : i == 2 ? 87 : 90);
                if (i == 2)
                {
                    Photograph("81_Drive");
                    Photograph("83_Drive", 2);
                }
                var (eye, look) = i switch
                {
                    0 => (new Vector3(14, 12, 5), new Vector3(-3, 5, 32)),
                    1 => (new Vector3(9, 35, 10), new Vector3(20, 29, 26)),
                    2 => (new Vector3(26, 17, 3), new Vector3(14, 9, 32)),
                    3 => (new Vector3(16, 9, 21), new Vector3(21, 1, 39)),
                    4 => (new Vector3(-9, 10, 16), new Vector3(4, 0, 42)),
                    5 => (new Vector3(11, 43, 12), new Vector3(-8, 24, 45)),
                    6 => (new Vector3(9, 15, 20), new Vector3(0, 8, 36)),
                    7 => (new Vector3(-14, 105, 15), new Vector3(2, 85, 16)),
                    8 => (new Vector3(-3, 10, 4), new Vector3(1, 1, 31)),
                    9 => (new Vector3(-15, 13, -2), new Vector3(0, -1, 20)),
                    10 => (new Vector3(8, 7, -4), new Vector3(0, 0, 18)),
                    _ => (new Vector3(-8, 6, 5), new Vector3(0, .2f, 16))
                };
                var t = lens.transform;
                var backup = new Pose(t.position, t.rotation);
                float fov = lens.fieldOfView;
                try
                {
                    t.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                    lens.fieldOfView = 59;
                    Save($"{40+i:D2}_Course");
                    if (i == 2) Photograph("82_Course");
                    if (i == 0 || i == 2)
                    {
                        // F6·F7에 연결된 실제 주자의 동작을 해당 시점으로 재생한다.
                        // 메뉴용 모델을 올리지 않고 주행 중인 주자의 앞에서 촬영한다.
                        var actor = trial.Runner.GetComponentInChildren<RunnerVisual>();
                        Assert.IsTrue(actor);
                        // 착지 직후에는 제스처보다 접지 반동이 우선한다. 착지와 뼈대 갱신을
                        // 기다려 눈과 스킨이 같은 포즈를 그리는 프레임에서만 촬영한다.
                        var gesture = i == 0 ? RobotGesture.Wave : RobotGesture.Cheer;
                        var expected = WindupFace.Get(i == 0 ? RobotMood.Wink : RobotMood.Laugh);
                        var eyes = actor.transform.Find("Head/Eyes").GetComponent<MeshFilter>();
                        var arm = actor.transform.Find("RightArm");
                        int ready = 0;
                        for (int frame = 0; frame < 90 && ready < 3; frame++)
                        {
                            actor.Perform(gesture, i == 0 ? .58f : .72f);
                            actor.Animate(.05f);
                            yield return null;
                            ready = eyes.sharedMesh == expected &&
                                Quaternion.Angle(arm.localRotation, Quaternion.identity) > 75 ? ready + 1 : 0;
                        }
                        Assert.AreEqual(3, ready, $"주행 모델 {gesture}의 눈과 팔");
                        // 기다리는 동안 레이스 카메라가 다시 주자를 추적했다.
                        backup = new Pose(t.position, t.rotation);
                        fov = lens.fieldOfView;
                        var feet = trial.Runner.transform;
                        var aim = feet.position + Vector3.up * 1.01f;
                        var offset = feet.forward * 3.37f + feet.right * (i == 0 ? .14f : -.48f) + Vector3.up * .39f;
                        t.SetPositionAndRotation(aim + offset, Quaternion.LookRotation(-offset));
                        lens.fieldOfView = 47;
                        Save(i == 0 ? "14_Wave" : "15_Cheer");
                        Photograph(i == 0 ? "93_Wave" : "94_Cheer");
                        if (i == 0)
                        {
                            yield return RecordAct(actor, aim, offset);
                            yield return RecordSets(actor, aim, offset);
                        }
                    }
                }
                finally
                {
                    t.SetPositionAndRotation(backup.position, backup.rotation);
                    lens.fieldOfView = fov;
                }
                if (i >= 1 && i <= 3) yield return RecordRun(i);
                if (i >= 9) yield return RecordMachines(i - 9);
                if (i == 2 || i == 9) yield return RecordBypass(i == 2);
                if (i == 1) yield return RecordCheer("Clock", LandmarkPower.Pause);
                if (i == 2) yield return RecordCheer("Bell", LandmarkPower.Bubble);
                if (i == 3) yield return RecordCheer("Comet", LandmarkPower.Comet);
                if (i == 10) yield return RecordCheer("Depart", LandmarkPower.Depart);
                if (i is 0 or 3 or 4) yield return RecordHall(i == 0 ? 0 : i - 2);
                yield return PhotographParade(i + 1);
                Assert.IsTrue(host.ToggleLabPlay(), map.Name);
                yield return null;
                yield return null;
            }
        }

        // 움직이는 세 코스를 같은 호스트 틱과 시점에서 비교한다. 세 번째는 실제 추적 카메라도 기록한다.
        // 주행 중인 맵에서 실제 공중 모형을 찾는다. 오브젝트를 옮기지 않고 카메라만 근접시킨다.
        private IEnumerator PhotographParade(int index)
        {
            yield return PhotographModel(index, false);
            yield return PhotographModel(index, true);
            yield return PhotographModel(index, true, true);
        }

        private IEnumerator PhotographModel(int index, bool workshop, bool hall = false)
        {
            string key = hall ? "FestivalHall" : workshop ? "Works" : "Parade";
            string node = hall ? "FestivalHall" : workshop ? "WorkshopStand" : "SkyParade";
            var parade = Array.Find(trial.Course.GetComponentsInChildren<MeshFilter>(), f => f.name == node);
            Assert.IsTrue(parade, $"{key} {index}");
            var model = parade.transform;
            var rotation = model.rotation * (workshop ? Quaternion.Euler(12, 201, 0) : Quaternion.Euler(10, 196, 0));
            var inverse = Quaternion.Inverse(rotation);
            var vertices = parade.sharedMesh.vertices;
            var bounds = new Bounds(inverse * model.TransformPoint(vertices[0]), Vector3.zero);
            foreach (var point in vertices) bounds.Encapsulate(inverse * model.TransformPoint(point));
            var parts = workshop ? model.GetComponentsInChildren<MeshFilter>() : Array.Empty<MeshFilter>();
            if (workshop && !hall)
            {
                var terrace = Array.Find(trial.Course.GetComponentsInChildren<MeshFilter>(),
                    f => f.name == "WorkshopTerrace" && (f.transform.position - model.position).sqrMagnitude < .01f);
                Assert.IsTrue(terrace, $"공방 외곽 {index}");
                Array.Resize(ref parts, parts.Length + 1);
                parts[^1] = terrace;
            }
            var layers = Array.ConvertAll(parts, part => part.gameObject.layer);
            int originalMask = lens.cullingMask;
            if (workshop)
            {
                Assert.AreEqual(hall ? 2 : 3, parts.Length);
                foreach (var part in parts)
                    foreach (var v in part.sharedMesh.vertices)
                        bounds.Encapsulate(inverse * part.transform.TransformPoint(v));
                bounds.Expand(bounds.size * .06f);
            }
            Vector3 aim = rotation * bounds.center;
            float reach = Mathf.Max(bounds.extents.y, bounds.extents.x * 9 / 16) * 3.85f + bounds.extents.z * .6f;
            if (workshop) reach = Mathf.Max(bounds.extents.y, bounds.extents.x * 9 / 16) * 2.96f + bounds.extents.z;
            var eye = aim - rotation * Vector3.forward * reach;
            var saved = new Pose(lens.transform.position, lens.transform.rotation);
            var previous = lens.targetTexture;
            var active = RenderTexture.active;
            float fov = lens.fieldOfView, delta = Time.captureDeltaTime;
            int count = (workshop ? index is 1 or 3 or 7 or 11 : index is 2 or 3 or 10 or 12) ? 24 : 1;
            try
            {
                // 작업장 도감만 본체와 가동부, 절벽을 함께 분리 촬영한다. 정상 주행 화면에서는
                // 앞에 다리나 계단이 있어도 그대로 기록한다. 오브젝트와 조명은 이동하지 않는다.
                if (workshop)
                {
                    const int previewLayer = 29;
                    foreach (var part in parts) part.gameObject.layer = previewLayer;
                    lens.cullingMask = 1 << previewLayer;
                }
                if (hall)
                {
                    // 실제 코스의 가동부와 외벽만 보이는 카탈로그용 정지 사진이다.
                    lens.transform.SetPositionAndRotation(eye, rotation);
                    lens.fieldOfView = 42;
                    Photograph($"{index:D2}_Course");
                    yield break;
                }
                host.CaptureInterval = Time.captureDeltaTime = 1f / 15;
                for (int frame = 0; frame < count; ++frame)
                {
                    if (frame > 0) yield return null;
                    lens.transform.SetPositionAndRotation(eye, rotation);
                    lens.fieldOfView = 42;
                    lens.targetTexture = target;
                    lens.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    File.WriteAllBytes($"{Folder}/{key}{index:D2}_{frame:D3}.png", image.EncodeToPNG());
                    RenderTexture.active = active;
                    lens.targetTexture = previous;
                }
            }
            finally
            {
                for (int i = 0; i < parts.Length; ++i)
                    if (parts[i]) parts[i].gameObject.layer = layers[i];
                lens.cullingMask = originalMask;
                RenderTexture.active = active;
                lens.targetTexture = previous;
                lens.transform.SetPositionAndRotation(saved.position, saved.rotation);
                lens.fieldOfView = fov;
                host.CaptureInterval = 0;
                Time.captureDeltaTime = delta;
            }
        }

        private IEnumerator RecordMachines(int course)
        {
            var motor = trial.Runner;
            var input = motor.GetComponent<LocalPlayerInput>();
            var camera = lens.GetComponent<RaceCamera>();
            var (eye, aim) = course switch
            {
                0 => (new Vector3(-19, 26, -7), new Vector3(8, 0, 23)),
                1 => (new Vector3(25, 24, 1), new Vector3(0, 0, 33)),
                _ => (new Vector3(-21, 20, -5), new Vector3(0, 0, 21))
            };
            float delta = Time.captureDeltaTime;
            try
            {
                input.enabled = false;
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                motor.Respawn(new Vector3(0, .06f, -9), Quaternion.identity);
                camera.Snap();
                for (int n = 0; n < 90; ++n)
                {
                    input.RecordMovement(new PlayerCommand(n < 57 ? Vector3.forward : Vector3.zero, true, n == 21, false));
                    yield return null;
                    if (course == 2 && n % 2 == 1) Save($"Chase_{n/2:D3}");
                    if (n % 3 != 2) continue;
                    var t = lens.transform;
                    var backup = new Pose(t.position, t.rotation);
                    float original = lens.fieldOfView;
                    try
                    {
                        t.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
                        lens.fieldOfView = 53;
                        Save($"Machine{course}_{n/3:D3}");
                    }
                    finally
                    {
                        t.SetPositionAndRotation(backup.position, backup.rotation);
                        lens.fieldOfView = original;
                    }
                }
                Assert.Greater(motor.transform.position.z, 2f, "움직이는 코스 진입 주행");
                yield return RecordUpperRoute(course);
            }
            finally
            {
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
                input.ClearCommands();
                input.enabled = true;
            }
        }

        // 높은 경로의 실제 지지면 중앙에서 한 번만 시작한다. 이후에는 무입력으로 주행한다.
        private IEnumerator RecordUpperRoute(int course)
        {
            int tick = host.DeviceTick;
            var motor = trial.Runner;
            var first = course switch
            {
                0 => new Vector3(-4, 6, 72 + new KineticMotion(KineticKind.Train, 0, tick).Travel),
                1 => new Vector3(28, 6, 24) + Quaternion.Euler(0, new KineticMotion(KineticKind.Rotor, 2, tick).Yaw, 0) * Vector3.back * 12,
                _ => new Vector3(-28, 6, 11 + MovingPlatformLogic.Offset(host.Room.Spec(DeviceKind.MovingPlatform), tick))
            };
            motor.Respawn(first + Vector3.up * .05f, Quaternion.identity);
            Physics.SyncTransforms();
            var t = lens.transform;
            var backup = new Pose(t.position, t.rotation);
            float fov = lens.fieldOfView;
            try
            {
                var (eye, aim) = course switch
                {
                    0 => (new Vector3(-41,32,26), new Vector3(2,4,63)),
                    1 => (new Vector3(1,33,-15), new Vector3(41,4,24)),
                    _ => (new Vector3(-59,31,-3), new Vector3(-18,3,30))
                };
                var arm = course switch
                {
                    0 => new Vector3(-9, 6, -7),
                    1 => new Vector3(-6, 9, -12),
                    _ => new Vector3(-6, 5, -8)
                };
                float distance = 0;
                for (int n = 0; n < 96; ++n)
                {
                    yield return null;
                    if (n % 2 == 0) continue;
                    var feet = motor.transform.position;
                    distance = Mathf.Max(distance, Vector3.Distance(feet, first));
                    if (n == 7)
                    {
                        t.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
                        lens.fieldOfView = 59;
                        Save($"6{course+7}_Transit");
                    }
                    Vector3 focus = feet + Vector3.up * .8f;
                    t.SetPositionAndRotation(focus + arm, Quaternion.LookRotation(-arm));
                    lens.fieldOfView = 54;
                    Save($"Ride{course}_{n/2:D3}");
                    if (n > 5) Assert.That(feet.y, Is.EqualTo(6f).Within(.20f), $"고가 경로 {course} 탑승");
                }
                Assert.Greater(distance, 1f, $"상층 {course} 운반 거리");
            }
            finally
            {
                t.SetPositionAndRotation(backup.position, backup.rotation);
                lens.fieldOfView = fov;
            }
        }

        // 입구 높이 비율 하나로 모든 구도를 결정하면 움직이는 간판과 탑 끝이 잘린다.
        // 투영된 모든 정점이 16:9 안쪽에 들어오는 가장 가까운 카메라 위치를 구한다.
        private void FramePassage(Transform hall, PassageSite site)
        {
            lens.fieldOfView = 52;
            float pitch = site.Power == LandmarkPower.Magnet ? 29 : site.Power == LandmarkPower.Pause ? 7 : 14;
            float yaw = site.Power is LandmarkPower.Rush or LandmarkPower.Wings ? -13 : -24;
            var rotation = hall.rotation * Quaternion.Euler(pitch, yaw, 0);
            var inverse = Quaternion.Inverse(rotation);
            float tanY = Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * .5f) * .90f;
            float tanX = tanY * (16f / 9);
            var lo = Vector2.one * float.PositiveInfinity;
            var hi = Vector2.one * float.NegativeInfinity;
            foreach (var part in hall.GetComponentsInChildren<MeshFilter>())
            {
                foreach (var vertex in part.sharedMesh.vertices)
                {
                    var p = inverse * (part.transform.TransformPoint(vertex) - hall.position);
                    lo = Vector2.Min(lo, new Vector2(p.x + tanX * p.z, p.y + tanY * p.z));
                    hi = Vector2.Max(hi, new Vector2(p.x - tanX * p.z, p.y - tanY * p.z));
                }
            }
            Vector2 centre = (lo + hi) * .5f;
            float z = Mathf.Min((lo.x - hi.x) / (2 * tanX), (lo.y - hi.y) / (2 * tanY));
            var eye = hall.position + rotation * new Vector3(centre.x, centre.y, z);
            lens.transform.SetPositionAndRotation(eye, rotation);
        }

        // 편집 치수를 바꾼 비교 장면과 분리해 출고 코스 그대로 F5 주행한다.
        // 입구에 한 번 배치한 다음부터는 60 Hz의 실제 주행 입력으로만 움직인다.
        private IEnumerator RecordPassages()
        {
            var build = host.GetComponent<BuildController>();
            var motor = trial.Runner;
            var input = motor.GetComponent<LocalPlayerInput>();
            var camera = lens.GetComponent<RaceCamera>();
            var root = trial.Course.transform;
            float dt = Time.captureDeltaTime;
            for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; ++i)
            {
                int extra = i - OfficialCourses.Count - 1;
                var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                    extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                    KineticCourses.Create(extra - ChallengeCourses.Count);
                Assert.True(build.Lab.Replace(map, false), $"통로 {i}");
                yield return null;
                yield return null;
                Assert.True(host.ToggleLabPlay());
                for (int f = 0; f < 4; ++f) yield return null;
                Assert.True(PassageSite.TryFind(host.Room.Layout, out var site), $"원본 코스 {i}");
                var hall = root.Find("ThroughHall");
                Assert.IsTrue(hall && hall.gameObject.activeInHierarchy, $"건물 {i}");
                float field = lens.fieldOfView;
                try
                {
                    host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                    input.enabled = camera.enabled = false;
                    motor.Respawn(root.TransformPoint(site.Entrance + Vector3.up * .08f), root.rotation);
                    yield return null;
                    // 출입구 정면과 지붕을 먼저 기록하고 같은 주자의 등 뒤에서 문 안으로 따라간다.
                    FramePassage(hall, site);
                    yield return null;
                    FramePassage(hall, site);
                    Photograph($"{52+i:D2}_Drive");
                    lens.fieldOfView = 72;
                    var key = i < 7 ? $"Works{i+13:D2}" : $"Parade{i+6:D2}";
                    for (int n = 0; n < 120; n++)
                    {
                        Vector3 feet = root.InverseTransformPoint(motor.transform.position);
                        float along = (feet.z - site.Entrance.z) / site.Length;
                        var follow = site.Point(along + 1.35f / site.Length);
                        var direction = new Vector3(follow.x - feet.x, 0, 1.35f).normalized;
                        // 짧은 부두와 수직 코스는 출구 직후가 절벽이므로 문을 넘자마자 감속한다.
                        bool brake = feet.z >= site.Exit.z - .21f;
                        input.RecordMovement(new PlayerCommand(brake ? Vector3.zero : root.rotation * direction,
                            site.Length > 10, false, false));
                        yield return null;
                        if ((n & 1) == 0) continue;
                        var focus = motor.transform.position + root.up * 1.22f;
                        // 입구에서는 상부와 양옆을 담고 주행이 진행되면 다시 발판 쪽으로 기울인다.
                        float t = Mathf.SmoothStep(0, 1, n / 110f);
                        var offset = Vector3.Lerp(new Vector3(1.28f, .74f, -5.6f), new Vector3(-.4f, 1.04f, -4.55f), t);
                        var eye = focus + root.rotation * offset;
                        var aim = focus + root.forward * 2.6f + root.up * (1.75f * (1 - t));
                        lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
                        Photo($"{key}_{n/2:D3}");
                        if (n == 13) Photograph($"{32+i:D2}_Drive");
                    }
                }
                finally
                {
                    input.RecordMovement(default);
                    Time.captureDeltaTime = dt;
                    host.CaptureInterval = 0;
                    lens.fieldOfView = field;
                    input.enabled = camera.enabled = true;
                }
                Assert.True(host.ToggleLabPlay());
                yield return null;
                yield return null;
            }
        }

        // 시작 위치만 맞춘 뒤 호스트의 실제 이동 입력과 충돌 판정으로 주행한다.
        private IEnumerator RecordRun(int i)
        {
            var motor = trial.Runner;
            var input = motor.GetComponent<LocalPlayerInput>();
            var camera = lens.GetComponent<RaceCamera>();
            var previousPose = new Pose(lens.transform.position, lens.transform.rotation);
            float fov = lens.fieldOfView, delta = Time.captureDeltaTime;
            try
            {
                input.enabled = camera.enabled = false;
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                motor.Respawn(i == 2 ? new Vector3(14, 8.06f, 10) : new Vector3(0, .06f, -2), Quaternion.identity);
                var (eye, look) = i switch
                {
                    1 => (new Vector3(-10, 15, -6), new Vector3(4, 2, 9)),
                    2 => (new Vector3(26, 21, 8), new Vector3(13, 8, 28)),
                    _ => (new Vector3(10, 13, -6), new Vector3(0, 0, 9))
                };
                lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                lens.fieldOfView = 57;
                Save($"6{i}_Route");
                var drive = i == 2 ? null : new TrackDriver(host.Room.Layout.Tiles.Find(t => t.IsShaped));
                int end = i == 1 ? 264 : i == 2 ? 100 : 180;
                for (int n = 0; n < end; ++n)
                {
                    var p = motor.transform.position;
                    var move = i != 2 && p.z > 22 ? Vector3.zero : Vector3.forward;
                    input.RecordMovement(drive != null && !drive.Finished
                        ? drive.Next(p) : new PlayerCommand(move, true, false, false));
                    yield return null;
                    if (n % 2 == 0) continue;
                    var focus = motor.transform.position + Vector3.up * .9f;
                    eye = focus + new Vector3(5, 6, -9);
                    if (i == 1)
                    {
                        // 시계탑의 위쪽 도로가 하단 주자를 가리지 않도록 바깥에서 따라간다.
                        float angle = Mathf.Clamp01((focus.y - .9f) / 8) * 360;
                        var arm = Quaternion.Euler(0, angle, 0) * new Vector3(-10, 5, -4);
                        eye = focus + arm;
                    }
                    lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus + Vector3.forward * 2 - eye));
                    Draw();
                    var old = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                        File.WriteAllBytes($"{Folder}/Run{i}_{n/2:D3}.png", image.EncodeToPNG());
                    }
                    finally { RenderTexture.active = old; }
                    // 기존 720p 영상의 한 프레임과 같은 자세에서 1080p 외피도 검수한다.
                    if (n / 2 == (i == 1 ? 59 : i == 2 ? 20 : 62)) Photograph($"{94+i}_Course");
                    if (i == 2 && n / 2 == 20)
                    {
                        // 열기구 사이를 지나는 발 디딤을 같은 틱의 반대편에서도 확인한다.
                        var side = focus + new Vector3(-5, 4, -6);
                        lens.transform.SetPositionAndRotation(side, Quaternion.LookRotation(focus + Vector3.forward - side));
                        Photograph("13_Course");
                    }
                    if (i == 1 && n < 120)
                    {
                        var arm = motor.transform.rotation * new Vector3(3.4f, .95f, 1.15f);
                        CloseShot($"Boot_{n/2:D3}", arm, .87f);
                    }
                }
                Assert.Greater(motor.transform.position.z, i == 2 ? 14 : 16, $"코스 {i} 주행");
                if (i != 2)
                {
                    Assert.IsTrue(drive.Finished);
                    Assert.Greater(motor.transform.position.y, i == 1 ? 7.8f : 2.8f);
                }
            }
            finally
            {
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
                input.ClearCommands();
                input.enabled = camera.enabled = true;
                lens.transform.SetPositionAndRotation(previousPose.position, previousPose.rotation);
                lens.fieldOfView = fov;
            }
        }

        // 같은 주행 모델과 카메라에서 손짓, 환호, 고개 숙이기와 승리를 비교한다.
        // 건물 중심에서 10m 앞에 있는 입구 쪽 바닥에서 출발한다. 한밤의 작업장은 출구 계단을 점프로 넘는다.
        private IEnumerator RecordHall(int index)
        {
            var motor = trial.Runner;
            var input = motor.GetComponent<LocalPlayerInput>();
            var camera = lens.GetComponent<RaceCamera>();
            var saved = new Pose(lens.transform.position, lens.transform.rotation);
            float fov = lens.fieldOfView, delta = Time.captureDeltaTime;
            // Tune에서 후속 구간이 함께 올라간다. 원본 코스의 Y를 쓰면 지하에서 출발한다.
            var (x, z) = index switch { 0 => (-62, 106), 1 => (26, 126), _ => (29, 153) };
            var tiles = host.Room.Layout.Tiles;
            var seams = new CourseSeams();
            seams.Index(host.Room.Layout);
            var roof = tiles.Find(t => t.X == x && t.Z == z && (seams.Mould(t) & CourseSeams.Gallery) != 0);
            Assert.AreEqual(TileKind.Deck, roof.Kind, $"실내 {index} 지붕");
            var floor = tiles.Find(t => t.X == x && t.Z == z && t.Kind == TileKind.Deck && t.Height < roof.Height);
            Assert.AreEqual(6, roof.Height - floor.Height, $"실내 {index} 층고");
            var center = new Vector3(x, floor.Height, z);
            try
            {
                input.enabled = camera.enabled = false;
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                motor.Respawn(center + new Vector3(0, .06f, -10), Quaternion.identity);
                int falls = host.Room.Players[0].Falls;
                bool jumped = false;
                for (int n = 0; n < 72; n++)
                {
                    bool jump = index == 1 && !jumped && motor.transform.position.z > center.z + 3.25f;
                    jumped |= jump;
                    input.RecordMovement(new PlayerCommand(Vector3.forward, true, jump, false));
                    yield return null;
                    if (n % 2 == 0) continue;
                    Vector3 feet = motor.transform.position;
                    Vector3 focus = feet + new Vector3(0, 1.18f, 1.6f);
                    Vector3 eye = feet + new Vector3(.72f, 2.3f, -3.8f);
                    if (n < 13)
                    {
                        eye = center + new Vector3(index == 0 ? -13 : 13, 10, -20);
                        focus = center + Vector3.up * 2;
                    }
                    lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                    lens.fieldOfView = n < 13 ? 51 : 66;
                    Photo($"Hall{index}_{n / 2:D3}");
                }
                Assert.Greater(motor.transform.position.z, center.z + 6, $"실내 {index} 통과, 위치 {motor.transform.position}, 시작 기준 {center}");
                Assert.AreEqual(falls, host.Room.Players[0].Falls);
            }
            finally
            {
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
                input.ClearCommands();
                input.enabled = camera.enabled = true;
                lens.transform.SetPositionAndRotation(saved.position, saved.rotation);
                lens.fieldOfView = fov;
            }
        }

        // 갈림길 진입 위치만 지정한다. 곡면 진행은 실제 모터와 입력으로 확인한다.
        private IEnumerator RecordBypass(bool sea)
        {
            var motor = trial.Runner;
            var input = motor.GetComponent<LocalPlayerInput>();
            var camera = lens.GetComponent<RaceCamera>();
            var saved = new Pose(lens.transform.position, lens.transform.rotation);
            float fov = lens.fieldOfView, delta = Time.captureDeltaTime;
            try
            {
                input.enabled = camera.enabled = false;
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                var bend = host.Room.Layout.Tiles.Find(t => t.Kind == TileKind.Curve && t.X == (sea ? -23 : -22));
                Assert.AreEqual(TileKind.Curve, bend.Kind);
                var drive = new TrackDriver(bend);
                motor.Respawn(new Vector3(bend.X, bend.Height + .06f, bend.Z - bend.Length * .5f - 1.1f), Quaternion.identity);
                string key = sea ? "Reef" : "Dial";
                int falls = host.Room.Players[0].Falls;
                float farthest = 0;
                for (int n = 0; n < 120; n++)
                {
                    Vector3 feet = motor.transform.position;
                    input.RecordMovement(drive.Next(feet));
                    yield return null;
                    if (n % 2 == 0) continue;
                    feet = motor.transform.position;
                    farthest = Mathf.Max(farthest, feet.z - (bend.Z - bend.Length * .5f));
                    var focus = feet + Vector3.up * .88f + Vector3.forward * 1.6f;
                    var eye = focus + new Vector3(-4.9f + 2.8f * n / 120, 4.4f, -7.6f);
                    lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                    lens.fieldOfView = 57;
                    Photo($"{key}_{n / 2:D3}");
                }
                Assert.IsTrue(drive.Finished, key);
                Assert.Greater(farthest, bend.Length - 1.1f);
                Assert.AreEqual(falls, host.Room.Players[0].Falls, key);
            }
            finally
            {
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
                input.ClearCommands();
                input.enabled = camera.enabled = true;
                lens.transform.SetPositionAndRotation(saved.position, saved.rotation);
                lens.fieldOfView = fov;
            }
        }

        // 주자가 응원 발판에 닿기 전부터 달린다. 발동 시각은 실제 실험실 판정만 읽는다.
        private IEnumerator RecordCheer(string key, LandmarkPower power)
        {
            Assert.AreEqual(power, host.Room.Power);
            var motor = trial.Runner;
            var input = motor.GetComponent<LocalPlayerInput>();
            var camera = lens.GetComponent<RaceCamera>();
            var saved = new Pose(lens.transform.position, lens.transform.rotation);
            float fov = lens.fieldOfView, delta = Time.captureDeltaTime;
            var pad = CheerPad.Center(trial.Course.Spawn);
            try
            {
                input.enabled = camera.enabled = false;
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                motor.Respawn(pad + new Vector3(0, .07f, -5.7f), Quaternion.identity);
                bool sawJump = false, sawDouble = false, sawDive = false;
                for (int n = 0; n < 96; n++)
                {
                    input.RecordMovement(new PlayerCommand(n < 31 ? Vector3.forward : Vector3.zero, false,
                        n == 34 || n == 48 && power == LandmarkPower.Bubble, n == 45 && power == LandmarkPower.Comet));
                    yield return null;
                    sawDouble |= n >= 48 && motor.CapturePose().AirJumpUsed && motor.Velocity.y > 1;
                    sawDive |= motor.IsDiving;
                    if (n % 2 == 0) continue;
                    var focus = Vector3.Lerp(motor.transform.position, pad + Vector3.right * 1.5f, n <= 44 ? .43f : Mathf.Lerp(.43f, .22f, (n - 44) / 18f))
                        + Vector3.up * 1.18f;
                    var eye = focus + Quaternion.Euler(0, -157 + n * .98f, 0) * new Vector3(0, 2.4f, 6.5f);
                    lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                    lens.fieldOfView = 48;
                    string name = $"{key}_{n / 2:D3}";
                    if (!sawJump && motor.transform.position.y > pad.y + 1 && host.Room.CheerTick > 0 && host.Cheering)
                    {
                        Both(name);
                        sawJump = true;
                    }
                    else Photo(name);
                }
                Assert.IsTrue(sawJump, key + " 응원 발판을 밟은 뒤 직접 점프");
                if (power == LandmarkPower.Bubble) Assert.IsTrue(sawDouble, "착지 전 두 번째 도약");
                if (power == LandmarkPower.Comet) Assert.IsTrue(sawDive, "혜성 다이빙");
            }
            finally
            {
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
                input.ClearCommands();
                input.enabled = camera.enabled = true;
                lens.transform.SetPositionAndRotation(saved.position, saved.rotation);
                lens.fieldOfView = fov;
            }
        }

        private IEnumerator RecordSets(RunnerVisual actor, Vector3 aim, Vector3 offset)
        {
            float delta = Time.captureDeltaTime;
            byte old = actor.Outfit;
            try
            {
                host.CaptureInterval = Time.captureDeltaTime = 1f / 15;
                for (int i = 0; i < RoomOutfit.SetCount; ++i)
                {
                    actor.SetOutfit(RoomOutfit.Collection(i, i));
                    actor.Perform(RobotGesture.Idle);
                    yield return null;
                    actor.Perform(i == 1 ? RobotGesture.Defeat : RobotGesture.Victory);
                    for (int frame = 0; frame < 48; ++frame)
                    {
                        yield return null;
                        var arm = Quaternion.Euler(0, Mathf.Sin(frame / 47f * Mathf.PI * 2) * 18, 0) * offset * 1.16f;
                        lens.transform.SetPositionAndRotation(aim + arm + Vector3.up * .31f, Quaternion.LookRotation(-arm));
                        lens.fieldOfView = 48;
                        Photo($"Set{i}_{frame:D3}");
                    }
                }
            }
            finally
            {
                actor.SetOutfit(old);
                actor.Perform(RobotGesture.Idle);
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
            }
        }

        private IEnumerator RecordAct(RunnerVisual actor, Vector3 aim, Vector3 offset)
        {
            float delta = Time.captureDeltaTime;
            try
            {
                host.CaptureInterval = Time.captureDeltaTime = 1f / 15;
                var poses = new[] { RobotGesture.Wave, RobotGesture.Cheer, RobotGesture.Bow, RobotGesture.Victory };
                int frame = 0;
                foreach (var action in poses)
                {
                    actor.Perform(action);
                    int length = action == RobotGesture.Victory ? 54 : 24;
                    for (int i = 0; i < length; ++i)
                    {
                        yield return null;
                        lens.transform.SetPositionAndRotation(aim + offset, Quaternion.LookRotation(-offset));
                        lens.fieldOfView = 49;
                        Photo($"Act_{frame++:D3}");
                    }
                }
            }
            finally
            {
                actor.Perform(RobotGesture.Idle);
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
            }
        }

        // 같은 물리 틱에서 렌즈만 바꿔 찍는다. 게임 입력과 캡슐의 위치는 바꾸지 않는다.
        private void CloseShot(string name, Vector3 arm, float focusHeight)
        {
            var lensTransform = lens.transform;
            var old = new Pose(lensTransform.position, lensTransform.rotation);
            float fov = lens.fieldOfView;
            try
            {
                var aim = trial.Runner.transform.position + Vector3.up * focusHeight;
                lensTransform.SetPositionAndRotation(aim + arm, Quaternion.LookRotation(-arm));
                lens.fieldOfView = 43;
                Photo(name);
            }
            finally
            {
                lens.fieldOfView = fov;
                lensTransform.SetPositionAndRotation(old.position, old.rotation);
            }
        }

        private void Photo(string name)
        {
            Draw();
            var old = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                File.WriteAllBytes($"{Folder}/{name}.png", image.EncodeToPNG());
            }
            finally { RenderTexture.active = old; }
        }

        private IEnumerator FilmRace(bool start)
        {
            var input = trial.Runner.GetComponent<LocalPlayerInput>();
            bool enabled = input.enabled;
            float delta = Time.captureDeltaTime;
            try
            {
                host.CaptureInterval = Time.captureDeltaTime = 1f / 15;
                if (!start)
                {
                    // 앞 구간만 단축한다. 결승 광장 진입 후에는 입력과 실제 호스트 판정을 쓴다.
                    input.enabled = false;
                    trial.Runner.Respawn(new Vector3(0, .06f, 104.8f), Quaternion.identity);
                    lens.GetComponent<RaceCamera>().Snap();
                }
                bool crossedAgain = false;
                for (int i = 0; i < (start ? 45 : 54); i++)
                {
                    if (!start) input.RecordMovement(new PlayerCommand(Vector3.forward, true, false, false));
                    foreach (var guest in guests) guest.Poll(host.CaptureInterval);
                    yield return null;
                    if (!start && host.Replay && (host.ReplayFeet - trial.Runner.transform.position).sqrMagnitude > 1)
                        crossedAgain = true;
                    var shots = lens.GetComponent<RaceCamera>().Shots;
                    bool applied = shots.RestoreForCapture();
                    try
                    {
                        string label = (start ? "Start_" : "Finish_") + i.ToString("D3");
                        if (i == 6 || i == 26)
                        {
                            Save(label);
                            UiLanguage.English = true;
                            try { Save(start ? (i == 6 ? "70_Grid" : "71_Grid") : (i == 6 ? "72_Line" : "73_Line"), false); }
                            finally { UiLanguage.English = false; }
                        }
                        else Photo(label);
                    }
                    finally { if (applied) shots.Restore(); }
                }
                if (!start)
                {
                    Assert.AreEqual(1, host.Room.Players[0].FinishPlace);
                    Assert.IsTrue(crossedAgain, "호스트 완주 후 실제 결승선 접근 경로가 다시 보여야 합니다.");
                }
            }
            finally
            {
                input.ClearCommands();
                input.enabled = enabled;
                Time.captureDeltaTime = delta;
                host.CaptureInterval = 0;
            }
        }

        // 한 씬에 연결한 호스트와 15개 TCP 세션. 카메라 제출부터 픽셀 회수까지를 재며
        // PNG 저장과 HUD 그리기를 제외한다. 실기 FPS와 혼동하지 않도록 렌더러 종류를 남긴다.
        private IEnumerator ProfileGrid()
        {
            Assert.AreEqual(16, host.Room.Count);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var old = lens.targetTexture;
            var samples = new[] { new double[20], new double[20] };
            var hd = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var buffers = new[] { target, hd };
            float delta = Time.captureDeltaTime;
            var name = SystemInfo.graphicsDeviceName.ToLowerInvariant();
            bool software = name.Contains("llvmpipe") || name.Contains("swiftshader") || name.Contains("software");
            using var budget = new VisualBudget();
            try
            {
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                foreach (bool eco in new[] { false, true })
                {
                    budget.Apply(eco);
                    Assert.AreEqual(eco, VisualBudget.Economy);
                    for (int k = -5; k < samples[0].Length; ++k)
                    {
                        foreach (var guest in guests) guest.Poll(host.CaptureInterval);
                        yield return null;
                        // 두 해상도가 같은 16인 틱을 그린다. 측정 때문에 레이스를 더 진행하지 않는다.
                        // 첫 렌더의 고정 비용이 한 해상도에만 포함되지 않게 프레임마다 순서를 바꾼다.
                        for (int pass = 0; pass < buffers.Length; ++pass)
                        {
                            int i = (k + 5 + pass) % buffers.Length;
                            var active = RenderTexture.active;
                            var buffer = buffers[i];
                            lens.targetTexture = buffer;
                            long start = System.Diagnostics.Stopwatch.GetTimestamp();
                            try
                            {
                                lens.Render();
                                RenderTexture.active = buffer;
                                pixel.ReadPixels(new Rect(buffer.width / 2, buffer.height / 2, 1, 1), 0, 0, false);
                            }
                            finally
                            {
                                RenderTexture.active = active;
                                lens.targetTexture = old;
                            }
                            if (k >= 0) samples[i][k] = (System.Diagnostics.Stopwatch.GetTimestamp() - start) *
                                1000.0 / System.Diagnostics.Stopwatch.Frequency;
                        }
                    }
                    Assert.AreEqual(16, host.Room.Count);
                    string mode = eco ? "Eco" : "Full";
                    string device = software ? "SW" : "GPU";
                    var memory = GraphicsFootprint.Capture();
                    for (int i = 0; i < buffers.Length; ++i)
                    {
                        var times = samples[i];
                        Array.Sort(times);
                        Debug.Log(FormattableString.Invariant($"WPTT Grid | {device} 16 {mode} | {buffers[i].height}p 20 P50 {times[9]:F2}ms P95 {times[18]:F2}ms | driver {memory.Driver} MiB textures {memory.Textures} MiB"));
                    }
                }
            }
            finally
            {
                host.CaptureInterval = 0;
                Time.captureDeltaTime = delta;
                RenderTexture.ReleaseTemporary(hd);
                UnityEngine.Object.Destroy(pixel);
            }
        }

        // 정지 상태의 측정이 끝난 뒤 같은 방에서 각 게스트가 실제 TCP 입력으로 달리고 점프한다.
        private IEnumerator RecordPack()
        {
            var runners = host.Room.Players;
            var start = Array.ConvertAll(runners, p => p.Pose.Position.Z);
            var jumped = new bool[runners.Length];
            var launched = new bool[runners.Length];
            var prev = new Pose(lens.transform.position, lens.transform.rotation);
            float delta = Time.captureDeltaTime, fov = lens.fieldOfView;
            try
            {
                host.CaptureInterval = Time.captureDeltaTime = NetworkRace.Step;
                for (int tick = 1; tick <= 72; tick++)
                {
                    foreach (var guest in guests)
                    {
                        guest.Poll(host.CaptureInterval);
                        int slot = guest.LocalSlot;
                        // 뒷줄 주자도 같은 위치에서 뛰도록 실제 도달 거리를 본다. 오른쪽 줄이
                        // 날개를 켜면 무입력에도 관성으로 넘어가므로 틈 직전부터 걷고 중앙을 조준한다.
                        float z = runners[slot].Pose.Position.Z;
                        var buttons = z < 6.5f ? MoveButtons.Sprint : MoveButtons.None;
                        if (!launched[slot] && z >= 3.8f + .12f * (slot % 4))
                        {
                            buttons |= MoveButtons.Jump;
                            launched[slot] = true;
                        }
                        float axis = Mathf.Clamp01((11.5f - z) * .6f);
                        guest.Submit(new MoveInput(tick, 0, axis, buttons));
                    }
                    yield return null;
                    foreach (var guest in guests)
                    {
                        int slot = guest.LocalSlot;
                        jumped[slot] |= runners[slot].Pose.Position.Y > .8f;
                    }
                    if (tick >= 12 && tick < 60 && tick % 2 == 0)
                    {
                        var focus = new Vector3(0, 1.1f, Mathf.Clamp(.286f * tick - 3.1f, 0, 11.6f));
                        var arm = new Vector3(6.5f, 7.5f, -7.5f);
                        lens.transform.SetPositionAndRotation(focus + arm, Quaternion.LookRotation(-arm));
                        lens.fieldOfView = 52;
                        Photo($"Pack_{(tick-12)/2:D3}");
                        if (tick == 36) Photograph("98_Course");
                    }
                }
                Assert.AreEqual(16, host.Room.Count);
                foreach (var guest in guests)
                {
                    int i = guest.LocalSlot;
                    var member = runners[i];
                    string detail = $"출발 {i} 위치 {member.Pose.Position} 확인 {member.Acknowledged} 복귀 {member.Respawns}";
                    Assert.Greater(member.Acknowledged, 60, detail);
                    Assert.Greater(member.Pose.Position.Z - start[i], 1f, detail);
                    Assert.IsTrue(jumped[i] && member.Pose.Grounded, detail);
                    Assert.Zero(member.Respawns, detail);
                    Assert.That(member.Pose.Position.Z, Is.InRange(8.5f, 15f), detail);
                }
            }
            finally
            {
                lens.transform.SetPositionAndRotation(prev.position, prev.rotation);
                lens.fieldOfView = fov;
                host.CaptureInterval = 0;
                Time.captureDeltaTime = delta;
            }
        }

        private IEnumerator PlayRound(bool full)
        {
            // 실제 방에 로컬 TCP 참가자를 연결한다. 개인 계정이나 초대 코드는 읽지 않는다.
            host.Host(full ? "WWWWVVVVVVVV" : "태엽", 0, 0);
            var room = host.Room;
            var options = MatchOptions.Default;
            options.Rounds = 1;
            Assert.IsTrue(room.SetOptions(options));
            string[] names = { "단추", "소다", "호두", "다람쥐", "나사", "붕어빵", "아이스크림", "구름위태엽공장의자동인형",
                "WWWWWWWWWWWW", "카스텔라", "푸딩", "도넛", "시계공", "솜사탕", "머랭" };
            int count = full ? RoomSession.Capacity : 4;
            for (int i = 1; i < count; i++)
            {
                var guest = new RoomSession();
                guests.Add(guest);
                guest.SelectOutfit((byte)(i * 13));
                guest.Join(names[i - 1], i, room.Port);
                yield return Until(() => guest.State == RoomState.Lobby);
                guest.ToggleReady();
            }
            yield return Until(() => room.CanStart && room.Count == count);
            yield return Until(() => true);
            Draw();
            yield return Until(() => true);
            if (full) Both("08_LobbyFull");
            else Both("02_Lobby");
            host.StartMatch();
            yield return Until(() => guests.TrueForAll(g => g.State == RoomState.Building));
            if (!full)
            {
                var build = host.GetComponent<BuildController>();
                yield return Until(() => true);
                Both("03_Shop");
                // 마지막 구매 칸과 다음 페이지도 카드 번호와 금액을 실제로 그려 검사한다.
                for (int i = 1; i < build.Shelf.PageCount; i++)
                {
                    build.TurnPage(1);
                    yield return Until(() => true);
                    Save($"1{i}_Shop");
                    UiLanguage.English = true;
                    Save($"1{i}_ShopEn", false);
                    UiLanguage.English = false;
                }
            }
            foreach (var guest in guests) guest.SkipBuild();
            room.SkipBuild();
            yield return Until(() => guests.TrueForAll(g => g.State is RoomState.Countdown or RoomState.Racing));
            if (full)
            {
                Assert.AreEqual(RoomState.Countdown, room.State);
                Both("76_Entry");
                Advance(RoomSession.CountdownDuration);
            }
            else yield return FilmRace(true);
            yield return Until(() => guests.TrueForAll(g => g.State == RoomState.Racing));
            for (int i = 0; i < 12; ++i) yield return Until(() => true);
            if (!full)
            {
                Both("05_Race");
                yield return PhotographParade(0);
            }
            else
            {
                Save("13_RaceFull", false);
                var hud = host.GetComponent<MultiplayerHud>();
                hud.CaptureBoard = true;
                try { Both("80_Board"); }
                finally { hud.CaptureBoard = false; }
                yield return ProfileGrid();
                yield return RecordPack();
                // 단체 점프 검사가 끝난 뒤 정지 화면은 4열로 나눠 찍는다. 같은 위치에 모인
                // 자동 주자들의 모델이 겹치지 않게 하며, 주행 검사와 실제 게임 규칙은 건드리지 않는다.
                for (int slot = 1; slot < count; ++slot)
                {
                    float x = (slot % 2 == 0 ? -1 : 1) * (slot % 4 < 2 ? 1 : 3);
                    Vector3 offset = new Vector3(x, .03f, -1.55f * (slot / 4));
                    host.Runner(slot).GetComponentInParent<PlayerMotor>().Respawn(
                        trial.Course.Spawn.TransformPoint(offset), trial.Course.Spawn.rotation);
                }
                // 16개 TCP 세션의 실제 방 시계를 함께 진행한다. 초과 시간으로 끊기지 않게 매번 통신을 처리한다.
                while (room.Remaining > options.RaceSeconds * .5)
                {
                    Advance(Math.Min(2, room.Remaining - options.RaceSeconds * .5));
                    yield return Until(() => true);
                }
                Assert.AreEqual(RoomSession.Capacity, room.Count);
                Assert.AreEqual(RoomState.Racing, room.State);
                Both("77_Half");
            }
            // 결승 판정과 점수는 호스트가 처리한다. 장면을 만들기 위해 출발과 결승 직전의 이동만 단축한다.
            if (!full) yield return FilmRace(false);
            for (int i = full ? 0 : 1; i < count; ++i)
            {
                host.Runner(i).GetComponentInParent<PlayerMotor>().Respawn(trial.Course.Goal.transform.position + Vector3.up * .1f, Quaternion.identity);
                yield return Until(() => room.Players[i].Done);
                if (full && i == 3)
                {
                    Assert.AreEqual((12, 4), MultiplayerHud.Population(room.Players));
                    Both("78_Finish");
                }
            }
            yield return Until(() => room.State is RoomState.RoundResult or RoomState.FinalResult);
            // 마지막 라운드는 실제 정산 시계를 끝까지 돌려 시상식과 결과창을 따로 기록한다.
            Assert.AreEqual(RoomState.RoundResult, room.State);
            yield return RecordAwards(room, full);
            yield return Until(() => room.State == RoomState.FinalResult);
            Draw();
            // 시상대에 입장한 첫 프레임은 준비 자세다. 우승자의 도약과 양옆의 환호를 기다린다.
            float cue = Time.unscaledTime + .53f;
            do
            {
                yield return Until(() => true);
                Draw();
            } while (Time.unscaledTime < cue);
            yield return Until(() => true);
            if (full) Both("09_ResultFull");
            else Both("06_Result");
        }

        private IEnumerator RecordAwards(RoomSession room, bool full)
        {
            float previous = Time.captureDeltaTime;
            try
            {
                host.CaptureInterval = Time.captureDeltaTime = 1f / 15;
                bool opening = false, awarded = false;
                int frame = 0;
                double limit = Time.realtimeSinceStartupAsDouble + 150;
                while (room.State == RoomState.RoundResult)
                {
                    Assert.Less(Time.realtimeSinceStartupAsDouble, limit, "시상식 종료");
                    foreach (var guest in guests) guest.Poll(host.CaptureInterval);
                    yield return null;
                    if (room.State != RoomState.RoundResult) break;
                    float age = AwardShow.Age(room.Remaining);
                    if (!full && !opening && age >= 1.96f)
                    {
                        Both("16_Lift");
                        opening = true;
                    }
                    if (!awarded && age >= 3.25f)
                    {
                        Both(full ? "18_AwardsFull" : "17_Awards");
                        awarded = true;
                    }
                    if (full) continue;
                    Assert.Less(frame, 110, "시상식 촬영 시간");
                    Draw();
                    var old = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                        int ms = Mathf.RoundToInt(age * 1000);
                        File.WriteAllBytes($"{Folder}/Frame{frame:D3}_{ms:D4}.png", image.EncodeToPNG());
                        frame++;
                    }
                    finally { RenderTexture.active = old; }
                }
                Assert.IsTrue(awarded && (full || opening), "시상식 촬영");
                if (!full) Assert.That(frame, Is.InRange(96, 105), "시상식 연속 사진");
            }
            finally
            {
                host.CaptureInterval = 0;
                Time.captureDeltaTime = previous;
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            UiLabel.Measure = null;
            foreach (var g in guests) g.Dispose();
            guests.Clear();
            if (trial) trial.GetComponent<PauseMenu>().Close();
            if (host && host.enabled) host.BackToSolo();
            UiLanguage.English = oldLanguage;
            if (target) { target.Release(); UnityEngine.Object.Destroy(target); }
            if (image) UnityEngine.Object.Destroy(image);
            SceneManager.sceneLoaded -= Activate;
            if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            File.AppendAllLines(Folder + "/audit.txt", warnings);
        }
    }
}
#endif
