using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // BAY2는 BAY1과 같은 팔레트 열마다 거칠기·금속도를 한 쌍 더 보낸다.
    // 삼각형 안의 도료는 같으므로 별도 텍스처나 서브메시 없이 정점에 담는다.
    internal sealed class HarborKit : System.IDisposable
    {
        private const int Colors = 16, Levels = 32;
        private const uint Bay1 = 0x31594142, Bay2 = 0x32594142;
        internal Mesh Skipper, Bell, Pump, Impeller;
        internal Material Paint;
        private Texture2D palette;

        internal bool Load(Shader shader)
        {
            var data = Resources.Load<TextAsset>("Factory/BubbleHarbor");
            if (!data)
            {
                Debug.LogWarning("비눗방울 만 장식 파일 Factory/BubbleHarbor.bytes가 없습니다.");
                return false;
            }
            return Load(shader, data.bytes);
        }

        internal bool Load(Shader shader, byte[] bytes)
        {
            try
            {
                using var file = new BinaryReader(new MemoryStream(bytes, false));
                uint version = file.ReadUInt32();
                if (version != Bay1 && version != Bay2) throw new InvalidDataException("BAY1 또는 BAY2 파일이 아닙니다.");
                palette = Palette(file);
                var selected = StageEnamel.Select(shader);
                Color32[] finishes = null;
                if (version == Bay2)
                {
                    // 사용자 셰이더와 무화면 실행은 이전처럼 단일 광택과 기존 정점 형식을 쓴다.
                    finishes = new Color32[Colors];
                    for (int i = 0; i < Colors; i++)
                        finishes[i] = new Color32(file.ReadByte(), file.ReadByte(), 0, 255);
                    if (selected != Resources.Load<Shader>("Factory/StageEnamel")) finishes = null;
                }
                Skipper = ReadMesh(file, "Skipper", finishes);
                Bell = ReadMesh(file, "Bell", finishes);
                Pump = ReadMesh(file, "Pump", finishes);
                Impeller = ReadMesh(file, "Impeller", finishes);
                if (file.BaseStream.Position != file.BaseStream.Length) throw new InvalidDataException("부품 수 불일치");
                Paint = new Material(selected) { name = "HarborEnamel", enableInstancing = true };
                Paint.SetTexture("_BaseMap", palette);
                Paint.SetFloat("_Smoothness", .46f);
                if (finishes != null) Paint.EnableKeyword("_BAY_FINISH");
                return true;
            }
            catch (System.Exception error) when (error is InvalidDataException || error is EndOfStreamException)
            {
                Dispose();
                Debug.LogWarning($"비눗방울 만 장식 파일을 읽지 못했습니다. {error.Message}");
                return false;
            }
        }

        private static Texture2D Palette(BinaryReader file)
        {
            var pixels = new Color32[Levels * Colors];
            for (int i = 0; i < Colors; i++)
            {
                float r = file.ReadByte(), g = file.ReadByte(), b = file.ReadByte();
                for (int j = 0; j < Levels; j++)
                {
                    // 정점의 열린 반구 비율로 접합부에 푸른 간접 그림자만 얹는다.
                    float occlusion = 1 - j / (Levels - 1f);
                    pixels[i + j * Colors] = new Color32((byte)(r * (1 - .39f * occlusion)),
                        (byte)(g * (1 - .32f * occlusion)), (byte)(b * (1 - .24f * occlusion)), 255);
                }
            }
            var texture = new Texture2D(Colors, Levels, TextureFormat.RGBA32, false)
                { name = "HarborPaint", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Mesh ReadMesh(BinaryReader file, string name, Color32[] finishes)
        {
            int count = file.ReadUInt16(), faces = file.ReadUInt16();
            if (count == 0 || faces == 0 || file.BaseStream.Length - file.BaseStream.Position < count * 20 + faces * 6)
                throw new InvalidDataException(name);
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var coats = finishes == null ? null : new Color32[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                normals[i] = new Vector3(file.ReadInt16(), file.ReadInt16(), file.ReadInt16()) / 32767f;
                int color = file.ReadByte();
                if (color >= Colors || !(points[i].sqrMagnitude < 16f) ||
                    Mathf.Abs(normals[i].sqrMagnitude - 1) > .002f) throw new InvalidDataException(name);
                float light = file.ReadByte() / 255f;
                uv[i] = new Vector2((color + .5f) / Colors, (.5f + light * (Levels - 1)) / Levels);
                if (coats != null) coats[i] = finishes[color];
            }
            var indices = new int[faces * 3];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = file.ReadUInt16();
                if (indices[i] >= count) throw new InvalidDataException(name);
                if (i % 3 != 0 && uv[indices[i]].x != uv[indices[i - 1]].x)
                    throw new InvalidDataException($"{name} 삼각형의 도료가 다릅니다.");
            }
            var mesh = new Mesh { name = name, vertices = points, normals = normals, uv = uv, triangles = indices };
            if (coats != null) mesh.colors32 = coats;
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            Object.Destroy(Skipper);
            Object.Destroy(Bell);
            Object.Destroy(Pump);
            Object.Destroy(Impeller);
            Object.Destroy(Paint);
            Object.Destroy(palette);
            Skipper = Bell = Pump = Impeller = null;
            Paint = null;
            palette = null;
        }
    }
}
