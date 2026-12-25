using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using FlightCompass;

// Runs FlightCompass' mesh code outside KSP and writes the triangles (root coordinates, colors) as text; see preview.sh.
static class Preview
{
    static readonly BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Color C(string name) => (Color)typeof(CompassPrefab).GetField(name, any).GetValue(null);

    static T Make<T>() where T : Graphic
    {
        T g = (T)Activator.CreateInstance(typeof(T), true);
        typeof(Graphic).GetField("m_Color", any).SetValue(g, Color.white);
        return g;
    }

    static void Dump(TextWriter w, string name, Action<VertexHelper> build)
    {
        VertexHelper vh = new VertexHelper();
        build(vh);
        // VertexHelper's own lists (GetUIVertexStream is native)
        List<Vector3> positions = (List<Vector3>)typeof(VertexHelper).GetField("m_Positions", any).GetValue(vh);
        List<Color32> colors = (List<Color32>)typeof(VertexHelper).GetField("m_Colors", any).GetValue(vh);
        List<int> indices = (List<int>)typeof(VertexHelper).GetField("m_Indices", any).GetValue(vh);
        w.WriteLine("G " + name + " " + indices.Count / 3);
        foreach (int i in indices)
        {
            Vector3 p = positions[i];
            Color32 c = colors[i];
            w.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5}", p.x, p.y, c.r, c.g, c.b, c.a));
        }
    }

    static void Main(string[] args)
    {
        float heading = float.Parse(args[0], CultureInfo.InvariantCulture);
        TextWriter w = Console.Out;
        // layout of CompassPrefab, in root coordinates (pivot at the top center)
        Rect root = new Rect(-123f, -42f, 246f, 42f);
        Rect window = new Rect(-75f, -36f, 150f, 30f);
        Rect view = new Rect(-74f, -35f, 148f, 28f);

        RoundedPanel frame = Make<RoundedPanel>();
        frame.radius = 7f; frame.rimWidth = 1.5f;
        frame.fillTop = C("frameTop"); frame.fillBottom = C("frameBottom"); frame.rimTop = C("frameRimTop"); frame.rimBottom = C("frameRimBottom");
        Dump(w, "frame", vh => frame.Populate(vh, root));

        RoundedPanel win = Make<RoundedPanel>();
        win.radius = 3f; win.rimWidth = 1f;
        win.fillTop = C("windowTop"); win.fillBottom = C("windowBottom"); win.rimTop = C("windowRimTop"); win.rimBottom = C("windowRimBottom");
        Dump(w, "window", vh => win.Populate(vh, window));

        CompassCard card = Make<CompassCard>();
        typeof(Graphic).GetField("m_Color", any).SetValue(card, C("tickColor"));
        typeof(CompassCard).GetField("heading", any).SetValue(card, heading);
        Dump(w, "card", vh => card.Populate(vh, view));

        // labels as the view places them (text, x, y) for the preview script
        float half = view.width * 0.5f / card.pixelsPerDegree + 15f;
        for (int d = Mathf.CeilToInt((heading - half) / 30f) * 30; d <= heading + half; d += 30)
        {
            int n = ((d % 360) + 360) % 360;
            string t = n == 0 ? "N" : n == 90 ? "E" : n == 180 ? "S" : n == 270 ? "W" : (n / 10).ToString();
            w.WriteLine(string.Format(CultureInfo.InvariantCulture, "L {0} {1} {2}", t, view.center.x + card.DegreeToX(d), view.center.y + (-view.height * 0.5f + 8f + 10f)));
        }

        // waypoint marker (optional second argument: its bearing), placed like CompassView does
        if (args.Length > 1)
        {
            float bearing = float.Parse(args[1], CultureInfo.InvariantCulture);
            float degree = heading + Mathf.DeltaAngle(heading, bearing);
            float x = Mathf.Clamp(card.DegreeToX(degree), -view.width * 0.5f, view.width * 0.5f);
            w.WriteLine(string.Format(CultureInfo.InvariantCulture, "M {0} {1}", view.center.x + x, view.center.y));
        }

        float shadeWidth = view.width * 0.22f;
        ShadeGraphic left = Make<ShadeGraphic>();
        left.from = new Color(0f, 0f, 0f, 0.9f); left.to = Color.clear; left.power = 1.6f; left.strips = 8; left.horizontal = true;
        Dump(w, "shadeL", vh => left.Populate(vh, new Rect(view.xMin, view.yMin, shadeWidth, view.height)));
        ShadeGraphic right = Make<ShadeGraphic>();
        right.from = Color.clear; right.to = new Color(0f, 0f, 0f, 0.9f); right.power = 1.6f; right.flip = true; right.strips = 8; right.horizontal = true;
        Dump(w, "shadeR", vh => right.Populate(vh, new Rect(view.xMax - shadeWidth, view.yMin, shadeWidth, view.height)));
        w.WriteLine(string.Format(CultureInfo.InvariantCulture, "Q lubber -1 {0} 2 {1}", view.yMin, view.height));
        ShadeGraphic glass = Make<ShadeGraphic>();
        glass.from = new Color(1f, 1f, 1f, 0f); glass.to = new Color(1f, 1f, 1f, 0.1f); glass.power = 2.2f; glass.strips = 8; glass.horizontal = false;
        Dump(w, "glass", vh => glass.Populate(vh, view));
    }
}
