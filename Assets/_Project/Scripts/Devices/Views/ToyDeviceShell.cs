using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 오래된 자동 생성 프리팹도 복제본에만 장식을 조립한다. 원본 에셋·동작축·콜라이더는 그대로 둔다.
    internal static class ToyDeviceShell
    {
        internal const string Part = "ToyTrim";
        private static readonly Mesh[] Details = new Mesh[DeviceSpec.Count];
        private static Mesh roundedBox, roundedDrum, padded;
        private static Material enamel, winding, resting;
        private static readonly Color32[] Paint =
        {
            new Color32(23, 39, 77, 255), new Color32(255, 239, 204, 255),
            new Color32(255, 183, 10, 255), new Color32(254, 49, 67, 255),
            new Color32(0, 207, 189, 255), new Color32(147, 221, 249, 255),
            new Color32(255, 77, 26, 255), new Color32(141, 100, 255, 255)
        };

        internal static MeshRenderer Fit(DeviceKind kind, Transform root, Transform body, float spin = 0)
        {
            if (!body || body.name != "Body" || body.parent != root) return null;
            Transform mount = Mount(kind, root, body);
            if (!mount || mount.Find(Part)) return null;

            // 생성기에서 만든 원본 부품이 남아 있는 경우에만 적용한다.
            var anchor = body.Find(Anchor(kind));
            if (!anchor || !anchor.TryGetComponent<MeshFilter>(out var basis) ||
                !IsFactoryPart(basis, out var material)) return null;
            if (!enamel) enamel = Palette(material);

            // 장치 축의 회전은 공통 시계에서 계산하므로 여기서는 역회전 방향에 맞춰 인쇄와 톱날만 뒤집는다.
            if (spin < 0 && (kind == DeviceKind.Turntable || kind == DeviceKind.Saw))
            {
                var size = body.localScale;
                body.localScale = new Vector3(-size.x, size.y, size.z);
            }

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!IsFactoryPart(filter, out var paint)) continue;
                ToySurface.Coat(filter, paint);
                switch (filter.sharedMesh.name)
                {
                    case "Cube":
                        LiftMark(kind, filter.transform);
                        // 넓은 판과 완충재만 크게 둥글린다. 방향 표시와 줄무늬는 끝을 뭉개지 않는다.
                        if (filter.name is "Plate" or "Casing" or "Sled" or "Belt" or "Socket" or "Base" or
                            "Cuff" or "Float" or "Wall" or "Press" or "Emitter" or "Footing" or "Rim")
                        {
                            if (!padded)
                            {
                                var mould = new ToyMould();
                                mould.SoftBody(false);
                                padded = mould.Finish("FactoryPad");
                            }
                            filter.sharedMesh = padded;
                            break;
                        }
                        if (!roundedBox)
                        {
                            var mould = new ToyMould();
                            mould.Box(0, Vector3.zero, Vector3.one, rounded: true);
                            roundedBox = mould.Finish("SoftBox");
                        }
                        filter.sharedMesh = roundedBox;
                        break;
                    case "Cylinder":
                        if (!roundedDrum)
                        {
                            var mould = new ToyMould();
                            mould.SoftBody(true);
                            roundedDrum = mould.Finish("SoftDrum");
                        }
                        filter.sharedMesh = roundedDrum;
                        break;
                }
            }

            int id = (int)kind;
            if (!Details[id]) Details[id] = ToyDeviceDesign.Cast(kind);
            var trim = new GameObject(Part) { layer = mount.gameObject.layer };
            trim.transform.SetParent(mount, false);
            trim.AddComponent<MeshFilter>().sharedMesh = Details[id];
            var renderer = trim.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = enamel;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static bool IsFactoryPart(MeshFilter filter, out Material paint)
        {
            paint = null;
            if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer)) return false;
            paint = renderer.sharedMaterial;
            if (!paint || !paint.shader || paint.shader.name != "Universal Render Pipeline/Lit") return false;
            var texture = paint.GetTexture("_BaseMap");
            if (texture && texture != Texture2D.whiteTexture) return false;
            string name = paint.name;
            if (!string.IsNullOrEmpty(name) && !name.StartsWith("Toy_", System.StringComparison.Ordinal)) return false;
            string shape = filter.sharedMesh.name;
            return shape == "Cube" || shape == "Cylinder" || shape == "Sphere";
        }

        private static string Anchor(DeviceKind kind)
        {
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                case DeviceKind.FakeFloor: return "Plate";
                case DeviceKind.TeleportPortal:
                case DeviceKind.Mine: return "Socket";
                case DeviceKind.IceFloor:
                case DeviceKind.BlackHole:
                case DeviceKind.Turntable: return "Rim";
                case DeviceKind.Fan: return "Sled";
                case DeviceKind.Conveyor: return "Belt";
                case DeviceKind.Cannon: return "Mount";
                case DeviceKind.Pendulum: return "Footing";
                case DeviceKind.Banana: return "Spot";
                case DeviceKind.BlinkPlatform: return "Float";
                case DeviceKind.Saw: return "Disc";
                default: return "Base";
            }
        }

        // 1종당 1개 렌더러만 추가한다. 박자·회전·경고와 파괴 상태를 기존 장치 계층에서 상속한다.
        private static Transform Mount(DeviceKind kind, Transform root, Transform body)
        {
            switch (kind)
            {
                case DeviceKind.RotatingHammer: return root.Find("Mallet");
                case DeviceKind.Cannon: return body.Find("Barrel");
                case DeviceKind.Mine: return body.Find("PressurePlate");
                case DeviceKind.Pendulum: return root.Find("Pivot/Bob");
                case DeviceKind.Punch: return root.Find("Fist");
                case DeviceKind.Crusher: return body.Find("Piston");
                case DeviceKind.ElectricFloor: return body.Find("Charge");
                case DeviceKind.BlackHole: return body.Find("Spiral");
                default: return body;
            }
        }

        // X와 번개의 교차부에서 같은 높이의 두 면이 번갈아 그려지는 것을 막는다.
        private static void LiftMark(DeviceKind kind, Transform part)
        {
            bool cross = kind == DeviceKind.Mine && part.name == "Cross" && part.localRotation.y > 0;
            bool spark = kind == DeviceKind.ElectricFloor && part.name == "Spark" && part.localPosition.z == 0;
            if (cross || spark) part.localPosition += Vector3.up * .006f;
        }

        // 스탬프의 빨간 인쇄 면만 바꾼다. 프리팹 재질을 수정하거나 장치마다 복제하지 않는다.
        internal static Material Indicator(bool active, bool warning)
        {
            if (active) return enamel;
            if (warning)
            {
                if (!winding) winding = Variant(2, "FactoryWindup");
                return winding;
            }
            if (!resting) resting = Variant(4, "FactoryRest");
            return resting;
        }

        private static Material Variant(int color, string name)
        {
            var variant = new Material(enamel) { name = name };
            variant.SetTexture("_BaseMap", Swatches(color));
            return variant;
        }

        private static Texture2D Swatches(int signal)
        {
            var palette = new Texture2D(Paint.Length, 2, TextureFormat.RGBA32, false)
            {
                name = "FactoryEnamel", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color32[Paint.Length * 2];
            for (int i = 0; i < Paint.Length; i++)
            {
                var tint = Paint[i == 3 ? signal : i];
                colors[i] = new Color32((byte)(tint.r * .68f), (byte)(tint.g * .73f), (byte)(tint.b * .8f), 255);
                colors[i + Paint.Length] = tint;
            }
            palette.SetPixels32(colors);
            palette.Apply(false, true);
            return palette;
        }

        private static Material Palette(Material seed)
        {
            var result = new Material(seed.shader) { name = "FactoryTrim", enableInstancing = true };
            result.SetTexture("_BaseMap", Swatches(3));
            result.SetColor("_BaseColor", Color.white);
            // 알베도와 같은 UV를 읽는다. 금속도는 R, 매끄러움은 A에 선형값으로 보관한다.
            // 고무, 인쇄, 황동, 타격 패드, 민트 플라스틱, 얼음, 주황, 포털 순이다.
            var finish = new Texture2D(Paint.Length, 1, TextureFormat.RGBA32, false, true)
            {
                name = "FactoryFinish", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            finish.SetPixels32(new[]
            {
                new Color32(0, 0, 0, 56), new Color32(0, 0, 0, 85),
                new Color32(87, 0, 0, 163), new Color32(0, 0, 0, 95),
                new Color32(0, 0, 0, 115), new Color32(0, 0, 0, 183),
                new Color32(0, 0, 0, 110), new Color32(0, 0, 0, 143)
            });
            finish.Apply(false, true);
            result.SetTexture("_MetallicGlossMap", finish);
            result.SetFloat("_Smoothness", 1f);
            result.EnableKeyword("_METALLICSPECGLOSSMAP");
            return result;
        }
    }
}
