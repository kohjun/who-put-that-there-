#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class BubbleHarborTests
    {
        private GameObject course;
        private SkyFactoryMotion motion;
        private CourseLayout map;

        [SetUp]
        public void SetUp()
        {
            course = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/SkyFactory.prefab"));
            motion = new SkyFactoryMotion(course.transform);
            map = OfficialCourses.Create(CourseTheme.Bubble);
        }

        [TearDown]
        public void TearDown()
        {
            motion.Dispose();
            Object.Destroy(course);
        }

        [Test]
        public void BlenderKitSharesMeshesAndPaintWithoutNewCollisionOrPlayState()
        {
            var tiles = map.Tiles.ToArray();
            var devices = map.Devices.ToArray();
            motion.Tick(0, false, map);
            var harbor = course.transform.Find("BubbleHarbor");
            Assert.IsNotNull(harbor);
            Assert.IsEmpty(harbor.GetComponentsInChildren<Collider>(true));
            var pieces = harbor.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(15, pieces.Length);
            var unique = pieces.Select(p => p.sharedMesh).Distinct().ToArray();
            Assert.AreEqual(4, unique.Length);
            Assert.Less(unique.Sum(m => m.GetIndexCount(0) / 3L), 24000);
            var paint = pieces[0].GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual("HarborPaint", paint.GetTexture("_BaseMap").name);
            foreach (var piece in pieces)
            {
                Assert.AreEqual(LayerMask.NameToLayer("Ignore Raycast"), piece.gameObject.layer);
                Assert.AreSame(paint, piece.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreEqual(1, piece.sharedMesh.subMeshCount);
                if (piece.name != "Pump" && piece.name != "Impeller") continue;
                var bounds = piece.GetComponent<MeshRenderer>().bounds;
                Assert.Less(bounds.max.y, 8);
                Assert.Greater(bounds.min.y, 5);
            }
            CollectionAssert.AreEqual(tiles, map.Tiles);
            CollectionAssert.AreEqual(devices, map.Devices);
        }

        [Test]
        public void HarborHidesWhileBuildingAndRechecksSameSlotEditsAndQuality()
        {
            motion.Tick(0, true, map);
            Assert.IsNull(course.transform.Find("BubbleHarbor"));
            motion.Tick(1, false, map);
            var harbor = course.transform.Find("BubbleHarbor");
            var skipper = harbor.Find("Skipper");
            var pump = harbor.Find("Pump");
            Assert.IsTrue(skipper.gameObject.activeInHierarchy);
            motion.Tick(2, true, map);
            Assert.IsFalse(harbor.gameObject.activeInHierarchy);
            map.Tiles.Add(CourseTile.At(TileKind.Step, 4, 39, 8));
            motion.Tick(3, false, map);
            Assert.IsFalse(skipper.gameObject.activeSelf);
            map.Tiles[map.Tiles.Count - 1] = CourseTile.At(TileKind.Step, 30, 39, 8);
            motion.Tick(4, false, map);
            Assert.IsTrue(skipper.gameObject.activeInHierarchy);
            using (var quality = new VisualBudget())
            {
                quality.Apply(true);
                motion.Tick(5, false, map);
                Assert.IsTrue(skipper.gameObject.activeInHierarchy);
                Assert.IsFalse(pump.gameObject.activeInHierarchy);
                Assert.AreEqual(ShadowCastingMode.Off, skipper.GetComponent<MeshRenderer>().shadowCastingMode);
            }
            motion.Tick(6, false, map);
            Assert.IsTrue(pump.gameObject.activeInHierarchy);
            Assert.AreEqual(ShadowCastingMode.On, skipper.GetComponent<MeshRenderer>().shadowCastingMode);
            motion.Tick(7, false, OfficialCourses.Create(CourseTheme.Candy));
            Assert.IsFalse(harbor.gameObject.activeSelf);
        }

        [Test]
        public void FoamUsesTheRoomClockAndHidesForConstructionAndEconomy()
        {
            var shader = Resources.Load<Shader>("Factory/HarborFoam");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var snapshot = LandmarkSignal.Race(51, new[] { new RoomPlayer() }, map);
            motion.Tick(700, false, map, snapshot);
            var foam = course.transform.Find("HarborFoam");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !shader.isSupported)
            {
                Assert.IsFalse(foam);
                return;
            }
            Assert.IsTrue(foam);
            Assert.IsEmpty(foam.GetComponentsInChildren<Collider>(true));
            var material = foam.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(snapshot.Seconds, material.GetFloat("_Seconds"), .001f);
            motion.Tick(701, true, map);
            Assert.IsFalse(foam.gameObject.activeSelf);
            using var budget = new VisualBudget();
            budget.Apply(true);
            motion.Tick(702, false, map);
            Assert.IsFalse(foam.gameObject.activeSelf);
            budget.Apply(false);
            motion.Tick(703, false, map);
            Assert.IsTrue(foam.gameObject.activeSelf);
            Assert.AreEqual(703, material.GetFloat("_Seconds"), .001f);
            map.Tiles.Add(CourseTile.At(TileKind.Step, 11, 1, 8));
            motion.Tick(704, false, map);
            Assert.IsFalse(foam.gameObject.activeSelf);
        }

        [Test]
        public void HostTickDrivesBothBoatAndOpposedImpellersIndependentlyOfFrameTime()
        {
            var snapshot = LandmarkSignal.Race(51, new[] { new RoomPlayer() }, map);
            motion.Tick(700, false, map, snapshot);
            var harbor = course.transform.Find("BubbleHarbor");
            var boat = harbor.Find("Skipper");
            var blades = harbor.GetComponentsInChildren<MeshFilter>().Where(p => p.name == "Impeller").ToArray();
            Vector3 position = boat.localPosition;
            Quaternion left = blades[0].transform.localRotation, right = blades[1].transform.localRotation;
            motion.Tick(snapshot.Seconds + .5f, false, map);
            Assert.AreNotEqual(position, boat.localPosition);
            var a = Quaternion.Inverse(left) * blades[0].transform.localRotation;
            var b = Quaternion.Inverse(right) * blades[1].transform.localRotation;
            Assert.AreEqual(61, Quaternion.Angle(Quaternion.identity, a), .03);
            Assert.Less(Quaternion.Angle(a, Quaternion.Inverse(b)), .1f);
            motion.Tick(1, false, map, snapshot);
            Assert.AreEqual(position, boat.localPosition);
            Assert.AreEqual(left, blades[0].transform.localRotation);
            motion.Restore();
            Assert.IsFalse(harbor.gameObject.activeSelf);
        }
    }
}
#endif
