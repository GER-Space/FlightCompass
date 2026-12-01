using System;
using KSP.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlightCompass
{
    /// <summary>
    /// Builds and drives the compass UI. It is a 2D version of an old aircraft "whiskey" compass:
    /// a card with ticks and labels scrolls behind a small window with a fixed lubber line.
    /// All sizes are in UI units at 100% scale and get scaled together with the stock altimeter.
    /// </summary>
    internal class CompassWidget
    {
        // design size
        // the outer edges line up with the lower corners of the altimeter frame
        private const float width = 246f;
        private const float height = 42f;
        private const float sideWidth = 48f;
        private const float windowInsetY = 6f;
        // negative: tuck the compass a little under the altimeter frame (it is drawn behind it)
        private const float gap = -4f;
        // limits for matching the altimeter width, in design units
        private const float minWidth = 200f;
        private const float maxWidth = 400f;

        // compass card
        private const float pixelsPerDegree = 1.5f;
        // wide enough for the widest window (maxWidth) at any heading
        private const int cardMin = -180;
        private const int cardMax = 540;
        private const float longTick = 8f;
        private const float shortTick = 5f;

        private static readonly Color tickColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        private static readonly Color labelColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        private static readonly Color northColor = new Color(1f, 0.62f, 0.14f, 1f);
        private static readonly Color lubberColor = new Color(1f, 0.6f, 0.1f, 1f);
        private static readonly Color defaultModeColor = new Color(0.62f, 0.86f, 0.36f, 1f);

        private GameObject gameObject;
        private RectTransform root;
        private RectTransform canvasTransform;
        private RectTransform card;
        private RectTransform altimeterFrame;
        private RectTransform altimeterSlider;
        private TextMeshProUGUI modeLabel;
        private TextMeshProUGUI digits;
        private TMP_FontAsset font;
        private Color modeColor = defaultModeColor;
        private float cardSign = 1f;
        private int lastDigits = -1;
        private readonly Vector3[] corners = new Vector3[4];

        private static Sprite frameSprite;
        private static Sprite windowSprite;
        private static Sprite edgeShadeSprite;
        private static Sprite sheenSprite;

        #region creation

        /// <summary>
        /// Creates the compass below the stock altimeter. Returns null when the flight UI isn't ready yet,
        /// unless useFallback is set; then the compass is placed at the top center of the main canvas.
        /// </summary>
        internal static CompassWidget Create(Action onModeClicked, bool useFallback)
        {
            Component tumbler = FindStockComponent("KSP.UI.Screens.Flight.AltitudeTumbler");
            if (tumbler == null && !useFallback)
            {
                return null;
            }

            Canvas canvas = null;
            if (tumbler != null)
            {
                Canvas parentCanvas = tumbler.GetComponentInParent<Canvas>();
                if (parentCanvas != null)
                {
                    canvas = parentCanvas.rootCanvas;
                }
            }
            if (canvas == null && UIMasterController.Instance != null)
            {
                canvas = UIMasterController.Instance.mainCanvas;
            }
            if (canvas == null)
            {
                return null;
            }

            CompassWidget widget = new CompassWidget();
            widget.canvasTransform = canvas.transform as RectTransform;
            widget.cardSign = Settings.reversedCard ? -1f : 1f;

            Sprite stockFrame = null;
            if (tumbler != null)
            {
                widget.altimeterFrame = FindAltimeterFrame(tumbler.transform as RectTransform, canvas.transform, out stockFrame);
                Component slider = FindStockComponent("KSP.UI.Screens.AltimeterSliderButtons");
                if (slider != null)
                {
                    widget.altimeterSlider = slider.transform as RectTransform;
                }
            }
            else
            {
                Log.UserWarning("stock altimeter not found, using the fallback position");
            }

            widget.FindStockFont(canvas);
            widget.Build(Settings.useStockFrame ? stockFrame : null, onModeClicked);
            Log.Normal("compass created, frame: " + (widget.altimeterFrame != null ? widget.altimeterFrame.name : "none") +
                ", slider: " + (widget.altimeterSlider != null ? widget.altimeterSlider.name : "none"));
            return widget;
        }

        /// <summary>
        /// Finds a stock UI component by its type name. Done by name, so a renamed class only disables
        /// the nice placement instead of breaking the whole mod.
        /// </summary>
        private static Component FindStockComponent(string typeName)
        {
            Type type = typeof(FlightGlobals).Assembly.GetType(typeName, false);
            if (type == null)
            {
                return null;
            }
            return UnityEngine.Object.FindObjectOfType(type) as Component;
        }

        /// <summary>
        /// Walks up from the altitude tumbler until it finds the frame image around it.
        /// </summary>
        private static RectTransform FindAltimeterFrame(RectTransform tumbler, Transform canvas, out Sprite stockSprite)
        {
            stockSprite = null;
            if (tumbler == null)
            {
                return null;
            }

            float tumblerWidth = WorldWidth(tumbler);
            Transform current = tumbler.parent;
            while (current != null && current != canvas)
            {
                RectTransform rect = current as RectTransform;
                Image image = current.GetComponent<Image>();
                if (rect != null && image != null && image.enabled && WorldWidth(rect) >= tumblerWidth * 1.02f)
                {
                    // only reuse the sprite if it can be stretched without distortion
                    if (image.sprite != null && image.sprite.border != Vector4.zero)
                    {
                        stockSprite = image.sprite;
                    }
                    return rect;
                }
                current = current.parent;
            }
            return tumbler;
        }

        private static float WorldWidth(RectTransform rect)
        {
            Vector3[] c = new Vector3[4];
            rect.GetWorldCorners(c);
            return Vector3.Distance(c[0], c[3]);
        }

        /// <summary>
        /// Uses the font of the navball speed display, so the text looks like the rest of the flight UI.
        /// </summary>
        private void FindStockFont(Canvas canvas)
        {
            Component speedDisplay = FindStockComponent("KSP.UI.Screens.Flight.SpeedDisplay");
            if (speedDisplay != null)
            {
                TextMeshProUGUI text = speedDisplay.GetComponentInChildren<TextMeshProUGUI>(true);
                if (text != null && text.font != null)
                {
                    font = text.font;
                    modeColor = text.color;
                    return;
                }
            }
            foreach (TextMeshProUGUI text in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text.font != null)
                {
                    font = text.font;
                    return;
                }
            }
        }

        private void Build(Sprite stockFrame, Action onModeClicked)
        {
            CreateSprites();

            root = NewRect("FlightCompass", canvasTransform);
            gameObject = root.gameObject;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(width, height);
            PlaceBehindAltimeter();

            // bezel
            AddImage(root, stockFrame != null ? stockFrame : frameSprite, Color.white, true);

            // window with the card
            RectTransform window = NewRect("Window", root);
            Stretch(window, new Vector2(sideWidth, windowInsetY), new Vector2(-sideWidth, -windowInsetY));
            AddImage(window, windowSprite, Color.white, true);

            RectTransform viewport = NewRect("Viewport", window);
            Stretch(viewport, new Vector2(1f, 1f), new Vector2(-1f, -1f));
            viewport.gameObject.AddComponent<RectMask2D>();
            float viewHeight = height - 2f * windowInsetY - 2f;
            float viewWidth = width - 2f * sideWidth - 2f;

            card = NewRect("Card", viewport);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = Vector2.zero;
            BuildCard(viewHeight);

            // fake the curvature of the card drum
            float shadeWidth = viewWidth * 0.22f;
            RectTransform leftShade = NewRect("ShadeLeft", viewport);
            leftShade.anchorMin = new Vector2(0f, 0f);
            leftShade.anchorMax = new Vector2(0f, 1f);
            leftShade.pivot = new Vector2(0f, 0.5f);
            leftShade.sizeDelta = new Vector2(shadeWidth, 0f);
            AddImage(leftShade, edgeShadeSprite, Color.white, false);

            RectTransform rightShade = NewRect("ShadeRight", viewport);
            rightShade.anchorMin = new Vector2(1f, 0f);
            rightShade.anchorMax = new Vector2(1f, 1f);
            rightShade.pivot = new Vector2(0f, 0.5f);
            rightShade.sizeDelta = new Vector2(shadeWidth, 0f);
            rightShade.localScale = new Vector3(-1f, 1f, 1f);
            AddImage(rightShade, edgeShadeSprite, Color.white, false);

            // lubber line
            RectTransform lubber = NewRect("LubberLine", viewport);
            lubber.anchorMin = lubber.anchorMax = new Vector2(0.5f, 0.5f);
            lubber.sizeDelta = new Vector2(2f, viewHeight);
            AddImage(lubber, null, lubberColor, false);

            // glass reflection
            RectTransform sheen = NewRect("Glass", viewport);
            Stretch(sheen, Vector2.zero, Vector2.zero);
            AddImage(sheen, sheenSprite, Color.white, false);

            // mode switch, works like the clickable header of the navball speed display
            RectTransform modeButton = NewRect("ModeButton", root);
            modeButton.anchorMin = new Vector2(0f, 0f);
            modeButton.anchorMax = new Vector2(0f, 1f);
            modeButton.pivot = new Vector2(0f, 0.5f);
            modeButton.anchoredPosition = new Vector2(3f, 0f);
            modeButton.sizeDelta = new Vector2(sideWidth - 4f, -8f);
            Image hitArea = AddImage(modeButton, null, new Color(0f, 0f, 0f, 0f), false);
            hitArea.raycastTarget = true;
            modeLabel = AddText(modeButton, "Mode", "HDG", 15f, modeColor, FontStyles.Bold);
            Button button = modeButton.gameObject.AddComponent<Button>();
            button.targetGraphic = modeLabel;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => onModeClicked());

            // digital readout
            RectTransform digitRect = NewRect("Digits", root);
            digitRect.anchorMin = new Vector2(1f, 0f);
            digitRect.anchorMax = new Vector2(1f, 1f);
            digitRect.pivot = new Vector2(1f, 0.5f);
            digitRect.anchoredPosition = new Vector2(-3f, 0f);
            digitRect.sizeDelta = new Vector2(sideWidth - 4f, -8f);
            digits = AddText(digitRect, "Value", "000\u00B0", 15f, labelColor, FontStyles.Normal);
            digitRect.gameObject.SetActive(Settings.showDigits);
        }

        private void BuildCard(float viewHeight)
        {
            float bottom = -viewHeight / 2f;
            for (int degree = cardMin; degree <= cardMax; degree += 5)
            {
                float x = cardSign * degree * pixelsPerDegree;
                bool major = degree % 10 == 0;
                float length = major ? longTick : shortTick;

                RectTransform tick = NewRect("Tick", card);
                tick.anchorMin = tick.anchorMax = new Vector2(0.5f, 0.5f);
                tick.sizeDelta = new Vector2(major ? 1.2f : 1f, length);
                tick.anchoredPosition = new Vector2(x, bottom + 1f + length / 2f);
                AddImage(tick, null, tickColor, false);

                if (degree % 30 != 0)
                {
                    continue;
                }
                int normalized = ((degree % 360) + 360) % 360;
                string text;
                Color color = labelColor;
                switch (normalized)
                {
                    case 0: text = "N"; color = northColor; break;
                    case 90: text = "E"; break;
                    case 180: text = "S"; break;
                    case 270: text = "W"; break;
                    default: text = (normalized / 10).ToString(); break;
                }
                bool cardinal = normalized % 90 == 0;

                RectTransform label = NewRect("Label", card);
                label.anchorMin = label.anchorMax = new Vector2(0.5f, 0.5f);
                label.sizeDelta = new Vector2(32f, 16f);
                label.anchoredPosition = new Vector2(x, bottom + longTick + 10f);
                AddText(label, "Text", text, cardinal ? 16f : 14f, color, cardinal ? FontStyles.Bold : FontStyles.Normal);
            }
        }

        #endregion

        #region runtime

        /// <summary>
        /// Keeps the compass below the altimeter. The altimeter buttons slide out below the altimeter,
        /// so the compass follows their lower edge instead of covering them.
        /// </summary>
        internal void UpdateLayout()
        {
            float scale = Settings.scale;
            Vector3 position;

            if (altimeterFrame != null)
            {
                altimeterFrame.GetWorldCorners(corners);
                Vector3 bottomLeft = canvasTransform.InverseTransformPoint(corners[0]);
                Vector3 topRight = canvasTransform.InverseTransformPoint(corners[2]);
                float bottom = bottomLeft.y;
                float center = (bottomLeft.x + topRight.x) / 2f;

                if (altimeterSlider != null && altimeterSlider.gameObject.activeInHierarchy)
                {
                    altimeterSlider.GetWorldCorners(corners);
                    float sliderBottom = canvasTransform.InverseTransformPoint(corners[0]).y;
                    if (sliderBottom < bottom)
                    {
                        bottom = sliderBottom;
                    }
                }

                // follow the altimeter UI scale
                float canvasScale = canvasTransform.lossyScale.x;
                if (canvasScale > 0f)
                {
                    scale *= Mathf.Clamp(altimeterFrame.lossyScale.x / canvasScale, 0.25f, 4f);
                }
                position = new Vector3(center + Settings.xOffset * scale, bottom - (gap + Settings.yOffset) * scale, 0f);

                // same width as the altimeter; the window gets wider, text and ticks keep their size
                if (Settings.matchWidth > 0f)
                {
                    float matched = (topRight.x - bottomLeft.x) * Settings.matchWidth / scale;
                    root.sizeDelta = new Vector2(Mathf.Clamp(matched, minWidth, maxWidth), height);
                }
            }
            else
            {
                position = new Vector3(Settings.xOffset * scale, canvasTransform.rect.yMax - (80f + Settings.yOffset) * scale, 0f);
            }

            root.localScale = new Vector3(scale, scale, 1f);
            root.localPosition = position;
        }

        /// <summary>
        /// Puts the compass in front of the altimeter group in the hierarchy, so it is drawn behind it
        /// and can tuck under the frame without covering its edge.
        /// </summary>
        private void PlaceBehindAltimeter()
        {
            Transform top = altimeterFrame;
            while (top != null && top.parent != canvasTransform)
            {
                top = top.parent;
            }
            if (top != null)
            {
                root.SetSiblingIndex(top.GetSiblingIndex());
            }
            else
            {
                root.SetAsLastSibling();
            }
        }

        internal void SetHeading(float heading)
        {
            card.anchoredPosition = new Vector2(-cardSign * heading * pixelsPerDegree, 0f);

            if (Settings.showDigits)
            {
                int value = Mathf.RoundToInt(heading) % 360;
                if (value != lastDigits)
                {
                    lastDigits = value;
                    digits.text = value.ToString("000") + "\u00B0";
                }
            }
        }

        internal void SetMode(bool cameraMode)
        {
            modeLabel.text = cameraMode ? "CAM" : "HDG";
        }

        internal void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        internal void Destroy()
        {
            if (gameObject != null)
            {
                UnityEngine.Object.Destroy(gameObject);
            }
        }

        #endregion

        #region helpers

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = go.GetComponent<RectTransform>();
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

        private static Image AddImage(RectTransform rect, Sprite sprite, Color color, bool sliced)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI AddText(RectTransform parent, string name, string text, float size, Color color, FontStyles style)
        {
            RectTransform rect = NewRect(name, parent);
            Stretch(rect, Vector2.zero, Vector2.zero);
            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }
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

        #region procedural sprites

        private static void CreateSprites()
        {
            if (frameSprite != null)
            {
                return;
            }
            // dark metal bezel, similar to the stock altimeter and staging frames
            frameSprite = RoundedSprite(32, 7, 8,
                new Color(0.54f, 0.58f, 0.61f), new Color(0.29f, 0.32f, 0.36f),
                new Color(0.68f, 0.71f, 0.74f), new Color(0.2f, 0.22f, 0.25f), 1.5f);
            // instrument window
            windowSprite = RoundedSprite(16, 3, 5,
                new Color(0.035f, 0.035f, 0.04f), new Color(0.015f, 0.015f, 0.02f),
                new Color(0.12f, 0.13f, 0.14f), new Color(0.6f, 0.63f, 0.66f), 1f);
            edgeShadeSprite = GradientSprite(32, 1, horizontal: true, from: new Color(0f, 0f, 0f, 0.9f), to: new Color(0f, 0f, 0f, 0f), power: 1.6f);
            sheenSprite = GradientSprite(1, 32, horizontal: false, from: new Color(1f, 1f, 1f, 0f), to: new Color(1f, 1f, 1f, 0.10f), power: 2.2f);
        }

        /// <summary>
        /// Rounded rectangle with a vertical gradient and a rim that is lighter at the top than at the bottom.
        /// </summary>
        private static Sprite RoundedSprite(int size, int radius, int border, Color fillTop, Color fillBottom, Color rimTop, Color rimBottom, float rimWidth)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float t = (y + 0.5f) / size;
                Color fill = Color.Lerp(fillBottom, fillTop, t);
                Color rim = Color.Lerp(rimBottom, rimTop, t);
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float distance = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)) - radius;
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    float rimAmount = Mathf.Clamp01(distance + rimWidth + 0.5f);
                    Color color = Color.Lerp(fill, rim, rimAmount);
                    color.a = alpha;
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite GradientSprite(int w, int h, bool horizontal, Color from, Color to, float power)
        {
            Texture2D texture = new Texture2D(w, h, TextureFormat.ARGB32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            int steps = horizontal ? w : h;
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float t = ((horizontal ? x : y) + 0.5f) / steps;
                    pixels[y * w + x] = Color.Lerp(from, to, Mathf.Pow(t, 1f / power));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        #endregion
    }
}
