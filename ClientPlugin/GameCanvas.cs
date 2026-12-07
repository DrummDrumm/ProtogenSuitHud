using System;
using System.Collections.Generic;
using System.IO;
using VRage.Game.Definitions;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace ProtogenSuitHud;

/// <summary>What a recorded panel was drawn from: it is replayed until one of these changes.</summary>
internal struct PanelKey
{
    public SuitState State;
    public int Style, Tab, HoverTab, HoverSwitch;
    public bool Background;
    public float Opacity, Right, Bottom, K, GravX, GravY, GravFill;
    /// <summary>The steps of the panel's clock that change the picture: the blink and the warning's static.</summary>
    public long Blink, Noise;

    public bool Same(ref PanelKey o) =>
        ReferenceEquals(State, o.State) && Style == o.Style && Tab == o.Tab && HoverTab == o.HoverTab && HoverSwitch == o.HoverSwitch
        && Background == o.Background && Opacity == o.Opacity && Right == o.Right && Bottom == o.Bottom && K == o.K
        && GravX == o.GravX && GravY == o.GravY && GravFill == o.GravFill && Blink == o.Blink && Noise == o.Noise;
}

/// <summary>
/// Draws the panel to the screen with the game's sprite renderer (screen pixels). Call during a Draw.
/// A panel is recorded as a list of sprites and strings (the text measured once) and that list is replayed each frame
/// until what it was drawn from changes: see Plugin.DrawAt.
/// </summary>
internal sealed class GameCanvas : IHudCanvas
{
    private enum Kind : byte { Sprite, Text, PushClip, PopClip }

    private struct Op
    {
        public Kind Kind;
        /// <summary>A sprite's texture, or a string.</summary>
        public string S;
        public RectangleF R;
        public Color C, Shadow;
        public Vector2 At;
        public float Scale;
        public Rectangle Clip;
    }

    private readonly List<Op> ops = new List<Op>(256);
    private PanelKey key;
    private bool recorded;
    private static int font = -1;

    private const string Blank = "Textures\\GUI\\Blank.dds";
    private const string Font = "White";
    private static float lineHeight;
    private readonly Dictionary<string, string> paths = new Dictionary<string, string>();
    private int clips;

    /// <summary>True while the recorded panel was drawn from this.</summary>
    public bool Has(ref PanelKey k) => recorded && key.Same(ref k);

    /// <summary>Starts a new recording: what is drawn from here on is kept, not shown.</summary>
    public void Begin() { ops.Clear(); clips = 0; recorded = false; }

    /// <summary>Ends the recording, closing any clip left open.</summary>
    public void End(ref PanelKey k)
    {
        while (clips > 0) PopClip();
        key = k;
        recorded = true;
    }

    /// <summary>Forgets the recording (a draw that threw half way).</summary>
    public void Drop() { ops.Clear(); clips = 0; recorded = false; key = default(PanelKey); }

    /// <summary>Shows the recorded panel.</summary>
    public void Replay()
    {
        if (!recorded) return;
        if (font < 0) font = (int)MyStringHash.GetOrCompute(Font);
        int open = 0;
        try
        {
            for (int i = 0; i < ops.Count; i++)
            {
                var o = ops[i];
                switch (o.Kind)
                {
                    case Kind.Sprite: MyRenderProxy.DrawSprite(o.S, ref o.R, null, o.C, 0, true, false); break;
                    case Kind.Text:
                        MyRenderProxy.DrawString(font, o.At + Vector2.One, o.Shadow, o.S, o.Scale, float.PositiveInfinity, true);
                        MyRenderProxy.DrawString(font, o.At, o.C, o.S, o.Scale, float.PositiveInfinity, true);
                        break;
                    case Kind.PushClip: MyRenderProxy.SpriteScissorPush(o.Clip); open++; break;
                    default: if (open > 0) { MyRenderProxy.SpriteScissorPop(); open--; } break;
                }
            }
        }
        finally { while (open-- > 0) MyRenderProxy.SpriteScissorPop(); }
    }

    /// <summary>The folder SuitArt's pictures are in.</summary>
    public string ArtFolder = "";

    /// <summary>The sprite renderer expects premultiplied alpha.</summary>
    private static Color Pre(Col c) => new Color(c.R * c.A / 255, c.G * c.A / 255, c.B * c.A / 255, c.A);

    public void Rect(float x, float y, float w, float h, Col col)
    {
        if (col.A == 0 || w <= 0 || h <= 0 || float.IsNaN(x + y + w + h)) return;
        ops.Add(new Op { Kind = Kind.Sprite, S = Blank, R = new RectangleF(x, y, w, h), C = Pre(col) });
    }

    public void Image(string name, float x, float y, float w, float h, Col tint)
    {
        if (string.IsNullOrEmpty(name) || tint.A == 0 || w <= 0 || h <= 0 || float.IsNaN(x + y + w + h)) return;
        if (!paths.TryGetValue(name, out var path)) paths[name] = path = Path.Combine(ArtFolder, SuitArt.FileName(name));
        ops.Add(new Op { Kind = Kind.Sprite, S = path, R = new RectangleF(x, y, w, h), C = Pre(tint) });
    }

    public void Text(string text, float x, float cy, float px, Col col, Align align)
    {
        if (string.IsNullOrEmpty(text) || col.A == 0 || px <= 0) return;
        float scale = Scale(px);
        var size = MyFontDefinition.MeasureStringRaw(Font, text, scale);
        if (align != Align.Left) x -= align == Align.Center ? size.X / 2 : size.X;
        ops.Add(new Op
        {
            Kind = Kind.Text, S = text, Scale = scale, C = Pre(col), Shadow = new Color(0, 0, 0, (int)(col.A * 0.7f)),
            At = new Vector2((float)Math.Round(x), (float)Math.Round(cy - px / 2)),
        });
    }

    public float TextWidth(string text, float px) => string.IsNullOrEmpty(text) ? 0 : MyFontDefinition.MeasureStringRaw(Font, text, Scale(px)).X;

    public void PushClip(float x, float y, float w, float h)
    {
        ops.Add(new Op { Kind = Kind.PushClip, Clip = new Rectangle((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Ceiling(w), (int)Math.Ceiling(h)) });
        clips++;
    }

    public void PopClip()
    {
        if (clips <= 0) return;
        ops.Add(new Op { Kind = Kind.PopClip });
        clips--;
    }

    /// <summary>Font scale that gives a line of px pixels.</summary>
    private static float Scale(float px)
    {
        if (lineHeight <= 0)
        {
            lineHeight = MyFontDefinition.MeasureStringRaw(Font, "Ag", 1f).Y;
            if (lineHeight <= 0) lineHeight = 30f;
        }
        return px / lineHeight;
    }
}
