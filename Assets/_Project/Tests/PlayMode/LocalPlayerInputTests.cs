using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class LocalPlayerInputTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void ConsecutiveActionsBeforeOneTickKeepTheirOrderAndDirection(bool jumpFirst)
        {
            var buffer = new LocalPlayerInput.CommandBuffer();
            buffer.Record(new PlayerCommand(Vector3.forward, true, jumpFirst, !jumpFirst));
            buffer.Record(new PlayerCommand(Vector3.left, false, !jumpFirst, jumpFirst));
            buffer.Record(default);

            var first = buffer.Consume();
            Assert.That(first.JumpPressed, Is.EqualTo(jumpFirst));
            Assert.That(first.DivePressed, Is.EqualTo(!jumpFirst));
            Assert.That(first.Direction, Is.EqualTo(Vector3.forward));
            Assert.That(first.Sprint, Is.True);
            var second = buffer.Consume();
            Assert.That(second.JumpPressed, Is.EqualTo(!jumpFirst));
            Assert.That(second.DivePressed, Is.EqualTo(jumpFirst));
            Assert.That(second.Direction, Is.EqualTo(Vector3.left));
            Assert.That(second.Sprint, Is.False);
            Assert.That(buffer.Consume(), Is.EqualTo(default(PlayerCommand)));
        }

        [Test]
        public void CatchUpTicksRepeatOnlyHeldMovementAndSprint()
        {
            var buffer = new LocalPlayerInput.CommandBuffer();
            buffer.Record(new PlayerCommand(Vector3.right, true, true, true));
            var concurrent = buffer.Consume();
            Assert.That(concurrent.JumpPressed && concurrent.DivePressed, Is.True);
            var held = new PlayerCommand(Vector3.right, true, false, false);
            Assert.That(buffer.Consume(), Is.EqualTo(held));
            Assert.That(buffer.Consume(), Is.EqualTo(held));
            buffer.Record(default);
            Assert.That(buffer.Consume(), Is.EqualTo(default(PlayerCommand)));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator ClosingMenuDoesNotShoveOrJumpOnTheSameFrame()
        {
            var runner = new GameObject("MenuInput");
            try
            {
                var input = runner.AddComponent<LocalPlayerInput>();
                input.enabled = false;
                var command = new PlayerCommand(Vector3.right, true, true, false, false, true);
                input.SetMenuOpen(true);
                input.SetMenuOpen(false);
                input.RecordMovement(command);
                var first = input.ConsumeCommand();
                Assert.IsFalse(first.ShovePressed || first.JumpPressed);
                Assert.IsTrue(first.Sprint);
                Assert.AreEqual(Vector3.right, first.Direction);
                yield return null;
                input.RecordMovement(command);
                Assert.IsTrue(input.ConsumeCommand().ShovePressed);
            }
            finally { Object.Destroy(runner); }
        }

        [Test]
        public void InputWithoutAnOwnerCannotReleaseAnotherWindowsCursor()
        {
            var runner = new GameObject("UnownedRunner");
            bool savedVisibility = Cursor.visible;
            var savedLock = Cursor.lockState;
            try
            {
                Cursor.visible = false;
                bool visible = Cursor.visible;
                var controls = runner.AddComponent<LocalPlayerInput>();
                controls.enabled = false;
                controls.Configure(runner.GetComponent<PlayerMotor>(), runner.AddComponent<RaceCamera>());
                Assert.That(controls.Captured, Is.False);
                Assert.That(Cursor.visible, Is.EqualTo(visible));
                Assert.That(Cursor.lockState, Is.EqualTo(savedLock));
            }
            finally
            {
                runner.SetActive(false);
                Object.Destroy(runner);
                Cursor.lockState = savedLock;
                Cursor.visible = savedVisibility;
            }
        }

        [Test]
        public void OnlyRealMotionInsideTheGameRestartsLook()
        {
            var point = new Vector2(640, 360);
            var delta = new Vector2(-.1f, 0);
            bool Resume(Vector2 move, Vector2 at, bool changed = false) =>
                LocalPlayerInput.ResumePointer(move, at, 1280, 720, changed);

            Assert.IsTrue(Resume(delta, point));
            Assert.IsTrue(Resume(Vector2.up, Vector2.zero));
            Assert.IsFalse(Resume(Vector2.zero, point));
            Assert.IsFalse(Resume(delta, point, true));
            Assert.IsFalse(Resume(delta, new Vector2(-1, 10)));
            Assert.IsFalse(Resume(delta, new Vector2(2, 720)));
            Assert.IsFalse(Resume(delta, new Vector2(1280, 20)));
        }

#if UNITY_EDITOR
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator MouseTurnsViewWhileStationaryAndChangesForwardButNotDuringMenus()
        {
            var runner = new GameObject("LookTarget");
            var camera = new GameObject("LookCamera");
            var oldLock = Cursor.lockState;
            bool previous = Cursor.visible;
            try
            {
                var view = camera.AddComponent<RaceCamera>();
                view.Configure(runner.transform);
                view.Sensitivity = 2f;
                view.Snap();
                var input = runner.AddComponent<LocalPlayerInput>();
                input.Configure(runner.GetComponent<PlayerMotor>(), view);
                input.ExternalSimulation = true;
                input.MovementEnabled = false;
                input.ReplayMouse(new Vector2(45, 4));
                yield return null;
                Assert.That(view.Yaw, Is.EqualTo(90f).Within(.01f));
                Assert.Less(Vector3.Distance(Vector3.right, input.WorldDirection(0, 1)), .001f);
                Assert.AreEqual(Vector3.zero, runner.transform.position);
                Assert.AreEqual(default(PlayerCommand), input.ConsumeCommand());

                input.SetMenuOpen(true);
                input.ReplayMouse(new Vector2(-90, 90));
                yield return null;
                Assert.That(camera.transform.eulerAngles.y, Is.EqualTo(90).Within(.01f));
                Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(10).Within(.01f));
                Assert.IsFalse(input.Captured);

                input.SetMenuOpen(false);
                view.InvertY = true;
                input.ReplayMouse(new Vector2(-50, 100));
                yield return null;
                input.ReplayMouse(Vector2.zero);
                yield return null;
                Assert.That(view.Yaw, Is.EqualTo(350).Within(.01f));
                Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(72).Within(.01f));
                input.ReplayMouse(new Vector2(0, -100));
                yield return null;
                input.ReplayMouse(Vector2.zero);
                yield return null;
                Assert.That(Mathf.DeltaAngle(0, camera.transform.eulerAngles.x), Is.EqualTo(-24).Within(.01f));
            }
            finally
            {
                runner.SetActive(false);
                Object.Destroy(runner);
                Object.Destroy(camera);
                Cursor.lockState = oldLock;
                Cursor.visible = previous;
            }
        }
#endif

        [Test]
        public void FocusReturnAloneDoesNotTakeTheCursor()
        {
            var runner = new GameObject("LocalRunner");
            bool savedVisibility = Cursor.visible;
            var savedLock = Cursor.lockState;
            try
            {
                var controls = runner.AddComponent<LocalPlayerInput>();
                controls.Configure(runner.GetComponent<PlayerMotor>(), runner.AddComponent<RaceCamera>());
                Assert.That(controls.Captured, Is.EqualTo(Application.isFocused));
                runner.SendMessage("OnApplicationFocus", false);
                Assert.That(controls.Captured, Is.False);
                runner.SendMessage("OnApplicationFocus", true);
                Assert.That(controls.Captured, Is.False);

                controls.enabled = false;
                controls.ExternalSimulation = false;
                controls.enabled = true;
                Assert.That(controls.Captured, Is.EqualTo(Application.isFocused));
            }
            finally
            {
                runner.SetActive(false);
                Object.Destroy(runner);
                Cursor.lockState = savedLock;
                Cursor.visible = savedVisibility;
            }
        }
    }
}
