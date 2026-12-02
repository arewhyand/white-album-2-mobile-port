// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;

// Keeps each original 272x160 gallery plate and its 256x144 image proportional.
// Only the grid, scrolling and touch targets adapt to the device.
public partial class Wa2MobileGallery : Control
{
    private ScrollContainer _scroll,_tabs;
    private Wa2MobileBacklogTrack _track;
    private GridContainer _grid;
    private BasePage _page;
    private HBoxContainer _tabButtons;
    private Wa2GalleryPageStrip _pageStrip;
    private Wa2MobileTouchList _gridInput;
    private int _selectedPage;
    public int ScrollPosition => _scroll.ScrollVertical;
    internal (Control item,float fraction)? CaptureScrollAnchor()=>_gridInput.CaptureVerticalPosition(_grid);
    internal void RestoreScrollAnchor((Control item,float fraction)? anchor,Control reveal=null)
        =>_gridInput.RestoreVerticalPosition(anchor,reveal);
    public Rect2 ScrollRect => _scroll.GetGlobalRect();
    internal Rect2 ListLayout => _scroll.GetRect();
    public Rect2 PageTabsRect => _tabs.GetGlobalRect();
    public void Initialize(BasePage page,GridContainer grid,HBoxContainer tabs)
    {
        _page=page;_grid=grid;_tabButtons=tabs;MouseFilter=MouseFilterEnum.Ignore;
        _pageStrip=new Wa2GalleryPageStrip {Atlas=Wa2Resource.GetTgaImage("sys_05200.tga"),MouseFilter=MouseFilterEnum.Ignore};AddChild(_pageStrip);
        _scroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,VerticalScrollMode=ScrollContainer.ScrollMode.ShowNever,FollowFocus=false};AddChild(_scroll);
        _track=new Wa2MobileBacklogTrack {Bar=_scroll.GetVScrollBar(),Atlas=Wa2Resource.GetTgaImage("sys_00030.tga")};AddChild(_track);
        _track.Bar.Changed+=_track.QueueRedraw;_track.Bar.ValueChanged+=_=>_track.QueueRedraw();
        grid.Reparent(_scroll,false);grid.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        _tabs=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.ShowNever,VerticalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=false};AddChild(_tabs);
        tabs.Reparent(_tabs,false);tabs.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        bool Active()=>_page.IsVisibleInTree() && !_page.AnimationPlayer.IsPlaying() &&
            !_page._engine.UiMgr.Transition.Busy && _page._engine.UiMgr.UiQueue.Count>0 &&
            _page._engine.UiMgr.UiQueue.Peek()==_page && !(_page is CGModeMenu cg && cg.CGViewer.Visible);
        _track.Active=Active;
        _gridInput=new Wa2MobileTouchList {Scroll=_scroll,Buttons=()=>_grid.GetChildren().Cast<Wa2Button>().ToArray(),Active=Active};
        AddChild(_gridInput);
        _track.UserInteraction=_gridInput.CancelLayoutRestore;
        AddChild(new Wa2MobileTouchList {Scroll=_tabs,Horizontal=true,Buttons=()=>_tabButtons.GetChildren().Cast<Wa2Button>().ToArray(),Active=Active});
        foreach(Wa2Button tab in tabs.GetChildren())
        {
            tab.IgnoreTextureSize=true;tab.StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered;
            tab.CustomMinimumSize=new Vector2(44,44);
            tab.AccessibilityName=$"Page {tab.GetIndex()+1}";
            tab.ActionMode=BaseButton.ActionModeEnum.Release;
            tab.AddChild(new Wa2PageNumberArt {Button=tab,Baseline=37});
        }
    }
    public void Configure(Vector2 viewport,Rect2 safe,float top,float bottom)
    {
        _gridInput.PreserveVerticalPosition(_grid);
        CancelHeldControls();
        Size=viewport;
        float width=Math.Min(960,safe.Size.X-64),x=safe.GetCenter().X-(width+44)/2;
        _pageStrip.Position=new Vector2(x,top);_pageStrip.Size=new Vector2(width+44,44);
        _pageStrip.BackingWidth=Math.Min(width+44,72+_tabButtons.GetChildCount()*44);
        _pageStrip.QueueRedraw();
        _tabs.Position=new Vector2(x+72,top);_tabs.Size=new Vector2(width+44-72,44);
        _grid.Columns=viewport.Y>viewport.X ? (width>=550 ? 3 : 2) : (width>=750 ? 4 : 3);
        _grid.AddThemeConstantOverride("h_separation",8);_grid.AddThemeConstantOverride("v_separation",8);
        float w=(width-8*(_grid.Columns-1))/_grid.Columns,s=w/272;
        foreach(Wa2Button slot in _grid.GetChildren())
        {
            // The list scrolls in whole pixels. Round the row's hit area up
            // so its last pixel remains reachable at the scroll limit.
            slot.CustomMinimumSize=new Vector2(w,Mathf.Ceil(160*s));slot.Size=slot.CustomMinimumSize;
            slot.IgnoreTextureSize=true;slot.StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered;
            slot.FocusMode=FocusModeEnum.None;
            slot.ActionMode=BaseButton.ActionModeEnum.Release;
            var picture=slot.GetChild<TextureRect>(0);picture.CustomMinimumSize=Vector2.Zero;
            picture.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;picture.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;
            picture.Position=new Vector2(8,4)*s;picture.Size=new Vector2(256,144)*s;picture.MouseFilter=MouseFilterEnum.Ignore;
        }
        _grid.CustomMinimumSize=new Vector2(width,0);_grid.Size=new Vector2(width,0);
        // Update child minimums before shrinking the containing viewport.
        // Otherwise a rotation can retain the previous landscape minimum
        // width and leave the portrait hit area outside the visible track.
        _scroll.Position=new Vector2(x,top+48);_scroll.Size=new Vector2(width,Math.Max(44,bottom-top-48));
        _track.Position=new Vector2(x+width,top+48);_track.Size=new Vector2(44,_scroll.Size.Y);_track.QueueRedraw();
        Callable.From(RevealSelectedTab).CallDeferred();
    }

    internal void CancelHeldControls()
    {
        _track.ReleaseGrip();
        foreach(Wa2Button slot in _grid.GetChildren())slot.CancelHeldPhonePress();
        foreach(Wa2Button tab in _tabButtons.GetChildren())tab.CancelHeldPhonePress();
    }

    public void SelectPage(int page)
    {
        _selectedPage=page;
        _tabButtons.GetChild<Wa2Button>(page).ButtonPressed=true;
        // The catalog has applied the replacement page's unlock flags. A
        // deferred restore from a drag on the previous page must not undo them.
        _gridInput.ResetForReplacedContent();
        _scroll.ScrollVertical=0;
        Callable.From(RevealSelectedTab).CallDeferred();
    }

    private void RevealSelectedTab()
    {
        _tabs.EnsureControlVisible(_tabButtons.GetChild<Control>(_selectedPage));
    }
}

