#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseTerrainTests
    {
        private const float Dt = 1f / 60;
        private GameObject stage;
        private RaceCourse course;
        private CourseTerrain terrain;

        [SetUp]
        public void LoadMap()
        {
            stage = new GameObject("CourseTerrainFixture");
            stage.transform.position = Vector3.right * 600;
            course = Add<RaceCourse>("Environment/SkyFactory");
            terrain = new CourseTerrain(course);
        }

        private T Add<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project가 필요합니다.");
            return Object.Instantiate(prefab, stage.transform, false).GetComponent<T>();
        }

        [TearDown]
        public void Cleanup()
        {
            terrain.Dispose();
            stage.SetActive(false);
            Object.Destroy(stage);
        }

        private Ray Down(float x, float z) =>
            new Ray(stage.transform.TransformPoint(x, 10, z), Vector3.down);

        private static bool Hit(Ray ray) =>
            Physics.Raycast(ray, 12, 1, QueryTriggerInteraction.Ignore);

        [TestCase(-1)]
        [TestCase(1)]
        public void FactoryRibbonsCarryTheRunnerAndHideUnderTheWorkshop(int side)
        {
            var tile = FactoryRibbons.Lane(side);
            var start = stage.transform.TransformPoint(tile.X, .23f, 7.55f);
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(start, Quaternion.identity);
            Physics.SyncTransforms();
            var driver = new TrackDriver(tile, stage.transform.position);
            for (int i = 0; i < 700 && !driver.Finished; ++i)
                runner.Simulate(driver.Next(runner.transform.position), Dt);
            Assert.IsTrue(driver.Finished, runner.transform.position.ToString());
            Assert.That(runner.transform.position.y, Is.InRange(2.65f, 3.15f));
            var ray = Down(tile.X, 15);
            Assert.IsTrue(Physics.Raycast(ray, out var hit, 12, 1, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(1.5f, hit.point.y, .015f);
            Assert.That(hit.collider, Is.TypeOf<MeshCollider>());
            Assert.AreSame(((MeshCollider)hit.collider).sharedMesh, hit.collider.GetComponent<MeshFilter>().sharedMesh);
            terrain.Apply(CourseLayout.Empty());
            Assert.IsFalse(Hit(ray));
            terrain.Restore();
            Assert.IsTrue(Hit(ray));
        }

        private void ConfigureFactory(RoomSession room)
        {
            // 원점의 씬과 겹치지 않게 위로 옮기되 설치 격자의 월드 XZ는 그대로 둔다.
            stage.transform.position = Vector3.up * 48;
            Physics.SyncTransforms();
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            room.ConfigureBuild(SkyBuildField.Read(course), specs);
        }

        [TestCase(DeviceKind.FakeFloor, 9.5f, 9, 0)]
        [TestCase(DeviceKind.BlinkPlatform, -9.5f, 9, 0)]
        [TestCase(DeviceKind.MovingPlatform, 7, 9, 1)]
        [TestCase(DeviceKind.MovingWall, -4, 18, 3)]
        public void FactoryRibbonsRejectOnlyOverlappingPlacementPaths(DeviceKind kind, float x, float z, int turn)
        {
            using var room = new RoomSession();
            ConfigureFactory(room);
            Assert.IsTrue(room.StartLab(null, out var reason), reason);
            Assert.IsFalse(room.CanPlace(kind, x, z, turn, 0, 0, out _, out reason));
            Assert.AreEqual(BuildField.RibbonConflict, reason);
            room.Place(kind, x, z, turn, 0, 0);
            Assert.IsEmpty(room.Devices);
            Assert.AreEqual(BuildField.RibbonConflict, room.BuildMessage);
            Assert.IsTrue(room.CanPlace(DeviceKind.FakeFloor, 7, 9, 0, 0, 0, out _, out reason), reason);
            Assert.IsTrue(room.CanPlace(DeviceKind.JumpPad, 4, 11, 0, 0, 0, out _, out reason), reason);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void StoredFactoryDeviceReplacesOnlyItsRibbonUntilRemoved(int side)
        {
            using var room = new RoomSession();
            ConfigureFactory(room);
            var original = new CourseLayout();
            float y = course.transform.Find("01_Launch/FirstHop/Deck").GetComponent<BoxCollider>().bounds.max.y;
            original.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.FakeFloor, Position = new System.Numerics.Vector3(side * 9.5f, y, 9)
            });
            byte[] file = CourseCodec.Encode(original);
            Assert.IsTrue(room.StartLab(CourseCodec.Decode(file), out var reason), reason);
            terrain.Apply(room.Layout);
            Assert.IsFalse(Hit(Down(side * 11, 15)));
            Assert.IsTrue(Hit(Down(-side * 11, 15)));
            Assert.AreEqual(1, room.Devices.Count);
            CollectionAssert.AreEqual(file, CourseCodec.Encode(room.Layout));

            var moved = room.Layout.Clone();
            var device = moved.Devices[0];
            device.Position.X *= -1;
            moved.Devices[0] = device;
            Assert.IsFalse(room.TryPreviewLayout(moved, out _, out reason));
            Assert.AreEqual(BuildField.RibbonConflict, reason);
            Assert.IsFalse(new CourseWorkshop(room).Change(moved, out reason));
            var before = room.Layout;
            Assert.IsTrue(room.RemoveLabDevice(0));
            Assert.AreNotSame(before, room.Layout);
            terrain.Apply(room.Layout);
            Assert.IsTrue(Hit(Down(side * 11, 15)));
            Assert.IsTrue(Hit(Down(-side * 11, 15)));
            Assert.IsTrue(room.SetLabLayout(before, out reason), reason);
            terrain.Apply(room.Layout);
            Assert.IsFalse(Hit(Down(side * 11, 15)));
            terrain.Restore();
            Assert.IsTrue(Hit(Down(side * 11, 15)));
        }

        [TestCase(CourseTheme.Candy, -17, 18, 2)]
        [TestCase(CourseTheme.Bubble, -23, 22, 10)]
        [TestCase(CourseTheme.Midnight, -18, 26, 6)]
        [TestCase(CourseTheme.Express, -14, 16, 2)]
        public void ElevatedBendsFollowTheSharedCenterLine(CourseTheme theme, int x, int z, int h)
        {
            var map = CourseCodec.Decode(CourseCodec.Encode(OfficialCourses.Create(theme)));
            terrain.Apply(map);
            int index = map.Tiles.FindIndex(t => t.Kind == TileKind.Curve && t.X == x && t.Z == z);
            Assert.Greater(index, 1);
            var tile = map.Tiles[index];
            for (int i = 1; i < CurvedPath.Sections; i += 3)
            {
                var p = CurvedPath.Row(tile, i, 0);
                var ray = new Ray(stage.transform.TransformPoint(x + p.x, h + 1, z + p.z), Vector3.down);
                Assert.That(terrain.Pick(ray, true), Is.EqualTo(index));
                Assert.IsTrue(Physics.Raycast(ray, out var hit, 2, 1, QueryTriggerInteraction.Ignore));
                Assert.AreEqual(h, hit.point.y, .01f);
            }
        }

        [Test]
        public void LowDeckDisablesThePlinthWithoutChangingTheFloor()
        {
            var map = CourseLayout.Empty();
            map.Theme = CourseTheme.Candy;
            var tile = CourseTile.At(TileKind.Plaza, 16, 32, 8);
            map.Tiles.Add(tile);
            terrain.Apply(map);
            var ray = Down(16, 32);
            Assert.IsTrue(Physics.Raycast(ray, out var original, 3, 1, QueryTriggerInteraction.Ignore));
            var deck = original.collider.GetComponentInParent<MeshFilter>();
            var column = deck.sharedMesh;
            Assert.Less(column.bounds.min.y, -5f);
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 16, 32));
            terrain.Apply(map);
            Assert.GreaterOrEqual(deck.sharedMesh.bounds.min.y, -1.01f);
            Assert.IsTrue(Physics.Raycast(ray, out var hidden, 3, 1, QueryTriggerInteraction.Ignore));
            Assert.AreSame(original.collider, hidden.collider);
            Assert.AreEqual(original.point.y, hidden.point.y, .001f);
            map.Tiles.RemoveAt(3);
            terrain.Apply(map);
            Assert.AreSame(column, deck.sharedMesh);
        }

        [Test]
        public void CurvedColliderAndEditorPickAgreeEvenAfterReplacingTheTile()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, 0, 32));
            terrain.Apply(map);
            void Check(float x, float z, bool inside, float height = 0)
            {
                var ray = Down(x, z + 32);
                Assert.That(terrain.Pick(ray, true), Is.EqualTo(inside ? 2 : -1));
                Assert.That(Physics.Raycast(ray, out var hit, 12, 1, QueryTriggerInteraction.Ignore), Is.EqualTo(inside));
                if (!inside) return;
                Assert.That(hit.point.y, Is.EqualTo(height).Within(.04f));
                Assert.That(hit.normal.y, Is.GreaterThan(.9f));
            }
            Check(3.8f, 0, true);
            Check(3, 3, false);
            map.Tiles[2] = CourseTile.At(TileKind.Curve, 0, 32, 0, 1);
            terrain.Apply(map);
            Check(-4, -3, true);
            Check(-4, 2, false);
            map.Tiles[2] = CourseTile.At(TileKind.Spiral, 0, 32);
            terrain.Apply(map);
            Check(0, 0, false);
            Check(-5, -7, true);
            Check(5, 0, true, 3);
            Check(-5, 7, true, 6);
            map.Tiles[2] = CourseTile.At(TileKind.Step, 0, 32);
            terrain.Apply(map);
            Check(-5, 7, false);
            Check(0, 0, true);
        }

        [Test]
        public void EditingOnlyTheProfileReplacesTheRaycastAndKeepsTheOriginalCopy()
        {
            var map = CourseLayout.Empty();
            var round = CourseTile.At(TileKind.RoundIsland, 0, 32, 1).Shaped(12, 8, -7, 0);
            map.Tiles.Add(round);
            map.Tiles.Add(round);
            var other = round;
            other.X = 24;
            map.Tiles[3] = other;
            terrain.Apply(map);
            Assert.IsFalse(Hit(Down(4, 34)));
            map.Tiles[2] = round.Shaped(12, 8, 7, 0);
            terrain.Apply(map);
            Assert.IsTrue(Hit(Down(4, 34)));
            Assert.IsFalse(Hit(Down(28, 34)));
            var curve = CourseTile.At(TileKind.Curve, 0, 32, 1).Shaped(12, 20, 6, 4);
            map.Tiles[2] = curve;
            terrain.Apply(map);
            Assert.IsTrue(Physics.Raycast(Down(3, 27), out var contact, 12, 1));
            Assert.AreEqual(2, contact.point.y, .04f);
            curve = curve.Shaped(12, 20, -6, 6);
            map.Tiles[2] = curve;
            terrain.Apply(map);
            Assert.IsFalse(Hit(Down(3, 27)));
            Assert.IsTrue(Physics.Raycast(Down(-3, 27), out contact, 12, 1));
            Assert.AreEqual(2.5f, contact.point.y, .04f);
            var helix = CourseTile.At(TileKind.Spiral, 0, 32).Shaped(22, 22, 8, 8);
            map.Tiles[2] = helix;
            terrain.Apply(map);
            Assert.AreEqual(2, terrain.Pick(Down(-8, 42), true));
            Assert.IsTrue(Physics.Raycast(Down(-8, 42), out contact, 12, 1));
            Assert.AreEqual(8, contact.point.y, .04f);
            Assert.IsFalse(Hit(Down(0, 32)));
        }

        [Test]
        public void EditingTwiceAndRestoringDoesNotLeaveFloorOrPreviewCollision()
        {
            var start = course.Spawn;
            var finish = course.Goal;
            var hidden = new GameObject("Hidden");
            hidden.transform.SetParent(course.transform, false);
            hidden.SetActive(false);
            var ray = Down(0, 12);
            var map = CourseLayout.Empty();
            terrain.Apply(map);
            Assert.That(Hit(ray), Is.False);
            var deck = CourseTile.At(TileKind.Deck, 0, 12, 2);
            terrain.Preview(deck, true);
            Assert.That(Hit(ray), Is.False);
            Assert.That(map.Put(deck, out _), Is.True);
            terrain.Apply(map);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(2));
            Assert.That(Physics.Raycast(ray, out var hit, 12), Is.True);
            Assert.That(hit.point.y, Is.EqualTo(2).Within(.001f));
            Assert.That(map.RemoveAt(2), Is.True);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(-1));
            Assert.That(Hit(ray), Is.False);
            terrain.Restore();
            Assert.That(Hit(ray), Is.True);
            Assert.That(course.Spawn, Is.SameAs(start));
            Assert.That(course.Goal, Is.SameAs(finish));
            Assert.That(hidden.activeSelf, Is.False);
        }

        [Test]
        public void MovedPlazasSupportAllSixteenPositionsAndRetargetGoal()
        {
            var map = CourseLayout.Empty();
            map.Put(CourseTile.At(TileKind.Start, -14, 0), out _);
            map.Put(CourseTile.At(TileKind.Finish, 7, 111), out _);
            terrain.Apply(map);
            Assert.That(course.Spawn.localPosition.x, Is.EqualTo(-14));
            for (int i = 0; i < 16; ++i)
                Assert.That(Hit(Down(-14 - 3 + (i % 4) * 2, -(i / 4) * 1.55f)), Is.True);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(7, 1, 111)), Is.True);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(-5, 1, 111)), Is.False);
            terrain.Apply(null);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(-5, 1, 112)), Is.True);
        }

        [TestCase(TileKind.Stairs)]
        [TestCase(TileKind.Ramp)]
        public void InclineMatchesSurfaceAndPickingInEveryDirection(TileKind kind)
        {
            for (int turn = 0; turn < 4; ++turn)
            {
                var layout = CourseLayout.Empty();
                var tile = CourseTile.At(kind, 0, 45, 1, turn);
                layout.Tiles.Add(tile);
                terrain.Apply(layout);
                Vector3 dir = PlayerMotor.ToUnity(DeviceEffects.Forward(turn));
                foreach (float offset in new[] { -2f, 0f, 2f })
                {
                    float x = dir.x * offset, z = dir.z * offset + tile.Z;
                    var ray = Down(x, z);
                    Assert.That(terrain.Pick(ray, true), Is.EqualTo(2));
                    Assert.That(Physics.Raycast(ray, out var hit, 12, 1, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(hit.point.y, Is.EqualTo(tile.SurfaceHeight(x, z)).Within(.002f));
                }
            }
        }

        [Test]
        public void DecorationsRemainSelectableWithoutLeavingCollidersInReusedPieces()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 32));
            map.Tiles.Add(CourseTile.At(TileKind.Piston, 8, 32));
            terrain.Apply(map);
            Assert.That(Hit(Down(8, 32)), Is.True);
            foreach (var kind in new[] { TileKind.Flag, TileKind.Sign, TileKind.Pinwheel, TileKind.Balloon })
            {
                map.Tiles[3] = CourseTile.At(kind, 8, 32);
                terrain.Apply(map);
                terrain.Animate(1.25f);
                Assert.That(Hit(Down(8, 32)), Is.False);
                Assert.That(terrain.Pick(Down(8, 32)), Is.EqualTo(3));
                Assert.That(terrain.Pick(Down(8, 32), true), Is.EqualTo(-1));
                map.Tiles[3] = CourseTile.At(kind, 0, 32);
                terrain.Apply(map);
                Assert.That(terrain.Pick(Down(0, 32)), Is.EqualTo(3));
                Assert.That(terrain.Pick(Down(0, 32), true), Is.EqualTo(2));
            }
            map.Tiles[3] = CourseTile.At(TileKind.Truss, 8, 32);
            terrain.Apply(map);
            Assert.That(Hit(Down(8, 32)), Is.True);
        }

        [TestCase(TileKind.Wall, 2.8f)]
        [TestCase(TileKind.Railing, 1.1f)]
        public void ResizedBarrierBlocksMovementAndReturnsItsFloorToThePool(TileKind kind, float expected)
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 34).Sized(12, 12));
            map.Tiles.Add(CourseTile.At(kind, 0, 34, 0, 1).Sized(0, 10));
            terrain.Apply(map);
            var ray = Down(4, 34);
            Assert.That(terrain.Pick(ray), Is.EqualTo(3));
            Assert.That(terrain.Pick(ray, true), Is.EqualTo(2));
            Assert.That(Physics.Raycast(ray, out var top, 12, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(top.point.y, Is.EqualTo(expected).Within(.002f));
            var from = stage.transform.TransformPoint(0, .55f, 31);
            Assert.That(Physics.Raycast(from, Vector3.forward, out var hit, 5, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(hit.distance, Is.EqualTo(2.8f).Within(.002f));
            map.Tiles[3] = CourseTile.At(TileKind.Checkpoint, 0, 34);
            terrain.Apply(map);
            Assert.That(terrain.Pick(Down(0, 34)), Is.EqualTo(3));
            Assert.That(terrain.Pick(Down(0, 34), true), Is.EqualTo(2));
            Assert.That(Physics.Raycast(from, Vector3.forward, 5, 1, QueryTriggerInteraction.Ignore), Is.False);
            Assert.That(Physics.Raycast(ray, out top, 12, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(top.point.y, Is.EqualTo(0).Within(.002f));
        }

        [Test]
        public void ChangingOnlySizeUpdatesThePooledMeshAndColliderAndRaisedGates()
        {
            var map = CourseLayout.Empty();
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, 0, 20);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, CourseLayout.FinishZ, 14);
            map.Tiles.Add(CourseTile.At(TileKind.Ramp, 0, 35, 1, 1));
            terrain.Apply(map);
            Assert.That(course.Spawn.localPosition.y, Is.EqualTo(20.12f).Within(.001f));
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(0, 15, CourseLayout.FinishZ)), Is.True);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(0, 1, CourseLayout.FinishZ)), Is.False);
            var ray = Down(6, 37);
            Assert.That(terrain.Pick(ray), Is.EqualTo(-1));
            map.Tiles[2] = map.Tiles[2].Sized(8, 16);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(2));
            Assert.That(Physics.Raycast(ray, out var hit, 12, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(hit.point.y, Is.EqualTo(2.75f).Within(.002f));
            var mesh = hit.collider.GetComponentInParent<MeshFilter>().sharedMesh;
            Assert.That(mesh.bounds.size.x, Is.EqualTo(8).Within(.002f));
            Assert.That(mesh.bounds.size.z, Is.EqualTo(16).Within(.002f));
            map.Tiles[2] = map.Tiles[2].Sized(4, 8);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(-1));
        }

        [TestCase(1)]
        [TestCase(-1)]
        [TestCase(0)]
        public void RouteRunnerPassesBothGatesAndJumpsTheMiddleGap(int direction)
        {
            var map = direction == 1 ? CourseRoutes.Climb() :
                direction == -1 ? CourseRoutes.Descent() : CourseRoutes.Straight();
            terrain.Apply(CourseCodec.Decode(CourseCodec.Encode(map)));
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            Physics.SyncTransforms();
            bool jumped = false, airborne = false;
            int gates = 0;
            for (int tick = 0; tick < 1500; ++tick)
            {
                var p = runner.transform.position;
                bool jump = !jumped && p.z >= 47;
                jumped |= jump;
                runner.Simulate(new PlayerCommand(Vector3.forward, true, jump, false), Dt);
                if (p.z > 50 && p.z < 51 && !runner.IsGrounded) airborne = true;
                foreach (var gate in map.Tiles)
                    if (gate.Kind == TileKind.Checkpoint && p.z < gate.Z && runner.transform.position.z >= gate.Z &&
                        Mathf.Abs(runner.transform.position.y - gate.Height) < .3f) ++gates;
                if (course.ContainsGoal(runner.Center)) break;
                if (runner.transform.position.y < course.FallY) Assert.Fail(map.Name + " 추락 " + p);
            }
            Assert.That(gates, Is.EqualTo(2), map.Name);
            Assert.That(airborne, Is.True, map.Name);
            Assert.That(course.ContainsGoal(runner.Center), Is.True, map.Name + " " + runner.transform.position);
        }

        [Test]
        public void RotatedGatesRetainTheirOwnDirectionAndMovedGoalBounds()
        {
            var map = CourseLayout.Empty();
            map.Tiles[0] = CourseTile.At(TileKind.Start, -103, -155, 140, 3);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 160, 112, 200, 1);
            terrain.Apply(map);
            Assert.That(course.Spawn.localPosition, Is.EqualTo(new Vector3(-103, 140.12f, -155)));
            Assert.That(Vector3.Dot(course.Spawn.forward, Vector3.left), Is.GreaterThan(.999f));
            Assert.That(Vector3.Dot(course.Goal.transform.forward, Vector3.right), Is.GreaterThan(.999f));
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(160, 201, 118)), Is.True);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(166, 201, 112)), Is.False);
            Assert.That(course.CrossedGoal(stage.transform.TransformPoint(153, 201, 112),
                stage.transform.TransformPoint(167, 201, 112)), Is.True);
        }

        [Test]
        public void ClippingUpperFloorChangesRaySelectionAndTintWithoutChangingShape()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, -36, 132, 10, 0, 3));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, -36, 132, 80, 0, 4));
            terrain.Apply(map);
            var ray = new Ray(stage.transform.TransformPoint(-36, 220, 132), Vector3.down);
            Assert.That(terrain.Pick(ray), Is.EqualTo(3));
            Assert.That(terrain.Pick(ray, true, 10), Is.EqualTo(2));
            terrain.SetCeiling(40);
            Assert.That(terrain.Pick(ray), Is.EqualTo(2));
            Assert.That(Physics.Raycast(ray, out var lower, 300, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(lower.point.y, Is.EqualTo(10).Within(.005f));
            var original = lower.collider.GetComponentInParent<MeshRenderer>().sharedMaterial;
            map.Tiles[2] = CourseTile.At(TileKind.Deck, -36, 132, 10, 0, 6);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(2));
            Assert.That(lower.collider.GetComponentInParent<MeshRenderer>().sharedMaterial, Is.Not.SameAs(original));
            terrain.SetCeiling(float.PositiveInfinity);
            Assert.That(terrain.Pick(ray), Is.EqualTo(3));
            Assert.That(Physics.Raycast(ray, out var upper, 300, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(upper.point.y, Is.EqualTo(80).Within(.005f));
        }

        [Test]
        public void EditingOneTileAtCapacityLeavesOtherTransformsAndHiddenCollidersAlone()
        {
            var map = CourseLayout.Empty();
            for (int i = 0; i < CourseLayout.MaxTiles - 2; ++i)
                map.Tiles.Add(CourseTile.At(TileKind.Step, 150 + i % 10 * 4, -200 + i / 10 * 4, 20));
            terrain.Apply(map);
            terrain.SetCeiling(20, true);
            var ray = new Ray(stage.transform.TransformPoint(150, 40, -200), Vector3.down);
            Assert.That(Physics.Raycast(ray, out var hit, 30, 1, QueryTriggerInteraction.Ignore), Is.True);
            var piece = hit.collider.transform.parent;
            piece.hasChanged = false;
            for (int i = 0; i < 40; ++i)
            {
                var tile = map.Tiles[3 + i];
                tile.Height = 0;
                map.Tiles[3 + i] = tile;
                terrain.Apply(map);
                Assert.That(piece.hasChanged, Is.False);
                Assert.That(terrain.Pick(Down(tile.X, tile.Z)), Is.EqualTo(-1));
            }
            terrain.SetCeiling(float.PositiveInfinity);
            Assert.That(terrain.Pick(Down(154, -200)), Is.EqualTo(3));
        }

        [TestCase(CourseTheme.Candy)]
        [TestCase(CourseTheme.Clockwork)]
        [TestCase(CourseTheme.Bubble)]
        [TestCase(CourseTheme.Midnight)]
        [TestCase(CourseTheme.Express)]
        [TestCase(CourseTheme.Scrap)]
        public void OfficialTerrainHasARouteFromSpawnToFinish(CourseTheme theme)
        {
            var map = OfficialCourses.Create(theme);
            terrain.Apply(CourseCodec.Decode(CourseCodec.Encode(map)));
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            Physics.SyncTransforms();

            // 기본 지형의 연결성만 검사한다. 중립 장치를 시뮬레이션하지 않고 비눗방울 만의 발사대 자리에서도 직접 점프한다.
            void RunTo(int x, int z, float jumpAt = float.PositiveInfinity)
            {
                var target = stage.transform.TransformPoint(x, 0, z);
                for (int tick = 0; tick < 2500; ++tick)
                {
                    var p = runner.transform.position;
                    if (p.y < course.FallY) Assert.Fail(theme + " 추락 " + p);
                    var delta = target - p;
                    delta.y = 0;
                    if (delta.sqrMagnitude < .65f)
                    {
                        // 좁은 환승길에서도 다음 입력을 주기 전에 광장 중앙에서 제동한다.
                        for (int pause = 0; pause < 16; ++pause) runner.Simulate(default, Dt);
                        return;
                    }
                    bool jump = p.z >= jumpAt;
                    if (jump) jumpAt = float.PositiveInfinity;
                    runner.Simulate(new PlayerCommand(delta.normalized, true, jump, false), Dt);
                }
                Assert.Fail(theme + " 도달 실패 " + target + " 현재 " + runner.transform.position);
            }

            // 공식 경로의 광장은 통과 순서대로 저장된다. 지름길이나 구조용 발판은 건너뛴다.
            int previousEdge = 0;
            // 본선 뒤의 선택 경로는 결승으로 향하는 순서에 섞지 않는다.
            int routeEnd = map.Tiles.FindIndex(t => t.IsTrap);
            Assert.Greater(routeEnd, 1);
            for (int i = 0; i < routeEnd; ++i)
            {
                var tile = map.Tiles[i];
                if (tile.Kind is TileKind.Curve or TileKind.Spiral)
                {
                    var track = new TrackDriver(tile, stage.transform.position, theme == CourseTheme.Scrap);
                    for (int t = 0; t < 900 && !track.Finished; ++t)
                        runner.Simulate(track.Next(runner.transform.position), Dt);
                    Assert.IsTrue(track.Finished, theme + " " + runner.transform.position);
                    continue;
                }
                if (tile.Kind != TileKind.Plaza) continue;
                if (theme == CourseTheme.Midnight && tile.Z == 116)
                {
                    RunTo(-4, 97);
                    RunTo(-4, 111);
                }
                RunTo(tile.X, tile.Z, theme == CourseTheme.Bubble ? previousEdge - 1 : float.PositiveInfinity);
                Assert.That(runner.transform.position.y, Is.EqualTo(tile.Height).Within(.4f), tile.ToString());
                previousEdge = tile.Z + tile.Length / 2;
            }
            var goal = map.Tiles[1];
            RunTo(goal.X, goal.Z, theme == CourseTheme.Bubble ? previousEdge - 1 : float.PositiveInfinity);
            Assert.That(course.ContainsGoal(runner.Center), Is.True, runner.transform.position.ToString());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ChallengeCourseCanFinishWithLiveNeutralDevices(int index)
        {
            // 활성 씬에 남아 있을 수 있는 원본 코스를 피한다. 지형과 장치를 같은 거리만큼 평행 이동한다.
            const int offset = -128;
            var map = ChallengeCourses.Create(index);
            stage.transform.position = Vector3.zero;
            for (int i = 0; i < map.Tiles.Count; ++i)
            {
                var tile = map.Tiles[i];
                tile.X += offset;
                map.Tiles[i] = tile;
            }
            for (int i = 0; i < map.Devices.Count; ++i)
            {
                var device = map.Devices[i];
                device.Position.X += offset;
                if (device.Kind == DeviceKind.TeleportPortal) device.Exit.X += offset;
                map.Devices[i] = device;
            }
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out string reason), Is.True, reason);
            terrain.Apply(room.Layout);
            room.SetLabPlaying(true);
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            using var race = new NetworkRace(room, course, runner);
            Physics.SyncTransforms();

            // 목표점과 점프 입력만 지정한다. 낙하, 장치 효과와 결승 판정은 실제 실험실 주행 경로를 쓴다.
            void Run(float x, float z, float jumpRemaining = 0)
            {
                var target = new Vector3(offset + x, 0, z);
                for (int tick = 0; tick < 1100; ++tick)
                {
                    if (room.Players[0].FinishPlace > 0) return;
                    var delta = target - runner.transform.position;
                    delta.y = 0;
                    if (delta.sqrMagnitude < .8f)
                    {
                        for (int stop = 0; stop < 8; ++stop) race.Simulate(default, false);
                        return;
                    }
                    bool jump = delta.magnitude < jumpRemaining;
                    if (jump) jumpRemaining = 0;
                    race.Simulate(new PlayerCommand(delta.normalized, true, jump, false), false);
                }
                Assert.Fail(map.Name + " 도달 실패 " + target + " 현재 " + runner.transform.position);
            }

            if (index == 0)
            {
                // 모퉁이까지 21m 남았을 때 발판 유무와 관계없이 빈틈을 뛰어넘는다.
                foreach (var tile in map.Tiles)
                {
                    if (tile.Kind == TileKind.Spiral)
                    {
                        var track = new TrackDriver(tile);
                        for (int t = 0; t < 450 && !track.Finished; ++t)
                            race.Simulate(track.Next(runner.transform.position), false);
                        Assert.IsTrue(track.Finished, runner.transform.position.ToString());
                    }
                    if (tile.Kind == TileKind.Plaza) Run(tile.X - offset, tile.Z, 21);
                }
                Run(0, -8, 21);
            }
            else if (index == 1)
            {
                // 붉은 착지 지점 옆의 민트색 디딤돌을 거친다.
                int x = 0, z = -8;
                int[] headings = { 0, 1, 0, 3 };
                for (int bay = 0; bay < 4; bay++)
                {
                    int turn = headings[bay], dx = turn == 3 ? -1 : turn, dz = turn == 0 ? 1 : 0;
                    void Steer(int across, int along) => Run(x + across * dz + along * dx, z - across * dx + along * dz);
                    int side = bay % 2 == 0 ? 1 : -1;
                    Steer(side * 6, 9);
                    Steer(side * 6, 33);
                    Steer(side * 2, 40);
                    Steer(side * 2, 61);
                    x += dx * 72;
                    z += dz * 72;
                    Run(x, z);
                }
            }
            else
            {
                Run(0, 6);
                Run(21, 6);
                Run(21, 206);
                Run(0, 206);
                Run(0, 220);
            }
            Assert.That(room.Players[0].FinishPlace, Is.EqualTo(1), map.Name);
            Assert.That(room.Players[0].Respawns, Is.Zero);
        }

        [Test]
        public void TowerRunnerClimbsToTwoHundredMetersWithoutTeleporting()
        {
            var map = CourseRoutes.Tower();
            terrain.Apply(CourseCodec.Decode(CourseCodec.Encode(map)));
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            Physics.SyncTransforms();
            // 각 모퉁이 중앙만 향해 달린다. 중간에 텔레포트나 리스폰 없이 100개 경사를 모두 넘는다.
            var bends = new[]
            {
                new Vector3(0, 0, 32), new Vector3(32, 0, 32),
                new Vector3(32, 0, 0), new Vector3(0, 0, 0)
            };
            int corners = 0;
            for (int tick = 0; tick < 12000; ++tick)
            {
                var target = corners < 24 ? stage.transform.TransformPoint(bends[corners % bends.Length])
                    : course.Goal.transform.position;
                var p = runner.transform.position;
                Vector3 delta = target - p;
                delta.y = 0;
                if (corners < 24 && delta.sqrMagnitude < .8f)
                {
                    ++corners;
                    Assert.That(p.y, Is.EqualTo(corners * 8).Within(.45f), "모퉁이 " + corners);
                    continue;
                }
                runner.Simulate(new PlayerCommand(delta.normalized, true, false, false), Dt);
                if (course.ContainsGoal(runner.Center)) break;
                if (p.y < corners * 8 - 2) Assert.Fail("나선탑 추락 " + p);
            }
            Assert.That(corners, Is.EqualTo(24), runner.transform.position.ToString());
            Assert.That(course.ContainsGoal(runner.Center), Is.True, runner.transform.position.ToString());
        }

        [Test]
        public void FestivalRunnerClimbsBothSlopesAndJumpsToFinish()
        {
            terrain.Apply(CourseLayout.Festival());
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            Physics.SyncTransforms();
            bool jumped = false, firstBridge = false, secondBridge = false;
            for (int tick = 0; tick < 1600; ++tick)
            {
                Vector3 p = runner.transform.position;
                if (p.z > 28 && p.z < 36 && p.y > 1.95f && runner.IsGrounded) firstBridge = true;
                if (p.z > 70 && p.z < 78 && p.y > 1.95f && runner.IsGrounded) secondBridge = true;
                bool jump = !jumped && p.z >= 91.15f;
                jumped |= jump;
                runner.Simulate(new PlayerCommand(Vector3.forward, false, jump, false), Dt);
                if (course.ContainsGoal(runner.Center)) break;
                if (runner.transform.position.y < course.FallY) Assert.Fail("하늘 축제길 추락 " + p);
            }
            Assert.That(firstBridge && secondBridge && jumped, Is.True, runner.transform.position.ToString());
            Assert.That(course.ContainsGoal(runner.Center), Is.True);
        }

        [Test]
        public void RunnerWalksAndJumpsThroughTheTemplate()
        {
            terrain.Apply(CourseLayout.Template());
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            Physics.SyncTransforms();
            float[] takeoffs = { 17.2f, 27.2f, 67.2f, 73.2f, 93.2f };
            int next = 0;
            for (int tick = 0; tick < 1600; ++tick)
            {
                bool jump = next < takeoffs.Length && runner.transform.position.z >= takeoffs[next];
                if (jump)
                {
                    Assert.That(runner.IsGrounded, Is.True, "점프 지점 " + takeoffs[next]);
                    next++;
                }
                runner.Simulate(new PlayerCommand(Vector3.forward, false, jump, false), Dt);
                if (course.ContainsGoal(runner.Center)) break;
                if (runner.transform.position.y < course.FallY)
                    Assert.Fail("템플릿 추락 " + runner.transform.position);
            }
            Assert.That(next, Is.EqualTo(takeoffs.Length));
            Assert.That(course.ContainsGoal(runner.Center), Is.True);
        }
    }
}
#endif
