using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // WPT1의 얼굴 받침·목·회전축과 바인드 포즈를 보존한다. 팔꿈치와 무릎은
    // 두 본으로 잇고, 축과 신발 같은 단단한 부품은 하나의 본에만 고정한다.
    internal sealed class WindupTrim
    {
        private const int Ink = 0, Gold = 1, Cream = 2, Brass = 3, Rubber = 4;
        private readonly List<Vector3> points = new(), normals = new();
        private readonly List<Vector2> palette = new();
        private readonly List<BoneWeight> weights = new();
        private readonly List<int> indices = new();
        private readonly bool far;

        private WindupTrim(bool far) => this.far = far;

        internal static Mesh Make(WindupSkin skin, bool far = false)
        {
            if (!skin || !skin.Ready) return null;
            var source = far ? skin.frameFar : skin.frame;
            // 사용자 모델에는 정점 순서나 관절 배치를 가정하지 않는다.
            if (!source.isReadable || source.name != (far ? "FrameFar" : "Frame") ||
                source.vertexCount != (far ? 856 : 2018) || source.subMeshCount != 1 ||
                source.GetIndexCount(0) != (far ? 4080 : 11052) || source.blendShapeCount != 0 ||
                source.bindposeCount != 15 || skin.joints[2] != "Key" ||
                skin.joints[13] != "LeftBoot" || skin.joints[14] != "RightBoot" ||
                source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1) ||
                source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) return null;
            var trim = new WindupTrim(far);
            if (!trim.CopyRigid(source, skin.pivots[2])) return null;
            trim.Tailor(skin.pivots);
            var mesh = new Mesh
            {
                name = far ? "WindupTrimFar" : "WindupTrim",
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

        private bool CopyRigid(Mesh source, Vector3 key)
        {
            var positions = source.vertices;
            var slopes = source.normals;
            var uv = source.uv;
            var binding = source.boneWeights;
            if (slopes.Length != positions.Length || uv.Length != positions.Length ||
                binding.Length != positions.Length) return false;
            // Unity의 정점 캐시 최적화가 순서를 바꿔도 본 번호로 부품을 찾는다.
            int[] map = new int[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                int bone = binding[i].boneIndex0;
                if (binding[i].weight0 != 1 || (uint)bone >= 15) return false;
                map[i] = -1;
                if (bone > 2) continue;
                map[i] = points.Count;
                var p = positions[i];
                var n = slopes[i];
                if (bone == 2)
                {
                    // 뒤에서 보이는 태엽을 양옆으로 더 넓힌다. 머리가 숙여져도 닿지 않게
                    // 축을 따라 뒤로 빼고 비균일 배율의 역전치로 법선을 보정한다.
                    p = key + Vector3.Scale(p - key, new Vector3(1.42f, 1.31f, 1.34f)) + Vector3.back * .051f;
                    n = new Vector3(n.x / 1.42f, n.y / 1.31f, n.z / 1.34f).normalized;
                }
                points.Add(p);
                normals.Add(n);
                palette.Add(uv[i]);
                weights.Add(binding[i]);
            }
            if (points.Count != (far ? 382 : 902)) return false;
            var faces = source.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = map[faces[i]], b = map[faces[i + 1]], c = map[faces[i + 2]];
                if (a >= 0 && b >= 0 && c >= 0) Face(a, b, c);
                else if (a >= 0 || b >= 0 || c >= 0) return false;
            }
            return true;
        }

        private void Tailor(Vector3[] joint)
        {
            var back = Vector3.back;
            Cap(0, Rubber, joint[2] + Vector3.forward * .18f, back, .124f, .037f);
            if (!far) Cap(0, Brass, joint[2] + Vector3.forward * .139f, back, .096f, .021f);
            Cap(2, Brass, joint[2] + back * .045f, back, .09f, .066f);
            Cap(2, Ink, joint[2] + back * .111f, back, .064f, .016f);
            if (!far) Cap(2, Gold, joint[2] + back * .128f, back, .034f, .008f);

            for (int i = 0; i < 2; i++)
            {
                var outwards = i == 0 ? Vector3.left : Vector3.right;
                // 측면의 완충 고리는 헤드셋의 컵보다 안쪽에 놓는다.
                var socket = joint[1] + Vector3.up * .008f + Vector3.forward * .011f;
                Cap(1, Ink, socket + outwards * .545f, outwards, .149f, .049f);
                Cap(1, Cream, socket + outwards * .591f, outwards, .128f, .043f);
                if (!far) Cap(1, Brass, socket + outwards * .632f, outwards, .068f, .014f);
                Sleeve(joint, i);
                Mitten(9 + i, joint[9 + i], outwards);
                Boot(13 + i, joint[13 + i]);
            }
        }

        private void Sleeve(Vector3[] joint, int i)
        {
            // 접힘 안쪽의 반지름을 손목·발목보다 작게 잡아 80도 근처에서도 면이 뒤집히지 않는다.
            // 관절 안팎의 경사와 굵기를 단면으로 잡고 양 끝은 위팔과 아래팔에 각각 고정한다.
            Lathe(3 + i, 7 + i, Ink, joint[7 + i], Vector3.up, 12, false,
                new(-.121f, .064f, weight: 1), new(-.100f, .098f, weight: 1),
                new(-.061f, .104f, weight: .8f), new(-.025f, .099f, weight: .62f),
                new(.012f, .098f, weight: .44f), new(.062f, .104f, weight: .19f),
                new(.100f, .115f), new(.149f, .118f), new(.196f, .095f), new(.228f, .042f));
            Lathe(5 + i, 11 + i, Ink, joint[11 + i], Vector3.up, 10, false,
                new(-.107f, .061f, weight: 1), new(-.088f, .083f, weight: 1),
                new(-.045f, .079f, weight: .76f), new(0, .076f, weight: .5f),
                new(.045f, .079f, weight: .24f), new(.088f, .088f), new(.127f, .054f));
        }

        private void Mitten(int hand, Vector3 pivot, Vector3 outwards)
        {
            // 손등을 손목 쪽으로 좁히고 엄지만 안쪽과 앞쪽으로 돌려 붙인다.
            Cap(hand, Ink, pivot + Vector3.up * .015f, Vector3.up, .128f, .037f);
            if (!far) Cap(hand, Brass, pivot + Vector3.up * .033f, Vector3.up, .131f, .013f);
            Lathe(hand, hand, Cream, pivot, Vector3.up, 14, true,
                new(-.264f, .048f, .061f, .027f), new(-.251f, .094f, .107f, .024f),
                new(-.219f, .133f, .136f, .018f), new(-.154f, .152f, .15f, .009f),
                new(-.082f, .154f, .146f), new(-.038f, .143f, .137f),
                new(-.007f, .122f), new(.012f, .089f));
            var thumb = pivot + Vector3.forward * .129f - Vector3.up * .084f - outwards * .076f;
            Lathe(hand, hand, Cream, thumb, new Vector3(-outwards.x * .32f, .72f, .616f).normalized, 10, false,
                new(-.099f, .05f), new(-.048f, .078f), new(.005f, .075f),
                new(.044f, .063f), new(.067f, .044f), new(.078f, .02f));
        }

        private void Boot(int boot, Vector3 pivot)
        {
            // 발등은 낮추고 앞코는 위로 말아 올린다. 바닥 기준은 기존 Sole 접점의 -.2625m다.
            Lathe(boot, boot, Cream, pivot, Vector3.up, 14, true,
                new(-.217f, .118f, .184f, .073f), new(-.185f, .138f, .212f, .077f),
                new(-.136f, .139f, .214f, .078f), new(-.094f, .134f, .198f, .065f),
                new(-.066f, .126f, .157f, .036f), new(-.037f, .119f, .123f, .016f),
                new(.006f, .109f, .101f), new(.024f, .077f, .077f));
            Lathe(boot, boot, Ink, pivot, Vector3.up, 14, true,
                new(-.261f, .12f, .182f, .066f), new(-.247f, .138f, .207f, .073f),
                new(-.210f, .139f, .212f, .076f), new(-.193f, .127f, .20f, .076f));
            if (!far)
                Lathe(boot, boot, Gold, pivot, Vector3.up, 14, true,
                    new(-.219f, .133f, .207f, .075f), new(-.211f, .14f, .214f, .076f),
                    new(-.196f, .14f, .215f, .076f), new(-.19f, .133f, .207f, .076f));
        }

        private void Cap(int bone, int paint, Vector3 center, Vector3 axis, float radius, float half)
        {
            float bevel = Mathf.Min(half * .62f, radius * .23f);
            Lathe(bone, bone, paint, center, axis, radius >= .138f ? 12 : radius > .105f ? 10 : 8, false,
                new(-half, radius - bevel), new(-half + bevel, radius),
                new(half - bevel, radius), new(half, radius - bevel));
        }

        private readonly struct Section
        {
            internal readonly float Y, X, Z, Offset, Weight;

            internal Section(float y, float x, float z = 0, float offset = 0, float weight = 0)
            {
                Y = y;
                X = x;
                Z = z == 0 ? x : z;
                Offset = offset;
                Weight = weight;
            }
        }

        // 같은 단면의 거리별 표본 수만 바꾼다. 봉제선과 굽, 엄지의 위치는 유지한다.
        private void Lathe(int upper, int lower, int paint, Vector3 center, Vector3 axis, int resolution,
            bool squared, params Section[] profile)
        {
            int count = far ? Mathf.Max(6, resolution / 2) : resolution;
            Vector3 u = Mathf.Abs(axis.x) > .95f ? Vector3.forward : (Vector3.right - axis * axis.x).normalized;
            var v = Vector3.Cross(u, axis);
            int start = points.Count;
            int last = profile.Length - 1;
            void Add(Vector3 position, float influence)
            {
                points.Add(position);
                normals.Add(Vector3.zero);
                palette.Add(new Vector2((paint + .5f) / 16, .5f));
                // Unity는 큰 가중치부터 내려가는 순서로 받는다.
                weights.Add(influence > .5f
                    ? new BoneWeight { boneIndex0 = lower, boneIndex1 = upper, weight0 = influence, weight1 = 1 - influence }
                    : new BoneWeight { boneIndex0 = upper, boneIndex1 = lower, weight0 = 1 - influence, weight1 = influence });
            }
            void Panel(int a, int b, int c)
            {
                Face(a, b, c);
                var n = Vector3.Cross(points[b] - points[a], points[c] - points[a]).normalized;
                normals[a] += n;
                normals[b] += n;
                normals[c] += n;
            }
            // 열의 방향은 sin과 cos의 부호를 유지한 채 중앙을 밀어낸 둥근 사각형이다.
            for (int row = 0; row <= last; row++)
            {
                var band = profile[row];
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + .5f) * (2 * Mathf.PI / count);
                    float x = Mathf.Cos(angle), z = Mathf.Sin(angle);
                    if (squared)
                    {
                        x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), .72f);
                        z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), .72f);
                    }
                    Add(center + axis * band.Y + u * (x * band.X) + v * (z * band.Z + band.Offset), band.Weight);
                }
            }
            int bottom = points.Count, top = bottom + 1;
            Add(center + axis * profile[0].Y + v * profile[0].Offset, profile[0].Weight);
            Add(center + axis * profile[last].Y + v * profile[last].Offset, profile[last].Weight);
            for (int i = 0; i < count; i++)
            {
                int a = start + i, b = start + (i + 1) % count;
                Panel(bottom, a, b);
                for (int row = 0; row < last; row++, a += count, b += count)
                {
                    Panel(a, a + count, b);
                    Panel(b, a + count, b + count);
                }
                Panel(top, b, a);
            }
            for (int i = start; i < points.Count; i++)
                normals[i] = normals[i].normalized;
        }

        private void Face(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
    }
}
