using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // Tools/Art/ExportHarbor.py의 BAY1. 색을 머티리얼 슬롯으로 나누지 않아
    // 잠수정의 유리와 고무, 도색된 선체까지 한 번에 그릴 수 있다.
    internal sealed class HarborKit : System.IDisposable
    {
        private const int Colors = 16, Levels = 32;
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
            try
            {
                using var file = new BinaryReader(new MemoryStream(data.bytes, false));
                if (file.ReadUInt32() != 0x31594142) throw new InvalidDataException("BAY1 형식이 아닙니다.");
                palette = Palette(file);
                Skipper = ReadMesh(file, "Skipper");
                Bell = ReadMesh(file, "Bell");
                Pump = ReadMesh(file, "Pump");
                Impeller = ReadMesh(file, "Impeller");
                if (file.BaseStream.Position != file.BaseStream.Length) throw new InvalidDataException("부품 수 불일치");
                Paint = new Material(StageEnamel.Select(shader)) { name = "HarborEnamel", enableInstancing = true };
                Paint.SetTexture("_BaseMap", palette);
                Paint.SetFloat("_Smoothness", .46f);
                return true;
            }
            catch (System.Exception error) when (error is InvalidDataException || error is EndOfStreamException)
            {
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

        private static Mesh ReadMesh(BinaryReader file, string name)
        {
            int count = file.ReadUInt16(), faces = file.ReadUInt16();
            if (count == 0 || faces == 0 || file.BaseStream.Length - file.BaseStream.Position < count * 20 + faces * 6)
                throw new InvalidDataException(name);
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                normals[i] = new Vector3(file.ReadInt16(), file.ReadInt16(), file.ReadInt16()) / 32767f;
                int color = file.ReadByte();
                if (color >= Colors || !(points[i].sqrMagnitude < 16f) ||
                    Mathf.Abs(normals[i].sqrMagnitude - 1) > .002f) throw new InvalidDataException(name);
                float light = file.ReadByte() / 255f;
                uv[i] = new Vector2((color + .5f) / Colors, (.5f + light * (Levels - 1)) / Levels);
            }
            var indices = new int[faces * 3];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = file.ReadUInt16();
                if (indices[i] >= count) throw new InvalidDataException(name);
            }
            var mesh = new Mesh { name = name, vertices = points, normals = normals, uv = uv, triangles = indices };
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
        }
    }
}
