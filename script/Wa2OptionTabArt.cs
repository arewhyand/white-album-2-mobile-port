// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Collections.Generic;

// The source Options tabs are 192 x 32. Keep their artwork and new caption
// in that coordinate system, including the shared bottom rule at y=38.
// The parent reserves a larger touch target beyond the authored artwork.
public partial class Wa2OptionTabArt : Control
{
    internal const float MobileTabHeight=50;
    public Wa2Button Button;
    public Texture2D Atlas;
    public int OriginalIndex=-1;
    public bool Selected;
    private bool _held,_pending;
    private Wa2OptionTabCaption _caption;
    public int ArtworkRow=>_held||_pending?32:Selected?0:64;

    public static Rect2 GetMobileStrip(Rect2 content, bool portrait, float bodyTop)
    {
        // Keep the portrait strip below the logo. On narrow landscape
        // windows, shorten the strip enough for the logo to remain beside it.
        float width=Math.Clamp(content.Size.X-(portrait?60:258),176,portrait?504:420);
        return new Rect2(content.End.X-8-width,Math.Max(content.Position.Y,bodyTop+(portrait?72:-8)),width,MobileTabHeight);
    }

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;Size=new Vector2(192,32);
        if(OriginalIndex<0){
            _caption=new Wa2OptionTabCaption {Atlas=Atlas};AddChild(_caption);
        }
        Button.Resized+=Layout;
        Button.ButtonDown+=()=>{_held=true;Refresh();};
        Button.ButtonUp+=()=>{_held=false;Refresh();};
        Layout();Refresh();
    }
    private void Layout()
    {
        float scale=Button.Size.X/192f;
        Scale=Vector2.One*scale;Position=new Vector2(0,39-32*scale);
    }
    private void Refresh()
    {
        _caption?.SetState(ArtworkRow);
        QueueRedraw();
    }
    public void SetPending(bool pending){_pending=pending;Refresh();}
    public void SetSelected(bool selected){Selected=selected;Refresh();}
    public override void _Draw()
    {
        if(Atlas==null)return;
        float row=ArtworkRow;
        if(OriginalIndex>=0){DrawTextureRectRegion(Atlas,new Rect2(0,0,192,32),new Rect2(OriginalIndex*192,row,192,32));return;}
        DrawTextureRectRegion(Atlas,new Rect2(0,0,8,32),new Rect2(0,row,8,32));
        DrawTextureRectRegion(Atlas,new Rect2(8,0,168,32),new Rect2(8,row,1,32));
        DrawTextureRectRegion(Atlas,new Rect2(176,0,16,32),new Rect2(176,row,16,32));
    }
}

// The authored lettering has a cyan-to-white vertical ink gradient, not a
// flat white tint. Sample that ink from the imported OPTION caption at runtime.
// Only the word is new; the three state colors remain the original artwork's.
public partial class Wa2OptionTabCaption : Control
{
    public Texture2D Atlas;
    private ShaderMaterial _ink;
    private static readonly Dictionary<ulong,Texture2D> InkCache=new();
    private Wa2TabTypeface.Match _typeface;
    public string MatchedFamily=>_typeface?.Family??"";
    public float MatchScore=>_typeface?.Score??0;
    public int ImportedGlyphs=>_typeface?.ImportedGlyphs??0;
    public bool UsesCaptionTexture=>_typeface?.Caption!=null;
    internal Rect2I RasterInkBounds()
    {
        using var ink=_typeface?.Caption?.GetImage();
        return ink?.GetUsedRect()??default;
    }
    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;
        if(!InkCache.TryGetValue(Atlas.GetInstanceId(),out var texture)){
            using var original=Atlas.GetImage();using var image=Image.CreateEmpty(1,96,false,Image.Format.Rgba8);
            for(int y=0;y<32;y++){
                // Gold ink in the pressed row locates the same glyph in all
                // three strips, without mistaking the selected blue plate for ink.
                int sourceY=System.Math.Clamp(y,7,25),inkX=26;
                float best=float.NegativeInfinity;
                for(int x=26;x<141;x++){
                    Color pixel=original.GetPixel(x,32+sourceY);
                    float rank=(pixel.R-pixel.B)*pixel.A;
                    if(rank>best){best=rank;inkX=x;}
                }
                for(int state=0;state<3;state++){
                    var ink=original.GetPixel(inkX,state*32+sourceY);
                    image.SetPixel(0,state*32+y,new Color(ink.R,ink.G,ink.B,1));
                }
            }
            texture=ImageTexture.CreateFromImage(image);InkCache[Atlas.GetInstanceId()]=texture;
        }
        _ink=new ShaderMaterial {Shader=new Shader {Code=@"shader_type canvas_item;
            uniform sampler2D ink_strip : filter_linear, repeat_disable;
            uniform float state_row = 64.0;
            uniform float caption_offset = 0.0;
            varying float caption_y;
            void vertex(){caption_y=VERTEX.y+caption_offset;}
            void fragment(){COLOR.rgb=texture(ink_strip,vec2(0.5,(state_row+clamp(caption_y,0.0,31.0)+0.5)/96.0)).rgb;}"}};
        _ink.SetShaderParameter("ink_strip",texture);Material=_ink;
        _typeface=Wa2TabTypeface.For(Atlas);
    }
    public void SetState(int row){_ink?.SetShaderParameter("state_row",row);QueueRedraw();}
    public override void _Draw()
    {
        // Rasterize once at the atlas resolution so small tabs filter the
        // added lettering and the original artwork on the same pixel grid.
        if(_typeface.Caption!=null){
            DrawTexture(_typeface.Caption,Vector2.Zero);
            return;
        }
        var face=Wa2MenuTypography.Tab;
        const int size=24;
        var bounds=_typeface.CaptionBounds;
        float x=bounds.GetCenter().X-face.GetStringSize("MOBILE",fontSize:size).X/2;
        float baseline=bounds.End.Y;
        _ink.SetShaderParameter("caption_offset",baseline);
        DrawSetTransform(new Vector2(x,baseline));
        DrawString(face,Vector2.Zero,"MOBILE",fontSize:size);
    }
}
