using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // WPT1 원본의 근거리 외장에만 봉제선과 축을 덧댄다. 새 렌더러나 뼈대 없이
    // 모든 전시대와 주자가 한 벌을 공유한다. 기준 좌표는 Blender의 바인드 포즈다.
    internal sealed class WindupTrim
    {
        private readonly List<Vector3> points = new(), normals = new();
        private readonly List<Vector2> palette = new();
        private readonly List<BoneWeight> weights = new();
        private readonly List<int> indices = new();

        internal static Mesh Make(WindupSkin skin)
        {
            if (!skin || !skin.Ready) return null;
            var source = skin.frame;
            // 다른 리그·교체 메시·읽기 금지 모델에는 원본의 부품 위치를 가정하지 않는다.
            if (!source.isReadable || source.name != "Frame" || source.vertexCount != 2018 ||
                source.subMeshCount != 1 || source.GetIndexCount(0) != 11052 || source.blendShapeCount != 0 ||
                source.bindposeCount != 15 || skin.joints[2] != "Key" ||
                skin.joints[13] != "LeftBoot" || skin.joints[14] != "RightBoot") return null;
            var trim = new WindupTrim();
            source.GetVertices(trim.points);
            source.GetNormals(trim.normals);
            source.GetUVs(0, trim.palette);
            source.GetTriangles(trim.indices, 0);
            trim.weights.AddRange(source.boneWeights);
            if (trim.normals.Count != source.vertexCount || trim.palette.Count != source.vertexCount ||
                trim.weights.Count != source.vertexCount) return null;
            trim.RoundLimbs(skin.pivots);
            trim.Detail(skin.pivots);
            var mesh = new Mesh
            {
                name = "WindupTrim",
                hideFlags = HideFlags.HideAndDontSave,
                bindposes = source.bindposes
            };
            mesh.SetVertices(trim.points);
            mesh.SetNormals(trim.normals);
            mesh.SetUVs(0, trim.palette);
            mesh.SetTriangles(trim.indices, 0);
            mesh.boneWeights = trim.weights.ToArray();
            return mesh;
        }

        // 장갑과 신발 코만 부풀린다. 밑창·발목·손목과 접하는 부분은 원형을 유지한다.
        private void RoundLimbs(Vector3[] joint)
        {
            for (int i = 0; i < points.Count; i++)
            {
                int bone = weights[i].boneIndex0;
                bool hand = bone == 9 || bone == 10;
                if (!hand && bone != 13 && bone != 14) continue;
                var p = points[i];
                var n = normals[i];
                var local = p - joint[bone];
                var center = joint[bone] + (hand ? new Vector3(0, -.0957f, 0) : new Vector3(0, -.125f, .066f));
                var radii = hand ? new Vector3(.164f, .166f, .162f) : new Vector3(.144f, .154f, .216f);
                float gain = hand ? Mathf.InverseLerp(.01f, -.085f, local.y) :
                    Mathf.InverseLerp(-.20f, -.135f, local.y) * Mathf.InverseLerp(-.10f, .08f, local.z);
                WindupShell.Round(ref p, ref n, center, radii, Mathf.SmoothStep(0, 1, gain));
                points[i] = p;
                normals[i] = n;
            }
        }

        private void Detail(Vector3[] joint)
        {
            // 발바닥 최저점은 기존 Sole과 같은 높이로 남긴다. 장갑의 접힘선은 손목에 고정한다.
            for (int side = 0; side < 2; side++)
            {
                int boot = 13 + side, hand = 9 + side;
                var sole = joint[boot] + new Vector3(0, -.228f, .066f);
                Cap(boot, 0, sole, Quaternion.identity, .087f, .033f, new Vector2(.048f, .112f));
                Cap(hand, 0, joint[hand] + Vector3.up * .023f, Quaternion.identity, .115f, .024f);
                Cap(hand, 3, joint[hand] + Vector3.up * .036f, Quaternion.identity, .116f, .009f);
            }
            // 뒤쪽 키의 회전자와 작업복 고정축은 서로 다른 관절에 속한다.
            var back = Quaternion.Euler(-90, 0, 0);
            Cap(0, 4, joint[2] + Vector3.forward * .179f, back, .116f, .031f);
            Cap(0, 3, joint[2] + Vector3.forward * .146f, back, .09f, .019f);
            Cap(2, 3, joint[2] + Vector3.back * .031f, back, .082f, .023f);
            Cap(2, 0, joint[2] + Vector3.back * .055f, back, .049f, .009f);
        }

        // 평평한 밑창과 원형 소켓 모두 같은 단면을 회전한다. 모서리는 둥글고 상·하면은 평평하다.
        private void Cap(int bone, int paint, Vector3 center, Quaternion turn, float radius, float height,
            Vector2 inset = default)
        {
            const int sides = 16;
            float bevel = Mathf.Min(height * .64f, radius * .2f);
            int start = points.Count;
            Add(Vector3.down * height, Vector3.down);
            Add(Vector3.up * height, Vector3.up);
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + .5f) * (Mathf.PI * 2 / sides);
                var normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var outer = normal * radius +
                    new Vector3(Mathf.Sign(normal.x) * inset.x, 0, Mathf.Sign(normal.z) * inset.y);
                var inner = outer - normal * bevel;
                int a = points.Count, b = i == sides - 1 ? start + 2 : a + 4;
                Add(inner - Vector3.up * height, Vector3.down);
                Add(outer - Vector3.up * (height - bevel), normal);
                Add(outer + Vector3.up * (height - bevel), normal);
                Add(inner + Vector3.up * height, Vector3.up);
                Face(start, a, b);
                Face(start + 1, b + 3, a + 3);
                for (int ring = 0; ring < 3; ring++)
                {
                    Face(a + ring, a + ring + 1, b + ring);
                    Face(b + ring, a + ring + 1, b + ring + 1);
                }
            }

            void Add(Vector3 position, Vector3 normal)
            {
                points.Add(center + turn * position);
                normals.Add(turn * normal);
                palette.Add(new Vector2((paint + .5f) / 16, .5f));
                weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1 });
            }
        }

        private void Face(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
    }
}
