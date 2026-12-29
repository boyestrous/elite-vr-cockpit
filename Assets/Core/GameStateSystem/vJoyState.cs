using EVRC.Core.Actions;
using UnityEngine;

namespace EVRC.Core
{
    [CreateAssetMenu(menuName = Constants.STATE_OBJECT_PATH + "/vJoy State"), System.Serializable]
    // Unity only links this script to its assets if the class name matches the file name exactly, including case
    public class vJoyState : GameState
    {
        public VJoyStatus vJoyStatus = VJoyStatus.Unknown;

        public override string GetStatusText()
        {
            switch (vJoyStatus)
            {
                case VJoyStatus.NotInstalled:
                    return "Not installed";
                case VJoyStatus.VersionMismatch:
                    return "Incompatible version";
                case VJoyStatus.DeviceUnavailable:
                    return "Device is unavailable";
                case VJoyStatus.DeviceOwned:
                    return "Device in use by other application";
                case VJoyStatus.DeviceError:
                    return "Unknown device error";
                case VJoyStatus.DeviceMisconfigured:
                    return "Device misconfigured";
                case VJoyStatus.DeviceNotAquired:
                    return "Failed to aquire device";
                case VJoyStatus.Ready:
                    return string.Format("Connected to devices #{0}/#{1}", vJoyInterface.deviceId, vJoyInterface.secondaryDeviceId);
                default:
                    return "Not Running";
            }
        }

        /// <summary>
        /// User-facing instructions for fixing a vJoy problem
        /// </summary>
        /// <returns>What to do next, or an empty string if there is nothing to fix</returns>
        public static string GetHelpText(VJoyStatus status)
        {
            switch (status)
            {
                case VJoyStatus.NotInstalled:
                    return "vJoy is not installed, or it is turned off. Elite VR Cockpit needs vJoy to send your virtual joystick and throttle to the game. Install vJoy and set it up before you continue. If it is already installed, open Configure vJoy and tick \"Enable vJoy\".";
                case VJoyStatus.VersionMismatch:
                    return "Your version of vJoy may not work with Elite VR Cockpit. Reinstall vJoy using the link in the setup guide.";
                case VJoyStatus.DeviceUnavailable:
                    return "A vJoy device is missing or turned off. Open Configure vJoy and make sure devices 1 and 2 are both added and enabled.";
                case VJoyStatus.DeviceOwned:
                    return "Another program is using vJoy. Close any other programs that use vJoy, then try again.";
                case VJoyStatus.DeviceMisconfigured:
                    return "vJoy is installed, but its devices are not set up correctly. Open Configure vJoy and match devices 1 and 2 to the setup guide.";
                case VJoyStatus.DeviceError:
                case VJoyStatus.DeviceNotAquired:
                    return "Elite VR Cockpit could not connect to vJoy. Close any other programs that use vJoy, then try again. If that does not help, restart your PC.";
                default:
                    return string.Empty;
            }
        }
    }
}
