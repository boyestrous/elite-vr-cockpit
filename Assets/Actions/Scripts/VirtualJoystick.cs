using EVRC.Core.Overlay;
using UnityEngine;

namespace EVRC.Core.Actions
{
    /**
     * A virtual 3-axis joystick that outputs to vJoy when grabbed
     */
    public class VirtualJoystick : MonoBehaviour, IGrabable
    {
        public struct StickAxis
        {
            public float Pitch;
            public float Roll;
            public float Yaw;

            public static StickAxis Zero
            {
                get
                {
                    return new StickAxis(0, 0, 0);
                }
            }

            public StickAxis(float pitch, float roll, float yaw)
            {
                if (pitch > 180f) pitch -= 360f;
                if (roll > 180f) roll -= 360f;
                if (yaw > 180f) yaw -= 360f;

                Pitch = pitch;
                Roll = roll;
                Yaw = yaw;
            }

            public StickAxis(Vector3 angles) : this(angles.x, angles.y, angles.z) { }

            /**
             * Returns a new StickAxis with a deadZone limit
             */
            public StickAxis WithDeadzone(float deadZone)
            {
                return new StickAxis(
                    Mathf.Abs(Pitch) < deadZone ? 0f : Pitch,
                    Mathf.Abs(Roll) < deadZone ? 0f : Roll,
                    Mathf.Abs(Yaw) < deadZone ? 0f : Yaw);
            }

            /**
             * Returns a new StickAxis where no axis is further than maxDegrees from the center
             */
            public StickAxis WithLimit(float maxDegrees)
            {
                return new StickAxis(
                    Mathf.Clamp(Pitch, -maxDegrees, maxDegrees),
                    Mathf.Clamp(Roll, -maxDegrees, maxDegrees),
                    Mathf.Clamp(Yaw, -maxDegrees, maxDegrees));
            }

            /**
             * The rotation of an upright stick held at these angles: +Pitch leans it forward, +Roll leans it right,
             * and +Yaw twists it to the right.
             * @note This order matches how the angles are read from the controller, so the stick follows the hand
             */
            public Quaternion ToStickRotation()
            {
                return Quaternion.AngleAxis(-Roll, Vector3.forward)
                    * Quaternion.AngleAxis(Pitch, Vector3.right)
                    * Quaternion.AngleAxis(Yaw, Vector3.up);
            }

            public override string ToString()
            {
                return string.Format("(Pitch: {0}, Roll: {1}, Yaw: {2})", Pitch, Roll, Yaw);
            }
        }

        [Tooltip("The visible part of the joystick. Its origin is the point that the stick tilts and twists around")]
        public Transform handle;
        public VirtualJoystickButtons buttons;
        public OverlayEditLockState editLockedState;
        private ControllerInteractionPoint attachedInteractionPoint;
        private Transform zeroPoint;
        private Transform rotationPoint;

        public GrabMode GetGrabMode()
        {
            return GrabMode.VirtualControl;
        }

        void Start()
        {
            var zeroPointObject = new GameObject("[ZeroPoint]");
            zeroPoint = zeroPointObject.transform;
            zeroPoint.SetParent(transform);
            zeroPoint.localPosition = Vector3.zero;
            zeroPoint.localRotation = Quaternion.identity;

            var rotationPointObject = new GameObject("[RotationPoint]");
            rotationPoint = rotationPointObject.transform;
            rotationPoint.SetParent(zeroPoint);
            rotationPoint.localPosition = Vector3.zero;
            rotationPoint.localRotation = Quaternion.identity;

        }

        void OnDisable()
        {
            // Auto-release controls when they are hidden
            if (attachedInteractionPoint)
            {
                attachedInteractionPoint.ForceUngrab(this);
            }
        }

        public bool Grabbed(ControllerInteractionPoint interactionPoint)
        {
            if (attachedInteractionPoint != null) return false;
            // Don't allow joystick use when editing is unlocked, so the movable surface can be used instead
            if (!editLockedState.EditLocked) return false;

            attachedInteractionPoint = interactionPoint;

            zeroPoint.rotation = attachedInteractionPoint.transform.rotation;
            rotationPoint.rotation = attachedInteractionPoint.transform.rotation;

            if (buttons)
            {
                buttons.Grabbed(interactionPoint.Hand);
            }

            return true;
        }

        public void Ungrabbed(ControllerInteractionPoint interactionPoint)
        {
            if (interactionPoint == attachedInteractionPoint)
            {
                attachedInteractionPoint = null;

                if (buttons)
                {
                    buttons.Ungrabbed();
                }

                vJoyInterface.instance?.SetVirtualJoystick(StickAxis.Zero);
                SetHandle(StickAxis.Zero);
            }
        }

        /**
         * Tilt and twist the visible stick to match what the game receives
         */
        private void SetHandle(StickAxis axis)
        {
            if (handle == null) return;

            var output = vJoyInterface.instance;
            if (output != null)
            {
                axis = axis.WithDeadzone(output.joystickDeadzoneDegrees).WithLimit(output.joystickMaxDegrees);
            }

            handle.localRotation = axis.ToStickRotation();
        }

        void Update()
        {
            if (attachedInteractionPoint == null) return;

            rotationPoint.rotation = attachedInteractionPoint.transform.rotation;

            var axis = new StickAxis(rotationPoint.localEulerAngles);

            vJoyInterface.instance?.SetVirtualJoystick(axis);
            SetHandle(axis);
        }
    }
}
