using System;
using System.IO;

namespace FlightCompass
{
    /// <summary>
    /// Settings are stored in GameData/FlightCompass/PluginData/FlightCompass.cfg.
    /// The file is created on the first start and can be edited while KSP is not running.
    /// </summary>
    internal static class Settings
    {
        private const string nodeName = "FLIGHT_COMPASS";

        /// <summary>false: heading of the vessel, true: direction of the camera</summary>
        internal static bool cameraMode = false;
        /// <summary>true: card reads like a real whiskey compass (numbers increase to the left)</summary>
        internal static bool reversedCard = true;
        /// <summary>show the heading as number on the right side</summary>
        internal static bool showDigits = true;
        /// <summary>extra scale on top of the altimeter scale (applied when the flight scene starts)</summary>
        internal static float scale = 1f;
        /// <summary>moves the compass (positive = right / down), in UI units</summary>
        internal static float xOffset = 0f;
        internal static float yOffset = 0f;
        /// <summary>how fast the card follows the heading, 0 = no damping</summary>
        internal static float damping = 10f;
        /// <summary>show the active navigation waypoint (the one on the navball) on the card</summary>
        internal static bool showWaypoint = true;
        /// <summary>opacity of the waypoint marker, so the card stays readable below it</summary>
        internal static float waypointOpacity = 0.5f;

        private static string FilePath =>
            Path.Combine(Path.Combine(Path.Combine(Path.Combine(KSPUtil.ApplicationRootPath, "GameData"), "FlightCompass"), "PluginData"), "FlightCompass.cfg");

        internal static void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    Save();
                    return;
                }
                ConfigNode root = ConfigNode.Load(FilePath);
                ConfigNode node = root != null ? root.GetNode(nodeName) : null;
                if (node == null)
                {
                    return;
                }
                node.TryGetValue("cameraMode", ref cameraMode);
                node.TryGetValue("reversedCard", ref reversedCard);
                node.TryGetValue("showDigits", ref showDigits);
                node.TryGetValue("scale", ref scale);
                node.TryGetValue("xOffset", ref xOffset);
                node.TryGetValue("yOffset", ref yOffset);
                node.TryGetValue("damping", ref damping);
                node.TryGetValue("showWaypoint", ref showWaypoint);
                node.TryGetValue("waypointOpacity", ref waypointOpacity);
                if (scale < 0.25f || scale > 4f)
                {
                    scale = 1f;
                }
            }
            catch (Exception e)
            {
                Log.UserWarning("could not load settings: " + e.Message);
            }
        }

        internal static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                ConfigNode root = new ConfigNode();
                ConfigNode node = root.AddNode(nodeName);
                node.AddValue("cameraMode", cameraMode);
                node.AddValue("reversedCard", reversedCard);
                node.AddValue("showDigits", showDigits);
                node.AddValue("scale", scale);
                node.AddValue("xOffset", xOffset);
                node.AddValue("yOffset", yOffset);
                node.AddValue("damping", damping);
                node.AddValue("showWaypoint", showWaypoint);
                node.AddValue("waypointOpacity", waypointOpacity);
                root.Save(FilePath);
            }
            catch (Exception e)
            {
                Log.UserWarning("could not save settings: " + e.Message);
            }
        }
    }
}
