// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;

// Shared production rendering: this component runs unchanged in the iPhone
// Godot viewport and in the desktop inspection harness. It never reads screenshots.
public partial class Wa2MobileMenuFrame : Control
{
    public Texture2D Header, Footer;
    private sealed record FooterArtwork(Texture2D Wave,Color Tint);
    private sealed record HeaderArtwork(Texture2D Cap,Texture2D Strip);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,FooterArtwork> Footers=new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,HeaderArtwork> Headers=new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,HeaderArtwork> CutoutHeaders=new();
    private const int HeaderWidth=1280,CapWidth=64,CapHeight=64;

    private static HeaderArtwork PrepareHeader(Texture2D header,bool cutout)
    {
        using var source=header.GetImage();
        Color edge=new Color(0,0,0,0);
        foreach(int x in new[]{8,350,500,650,800,1270})edge+=source.GetPixel(x,0);
        edge/=6;
        using var cap=cutout?BuildCutoutCap(source,edge):null;
        // The PC header intentionally cuts through the artwork at its upper
        // edge. Blend the first rows into the local color of the extension.
        source.Convert(Image.Format.Rgba8);
        for(int x=0;x<HeaderWidth;x++)
        {
            Color seam=cap?.GetPixel(x*CapWidth/HeaderWidth,CapHeight-1)??edge;
            int depth=x<320?7:12;
            for(int y=0;y<depth;y++)
                source.SetPixel(x,y,seam.Lerp(source.GetPixel(x,y),Mathf.SmoothStep(0,1,Mathf.Pow(y/(float)depth,.8f))));
        }
        return new HeaderArtwork(cap==null?null:ImageTexture.CreateFromImage(cap),ImageTexture.CreateFromImage(source));
    }

    private static Image BuildCutoutCap(Image source,Color edge)
    {
        // Use only the ribbon's palette. The broad glow fades out at the
        // join, where the original strip takes over.
        Color top=edge.Darkened(.22f);
        Color illuminated=source.GetPixel(8,21);
        var cap=Image.CreateEmpty(CapWidth,CapHeight,false,Image.Format.Rgba8);
        for(int y=0;y<CapHeight;y++)
        {
            float t=y/(float)(CapHeight-1);
            float ease=t*(2-t);
            float glow=4*t*(1-t);
            Color tone=top.Lerp(edge,ease);
            for(int x=0;x<CapWidth;x++)
            {
                float u=x/(float)(CapWidth-1);
                float falloff=1-Mathf.SmoothStep(0,.58f,Mathf.Abs(u-.5f));
                cap.SetPixel(x,y,tone.Lerp(illuminated,.21f*falloff*glow*glow));
            }
        }
        return cap;
    }

