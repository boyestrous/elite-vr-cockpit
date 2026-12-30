using EVRC.Core.Actions;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    using StickAxis = VirtualJoystick.StickAxis;

    public class VirtualJoystickHandleTests
    {
        private static void AssertClose(Vector3 expected, Vector3 actual)
        {
            Assert.Less((expected - actual).magnitude, 1e-3f);
        }

        [Test]
        public void Centered_StandsUpright()
        {
            var rotation = StickAxis.Zero.ToStickRotation();
            AssertClose(Vector3.up, rotation * Vector3.up);
            AssertClose(Vector3.forward, rotation * Vector3.forward);
        }

        [Test]
        public void Pitch_LeansForward()
        {
            Assert.Greater((new StickAxis(30f, 0f, 0f).ToStickRotation() * Vector3.up).z, 0.4f);
        }

        [Test]
        public void Roll_LeansRight()
        {
            Assert.Greater((new StickAxis(0f, 30f, 0f).ToStickRotation() * Vector3.up).x, 0.4f);
        }

        [Test]
        public void Yaw_TwistsRight_WithoutLeaning()
        {
            var rotation = new StickAxis(0f, 0f, 30f).ToStickRotation();
            Assert.Greater((rotation * Vector3.forward).x, 0.4f);
            AssertClose(Vector3.up, rotation * Vector3.up);
        }

        [Test]
        public void CombinedMovement_MatchesTheHand()
        {
            // A controller held upright like a joystick points up, with its top side facing the player
            var upright = Quaternion.LookRotation(Vector3.up, Vector3.back);
            var movement = Quaternion.Euler(20f, -35f, 15f);

            var rotation = new StickAxis(movement.eulerAngles).ToStickRotation();

            var expected = upright * movement * Quaternion.Inverse(upright);
            AssertClose(expected * Vector3.up, rotation * Vector3.up);
            AssertClose(expected * Vector3.forward, rotation * Vector3.forward);
        }

        [Test]
        public void Limit_StopsEachAxisAtTheMaximum()
        {
            var axis = new StickAxis(80f, -80f, 10f).WithLimit(45f);
            Assert.AreEqual(45f, axis.Pitch, 1e-3f);
            Assert.AreEqual(-45f, axis.Roll, 1e-3f);
            Assert.AreEqual(10f, axis.Yaw, 1e-3f);
        }
    }
}
