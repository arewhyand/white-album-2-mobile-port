// SPDX-License-Identifier: Apache-2.0
using Godot;

// Runtime platform faces for text that has no authored bitmap caption. Imported
// captions are preferred; none of these fonts is copied into the application.
public static class Wa2MenuTypography
{
    // Compare new Options prose with the imported Display Mode/Text Speed
    // captions. Their compact serif forms are closer to Times than Palatino's
    // wider, calligraphic shapes. This remains a platform fallback, not a claim
    // that the unidentified original design font has been recovered.
    private static readonly string[] TextFamilies={"Times New Roman","Times","serif"};
    private static readonly string[] TabFamilies={"Palatino Linotype","Palatino","Book Antiqua","serif"};
    public static readonly SystemFont Heading=new() {FontNames=TextFamilies,FontWeight=700};
    public static readonly SystemFont Body=new() {FontNames=TextFamilies,FontWeight=400};
    public static readonly SystemFont Context=new() {FontNames=TabFamilies,FontWeight=700};
    public static readonly SystemFont Tab=new() {FontNames=TabFamilies,FontWeight=700,FontItalic=true};

    internal static Image RasterizeCapitals(string caption)
    {
        const int fontSize=48,spacing=4;
        var font=GD.Load<Font>("res://assets/ui_fonts/NotoSansCJKsc-Regular.otf").GetRids()[0];
        var text=TextServerManager.GetPrimaryInterface();
        var size=new Vector2I(fontSize,0);
        using var line=Image.CreateEmpty(caption.Length*fontSize*2,fontSize*2,false,Image.Format.Rgba8);
        int x=0;
        foreach(char letter in caption)
        {
            long glyph=text.FontGetGlyphIndex(font,fontSize,letter,0);
            text.FontRenderGlyph(font,size,glyph);
            int textureIndex=(int)text.FontGetGlyphTextureIdx(font,size,glyph);
            using var texture=text.FontGetTextureImage(font,size,textureIndex);
            var uv=text.FontGetGlyphUVRect(font,size,glyph);
            using var glyphImage=texture.GetRegion(new Rect2I((Vector2I)uv.Position,(Vector2I)uv.Size));
            glyphImage.Convert(Image.Format.Rgba8);
            var bounds=glyphImage.GetUsedRect();
            // All captions use flat uppercase glyphs that share a baseline.
            line.BlitRect(glyphImage,bounds,new Vector2I(x,line.GetHeight()-bounds.Size.Y));
            x+=bounds.Size.X+spacing;
        }
        return line.GetRegion(line.GetUsedRect());
    }

    public static void StyleTextField(LineEdit field,int fontSize)
    {
        field.AddThemeFontOverride("font",Body);
        field.AddThemeFontSizeOverride("font_size",fontSize);
        field.AddThemeColorOverride("font_color",new Color(.9f,.98f,.98f));
        field.AddThemeColorOverride("font_placeholder_color",new Color(.67f,.82f,.84f));
        field.AddThemeColorOverride("caret_color",Colors.White);
        field.AddThemeStyleboxOverride("normal",new StyleBoxFlat {
            BgColor=new Color(.015f,.08f,.12f,.82f),BorderColor=new Color(.37f,.73f,.79f),
            BorderWidthBottom=1,ContentMarginLeft=12,ContentMarginRight=12
        });
        field.AddThemeStyleboxOverride("focus",new StyleBoxFlat {
            DrawCenter=false,BorderColor=new Color(.68f,.94f,.97f),BorderWidthBottom=2
        });
    }
}
