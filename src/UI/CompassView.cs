using System.Collections;
using KSP.UI;
using KSP.UI.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// The compass component on the root of the compass prefab. The references are public fields, so Unity copies
    /// them into every instance (see <see cref="CompassPrefab"/>).
    ///
    /// It lives inside the altimeter's hierarchy, just behind the altimeter frame: KSP's altimeter UI scale, hiding
    /// the UI and the slide-out of the altimeter apply to it without any work here.
    /// </summary>
    public class CompassView : MonoBehaviour
    {
        // set by the prefab
        public CompassCard card;
        public TextMeshProUGUI[] labels;
        public TextMeshProUGUI modeLabel;
        public TextMeshProUGUI digits;
        public Button modeButton;
        public Image waypoint;
        public float labelY;
        public float labelSize = 14f;
        public float cardinalSize = 16f;
        public Color labelColor = Color.white;
        public Color northColor = Color.white;

        // negative: tucked a little under the altimeter frame
        private const float gap = -4f;

        private RectTransform frame;
        private UIPanelTransition slidingTab;
        private float offsetFromFrame;
        private Coroutine following;
        private float displayedHeading = float.NaN;
        private float labelHeading = float.NaN;
        private int shownDigits = -1;
        private string waypointIcon;

        #region placement

        /// <summary>
        /// Puts the compass below the altimeter frame, in the frame's parent and right before the frame,
        /// so the frame is drawn over the top edge of the compass.
        /// </summary>
        internal void Attach(RectTransform altimeterFrame, AltimeterSliderButtons slider)
        {
            frame = altimeterFrame;
            RectTransform parent = (RectTransform)frame.parent;
            transform.SetParent(parent, false);
            transform.SetSiblingIndex(frame.GetSiblingIndex());

            // the altimeter is collapsed now: the compass goes below whichever is lower, the frame or the buttons
            float frameBottom = Bottom(frame);
            offsetFromFrame = 0f;
            if (slider != null)
            {
                offsetFromFrame = Mathf.Min(0f, Bottom((RectTransform)slider.transform) - frameBottom);
                slidingTab = slider.slidingTab;
            }

            // if the sliding panel doesn't carry the frame's parent, follow the frame while it slides
            if (slidingTab != null && !parent.IsChildOf(slidingTab.transform))
            {
                slidingTab.onTransitionStart.AddListener(OnSlideStart);
            }

            Place();
        }

        /// <summary>Position and scale relative to the frame; called once, and again when the UI scale changes</summary>
        internal void Place()
        {
            if (frame == null)
            {
                return;
            }
            RectTransform parent = (RectTransform)transform.parent;
            float scale = Settings.scale;
            if (parent.lossyScale.x > 0f)
            {
                scale *= frame.lossyScale.x / parent.lossyScale.x;
            }
            frame.GetWorldCorners(corners);
            Vector3 bottomLeft = parent.InverseTransformPoint(corners[0]);
            Vector3 topRight = parent.InverseTransformPoint(corners[2]);
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.localPosition = new Vector3(
                (bottomLeft.x + topRight.x) * 0.5f + Settings.xOffset * scale,
                bottomLeft.y + offsetFromFrame - (gap + Settings.yOffset) * scale,
                0f);
        }

        private readonly Vector3[] corners = new Vector3[4];

        private float Bottom(RectTransform rect)
        {
            rect.GetWorldCorners(corners);
            return transform.parent.InverseTransformPoint(corners[0]).y;
        }

        private void OnSlideStart()
        {
            if (following == null && isActiveAndEnabled)
            {
                following = StartCoroutine(FollowSlide());
            }
        }

        private IEnumerator FollowSlide()
        {
            yield return null;
            while (slidingTab != null && slidingTab.Transitioning)
            {
                Place();
                yield return null;
            }
            Place();
            following = null;
        }

        #endregion

        #region heading

        public void Start()
        {
            modeButton.onClick.AddListener(ToggleMode);
            ApplySettings();
        }

        internal void ApplySettings()
        {
            card.reversed = Settings.reversedCard;
            card.SetVerticesDirty();
            digits.gameObject.SetActive(Settings.showDigits);
            modeLabel.text = Settings.cameraMode ? "CAM" : "HDG";
            labelHeading = float.NaN;
        }

        private void ToggleMode()
        {
            Settings.cameraMode = !Settings.cameraMode;
            modeLabel.text = Settings.cameraMode ? "CAM" : "HDG";
            Settings.Save();
        }

        public void LateUpdate()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !Heading.TryGet(vessel, Settings.cameraMode, out double target))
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

            card.Heading = displayedHeading;
            if (float.IsNaN(labelHeading) || Mathf.Abs(Mathf.DeltaAngle(labelHeading, displayedHeading)) >= 0.005f)
            {
                labelHeading = displayedHeading;
                PlaceLabels();
            }

            UpdateWaypoint(vessel);

            if (Settings.showDigits)
            {
                int value = Mathf.RoundToInt(displayedHeading) % 360;
                if (value != shownDigits)
                {
                    shownDigits = value;
                    digits.text = value.ToString("000") + "\u00B0";
                }
            }
        }

        /// <summary>
        /// The active navigation waypoint at its bearing from the vessel, half transparent. Outside the visible part
        /// of the card it stays at the edge, to show which way to turn. It blinks when the navball marker blinks.
        /// </summary>
        private void UpdateWaypoint(Vessel vessel)
        {
            NavWaypoint nav = Settings.showWaypoint ? NavWaypoint.fetch : null;
            double bearing = 0;
            bool show = nav != null && nav.IsActive && nav.Body == vessel.mainBody && nav.IsVisible()
                && Heading.TryGetBearing(vessel, nav.Body.GetWorldSurfacePosition(nav.Latitude, nav.Longitude, nav.Height + nav.Altitude), out bearing);
            if (!show)
            {
                if (waypoint.enabled)
                {
                    waypoint.enabled = false;
                }
                return;
            }

            if (nav.TextureID != waypointIcon)
            {
                waypointIcon = nav.TextureID;
                waypoint.sprite = WaypointSprite(nav.TextureID);
            }
            if (waypoint.sprite == null)
            {
                waypoint.enabled = false;
                return;
            }
            Color tint = nav.Color;
            tint.a = Settings.waypointOpacity;
            if (waypoint.color != tint)
            {
                waypoint.color = tint;
            }

            // the bearing closest to the heading, so the marker doesn't jump across north
            float degree = card.Heading + Mathf.DeltaAngle(card.Heading, (float)bearing);
            float edge = card.rectTransform.rect.width * 0.5f;
            waypoint.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(card.DegreeToX(degree), -edge, edge), 0f);
            if (!waypoint.enabled)
            {
                waypoint.enabled = true;
            }
        }

        /// <summary>The icon the navball uses (FinePrint loads and caches it on first use)</summary>
        private static Sprite WaypointSprite(string icon)
        {
            try
            {
                return FinePrint.ContractDefs.sprites != null ? FinePrint.ContractDefs.sprites[icon] : null;
            }
            catch (System.Exception e)
            {
                Log.UserWarning("no waypoint icon " + icon + ": " + e.Message);
                return null;
            }
        }

        /// <summary>A label every 30°, only for the few that are visible; the pool is reused</summary>
        private void PlaceLabels()
        {
            float half = card.HalfRange + 15f;
            int degree = Mathf.CeilToInt((card.Heading - half) / 30f) * 30;
            int used = 0;
            for (; degree <= card.Heading + half && used < labels.Length; degree += 30, used++)
            {
                TextMeshProUGUI label = labels[used];
                int normalized = CompassCard.Mod(degree, 360);
                string text = LabelText(normalized);
                if (label.text != text)
                {
                    bool cardinal = normalized % 90 == 0;
                    label.text = text;
                    label.fontSize = cardinal ? cardinalSize : labelSize;
                    label.fontStyle = cardinal ? FontStyles.Bold : FontStyles.Normal;
                    label.color = normalized == 0 ? northColor : labelColor;
                }
                label.rectTransform.anchoredPosition = new Vector2(card.DegreeToX(degree), labelY);
                if (!label.enabled)
                {
                    label.enabled = true;
                }
            }
            for (; used < labels.Length; used++)
            {
                if (labels[used].enabled)
                {
                    labels[used].enabled = false;
                }
            }
        }

        private static string LabelText(int degree)
        {
            switch (degree)
            {
                case 0: return "N";
                case 90: return "E";
                case 180: return "S";
                case 270: return "W";
                default: return (degree / 10).ToString();
            }
        }

        #endregion

        public void OnDestroy()
        {
            if (slidingTab != null)
            {
                slidingTab.onTransitionStart.RemoveListener(OnSlideStart);
            }
        }
    }
}
