#if UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.Tests
{
    // 요청한 실행에서만 PlayMode 테스트 어셈블리에 복사한다. 다른 테스트와 배포본에는 포함되지 않는다.
    // 호스트 판정과 모터, 프리팹은 게임 그대로 사용한다. 컷마다 로봇의 출발 위치와 촬영 카메라만 지정한다.
    public sealed class FactoryReel
    {
        private const string PathInProject = "Assets/_Project/Scenes/SkyFactory.unity";
        private const string Folder = "TestResults/Capture";
        private const float Step = NetworkRace.Step;
        private Scene loaded, previous;
        private int oldRate, frame;
        private Camera lens;
        private PlayerMotor runner;
        private RaceCourse course;
        private BuildController tool;
        private SkyFactoryMotion sky;
        private NetworkRace race;
        private RoomSession room, mint, iris;
        private DeviceSignals signals;
        private RaceParticles particles;
        private StreamWriter info;
        private readonly Surface film = new Surface(960, 540);
        private readonly Surface still = new Surface(1600, 900);

        // WaitForEndOfFrame은 에디터 무인 모드에서 호출되지 않는다. 동일한 URP 카메라를 명시적으로 렌더한다.
        private sealed class Surface : IDisposable
        {
            private readonly int width, height;
            private RenderTexture target;
            private Texture2D image;

            public Surface(int w, int h) { width = w; height = h; }

            public void Save(Camera camera, string file)
            {
                if (!target)
                {
                    target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                    image = new Texture2D(width, height, TextureFormat.RGB24, false);
                }
                var timer = System.Diagnostics.Stopwatch.StartNew();
                var previousTarget = camera.targetTexture;
                var active = RenderTexture.active;
                try
                {
                    camera.targetTexture = target;
                    camera.Render();
                    long draw = timer.ElapsedMilliseconds;
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                    // JPEG와 GetPixel은 CPU 픽셀을 읽는다. ReadPixels 결과를 매 프레임 GPU에 다시 올리지 않는다.
                    long read = timer.ElapsedMilliseconds;
                    var bytes = image.EncodeToJPG(97);
                    File.WriteAllBytes(Folder + "/raw/" + file + ".jpg", bytes);
                    long done = timer.ElapsedMilliseconds;
                    // 보정한 시점과 느린 장면을 같은 카메라에서 구분한다. 경로나 참가자 정보는 로그에 싣지 않는다.
                    if ((file == "film/0709" || done >= 3000) && file.StartsWith("film/", StringComparison.Ordinal))
                        Debug.Log($"WPTT JPG {file.Substring(5)} | draw {draw} read {read-draw} save {done-read} ms");
                    if (width > 1000)
                    {
                        // 검은 화면이나 빈 하늘을 정상적인 사진으로 보고하지 않는다.
                        float min = 1, max = 0;
                        for (int x = 3; x < width; x += 27)
                        for (int y = 4; y < height; y += 23)
                        {
                            float light = image.GetPixel(x, y).grayscale;
                            min = Mathf.Min(min, light);
                            max = Mathf.Max(max, light);
                        }
                        Assert.That(max - min, Is.GreaterThan(.16f), file + " 빈 화면");
                    }
                }
                finally
                {
                    camera.targetTexture = previousTarget;
                    RenderTexture.active = active;
                }
            }

            public void Dispose()
            {
                if (target) { target.Release(); Object.Destroy(target); }
                if (image) Object.Destroy(image);
                target = null;
                image = null;
            }
        }

        private void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != PathInProject) return;
            loaded = scene;
            SceneManager.SetActiveScene(loaded);
            foreach (var root in loaded.GetRootGameObjects())
            {
                if (root.TryGetComponent<SoloTrial>(out var solo))
                {
                    // 전용 호스트가 같은 모터를 제어하므로 연습 입력과 자동 재시작을 함께 진행하지 않는다.
                    runner = solo.Runner;
                    course = solo.Course;
                    runner.GetComponent<LocalPlayerInput>().enabled = false;
                    root.SetActive(false);
                }
                if (root.TryGetComponent<Camera>(out var camera) && camera.name == "RaceCamera")
                {
                    lens = camera;
                    lens.enabled = false;
                    lens.GetComponent<RaceCamera>().enabled = false;
                    lens.GetComponent<AudioListener>().enabled = false;
                    lens.aspect = 16f / 9f;
                }
            }
        }

        private void View(Vector3 eye, Vector3 target, float fov)
        {
            lens.orthographic = false;
            lens.fieldOfView = fov;
            lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        private string Project(Vector3 position)
        {
            var uv = lens.WorldToViewportPoint(position);
            return FormattableString.Invariant($"{uv.x:F5},{1 - uv.y:F5}");
        }

        // 원본 프레임 옆에 표시용 데이터를 따로 둔다. 순위는 실제 게임의 RaceOrder 계산을 쓴다.
        private void Record(string cut, string name = null, string detail = "")
        {
            void Save(Surface surface, string id)
            {
                surface.Save(lens, id);
                info.WriteLine(id + "\t" + cut + "\t" + detail);
                info.Flush();
            }
            Save(film, "film/" + frame++.ToString("D4", CultureInfo.InvariantCulture));
            if (name != null) Save(still, name);
        }

        private void WaitFor(Func<bool> ready)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (!ready())
            {
                room.Poll(.001);
                mint.Poll(.001);
                iris?.Poll(.001);
                if (timer.ElapsedMilliseconds > 5000) Assert.Fail("촬영용 로컬 방 대기 시간 초과 " + room.State);
                Thread.Sleep(1);
            }
        }

        private void SetUpRoom()
        {
            Physics.SyncTransforms();
            var field = SkyBuildField.Read(course);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            RoomSession Open(int hat, int eyes, int suit)
            {
                var s = new RoomSession(27);
                s.ConfigureBuild(field, specs);
                s.SelectOutfit(RoomOutfit.Encode(hat, eyes, suit));
                return s;
            }
            room = Open(1, 0, 2);
            room.Host("귤이", 0, 0);
            mint = Open(4, 1, 3);
            mint.Join("민트", 5, room.Port);
            WaitFor(() => mint.State == RoomState.Lobby);
            iris = Open(6, 3, 5);
            iris.Join("보라", 10, room.Port);
            WaitFor(() => iris.State == RoomState.Lobby && mint.Count == 3);
            mint.ToggleReady();
            iris.ToggleReady();
            WaitFor(() => room.CanStart);
            room.StartMatch();
            WaitFor(() => iris.State == RoomState.Building && mint.State == RoomState.Building);
        }

        private IEnumerator OpenStage()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null),
                "그래픽 장치를 제공하는 Unity 에디터에서 실행하세요.");
            oldRate = Time.captureFramerate;
            Time.captureFramerate = RoomSession.TickRate;
            previous = SceneManager.GetActiveScene();
            SceneManager.sceneLoaded += OnLoaded;
            yield return SceneManager.LoadSceneAsync(PathInProject, LoadSceneMode.Additive);
            SceneManager.sceneLoaded -= OnLoaded;
            Assert.That(lens && runner && course, Is.True);
            Directory.CreateDirectory(Folder + "/raw");
            sky = new SkyFactoryMotion(course.transform, lens);
        }

        // 소프트웨어 렌더러에서도 전 프레임과 검증 조건을 유지한다. 측정 장면은 별도 테스트에서 연다.
        [UnityTest, NUnit.Framework.Timeout(2400000)]
        public IEnumerator CaptureProgrammedPlay()
        {
            yield return OpenStage();
            Directory.CreateDirectory(Folder + "/raw/film");
            info = new StreamWriter(Folder + "/frames.txt", false, new System.Text.UTF8Encoding(false));
            signals = new DeviceSignals(course.transform);
            particles = new RaceParticles(course.transform, course.GetComponentInChildren<MeshRenderer>().sharedMaterial);
            SetUpRoom();
            using var devices = new CourseDevices(room);
            tool = lens.gameObject.AddComponent<BuildController>();
            tool.enabled = false;
            tool.Configure(room, lens, null);
            tool.Select(Array.IndexOf(room.Players[0].Cards, DeviceKind.RotatingHammer));
            mint.Place(DeviceKind.JumpPad, -6, 30, 0, 0, 0);
            iris.Place(DeviceKind.IceFloor, 6, 30, 0, 0, 0);
            WaitFor(() => !mint.BuildPending && !iris.BuildPending);
            devices.AddApproved();
            for (int f = 0; f < 48; ++f)
            {
                float t = Mathf.SmoothStep(0, 1, f / 47f);
                sky.Tick(f * Step, true);
                View(new Vector3(-5 + 2 * t, 9 - 3 * t, 21 + 1.5f * t),
                    new Vector3(0, .3f, 30), 55);
                if (f < 36)
                {
                    float x = Mathf.SmoothStep(-1, 0, Mathf.Clamp01(f / 23f));
                    bool valid = tool.AimAt(new Vector3(x, 0, 30), f == 35);
                    if (f >= 23) Assert.That(valid, Is.True, tool.Reason);
                    if (f == 35) devices.AddApproved();
                }
                yield return null;
                Record("Build", f == 30 ? "01_Build" : f == 43 ? "01_Placed" : null,
                    Project(tool.Target) + "\t" + room.Players[0].Credits + "\t" +
                    RoomSession.DeviceCost(DeviceKind.RotatingHammer) + "\t" + (f < 35 ? "preview" : "placed"));
            }
            tool.ClearPreview();
            Assert.That(room.Devices[room.Devices.Count - 1].Kind, Is.EqualTo(DeviceKind.RotatingHammer));
            room.SkipBuild();
            mint.SkipBuild();
            iris.SkipBuild();
            WaitFor(() => mint.State == RoomState.Countdown && iris.State == RoomState.Countdown);
            room.Poll(RoomSession.CountdownDuration);
            WaitFor(() => mint.State == RoomState.Racing && iris.State == RoomState.Racing);
            race = new NetworkRace(room, course, runner, devices);
            yield return Hammer();
            yield return FinalStretch();
            race.Dispose();
            race = null;
            signals.Clear();
            particles.Clear();
            yield return Explore();
            yield return Ride();
        }

        private int move;

        private void Drive(bool sprint)
        {
            // 대기실, 장치 승인, 카운트다운은 실제 루프백으로 동기화한다.
            // 촬영 중에는 벽시계와 무관하게 원격 슬롯에도 한 틱씩 같은 이동 명령을 넣는다.
            move++;
            for (int i = 1; i < 3; ++i)
                Assert.That(room.Players[i].Enqueue(new MoveInput(move, 0, 1,
                    sprint ? MoveButtons.Sprint : MoveButtons.None)), Is.True);
            race.Simulate(new PlayerCommand(Vector3.forward, sprint, false, false), false);
            // 완주한 로봇의 승리 동작도 일반 주행과 같은 경로로 반영한다.
            race.Synchronize();
            race.Interpolate(Step);
            sky.Tick(frame * Step, false);
        }

        private void Locate(int slot, float x, float z) =>
            race.Runner(slot).Respawn(new Vector3(x, .03f, z), Quaternion.identity);

        private IEnumerator Hammer()
        {
            Locate(0, 2.2f, 26.5f);
            Locate(1, -2.8f, 26.9f);
            Locate(2, -4.3f, 25.7f);
            Physics.SyncTransforms();
            int hit = -1;
            for (int i = 0; i < 56; ++i)
            {
                Drive(false);
                if (hit < 0 && runner.IsStunned) hit = i;
                Vector3 center = Vector3.Lerp(new Vector3(0, 1, 30),
                    runner.transform.position + Vector3.up, .63f);
                float t = i / 55f;
                View(center + new Vector3(1.1f - t * 2.1f, 2.55f, 5.3f), center, 41);
                signals.Tick(room, lens.transform, Step);
                yield return null;
                int age = hit < 0 ? -1 : i - hit;
                string name = age == 0 ? "02_Contact" : age == 4 ? "02_Impact" :
                    age == 10 ? "02_Knockback" : null;
                Record("Impact", name, age.ToString(CultureInfo.InvariantCulture));
            }
            Assert.That(hit, Is.GreaterThanOrEqualTo(0), "회전 망치 피격 없음");
        }

        private IEnumerator FinalStretch()
        {
            // 결승 앞 7m 구간부터 다시 시작. 완주 순서, 정지와 점수는 실제 모터와 경기 판정에 맡긴다.
            Locate(0, 0, 106.15f);
            Locate(1, 2.15f, 105.35f);
            Locate(2, -2.15f, 104.5f);
            Physics.SyncTransforms();
            signals.Clear();
            int finishers = 0;
            for (int i = 0; i < 59; ++i)
            {
                Drive(true);
                if (room.FinishCount > finishers)
                {
                    finishers = room.FinishCount;
                    particles.Celebrate(race.Runner(finishers - 1).transform.position + Vector3.up * .5f, 3);
                }
                particles.Tick(Step);
                if (i < 15)
                {
                    var look = new Vector3(0, 1.65f, runner.transform.position.z);
                    View(look + new Vector3(.8f, .9f, -6.2f), look, 51);
                }
                else
                {
                    var look = new Vector3(0, 1.3f, runner.transform.position.z);
                    float zoom = Mathf.SmoothStep(40, 35, (i - 24) / 34f);
                    View(look + new Vector3(1.1f - (i - 15) * .047f, .93f, 6.1f), look, zoom);
                }
                yield return null;
                string status = "";
                for (int k = 0; k < 3; ++k)
                {
                    var p = room.Players[k];
                    status += (k == 0 ? "" : "\t") + string.Join(",",
                        Project(race.Runner(k).transform.position + Vector3.up * 2.15f),
                        RaceOrder.Position(room, k), p.Name, p.FinishPlace);
                }
                Record("Leaders", i == 8 ? "03_Gate" : i == 18 ? "03_Sprint" :
                    i == 34 ? "03_Leaders" : i == 49 ? "03_Cheer" : null, status);
            }
            Assert.That(room.FinishCount, Is.EqualTo(3), "세 주자가 모두 완주해야 합니다.");
        }

        private IEnumerator Explore()
        {
            using var terrain = new CourseTerrain(course);
            for (int index = 1; index <= OfficialCourses.Count + ChallengeCourses.Count; ++index)
            {
                int challenge = index - OfficialCourses.Count - 1;
                var route = challenge < 0 ? OfficialCourses.Create((CourseTheme)index) : ChallengeCourses.Create(challenge);
                var theme = route.Theme;
                string key = challenge switch { 0 => "Spire", 1 => "Foundry", 2 => "Crossfire", _ => theme.ToString() };
                string id = (index + 3).ToString("D2", CultureInfo.InvariantCulture) + "_" + key;
                string detail = route.Name + "\t" + (challenge < 0
                    ? OfficialCourses.EnglishName(theme) : ChallengeCourses.EnglishName(challenge));
                using var lab = new RoomSession();
                Assert.That(lab.StartLab(route, out var reason), Is.True, reason);
                terrain.Apply(lab.Layout);
                lab.SetLabPlaying(true);
                using var local = new NetworkRace(lab, course, runner);
                Physics.SyncTransforms();
                // 교체 직후에는 직전 코스의 프리팹이 아직 파괴 대기 중일 수 있다.
                sky.Tick(frame * Step, false, lab.Layout);
                yield return null;
                for (int i = 0; i < 20; ++i)
                {
                    float t = i / 19f;
                    local.Simulate(new PlayerCommand(Vector3.forward, true, false, false), false);
                    sky.Tick(frame * Step, false, lab.Layout);
                    terrain.Animate(frame * Step);
                    var spawn = course.Spawn.position;
                    if (challenge == 0)
                        View(new Vector3(-79 + 20 * t, 78, -75), new Vector3(30, 52, 22), 58);
                    else if (challenge == 1)
                        View(new Vector3(-30 + 20 * t, 153, 183), new Vector3(29, 51, 66), 59);
                    else if (challenge == 2)
                        View(new Vector3(-35 + 18 * t, 48, -16 + 9 * t), new Vector3(0, 1, 43 + 5 * t), 59);
                    else if (theme == CourseTheme.Candy)
                        View(new Vector3(-88 + 18 * t, 72, -37), new Vector3(0, 8, 53), 60);
                    else if (theme == CourseTheme.Clockwork)
                        View(new Vector3(-45 + 20 * t, 70, -57), new Vector3(15, 28, 10), 57);
                    else if (theme == CourseTheme.Bubble)
                        View(new Vector3(-49 + 18 * t, 48, -21), new Vector3(0, 5, 45), 57);
                    else if (theme == CourseTheme.Midnight)
                        View(new Vector3(-56 + 18 * t, 47, -6), new Vector3(0, 4, 52), 59);
                    else if (theme == CourseTheme.Express)
                        View(new Vector3(-63 + 18 * t, 53, -15), new Vector3(0, 3, 59), 56);
                    else
                        View(new Vector3(-104 + 18 * t, 84, -26), new Vector3(-13, 15, 63), 63);
                    yield return null;
                    Record("Tour", i == 11 ? id : null, detail);
                    if (i != 17) continue;
                    // 전경 외에 같은 코스의 도약 지점, 낙차, 레인 선택 지점을 가까이서 담는다.
                    if (challenge == 0)
                        View(new Vector3(9, 15, 20), new Vector3(0, 8, 36), 57);
                    else if (challenge == 1)
                        View(new Vector3(-14, 105, 15), new Vector3(2, 85, 16), 62);
                    else if (challenge == 2)
                        View(new Vector3(-3, 10, 4), new Vector3(1, 1, 31), 64);
                    else if (theme == CourseTheme.Clockwork)
                        View(new Vector3(9, 35, 10), new Vector3(20, 29, 26), 62);
                    else if (theme == CourseTheme.Scrap)
                        View(new Vector3(11, 43, 12), new Vector3(-8, 24, 45), 64);
                    else if (theme == CourseTheme.Candy)
                        View(new Vector3(14, 14, 5), new Vector3(-3, 5, 32), 62);
                    else if (theme == CourseTheme.Express)
                        View(new Vector3(-9, 10, 16), new Vector3(4, 0, 42), 63);
                    else
                        View(spawn + new Vector3(10, 10, 12), spawn + new Vector3(0, 1, 37), 63);
                    still.Save(lens, id + "Run");
                    info.WriteLine(id + "Run\tTour\t" + detail);
                    RoutePortrait(index - 1, id, detail);
                    info.Flush();
                }
            }
        }

        // 주행 카메라를 바꾸지 않고 추가 경로를 근경에서 한 장씩 기록한다.
        private void RoutePortrait(int index, string id, string detail)
        {
            var (from, focus) = index switch
            {
                0 => (new Vector3(10, 12, -4), new Vector3(30, 4, 10)),
                1 => (new Vector3(2, 39, 56), new Vector3(15, 30, 40)),
                2 => (new Vector3(26, 19, 3), new Vector3(14, 9, 32)),
                3 => (new Vector3(16, 9, 21), new Vector3(21, 1, 39)),
                4 => (new Vector3(50, 18, 50), new Vector3(40, 6, 79)),
                5 => (new Vector3(48, 34, 29), new Vector3(28, 17, 51)),
                6 => (new Vector3(-15, 51, 69), new Vector3(-27, 40, 52)),
                7 => (new Vector3(28, 75, 66), new Vector3(9, 52, 88)),
                8 => (new Vector3(-45, 21, 36), new Vector3(-33, 8, 68)),
                9 => (new Vector3(6, 16, 32), new Vector3(24, 0, 59)),
                10 => (new Vector3(33, 19, 114), new Vector3(30, 0, 90)),
                _ => (new Vector3(72, 24, 45), new Vector3(46, 6, 69))
            };
            View(from, focus, 59);
            still.Save(lens, id + "Route");
            info.WriteLine(id + "Route\tTour\t" + detail);
        }

        // 실제 모터 입력과 동적 지형만 사용한다. 마지막 컷은 경고를 무시하고 옥상에 남는 경우다.
        private IEnumerator Ride()
        {
            using var terrain = new CourseTerrain(course);
            for (int index = 0; index < KineticCourses.Count; ++index)
            {
                var map = KineticCourses.Create(index);
                string id = index == 0 ? "13_Rotor" : index == 1 ? "14_Train" : "15_Tower";
                string detail = map.Name + "\t" + KineticCourses.EnglishName(index);
                using var lab = new RoomSession();
                Assert.That(lab.StartLab(map, out var reason), Is.True, reason);
                terrain.Apply(lab.Layout);
                lab.SetLabPlaying(true);
                using var local = new NetworkRace(lab, course, runner);
                using var route = new KineticPilot(local, Vector3.zero).Route(index).GetEnumerator();
                Physics.SyncTransforms();
                sky.Tick(frame * Step, false, lab.Layout);
                yield return null;
                int start = index == 0 ? 208 : index == 1 ? 268 : 16;
                bool jumped = false;
                for (int step = 1; step <= start + 179; ++step)
                {
                    PlayerCommand command;
                    if (index == 2)
                    {
                        float z = runner.transform.position.z;
                        bool jump = !jumped && z >= 6.5f;
                        if (jump) jumped = true;
                        command = z < 14.25f ? new PlayerCommand(Vector3.forward, true, jump, false) : default;
                    }
                    else
                    {
                        Assert.That(route.MoveNext(), Is.True);
                        command = route.Current;
                    }
                    local.Simulate(command, false);
                    if (step < start) continue;
                    local.Interpolate(Step);
                    sky.Tick(frame * Step, false, lab.Layout);
                    terrain.Animate(frame * Step);
                    signals.Tick(lab, lens.transform, Step);
                    int i = step - start;
                    float t = i / 179f;
                    Vector3 hero = runner.transform.position;
                    if (index == 0)
                    {
                        if (i < 54)
                            View(new Vector3(-15 + 10 * t, 13, -2 + t * 10), new Vector3(0, -1, 20), 60);
                        else if (i < 125)
                        {
                            var direction = (hero - Vector3.forward * 24).normalized;
                            View(hero + direction * 7 + Vector3.up * 3 - Vector3.Cross(Vector3.up, direction) * 3,
                                hero + Vector3.up * .5f - direction * 1.5f, 55);
                        }
                        else View(new Vector3(30, 12, -7 + 8 * t), new Vector3(11, -1, 24), 57);
                    }
                    else if (index == 1)
                    {
                        if (i < 45)
                            View(new Vector3(6, 5, -2 + 16 * t), new Vector3(0, 0, 13 + 12 * t), 56);
                        else if (i < 133)
                            View(new Vector3(18 - 4 * t, 6, hero.z + 19), new Vector3(0, -2, hero.z + 3), 58);
                        else View(hero + new Vector3(-4, 4, -8), hero + new Vector3(0, 0, 5), 59);
                    }
                    else
                    {
                        if (i < 49)
                            View(new Vector3(6, 5, -7 + 35 * t), new Vector3(0, 0, 11 + 15 * t), 60);
                        else if (i < 132)
                            View(new Vector3(-8 + 6 * t, 5, 6), new Vector3(0, .2f, 16), 55);
                        else View(new Vector3(19, 4, 3 + 5 * t), new Vector3(0, -5, 16), 62);
                    }
                    yield return null;
                    string stillName = i == 32 ? id + "Board" : i == 88 ? id :
                        i == 118 ? id + "Ride" : i == (index == 2 ? 158 : 162) ? id + "Action" : null;
                    Record("Tour", stillName, detail);
                }
                signals.Clear();
                RoutePortrait(9 + index, id, detail);
            }
            Assert.That(frame, Is.EqualTo(883));
        }

        // 공식 맵의 첫 함정에서 2초씩 촬영한다. 실제 호스트 피격 판정이 없으면 해당 컷을 채택하지 않는다.
        [UnityTest, NUnit.Framework.Timeout(1500000)]
        public IEnumerator CaptureCourseTraps()
        {
            yield return OpenStage();
            Directory.CreateDirectory(Folder + "/raw/traps");
            signals = new DeviceSignals(course.transform);
            using var terrain = new CourseTerrain(course);
            int count = OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count;
            for (int i = 0; i < count; ++i)
            {
                int challenge = i - OfficialCourses.Count;
                var map = challenge < 0 ? OfficialCourses.Create((CourseTheme)(i + 1)) :
                    challenge < ChallengeCourses.Count ? ChallengeCourses.Create(challenge) :
                    KineticCourses.Create(challenge - ChallengeCourses.Count);
                using var lab = new RoomSession();
                Assert.That(lab.StartLab(map, out var reason), Is.True, reason);
                terrain.Apply(lab.Layout);
                lab.SetLabPlaying(true);
                using var local = new NetworkRace(lab, course, runner);
                var tile = lab.Layout.Tiles.Find(t => t.IsTrap);
                Assert.That(tile.IsTrap, Is.True, map.Name);
                var center = new Vector3(tile.X, tile.Height, tile.Z);
                var offset = tile.Kind == TileKind.Magnet || tile.Kind == TileKind.Vortex ? .95f : 0;
                runner.Respawn(center + new Vector3(offset, .05f, 0), Quaternion.Euler(0, 156, 0));
                sky.Tick(0, false, lab.Layout);
                Physics.SyncTransforms();
                yield return null;
                int first = 0;
                bool shot = false;
                for (int tick = 1; tick <= 60; ++tick)
                {
                    bool jump = (tile.Kind == TileKind.Downdraft && tick == 18) ||
                        (tile.Kind == TileKind.Bubble && (tick == 39 || tick == 43 || tick == 47));
                    local.Simulate(new PlayerCommand(Vector3.zero, false, jump, false), false);
                    local.Interpolate(Step);
                    sky.Tick(tick * Step, false, lab.Layout);
                    terrain.Animate(tick * Step);
                    var pose = lab.Players[lab.LocalSlot].Pose;
                    if (first == 0 && pose.Trap == tile.Kind && pose.TrapTicks > 0) first = tick;
                    var focus = Vector3.Lerp(center, runner.transform.position, .63f) + Vector3.up * .94f;
                    View(focus + new Vector3(2.75f - .023f * tick, 1.7f, -5.0f), focus, 49);
                    signals.Tick(lab, lens.transform, Step);
                    yield return null;
                    film.Save(lens, $"traps/{i * 60 + tick - 1:D4}");
                    if (first == 0 || tick != first + (tile.Kind == TileKind.Bubble ? 17 : 6)) continue;
                    Assert.That(pose.Trap, Is.EqualTo(tile.Kind), map.Name);
                    still.Save(lens, $"{17 + i:D2}_{tile.Kind}");
                    shot = true;
                }
                signals.Clear();
                Assert.That(shot, Is.True, map.Name);
            }
        }

        // 진행 중인 경기에 촬영용 코드를 넣지 않는다. 두 로컬 세션을 연결해 참가자가 한 번 누른
        // 버튼을 TCP로 보내고, 호스트의 물리와 참가자가 실제 받은 결과가 일치할 때만 사진을 남긴다.
        [UnityTest, NUnit.Framework.Timeout(1800000)]
        public IEnumerator CaptureTrapPairs()
        {
            yield return OpenStage();
            Directory.CreateDirectory(Folder + "/raw/pairs");
            signals = new DeviceSignals(course.transform);
            using var terrain = new CourseTerrain(course);
            room = new RoomSession();
            mint = new RoomSession();
            room.SelectOutfit(RoomOutfit.Encode(1, 0, 2));
            room.Host("귤이", 0, 0);
            mint.SelectOutfit(RoomOutfit.Encode(4, 1, 3));
            mint.Join("민트", 5, room.Port);
            WaitFor(() => mint.State == RoomState.Lobby);

            // 방울 감옥에서는 똑같은 섬에서 구조와 방해를 비교한다. 나머지는 첫 함정의 효과별로 교차한다.
            int[] stages = { 2, 2, 0, 1, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            for (int cut = 0; cut < stages.Length; cut++)
            {
                int index = stages[cut];
                int challenge = index - OfficialCourses.Count;
                var map = challenge < 0 ? OfficialCourses.Create((CourseTheme)(index + 1)) :
                    challenge < ChallengeCourses.Count ? ChallengeCourses.Create(challenge) :
                    KineticCourses.Create(challenge - ChallengeCourses.Count);
                Assert.That(room.SelectCourse(map, out var reason), Is.True, reason);
                WaitFor(() => mint.RaceId == room.RaceId);
                mint.ToggleReady();
                WaitFor(() => room.CanStart);
                room.StartMatch();
                WaitFor(() => mint.State == RoomState.Building);
                room.SkipBuild();
                mint.SkipBuild();
                WaitFor(() => mint.State == RoomState.Countdown);
                room.Poll(RoomSession.CountdownDuration);
                WaitFor(() => mint.State == RoomState.Racing);
                terrain.Apply(room.Layout);
                using var pair = new NetworkRace(room, course, runner);
                yield return CapturePair(terrain, pair, cut);
                signals.Clear();
                room.ReturnToLobby();
                WaitFor(() => mint.State == RoomState.Lobby);
            }
        }

        // 조각 방향과 바로 옆 장치를 고려해 둘 다 서 있을 수 있는 지점에서 시작한다.
        private static Vector3 PartnerSpot(TileKind kind, bool shove) => kind switch
        {
            TileKind.Bubble => Vector3.right * (shove ? 2.2f : -2.4f),
            TileKind.Taffy => Vector3.left * 2.5f,
            TileKind.ClockLock or TileKind.Popcorn => Vector3.back * 2.5f,
            TileKind.Jet => new Vector3(2.2f, 0, -1.45f),
            TileKind.Downdraft => Vector3.left * 2.6f,
            TileKind.Geyser => Vector3.forward * 2.6f,
            TileKind.Magnet or TileKind.Vortex => Vector3.right * 2.35f,
            _ => Vector3.right * 2.85f
        };

        private IEnumerator CapturePair(CourseTerrain terrain, NetworkRace pair, int cut)
        {
            var tile = room.Layout.Tiles.Find(t => t.IsTrap);
            Assert.That(tile.IsTrap, Is.True, room.Layout.Name);
            bool shove = cut == 1 || (cut >= 2 && cut % 2 == 0);
            bool overEdge = tile.Kind == TileKind.Bubble && shove;
            int actor = mint.LocalSlot, target = room.LocalSlot;
            var center = new Vector3(tile.X, tile.Height + .05f, tile.Z);
            var spot = PartnerSpot(tile.Kind, shove);
            var eye = (Mathf.Abs(spot.x) < 1 ? new Vector3(1, 0, -.26f) : new Vector3(.17f, 0, -1)).normalized;
            float offset = overEdge ? -.85f : tile.Kind == TileKind.Bubble ? .45f : 0;
            runner.Respawn(center + Vector3.right * offset, Quaternion.LookRotation(eye));
            pair.Runner(actor).Respawn(center + spot, Quaternion.LookRotation(eye * .7f - spot.normalized));
            sky.Tick(0, false, room.Layout);
            Physics.SyncTransforms();
            yield return null;

            int active = 1;
            while (!MapTrapRules.Active(tile.Kind, active) && active < RoomSession.TickRate * 4) active++;
            int action = active + (tile.Kind == TileKind.Bubble ? (shove ? 10 : 14) :
                tile.Kind == TileKind.Downdraft ? 2 : 4);
            int start = action - 18;
            bool confirmed = false;
            for (int tick = 1; tick < start + 60; ++tick)
            {
                room.Poll(Step);
                // 하강 기류는 점프해야 걸린다. 밀려난 방울은 섬 밖에서 두 번 점프해 스스로 터뜨린다.
                bool jump = (tile.Kind == TileKind.Downdraft && tick == active - 2) ||
                    (overEdge && (tick == action + 22 || tick == action + 24));
                pair.Simulate(new PlayerCommand(Vector3.zero, false, jump, false), false);
                pair.Synchronize();
                pair.Interpolate(Step);
                WaitFor(() => mint.SnapshotTick == room.SnapshotTick);
                var hit = room.Players[target].Contact;
                if (!confirmed && hit.Ticks > 0)
                {
                    var copy = mint.Players[target].Contact;
                    Assert.That(room.Players[actor].Acknowledged, Is.EqualTo(1));
                    Assert.That(hit.Trap, Is.EqualTo(tile.Kind));
                    Assert.That(hit.Actor, Is.EqualTo(actor));
                    Assert.That(hit.Shove, Is.EqualTo(shove));
                    Assert.That(copy.Actor, Is.EqualTo(actor));
                    Assert.That(copy.Shove, Is.EqualTo(shove));
                    Assert.That(copy.Trap, Is.EqualTo(tile.Kind));
                    Assert.That(copy.Ticks, Is.EqualTo(hit.Ticks));
                    confirmed = true;
                }

                if (tick < start) continue;
                // 다음 틱 입력을 원격 소켓으로 미리 전송한다. 입력 큐나 주자 상태를 직접 수정하지 않는다.
                if (tick == action - 1)
                {
                    Assert.That(room.Players[target].Pose.Trap, Is.EqualTo(tile.Kind), room.Layout.Name);
                    mint.Submit(new MoveInput(1, 0, 0, shove ? MoveButtons.Shove : MoveButtons.Rescue));
                    mint.Poll(0);
                }
                int shot = tick - start;
                sky.Tick(tick * Step, false, room.Layout);
                terrain.Animate(tick * Step);
                FramePair(runner.transform.position, pair.Runner(actor).transform.position, eye, shot, overEdge);
                signals.Tick(room, lens.transform, Step, preview: pair);
                yield return null;
                film.Save(lens, $"pairs/{cut * 60 + shot:D4}");
                if (shot == 22)
                {
                    Assert.That(confirmed, Is.True, room.Layout.Name);
                    string suffix = shove ? "Shove" : "Rescue";
                    still.Save(lens, $"{29 + cut:D2}_{tile.Kind}{suffix}");
                }
            }

            if (!overEdge) yield break;
            // 카메라가 따라간 방향으로 실제 추락·복귀까지 진행해 두 세션에서 모두 확인한다.
            for (int i = 0; i < 75 && room.Players[target].Falls == 0; ++i)
                pair.Simulate(default, false);
            Assert.That(room.Players[target].Falls, Is.Positive);
            WaitFor(() => mint.Players[target].Falls == room.Players[target].Falls);
        }

        private void FramePair(Vector3 caught, Vector3 partner, Vector3 eye, int frameIndex, bool follow)
        {
            // 가까울 때는 두 표정과 함정 표식을 함께 담고, 멀어지면 밀려난 주자를 따라간다.
            var delta = caught - partner;
            float span = new Vector2(delta.x, delta.z).magnitude;
            float move = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, follow ? 10 : 14, span));
            var focus = Vector3.Lerp(partner, caught, Mathf.Lerp(.54f, .92f, move)) + Vector3.up;
            float distance = Mathf.Max(5.2f, Mathf.Min(8, (span + 2) * .85f), 3.5f + Mathf.Abs(delta.y));
            var direction = Quaternion.Euler(0, 8 - frameIndex * .25f, 0) * eye;
            float lift = follow ? .32f + move * .16f : .32f;
            View(focus + (direction + Vector3.up * lift) * distance, focus, 48);
        }

        [UnityTest, NUnit.Framework.Timeout(720000)]
        public IEnumerator MeasureCameraCosts()
        {
            yield return OpenStage();
            using var terrain = new CourseTerrain(course);
            for (int index = 0; index < KineticCourses.Count; ++index)
            {
                var map = KineticCourses.Create(index);
                using var lab = new RoomSession();
                Assert.That(lab.StartLab(map, out var reason), Is.True, reason);
                terrain.Apply(lab.Layout);
                lab.SetLabPlaying(true);
                using var local = new NetworkRace(lab, course, runner);
                Physics.SyncTransforms();
                const int sampleTick = 152;
                sky.Tick(sampleTick * Step, false, lab.Layout);
                terrain.Animate(sampleTick * Step);
                yield return null;
                yield return CompareRendering(index, lab.Layout, terrain, sampleTick);
            }
        }

        // 같은 위치에서 동일한 장면을 720p로 두 번 측정한다. JPEG 인코딩과 UI는 측정에서 제외한다.
        // 매 회 GPU 결과를 한 픽셀 읽어 제출만 끝난 비동기 시간이 기록되지 않게 한다.
        private IEnumerator CompareRendering(int index, CourseLayout map, CourseTerrain terrain, int tick)
        {
            if (index == 0) View(new Vector3(22, 16, -3), new Vector3(7, 0, 23), 60);
            else if (index == 1) View(new Vector3(19, 9, 60), new Vector3(1, -1, 42), 58);
            else View(new Vector3(20, 12, -6), new Vector3(0, -4, 33), 60);
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var old = lens.targetTexture;
            var times = new double[20];
            var name = SystemInfo.graphicsDeviceName.ToLowerInvariant();
            bool software = name.Contains("llvmpipe") || name.Contains("swiftshader") || name.Contains("software");
            using var budget = new VisualBudget();
            try
            {
                lens.targetTexture = target;
                for (int pass = 0; pass < 2; pass++)
                {
                    bool reduced = (index + pass) % 2 != 0;
                    budget.Apply(reduced);
                    terrain.PresentSurfaces(tick, 1f);
                    sky.Tick(tick * Step, false, map);
                    yield return null;
                    for (int k = -5; k < times.Length; k++)
                    {
                        var active = RenderTexture.active;
                        long start = System.Diagnostics.Stopwatch.GetTimestamp();
                        try
                        {
                            lens.Render();
                            RenderTexture.active = target;
                            pixel.ReadPixels(new Rect(640, 360, 1, 1), 0, 0, false);
                        }
                        finally { RenderTexture.active = active; }
                        if (k >= 0) times[k] = (System.Diagnostics.Stopwatch.GetTimestamp() - start) *
                            1000.0 / System.Diagnostics.Stopwatch.Frequency;
                        yield return null;
                    }
                    Array.Sort(times);
                    string device = software ? "SW" : "GPU";
                    string mode = reduced ? "Eco" : "Full";
                    Debug.Log(FormattableString.Invariant($"WPTT Render | {device} {index} {mode} | 720p 20 P50 {times[9]:F2}ms P95 {times[18]:F2}ms"));
                    // 같은 모드의 고해상도 사진도 별도로 보관해 최적화 중 지형이 사라지지 않았는지 눈으로 확인한다.
                    still.Save(lens, $"16_{(index == 0 ? "Rotor" : index == 1 ? "Train" : "Tower")}{mode}");
                }
            }
            finally
            {
                lens.targetTexture = old;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(pixel);
            }
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.captureFramerate = oldRate;
            SceneManager.sceneLoaded -= OnLoaded;
            info?.Dispose();
            room?.Dispose();
            mint?.Dispose();
            iris?.Dispose();
            race?.Dispose();
            signals?.Dispose();
            particles?.Dispose();
            sky?.Dispose();
            info = null;
            room = mint = iris = null;
            race = null;
            signals = null;
            particles = null;
            sky = null;
            frame = 0;
            film.Dispose();
            still.Dispose();
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (loaded.IsValid() && loaded.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loaded);
        }
    }
}
#endif
