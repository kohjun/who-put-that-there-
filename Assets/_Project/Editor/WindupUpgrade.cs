using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("WhoPutThatThere.EditorTests")]

namespace WhoPutThatThere.EditorTools
{
    internal static partial class WindupBaker
    {
        private static Mesh[] Parts(WindupSkin s) =>
            new[] { s.eyes[0], s.frame, s.frameFar, s.mark, s.suit, s.suitFar, s.visor };

        private static InvalidDataException Modified(string name) =>
            new InvalidDataException($"수정되었거나 외부에서 참조하는 로봇을 보존했습니다. 확인할 항목은 {name}입니다. {Output}");

        // 이전 모델도 같은 Unity 버전으로 조립한다. 스킨의 자동 경계는 단순한
        // 정점 최솟값·최댓값과 달라서 원본 메시와 같은 방식으로 계산해야 한다.
        internal static void ReadLegacy(WindupSkin skin, List<Object> assets)
        {
            using var stream = File.OpenRead(ProjectSetup.Root + "/Editor/Windup038Gzip.bytes");
            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var bytes = new MemoryStream();
            gzip.CopyTo(bytes);
            ReadGeometry(skin, assets, bytes.ToArray());
        }

        private static bool SameGeometry(Mesh a, Mesh b)
        {
            if (!a.isReadable || a.name != b.name || a.vertexCount != b.vertexCount ||
                a.subMeshCount != 1 || a.GetTopology(0) != MeshTopology.Triangles || a.blendShapeCount != 0 ||
                a.vertexAttributeCount != b.vertexAttributeCount || a.bindposeCount != b.bindposeCount) return false;
            return a.vertices.SequenceEqual(b.vertices) && a.normals.SequenceEqual(b.normals) &&
                a.uv.SequenceEqual(b.uv) && a.triangles.SequenceEqual(b.triangles) &&
                (b.bindposeCount == 0 || a.bindposes.SequenceEqual(b.bindposes) &&
                    a.boneWeights.SequenceEqual(b.boneWeights));
        }

        // 사용자가 직접 지정한 가시 범위는 교체 후에도 유지한다.
        private static bool[] CompareLegacy(Mesh[] meshes)
        {
            var assets = new List<Object>();
            var legacy = ScriptableObject.CreateInstance<WindupSkin>();
            try
            {
                ReadLegacy(legacy, assets);
                var reference = Parts(legacy);
                var customBounds = new bool[meshes.Length];
                for (int i = 0; i < meshes.Length; ++i)
                {
                    var mesh = meshes[i];
                    var stock = reference[i];
                    if (!SameGeometry(mesh, stock)) throw Modified(mesh.name);
                    customBounds[i] = mesh.bounds.center != stock.bounds.center ||
                        mesh.bounds.extents != stock.bounds.extents;
                }
                return customBounds;
            }
            finally
            {
                foreach (var part in assets) Object.DestroyImmediate(part);
                Object.DestroyImmediate(legacy);
            }
        }

        internal static void Upgrade(WindupSkin current, WindupSkin incoming)
        {
            string path = AssetDatabase.GetAssetPath(current);
            if (!current.Ready || string.IsNullOrEmpty(path) || !current.joints.SequenceEqual(incoming.joints) ||
                !current.pivots.SequenceEqual(incoming.pivots)) throw Modified("관절");
            var previous = Parts(current);
            var replacements = Parts(incoming);
            for (int i = 0; i < previous.Length; ++i)
                if (previous[i].name != replacements[i].name || AssetDatabase.GetAssetPath(previous[i]) != path ||
                    !AssetDatabase.IsSubAsset(previous[i])) throw Modified(previous[i].name);

            bool replace = !previous.Zip(replacements, SameGeometry).All(same => same);
            bool[] customBounds = replace ? CompareLegacy(previous) : null;
            var enamel = current.enamel;
            bool changeFinish = AssetDatabase.GetAssetPath(enamel) == path && enamel.name == "Suit" &&
                enamel.shader == Shader.Find("Universal Render Pipeline/Lit") && enamel.GetFloat("_Smoothness") == .64f;
            string oldHash = current.sourceHash;
            // 새 에셋을 만들거나 프리팹을 교체하지 않아도 모든 기존 fileID가 유지된다.
            var backups = new Mesh[previous.Length];
            try
            {
                if (replace)
                {
                    for (int i = 0; i < previous.Length; i++)
                    {
                        backups[i] = Object.Instantiate(previous[i]);
                        backups[i].name = previous[i].name;
                        EditorUtility.CopySerialized(replacements[i], previous[i]);
                        if (customBounds[i]) previous[i].bounds = backups[i].bounds;
                        if (!SameGeometry(previous[i], replacements[i])) throw Modified(previous[i].name + " 복사");
                        EditorUtility.SetDirty(previous[i]);
                    }
                }
                if (changeFinish) enamel.SetFloat("_Smoothness", SuitFinish);
                current.sourceHash = incoming.sourceHash;
                Check(current);
                if (changeFinish) EditorUtility.SetDirty(enamel);
                EditorUtility.SetDirty(current);
                AssetDatabase.SaveAssetIfDirty(current);
            }
            catch
            {
                current.sourceHash = oldHash;
                if (changeFinish) enamel.SetFloat("_Smoothness", .64f);
                for (int i = 0; i < backups.Length; i++)
                    if (backups[i]) EditorUtility.CopySerialized(backups[i], previous[i]);
                throw;
            }
            finally
            {
                foreach (var copy in backups) if (copy) Object.DestroyImmediate(copy);
            }
        }
    }
}
