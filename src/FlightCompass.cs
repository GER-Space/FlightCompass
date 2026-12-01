using System.Collections;
using UnityEngine;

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
        private CompassWidget widget;
        private bool uiHidden = false;
        private float displayedHeading = float.NaN;

        // how long we wait for the stock altimeter to show up before using the fallback position
        private const int maxAttempts = 40;
        private const float attemptInterval = 0.25f;

        public void Start()
        {
            Settings.Load();
            GameEvents.onHideUI.Add(OnHideUI);
            GameEvents.onShowUI.Add(OnShowUI);
            StartCoroutine(CreateWidget());
        }

        /// <summary>
        /// The flight UI is built a few frames after the addon starts, so we try a few times until
        /// the altimeter can be found.
        /// </summary>
        private IEnumerator CreateWidget()
        {
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(attemptInterval);
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                widget = CompassWidget.Create(ToggleMode, attempt == maxAttempts);
                if (widget != null)
                {
                    widget.SetMode(Settings.cameraMode);
                    yield break;
                }
                yield return wait;
            }
            Log.UserWarning("could not create the compass, no UI canvas found");
        }

        public void LateUpdate()
        {
            if (widget == null)
            {
                return;
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            bool show = !uiHidden && vessel != null && !MapView.MapIsEnabled;
            widget.SetVisible(show);
            if (!show)
            {
                return;
            }

            widget.UpdateLayout();

            double target;
            if (!Heading.TryGet(vessel, Settings.cameraMode, out target))
            {
                return;
            }

            // a little damping makes the card swing like a liquid filled compass
            if (float.IsNaN(displayedHeading) || Settings.damping <= 0f)
            {
                displayedHeading = (float)target;
            }
            else
            {
                float delta = Mathf.DeltaAngle(displayedHeading, (float)target);
                float factor = 1f - Mathf.Exp(-Time.unscaledDeltaTime * Settings.damping);
                displayedHeading = Mathf.Repeat(displayedHeading + delta * factor, 360f);
            }
            widget.SetHeading(displayedHeading);
        }

        private void ToggleMode()
        {
            Settings.cameraMode = !Settings.cameraMode;
            widget.SetMode(Settings.cameraMode);
            Settings.Save();
        }

        private void OnHideUI()
        {
            uiHidden = true;
        }

        private void OnShowUI()
        {
            uiHidden = false;
        }

        public void OnDestroy()
        {
            GameEvents.onHideUI.Remove(OnHideUI);
            GameEvents.onShowUI.Remove(OnShowUI);
            // the UI canvas survives scene changes, so we have to clean up ourselves
            if (widget != null)
            {
                widget.Destroy();
                widget = null;
            }
            Settings.Save();
        }
    }
}
