using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // WPT2는 기존 프리팹의 15본에 입히는 전신 외장이다. 리그와 판정용 콜라이더를 만들지 않는다.
    internal static class WindupHero
    {
        internal const string Resource = "WindupHero";
        private static readonly string[] Names = { "Frame", "Suit", "FrameFar", "SuitFar", "Visor" };

        // 원본과 같은 이름과 정점 수로 수정한 메시도 보호한다. Unity가 정점을 정렬해도
        // 같은 결과를 얻도록 각 정점의 위치, 팔레트와 본을 먼저 조합한 뒤 합한다.
        // WPT1의 기준값은 Tools/CI/test_windup_hero.py에서 다시 계산한다.
        internal static bool Standard(WindupSkin skin) => skin && skin.Ready &&
            Standard(skin.frame, 0, 2018, 11052, 0xa0fbc3c4) &&
            Standard(skin.suit, 1, 640, 3528, 0xf56b8542) &&
            Standard(skin.frameFar, 2, 856, 4080, 0xb19440cf) &&
            Standard(skin.suitFar, 3, 240, 1128, 0x000cc20c) &&
            Standard(skin.visor, 4, 320, 1764, 0xfea35838);

        private static bool Standard(Mesh mesh, int part, int count, uint indices, uint expected)
        {
            if (!mesh.isReadable || mesh.name != Names[part] || mesh.vertexCount != count ||
                mesh.subMeshCount != 1 || mesh.GetIndexCount(0) != indices || mesh.blendShapeCount != 0 ||
                mesh.bindposeCount != (part == 4 ? 0 : 15) || mesh.HasVertexAttribute(VertexAttribute.Tangent) ||
                mesh.HasVertexAttribute(VertexAttribute.TexCoord1) || mesh.HasVertexAttribute(VertexAttribute.Color))
                return false;
            var points = mesh.vertices;
            var normals = mesh.normals;
            var uv = mesh.uv;
            var bones = mesh.boneWeights;
            if (normals.Length != count || uv.Length != count || part != 4 && bones.Length != count) return false;
            static uint Mix(uint acc, float v) => unchecked(acc * 31 ^ (uint)(int)(v * 4096));
            static uint Point(uint acc, Vector3 v) => Mix(Mix(Mix(acc, v.x), v.y), v.z);
            uint total = 0;
            for (int i = 0; i < count; ++i)
            {
                if (part != 4 && bones[i].weight0 != 1) return false;
                uint row = Point(0, points[i]);
                total = unchecked(total + Mix(Mix(row, uv[i].x * 16 - .5f), part == 4 ? 0 : bones[i].boneIndex0));
            }
            return total == expected;
        }

        internal static Mesh[] Read(WindupSkin skin, byte[] bytes)
        {
            if (!skin || !skin.Ready || bytes == null || bytes.Length > 2_000_000) return null;
            var result = new Mesh[Names.Length];
            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes, false));
                if (reader.ReadUInt32() != 0x32545057 || reader.ReadInt32() != 15 ||
                    reader.ReadInt32() != result.Length) return null;
                for (int i = 0; i < 15; ++i)
                    if (Name(reader) != skin.joints[i] || !Point(reader).Equals(skin.pivots[i])) return null;
                var bind = skin.frame.bindposes;
                if (bind.Length != 15) return null;
                for (int i = 0; i < bind.Length; ++i)
                    if (bind[i] != Matrix4x4.Translate(-skin.pivots[i])) return null;
                for (int i = 0; i < result.Length; ++i)
                    result[i] = ReadPart(reader, Names[i], bind);
                if (reader.BaseStream.Position != bytes.Length) throw new InvalidDataException();
                return result;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException)
            {
                // 일부 부품만 읽힌 상태로 이전 외장과 섞이지 않게 전부 반환한다.
                foreach (var item in result) if (item) Object.Destroy(item);
                return null;
            }
        }

        private static string Name(BinaryReader reader) => Encoding.ASCII.GetString(reader.ReadBytes(16)).TrimEnd('\0');
        private static Vector3 Point(BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        private static Mesh ReadPart(BinaryReader reader, string name, Matrix4x4[] bind)
        {
            if (Name(reader) != name) throw new InvalidDataException();
            int count = reader.ReadInt32(), length = reader.ReadInt32();
            if (count <= 0 || count > 16000 || length <= 0 || length > 96000 || length % 3 != 0 ||
                reader.BaseStream.Length - reader.BaseStream.Position < 29 * count + length * 2)
                throw new InvalidDataException();

            bool suit = name is "Suit" or "SuitFar";
            bool visor = name == "Visor";
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var palette = new Vector2[count];
            var shell = suit ? new Vector2[count] : null;
            var pattern = suit ? new Vector2[count] : null;
            var cavity = new Vector2[count];
            var weights = visor ? null : new BoneWeight[count];
            var indices = new int[length];
            for (int i = 0; i < count; ++i)
            {
                var p = vertices[i] = Point(reader);
                var normal = normals[i] = Point(reader);
                int slot = reader.ReadByte(), a = reader.ReadByte(), b = reader.ReadByte(), ratio = reader.ReadByte();
                if (!(p.sqrMagnitude < 2.25f && Mathf.Abs(normal.sqrMagnitude - 1) < .001f) ||
                    slot >= 12 || (slot == 9) != suit || a >= 15 || b >= 15 || ratio > 128 ||
                    visor && a != 1 || suit && a > 1 || ratio > 0 && !IsHinge(a, b))
                    throw new InvalidDataException();
                palette[i] = new Vector2((slot + .5f) / 16, .5f);
                cavity[i] = new Vector2(reader.ReadByte() / 255f, 0);
                if (visor) continue;
                // 0~128을 256으로 나누면 무릎 중앙의 정확한 50:50도 보존된다.
                float blend = ratio / 256f;
                weights[i] = new BoneWeight { boneIndex0 = a, weight0 = 1 - blend, boneIndex1 = b, weight1 = blend };
                if (!suit) continue;
                // 헬멧 성형선과 작업복 패턴은 애니메이션 전 좌표를 사용한다.
                if (a == 1) shell[i] = new Vector2(3 + (p.y - .34762f) / .439f, (p.z + .04154f) / .465f);
                pattern[i] = new Vector2(p.x, p.y);
            }
            for (int i = 0; i < length; ++i)
                if ((indices[i] = reader.ReadUInt16()) >= count) throw new InvalidDataException();
            var mesh = new Mesh
            {
                name = Resource + name, hideFlags = HideFlags.HideAndDontSave,
                vertices = vertices, normals = normals, uv = palette, uv4 = cavity, triangles = indices
            };
            if (suit)
            {
                mesh.uv2 = shell;
                mesh.uv3 = pattern;
            }
            if (!visor)
            {
                mesh.bindposes = bind;
                mesh.boneWeights = weights;
            }
            return mesh;
        }

        private static bool IsHinge(int a, int b)
        {
            int upper = Math.Min(a, b);
            return upper >= 3 && upper <= 6 && Math.Max(a, b) == upper + (upper < 5 ? 4 : 6);
        }
    }
}
