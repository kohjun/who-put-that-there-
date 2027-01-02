using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 한 코스의 여러 층이 가리는 하늘빛을 기록한다. 같은 XZ에서도 윗길과 아랫길을 구분한다.
    // 카메라 깊이 버퍼나 매 프레임의 광선 검사가 필요하지 않다.
    internal sealed class DeckShelter : System.IDisposable
    {
        private static readonly int Volume = Shader.PropertyToID("_WpttCanopy");
        private static readonly int Projection = Shader.PropertyToID("_WpttCanopyFromWorld");
        private static readonly int Strength = Shader.PropertyToID("_WpttCanopyStrength");
        private Texture3D atlas;
        private CourseLayout source;
        private bool shown;
        private Matrix4x4 frame;

        internal void Show(CourseLayout map, Transform course)
        {
            if (map == null || !map.IsCustom || !course || VisualBudget.Economy)
            {
                if (source != null) Dispose();
                return;
            }
            var local = course.worldToLocalMatrix;
            if (map == source && local == frame) return;
            Dispose();
            frame = local;
            source = map;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports3DTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8) || SystemInfo.maxTexture3DSize < 128) return;

            var field = Bake(map);
            if (field == null) return;
            var size = field.Count;
            atlas = new Texture3D(size.x, size.y, size.z, TextureFormat.R8, false)
            {
                name = "CourseCanopy", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            atlas.SetPixelData(field.Data, 0);
            atlas.Apply(false, true);
            Shader.SetGlobalMatrix(Projection, field.FromLocal * local);
            Shader.SetGlobalTexture(Volume, atlas);
            Shader.SetGlobalFloat(Strength, 1);
            shown = true;
        }

        public void Dispose()
        {
            if (shown && Shader.GetGlobalTexture(Volume) == atlas)
            {
                Shader.SetGlobalFloat(Strength, 0);
                Shader.SetGlobalTexture(Volume, null);
                Shader.SetGlobalMatrix(Projection, Matrix4x4.identity);
            }
            if (atlas) Object.Destroy(atlas);
            atlas = null;
            source = null;
            shown = false;
        }

        // 기차와 무너지는 발판의 잔상은 남기지 않는다. 움직이는 물체는 주광 그림자를 따른다.
        internal static Field Bake(CourseLayout map)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var tile in map.Tiles)
            {
                if (tile.IsDecoration || tile.IsKinetic) continue;
                var center = new Vector3(tile.X, tile.Height, tile.Z);
                if (!any) bounds.center = center;
                any = true;
                bounds.Encapsulate(center - new Vector3(tile.Width * .5f, 0, tile.Depth * .5f));
                bounds.Encapsulate(center + new Vector3(tile.Width * .5f, tile.Rise + tile.BarrierHeight, tile.Depth * .5f));
            }
            if (!any || bounds.size.y < 2) return null;
            bounds.Expand(new Vector3(6, 4, 6));
            var field = new Field(bounds);
            foreach (var tile in map.Tiles)
            {
                if (tile.IsKinetic || tile.IsDecoration || tile.Kind == TileKind.Railing) continue;
                if (tile.Kind != TileKind.Spiral) field.Cast(tile);
                else
                {
                    // 나선 중심의 빈 공간에는 그늘이 생기지 않도록 주행판 양옆의 단면을 잇는다.
                    int count = CurvedPath.Count(tile.Kind);
                    for (int i = 0; i < count; i++) field.Arc(tile, i);
                }
            }
            return field;
        }

        internal sealed class Field
        {
            internal readonly Vector3Int Count;
            internal readonly byte[] Data;
            internal readonly Matrix4x4 FromLocal;
            private readonly Vector3 step, min;
            internal Field(Bounds bounds)
            {
                var extent = bounds.size;
                Count = Vector3Int.Min(new Vector3Int(128, 96, 128), Vector3Int.CeilToInt(extent));
                step = new Vector3(extent.x / Count.x, extent.y / Count.y, extent.z / Count.z);
                min = bounds.min + step * .5f;
                FromLocal = Matrix4x4.Scale(new Vector3(1 / extent.x, 1 / extent.y, 1 / extent.z))
                    * Matrix4x4.Translate(-bounds.min);
                Data = new byte[Count.x * Count.y * Count.z];
            }

            private int Index(int x, int y, int z) => (z * Count.y + y) * Count.x + x;

            internal byte Nearest(Vector3 point)
            {
                var uv = FromLocal.MultiplyPoint3x4(point);
                return Data[Index(Mathf.Clamp((int)(uv.x * Count.x), 0, Count.x - 1),
                    Mathf.Clamp((int)(uv.y * Count.y), 0, Count.y - 1),
                    Mathf.Clamp((int)(uv.z * Count.z), 0, Count.z - 1))];
            }

            internal void Arc(CourseTile tile, int row)
            {
                var a = CurvedPath.Row(tile, row, 0);
                var b = CurvedPath.Row(tile, row + 1, 0);
                var offset = Quaternion.Euler(0, tile.Rotation * 90, 0) * new Vector3(a.x + b.x, 0, a.z + b.z) * .5f;
                float width = CurvedPath.LaneHalf(tile);
                CastAt(tile, tile.X + offset.x, tile.Z + offset.z, width, width, tile.Height + (a.y + b.y) * .5f, true);
            }

            internal void Cast(CourseTile tile) => CastAt(tile, tile.X, tile.Z, tile.Width * .5f, tile.Depth * .5f,
                tile.Height + tile.BarrierHeight, false);

            private void CastAt(CourseTile tile, float cx, float cz, float halfX, float halfZ, float roof, bool arc)
            {
                float pad = arc ? 1f : 3f;
                int x0 = Mathf.Max(0, Mathf.CeilToInt((cx - halfX - pad - min.x) / step.x));
                int x1 = Mathf.Min(Count.x - 1, Mathf.FloorToInt((cx + halfX + pad - min.x) / step.x));
                int z0 = Mathf.Max(0, Mathf.CeilToInt((cz - halfZ - pad - min.z) / step.z));
                int z1 = Mathf.Min(Count.z - 1, Mathf.FloorToInt((cz + halfZ + pad - min.z) / step.z));
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float sx = min.x + x * step.x, sz = min.z + z * step.z;
                    float dx = sx - cx, dz = sz - cz;
                    if (!arc && tile.IsShaped && !CurvedPath.Supports(tile, dx, dz, 0, 0)) continue;
                    float edge = arc ? Mathf.Sqrt(dx * dx + dz * dz) - halfX :
                        Mathf.Max(Mathf.Abs(dx) - halfX, Mathf.Abs(dz) - halfZ);
                    float top = !arc && tile.IsIncline ? tile.SurfaceHeight(sx, sz) : roof;
                    // 층간 간격이 클수록 옅고 넓게 퍼진다. 자기 상판에는 스며들지 않게 한 셀을 비운다.
                    int y1 = Mathf.Min(Count.y - 1, Mathf.FloorToInt((top - min.y) / step.y) - 1);
                    for (int y = y1; y >= 0; y--)
                    {
                        float gap = top - (min.y + y * step.y);
                        if (gap >= 14) break;
                        float penumbra = Mathf.Min(pad, .65f + .21f * gap);
                        if (edge >= penumbra) continue;
                        float coverage = Mathf.SmoothStep(1, 0, .5f + .5f * edge / penumbra);
                        float dim = coverage * Mathf.SmoothStep(1, 0, gap / 14);
                        int k = Index(x, y, z);
                        Data[k] = (byte)Mathf.Max(Data[k], Mathf.RoundToInt(255 * dim));
                    }
                }
            }
        }
    }
}