    private static FooterArtwork PrepareFooter(Texture2D footer)
    {
        using var image=footer.GetImage();
        Color tint=new Color(0,0,0,0);
        for(int x=0;x<1280;x+=40)tint+=image.GetPixel(x,14);
        tint/=32;
        // Fade the first few authored rows in from the extension color.
        // Repeating a patterned row makes vertical streaks on tall displays.
        for(int y=14;y<22;y++)
        for(int x=0;x<1280;x++)
            image.SetPixel(x,y,tint.Lerp(image.GetPixel(x,y),(y-14)/8f));
        return new FooterArtwork(ImageTexture.CreateFromImage(image),tint);
    }
    public Rect2 SafeArea;
    private bool Portrait => Size.Y>Size.X;
    // Grow the iPhone's content column by half of the extra safe width.
    // The remaining width stays available to the scene and ribbon artwork.
    internal const float PortraitReferenceWidth=440, LandscapeReferenceWidth=828;
    public Rect2 ContentArea
    {
        get
        {
            float reference=Portrait?PortraitReferenceWidth:LandscapeReferenceWidth;
            float spare=SafeArea.Size.X-reference;
            if(spare<=0)return SafeArea;
            float width=reference+Math.Min(180,spare/2);
            return new Rect2(SafeArea.GetCenter().X-width/2,SafeArea.Position.Y,width,SafeArea.Size.Y);
        }
    }
    public float HeaderScale => Math.Min(Portrait?.55f:.75f,ContentArea.Size.X/800f);
    // Only a tall portrait cutout needs the tinted extension. Shallow
    // tablet and bezel insets still constrain interactive content.
    private const float TallPortraitInset=40;
    public float HeaderTop => Portrait && SafeArea.Position.Y>=TallPortraitInset ? SafeArea.Position.Y : 0;
    public float BodyTop => Math.Max(SafeArea.Position.Y,HeaderTop+36*HeaderScale);
    internal const float DefaultFooterHeight=52;
    internal const float FooterControlHeight=44;
    private int LogoSourceWidth => Wa2GameData.Current?.IsSpecialContents == true ? 208 : 64;
    internal float LeafWidth => LogoSourceWidth * .75f;
    internal float SafeFooterDepth { get; set; }=FooterControlHeight;
    internal float LeafCenter { get; set; }
    public float FooterHeight => Math.Max(DefaultFooterHeight,SafeFooterDepth + Size.Y - SafeArea.End.Y);
    public override void _Draw()
    {
        if (Header == null || Footer == null || Size.X <= 0) return;
        float s = HeaderScale, w = Size.X, h = Size.Y;
        var content=ContentArea;
        float headerTop=HeaderTop;
        var header=headerTop>0?CutoutHeaders.GetValue(Header,texture=>PrepareHeader(texture,true)):
            !Portrait?Headers.GetValue(Header,texture=>PrepareHeader(texture,false)):null;
        var strip=header?.Strip??Header;
        float[] sx = { 0, 32, 320, 928, 1248, 1280 };
        float[] dx = { 0, content.Position.X + 32*s, content.Position.X + 320*s,
            content.End.X - 352*s, content.End.X - 32*s, w };
        for (int x=0;x<5;x++)
        {
            float width=dx[x+1]-dx[x],sourceWidth=sx[x+1]-sx[x];
            if(header?.Cap is {} cap)
                DrawTextureRectRegion(cap,new Rect2(dx[x],0,width,headerTop+.25f),
                    new Rect2(sx[x]*CapWidth/HeaderWidth,0,sourceWidth*CapWidth/HeaderWidth,CapHeight));
            DrawTextureRectRegion(strip,new Rect2(dx[x],headerTop,width,36*s),new Rect2(sx[x],0,sourceWidth,36));
        }
        s=0.75f;
        // Extend the color above the source wave while leaving its vertical
        // scale alone. A short blend carries the actual opening row into it.
        float[] fx={0,640-LogoSourceWidth/2,640+LogoSourceWidth/2,1280};
        float[] tx={0,LeafCenter-LeafWidth/2,LeafCenter+LeafWidth/2,w};
        // Align the original embedded Leaf logo with the safe footer controls.
        // Carry the final dark row through the home-indicator inset.
        float top=h-FooterHeight,waveY=SafeArea.End.Y-38.5f,waveEnd=waveY+42*s;
        var artwork=Footers.GetValue(Footer,PrepareFooter);
        DrawRect(new Rect2(0,top,w,waveY-top+.5f),artwork.Tint);
        DrawTextureRectRegion(Footer,new Rect2(0,top-1.5f,w,1.5f),new Rect2(0,12,1280,2));
        for(int x=0;x<3;x++)
        {
            float width=tx[x+1]-tx[x],sourceWidth=fx[x+1]-fx[x];
            DrawTextureRectRegion(artwork.Wave,new Rect2(tx[x],waveY,width,waveEnd-waveY),
                new Rect2(fx[x],14,sourceWidth,42));
            DrawTextureRectRegion(artwork.Wave,new Rect2(tx[x],waveEnd,width,h-waveEnd),
                new Rect2(fx[x],55,sourceWidth,1));
        }
    }
}

public partial class BasePage
{
    protected Wa2MobileMenuFrame MobileFrame;
    private const float FooterExitWidth=68;
    private const float FooterEdgeInset=8;
    private const int ExitCaptionLeft=1, ExitCaptionRight=28;
    private const int ReturnCaptionExtension=12;
    private Wa2Button _returnToTitle;
    private sealed record FooterStates(Texture2D Normal,Texture2D Hover,Texture2D Pressed,Texture2D Disabled,Texture2D Focused)
    {
        public void Apply(Wa2Button button)
        {
            button.TextureNormal=Normal;button.TextureHover=Hover;button.TexturePressed=Pressed;
            button.TextureDisabled=Disabled;button.TextureFocused=Focused;
        }
    }
    private FooterStates _titleStates,_replayStates;

