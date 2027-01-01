#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ToyDeviceTests
    {
        private GameObject fixture;

        [SetUp]
        public void Setup() => fixture = new GameObject("ToyDeviceFixture");

        [TearDown]
        public void Cleanup()
        {
            fixture.SetActive(false);
            Object.Destroy(fixture);
        }

        private DeviceView Spawn(DeviceKind kind, bool preview = false)
        {
            var view = DeviceView.Spawn(kind, DeviceSpec.Default(kind), 0, false, preview);
            Assert.That(view, Is.Not.Null, kind + " 프리팹이 없습니다. Setup Project를 실행하세요.");
            view.transform.SetParent(fixture.transform, false);
            view.Show(Vector3.up * 200, 0, true, false, true);
            return view;
        }

        private static MeshFilter Trim(DeviceView view)
        {
            var parts = System.Array.FindAll(view.GetComponentsInChildren<MeshFilter>(true),
                p => p.name == ToyDeviceShell.Part);
            Assert.That(parts.Length, Is.EqualTo(1), view.name);
            return parts[0];
        }

        [Test]
        public void EveryMachineHasItsOwnGeometryAndSharesItWithPreview()
        {
            var meshes = new HashSet<Mesh>();
            Material palette = null;
            for (int i = 0; i < DeviceSpec.Count; i++)
            {
                var kind = (DeviceKind)i;
                var placed = Spawn(kind);
                var preview = Spawn(kind, true);
                var trim = Trim(placed);
                var ghost = Trim(preview);
                var mesh = trim.sharedMesh;
                Assert.That(ghost.sharedMesh, Is.SameAs(mesh), kind.ToString());
                Assert.That(meshes.Add(mesh), Is.True, kind.ToString());
                Assert.That(mesh.vertexCount, Is.InRange(24, 1600));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                float bright = 0, recessed = 1;
                foreach (var point in mesh.uv)
                {
                    float index = point.x * 8 - .5f;
                    if (index < 0 || index > 7 || index != Mathf.Round(index))
                        Assert.Fail(kind + "의 팔레트 열이 다른 색과 섞입니다.");
                    bright = Mathf.Max(bright, point.y);
                    recessed = Mathf.Min(recessed, point.y);
                }
                Assert.That(bright, Is.EqualTo(.75f).Within(.0001f), kind.ToString());
                Assert.That(recessed, Is.EqualTo(.25f).Within(.0001f), kind.ToString());
                Assert.That(mesh.subMeshCount, Is.EqualTo(1));
                CheckGeometry(mesh);
                Assert.That(trim.GetComponent<Collider>(), Is.Null);
                if (!palette) palette = trim.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(trim.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(palette));
                var ghostRenderer = ghost.GetComponent<MeshRenderer>();
                Assert.That(ghostRenderer.sharedMaterial, Is.SameAs(preview.PreviewMaterial(true)));
                preview.Show(Vector3.zero, 0, true, false, false);
                Assert.That(ghostRenderer.sharedMaterial, Is.SameAs(preview.PreviewMaterial(false)));
                Assert.That(trim.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(palette));
            }
        }

        private static void CheckGeometry(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (!(Vector3.Dot(cross, normals[a]) > 0 && Vector3.Dot(cross, normals[b]) > 0 &&
                      Vector3.Dot(cross, normals[c]) > 0))
                    Assert.Fail(mesh.name + "의 삼각형 방향 또는 넓이가 잘못되었습니다. " + (i / 3));
            }
        }

        [Test]
        public void ContactMotionsReachAllMachinesAndNeverDeformThePlacementGhost()
        {
            for (int i = 0; i < DeviceSpec.Count; ++i)
            {
                var kind = (DeviceKind)i;
                var placed = Spawn(kind);
                var ghost = Spawn(kind, true);
                var parts = placed.GetComponentsInChildren<Transform>(true);
                var previews = ghost.GetComponentsInChildren<Transform>(true);
                var initial = System.Array.ConvertAll(parts, p => p.localScale);
                var silhouettes = System.Array.ConvertAll(previews, p => p.localScale);
                placed.React(1, .25f, 1);
                ghost.React(1, .25f, 1);
                bool changed = false;
                for (int j = 0; j < parts.Length; ++j)
                {
                    Vector3 actual = parts[j].localScale;
                    if (actual == initial[j]) continue;
                    Assert.That(actual.x > 0 && actual.y > 0 && actual.z > 0, Is.True, kind.ToString());
                    changed = true;
                }
                Assert.That(changed, Is.True, kind.ToString());
                for (int j = 0; j < previews.Length; ++j)
                    Assert.That(previews[j].localScale, Is.EqualTo(silhouettes[j]), kind.ToString());
                Assert.That(placed.transform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(placed.transform.position, Is.EqualTo(Vector3.up * 200));
            }
        }

        [Test]
        public void BumperCompressesThenOvershootsAndCanRewindTheSameContact()
        {
            var pad = Spawn(DeviceKind.Bumper);
            var body = pad.transform.Find("Body");
            var initial = body.localScale;
            pad.React(10, .5f, 10);
            var compressed = body.localScale;
            Assert.That(compressed.z, Is.LessThan(initial.z * .8f));
            Assert.That(compressed.y, Is.GreaterThan(initial.y));
            pad.React(14, .5f, 10);
            Assert.That(body.localScale.z, Is.GreaterThan(initial.z));
            pad.React(10, .5f, 10);
            Assert.That(body.localScale, Is.EqualTo(compressed));
            pad.React(9, .5f, 10);
            Assert.That(body.localScale, Is.EqualTo(initial));
            pad.React(11, .5f, 10);
            pad.React(10 + RoomSession.ReboundTicks, 0, 10);
            Assert.That(body.localScale, Is.EqualTo(initial));
        }

        [Test]
        public void SpringDeckNeverMovesItsPhysicsAndRecoilNeverMovesTheShot()
        {
            var deck = Spawn(DeviceKind.MovingPlatform);
            var surface = deck.GetComponent<BoxCollider>();
            Physics.SyncTransforms();
            var bounds = surface.bounds;
            deck.React(4, .6f, 4);
            Physics.SyncTransforms();
            Assert.That(surface.bounds, Is.EqualTo(bounds));
            Assert.That(deck.transform.Find("Body").localScale.y, Is.LessThan(1f));
            var cannon = Spawn(DeviceKind.Cannon);
            var barrel = cannon.transform.Find("Body/Barrel");
            var ball = cannon.transform.Find("FoamBall");
            var origin = barrel.localPosition;
            var aim = ball.position;
            CannonLogic.Shot(DeviceSpec.Default(DeviceKind.Cannon), 0, out _, out int cycle);
            cannon.React(cycle - 1, 0, -1);
            Assert.That(barrel.localPosition.z, Is.LessThan(origin.z));
            var prepared = barrel.localPosition;
            cannon.React(cycle, .5f, -1);
            Assert.That(barrel.localPosition.z, Is.LessThan(prepared.z));
            Assert.That(ball.position, Is.EqualTo(aim));
            cannon.React(cycle + RoomSession.ReboundTicks, 0, -1);
            Assert.That(barrel.localPosition, Is.EqualTo(origin));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PaddedBodyKeepsTheOriginalExtentsAndClosedBevels(bool drum)
        {
            var mould = new ToyMould();
            mould.SoftBody(drum);
            var mesh = mould.Finish("FactoryTestBody");
            try
            {
                CheckGeometry(mesh);
                Assert.That(mesh.vertexCount, Is.LessThanOrEqualTo(100));
                Assert.That(mesh.bounds.size.x, Is.EqualTo(1).Within(.00001f));
                Assert.That(mesh.bounds.size.y, Is.EqualTo(drum ? 2 : 1).Within(.00001f));
                Assert.That(mesh.bounds.size.z, Is.EqualTo(1).Within(.00001f));
                // 양쪽 덮개와 모서리를 잇는 모든 변이 반대 방향으로 한 번씩 돌아와야 한다.
                var edges = new HashSet<(int, int)>();
                int[] tris = mesh.triangles;
                for (int i = 0; i < tris.Length; i++)
                {
                    int a = tris[i], b = tris[i % 3 == 2 ? i - 2 : i + 1];
                    if (!edges.Remove((b, a))) Assert.That(edges.Add((a, b)), Is.True);
                }
                Assert.That(edges, Is.Empty);
            }
            finally { Object.Destroy(mesh); }
        }

        [TestCase(DeviceKind.MovingPlatform, "Body/Travel")]
        [TestCase(DeviceKind.MovingWall, "Body/Push")]
        public void TravelMarkFollowsBothLegsAndRewindsWithoutTurningBody(DeviceKind kind, string path)
        {
            var spec = DeviceSpec.Default(kind);
            var placed = Spawn(kind);
            var ghost = Spawn(kind, true);
            var sign = placed.transform.Find(path);
            var outline = ghost.transform.Find(path);
            int end = Mathf.RoundToInt(spec.Travel / spec.Speed * RoomSession.TickRate);
            foreach (int tick in new[] { 0, end, end + 1, end * 2, end * 2 + 1, end + 3, 1 })
            {
                placed.Show(Vector3.zero, 90, true, false, true, tick);
                ghost.Show(Vector3.zero, 90, true, false, false, tick);
                float expected = tick > end && tick <= end * 2 ? -1 : 1;
                Assert.That(sign.forward.x, Is.EqualTo(expected).Within(.001f));
                Assert.That(placed.transform.Find("Body").forward.x, Is.EqualTo(1).Within(.001f));
                Assert.That(outline.forward.x, Is.EqualTo(1).Within(.001f));
            }
        }

        [TestCase(DeviceKind.Laser)]
        [TestCase(DeviceKind.Crusher)]
        [TestCase(DeviceKind.Punch)]
        [TestCase(DeviceKind.Cannon)]
        public void ContactPrintTracksActionAndRewindsWithoutTouchingPlacement(DeviceKind kind)
        {
            var spec = DeviceSpec.Default(kind);
            var placed = Spawn(kind);
            var preview = Spawn(kind, true);
            var trim = Trim(placed).GetComponent<MeshRenderer>();
            var active = trim.sharedMaterial;
            var paint = active.GetTexture("_BaseMap");
            Assert.AreEqual(8, paint.width);
            Assert.AreEqual(2, paint.height);
            Assert.AreEqual(FilterMode.Bilinear, paint.filterMode);
            var finish = active.GetTexture("_MetallicGlossMap");
            Assert.That(finish, Is.Not.Null);
            Assert.That(finish.width, Is.EqualTo(8));
            Assert.That(active.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), Is.True);
            int cycle = DeviceEffects.Ticks(spec.Delay) + DeviceEffects.Ticks(spec.Restore);
            int warning = DeviceStrokes.WarningTicks;
            if (kind == DeviceKind.Punch)
            {
                cycle = Mathf.RoundToInt(2 * spec.Travel / spec.Speed * RoomSession.TickRate);
                // 시간 0에서 주먹은 뻗기 시작하며 복귀 끝인 cycle 틱까지는 무해하다.
                cycle++;
                warning = RoomSession.TickRate / 3 + 1;
            }
            if (kind == DeviceKind.Cannon)
                CannonLogic.Shot(spec, 0, out _, out cycle);
            Material At(int tick, bool solid)
            {
                placed.Show(Vector3.zero, 0, solid, false, true, tick);
                preview.Show(Vector3.zero, 0, solid, false, false, tick);
                Assert.That(Trim(preview).GetComponent<MeshRenderer>().sharedMaterial,
                    Is.SameAs(preview.PreviewMaterial(false)));
                return trim.sharedMaterial;
            }
            var idle = At(cycle - warning - 1, false);
            var armed = At(cycle - warning, false);
            Assert.That(idle, Is.Not.SameAs(armed));
            Assert.That(active, Is.Not.SameAs(armed).And.Not.SameAs(idle));
            Assert.That(armed.GetTexture("_MetallicGlossMap"), Is.SameAs(finish));
            Assert.That(At(cycle - 1, false), Is.SameAs(armed));
            Assert.That(At(cycle, true), Is.SameAs(active));
            Assert.That(At(cycle - warning - 1, false), Is.SameAs(idle));
        }

        [TestCase(DeviceKind.Mine, "Cross")]
        [TestCase(DeviceKind.ElectricFloor, "Spark")]
        public void CrossingMarksHaveTwoDistinctHeights(DeviceKind kind, string shape)
        {
            var view = Spawn(kind);
            var heights = new HashSet<float>();
            foreach (var part in view.GetComponentsInChildren<MeshFilter>(true))
                if (part.name == shape) heights.Add(part.transform.localPosition.y);
            Assert.That(heights.Count, Is.EqualTo(2));
        }

        [TestCase(DeviceKind.MovingPlatform)]
        [TestCase(DeviceKind.MovingWall)]
        public void PlacementMarkChangesShapeAndIncludesTravel(DeviceKind kind)
        {
            var spec = DeviceSpec.Default(kind);
            var view = Spawn(kind, true);
            var outline = view.transform.Find("Footprint").GetComponent<MeshFilter>();
            var sign = view.transform.Find("BuildMark").GetComponent<MeshFilter>();
            Assert.That(outline.transform.localScale.z, Is.EqualTo(spec.Depth + spec.Travel));
            Assert.That(outline.transform.localPosition.z, Is.EqualTo(spec.Travel / 2));
            var allowed = sign.sharedMesh;
            var solid = outline.sharedMesh;
            view.Show(Vector3.zero, 90, true, false, false);
            Assert.That(outline.sharedMesh, Is.Not.SameAs(solid));
            Assert.That(sign.sharedMesh, Is.Not.SameAs(allowed));
            view.Show(Vector3.zero, 180, true, false, true);
            Assert.That(outline.sharedMesh, Is.SameAs(solid));
            Assert.That(sign.sharedMesh, Is.SameAs(allowed));
        }

        [TestCase(DeviceKind.Mine, "Body/PressurePlate")]
        [TestCase(DeviceKind.BlinkPlatform, "Body")]
        [TestCase(DeviceKind.FakeFloor, "Body")]
        [TestCase(DeviceKind.ElectricFloor, "Body/Charge")]
        public void InactivePartAlsoHidesItsTrim(DeviceKind kind, string parent)
        {
            var view = Spawn(kind);
            var trim = Trim(view);
            Assert.That(trim.transform.parent, Is.SameAs(view.transform.Find(parent)));
            view.Show(Vector3.zero, 0, false, false, true);
            Assert.That(trim.gameObject.activeInHierarchy, Is.False);
            view.Show(Vector3.zero, 0, true, false, true);
            Assert.That(trim.gameObject.activeInHierarchy, Is.True);
        }

        [Test]
        public void AttachingTwiceDoesNotDuplicateOrEditSourceAndSkipsReplacedModel()
        {
            const DeviceKind kind = DeviceKind.MovingPlatform;
            var source = DeviceDefinition.Load(kind).Prefab;
            var plate = source.transform.Find("Body/Plate").GetComponent<MeshFilter>();
            var primitive = plate.sharedMesh;
            var view = Spawn(kind);
            var body = view.transform.Find("Body");
            var trim = Trim(view);
            ToyDeviceShell.Fit(kind, view.transform, body);
            Assert.That(Trim(view), Is.SameAs(trim));
            Assert.That(body.Find("Plate").GetComponent<MeshFilter>().sharedMesh, Is.Not.SameAs(primitive));
            Assert.That(plate.sharedMesh, Is.SameAs(primitive));

            var replacement = Object.Instantiate(source, fixture.transform);
            var customBody = replacement.transform.Find("Body");
            var customPlate = customBody.Find("Plate").GetComponent<MeshFilter>();
            customPlate.sharedMesh = trim.sharedMesh;
            ToyDeviceShell.Fit(kind, replacement.transform, customBody);
            Assert.That(customPlate.sharedMesh, Is.SameAs(trim.sharedMesh));
            Assert.That(customBody.Find(ToyDeviceShell.Part), Is.Null);
        }
    }
}
#endif
