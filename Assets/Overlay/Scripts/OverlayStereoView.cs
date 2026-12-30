using UnityEngine;

namespace EVRC.Core.Overlay
{
    /// <summary>
    /// Works out where to put a flat overlay, and what each eye should be shown on it, so that the overlay looks
    /// like a window with a 3D object floating in it.
    /// </summary>
    /// <remarks>
    /// The overlay is a square that passes through the center of the object and always faces the headset. Each eye
    /// gets its own off-center projection through the edges of that square, so a point drawn for an eye lines up
    /// exactly with where that eye would see the real object.
    /// </remarks>
    public struct OverlayStereoView
    {
        /// <summary>The headset must be at least this many object radii away, or it would be inside the object</summary>
        private const float MinDistanceInRadii = 1.5f;
        private const float Margin = 1.05f;

        public Vector3 center;
        public Vector3 right;
        public Vector3 up;
        /// <summary>Points away from the viewer. Overlays are visible from their -z side.</summary>
        public Vector3 forward;
        /// <summary>Radius of a sphere around the object</summary>
        public float radius;
        /// <summary>Half the width (and height) of the overlay, in meters</summary>
        public float halfSize;

        public static bool TryCreate(Vector3 center, float radius, Vector3 headPosition, Vector3 headUp,
            float eyeSeparation, out OverlayStereoView view)
        {
            view = default;
            var toCenter = center - headPosition;
            var distance = toCenter.magnitude;
            if (radius <= 0f || distance < radius * MinDistanceInRadii) return false;

            view.center = center;
            view.radius = radius;
            view.forward = toCenter / distance;

            var right = Vector3.Cross(headUp, view.forward);
            if (right.sqrMagnitude < 1e-6f)
            {
                // The object is exactly above or below the head, so any other direction will do
                right = Vector3.Cross(Mathf.Abs(view.forward.y) < 0.9f ? Vector3.up : Vector3.forward, view.forward);
            }
            view.right = right.normalized;
            view.up = Vector3.Cross(view.forward, view.right);

            // The part of the object in front of the overlay covers more of it than the object's own size, and
            // each eye sees that part shifted sideways
            var outline = radius * distance / Mathf.Sqrt(distance * distance - radius * radius);
            var eyeShift = eyeSeparation * 0.5f * radius / (distance - radius);
            view.halfSize = (outline + eyeShift) * Margin;
            return true;
        }

        /// <summary>
        /// World to camera matrix for an eye. Uses Unity's camera convention, where the camera looks along -z.
        /// </summary>
        public Matrix4x4 GetViewMatrix(Vector3 eyePosition)
        {
            var m = Matrix4x4.identity;
            m.SetRow(0, new Vector4(right.x, right.y, right.z, -Vector3.Dot(right, eyePosition)));
            m.SetRow(1, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, eyePosition)));
            m.SetRow(2, new Vector4(-forward.x, -forward.y, -forward.z, Vector3.Dot(forward, eyePosition)));
            return m;
        }

        /// <summary>
        /// Projection for an eye whose edges pass exactly through the edges of the overlay
        /// </summary>
        public Matrix4x4 GetProjectionMatrix(Vector3 eyePosition)
        {
            var toCenter = center - eyePosition;
            var x = Vector3.Dot(right, toCenter);
            var y = Vector3.Dot(up, toCenter);
            var distance = Vector3.Dot(forward, toCenter);

            var near = Mathf.Max(0.005f, distance - radius * 1.1f);
            var far = distance + radius * 1.1f;

            var m = Matrix4x4.zero;
            m.m00 = distance / halfSize;
            m.m02 = x / halfSize;
            m.m11 = distance / halfSize;
            m.m12 = y / halfSize;
            m.m22 = -(far + near) / (far - near);
            m.m23 = -2f * far * near / (far - near);
            m.m32 = -1f;
            return m;
        }
    }
}