// Carry the original DATA PAGE caption and thin rule with the relocated tabs.
public partial class Wa2GalleryPageStrip : Control
{
    public Texture2D Atlas;
    public float BackingWidth;
    public override void _Draw()
    {
        DrawRect(new Rect2(0,14,BackingWidth,24),new Color(.025f,.06f,.09f,.63f));
        DrawTextureRectRegion(Atlas,new Rect2(16,25,50,12),new Rect2(56,0,88,21));
        DrawTextureRectRegion(Atlas,new Rect2(0,37,Size.X,2),new Rect2(160,17,1,2));
    }
}

public partial class BasePage
{
    protected Wa2MobileGallery GalleryLayout;
    private Vector2 _galleryViewport;
    private Rect2 _gallerySafe;
    protected void ConfigureGallery(Vector2 viewport,Rect2 safe,GridContainer grid,HBoxContainer tabs)
    {
        if(GalleryLayout!=null && _galleryViewport==viewport && _gallerySafe==safe)return;
        _galleryViewport=viewport;_gallerySafe=safe;
        ConfigureFrame(viewport,safe);
        if(GalleryLayout==null){GalleryLayout=new Wa2MobileGallery();AddChild(GalleryLayout);GalleryLayout.Initialize(this,grid,tabs);}
        ConfigureTitleBackdrop(viewport);
        foreach(string name in new[]{"TextureRect","TextureRect2","TextureRect3"})GetNodeOrNull<CanvasItem>(name)?.Hide();
        var content=MobileFrame.ContentArea;
        var logo=GetNode<TextureRect>("Logo");logo.Scale=Vector2.One*0.5f;logo.Position=new Vector2(content.Position.X+8,MobileFrame.BodyTop-8);
        float top=MobileFrame.BodyTop+64;
        GalleryLayout.Configure(viewport,content,top,viewport.Y-MobileFrame.FooterHeight-8);
    }
    protected void ConfigureTitleBackdrop(Vector2 viewport)
    {
        if(GetNodeOrNull<TextureRect>("MobileTitleBackdrop")==null)
        {
            var backdrop=new TextureRect {Name="MobileTitleBackdrop",Texture=Wa2Resource.GetTgaImage("t0000.tga"),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered,MouseFilter=MouseFilterEnum.Ignore};
            AddChild(backdrop);MoveChild(backdrop,0);
        }
        GetNode<TextureRect>("MobileTitleBackdrop").Size=viewport;
        GetNode<TextureRect>("MobileTitleBackdrop").Hide();
    }
}