    private static Texture2D DeriveReturnArtwork(Texture2D texture,bool replay)
    {
        if(texture is not AtlasTexture state)return texture;
        using var atlas=state.Atlas.GetImage();
        atlas.Convert(Image.Format.Rgba8);
        var cell=(Vector2I)state.Region.Position;
        int width=state.GetWidth()+ReturnCaptionExtension,height=state.GetHeight();
        using var output=Image.CreateEmpty(width,height,false,Image.Format.Rgba8);
        output.BlitRect(atlas,new Rect2I(cell+new Vector2I(29,0),new Vector2I(state.GetWidth()-29,height)),
            new Vector2I(29+ReturnCaptionExtension,0));

        // Use the original frame and rotate the marker inside it.
        using var arrow=atlas.GetRegion(new Rect2I(cell+new Vector2I(34,4),new Vector2I(17,17)));
        arrow.Rotate90(ClockDirection.Clockwise);
        output.BlitRect(arrow,new Rect2I(0,0,17,17),new Vector2I(34+ReturnCaptionExtension,4));
        if(!replay)
        {
            // EXIT supplies T, I and E. DEFAULT has the matching authored L
            // in the same face and baseline, with a cell for each state.
            using var defaults=Wa2Resource.GetTgaImage("sys_03030.tga").GetImage();
            defaults.Convert(Image.Format.Rgba8);
            const int captionWidth=38, captionTop=12;
            using var caption=Image.CreateEmpty(captionWidth,height,false,Image.Format.Rgba8);
            int x=0;
            void CopyStroke(Image source,Vector2I origin,int sx,int y,int strokeWidth,int strokeHeight,int inset=0,bool overlay=false)
            {
                var stroke=new Rect2I(origin+new Vector2I(sx,y),new Vector2I(strokeWidth,strokeHeight));
                var destination=new Vector2I(x+inset,y);
                if(overlay)caption.BlendRect(source,stroke,destination);
                else caption.BlitRect(source,stroke,destination);
            }
            // Slice around the strokes to exclude glow from neighbouring
            // letters in the baked words. Keep the real cap and antialiasing.
            void CopyT(int inset=0)
            {
                CopyStroke(atlas,cell,20,0,9,15,inset,overlay:inset!=0);
                CopyStroke(atlas,cell,22,15,4,height-15,2+inset);
                x+=9;
            }
            CopyT();
            CopyStroke(atlas,cell,17,0,3,height);x+=3;
            int secondT=x;x+=9;
            var defaultCell=new Vector2I(0,cell.Y);
            CopyStroke(defaults,defaultCell,47,0,4,19);
            CopyStroke(defaults,defaultCell,47,19,8,height-19);x+=8;
            CopyStroke(atlas,cell,0,0,9,height);
            // Place the shifted cap over the edge of L without clipping either glyph.
            x=secondT;
            CopyT(inset:1);
            // Compact the longer word horizontally. Keep EXIT's full cap
            // height and baseline, and end the lettering at the same gutter.
            const int tunedWidth=32;
            caption.FixAlphaEdges();
            using var tunedCaption=caption.GetRegion(new Rect2I(0,captionTop,captionWidth,height-captionTop));
            tunedCaption.Resize(tunedWidth,height-captionTop,Image.Interpolation.Bilinear);
            var inkBounds=tunedCaption.GetUsedRect();
            output.BlitRect(tunedCaption,inkBounds,
                new Vector2I(ExitCaptionRight+ReturnCaptionExtension-inkBounds.Size.X,captionTop+inkBounds.Position.Y));
            output.FixAlphaEdges();
            return ImageTexture.CreateFromImage(output);
        }
        // Align the clean caption to the original Exit ink rather than the
        // hitbox. Use the mounted state texture's brighter stroke color.
        using var exitInk=atlas.GetRegion(new Rect2I(cell,new Vector2I(29,24)));
        var exitBounds=exitInk.GetUsedRect();
        Color ink=Colors.Transparent;
        for(int y=exitBounds.Position.Y;y<exitBounds.End.Y;y++)
        for(int x=exitBounds.Position.X;x<exitBounds.End.X;x++)
        {
            var pixel=exitInk.GetPixel(x,y);
            if(pixel.A*pixel.V>ink.A*ink.V)ink=pixel;
        }

        // Sample the supersampled text back to the original atlas density.
        // Both words then receive the same filtering from the live buttons.
        using var lettering=RasterizeFooterCaption("REPLAY");
        int inkHeight=exitBounds.Size.Y,inkWidth=Math.Min(38,Mathf.RoundToInt(inkHeight*lettering.GetWidth()/(float)lettering.GetHeight()));
        lettering.Resize(inkWidth,inkHeight,Image.Interpolation.Lanczos);
        int left=exitBounds.End.X+ReturnCaptionExtension-inkWidth,top=exitBounds.End.Y-inkHeight;
        // Keep the ink color under the transparent pixels as well. Linear
        // filtering across black transparent padding creates a dark fringe.
        for(int y=0;y<24;y++)
        for(int x=0;x<41;x++)
        {
            float coverage=x>=left && x<left+inkWidth && y>=top && y<top+inkHeight
                ? lettering.GetPixel(x-left,y-top).A : 0;
            output.SetPixel(x,y,new Color(ink.R,ink.G,ink.B,ink.A*coverage));
        }
        return ImageTexture.CreateFromImage(output);
    }

