// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;

public partial class BackLogMenu
{
    private Control _mobileClip;
    private Wa2MobileBacklogTrack _scrollTouch;
    private Wa2MobileTouchList _scrollInput;
    private Rect2 _mobileReading;
    private float _mobileContentHeight;
    private Vector2 _mobileViewport;
    private Rect2 _mobileSafe;
    private int _mobileFont, _mobileSpacing;
    private float? _keyboardTop;
    private Wa2HistorySearchBar _search;
    private bool _filtering;
    private HistoryScrollAnchor _unfilteredScroll;
    private HistoryScrollAnchor? _layoutAnchor;
    private double _layoutScrollValue;
    private readonly record struct HistoryScrollAnchor(bool FollowEnd,int Row,double RowOffset,Wa2Label.ScrollAnchor? Text);
    public override void ConfigureMobileViewport(Vector2 viewport, Rect2 safeArea)
    {
        int font=_engine.UiMgr.MobileReaderFontSize, spacing=_engine.UiMgr.MobileHistoryLineSpacing;
        float? keyboardTop=_engine.UiMgr.MobileKeyboardTop;
        bool changed=_mobileViewport!=viewport || _mobileSafe!=safeArea ||
            _mobileFont!=font || _mobileSpacing!=spacing || _keyboardTop!=keyboardTop;
        if(!changed && _mobileClip!=null)return;
        _mobileViewport=viewport; _mobileSafe=safeArea;
        _mobileFont=font; _mobileSpacing=spacing;
        _keyboardTop=keyboardTop;
        base.ConfigureMobileViewport(viewport,safeArea);
        if (_mobileClip==null)
        {
            bool Active() => IsVisibleInTree() && !AnimationPlayer.IsPlaying() &&
                !_engine.UiMgr.Transition.Busy && _engine.UiMgr.UiQueue.TryPeek(out var top) && top == this;
            _mobileClip=new Control { ClipContents=true, MouseFilter=MouseFilterEnum.Ignore };
            AddChild(_mobileClip); BackLogItems.Reparent(_mobileClip,false);
            // The desktop list grows around its center. A filtered mobile
            // list grows from the top, including after a no-results state.
            BackLogItems.GrowHorizontal=GrowDirection.End;
            BackLogItems.GrowVertical=GrowDirection.End;
            _scrollTouch=new Wa2MobileBacklogTrack { MouseFilter=MouseFilterEnum.Stop, Bar=ScrollBar,
                Atlas=Wa2Resource.GetTgaImage("sys_00030.tga"), Active=Active };
            AddChild(_scrollTouch);
            if(Wa2UiInspection.HistorySearchProbe)
            {
                _search=new Wa2HistorySearchBar { Name="HistorySearch" };
                AddChild(_search);
                _search.Initialize(Active);
                _search.Reset(_engine.Backlogs,Math.Max(0,_engine.Backlogs.Count-200),Wa2HistorySearchBar.LiveEntryInProgress(_engine.AdvMain));
                _search.SetInteractive(false);
                _search.FilterChanged+=ApplyHistoryFilter;
            }
            _scrollInput=new Wa2MobileTouchList {TouchSurface=_mobileClip,Move=amount=>ScrollBar.Value+=amount,
                Buttons=()=>BackLogItems.GetChildren().OfType<BackLogItem>().Where(item=>item.Visible).Select(item=>item.VoiceBtn).ToArray(),
                Active=Active};
            AddChild(_scrollInput);
        }
        // Keep the original column proportion of the screen, then fit it
        // inside the safe area. Applying the ratio to the inset width again
        // wraps otherwise fitting translated lines on wide iPhones.
        var content=MobileFrame.ContentArea;
        float width=viewport.X>viewport.Y ? Math.Min(content.Size.X,Math.Min(740,viewport.X*879/1280)) : content.Size.X;
        float x=content.GetCenter().X-width/2;
        float top=MobileFrame.BodyTop, bottom=viewport.Y-MobileFrame.FooterHeight;
        _search?.Layout(new Rect2(x+12,top+4,width-24,Wa2HistorySearchBar.Height),keyboardTop.HasValue);
        float readingTop=top+(_search==null?0:Wa2HistorySearchBar.Height)+10;
        float readingBottom=Math.Min(bottom,keyboardTop.GetValueOrDefault(bottom))-10;
        _mobileReading=new Rect2(x,readingTop,width-44,Math.Max(0,readingBottom-readingTop));
        var backing=GetNode<TextureRect>("NinePatchRect");
        backing.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft); backing.Position=new Vector2(x,top);
        backing.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize; backing.Size=new Vector2(width,bottom-top);
        _mobileClip.Position=_mobileReading.Position; _mobileClip.Size=_mobileReading.Size;
        _scrollTouch.Position=new Vector2(_mobileReading.End.X,_mobileReading.Position.Y); _scrollTouch.Size=new Vector2(44,_mobileReading.Size.Y);
        _scrollTouch.Visible=!keyboardTop.HasValue || _mobileReading.Size.Y>=96;
        ScrollBar.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft); ScrollBar.Scale=Vector2.One*0.75f;
        ScrollBar.Position=_scrollTouch.Position+new Vector2(10,0); ScrollBar.Size=new Vector2(32,_mobileReading.Size.Y/0.75f);
        ScrollBar.MouseFilter=MouseFilterEnum.Ignore;
        ScrollBar.SelfModulate=Colors.Transparent; _scrollTouch.QueueRedraw();
        if (changed) PopulateMobileHistory();
    }

    private void ApplyHistoryFilter()
    {
        bool hasFilter=_search?.Matches!=null;
        if(hasFilter && !_filtering)_unfilteredScroll=CaptureHistoryScroll();
        bool restore=_filtering && !hasFilter;
        _filtering=hasFilter;
        EndReplay(this);
        PopulateMobileHistory(restore?_unfilteredScroll:new HistoryScrollAnchor(true,0,0,null));
    }
    private HistoryScrollAnchor CaptureHistoryScroll()
    {
        if(_layoutAnchor is HistoryScrollAnchor existing && _layoutScrollValue==ScrollBar.Value)
            return existing;
        bool followEnd=ScrollBar.MaxValue<=ScrollBar.Page || ScrollBar.Value>=ScrollBar.MaxValue-ScrollBar.Page-2;
        double offset=ScrollBar.Value;
        int row=0;
        foreach(var item in BackLogItems.GetChildren().OfType<BackLogItem>().Where(child=>child.Visible))
        {
            float height=item.CustomMinimumSize.Y;
            if(offset<height)
            {
                float textOffset=(float)offset-item.TextLabel.Position.Y;
                var glyph=textOffset>=0?item.TextLabel.CaptureScrollAnchor(textOffset):(Wa2Label.ScrollAnchor?)null;
                return new HistoryScrollAnchor(followEnd,row,offset,glyph);
            }
            offset-=height;row++;
        }
        return new HistoryScrollAnchor(followEnd,row,offset,null);
    }
    private void PopulateMobileHistory(HistoryScrollAnchor? saved=null)
    {
        if (_mobileClip==null) return;
        var anchor=saved??CaptureHistoryScroll();
        _scrollTouch.ReleaseGrip();
        foreach (BackLogItem item in BackLogItems.GetChildren()) item.VoiceBtn.CancelHeldPhonePress();
        _mobileSpacing=_engine.UiMgr.MobileHistoryLineSpacing;
        var matches=_search?.Matches;
        int first=Math.Max(0,_engine.Backlogs.Count-200),count=matches?.Count??_engine.Backlogs.Count-first;
        // A keyboard can leave only two lines of a result on screen. Start
        // the latest match at its speaker instead of showing its last words.
        if(_keyboardTop.HasValue && matches!=null && count>0 && anchor.FollowEnd)
            anchor=new HistoryScrollAnchor(false,count-1,0,null);
        var template=GD.Load<PackedScene>("res://scene/back_log_item.tscn");
        while (BackLogItems.GetChildCount()<count)
        {
            var item=template.Instantiate<BackLogItem>(); BackLogItems.AddChild(item);
            WireReplayControl(item);
        }
        BackLogItems.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        BackLogItems.CustomMinimumSize=Vector2.Zero;
        BackLogItems.Size=new Vector2(_mobileReading.Size.X,0);
        BackLogItems.AddThemeConstantOverride("separation",0);
        _mobileContentHeight=0;
        double restored=0;
        for(int n=0;n<BackLogItems.GetChildCount();n++)
        {
            var item=BackLogItems.GetChild<BackLogItem>(n);
            if(n>=count){item.Hide();continue;} item.Show();
            item.NmaeLabel.FontSize=item.TextLabel.FontSize=_mobileFont;
            item.TextLabel.ParagraphSpacing=_mobileSpacing;
            item.NmaeLabel.Position=new Vector2(44,8);
            item.TextLabel.PixelWidth=Math.Max(1,(int)(_mobileReading.Size.X-56));
            item.TextLabel.MaxChars=Math.Max(1,item.TextLabel.PixelWidth/_mobileFont); item.TextLabel.MaxLines=1000;
            item.NmaeLabel.PixelWidth=item.TextLabel.PixelWidth;
            item.NmaeLabel.MaxChars=item.TextLabel.MaxChars;item.NmaeLabel.MaxLines=1000;
            item.NmaeLabel.ParagraphSpacing=item.TextLabel.ParagraphSpacing;
            item.VoiceBtn.Position=new Vector2(0,0); item.VoiceBtn.Size=new Vector2(44,44);
            item.VoiceBtn.IgnoreTextureSize=true; item.VoiceBtn.StretchMode=TextureButton.StretchModeEnum.KeepCentered;
            item.VoiceBtn.ActionMode=BaseButton.ActionModeEnum.Release;
            var entry=_engine.Backlogs[matches==null?first+n:matches[n]];
            item.SetInfo(entry,matches==null?null:Wa2HistorySearchBar.ReachedText(entry));
            // Translated speaker names can wrap on a phone. Place the entry
            // below their actual ink instead of colliding with a fixed row.
            float textTop=string.IsNullOrWhiteSpace(entry.Name)?12:Math.Max(35,13+item.NmaeLabel.TextBounds.End.Y);
            item.TextLabel.Position=new Vector2(44,textTop);
            float height=Math.Max(64,textTop+item.TextLabel.TextBounds.End.Y+24);
            item.CustomMinimumSize=new Vector2(_mobileReading.Size.X,height); _mobileContentHeight+=height;
            if(n<anchor.Row)restored+=height;
            else if(n==anchor.Row)
            {
                double offset=anchor.Text is Wa2Label.ScrollAnchor text
                    ? textTop+item.TextLabel.ResolveScrollAnchor(text):anchor.RowOffset;
                restored+=Math.Clamp(offset,0,height-1);
            }
        }
        ScrollBar.Step=1; ScrollBar.MaxValue=Math.Max(_mobileReading.Size.Y,_mobileContentHeight);
        ScrollBar.Page=_mobileReading.Size.Y;
        ScrollBar.Value=anchor.FollowEnd ? ScrollBar.MaxValue-ScrollBar.Page : Math.Min(restored,ScrollBar.MaxValue-ScrollBar.Page);
        // A wrapped line can start several words before the saved glyph.
        // Keep the original anchor until the reader actually scrolls.
        _layoutAnchor=anchor;
        _layoutScrollValue=ScrollBar.Value;
        // The recycled rows now have current voice availability. A deferred
        // release from the old binding must not overwrite those states.
        _scrollInput.ResetForReplacedContent();
        ScrollMobileHistory();
    }
    private void ScrollMobileHistory() { BackLogItems.Position=new Vector2(0,-(float)ScrollBar.Value); _scrollTouch.QueueRedraw(); }
}