public partial class CGModeMenu
{
    internal Wa2Button ArtworkBack {get;private set;}

    public override void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)
    {
        ConfigureGallery(viewport,safe,CGSlots,Tabs);
        CGViewer.ConfigureMobile(viewport);
        CGViewer.InputAllowed=()=>!AnimationPlayer.IsPlaying() && !_engine.UiMgr.Transition.Busy &&
            _engine.UiMgr.UiQueue.Count>0 && _engine.UiMgr.UiQueue.Peek()==this;
        CGViewer.ZIndex=20;
        ConfigureArtworkBack(safe);
    }

    private void ConfigureArtworkBack(Rect2 safe)
    {
        if(ArtworkBack==null)
        {
            var atlas=Wa2Resource.GetTgaImage("sys_07020.tga");
            if(atlas==null)
            {
                ExitBtn.ZIndex=21;
                CGViewer.BypassTouch=point=>ExitBtn.GetGlobalRect().HasPoint(point);
                return;
            }
            // The original framed Back control remains readable over CG art.
            // Keep the footer's Exit and its action on the gallery itself.
            var normal=new AtlasTexture {Atlas=atlas,Region=new Rect2(0,0,160,40)};
            ArtworkBack=new Wa2Button {TopLevel=true,ZIndex=21,IgnoreTextureSize=true,
                StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered,AccessibilityName="Back to CG gallery",
                TextureNormal=normal,TextureHover=normal,TexturePressed=new AtlasTexture {Atlas=atlas,Region=new Rect2(0,40,160,40)},
                ClickStream=ExitBtn.ClickStream,ActionMode=BaseButton.ActionModeEnum.Release};
            AddChild(ArtworkBack);
            ArtworkBack.Pressed+=()=>{if(CGViewer.Visible && CGViewer.InputAllowed())CGViewer.Close();};
            CGViewer.VisibilityChanged+=SyncArtworkBack;
            CGViewer.BypassTouch=point=>ArtworkBack.GetGlobalRect().HasPoint(point);
        }
        var target=new Rect2(safe.Position.X+12,safe.End.Y-44,120,44);
        if(ArtworkBack.GetGlobalRect()!=target)ArtworkBack.CancelHeldPhonePress();
        ArtworkBack.Position=target.Position;
        ArtworkBack.Size=target.Size;
        SyncArtworkBack();
    }

    private void SyncArtworkBack()
    {
        ArtworkBack.Visible=CGViewer.Visible;
        ExitBtn.Visible=!CGViewer.Visible;
    }
}
public partial class SceneReplayMenu
{
    public override void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)=>ConfigureGallery(viewport,safe,SceneSlots,Tabs);
}