    private static Image RasterizeFooterCaption(string caption)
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

    protected bool UsesCompactRestoreFooter =>
        MobileFrame.Size.Y>MobileFrame.Size.X && MobileFrame.ContentArea.Size.X<390;

    protected void ConfigureTitleShortcut(Rect2 safe,Action request,bool compactFooter=false,bool reserveRestore=true)
    {
        if(_returnToTitle==null)
        {
            FooterStates MatchExit(bool replay)=>new(
                DeriveReturnArtwork(ExitBtn.TextureNormal,replay),DeriveReturnArtwork(ExitBtn.TextureHover,replay),
                DeriveReturnArtwork(ExitBtn.TexturePressed,replay),DeriveReturnArtwork(ExitBtn.TextureDisabled,replay),
                DeriveReturnArtwork(ExitBtn.TextureFocused,replay));
            _titleStates=MatchExit(false);_replayStates=MatchExit(true);
            _returnToTitle=(Wa2Button)ExitBtn.Duplicate((int)DuplicateFlags.Scripts);
            _returnToTitle.Name="ReturnToTitle";
            AddChild(_returnToTitle);
            _returnToTitle.Pressed+=()=>{
                if(AnimationPlayer.IsPlaying() || _engine.UiMgr.Transition.Busy ||
                    !_engine.UiMgr.UiQueue.TryPeek(out var top) || top!=this)return;
                request();
            };
        }
        _returnToTitle.Visible=_engine.State==Wa2EngineMain.GameState.GAME;
        bool replay=_engine.ReplayMode>0;
        var states=replay?_replayStates:_titleStates;
        if(_returnToTitle.TextureNormal!=states.Normal)states.Apply(_returnToTitle);
        _returnToTitle.Disabled=ExitBtn.Disabled;
        _returnToTitle.AccessibilityName=replay?"Return to Scene Replay":"Return to title";
        float exitSourceWidth=ExitBtn.TextureNormal.GetWidth(),titleSourceWidth=_returnToTitle.TextureNormal.GetWidth();
        float exitWidth=FooterExitWidth;
        if(compactFooter && _returnToTitle.Visible)
        {
            float leafRight=MobileFrame.Size.X/2+MobileFrame.LeafWidth/2+8;
            float room=safe.End.X-FooterEdgeInset-leafRight-FooterEdgeInset;
            exitWidth=Math.Clamp(room*exitSourceWidth/(exitSourceWidth+titleSourceWidth-ExitCaptionLeft),44,FooterExitWidth);
        }
        ExitBtn.Position=new Vector2(safe.End.X-FooterEdgeInset-exitWidth,ExitBtn.Position.Y);
        ExitBtn.Size=new Vector2(exitWidth,Wa2MobileMenuFrame.FooterControlHeight);
        float scale=exitWidth/exitSourceWidth;
        float width=scale*titleSourceWidth;
        // Let the transparent first column of EXIT count toward the gap.
        // TITLE's visible right edge then has the same clearance as EXIT's.
        float gap=FooterEdgeInset-ExitCaptionLeft*scale;
        _returnToTitle.Position=new Vector2(ExitBtn.Position.X-gap-width,ExitBtn.Position.Y);
        _returnToTitle.Size=new Vector2(width,ExitBtn.Size.Y);
        float leafCenter=PreferredFooterLeafCenter();
        if(reserveRestore)
        {
            var (restore,trim)=RestoreDefaultsLayout(safe,_engine.UiMgr.OptionsMenu.RestoreDefaultsArtwork);
            if(trim.HasValue)
                leafCenter=Math.Min(leafCenter,restore.Position.X-MobileFrame.LeafWidth/2-RestoreGap);
        }
        if(MobileFrame.LeafCenter!=leafCenter)
        {
            MobileFrame.LeafCenter=leafCenter;
            MobileFrame.QueueRedraw();
        }
        BgmPlayer.Position=new Vector2(BgmPlayer.Position.X,Math.Min(safe.End.Y-34,MobileFrame.Size.Y-48));
        SizeFooterMusic(_returnToTitle.Visible?_returnToTitle.Position.X-BgmPlayer.Position.X-6:safe.Size.X-112);
    }
    private const float RestorePreferredWidth=222,RestoreMinimumInlineWidth=154,RestoreGap=8;
    private sealed record FooterInk(Rect2I Bounds);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,FooterInk> FooterInkBounds=new();

