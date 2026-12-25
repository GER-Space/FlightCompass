using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// Builds the compass prefab in code, the first time it's needed, the way Foothold builds its UI: no Unity
    /// project, no asset bundle. The template is kept under an inactive object that survives scene changes, and each
    /// flight scene gets an instance of it.
    ///
    /// Sizes are in altimeter units (the compass is scaled like the altimeter frame).
    /// </summary>
    internal static class CompassPrefab
    {
        private const float width = 246f;
        private const float height = 42f;
        private const float sideWidth = 48f;
        private const float windowInsetY = 6f;
        private const int labelCount = 6;
        private const float longTick = 8f;
        private const float waypointSize = 20f;

        // measured on the stock altimeter frame (about 138,147,156 at the top, 70,79,88 at the bottom)
        private static readonly Color frameTop = new Color(0.54f, 0.58f, 0.61f);
        private static readonly Color frameBottom = new Color(0.29f, 0.32f, 0.36f);
        private static readonly Color frameRimTop = new Color(0.68f, 0.71f, 0.74f);
        private static readonly Color frameRimBottom = new Color(0.2f, 0.22f, 0.25f);
        private static readonly Color windowTop = new Color(0.035f, 0.035f, 0.04f);
        private static readonly Color windowBottom = new Color(0.015f, 0.015f, 0.02f);
        private static readonly Color windowRimTop = new Color(0.12f, 0.13f, 0.14f);
        private static readonly Color windowRimBottom = new Color(0.6f, 0.63f, 0.66f);
        private static readonly Color tickColor = new Color(0.92f, 0.92f, 0.92f);
        private static readonly Color labelColor = new Color(0.95f, 0.95f, 0.95f);
        private static readonly Color northColor = new Color(1f, 0.62f, 0.14f);
        private static readonly Color lubberColor = new Color(1f, 0.6f, 0.1f);
        // the green of the navball speed display ("Surface")
        private static readonly Color modeColor = new Color(0f, 0.85f, 0f);

        private static GameObject template;

        internal static CompassView Instantiate(Transform parent)
        {
            if (template == null)
            {
                Build();
            }
            GameObject instance = Object.Instantiate(template, parent, false);
            instance.name = "FlightCompass";
            return instance.GetComponent<CompassView>();
        }

        private static void Build()
        {
            GameObject holder = new GameObject("FlightCompass.Prefabs");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);

            RectTransform root = NewRect("FlightCompass", holder.transform);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(width, height);
            // the altimeter's parent might arrange its children; the compass places itself
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Panel(root, 7f, 1.5f, frameTop, frameBottom, frameRimTop, frameRimBottom);

            RectTransform window = NewRect("Window", root);
            Stretch(window, new Vector2(sideWidth, windowInsetY), new Vector2(-sideWidth, -windowInsetY));
            Panel(window, 3f, 1f, windowTop, windowBottom, windowRimTop, windowRimBottom);

            RectTransform viewport = NewRect("Viewport", window);
            Stretch(viewport, new Vector2(1f, 1f), new Vector2(-1f, -1f));
            viewport.gameObject.AddComponent<RectMask2D>();
            float viewHeight = height - 2f * windowInsetY - 2f;
            float viewWidth = width - 2f * sideWidth - 2f;

            RectTransform cardRect = NewRect("Card", viewport);
            Stretch(cardRect, Vector2.zero, Vector2.zero);
            CompassCard card = cardRect.gameObject.AddComponent<CompassCard>();
            card.color = tickColor;
            card.longTick = longTick;
            card.raycastTarget = false;

            TextMeshProUGUI[] labels = new TextMeshProUGUI[labelCount];
            for (int i = 0; i < labelCount; i++)
            {
                RectTransform labelRect = NewRect("Label", viewport);
                labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
                labelRect.sizeDelta = new Vector2(32f, 16f);
                labels[i] = TextOn(labelRect, "", 14f, labelColor, FontStyles.Normal);
                labels[i].enabled = false;
            }

            // the active waypoint, in its navball icon and color; over the labels, below the lubber line
            RectTransform waypointRect = NewRect("Waypoint", viewport);
            waypointRect.anchorMin = waypointRect.anchorMax = new Vector2(0.5f, 0.5f);
            waypointRect.sizeDelta = new Vector2(waypointSize, waypointSize);
            Image waypoint = waypointRect.gameObject.AddComponent<Image>();
            waypoint.preserveAspect = true;
            waypoint.raycastTarget = false;
            waypoint.enabled = false;

            // the card drum turning away at the edges
            float shadeWidth = viewWidth * 0.22f;
            Shade(viewport, "ShadeLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), shadeWidth,
                new Color(0f, 0f, 0f, 0.9f), Color.clear, false);
            Shade(viewport, "ShadeRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), shadeWidth,
                Color.clear, new Color(0f, 0f, 0f, 0.9f), true);

            RectTransform lubber = NewRect("LubberLine", viewport);
            lubber.anchorMin = lubber.anchorMax = new Vector2(0.5f, 0.5f);
            lubber.sizeDelta = new Vector2(2f, viewHeight);
            Image line = lubber.gameObject.AddComponent<Image>();
            line.color = lubberColor;
            line.raycastTarget = false;

            RectTransform glassRect = NewRect("Glass", viewport);
            Stretch(glassRect, Vector2.zero, Vector2.zero);
            ShadeGraphic glass = glassRect.gameObject.AddComponent<ShadeGraphic>();
            glass.horizontal = false;
            glass.from = new Color(1f, 1f, 1f, 0f);
            glass.to = new Color(1f, 1f, 1f, 0.1f);
            glass.power = 2.2f;
            glass.raycastTarget = false;

            // mode switch: click the label, like the header of the navball speed display
            RectTransform modeRect = Side(root, "Mode", left: true);
            TextMeshProUGUI modeLabel = Text(modeRect, "HDG", 15f, modeColor, FontStyles.Bold);
            modeLabel.raycastTarget = true;
            Button button = modeRect.gameObject.AddComponent<Button>();
            button.targetGraphic = modeLabel;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            button.colors = colors;

            RectTransform digitRect = Side(root, "Digits", left: false);
            TextMeshProUGUI digits = Text(digitRect, "000\u00B0", 15f, labelColor, FontStyles.Normal);

            CompassView view = root.gameObject.AddComponent<CompassView>();
            view.card = card;
            view.labels = labels;
            view.modeLabel = modeLabel;
            view.digits = digits;
            view.modeButton = button;
            view.waypoint = waypoint;
            view.labelY = -viewHeight * 0.5f + longTick + 10f;
            view.labelColor = labelColor;
            view.northColor = northColor;

            template = root.gameObject;
        }

        #region helpers

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static RectTransform Side(RectTransform root, string name, bool left)
        {
            RectTransform rect = NewRect(name, root);
            rect.anchorMin = new Vector2(left ? 0f : 1f, 0f);
            rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rect.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rect.anchoredPosition = new Vector2(left ? 3f : -3f, 0f);
            rect.sizeDelta = new Vector2(sideWidth - 4f, -8f);
            return rect;
        }

        private static RoundedPanel Panel(RectTransform rect, float radius, float rim, Color top, Color bottom, Color rimTop, Color rimBottom)
        {
            RoundedPanel panel = rect.gameObject.AddComponent<RoundedPanel>();
            panel.radius = radius;
            panel.rimWidth = rim;
            panel.fillTop = top;
            panel.fillBottom = bottom;
            panel.rimTop = rimTop;
            panel.rimBottom = rimBottom;
            panel.raycastTarget = false;
            return panel;
        }

        private static void Shade(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, float size,
            Color from, Color to, bool flip)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = new Vector2(size, 0f);
            ShadeGraphic shade = rect.gameObject.AddComponent<ShadeGraphic>();
            shade.from = from;
            shade.to = to;
            shade.power = 1.6f;
            shade.flip = flip;
            shade.raycastTarget = false;
        }

        private static TextMeshProUGUI Text(RectTransform parent, string text, float size, Color color, FontStyles style)
        {
            RectTransform rect = NewRect("Text", parent);
            Stretch(rect, Vector2.zero, Vector2.zero);
            return TextOn(rect, text, size, color, style);
        }

        private static TextMeshProUGUI TextOn(RectTransform rect, string text, float size, Color color, FontStyles style)
        {
            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = UISkinManager.TMPFont;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.text = text;
            return tmp;
        }

        #endregion
    }
}