// Original scrollbar atlas, drawn proportionally. The invisible VScrollBar
// remains the range/value model; this 44-point control supplies touch input.
public partial class Wa2MobileBacklogTrack : Control
{
    public VScrollBar Bar;
    public Texture2D Atlas;
    public int PressedPart=-1;
    public float ArtworkOffsetX;
    public Func<bool> Active;
    public Action UserInteraction;
    public Action<bool> GripChanged;
    private bool _dragging;
    private bool _touchOwnsGrip;
    private float _grabOffset;
    private ulong _lastTouch;
    public override void _Ready()
    {
        Resized+=ReleaseGrip;
        if(Bar!=null)Bar.Changed+=ReleaseGrip;
    }
    private double Extent=>Math.Max(0,Bar.MaxValue-Bar.Page-Bar.MinValue);
    private float VerticalFit=>Math.Clamp(Size.Y/126f,0,1);
    private (float start,float travel,float thumb) TrackGeometry()
    {
        float cap = 39 * VerticalFit;
        float track = Math.Max(0, Size.Y - cap * 2);
        float thumb = Math.Clamp(track * (float)(Bar.Page / Math.Max(1, Bar.MaxValue - Bar.MinValue)),
            Math.Min(24 * VerticalFit, track), track);
        return (cap, track - thumb, thumb);
    }
    internal void ReleaseGrip()
    {
        if (PressedPart < 0) return;
        _dragging = false;
        _touchOwnsGrip = false;
        PressedPart = -1;
        GripChanged?.Invoke(false);
        QueueRedraw();
    }
    private void PressAt(float y)
    {
        if(Bar==null || Extent<=0)return;
        UserInteraction?.Invoke();
        var geometry=TrackGeometry();float thumbY=geometry.start+geometry.travel*(float)((Bar.Value-Bar.MinValue)/Extent);
        if(y>=thumbY && y<=thumbY+geometry.thumb){
            // Preserve the finger's offset inside the rendered thumb. Mapping
            // the finger directly to the full range causes a jump on touch-down.
            _dragging=true;_grabOffset=y-thumbY;PressedPart=1;
        }else{
            float arrowTarget = 44 * VerticalFit;
            _dragging=false;PressedPart=y<arrowTarget?0:y>Size.Y-arrowTarget?2:1;
            Bar.Value+=y<thumbY?-Bar.Page*.8:Bar.Page*.8;
        }
        GripChanged?.Invoke(true);
        QueueRedraw();
    }
    private void DragTo(float y)
    {
        if(!_dragging || Bar==null || Extent<=0)return;
        var geometry=TrackGeometry();
        if(geometry.travel>0)Bar.Value=Bar.MinValue+Math.Clamp((y-_grabOffset-geometry.start)/geometry.travel,0,1)*Extent;
        QueueRedraw();
    }
    public override void _Notification(int what)
    {
        if(what==NotificationApplicationFocusOut || what==NotificationApplicationPaused ||
            what==NotificationVisibilityChanged && !IsVisibleInTree())ReleaseGrip();
    }
    public override void _Input(InputEvent input)
    {
        if (PressedPart < 0) return;
        if (!IsVisibleInTree() || Active?.Invoke() == false)
        {
            ReleaseGrip();
            return;
        }

        // Capture only the pointer that pressed the track. Its release can
        // land outside this control after a drag, rotation, or popup.
        if (_touchOwnsGrip)
        {
            if (input is InputEventScreenTouch { Index: 0, Pressed: false })
                ReleaseGrip();
            else if (input is InputEventScreenDrag { Index: 0 } drag)
                DragTo((GetGlobalTransformWithCanvas().AffineInverse() * drag.Position).Y);
            else
                return;
            _lastTouch = Time.GetTicksMsec();
        }
        else if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            ReleaseGrip();
        else if (input is InputEventMouseMotion motion)
        {
            if (!motion.ButtonMask.HasFlag(MouseButtonMask.Left)) ReleaseGrip();
            else DragTo((GetGlobalTransformWithCanvas().AffineInverse() * motion.Position).Y);
        }
        else
            return;
        GetViewport().SetInputAsHandled();
    }
    public override void _GuiInput(InputEvent input)
    {
        if(Active!=null && !Active()){ReleaseGrip();return;}
        if(input is InputEventScreenTouch touch){
            _lastTouch=Time.GetTicksMsec();if(touch.Index!=0)return;
            if(touch.Pressed && !new Rect2(Vector2.Zero,Size).HasPoint(touch.Position))return;
            if(touch.Pressed){
                ReleaseGrip();PressAt(touch.Position.Y);_touchOwnsGrip=PressedPart>=0;
            }
            AcceptEvent();
        }
        else if(Time.GetTicksMsec()>_lastTouch+500){
            if(input is InputEventMouseButton {ButtonIndex:MouseButton.Left,Pressed:true} mouse){
                ReleaseGrip();PressAt(mouse.Position.Y);AcceptEvent();
            }
        }
    }
    public override void _Draw()
    {
        if(Atlas==null || Bar==null || Size.Y<=0)return;
        float fit=VerticalFit, arrowHeight=36*fit, edge=3*fit;
        float width=24*fit,centerX=Size.X/2+ArtworkOffsetX,x=centerX-width/2,h=Size.Y,top=arrowHeight,bottom=h-arrowHeight;
        double extent=Math.Max(0,Bar.MaxValue-Bar.Page-Bar.MinValue);
        if(extent<=0)return;
        float ratio=(float)((Bar.Value-Bar.MinValue)/extent);
        void Draw(Rect2 source,Rect2 target,float alpha=1)=>DrawTextureRectRegion(Atlas,target,source,new Color(1,1,1,alpha));
        Draw(new Rect2(PressedPart==0 ? 64 : 0,0,32,48),new Rect2(x,0,width,arrowHeight),ratio>0 ? 1 : 0.55f);
        Draw(new Rect2(PressedPart==2 ? 64 : 0,592,32,48),new Rect2(x,bottom,width,arrowHeight),ratio<1 ? 1 : 0.55f);
        Draw(new Rect2(0,48,32,4),new Rect2(x,top,width,edge));
        Draw(new Rect2(0,52,32,536),new Rect2(x,top+edge,width,bottom-top-2*edge));
        Draw(new Rect2(0,588,32,4),new Rect2(x,bottom-edge,width,edge));
        var geometry=TrackGeometry();float thumb=geometry.thumb,y=geometry.start+geometry.travel*ratio;
        float thumbWidth=12*fit,thumbX=centerX-thumbWidth/2;
        float thumbCap=9*fit;
        Draw(new Rect2(64,48,16,12),new Rect2(thumbX,y,thumbWidth,thumbCap));
        Draw(new Rect2(64,60,16,64),new Rect2(thumbX,y+thumbCap,thumbWidth,thumb-2*thumbCap));
        Draw(new Rect2(64,124,16,12),new Rect2(thumbX,y+thumb-thumbCap,thumbWidth,thumbCap));
    }
}
