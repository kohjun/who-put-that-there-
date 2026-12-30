#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WhoPutThatThere.EditorTools;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupUpgradeTests
    {
        private string output;
        private WindupSkin original;

        [SetUp]
        public void CreateLegacyCopy()
        {
            // d5e15b6의 Windup.bytes를 gzip으로 보관했다. 실제 Resources와 프리팹은 수정하지 않는다.
            var assets = new List<Object>();
            original = ScriptableObject.CreateInstance<WindupSkin>();
            original.sourceHash = "0.38";
            WindupBaker.ReadLegacy(original, assets);
            WindupBaker.CreatePaint(original, assets);
            original.enamel.SetFloat("_Smoothness", .64f);
            original.ink.SetFloat("_Smoothness", .17f);
            output = AssetDatabase.GenerateUniqueAssetPath("Assets/WindupUpgradeTest.asset");
            AssetDatabase.CreateAsset(original, output);
            foreach (var part in assets) AssetDatabase.AddObjectToAsset(part, original);
            EditorUtility.SetDirty(original);
            AssetDatabase.SaveAssetIfDirty(original);
            AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceSynchronousImport);
            original = AssetDatabase.LoadAssetAtPath<WindupSkin>(output);
            Assert.AreEqual(5175, original.frame.vertexCount);
        }

        [TearDown]
        public void Cleanup()
        {
            if (!string.IsNullOrEmpty(output)) AssetDatabase.DeleteAsset(output);
        }

        private string[] Identifiers() => AssetDatabase.LoadAllAssetsAtPath(output).Select(part =>
        {
            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(part, out string guid, out long id));
            return $"{part.GetType().Name}/{part.name}/{guid}/{id}";
        }).OrderBy(value => value).ToArray();

        [TestCase(.64f, .42f)]
        [TestCase(.23f, .23f)]
        public void UpgradeKeepsReferencesAndCustomMaterial(float initial, float expected)
        {
            original.enamel.SetFloat("_Smoothness", initial);
            EditorUtility.SetDirty(original.enamel);
            var identifiers = Identifiers();
            var frame = original.frame;
            var skin = WindupBaker.Ensure(output);
            Assert.AreSame(frame, skin.frame);
            Assert.AreNotEqual(5175, skin.frame.vertexCount);
            AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceSynchronousImport);
            skin = WindupBaker.Ensure(output);
            WindupBaker.Check(skin);
            Assert.AreEqual(expected, skin.enamel.GetFloat("_Smoothness"));
            Assert.AreEqual(.17f, skin.ink.GetFloat("_Smoothness"));
            CollectionAssert.AreEqual(identifiers, Identifiers());
        }

        [Test]
        public void UserDefinedVisibilityBoundsSurviveModelChange()
        {
            var custom = new Bounds(new Vector3(1, 2, 3), Vector3.one * 12);
            original.frame.bounds = custom;
            var upgraded = WindupBaker.Ensure(output);
            Assert.AreEqual(custom, upgraded.frame.bounds);
            Assert.AreNotEqual(5175, upgraded.frame.vertexCount);
        }

        [Test]
        public void CustomGeometryIsPreserved()
        {
            var uv = original.visor.uv;
            uv[0] = Vector2.zero;
            original.visor.uv = uv;
            Assert.Throws<InvalidDataException>(() => WindupBaker.Ensure(output));
            Assert.AreEqual(Vector2.zero, original.visor.uv[0]);
            AssertOriginal();
        }

        [Test]
        public void FailedFinalCheckRestoresEveryChangedPart()
        {
            var copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WindupSkin>(WindupBaker.Output));
            try
            {
                copy.sourceHash = "invalid";
                var error = Assert.Throws<InvalidDataException>(() => WindupBaker.Upgrade(original, copy));
                StringAssert.Contains("모델 데이터", error.Message);
                AssertOriginal();
                WindupBaker.Check(WindupBaker.Ensure(output));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        private void AssertOriginal()
        {
            Assert.AreEqual(5175, original.frame.vertexCount);
            Assert.AreEqual(.64f, original.enamel.GetFloat("_Smoothness"));
            Assert.AreEqual("0.38", original.sourceHash);
        }
    }
}
#endif
