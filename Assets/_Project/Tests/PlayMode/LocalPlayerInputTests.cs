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
        public void FocusLossReleasesCaptureUntilClickOrReactivation()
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
