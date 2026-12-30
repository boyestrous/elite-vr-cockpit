using UnityEngine;
using Valve.VR;

namespace EVRC.Core.Overlay
{
    /// <summary>
    /// Position of the headset and both eyes, in the same standing space that overlays are placed in
    /// </summary>
    /// <remarks>
    /// This asks OpenVR directly instead of using <see cref="TrackedHMD"/>, because Unity may track the headset
    /// from a different origin. A small offset doesn't matter for flat overlays, but it would distort a 3D one.
    /// </remarks>
    public static class HmdEyes
    {
        public static Vector3 HeadPosition { get; private set; }
        public static Vector3 HeadUp { get; private set; }
        public static Vector3 Left { get; private set; }
        public static Vector3 Right { get; private set; }

        private static readonly TrackedDevicePose_t[] poses = new TrackedDevicePose_t[1];
        private static int lastFrame = -1;
        private static bool valid;

        /// <summary>
        /// Update the positions, at most once per frame
        /// </summary>
        /// <returns>false if the headset isn't being tracked</returns>
        public static bool Refresh()
        {
            if (Time.frameCount == lastFrame) return valid;
            lastFrame = Time.frameCount;
            valid = false;

            var system = OpenVR.System;
            if (system == null) return false;

            system.GetDeviceToAbsoluteTrackingPose(ETrackingUniverseOrigin.TrackingUniverseStanding,
                GetSecondsToPhotons(system), poses);
            var pose = poses[OpenVR.k_unTrackedDeviceIndex_Hmd];
            if (!pose.bPoseIsValid) return false;

            var head = new SteamVR_Utils.RigidTransform(pose.mDeviceToAbsoluteTracking);
            HeadPosition = head.pos;
            HeadUp = head.rot * Vector3.up;
            Left = GetEyePosition(system, head, EVREye.Eye_Left);
            Right = GetEyePosition(system, head, EVREye.Eye_Right);
            valid = true;
            return true;
        }

        private static Vector3 GetEyePosition(CVRSystem system, SteamVR_Utils.RigidTransform head, EVREye eye)
        {
            var eyeToHead = new SteamVR_Utils.RigidTransform(system.GetEyeToHeadTransform(eye));
            return head.pos + head.rot * eyeToHead.pos;
        }

        /// <summary>
        /// How far ahead to predict the head position, so it matches when the image is actually visible
        /// </summary>
        private static float GetSecondsToPhotons(CVRSystem system)
        {
            var error = ETrackedPropertyError.TrackedProp_Success;
            var frequency = system.GetFloatTrackedDeviceProperty(OpenVR.k_unTrackedDeviceIndex_Hmd,
                ETrackedDeviceProperty.Prop_DisplayFrequency_Float, ref error);
            if (error != ETrackedPropertyError.TrackedProp_Success || frequency <= 0f) return 0f;

            var vsyncToPhotons = system.GetFloatTrackedDeviceProperty(OpenVR.k_unTrackedDeviceIndex_Hmd,
                ETrackedDeviceProperty.Prop_SecondsFromVsyncToPhotons_Float, ref error);
            if (error != ETrackedPropertyError.TrackedProp_Success) vsyncToPhotons = 0f;

            var sinceVsync = 0f;
            ulong frame = 0;
            system.GetTimeSinceLastVsync(ref sinceVsync, ref frame);

            return Mathf.Max(0f, 1f / frequency - sinceVsync + vsyncToPhotons);
        }
    }
}