    private static Rect2I GetFooterInk(Texture2D texture) => FooterInkBounds.GetValue(texture, source =>
    {
        using var image=source.GetImage();
        return new FooterInk(image.GetUsedRect());
    }).Bounds;

    private static Rect2 PlacedFooterInk(Wa2Button button)
    {
        var texture=button.TextureNormal;
        var nativeSize=texture.GetSize();
        float scale=Math.Min(button.Size.X/nativeSize.X,button.Size.Y/nativeSize.Y);
        var ink=GetFooterInk(texture);
        var origin=button.Position+(button.Size-nativeSize*scale)/2;
        return new Rect2(origin+(Vector2)ink.Position*scale,(Vector2)ink.Size*scale);
    }

    private float PreferredFooterLeafCenter() => _returnToTitle.Visible
        ? Math.Min(MobileFrame.Size.X/2,_returnToTitle.Position.X-MobileFrame.LeafWidth/2-RestoreGap)
        : MobileFrame.Size.X/2;

    private (Rect2 Bounds, int? GroupTrim) RestoreDefaultsLayout(Rect2 content,Texture2D original)
    {
        const float height=Wa2MobileMenuFrame.FooterControlHeight;
        if(MobileFrame.Size.Y>MobileFrame.Size.X)
        {
            // Restore sits entirely within the ribbon above the action row.
            float width=Math.Min(UsesCompactRestoreFooter?140:206,content.Size.X-24);
            return (new Rect2(ExitBtn.GetRect().End.X-width,ExitBtn.Position.Y-height,width,height),null);
        }
        float right=(_returnToTitle.Visible?_returnToTitle.Position.X:ExitBtn.Position.X)-RestoreGap;
        float leafCenter=PreferredFooterLeafCenter();
        float left=leafCenter+MobileFrame.LeafWidth/2+RestoreGap;
        if(_returnToTitle.Visible && original is AtlasTexture)
        {
            var title=PlacedFooterInk(_returnToTitle);
            float gap=PlacedFooterInk(ExitBtn).Position.X-title.End.X;
            float groupEnd=Math.Min(_returnToTitle.Position.X,title.Position.X-gap);
            int sourceWidth=original.GetWidth(), inkWidth=GetFooterInk(original).End.X;
            float retained=inkWidth/(float)sourceWidth;
            float minWidth=RestoreMinimumInlineWidth*retained;
            float previousWidth=Math.Clamp(right-left,RestoreMinimumInlineWidth,RestorePreferredWidth);
            float width=Math.Min(previousWidth*retained,groupEnd-left);
            // Give narrow landscape a compact button in the same group if
            // there is still room for the music label and the Leaf mark.
            float musicAndLeaf=content.Position.X+112+MobileFrame.LeafWidth+2*RestoreGap;
            if(width<minWidth && groupEnd-musicAndLeaf>=minWidth)width=minWidth;
            // Omit the invisible columns after Restore so the painted gap
            // matches Title/Exit without overlapping either touch target.
            if(width>=minWidth && retained>0)
                return (new Rect2(groupEnd-width,ExitBtn.Position.Y,width,height),sourceWidth-inkWidth);
        }
        float available=right-left;
        if(available>=RestoreMinimumInlineWidth)
        {
            float width=Math.Min(RestorePreferredWidth,available);
            return (new Rect2(right-width,ExitBtn.Position.Y,width,height),null);
        }
        if(MobileFrame.Size.Y<=360)
        {
            // At compact landscape height, use the space beside the music
            // on the same ribbon row so the scrolling page retains its height.
            float end=leafCenter-MobileFrame.LeafWidth/2-RestoreGap;
            float space=end-content.Position.X-112;
            if(space>=120)
            {
                float width=Math.Min(156,space);
                return (new Rect2(end-width,ExitBtn.Position.Y,width,height),null);
            }
        }
        // The compact row has a 44-point target, with its visible ink above
        // the Leaf mark and its full width clear of the footer actions.
        float stackedWidth=Math.Min(184,right-content.Position.X-RestoreGap);
        return (new Rect2(right-stackedWidth,ExitBtn.Position.Y-34,stackedWidth,height),null);
    }
    protected void FitRestoreFooter(Rect2 safe)
    {
        var (restore,_)=RestoreDefaultsLayout(safe,_engine.UiMgr.OptionsMenu.RestoreDefaultsArtwork);
        bool stacked=restore.Position.Y<ExitBtn.Position.Y;
        float depth=safe.End.Y-restore.Position.Y+4;
        if(MobileFrame.SafeFooterDepth!=depth)
        {
            MobileFrame.SafeFooterDepth=depth;
            MobileFrame.QueueRedraw();
        }
        float musicRight=stacked?MobileFrame.LeafCenter-MobileFrame.LeafWidth/2:restore.Position.X;
        float musicY=safe.End.Y-34;
        if(!stacked)musicY=Math.Min(musicY,MobileFrame.Size.Y-48);
        BgmPlayer.Position=new Vector2(BgmPlayer.Position.X,musicY);
        SizeFooterMusic(musicRight-BgmPlayer.Position.X-6);
    }

