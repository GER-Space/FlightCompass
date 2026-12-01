using System.Diagnostics;

namespace FlightCompass
{
    internal static class Log
    {
        internal static void UserInfo(string message)
        {
            UnityEngine.Debug.Log("FlightCompass: " + message);
        }

        internal static void UserWarning(string message)
        {
            UnityEngine.Debug.LogWarning("FlightCompass: " + message);
        }

        [Conditional("DEBUG")]
        internal static void Normal(string message)
        {
            UnityEngine.Debug.Log("FlightCompass: " + message);
        }
    }
}
