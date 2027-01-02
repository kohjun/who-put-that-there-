#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupFinishTests
    {
        private const string Prefab = "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab";

        [TestCase("WindupFinish")]
        [TestCase("WindupShade")]
        public void CoatingsHaveTheirForwardPassAndImportWithoutErrors(string name)
        {
            var shader = Resources.Load<Shader>("VFX/" + name);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var paint = new Material(shader);
            try
            {
                Assert.GreaterOrEqual(paint.FindPass(name), 0);
                if (name == "WindupFinish")
                    foreach (var pass in new[] { "ShadowCaster", "DepthOnly", "DepthNormals" })
                        Assert.GreaterOrEqual(paint.FindPass(pass), 0, pass);
            }
            finally { Object.Destroy(paint); }
        }

        [Test]
        public void PaletteSurvivesKeywordReimportWithoutReplacingCustomTextures()
        {
            var skin = Resources.Load<WindupSkin>(WindupSkin.Resource);
            var source = new Material(skin.paint) { name = skin.paint.name };
            var shader = Resources.Load<Shader>("VFX/WindupFinish");
            Material finish = null, custom = null;
            try
            {
                source.DisableKeyword("_METALLICSPECGLOSSMAP");
                source.DisableKeyword("_EMISSION");
                finish = WindupInk.Coating(shader, source, true);
                Assert.IsTrue(finish, $"기본 도료 {source.name}, {source.GetTexture("_BaseMap")?.name}");
                Assert.IsTrue(finish.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
                Assert.AreSame(skin.paint.GetTexture("_EmissionMap"), finish.GetTexture("_EmissionMap"));
                source.SetTexture("_BaseMap", Texture2D.whiteTexture);
                custom = WindupInk.Coating(shader, source, true);
                Assert.IsNull(custom);
            }
            finally
            {
                Object.Destroy(custom);
                Object.Destroy(finish);
                Object.Destroy(source);
            }
        }

        [Test]
        public void LobbyCloneAndBothLevelsKeepTintsAndReleaseOnlyTheirOwnCoating()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            var skin = prefab.GetComponentInChildren<WindupRig>(true).Skin;
            var root = Object.Instantiate(prefab);
            var runner = root.GetComponentInChildren<RunnerVisual>();
            var preview = Object.Instantiate(runner);
            var custom = new Material(skin.paint) { name = "UserColor" };
            try
            {
                Showroom.PrepareRobot(preview);
                runner.SetTint(Color.cyan);
                preview.SetTint(Color.red);
                var first = runner.GetComponent<LODGroup>().GetLODs();
                var second = preview.GetComponent<LODGroup>().GetLODs();
                var visor = preview.transform.Find("Head/Visor").GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();
                bool enhanced = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !VisualBudget.Economy;
                string expected = enhanced ? "WhoPutThatThere/WindupFinish" : "Universal Render Pipeline/Lit";
                Assert.AreEqual(expected, visor.sharedMaterial.shader.name, $"바이저 {visor.sharedMaterial.name}, " +
                    $"주행 {first[0].renderers[0].sharedMaterial.name}, 작업복 {second[0].renderers[1].sharedMaterial.name}, " +
                    $"API {SystemInfo.graphicsDeviceType}, 지원 {Resources.Load<Shader>("VFX/WindupFinish").isSupported}");
                Assert.AreEqual("Universal Render Pipeline/Lit", skin.paint.shader.name);
                Assert.AreEqual("Universal Render Pipeline/Lit", skin.enamel.shader.name);
                for (int i = 0; i < 2; ++i)
                {
                    var body = first[i].renderers[0].sharedMaterial;
                    Assert.AreSame(body, visor.sharedMaterial);
                    foreach (string slot in new[] { "_BaseMap", "_MetallicGlossMap", "_EmissionMap" })
                        Assert.AreSame(skin.paint.GetTexture(slot), body.GetTexture(slot));
                    var suit = first[i].renderers[1];
                    Assert.AreEqual(expected, suit.sharedMaterial.shader.name, $"작업복 {i}, {suit.sharedMaterial.name}");
                    Assert.AreSame(suit.sharedMaterial, second[i].renderers[1].sharedMaterial);
                    suit.GetPropertyBlock(block);
                    Assert.AreEqual(Color.cyan, block.GetColor("_BaseColor"));
                    second[i].renderers[1].GetPropertyBlock(block);
                    Assert.AreEqual(Color.red, block.GetColor("_BaseColor"));
                }
                visor.sharedMaterial = custom;
                using (var budget = new VisualBudget())
                {
                    budget.Apply(true);
                    Assert.AreSame(custom, visor.sharedMaterial);
                    if (VisualBudget.Economy)
                    {
                        Assert.AreSame(skin.paint, first[0].renderers[0].sharedMaterial);
                        Assert.AreSame(skin.enamel, second[0].renderers[1].sharedMaterial);
                    }
                }
                root.SetActive(false);
                Assert.AreSame(skin.paint, first[0].renderers[0].sharedMaterial);
                Assert.AreEqual(expected, second[1].renderers[1].sharedMaterial.shader.name, "절약 모드 종료 후 원거리 작업복");
                Assert.AreSame(custom, visor.sharedMaterial);
                preview.gameObject.SetActive(false);
                Assert.AreSame(custom, visor.sharedMaterial);
                Assert.AreSame(skin.enamel, second[0].renderers[1].sharedMaterial);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(preview.gameObject);
                Object.Destroy(custom);
            }
        }

        [Test]
        public void RaisedBootLosesContactIndependentlyOnASlope()
        {
            var boot = new GameObject("Foot");
            try
            {
                Vector3 surface = new Vector3(40, 70, -6);
                Vector3 normal = new Vector3(0, .8f, .6f);
                boot.transform.position = surface + Vector3.right * .15f + normal * .02f;
                var low = RunnerShade.Contact(boot.transform, surface, normal);
                Assert.AreEqual(1, low.w);
                boot.transform.position += normal * .10f;
                var up = RunnerShade.Contact(boot.transform, surface, normal);
                Assert.That(up.w, Is.InRange(.4f, .8f));
                boot.transform.position += normal * .18f;
                Assert.AreEqual(0, RunnerShade.Contact(boot.transform, surface, normal).w);
                Assert.AreEqual(0, RunnerShade.Contact(null, surface, normal).w);
            }
            finally { Object.Destroy(boot); }
        }

        [Test]
        public void SoleContactsAreWrittenIntoOneClippedShadowMesh()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || VisualBudget.Economy) return;
            var stage = new GameObject("SoleContact");
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), stage.transform);
            try
            {
                var at = new Vector3(501, 250, 523);
                var deck = new GameObject("SoleDeck");
                deck.transform.SetParent(stage.transform);
                deck.transform.position = at - Vector3.up * .25f;
                deck.AddComponent<BoxCollider>().size = new Vector3(3, .5f, 3);
                root.GetComponent<CharacterController>().enabled = false;
                root.transform.position = at;
                var rig = root.GetComponentInChildren<WindupRig>();
                rig.LeftSole.position = at + Vector3.left * .14f;
                rig.RightSole.position = at + Vector3.right * .14f + Vector3.up * .37f;
                Physics.SyncTransforms();
                using var shade = new RunnerShade(stage.transform);
                shade.Tick(root.GetComponent<PlayerMotor>(), null, null);
                var mesh = stage.transform.Find("SoleShades").GetComponent<MeshFilter>().sharedMesh;
                var uv = new List<Vector3>();
                mesh.GetUVs(0, uv);
                Assert.AreEqual(mesh.vertexCount, uv.Count);
                Assert.AreEqual(1, uv[0].z);
                mesh.GetUVs(1, uv);
                Assert.AreEqual(mesh.vertexCount, uv.Count);
                Assert.AreEqual(0, uv[0].z);
                using var budget = new VisualBudget();
                budget.Apply(true);
                shade.Tick(root.GetComponent<PlayerMotor>(), null, null);
                var empty = new List<Vector4>();
                for (int channel = 0; channel < 3; channel++)
                {
                    mesh.GetUVs(channel, empty);
                    Assert.AreEqual(mesh.vertexCount, empty.Count);
                    foreach (var sample in empty) Assert.AreEqual(Vector4.zero, sample);
                }
                budget.Apply(false);
                shade.Tick(root.GetComponent<PlayerMotor>(), null, null);
                mesh.GetUVs(0, uv);
                Assert.AreEqual(1, uv[0].z);
            }
            finally { Object.Destroy(stage); }
        }
    }
}
#endif
