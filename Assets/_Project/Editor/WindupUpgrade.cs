using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("WhoPutThatThere.EditorTests")]

namespace WhoPutThatThere.EditorTools
{
    internal static partial class WindupBaker
    {
        // 0.38 Windup.bytes에서 바뀐 일곱 부품만 대상으로 한다. 임포터 의존성 해시는
        // 프로젝트마다 다를 수 있으므로 실제 버텍스, UV, 스키닝과 인덱스를 대조한다.
        private const string Stock038 = "069af4277238be2ef95fffe858f63feeb9dd07edb24e894d933cb6f8ec8004ad";
        private static Mesh[] Parts(WindupSkin s) =>
            new[] { s.eyes[0], s.frame, s.frameFar, s.mark, s.suit, s.suitFar, s.visor };

        private static InvalidDataException Modified(string name) =>
            new InvalidDataException($"사용자 수정 또는 외부 참조가 있는 태엽 모델을 보존했습니다. {name}을 확인하세요. {Output}");

        private static string Geometry(Mesh[] parts, WindupSkin skin)
        {
            using var buffer = new MemoryStream();
            using var writer = new BinaryWriter(buffer);
            void Number(float value) => writer.Write(value == 0 ? 0f : value);
            void Point(Vector3 value) { Number(value.x); Number(value.y); Number(value.z); }

            foreach (var mesh in parts)
            {
                bool rigged = mesh == skin.frame || mesh == skin.frameFar || mesh == skin.suit || mesh == skin.suitFar;
                if (!mesh.isReadable || mesh.subMeshCount != 1 || mesh.blendShapeCount != 0 ||
                    mesh.GetTopology(0) != MeshTopology.Triangles || mesh.vertexCount > ushort.MaxValue ||
                    mesh.vertexAttributeCount != (rigged ? 5 : 3) || mesh.bindposeCount != (rigged ? 15 : 0))
                    throw Modified($"{mesh.name} 구조 (속성 {mesh.vertexAttributeCount}, 바인드 {mesh.bindposeCount}, 서브메시 {mesh.subMeshCount})");
                var points = mesh.vertices;
                var normals = mesh.normals;
                var uv = mesh.uv;
                var indices = mesh.triangles;
                var weights = rigged ? mesh.boneWeights : null;
                var poses = mesh.bindposes;
                if (points.Length == 0 || normals.Length != points.Length || uv.Length != points.Length ||
                    rigged && weights.Length != points.Length) throw Modified(mesh.name);
                for (int i = 0; i < poses.Length; ++i)
                    if (!poses[i].Equals(Matrix4x4.Translate(-skin.pivots[i]))) throw Modified(mesh.name + " 관절 " + i);

                writer.Write(System.Text.Encoding.ASCII.GetBytes(mesh.name.PadRight(16, '\0')));
                writer.Write(points.Length);
                writer.Write(indices.Length);
                var min = points[0];
                var max = min;
                for (int i = 0; i < points.Length; i++)
                {
                    min = Vector3.Min(min, points[i]);
                    max = Vector3.Max(max, points[i]);
                    Point(points[i]);
                    Point(normals[i]);
                    Number(uv[i].x);
                    Number(uv[i].y);
                    if (!rigged) continue;
                    var weight = weights[i];
                    if (weight.weight0 != 1 || weight.weight1 != 0 || weight.weight2 != 0 || weight.weight3 != 0 ||
                        (uint)weight.boneIndex0 >= poses.Length) throw Modified(mesh.name);
                    writer.Write((byte)weight.boneIndex0);
                }
                if (min != mesh.bounds.min || max != mesh.bounds.max) throw Modified(mesh.name + " 경계");

                foreach (int index in indices) writer.Write(checked((ushort)index));
            }
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(buffer.ToArray())).Replace("-", "").ToLowerInvariant();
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

            string original = Geometry(previous, current);
            string updated = Geometry(replacements, incoming);
            if (original != Stock038 && original != updated) throw Modified("메시 지문 " + original);
            var enamel = current.enamel;
            bool changeFinish = AssetDatabase.GetAssetPath(enamel) == path && enamel.name == "Suit" &&
                enamel.shader == Shader.Find("Universal Render Pipeline/Lit") && enamel.GetFloat("_Smoothness") == .64f;
            string oldHash = current.sourceHash;
            // 새 에셋을 만들거나 프리팹을 교체하지 않아도 모든 기존 fileID가 유지된다.
            var backups = new Mesh[previous.Length];
            try
            {
                if (original != updated)
                {
                    for (int i = 0; i < previous.Length; i++)
                    {
                        backups[i] = Object.Instantiate(previous[i]);
                        backups[i].name = previous[i].name;
                        EditorUtility.CopySerialized(replacements[i], previous[i]);
                        EditorUtility.SetDirty(previous[i]);
                    }
                    if (Geometry(previous, current) != updated) throw Modified("메시 복사");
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
