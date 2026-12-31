#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class OutfitPlayTests
    {
        [Test]
        public void PreferencesKeepValidCombinationsAndDefaultSafelyOnInvalidData()
        {
            const string key = "WhoPutThatThere.Outfit";
            bool existed = PlayerPrefs.HasKey(key);
            int saved = PlayerPrefs.GetInt(key);
            try
            {
                PlayerPrefs.DeleteKey(key);
                Assert.That(GamePreferences.LoadOutfit(), Is.Zero);
                GamePreferences.SaveOutfit(35);
                GamePreferences.SaveOutfit(RoomOutfit.Count);
                Assert.That(GamePreferences.LoadOutfit(), Is.EqualTo(35));
                GamePreferences.SaveOutfit(239);
                Assert.That(GamePreferences.LoadOutfit(), Is.EqualTo(239));
                GamePreferences.SaveOutfit(RoomOutfit.Collection(2, 4));
                GamePreferences.SaveOutfit(255);
                Assert.AreEqual(254, GamePreferences.LoadOutfit());
                PlayerPrefs.SetInt(key, 255);
                Assert.AreEqual(0, GamePreferences.LoadOutfit());
                PlayerPrefs.SetInt(key, 257);
                Assert.That(GamePreferences.LoadOutfit(), Is.Zero);
                PlayerPrefs.SetInt(key, -1);
                Assert.That(GamePreferences.LoadOutfit(), Is.Zero);
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(key, saved);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ChoosingIndividualPartsAfterASetRestoresTheOtherPartAndKeepsTheEyes()
        {
            byte custom = RoomOutfit.Encode(7, 3, 5);
            byte first = OutfitMenu.Choose(custom, custom, 7, 3, 5, 0);
            Assert.AreEqual(RoomOutfit.Collection(0, 3), first);
            byte second = OutfitMenu.Choose(first, custom, 8, 4, 6, 2);
            Assert.AreEqual(RoomOutfit.Collection(2, 4), second);
            Assert.AreEqual(RoomOutfit.Collection(2, 1), OutfitMenu.Choose(second, custom, 10, 1, 8, 2));
            Assert.AreEqual(RoomOutfit.Encode(1, 4, 5), OutfitMenu.Choose(second, custom, 1, 4, 8, 2));
            Assert.AreEqual(RoomOutfit.Encode(7, 4, 1), OutfitMenu.Choose(second, custom, 10, 4, 1, 2));
            Assert.AreEqual(RoomOutfit.Encode(7, 4, 5), OutfitMenu.Choose(second, custom, 10, 4, 8, -1));
        }

        [Test]
        public void NewCapsAndChestMarksShareSixMeshesWithSpaceAboveTheVisor()
        {
            var parts = new System.Collections.Generic.HashSet<Mesh>();
            for (int i = 0; i < RoomOutfit.SetCount; i++)
            {
                int head = RoomOutfit.HeadCount + i;
                int suit = RoomOutfit.SuitCount + i;
                var cap = WindupWardrobe.Head(null, head);
                var badge = WindupWardrobe.Suit(null, suit);
                Assert.IsTrue(parts.Add(cap));
                Assert.IsTrue(parts.Add(badge));
                Assert.That(cap.bounds.max.y, Is.LessThan(.78f));
                Assert.That(cap.bounds.max.x, Is.LessThan(.79f));
                Assert.That(cap.bounds.min.x, Is.GreaterThan(-.79f));
                Assert.IsTrue(System.Array.TrueForAll(cap.vertices,
                    p => p.y > .21f || Mathf.Abs(p.x) > .39f));
                Assert.That(badge.bounds.min.z, Is.GreaterThan(-.35f));
                Assert.That(badge.bounds.max.z, Is.GreaterThan(.30f));
                Assert.AreSame(cap, WindupWardrobe.Head(null, head));
                Assert.AreSame(badge, WindupWardrobe.Suit(null, suit));
            }
            Assert.AreEqual(6, parts.Count);
            foreach (var part in parts)
            {
                Assert.That(part.triangles.Length / 3, Is.InRange(1, 1400));
                Assert.IsTrue(System.Array.TrueForAll(part.uv, uv => uv.x > 0 && uv.x < .75f));
            }
        }

        private static GameObject StageFor(OutfitPreview preview)
        {
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (camera.targetTexture == preview.Texture) return camera.transform.parent.gameObject;
            return null;
        }

        [Test]
        public void TitleAndRoomCamerasLeaveRoomForHatFeetAndStand()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 실행하세요.");
            var runner = Object.Instantiate(prefab).GetComponent<PlayerMotor>();
            try
            {
                foreach (var frame in new[] { RoomLayout.TitleStage, RoomLayout.Robot })
                {
                    bool cover = frame == RoomLayout.TitleStage;
                    using var preview = new OutfitPreview(runner, 0, 2, frame, cover);
                    if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    {
                        Assert.IsNull(preview.Texture, "그래픽 장치가 없을 때는 대체 로고가 사용됩니다.");
                        continue;
                    }
                    var stage = StageFor(preview);
                    var camera = stage.GetComponentInChildren<Camera>();
                    Assert.That(camera.targetTexture.width / (float)camera.targetTexture.height,
                        Is.EqualTo(frame.width / frame.height).Within(.001f));
                    Assert.IsNull(stage.GetComponentInChildren<Collider>(true));
                    Assert.IsNotNull(stage.transform.Find("WindupStand"));
                    Vector3 top = camera.WorldToViewportPoint(stage.transform.position + Vector3.up * 2f);
                    Vector3 bottom = camera.WorldToViewportPoint(stage.transform.position + new Vector3(0, -.15f, .66f));
                    Assert.That(top.y, Is.LessThan(cover ? .80f : .95f));
                    Assert.That(bottom.y, Is.GreaterThan(0f));
                }
            }
            finally
            {
                runner.gameObject.SetActive(false);
                Object.Destroy(runner.gameObject);
            }
        }

        [Test]
        public void PreviewUsesOnlyVisualsAndLeavesTheLiveRunnerUntouched()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 실행하세요.");
            var runner = Object.Instantiate(prefab).GetComponent<PlayerMotor>();
            try
            {
                var original = runner.GetComponentInChildren<RunnerVisual>();
                original.SetOutfit(17);
                var pose = runner.CapturePose();
                var preview = new OutfitPreview(runner, 4, 35);
                GameObject stage = null;
                try
                {
                    if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    {
                        Assert.That(preview.Texture && preview.Texture.IsCreated(), Is.True);
                        stage = StageFor(preview);
                        Assert.That(stage, Is.Not.Null);
                        Assert.That(stage.GetComponentInChildren<PlayerMotor>(true), Is.Null);
                        Assert.That(stage.GetComponentInChildren<Collider>(true), Is.Null);
                        var copy = stage.GetComponentInChildren<RunnerVisual>();
                        Assert.That(copy.Outfit, Is.EqualTo(35));
                        // 방을 만들기 전에 색을 여러 번 골라도 같은 복제본과 렌더 대상을 쓴다.
                        var texture = preview.Texture;
                        preview.SetPaint(0);
                        preview.SetPaint(RoomSession.Capacity - 1);
                        Assert.That(preview.Texture, Is.SameAs(texture));
                        Assert.That(stage.GetComponentInChildren<RunnerVisual>(), Is.SameAs(copy));
                        Assert.That(copy.Outfit, Is.EqualTo(35));
                        preview.Turn(45);
                        preview.Front();
                        preview.Show(3);
                        Assert.That(copy.Outfit, Is.EqualTo(3));
                        using var other = new OutfitPreview(runner, 7, 239);
                        var neighbor = StageFor(other);
                        Assert.That(neighbor, Is.Not.Null);
                        Assert.That(Vector3.Distance(stage.transform.position, neighbor.transform.position),
                            Is.GreaterThan(stage.GetComponentInChildren<Camera>().farClipPlane));
                        other.Animate(RobotGesture.Cheer, .65f);
                        Assert.That(neighbor.GetComponentInChildren<RunnerVisual>().Outfit, Is.EqualTo(239));
                        Assert.That(copy.Outfit, Is.EqualTo(3));
                    }
                    else Assert.That(preview.Texture, Is.Null);
                    Assert.That(original.Outfit, Is.EqualTo(17));
                    Assert.That(runner.CapturePose(), Is.EqualTo(pose));
                }
                finally { preview.Dispose(); }
                Assert.That(preview.Texture, Is.Null);
                Assert.That(stage && stage.activeSelf, Is.False);
            }
            finally
            {
                runner.gameObject.SetActive(false);
                Object.Destroy(runner.gameObject);
            }
        }
    }
}
#endif
