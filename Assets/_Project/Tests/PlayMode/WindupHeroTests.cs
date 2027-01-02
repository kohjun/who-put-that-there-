#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupHeroTests
    {
        private const string Prefab = "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab";

        [Test]
        public void BothLodsFitActualBakedSkinAndCarryWeightsAndOcclusion()
        {
            var skin = Resources.Load<WindupSkin>(WindupSkin.Resource);
            var asset = Resources.Load<TextAsset>(WindupHero.Resource);
            Assert.IsTrue(asset);
            Assert.IsTrue(WindupHero.Standard(skin), "Setup이 만든 기존 15본 스킨과 대조하세요.");
            var meshes = WindupHero.Read(skin, asset.bytes);
            Assert.IsNotNull(meshes);
            try
            {
                Assert.AreEqual(5, meshes.Length);
                foreach (var mesh in meshes)
                {
                    Assert.AreEqual(mesh.vertexCount, mesh.uv4.Length);
                    Assert.IsTrue(System.Array.Exists(mesh.uv4, p => p.x > .2f));
                    Assert.AreEqual(1, mesh.subMeshCount);
                }
                for (int i = 0; i < 4; i += 2)
                {
                    var frame = meshes[i];
                    var suit = meshes[i + 1];
                    CollectionAssert.AreEqual(skin.frame.bindposes, frame.bindposes);
                    CollectionAssert.AreEqual(skin.suit.bindposes, suit.bindposes);
                    var pairs = new int[7];
                    foreach (var w in frame.boneWeights)
                    {
                        if (w.weight1 <= 0) continue;
                        int upper = Mathf.Min(w.boneIndex0, w.boneIndex1);
                        ++pairs[upper];
                        Assert.That(w.weight0 + w.weight1, Is.EqualTo(1).Within(.0001f));
                        Assert.GreaterOrEqual(w.weight0, w.weight1);
                    }
                    for (int j = 3; j <= 6; ++j) Assert.GreaterOrEqual(pairs[j], 15);
                    var vertices = suit.vertices;
                    var joins = suit.uv2;
                    var pattern = suit.uv3;
                    var weights = suit.boneWeights;
                    for (int j = 0; j < vertices.Length; ++j)
                    {
                        Assert.AreEqual((Vector2)vertices[j], pattern[j]);
                        if (weights[j].boneIndex0 == 0) Assert.AreEqual(Vector2.zero, joins[j]);
                        else
                        {
                            Assert.That((joins[j].x - 3) * .439f + .34762f, Is.EqualTo(vertices[j].y).Within(.0001f));
                            Assert.That(joins[j].y * .465f - .04154f, Is.EqualTo(vertices[j].z).Within(.0001f));
                        }
                    }
                }
                Assert.AreEqual(0, meshes[4].bindposeCount);
                Assert.That(meshes[4].bounds.max.z, Is.LessThan(.44814f));
            }
            finally { foreach (var mesh in meshes) Object.Destroy(mesh); }
        }

        [Test]
        public void RejectsMalformedAttachmentsAndPreservesHandEditedGeometry()
        {
            var skin = Object.Instantiate(Resources.Load<WindupSkin>(WindupSkin.Resource));
            var frame = Object.Instantiate(skin.frame);
            frame.name = skin.frame.name;
            skin.frame = frame;
            var bytes = Resources.Load<TextAsset>(WindupHero.Resource).bytes;
            try
            {
                Assert.IsTrue(WindupHero.Standard(skin));
                var uv = frame.uv;
                uv[0].y = .25f;
                frame.uv = uv;
                Assert.IsFalse(WindupHero.Standard(skin));
                uv[0].y = .5f;
                frame.uv = uv;
                var normals = frame.normals;
                normals[1] *= -1;
                frame.normals = normals;
                Assert.IsFalse(WindupHero.Standard(skin));
                normals[1] *= -1;
                frame.normals = normals;
                var faces = frame.triangles;
                (faces[0], faces[1]) = (faces[1], faces[0]);
                frame.triangles = faces;
                Assert.IsFalse(WindupHero.Standard(skin));
                (faces[0], faces[1]) = (faces[1], faces[0]);
                frame.triangles = faces;
                var bind = frame.bindposes;
                var first = bind[0];
                bind[0] = Matrix4x4.Translate(Vector3.up);
                frame.bindposes = bind;
                Assert.IsFalse(WindupHero.Standard(skin));
                bind[0] = first;
                frame.bindposes = bind;
                Assert.IsTrue(WindupHero.Standard(skin));
                var points = frame.vertices;
                points[2] += .01f * Vector3.right;
                frame.vertices = points;
                Assert.IsFalse(WindupHero.Standard(skin));
                var truncated = new byte[bytes.Length - 1];
                System.Array.Copy(bytes, truncated, truncated.Length);
                Assert.IsNull(WindupHero.Read(skin, truncated));
                const int firstWeight = 12 + 15 * 28 + 24 + 24 + 3;
                bytes[firstWeight] = 250;
                Assert.IsNull(WindupHero.Read(skin, bytes));
                bytes[0] = 0;
                Assert.IsNull(WindupHero.Read(skin, bytes));
            }
            finally
            {
                Object.Destroy(frame);
                Object.Destroy(skin);
            }
        }

        [Test]
        public void RunnerRestoresTheOriginalVisorAndKeepsUserMeshesOnQualityChanges()
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            try
            {
                var rig = root.GetComponentInChildren<WindupRig>();
                var skin = rig.Skin;
                var visor = rig.transform.Find("Head/Visor").GetComponent<MeshFilter>();
                bool enhanced = !VisualBudget.Economy && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
                Assert.AreEqual(enhanced, rig.HeroGloves);
                Assert.IsTrue(WindupInk.StockVisor(visor.sharedMesh, skin));
                if (enhanced)
                {
                    Assert.AreNotSame(skin.visor, visor.sharedMesh);
                    foreach (var lod in rig.GetComponent<LODGroup>().GetLODs())
                        foreach (SkinnedMeshRenderer part in lod.renderers)
                            Assert.That(part.sharedMesh.name, Does.StartWith(WindupHero.Resource));
                }
                using (var budget = new VisualBudget())
                {
                    budget.Apply(true);
                    if (VisualBudget.Economy)
                    {
                        Assert.IsFalse(rig.HeroGloves);
                        Assert.AreSame(skin.visor, visor.sharedMesh);
                    }
                }
                Assert.AreEqual(enhanced, rig.HeroGloves);
                root.SetActive(false);
                Assert.AreSame(skin.visor, visor.sharedMesh);
                visor.sharedMesh = skin.mark;
                root.SetActive(true);
                Assert.AreSame(skin.mark, visor.sharedMesh);
                Assert.IsFalse(WindupInk.StockVisor(visor.sharedMesh, skin));
            }
            finally { Object.Destroy(root); }
        }
    }
}
#endif
