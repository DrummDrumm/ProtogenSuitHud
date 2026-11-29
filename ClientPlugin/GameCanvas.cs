using System;
using System.Collections.Generic;
using System.IO;
using VRage.Game.Definitions;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace ProtogenSuitHud;

/// <summary>Draws the panel straight to the screen with the game's sprite renderer (screen pixels). Call during a Draw.</summary>
internal sealed class GameCanvas : IHudCanvas
{
    private const string Blank = "Textures\\GUI\\Blank.dds";
    private const string Font = "White";
    private static float lineHeight;
    private readonly Dictionary<string, string> paths = new Dictionary<string, string>();
    private int clips;

    /// <summary>The folder SuitArt's pictures are in.</summary>
    public string ArtFolder = "";

    /// <summary>The sprite renderer expects premultiplied alpha.</summary>
    private static Color Pre(Col c) => new Color(c.R * c.A / 255, c.G * c.A / 255, c.B * c.A / 255, c.A);

    public void Rect(float x, float y, float w, float h, Col col)
    {
        if (col.A == 0 || w <= 0 || h <= 0 || float.IsNaN(x + y + w + h)) return;
        var r = new RectangleF(x, y, w, h);
        MyRenderProxy.DrawSprite(Blank, ref r, null, Pre(col), 0, true, false);
    }

    public void Image(string name, float x, float y, float w, float h, Col tint)
    {
        if (string.IsNullOrEmpty(name) || tint.A == 0 || w <= 0 || h <= 0 || float.IsNaN(x + y + w + h)) return;
        if (!paths.TryGetValue(name, out var path)) paths[name] = path = Path.Combine(ArtFolder, SuitArt.FileName(name));
        var r = new RectangleF(x, y, w, h);
        MyRenderProxy.DrawSprite(path, ref r, null, Pre(tint), 0, true, false);
    }

    public void Text(string text, float x, float cy, float px, Col col, Align align)
    {
        if (string.IsNullOrEmpty(text) || col.A == 0 || px <= 0) return;
        float scale = Scale(px);
        var size = MyFontDefinition.MeasureStringRaw(Font, text, scale);
        if (align != Align.Left) x -= align == Align.Center ? size.X / 2 : size.X;
        int font = (int)MyStringHash.GetOrCompute(Font);
        var at = new Vector2((float)Math.Round(x), (float)Math.Round(cy - px / 2));
        MyRenderProxy.DrawString(font, at + Vector2.One, new Color(0, 0, 0, (int)(col.A * 0.7f)), text, scale, float.PositiveInfinity, true);
        MyRenderProxy.DrawString(font, at, Pre(col), text, scale, float.PositiveInfinity, true);
    }

    public float TextWidth(string text, float px) => string.IsNullOrEmpty(text) ? 0 : MyFontDefinition.MeasureStringRaw(Font, text, Scale(px)).X;

    public void PushClip(float x, float y, float w, float h)
    {
        MyRenderProxy.SpriteScissorPush(new Rectangle((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Ceiling(w), (int)Math.Ceiling(h)));
        clips++;
    }

    public void PopClip()
    {
        if (clips <= 0) return;
        MyRenderProxy.SpriteScissorPop();
        clips--;
    }

    /// <summary>Closes any clip a draw that threw half way left open.</summary>
    public void EndClips() { while (clips > 0) PopClip(); }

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
