using UnityEngine;

namespace WhoPutThatThere
{
    // WPT1의 머리와 몸통을 초타원체로 둥글게 다듬는다. 바인드 자세에서 한 번만
    // 처리하므로 본 애니메이션, 깊이 패스, 외곽선, 그림자가 모두 같은 곡면을 쓴다.
    internal static class WindupShell
    {
        internal static Mesh Make(WindupSkin skin, bool far)
        {
            if (!skin || !skin.Ready || skin.joints[0] != "Body" || skin.joints[1] != "Head") return null;
            var source = far ? skin.suitFar : skin.suit;
            if (!source.isReadable || source.name != (far ? "SuitFar" : "Suit") ||
                source.vertexCount != (far ? 240 : 640) || source.subMeshCount != 1 ||
                source.GetIndexCount(0) != (far ? 1128 : 3528) || source.blendShapeCount != 0 ||
                source.bindposeCount != 15 || source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1) ||
                source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2) ||
                source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent))
                return null;

            var points = source.vertices;
            var normals = source.normals;
            var weights = source.boneWeights;
            if (weights.Length != points.Length || normals.Length != points.Length) return null;
            // 외피 성형선의 높이와 깊이는 관절이 움직이기 전 좌표로 보관한다.
            // 머리는 x가 2~4, 몸통은 0이다. 원본 팔레트와 거리별 스킨 가중치를 유지한다.
            var shell = new Vector2[points.Length];
            var pattern = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                int bone = weights[i].boneIndex0;
                if (weights[i].weight0 != 1 || (bone != 1 && bone != 0)) return null;
                // 얼굴 유리와 가슴 배지가 붙는 앞쪽은 원래 곡면으로 이어진다.
                var p = points[i];
                bool head = bone == 1;
                var center = head ? new Vector3(0, .34762f, -.04154f) : new Vector3(0, -.2642f, .0224f);
                var radii = head ? new Vector3(.569f, .439f, .465f) : new Vector3(.347f, .278f, .299f);
                float blend = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0, head ? .338f : .244f, p.z));
                Round(ref p, ref normals[i], center, radii, blend);
                if (head) shell[i] = new Vector2(3 + (p.y - center.y) / radii.y, (p.z - center.z) / radii.z);
                else
                {
                    // 허리 아래에서 외장이 넓어지며 발등으로 이어진다. 앞의 배지 접점은 고정하고
                    // 가로 배율의 높이·깊이 기울기까지 법선에 반영한다.
                    float z = Mathf.Clamp01(p.z / .244f);
                    float slope = -.31f * blend;
                    float depth = .31f * (p.y - center.y) * 6 * z * (1 - z) / .244f;
                    float scale = 1 + slope * (p.y - center.y);
                    var n = normals[i];
                    n.x /= scale;
                    n.y -= slope * p.x * n.x;
                    n.z -= depth * p.x * n.x;
                    normals[i] = n.normalized;
                    p.x *= scale;
                }
                pattern[i] = new Vector2(p.x, p.y);
                points[i] = p;
            }
            var mesh = Object.Instantiate(source);
            mesh.name = far ? "WindupShellFar" : "WindupShell";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.uv2 = shell;
            mesh.uv3 = pattern;
            mesh.RecalculateBounds();
            return mesh;
        }

        // 지수 2.5의 등위면과 그 기울기. 원본의 분리된 면 경계도 같은 법선을 받는다.
        internal static void Round(ref Vector3 point, ref Vector3 normal, Vector3 center, Vector3 radii, float blend)
        {
            if (blend <= 0) return;
            Vector3 delta = point - center;
            Vector3 q = new(delta.x / radii.x, delta.y / radii.y, delta.z / radii.z);
            Vector3 g = new(q.x * Mathf.Sqrt(Mathf.Abs(q.x)), q.y * Mathf.Sqrt(Mathf.Abs(q.y)),
                q.z * Mathf.Sqrt(Mathf.Abs(q.z)));
            float sum = Vector3.Dot(q, g);
            if (sum < 1e-6f) return;
            point = Vector3.Lerp(point, center + delta * Mathf.Pow(sum, -.4f), blend);
            Vector3 slope = new(g.x / radii.x, g.y / radii.y, g.z / radii.z);
            normal = Vector3.Lerp(normal, slope.normalized, blend).normalized;
        }
    }
}
