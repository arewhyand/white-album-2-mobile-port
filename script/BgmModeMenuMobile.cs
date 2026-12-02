// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;

public partial class BgmModeMenu
{
    private ScrollContainer _mobileScroll;
    private GridContainer _mobileTracks;
    private Wa2MobileBacklogTrack _mobileTrack;
    private Wa2MobileTouchList _trackInput;
    private Vector2 _viewport;
    private Rect2 _safe;
    public int MobileScrollPosition=>_mobileScroll?.ScrollVertical??0;
    public double MobileScrollOverflow=>_mobileScroll==null?0:Math.Max(0,_mobileScroll.GetVScrollBar().MaxValue-_mobileScroll.GetVScrollBar().Page);
    public Rect2 MobileListRect=>_mobileScroll?.GetGlobalRect()??new Rect2();
    private void ResetMobileScroll()
    {
        if(_mobileScroll==null)return;
        _trackInput.CancelLayoutRestore();
        _mobileScroll.ScrollVertical=0;
    }
    private void CancelHeldTrackControls()
    {
        if(_trackInput==null)return;
        _trackInput.CancelGesture();
        _mobileTrack.ReleaseGrip();
        foreach(var button in TrackButtons)button.CancelHeldPhonePress();
        PreBtn.CancelHeldPhonePress();
        NextBtn.CancelHeldPhonePress();
    }
    public override void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)
    {
        if(_mobileScroll!=null && _viewport==viewport && _safe==safe)return;
        CancelHeldTrackControls();
        ExitBtn.CancelHeldPhonePress();
        _viewport=viewport;_safe=safe;ConfigureFrame(viewport,safe);ConfigureTitleBackdrop(viewport);
        if(_mobileScroll==null)
        {
            _mobileScroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,VerticalScrollMode=ScrollContainer.ScrollMode.ShowNever,FollowFocus=false};AddChild(_mobileScroll);
            _mobileTracks=new GridContainer();_mobileScroll.AddChild(_mobileTracks);
            foreach(var button in TrackButtons)button.Reparent(_mobileTracks,false);
            BgmBtnContainer.Hide();
            bool Active()=>!AnimationPlayer.IsPlaying() && _engine.UiMgr.UiQueue.Count>0 && _engine.UiMgr.UiQueue.Peek()==this;
            _trackInput=new Wa2MobileTouchList {Scroll=_mobileScroll,Buttons=()=>TrackButtons,Active=Active};
            AddChild(_trackInput);
            _mobileTrack=new Wa2MobileBacklogTrack {Bar=_mobileScroll.GetVScrollBar(),Atlas=Wa2Resource.GetTgaImage("sys_00030.tga")};AddChild(_mobileTrack);
            _mobileTrack.Active=Active;
            _mobileTrack.UserInteraction=_trackInput.CancelLayoutRestore;
            _mobileTrack.Bar.Changed+=_mobileTrack.QueueRedraw;_mobileTrack.Bar.ValueChanged+=_=>_mobileTrack.QueueRedraw();
        }
        _trackInput.PreserveVerticalPosition(_mobileTracks);
        var content=MobileFrame.ContentArea;
        var logo=GetNode<TextureRect>("Logo");logo.Scale=Vector2.One*.5f;logo.Position=new Vector2(content.Position.X+8,MobileFrame.BodyTop-8);
        float available=Math.Min(1040,content.Size.X-64);
        int columns=Math.Clamp((int)(available/280),1,3);
        // Keep the authored 400px track strip at or below its source scale.
        // Compact landscape can use two readable columns instead of enlarging
        // one low-resolution row across the entire screen. Touch height stays 44.
        float width=Math.Min(available,columns*400+8*(columns-1)),left=content.GetCenter().X-(width+44)/2;
        float top=MobileFrame.BodyTop+56,bottom=viewport.Y-MobileFrame.FooterHeight-124;
        _mobileTracks.Columns=columns;
        _mobileTracks.AddThemeConstantOverride("h_separation",8);_mobileTracks.AddThemeConstantOverride("v_separation",2);
        float rowWidth=(width-8*(_mobileTracks.Columns-1))/_mobileTracks.Columns;
        _mobileTracks.CustomMinimumSize=new Vector2(width,0);
        foreach(var button in TrackButtons)
        {
            button.CustomMinimumSize=new Vector2(rowWidth,44);button.IgnoreTextureSize=true;button.StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered;
            var label=button.GetChild<TextureRect>(0);float scale=rowWidth/400;
            label.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;label.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;
            label.Position=new Vector2(36*scale,(44-24*scale)/2);label.Size=new Vector2(344,24)*scale;label.MouseFilter=MouseFilterEnum.Ignore;
        }
        // Shrink the content minimum before the viewport, including when a
        // wide multi-column list rotates back to a single phone column.
        _mobileTracks.Size=new Vector2(width,0);
        _mobileScroll.Position=new Vector2(left,top);_mobileScroll.Size=new Vector2(width,Math.Max(44,bottom-top));
        _mobileTrack.Position=new Vector2(left+width,top);_mobileTrack.Size=new Vector2(44,_mobileScroll.Size.Y);_mobileTrack.QueueRedraw();
        var playing=GetNode<TextureRect>("TextureRect");
        playing.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);playing.Position=new Vector2(left,bottom+4);
        // The original narrow title/underline is kept proportional; move its
        // bitmap track/credit children into two readable rows on a phone.
        playing.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;playing.Size=new Vector2(width+44,80);playing.SelfModulate=Colors.Transparent;
        var panel=playing.GetNodeOrNull<Wa2MobileMusicPanel>("MobilePanel");
        if(panel==null){panel=new Wa2MobileMusicPanel {Name="MobilePanel",Atlas=playing.Texture,MouseFilter=MouseFilterEnum.Ignore};playing.AddChild(panel);playing.MoveChild(panel,0);}
        panel.Size=playing.Size;panel.QueueRedraw();
        foreach(var label in new[]{BgmName,BgmAuthor}){label.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;label.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;label.MouseFilter=MouseFilterEnum.Ignore;}
        BgmName.Position=new Vector2(12,24);BgmName.Size=new Vector2(Math.Min(width,344),24);
        BgmAuthor.Position=new Vector2(12,49);BgmAuthor.Size=new Vector2(width,24);
        var navigation=GetNode<TextureRect>("TextureRect2");navigation.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        float navWidth=Math.Min(240,width-100);navigation.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;navigation.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;
        var nav=CenterPageControls(MobileFrame.ContentArea,viewport.X/2,viewport.Y-MobileFrame.FooterHeight-44,navWidth+96);
        navigation.Position=nav.Position+new Vector2(48,0);navigation.Size=new Vector2(nav.Size.X-96,44);
        foreach(var button in new[]{PreBtn,NextBtn}){button.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);button.IgnoreTextureSize=true;button.StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered;button.Size=new Vector2(44,44);}
        PreBtn.Position=new Vector2(-48,0);NextBtn.Position=new Vector2(navigation.Size.X+4,0);
    }

}

public partial class Wa2MobileMusicPanel : Control
{
    public Texture2D Atlas;
    public override void _Draw()
    {
        if(Atlas==null)return;
        float[] sx={0,190,1004,1024},sy={0,32,36,56};
        float[] dx={0,142.5f,Size.X-15,Size.X},dy={0,24,Size.Y-15,Size.Y};
        for(int y=0;y<3;y++)for(int x=0;x<3;x++)
            DrawTextureRectRegion(Atlas,new Rect2(dx[x],dy[y],dx[x+1]-dx[x],dy[y+1]-dy[y]),new Rect2(sx[x],sy[y],sx[x+1]-sx[x],sy[y+1]-sy[y]));
    }
}