    protected void PlaceRestoreDefaults(Wa2Button button,Rect2 content,Texture2D original)
    {
        var (target,groupTrim)=RestoreDefaultsLayout(content,original);
        int rightTrim=groupTrim.GetValueOrDefault();
        button.Position=target.Position;
        button.Size=target.Size;
        Texture2D artwork=original;
        bool inline=target.Position.Y==ExitBtn.Position.Y;
        bool portrait=MobileFrame.Size.Y>MobileFrame.Size.X;
        if((inline || portrait) && original is AtlasTexture atlas)
        {
            var exitArt=ExitBtn.TextureNormal;
            var exitInk=GetFooterInk(exitArt).End;
            var restoreInk=GetFooterInk(original).End;
            float exitScale=ExitBtn.Size.X/exitArt.GetWidth();
            float restoreScale=target.Size.X/(original.GetWidth()-rightTrim);
            int trim=rightTrim,pad;
            if(inline)
            {
                float exitBottom=(exitInk.Y-exitArt.GetHeight()/2f)*exitScale;
                float restoreBottom=(restoreInk.Y-original.GetHeight()/2f)*restoreScale;
                pad=Mathf.RoundToInt(2*(exitBottom-restoreBottom)/restoreScale);
            }
            else
            {
                // Shift only transparent padding so the painted ends align.
                int trailing=original.GetWidth()-restoreInk.X;
                float exitTrailing=(exitArt.GetWidth()-exitInk.X)*exitScale;
                trim=Math.Clamp(Mathf.RoundToInt(trailing-exitTrailing/restoreScale),0,trailing);
                pad=Mathf.RoundToInt(12/restoreScale);
            }
            if(trim!=0 || pad!=0)
            {
                var region=new Rect2(atlas.Region.Position,atlas.Region.Size-new Vector2(trim,0));
                int preserveWidth=inline?0:trim;
                var margin=new Rect2(preserveWidth,Math.Max(0,pad),preserveWidth,Math.Abs(pad));
                artwork=button.TextureNormal is AtlasTexture current && current.Atlas==atlas.Atlas && current.Region==region && current.Margin==margin
                    ? current
                    : new AtlasTexture {Atlas=atlas.Atlas,Region=region,Margin=margin,FilterClip=atlas.FilterClip};
            }
        }
        button.ActionMode=BaseButton.ActionModeEnum.Release;
        if(button.TextureNormal!=artwork)button.TextureNormal=artwork;
        if(button.TextureHover!=artwork)button.TextureHover=artwork;
        button.TextureFocused=null;
        if(original is AtlasTexture source && artwork is AtlasTexture fitted && source.Atlas.GetHeight()>=72 &&
            (button.TexturePressed is not AtlasTexture press || press.Region.Position!=fitted.Region.Position+new Vector2(0,48) ||
             press.Region.Size!=fitted.Region.Size || press.Margin!=fitted.Margin)) {
            button.TexturePressed=new AtlasTexture {Atlas=source.Atlas,Region=new Rect2(fitted.Region.Position+new Vector2(0,48),fitted.Region.Size),
                Margin=fitted.Margin,FilterClip=fitted.FilterClip};
        }
    }
    public bool UsesSharedMobileLayout => MobileFrame != null;
    protected static Rect2 CenterPageControls(Rect2 content,float viewportCenter,float y,float preferredWidth)
    {
        float width=Math.Min(preferredWidth,content.Size.X);
        return new Rect2(Mathf.Clamp(viewportCenter-width/2,content.Position.X,content.End.X-width),y,width,44);
    }
    protected static float OptionsGuideHeight(Vector2 viewport) => viewport.X >= viewport.Y && viewport.Y <= 360 ? 42 : 56;
    public virtual void ConfigureMobileViewport(Vector2 viewport, Rect2 safeArea)=>ConfigureFrame(viewport,safeArea);
    protected void ConfigureFrame(Vector2 viewport,Rect2 safeArea)
    {
        // Leave the game image's 1280x720 transform unchanged. Only the menu
        // becomes a top-level canvas item, while retaining the existing UI stack.
        TopLevel=true; SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        CustomMinimumSize=Vector2.Zero;
        Position=Vector2.Zero; Size=viewport; PivotOffset=viewport/2;
        // The original page animation owns scale while it plays. Refreshing
        // safe areas must not snap it to full size for one frame.
        if(!AnimationPlayer.IsPlaying())Scale=Vector2.One;
        if (MobileFrame == null)
        {
            MobileFrame=new Wa2MobileMenuFrame { MouseFilter=MouseFilterEnum.Ignore, ZIndex=5,
                TextureFilter=TextureFilterEnum.Linear,Header=GetNode<TextureRect>("PageTop").Texture, Footer=GetNode<TextureRect>("PageBottom").Texture };
            AddChild(MobileFrame);
            GetNode<TextureRect>("PageTop").Hide(); GetNode<TextureRect>("PageBottom").Hide();
        }
        MobileFrame.Size=viewport; MobileFrame.SafeArea=safeArea;MobileFrame.LeafCenter=viewport.X/2;
        MobileFrame.QueueRedraw();
        var content=MobileFrame.ContentArea;
        ExitBtn.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        ExitBtn.Position=new Vector2(content.End.X-FooterExitWidth-FooterEdgeInset,safeArea.End.Y-44);
        ExitBtn.Size=new Vector2(FooterExitWidth,44); ExitBtn.IgnoreTextureSize=true;
        if(ExitBtn.TextureHover==null && ExitBtn.TextureNormal is AtlasTexture exit && exit.Atlas.GetHeight()>=72)
            ExitBtn.TextureHover=new AtlasTexture {Atlas=exit.Atlas,Region=new Rect2(exit.Region.Position+new Vector2(0,24),exit.Region.Size)};
        ExitBtn.StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered; ExitBtn.ZIndex=6;
        BgmPlayer.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        BgmPlayer.Position=new Vector2(content.Position.X+12,Math.Min(safeArea.End.Y-34,viewport.Y-48));
        // The source title is already a small 16-pixel caption. Scaling it by
        // the whole desktop width made phone ink only a few pixels tall.
        // Reserve the Exit target, then preserve the original title/meter at
        // a readable proportional size in the remaining footer space.
        SizeFooterMusic(content.Size.X-112);
        BgmPlayer.ZIndex=6;
        ApplyMobilePageMotion();
    }

    protected void SizeFooterMusic(float width)
    {
        if(MobileFrame!=null)width=Math.Min(width,MobileFrame.LeafCenter-MobileFrame.LeafWidth/2-BgmPlayer.Position.X-6);
        BgmPlayer.Scale=Vector2.One*Math.Min(.75f,Math.Max(1,width)/264);
    }
}
