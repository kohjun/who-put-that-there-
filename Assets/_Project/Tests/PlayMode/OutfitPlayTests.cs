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
                GamePreferences.SaveOutfit(36);
                Assert.That(GamePreferences.LoadOutfit(), Is.EqualTo(35));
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
                try
                {
                    if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    {
                        Assert.That(preview.Texture && preview.Texture.IsCreated(), Is.True);
                        var stage = GameObject.Find("OutfitStage");
                        Assert.That(stage, Is.Not.Null);
                        Assert.That(stage.GetComponentInChildren<PlayerMotor>(true), Is.Null);
                        Assert.That(stage.GetComponentInChildren<Collider>(true), Is.Null);
                        var copy = stage.GetComponentInChildren<RunnerVisual>();
                        Assert.That(copy.Outfit, Is.EqualTo(35));
                        preview.Turn(45);
                        preview.Front();
                        preview.Show(3);
                        Assert.That(copy.Outfit, Is.EqualTo(3));
                    }
                    else Assert.That(preview.Texture, Is.Null);
                    Assert.That(original.Outfit, Is.EqualTo(17));
                    Assert.That(runner.CapturePose(), Is.EqualTo(pose));
                }
                finally { preview.Dispose(); }
                Assert.That(preview.Texture, Is.Null);
                Assert.That(GameObject.Find("OutfitStage"), Is.Null);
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
