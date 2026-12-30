using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.EditorTools
{
    internal static partial class WindupBaker
    {
        internal const string Input = ProjectSetup.Root + "/Models/Windup.bytes";
        internal const string Output = ProjectSetup.Root + "/ScriptableObjects/Resources/" + WindupSkin.Resource + ".asset";
        private const int PaletteWidth = 16;
        private const float SuitFinish = .42f;

        internal static void Check(WindupSkin skin)
        {
            if (!skin || !skin.Ready || skin.sourceHash != AssetDatabase.GetAssetDependencyHash(Input).ToString())
                throw new InvalidDataException("태엽 모델 데이터 또는 참조를 확인하세요. 이전에 생성한 파일은 보존됩니다. " + Output);
            foreach (var mesh in new[] { skin.frame, skin.suit, skin.frameFar, skin.suitFar })
                if (mesh.bindposes.Length != skin.joints.Length || mesh.vertexCount == 0)
                    throw new InvalidDataException("바인드 포즈 누락 " + mesh.name);
        }

        internal static WindupSkin Ensure(string output = Output)
        {
            string hash = AssetDatabase.GetAssetDependencyHash(Input).ToString();
            var existing = ProjectSetup.Existing<WindupSkin>(output);
            if (existing && existing.sourceHash == hash)
            {
                Check(existing);
                return existing;
            }

            // 먼저 메모리에서 전부 읽는다. 잘린 입력 파일은 기존 에셋을 건드리지 않는다.
            var skin = ScriptableObject.CreateInstance<WindupSkin>();
            var assets = new List<Object>();
            try
            {
                skin.name = WindupSkin.Resource;
                skin.sourceHash = hash;
                ReadGeometry(skin, assets, ProjectSetup.Required<TextAsset>(Input).bytes);
                if (existing)
                {
                    Upgrade(existing, skin);
                    return existing;
                }
                CreatePaint(skin, assets);
                Check(skin);
                AssetDatabase.CreateAsset(skin, output);
                foreach (var sub in assets) AssetDatabase.AddObjectToAsset(sub, skin);
                EditorUtility.SetDirty(skin);
                AssetDatabase.SaveAssetIfDirty(skin);
                return skin;
            }
            finally
            {
                foreach (var sub in assets)
                    if (sub && !EditorUtility.IsPersistent(sub)) Object.DestroyImmediate(sub);
                if (skin && !EditorUtility.IsPersistent(skin)) Object.DestroyImmediate(skin);
            }
        }

        internal static void ReadGeometry(WindupSkin skin, List<Object> assets, byte[] source)
        {
            using var reader = new BinaryReader(new MemoryStream(source));
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "WPT1" || reader.ReadInt32() != 15 || reader.ReadInt32() != 15)
                throw new InvalidDataException(Input + " · 태엽 모델 형식을 확인하세요.");
            string Name() => Encoding.ASCII.GetString(reader.ReadBytes(16)).TrimEnd('\0');
            skin.joints = new string[15];
            skin.pivots = new Vector3[15];
            var bind = new Matrix4x4[15];
            for (int i = 0; i < bind.Length; i++)
            {
                skin.joints[i] = Name();
                skin.pivots[i] = ReadPoint(reader);
                bind[i] = Matrix4x4.Translate(-skin.pivots[i]);
            }
            var meshes = new Dictionary<string, Mesh>();
            for (int i = 0; i < 15; i++)
            {
                string name = Name();
                var mesh = ReadMesh(reader, name, bind);
                assets.Add(mesh);
                meshes.Add(name, mesh);
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException(Input + " · 메시 개수 오류");
            skin.frame = meshes["Frame"];
            skin.frameFar = meshes["FrameFar"];
            skin.suit = meshes["Suit"];
            skin.suitFar = meshes["SuitFar"];
            skin.visor = meshes["Visor"];
            skin.mark = meshes["Mark"];
            skin.signal = meshes["Signal"];
            skin.eyes = new[] { meshes["Eyes"], meshes["Happy"], meshes["Focus"] };
            skin.hats = new[] { null, meshes["Wings"], meshes["Star"], meshes["Ears"] };
            skin.patches = new[] { null, meshes["Stripes"], meshes["Bolt"] };
        }

        internal static void CreatePaint(WindupSkin skin, List<Object> assets)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("URP Lit 셰이더를 찾지 못했습니다.");
            Material Paint(string name, string hex, float smoothness)
            {
                var paint = new Material(lit) { name = name };
                paint.SetColor("_BaseColor", Swatch(hex));
                paint.SetFloat("_Smoothness", smoothness);
                assets.Add(paint);
                return paint;
            }
            skin.ink = Paint("Joint", "17274D", .28f);
            skin.honey = Paint("Trim", "FFB70A", .64f);
            skin.lamp = Paint("Beacon", "68FFE4", .75f);
            skin.enamel = Paint("Suit", "FF4D1A", SuitFinish);
            skin.paint = Paint("Porcelain", "FFFFFF", 1f);
            string[] colors = { "17274D","FFB70A","FFEFCC","FFB13E","0D1D36","BFFFF3",
                "FF5369","667B97","57FFEB","FF4D1A","091935","00CFBD" };
            float[] shine = { .28f,.62f,.54f,.74f,.25f,.65f,.4f,.68f,.55f,.62f,.81f,.62f };
            var albedo = Swatches("Swatches", false);
            var finish = Swatches("Finish", true);
            var glow = Swatches("LED", false);
            for (int i = 0; i < colors.Length; i++)
            {
                albedo.SetPixel(i, 0, Swatch(colors[i]));
                finish.SetPixel(i, 0, new Color(i == 3 ? .7f : i == 7 ? .45f : i == 10 ? .22f : 0, 0, 0, shine[i]));
                glow.SetPixel(i, 0, i == 8 || i == 5 ? Swatch(colors[i]) : Color.black);
            }
            foreach (var texture in new[] { albedo, finish, glow })
            {
                texture.Apply(false);
                assets.Add(texture);
            }
            skin.paint.SetTexture("_BaseMap", albedo);
            skin.paint.SetTexture("_MetallicGlossMap", finish);
            skin.paint.EnableKeyword("_METALLICSPECGLOSSMAP");
            skin.paint.SetTexture("_EmissionMap", glow);
            skin.paint.SetColor("_EmissionColor", Color.white * .75f);
            skin.paint.EnableKeyword("_EMISSION");
        }

        private static Mesh ReadMesh(BinaryReader reader, string name, Matrix4x4[] bind)
        {
            int count = reader.ReadInt32(), length = reader.ReadInt32();
            if (count <= 0 || count > ushort.MaxValue || length <= 0 || length > 300000 || length % 3 != 0)
                throw new InvalidDataException(name);
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var indices = new int[length];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = ReadPoint(reader);
                normals[i] = ReadPoint(reader);
                int swatch = reader.ReadByte(), joint = reader.ReadByte();
                if (swatch >= 12 || joint >= bind.Length) throw new InvalidDataException(name);
                uv[i] = new Vector2((swatch + .5f) / PaletteWidth, .5f);
                weights[i] = new BoneWeight { boneIndex0 = joint, weight0 = 1 };
            }
            for (int i = 0; i < length; i++)
                if ((indices[i] = reader.ReadUInt16()) >= count) throw new InvalidDataException(name);
            var mesh = new Mesh { name = name, vertices = points, normals = normals, uv = uv, triangles = indices };
            if (name is "Frame" or "Suit" or "FrameFar" or "SuitFar")
            {
                mesh.bindposes = bind;
                mesh.boneWeights = weights;
            }
            return mesh;
        }

        private static Vector3 ReadPoint(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        private static Texture2D Swatches(string name, bool linear) =>
            new Texture2D(PaletteWidth, 1, TextureFormat.RGBA32, false, linear)
                { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        private static Color Swatch(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var rgb)
            ? rgb : throw new InvalidDataException(hex);
    }
}
