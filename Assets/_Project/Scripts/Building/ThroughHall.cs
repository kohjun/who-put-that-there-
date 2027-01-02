using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 실내도 외부와 같은 지형 위에서 달린다. 새 충돌체·트리거·네트워크 상태는 만들지 않는다.
    internal sealed class ThroughHall : System.IDisposable
    {
        private Transform root;
        private Camera renderLens;
        private int hidden;
        private CourseLayout source;
        private PassageSite site;
        private bool checkedSite, valid, economy, lighting, checkedQuality;
        private int count;
        private CourseTheme sourceTheme;
        private bool custom;
        private readonly CourseTile[] previous = new CourseTile[CourseLayout.MaxTiles];

        // 같은 편집 사본에서 개수는 유지한 채 타일을 옮기는 경우도 잡는다.
        // 비싼 배치·겹침 검사는 내용이 바뀐 경우에만 다시 수행한다.
        private bool Changed(CourseLayout map)
        {
            if (source != map) return true;
            if (map == null) return false;
            if (custom != map.IsCustom || sourceTheme != map.Theme || count != map.Tiles.Count) return true;
            for (int i = 0; i < count; ++i)
                if (!previous[i].Equals(map.Tiles[i])) return true;
            return false;
        }

        private readonly MeshRenderer[] sections = new MeshRenderer[4];
        private readonly MeshFilter[] filters = new MeshFilter[4];
        private static readonly string[] names = { "Vault", "West", "East", "Sign" };

        internal void Tick(Transform world, Camera lens, CourseSkyline district, CourseLayout map,
            bool visible, LandmarkSignal signal)
        {
            if (!visible || !world || district == null)
            {
                Hide();
                checkedSite = false;
                return;
            }

            int tiles = map?.Tiles.Count ?? 0;
            if (tiles > previous.Length)
            {
                Hide();
                checkedSite = false;
                return;
            }
            if (!checkedSite || checkedQuality != VisualBudget.Economy || Changed(map))
            {
                source = map;
                count = tiles;
                custom = map?.IsCustom == true;
                sourceTheme = map?.Theme ?? CourseTheme.Sky;
                map?.Tiles.CopyTo(previous);
                checkedSite = true;
                checkedQuality = VisualBudget.Economy;
                valid = PassageSite.TryFind(map, out var next) &&
                    (next.Theme != CourseTheme.Sky || DefaultSorter(world));
                if (!valid)
                {
                    Hide();
                    return;
                }
                if (!root || site.Power != next.Power || economy != checkedQuality)
                {
                    site = next;
                    economy = VisualBudget.Economy;
                    Build(world);
                }
                foreach (var part in sections) part.sharedMaterial = district.Paint;
                root.gameObject.SetActive(true);
                HallLighting.Bind(world, site);
                lighting = true;
            }
            if (!valid || !root) return;

            PassageCrest.Pose(site, signal, out var position, out var angle);
            sections[3].transform.SetLocalPositionAndRotation(position, Quaternion.AngleAxis(angle, Vector3.forward));
            Observe(lens);
        }

        private void Observe(Camera lens)
        {
            if (ReferenceEquals(renderLens, lens)) return;
            if (!ReferenceEquals(renderLens, null))
            {
                RenderPipelineManager.beginCameraRendering -= Begin;
                RenderPipelineManager.endCameraRendering -= End;
                RestoreView();
            }
            renderLens = lens;
            if (!lens) return;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        // Tick 이후 바뀌는 관전·촬영 시점까지 반영한다. 같은 프레임에 다른 카메라가
        // 배경을 그릴 때 앞 카메라에서 걷어낸 벽을 물려받지 않게 한다.
        private void Begin(ScriptableRenderContext context, Camera lens)
        {
            if (lens != renderLens || !root || !root.gameObject.activeInHierarchy) return;
            int mask = Obstruction(site, root.InverseTransformPoint(lens.transform.position),
                root.InverseTransformDirection(lens.transform.forward));
            if (mask == 0) return;
            for (int i = 0; i < sections.Length; ++i)
            {
                int flag = 1 << i;
                if ((mask & (i == 3 ? 1 : flag)) == 0 || sections[i].forceRenderingOff) continue;
                sections[i].forceRenderingOff = true;
                hidden |= flag;
            }
        }

        private void End(ScriptableRenderContext context, Camera lens)
        {
            if (lens == renderLens) RestoreView();
        }

        private void RestoreView()
        {
            if (hidden == 0) return;
            for (int i = 0; i < sections.Length; ++i)
                if ((hidden & (1 << i)) != 0 && sections[i]) sections[i].forceRenderingOff = false;
            hidden = 0;
        }

        // 건물 쪽으로 돌아간 카메라와 주자 사이만 절개한다. 멀리서 보는 외관은 유지한다.
        internal static int Obstruction(PassageSite site, Vector3 eye, Vector3 look)
        {
            float end = site.Length * .5f;
            float edge = site.Width * .5f;
            if (Mathf.Abs(eye.z) > end + 8 || Mathf.Abs(eye.x) > edge + 9) return 0;
            // 높은 사선에서는 렌즈 중심 광선이 간판과 탑 사이를 통과해도 화면 가장자리가
            // 막힐 수 있다. 근거리에서 안쪽으로 내려다볼 때만 지붕과 가까운 날개를 걷어낸다.
            if (eye.y >= 5 && eye.y <= site.Ceiling + 8 && Mathf.Abs(eye.x) >= edge - 1.2f &&
                look.y < -.1f && look.x * Mathf.Sign(eye.x) < -.12f)
                return 1 | (eye.x < 0 ? 2 : 4);
            int mask = 0;
            float sideRatio = Mathf.Clamp01(Mathf.Abs(eye.x) / edge);
            // 중앙에서 평범한 점프를 할 때는 지붕이 사라지지 않는다.
            if (eye.y > site.Ceiling - 1.8f - 1.9f * sideRatio * sideRatio &&
                Crosses(new Vector3(0, site.Ceiling + 2, 0), new Vector3(site.Width + 5, 11, site.Length + 4.5f)))
                mask |= 1;
            for (int side = -1; side <= 1; side += 2)
            {
                if (eye.x * side < edge - 1.2f) continue;
                if (Crosses(new Vector3(side * (edge + 1), 4, 0), new Vector3(4, 19, site.Length + 1.7f)))
                    mask |= side < 0 ? 2 : 4;
            }
            return mask;

            bool Crosses(Vector3 center, Vector3 size)
            {
                var box = new Bounds(center, size);
                return box.Contains(eye) || box.IntersectRay(new Ray(eye, look), out float distance) && distance <= 5;
            }
        }

        private static bool DefaultSorter(Transform course)
        {
            var group = course.Find("02_Sorter");
            if (!group || group.localPosition != Vector3.zero || group.localRotation != Quaternion.identity ||
                group.localScale != Vector3.one) return false;
            var plaza = group.Find("SortingPlaza");
            return plaza && plaza.gameObject.activeInHierarchy && FactoryRibbons.DefaultDeck(plaza, 30, 30, 12);
        }

        private void Build(Transform world)
        {
            if (!root)
            {
                root = new GameObject("ThroughHall").transform;
                root.SetParent(world, false);
                for (int i = 0; i < names.Length; ++i)
                {
                    var part = new GameObject(names[i]) { layer = LayerMask.NameToLayer("Ignore Raycast") };
                    part.transform.SetParent(root, false);
                    filters[i] = part.AddComponent<MeshFilter>();
                    var render = sections[i] = part.AddComponent<MeshRenderer>();
                    render.shadowCastingMode = ShadowCastingMode.Off;
                    render.lightProbeUsage = LightProbeUsage.Off;
                    render.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
            else ReleaseMeshes();
            root.localPosition = site.Center;
            filters[0].sharedMesh = PassageModel.Roof(site, economy);
            filters[1].sharedMesh = PassageModel.Wing(site, source, -1, economy);
            filters[2].sharedMesh = PassageModel.Wing(site, source, 1, economy);
            filters[3].sharedMesh = PassageCrest.MovingPart(site);
        }

        private void Hide()
        {
            Observe(null);
            if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
            // 코스 자체가 먼저 비활성화되거나 파괴돼도 전역 조명이 다음 장면에 남지 않는다.
            if (!lighting) return;
            HallLighting.Clear();
            lighting = false;
        }

        private void ReleaseMeshes()
        {
            foreach (var holder in filters)
                if (holder && holder.sharedMesh) Object.Destroy(holder.sharedMesh);
        }

        public void Dispose()
        {
            Hide();
            ReleaseMeshes();
            if (root) Object.Destroy(root.gameObject);
            root = null;
            source = null;
            valid = checkedSite = false;
        }
    }
}
