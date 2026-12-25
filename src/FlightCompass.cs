using System.Collections;
using KSP.UI.Screens;
using KSP.UI.Screens.Flight;
using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// Adds a small aviation style compass below the altimeter in the flight scene.
    /// The compass shows either the heading of the active vessel (like the navball) or the direction
    /// the camera is looking. Clicking the mode label on the left side of the compass switches between both.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class FlightCompassAddon : MonoBehaviour
    {
        private CompassView compass;

        // how long we wait for the stock altimeter to show up
        private const int maxAttempts = 40;
        private const float attemptInterval = 0.25f;

        public IEnumerator Start()
        {
            Settings.Load();

            // the flight UI is built a few frames after the addon starts
            AltitudeTumbler tumbler = null;
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(attemptInterval);
            for (int attempt = 0; attempt < maxAttempts && tumbler == null; attempt++)
            {
                tumbler = FindObjectOfType<AltitudeTumbler>();
                if (tumbler == null)
                {
                    yield return wait;
                }
            }
            if (tumbler == null)
            {
                Log.UserWarning("stock altimeter not found, no compass");
                yield break;
            }

            RectTransform frame = FindAltimeterFrame((RectTransform)tumbler.transform);
            compass = CompassPrefab.Instantiate(frame.parent);
            compass.Attach(frame, FindObjectOfType<AltimeterSliderButtons>());
            compass.gameObject.SetActive(!MapView.MapIsEnabled);

            GameEvents.OnMapEntered.Add(OnMapEntered);
            GameEvents.OnMapExited.Add(OnMapExited);
            GameEvents.onUIScaleChange.Add(OnUIScaleChange);
            Log.Normal("compass attached below " + frame.name);
        }

        /// <summary>The frame image around the altitude tumbler: the first parent with an image wider than the tumbler</summary>
        private static RectTransform FindAltimeterFrame(RectTransform tumbler)
        {
            float tumblerWidth = tumbler.rect.width * tumbler.lossyScale.x;
            for (Transform current = tumbler.parent; current != null && current.GetComponent<Canvas>() == null; current = current.parent)
            {
                RectTransform rect = current as RectTransform;
                Image image = current.GetComponent<Image>();
                if (rect != null && image != null && image.enabled && rect.rect.width * rect.lossyScale.x >= tumblerWidth * 1.02f)
                {
                    return rect;
                }
            }
            return tumbler;
        }

        private void OnMapEntered()
        {
            compass.gameObject.SetActive(false);
        }

        private void OnMapExited()
        {
            compass.gameObject.SetActive(true);
        }

        private void OnUIScaleChange()
        {
            compass.Place();
        }

        public void OnDestroy()
        {
            GameEvents.OnMapEntered.Remove(OnMapEntered);
            GameEvents.OnMapExited.Remove(OnMapExited);
            GameEvents.onUIScaleChange.Remove(OnUIScaleChange);
            // the flight UI may outlive the scene, so the compass is removed here
            if (compass != null)
            {
                Destroy(compass.gameObject);
            }
            Settings.Save();
        }
    }
}
