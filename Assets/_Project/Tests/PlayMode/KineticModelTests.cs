#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class KineticModelTests
    {
        [TestCase(KineticKind.Rotor)]
        [TestCase(KineticKind.Train)]
        [TestCase(KineticKind.Tower)]
        public void SharedPaintNeverTakesOwnershipOfTheRideSurface(KineticKind kind)
        {
            var a = new GameObject("TestA");
            var b = new GameObject("TestB");
            try
            {
                a.SetActive(false);
                a.transform.SetPositionAndRotation(new Vector3(9, 8, 7), Quaternion.Euler(0, 90, 0));
                var initial = a.transform.localToWorldMatrix;
                using var first = new KineticModel(a.transform, kind);
                using var second = new KineticModel(b.transform, kind);
                first.Tick(.75f, .5f);
                Assert.That(a.activeSelf, Is.False);
                Assert.That(a.transform.localToWorldMatrix, Is.EqualTo(initial));
                var filters = a.GetComponentsInChildren<MeshFilter>(true);
                var parts = b.GetComponentsInChildren<MeshFilter>(true);
                Assert.That(filters.Length, Is.GreaterThan(1));
                Assert.That(filters.Select(f => f.sharedMesh), Is.EqualTo(parts.Select(f => f.sharedMesh)));
                Assert.That(filters.All(f => f.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast")), Is.True);
                Assert.That(a.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(a.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                foreach (var mesh in filters.Select(f => f.sharedMesh).Distinct())
                {
                    Assert.That(mesh.vertexCount, Is.InRange(3, 65534));
                    Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                    Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                    Assert.That(mesh.uv.All(p => p.x > 0 && p.x < 1), Is.True);
                }
                var paint = parts[0].GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(filters.All(f => f.GetComponent<MeshRenderer>().sharedMaterial == paint), Is.True);
                first.Dispose();
                first.Dispose();
                Assert.That(a.transform.Find("KineticModel").gameObject.activeSelf, Is.False);
                second.Tick(.25f, 0);
                Assert.That(parts[0].gameObject.activeInHierarchy, Is.True);
                Assert.That(paint && parts[0].sharedMesh, Is.True);
            }
            finally
            {
                Object.Destroy(a);
                Object.Destroy(b);
            }
        }

        [Test]
        public void WheelsRodsAndExhaustFollowTheSameShuttle()
        {
            var car = new GameObject("Shuttle");
            try
            {
                using var model = new KineticModel(car.transform, KineticKind.Train);
                var body = car.transform.Find("KineticModel");
                var wheel = body.Find("Wheelset");
                var cranks = body.Find("Crank");
                var vapour = body.Find("Steam");
                var origin = vapour.localPosition;
                var wheelMesh = wheel.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(wheel.localPosition.y + wheelMesh.bounds.min.y, Is.EqualTo(-7f).Within(.001f));
                model.Tick(.125f, 0);
                var spin = wheel.localRotation;
                var pin = cranks.localPosition;
                Assert.That(vapour.localPosition.y, Is.GreaterThan(origin.y));
                Assert.That(vapour.localPosition.z, Is.LessThan(origin.z));
                model.Tick(.5f, 0);
                Assert.That(Quaternion.Angle(wheel.localRotation, spin), Is.GreaterThan(1));
                Assert.That(Vector3.Distance(pin, cranks.localPosition), Is.GreaterThan(.01f));
                // 복편의 같은 지점이면 주행 방향과 무관하게 차륜과 크랭크가 같은 자세다.
                model.Tick(.875f, 0);
                Assert.That(Quaternion.Angle(wheel.localRotation, spin), Is.LessThan(.1f));
                Assert.That(Vector3.Distance(pin, cranks.localPosition), Is.LessThan(.001f));
                model.Tick(0, 0);
                Assert.That(vapour.localPosition, Is.EqualTo(origin));
            }
            finally { Object.Destroy(car); }
        }

        [Test]
        public void RoofWarnsBeforeBreakingAndRestoresEveryPanelAfterRewind()
        {
            var block = new GameObject("Tower");
            try
            {
                using var model = new KineticModel(block.transform, KineticKind.Tower);
                var root = block.transform.Find("KineticModel");
                var danger = root.Find("Fracture").gameObject;
                var dial = root.Find("CountdownDial").gameObject;
                var panels = root.Cast<Transform>().Where(t => t.name == "RoofQuarter" || t.name == "BayWindows").ToArray();
                Assert.That(panels.Length, Is.EqualTo(12));
                var originals = panels.Select(t => t.localToWorldMatrix).ToArray();
                Assert.That(danger.activeSelf, Is.False);
                Assert.That(dial.activeSelf, Is.True);
                model.Tick(.52f, 0);
                Assert.That(danger.activeSelf, Is.True);
                Assert.That(dial.activeSelf, Is.False);
                model.Tick(.83f, 1);
                Assert.That(danger.activeSelf, Is.False);
                for (int i = 0; i < panels.Length; ++i)
                    Assert.That(panels[i].localPosition.y, Is.LessThan(originals[i].m13));
                model.Tick(.96f, .33f);
                model.Tick(0, 0);
                Assert.That(panels.Select(t => t.localToWorldMatrix), Is.EqualTo(originals));
                Assert.That(dial.activeSelf, Is.True);
            }
            finally { Object.Destroy(block); }
        }

        [Test]
        public void TransferStripsFollowTheClockAtBothStopsAndDuringRewind()
        {
            var pivot = new GameObject("Interchange");
            try
            {
                using var train = new KineticModel(pivot.transform, KineticKind.Train);
                var front = pivot.transform.Find("KineticModel/Skyliner/FrontCoupler");
                var back = pivot.transform.Find("KineticModel/Skyliner/RearCoupler");
                Assert.That(front.GetComponent<MeshFilter>().sharedMesh,
                    Is.SameAs(back.GetComponent<MeshFilter>().sharedMesh));
                Assert.That(front.localScale.x, Is.LessThan(.2f));
                Assert.That(back.localScale.x, Is.EqualTo(1f).Within(.001f));
                train.Tick(.5f, 0);
                Assert.That(front.localScale.x, Is.EqualTo(1f).Within(.001f));
                Assert.That(back.localScale.x, Is.LessThan(.2f));
                train.Tick(.25f, 0);
                Assert.That(front.localScale.x, Is.EqualTo(back.localScale.x));
                train.Tick(0, 0);
                Assert.That(back.localScale.x, Is.EqualTo(1f).Within(.001f));
            }
            finally { Object.Destroy(pivot); }
        }

        [Test]
        public void GearRotatesBeneathBothBridgeWings()
        {
            var bridge = new GameObject("Bridge");
            try
            {
                using var model = new KineticModel(bridge.transform, KineticKind.Rotor);
                var hub = bridge.transform.Find("KineticModel/SwingBridge");
                var gear = bridge.transform.Find("KineticModel/Flywheel");
                var bounds = hub.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(bounds.size.z, Is.EqualTo(30).Within(.08f));
                Assert.That(bounds.size.x, Is.EqualTo(12).Within(.08f));
                Assert.That(bounds.min.y, Is.InRange(-18f, -17f));
                var mark = bridge.transform.Find("KineticModel/BridgeAlignment");
                var initial = gear.localRotation;
                model.Tick(.125f, 0);
                Assert.That(mark.localScale.x, Is.LessThan(.2f));
                Assert.That(hub.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(Quaternion.Angle(gear.localRotation, initial), Is.EqualTo(90).Within(.1f));
                model.Tick(.25f, 0);
                Assert.That(mark.localScale.x, Is.EqualTo(1f).Within(.001f));
                model.Tick(.75f, 0);
                Assert.That(mark.localScale.x, Is.EqualTo(1f).Within(.001f));
            }
            finally { Object.Destroy(bridge); }
        }
    }
}
#endif
