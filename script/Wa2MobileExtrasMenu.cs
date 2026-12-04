// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using GDict=Godot.Collections.Dictionary;
using GArray=Godot.Collections.Array;

// Phone-only pages use the same frame, font, button caps and scroll controls as
// the original menus. Models and commands still belong to Wa2PhoneUi.
public partial class Wa2MobileExtrasMenu : BasePage
{
    private ScrollContainer _scroll;
    private Control _content;
    private Wa2MobileBacklogTrack _track;
    private Wa2MobileTouchList _touchList;
    private Label _heading;
    private Wa2Button _back;
    private Label _documentBody;
    private TextureRect _backdrop;
    private Vector2 _viewport;
    private Rect2 _safe;
    private GDict _model;
    private readonly record struct DocumentAnchor(string Text,int Character,float Inset,bool AtEnd=false);
    private readonly record struct ScrollAnchor(string Action,int Offset,int Position,string ReturnAction=null,
        Vector2 ReturnSize=default,DocumentAnchor? Document=null);
    private readonly Stack<(GDict model,ScrollAnchor scroll)> _parents=new();
    private readonly List<(string Action,int Top)> _rowAnchors=new();
    private readonly List<Wa2Button> _buttons=new();
    private Texture2D _sectionAtlas,_sectionInk;
    private Wa2MenuSmallCaps _transferHeading;
    private Action<GDict> _activate;
    private Action _closed;
    private string _activatingRow;
    private Tween _pageTransition;
    private float _categoryOpacity=1;
    private bool _fadePageChrome,_exitOptions;
    private int _pendingOriginalPage=-1;
    private int _scrollRestoreRequest;
    private bool _restoringScroll;
    private ScrollAnchor _pendingScroll;
    private int _restoredScrollPosition=-1;
    public bool PageTransitionBusy=>GodotObject.IsInstanceValid(_pageTransition) && _pageTransition.IsRunning();
    public bool OpenedFromOptions;
    public string PageTitle=>_model?["title"].AsString()??"";
    public IReadOnlyList<Wa2Button> RowButtons=>_buttons;
    public Rect2 ReadingRect=>_scroll.GetGlobalRect();
    public int ScrollPosition=>_scroll.ScrollVertical;
    public bool CanGoBack=>_parents.Count>0;
    public float HeadingOpacity=>_heading.Modulate.A;
    public float PageChromeOpacity=>GodotObject.IsInstanceValid(_settingsChrome)?_settingsChrome.Modulate.A:_heading.Modulate.A;
    public GDict CurrentModel=>_model;
    public bool IsTabbed=>_model!=null && _model.TryGetValue("tabbed",out var tabbed)&&tabbed.AsBool();
    public void ActivateRow(string action)
    {
        if(!Wa2UiInspection.Enabled)throw new InvalidOperationException("Inspection only.");
        foreach(var button in _buttons)if(button.HasMeta("action") && button.GetMeta("action").AsString()==action){button.EmitSignal(BaseButton.SignalName.Pressed);return;}
        throw new InvalidOperationException("Missing production row: "+action);
    }
    public override void _Ready()
    {
        base._Ready();
        var atlas=new AtlasTexture{Atlas=Wa2Resource.GetTgaImage("sys_03100.tga"),Region=new Rect2(0,0,1024,56)};
        using(var source=atlas.GetImage())using(var clean=Wa2PhoneTheme.RemoveButtonMatte(source))
        {
            _sectionInk=clean==null?atlas:ImageTexture.CreateFromImage(clean);
            // The full title remains visible around the panels. Only the
            // existing panel matte gets denser behind reading and navigation.
            source.Convert(Image.Format.Rgba8);
            var pixels=source.GetData();
            for(int i=3;i<pixels.Length;i+=4)
            {
                int alpha=pixels[i];
                pixels[i]=(byte)(alpha+alpha*(255-alpha)*3/(255*4));
            }
            using var matte=Image.CreateFromData(source.GetWidth(),source.GetHeight(),source.HasMipmaps(),Image.Format.Rgba8,pixels);
            _sectionAtlas=ImageTexture.CreateFromImage(matte);
        }
        _backdrop=new TextureRect {Texture=Wa2Resource.GetTgaImage("t0000.tga"),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered,MouseFilter=MouseFilterEnum.Ignore};
        AddChild(_backdrop);MoveChild(_backdrop,0);
        _heading=Serif("",20);AddChild(_heading);
        _transferHeading=new Wa2MenuSmallCaps {Text=Wa2PhoneUi.TransferTitle,FontSize=20,Visible=false};
        AddChild(_transferHeading);
        _back=new Wa2Button {Name="BackToMobileSettings",IgnoreTextureSize=true,AccessibilityName="Back",ZIndex=6,
            ClickStream=Wa2Resource.GetSeStream(9213)};
        AddChild(_back);
        Wa2MobileSettingsButtonArt.AddCaption(_back,"Back",15,24);
        _back.Pressed+=Close;
        _scroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,VerticalScrollMode=ScrollContainer.ScrollMode.ShowNever,FollowFocus=false};
        AddChild(_scroll);_content=new Control {MouseFilter=MouseFilterEnum.Pass};_scroll.AddChild(_content);
        _track=new Wa2MobileBacklogTrack {Bar=_scroll.GetVScrollBar(),Atlas=Wa2Resource.GetTgaImage("sys_00030.tga")};AddChild(_track);
        _track.Bar.Changed+=_track.QueueRedraw;_track.Bar.ValueChanged+=_=>_track.QueueRedraw();
        bool Active()=>!_restoringScroll && !PageTransitionBusy && !AnimationPlayer.IsPlaying() &&
            _engine.UiMgr.UiQueue.Count>0 && _engine.UiMgr.UiQueue.Peek()==this;
        _track.Active=Active;
        _touchList=new Wa2MobileTouchList {Scroll=_scroll,Buttons=()=>GetAllButtons(this).ToArray(),Active=Active,DimWhileDragging=true};
        AddChild(_touchList);
        _track.UserInteraction=_touchList.CancelLayoutRestore;
        _track.GripChanged=_touchList.SetScrollbarGrip;
        Hide();
    }
    public void Bind(Action<GDict> activate,Action closed){_activate=activate;_closed=closed;}
    public void ShowModel(GDict model,bool root=false)
    {
        if(PageTransitionBusy)return;
        if(root)_parents.Clear();
        bool refresh=_model!=null && PageTitle==model["title"].AsString();
        bool tabChanged=refresh && IsTabbed && model.ContainsKey("activeTab") && _model["activeTab"].AsString()!=model["activeTab"].AsString();
        bool animateRefresh=refresh && model.TryGetValue("animateRefresh",out var animate) && animate.AsBool();
        var currentScroll=CaptureScroll();
        var scroll=refresh&&!tabChanged&&!animateRefresh?currentScroll:default;
        if(!root && !refresh && _model!=null)
            _parents.Push((_model,currentScroll with { ReturnAction=_activatingRow,ReturnSize=_scroll.Size }));
        if(root || tabChanged || !refresh)_detailText="";
        else if(refresh && IsTabbed && _activatingRow?.StartsWith("translation:",StringComparison.Ordinal)==true)
        {
            bool pending=model["rows"].AsGodotArray().Any(row=>row.AsGodotDictionary()["action"].AsString()=="apply_translation");
            _detailText=pending?"Apply to use the selected translation.":"Current translation kept.";
        }
        void Replace(){_model=model;Rebuild();RestoreScroll(scroll);}
        bool nextTabbed=model.TryGetValue("tabbed",out var nextTab)&&nextTab.AsBool();
        if(!root && (tabChanged || !refresh || animateRefresh))FadePageContent(Replace,IsTabbed!=nextTabbed);else Replace();
    }
    private ScrollAnchor CaptureScroll()
    {
        if(_restoringScroll)return _pendingScroll;
        int position=_scroll.ScrollVertical;
        // A taller viewport can clamp the restored location. Keep the same
        // requested row for later reflows until scrolling actually changes.
        if(position==_restoredScrollPosition)return _pendingScroll;
        if(position==0)return default;
        if(_documentBody!=null && position<_documentBody.Position.Y+_documentBody.Size.Y)
        {
            // End of a document remains the end in a shorter or wider view.
            var document=_rowAnchors.Count==0 && position>=DocumentScrollEnd()
                ? new DocumentAnchor(_documentBody.Text,0,0,AtEnd:true)
                : CaptureDocumentPosition(_documentBody,position);
            if(document.HasValue)return new ScrollAnchor(null,0,position,Document:document);
        }
        var row=_rowAnchors.LastOrDefault(candidate=>candidate.Top<=position);
        return new ScrollAnchor(row.Action,position-row.Top,position);
    }

    private static DocumentAnchor? CaptureDocumentPosition(Label body,int position)
    {
        string text=body.Text;
        var candidates=new List<int>();
        int character=0;
        foreach(var rune in text.EnumerateRunes())
        {
            if(Rune.IsLetterOrDigit(rune))candidates.Add(character);
            character++;
        }

        // The first complete rendered line gives rotation a content position.
        // Source character offsets remain stable when the line breaks change.
        float top=position-body.Position.Y;
        DocumentAnchor? anchor=null;
        int low=0,high=candidates.Count-1;
        while(low<=high)
        {
            int midpoint=low+(high-low)/2;
            int probe=midpoint;
            Rect2 bounds=default;
            while(probe<=high && probe-midpoint<8)
            {
                bounds=body.GetCharacterBounds(candidates[probe]);
                if(bounds.HasArea())break;
                probe++;
            }
            if(!bounds.HasArea()){high=midpoint-1;continue;}
            if(bounds.Position.Y>=top)
            {
                anchor=new DocumentAnchor(text,candidates[probe],top-bounds.Position.Y);
                high=midpoint-1;
            }
            else low=probe+1;
        }
        return anchor;
    }

    private int DocumentScrollEnd()=>Math.Max(0,(int)(_track.Bar.MaxValue-_track.Bar.Page));

    private async void RestoreScroll(ScrollAnchor anchor)
    {
        int index=anchor.Action==null?-1:_rowAnchors.FindIndex(row=>row.Action==anchor.Action);
        int offset=anchor.Position;
        if(anchor.Document is DocumentAnchor document && _documentBody?.Text==document.Text)
        {
            if(document.AtEnd)offset=DocumentScrollEnd();
            else
            {
                var bounds=_documentBody.GetCharacterBounds(document.Character);
                if(bounds.HasArea())offset=Mathf.RoundToInt(_documentBody.Position.Y+bounds.Position.Y+document.Inset);
            }
        }
        else if(index>=0)
        {
            int top=_rowAnchors[index].Top;
            int end=index+1<_rowAnchors.Count?_rowAnchors[index+1].Top:(int)_content.Size.Y;
            offset=top+Math.Min(anchor.Offset,Math.Max(0,end-top-1));
        }
        if(anchor.ReturnAction!=null && anchor.ReturnSize!=_scroll.Size && _buttons.Find(button=>button.GetParent()==_content &&
            button.GetMeta("action").AsString()==anchor.ReturnAction) is Wa2Button returnButton)
        {
            int rowTop=(int)returnButton.Position.Y;
            int rowBottom=(int)Math.Ceiling(returnButton.Position.Y+returnButton.Size.Y);
            int minOffset=Math.Clamp(rowBottom-(int)_scroll.Size.Y,0,rowTop);
            offset=Math.Clamp(offset,minOffset,rowTop);
        }
        int request=++_scrollRestoreRequest;
        _pendingScroll=anchor;
        _restoringScroll=offset!=0;
        _scroll.ScrollVertical=offset;
        _restoredScrollPosition=_scroll.ScrollVertical;
        if(!_restoringScroll)return;
        // The old extent can accept the write and still clamp it during
        // deferred layout. Keep scroll input locked until the new extent
        // settles, even if the fade completes before the next frame.
        var tree=GetTree();
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        if(request!=_scrollRestoreRequest)return;
        if(IsInstanceValid(_scroll) && IsVisibleInTree())
        {
            _scroll.ScrollVertical=offset;
            _restoredScrollPosition=_scroll.ScrollVertical;
        }
        _restoringScroll=false;
    }
    private void FadePageContent(Action replace,bool chrome=false)
    {
        CancelHeldControls();
        if(!_engine.UiMgr.MobileMotionEnabled){replace();return;}
        _fadePageChrome=chrome;
        DisabledAllButton();double speed=_engine.UiMgr.MobileMotionScale;
        _pageTransition=CreateTween();
        _pageTransition.TweenMethod(Callable.From<float>(SetContentOpacity),_scroll.Modulate.A,0f,PageContentFadeSeconds*speed);
        _pageTransition.TweenCallback(Callable.From(replace));
        _pageTransition.TweenMethod(Callable.From<float>(SetContentOpacity),0f,1f,PageContentFadeSeconds*speed);
        _pageTransition.TweenCallback(Callable.From(()=>{_fadePageChrome=false;EnabledAllButton();}));
    }
    private void SetContentOpacity(float alpha)
    {
        // The mobile scrollbar belongs to the page, not its stationary frame.
        _scroll.Modulate=_track.Modulate=new Color(1,1,1,alpha);
        _heading.Modulate=new Color(1,1,1,alpha);
        _transferHeading.Modulate=_heading.Modulate;
        if(GodotObject.IsInstanceValid(_settingsDetails))_settingsDetails.Modulate=_fadePageChrome?Colors.White:_scroll.Modulate;
        if(_fadePageChrome && GodotObject.IsInstanceValid(_settingsChrome))_settingsChrome.Modulate=new Color(1,1,1,alpha);
    }
    private void SetCategoryOpacity(float opacity)
    {
        _categoryOpacity=opacity;
        if(GodotObject.IsInstanceValid(_subNavigation))_subNavigation.Modulate=new Color(1,1,1,opacity);
    }
    public override void Open()
    {
        _pageTransition?.Kill();_fadePageChrome=false;SetContentOpacity(1);SetCategoryOpacity(1);
        if(!OpenedFromOptions){base.Open();return;}
        // The outgoing Options page already faded its contents. Keep the
        // incoming frame and navigation stationary during this tab change.
        Scale=Vector2.One;Modulate=Colors.White;Show();BgmPlayer.Show();
        if(!_engine.UiMgr.MobileMotionEnabled){EnabledAllButton();return;}
        DisabledAllButton();SetContentOpacity(0);SetCategoryOpacity(0);
        _pageTransition=CreateTween();
        _pageTransition.TweenMethod(Callable.From<float>(SetContentOpacity),0f,1f,PageContentFadeSeconds*_engine.UiMgr.MobileMotionScale);
        _pageTransition.Parallel().TweenMethod(Callable.From<float>(SetCategoryOpacity),0f,1f,PageContentFadeSeconds*_engine.UiMgr.MobileMotionScale);
        _pageTransition.TweenCallback(Callable.From(EnabledAllButton));
    }
    public void LeaveOptionsPage(Action finished,int originalPage=-1)
    {
        if(PageTransitionBusy)return;
        CancelHeldControls();
        if(!_engine.UiMgr.MobileMotionEnabled){finished();return;}
        _pendingOriginalPage=originalPage;
        if(originalPage>=0)_settingsChrome.GetNode<Wa2OptionTabArt>($"PrimaryTab{originalPage}/TabArtwork").SetPending(true);
        DisabledAllButton();_pageTransition=CreateTween();
        _pageTransition.TweenMethod(Callable.From<float>(SetContentOpacity),_scroll.Modulate.A,0f,PageContentFadeSeconds*_engine.UiMgr.MobileMotionScale);
        _pageTransition.Parallel().TweenMethod(Callable.From<float>(SetCategoryOpacity),_categoryOpacity,0f,PageContentFadeSeconds*_engine.UiMgr.MobileMotionScale);
        _pageTransition.TweenCallback(Callable.From(()=>{_pendingOriginalPage=-1;finished();}));
    }
    public override void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)
    {
        bool changed=viewport!=_viewport || safe!=_safe;_viewport=viewport;_safe=safe;
        if(!changed && UsesSharedMobileLayout)
        {
            var stableContent=MobileFrame.ContentArea;
            ConfigureMobileSettingsTitle(stableContent);
            if(IsTabbed)
            {
                FitRestoreFooter(stableContent);
                var restore=_settingsChrome.GetNode<Wa2Button>("MobileRestoreDefaults");
                PlaceRestoreDefaults(restore,stableContent,_engine.UiMgr.OptionsMenu.RestoreDefaultsArtwork);
            }
            return;
        }
        var scroll=CaptureScroll();
        base.ConfigureMobileViewport(viewport,safe);
        var content=MobileFrame.ContentArea;
        ConfigureMobileSettingsTitle(content);
        _backdrop.Size=viewport;_backdrop.Hide();
        var logo=GetNode<TextureRect>("Logo");logo.Scale=Vector2.One*.55f;logo.Position=new Vector2(content.Position.X+8,MobileFrame.BodyTop-8);
        bool portrait=viewport.Y>viewport.X;
        _heading.Position=new Vector2(content.Position.X+(portrait?16:216),MobileFrame.BodyTop+(portrait?70:18));
        _heading.Size=new Vector2(content.Size.X-(portrait?122:330),30);
        _transferHeading.Position=_heading.Position;
        _transferHeading.Size=_heading.Size;
        _back.Position=new Vector2(content.End.X-100,_heading.Position.Y-7);
        _back.Size=new Vector2(88,44);
        float width=content.Size.X-96,x=content.GetCenter().X-width/2;
        float top=MobileFrame.BodyTop+(portrait?112:72);
        // Release the preceding page's horizontal minimum before measuring
        // the new viewport. Rebuild derives every row from this actual width.
        _content.CustomMinimumSize=new Vector2(width,_content.CustomMinimumSize.Y);
        _content.Size=new Vector2(width,_content.Size.Y);
        _scroll.Position=new Vector2(x,top);_scroll.Size=new Vector2(width,Math.Max(44,viewport.Y-MobileFrame.FooterHeight-top-10));
        _track.Position=new Vector2(x+width,top);_track.Size=new Vector2(44,_scroll.Size.Y);
        if(_model!=null){Rebuild();RestoreScroll(scroll);}
    }

    private void ConfigureMobileSettingsTitle(Rect2 content) =>
        ConfigureTitleShortcut(content,()=>_activate(new GDict {["action"]="confirm_title"}),IsTabbed && UsesCompactRestoreFooter,reserveRestore:IsTabbed);
    private void Rebuild()
    {
        if(_model==null || _viewport.X<=0)return;
        CancelHeldControls();
        foreach(Node child in _content.GetChildren()){_content.RemoveChild(child);child.QueueFree();}_buttons.Clear();
        _rowAnchors.Clear();
        _documentBody=null;
        ConfigureSettingsChrome();
        _back.Visible=CanGoBack;
        _transferHeading.Visible=!IsTabbed && PageTitle==Wa2PhoneUi.TransferTitle;
        if(IsTabbed)RebuildSettings();
        else {_heading.Visible=!_transferHeading.Visible;_heading.Text=PageTitle;RebuildServicePage();}
        _touchList.ResetForReplacedContent();
        // The positions and extent are measured by this layout. Publish the
        // same extent immediately so a reflow never clamps to the old list.
        _scroll.GetMinimumSize();
        var bar=_scroll.GetVScrollBar();
        bar.MaxValue=_content.CustomMinimumSize.Y;
        bar.Page=_scroll.Size.Y-_scroll.GetThemeStylebox("panel").GetMinimumSize().Y;
        _scroll.QueueSort();
        // New controls must inherit the transition's input lock. Disabling
        // only the discarded controls leaves a clickable half-faded page.
        if(PageTransitionBusy || AnimationPlayer.IsPlaying())DisabledAllButton();
    }

    private void CancelHeldControls()
    {
        _track.ReleaseGrip();
        ExitBtn.CancelHeldPhonePress();
        _back.CancelHeldPhonePress();
        foreach(var button in _buttons)button.CancelHeldPhonePress();
    }

    public override void OnExitBtnDown()
    {
        if(!OpenedFromOptions){base.OnExitBtnDown();return;}
        if(!IsVisibleInTree() || AnimationPlayer.IsPlaying() || PageTransitionBusy || _engine.UiMgr.Transition.Busy ||
            !_engine.UiMgr.UiQueue.TryPeek(out var top) || top!=this)return;
        _exitOptions=true;
        CancelHeldControls();
        base.Close();
    }

    public override void Close()
    {
        if(!Visible || _engine.UiMgr.UiQueue.Count==0 || _engine.UiMgr.UiQueue.Peek()!=this)return;
        if(PageTransitionBusy)return;
        if(_parents.Count>0){
            var parent=_parents.Pop();
            bool parentTabbed=parent.model.TryGetValue("tabbed",out var tabbed)&&tabbed.AsBool();
            FadePageContent(()=>{_detailText="";_model=parent.model;Rebuild();RestoreScroll(parent.scroll);},IsTabbed!=parentTabbed);
            return;
        }
        if(OpenedFromOptions){
            LeaveOptionsPage(()=>{_closed?.Invoke();_engine.UiMgr.OptionsMenu.RevealPageContent();});return;
        }
        CancelHeldControls();
        base.Close();
    }
    public override void OnCloseAnimationFinished()
    {
        _closed?.Invoke();
        if(!_exitOptions)return;
        // The fourth page has already finished fading. Remove the covered
        // Options page in the same frame so its old controls cannot flash.
        _engine.UiMgr.OptionsMenu.FaseClose();
        _engine.Prefs.Save();
    }
}
