using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WhoPutThatThere.EditorTools;

namespace WhoPutThatThere.Tests
{
    // Setup Project로 만든 실제 파일을 읽으므로 초기 생성이 빠져도 실패해야 한다.
    public sealed class SetupTests
    {
        [Test]
        public void PracticeSceneIsWired() => ProjectValidator.Check();

        [Test]
        public void PretendardPreservesTheSceneReferenceAndKoreanCharacters()
        {
            Assert.That(AssetDatabase.AssetPathToGUID(ProjectSetup.FontPath),
                Is.EqualTo("37ae72bbcffd4ac88a0daad69b42f328"));
            var font = AssetDatabase.LoadAssetAtPath<Font>(ProjectSetup.FontPath);
            Assert.IsNotNull(font);
            Assert.IsTrue(font.dynamic);
            Assert.That(ProjectSetup.FontPath, Does.EndWith("/Pretendard-Bold.ttf"));
            foreach (char c in "누가여기다놨어방울감옥구조방해힣WhoPutThatThere?0123456789")
                Assert.IsTrue(font.HasCharacter(c), c.ToString());
        }

        [Test]
        public void ShopAtlasIsImportableAndUsesOneDistinctCellPerDevice()
        {
            var texture = DeviceIcons.Atlas;
            Assert.That(texture, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(texture), Is.EqualTo(ProjectSetup.IconPath));
            var importer = (TextureImporter)AssetImporter.GetAtPath(ProjectSetup.IconPath);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(DeviceIcons.Columns * DeviceIcons.Rows, Is.EqualTo(DeviceSpec.Count));
            Assert.That(BuildText.Names.Length, Is.EqualTo(DeviceSpec.Count));
            Assert.That(BuildText.Descriptions.Length, Is.EqualTo(DeviceSpec.Count));
            for (int i = 0; i < DeviceSpec.Count; ++i)
            {
                var uv = DeviceIcons.Uv((DeviceKind)i);
                Assert.That(uv.x * texture.width, Is.EqualTo(i % 5 * 192).Within(.01f));
                Assert.That((1f - uv.yMax) * texture.height, Is.EqualTo(i / 5 * 192).Within(.01f));
            }
        }

        private static T ComponentIn<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        // 사용자가 열어 둔 씬·프리팹이나 실제 그래픽 설정을 변경하지 않는다.
        [Test]
        public void DisabledInputOrCapsuleBlocksPlayValidation()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ProjectSetup.ScenePath);
            try
            {
                ProjectValidator.CheckScene(scene);
                var input = ComponentIn<LocalPlayerInput>(scene);
                input.enabled = false;
                var error = Assert.Throws<System.InvalidOperationException>(() => ProjectValidator.CheckScene(scene));
                StringAssert.Contains(nameof(LocalPlayerInput), error.Message);
                input.enabled = true;
                input.GetComponent<CharacterController>().enabled = false;
                error = Assert.Throws<System.InvalidOperationException>(() => ProjectValidator.CheckScene(scene));
                StringAssert.Contains(nameof(CharacterController), error.Message);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void MultiplayerRequiresHudOnTrialEvenWhenSerializedLinksAreIntact()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ProjectSetup.ScenePath);
            try
            {
                var trial = ComponentIn<SoloTrial>(scene);
                var original = ComponentIn<TrialHud>(scene);
                var replacement = ComponentIn<RaceCamera>(scene).gameObject.AddComponent<TrialHud>();
                replacement.Configure(trial, original.KoreanFont);
                Object.DestroyImmediate(original);
                var error = Assert.Throws<System.InvalidOperationException>(() => ProjectValidator.CheckScene(scene));
                StringAssert.Contains(nameof(TrialHud), error.Message);
                StringAssert.Contains(nameof(SoloTrial), error.Message);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void PipelineWithoutDefaultRendererIsRejected()
        {
            var active = GraphicsSettings.currentRenderPipeline;
            Assert.That(active, Is.Not.Null);
            var copy = Object.Instantiate(active);
            try
            {
                using var data = new SerializedObject(copy);
                int index = data.FindProperty("m_DefaultRendererIndex").intValue;
                data.FindProperty("m_RendererDataList").GetArrayElementAtIndex(index).objectReferenceValue = null;
                data.ApplyModifiedPropertiesWithoutUndo();
                var error = Assert.Throws<System.InvalidOperationException>(() => ProjectValidator.CheckPipeline(copy));
                StringAssert.Contains("Renderer List", error.Message);
                ProjectValidator.CheckPipeline(active);
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void PreviewRejectsAuthoredCollidersAndMissingArrowReferences()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                const DeviceKind kind = DeviceKind.JumpPad;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(DevicePrefabBuilder.PrefabPath(kind));
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                var view = copy.GetComponent<DeviceView>();
                ProjectValidator.CheckDevice(kind, view);
                var collider = copy.AddComponent<BoxCollider>();
                var error = Assert.Throws<System.InvalidOperationException>(() => ProjectValidator.CheckDevice(kind, view));
                StringAssert.Contains(nameof(Collider), error.Message);
                Object.DestroyImmediate(collider);
                using var data = new SerializedObject(view);
                data.FindProperty("markings").GetArrayElementAtIndex(0).objectReferenceValue = null;
                data.ApplyModifiedPropertiesWithoutUndo();
                error = Assert.Throws<System.InvalidOperationException>(() => ProjectValidator.CheckDevice(kind, view));
                StringAssert.Contains("markings[0]", error.Message);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CourseHasThreeBranchesAndFinishIsOnPlaza()
        {
            var map = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectSetup.MapPath);
            Assert.That(map, Is.Not.Null);
            var course = map.GetComponent<RaceCourse>();
            Assert.That(course.GetComponentsInChildren<BoxCollider>().Length, Is.EqualTo(21));
            foreach (var branch in new[] { "03_MintBelt", "04_Stampers", "05_SkyRail" })
                Assert.That(course.transform.Find(branch).GetComponentsInChildren<BoxCollider>().Length,
                    Is.GreaterThanOrEqualTo(3));

            Vector3 finish = SkyFactoryBuilder.Finish + Vector3.up;
            Assert.That(course.ContainsGoal(course.Spawn.position), Is.False);
            Assert.That(course.ContainsGoal(finish), Is.True);
            Assert.That(course.ContainsGoal(finish + Vector3.right * 12), Is.False);
            Assert.That(course.CrossedGoal(finish - Vector3.forward * 3, finish + Vector3.forward * 2), Is.True);
            Assert.That(course.CrossedGoal(finish - Vector3.forward * 4, finish - Vector3.forward * 2), Is.False);
            Assert.That(course.Progress(finish), Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void RunnerPrefabHasNoLocalAuthority()
        {
            var runner = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectSetup.PlayerPath);
            Assert.That(runner, Is.Not.Null);
            Assert.That(runner.GetComponent<PlayerMotor>(), Is.Not.Null);
            Assert.That(runner.GetComponentInChildren<LocalPlayerInput>(), Is.Null);
            Assert.That(runner.GetComponentInChildren<Camera>(), Is.Null);
        }
    }
}
