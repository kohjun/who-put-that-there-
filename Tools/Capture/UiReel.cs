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
        private Scene loaded;
        private SoloTrial trial;
        private LocalMultiplayer host;
        private bool oldLanguage;
        private int fontErrors;
        private RenderTexture target;
        private Texture2D image;
        private MethodInfo render;
        private string shot;

        private void Measure(Rect area, string text, GUIStyle style)
        {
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
            try
            {
                render.Invoke(null, new object[] { target, 0, new Vector2(-50, -50), false, true });
            }
            finally { RenderTexture.active = old; }
        }

        private void Save(string name)
        {
            shot = name;
            // 카메라가 다음 렌더에서 사용할 실제 프리뷰 모델과 글꼴 아틀라스를 준비한다.
            Draw();
            Draw();
            lines.Clear();
            UiLabel.Measure = Measure;
            var old = RenderTexture.active;
            try
            {
                Draw();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                File.WriteAllBytes($"{Folder}/{name}.png", image.EncodeToPNG());
                File.AppendAllText(Folder + "/audit.txt", $"{name} {Screen.width}x{Screen.height} labels {lines.Count} fontErrors {fontErrors}\n");
            }
            finally
            {
                UiLabel.Measure = null;
                RenderTexture.active = old;
            }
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

        [UnityTest]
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
            var scene = SceneManager.GetSceneByPath(Path);
            if (!scene.isLoaded)
            {
                yield return SceneManager.LoadSceneAsync(Path, LoadSceneMode.Additive);
                loaded = scene = SceneManager.GetSceneByPath(Path);
            }
            yield return null;
            foreach (var root in scene.GetRootGameObjects()) if (root.TryGetComponent(out trial)) break;
            Assert.IsTrue(trial && trial.didStart);
            UiLanguage.English = false;
            var menu = trial.GetComponent<PauseMenu>();
            if (!menu.IsOpen) menu.ShowTitle();
            yield return null;
            Save("01_Menu");
            menu.Close();
            trial.OpenMultiplayer();
            host = trial.GetComponent<LocalMultiplayer>();
            host.OpenLab(true);
            yield return null;
            var lab = host.GetComponent<BuildController>().Lab;
            Assert.IsTrue(lab.Replace(OfficialCourses.Create(CourseTheme.Candy), false));
            yield return null;
            yield return null;
            Save("04_Editor");
            host.Leave();
            yield return null;
            host.Host("태엽", 0, 0);
            var room = host.Room;
            var options = MatchOptions.Default;
            options.Rounds = 1;
            Assert.IsTrue(room.SetOptions(options));
            foreach (string name in new [] { "단추", "소다", "호두" })
            {
                var guest = new RoomSession();
                guests.Add(guest);
                guest.SelectOutfit((byte)(guests.Count * 13));
                guest.Join(name, guests.Count, room.Port);
                yield return Until(() => guest.State == RoomState.Lobby);
                guest.ToggleReady();
            }
            yield return Until(() => room.CanStart && room.Count == 4);
            Save("02_Lobby");
            host.StartMatch();
            yield return Until(() => guests.TrueForAll(g => g.State == RoomState.Building));
            Save("03_Shop");
            foreach (var guest in guests) guest.SkipBuild();
            room.SkipBuild();
            yield return Until(() => guests.TrueForAll(g => g.State == RoomState.Countdown));
            Advance(RoomSession.CountdownDuration);
            yield return Until(() => guests.TrueForAll(g => g.State == RoomState.Racing));
            for (int i = 0; i < 18; ++i) yield return Until(() => true);
            Save("05_Race");
            for (int i = 0; i < room.Count; ++i)
            {
                host.Runner(i).GetComponentInParent<PlayerMotor>().Respawn(trial.Course.Goal.transform.position + Vector3.up * .1f, Quaternion.identity);
                yield return Until(() => room.Players[i].Done);
            }
            yield return Until(() => room.State == RoomState.RoundResult);
            Advance(RoomSession.ResultsDuration);
            yield return Until(() => room.State == RoomState.FinalResult);
            Save("06_Result");
            Assert.That(fontErrors, Is.Zero);
            Assert.That(lines.Count, Is.GreaterThan(0));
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
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            File.AppendAllLines(Folder + "/audit.txt", warnings);
        }
    }
}
#endif
