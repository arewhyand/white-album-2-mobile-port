// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;

public partial class LoadSaveMenu
{
    private ScrollContainer _saveScroll,_tabScroll;
    private Wa2MobilePageStrip _pageStrip;
    private Wa2MobileBacklogTrack _saveTrack;
    private Wa2MobileTouchList _saveListInput,_saveTabInput,_quickSaveInput;
    private Vector2 _saveViewport;
    private Rect2 _saveSafe;
    private Wa2Button _previousPage,_nextPage;
    private TextureRect _pageCaption;
    private Wa2QuickSaveCard _quickCard;
    internal Wa2SettingFocus ControllerNumbered {get;private set;}
    internal Wa2SettingFocus ControllerQuick {get;private set;}
    internal bool HasControllerSaveGroups=>ControllerNumbered!=null;
    internal bool ControllerSaveBusy=>!CanInteractWithSlots();
    internal string ControllerSavePageKey=>$"saves:{_mode}:{_pageNum}";
    internal bool ControllerDeleteAvailable=>CanDeleteSave(GetViewport().GuiGetFocusOwner());
    private bool _savePadFooter;
    public Rect2 MobileScrollRect=>_saveScroll?.GetGlobalRect() ?? default;
    public int MobileScrollPosition=>_saveScroll?.ScrollVertical ?? 0;
    public Rect2 MobileTabRect=>_tabScroll?.GetGlobalRect() ?? default;
    public int MobileTabPosition=>_tabScroll?.ScrollHorizontal ?? 0;

    public override void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)
    {
        if(_saveScroll!=null && _saveViewport==viewport && _saveSafe==safe && _savePadFooter==UsesControllerFooter)
            return;
        CancelMobilePageInput(preserveRow:true);
        _saveViewport=viewport;_saveSafe=safe;
        base.ConfigureMobileViewport(viewport,safe);
        if(_saveScroll==null)
        {
            _saveScroll=new ScrollContainer {Name="MobileSaveSlots",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode=ScrollContainer.ScrollMode.ShowNever,FollowFocus=false};
            AddChild(_saveScroll);DataSlots.Reparent(_saveScroll,false);
            DataSlots.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
            DataSlots.AddThemeConstantOverride("h_separation",12);DataSlots.AddThemeConstantOverride("v_separation",10);
            _saveTrack=new Wa2MobileBacklogTrack {Bar=_saveScroll.GetVScrollBar(),Atlas=Wa2Resource.GetTgaImage("sys_00030.tga")};
            _saveTrack.Active=CanInteractWithSlots;
            AddChild(_saveTrack);_saveTrack.Bar.ValueChanged+=_=>_saveTrack.QueueRedraw();
            _saveTrack.Bar.Changed+=_saveTrack.QueueRedraw;
            _saveListInput=new Wa2MobileTouchList {Scroll=_saveScroll,
                Buttons=()=>DataSlots.GetChildren().Cast<Wa2Button>().ToArray(),
                Active=CanInteractWithSlots,
                CanLongPress=button=>((DataSlot)button).HasMobileSave,
                LongPress=button=>ConfirmDelete((DataSlot)button),ScrollGestureChanged=_saveTrack.SetScrollInteraction};
            AddChild(_saveListInput);
            _saveTrack.UserInteraction=_saveListInput.CancelLayoutRestore;
            _tabScroll=new ScrollContainer {Name="MobileSavePages",HorizontalScrollMode=ScrollContainer.ScrollMode.ShowNever,
                VerticalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=false};
            _pageStrip=new Wa2MobilePageStrip {Atlas=Wa2Resource.GetTgaImage("sys_01020.tga"),SavePages=true,MouseFilter=MouseFilterEnum.Ignore};
            AddChild(_pageStrip);
            AddChild(_tabScroll);Tabs.Reparent(_tabScroll,false);Tabs.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
            Tabs.AddThemeConstantOverride("separation",0);
            foreach(Wa2Button tab in Tabs.GetChildren())
            {tab.IgnoreTextureSize=true;tab.StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered;tab.CustomMinimumSize=new Vector2(44,44);tab.ActionMode=BaseButton.ActionModeEnum.Release;tab.AddChild(new Wa2PageNumberArt {Button=tab});}
            foreach(Wa2Button tab in Tabs.GetChildren())
                if(tab.TextureNormal is AtlasTexture normal)
                {
                    tab.TextureHover=new AtlasTexture {Atlas=normal.Atlas,Region=new Rect2(normal.Region.Position.X,32,64,32)};
                    tab.TexturePressed=new AtlasTexture {Atlas=normal.Atlas,Region=new Rect2(normal.Region.Position.X,0,64,32)};
                }
            _saveTabInput=new Wa2MobileTouchList {Scroll=_tabScroll,Horizontal=true,Buttons=()=>Tabs.GetChildren().Cast<Wa2Button>().ToArray(),
                Active=CanInteractWithSlots};
            AddChild(_saveTabInput);
            var arrows=Wa2Resource.GetTgaImage("sys_01022.tga");
            for(int n=0;n<2;n++)
            {
                int direction=n==0 ? -1 : 1;
                var button=new Wa2Button {IgnoreTextureSize=true,StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered,
                    TextureNormal=new AtlasTexture {Atlas=arrows,Region=new Rect2(0,n*64,48,64)},
                    TexturePressed=new AtlasTexture {Atlas=arrows,Region=new Rect2(96,n*64,48,64)},ClickStream=Wa2Resource.GetSeStream(9212)};
                button.TextureHover=button.TextureNormal;
                AddChild(button);
                button.Pressed+=()=>{
                    if(!CanInteractWithSlots())return;
                    StepControllerPage(direction);
                };
                if(n==0)_previousPage=button;else _nextPage=button;
            }
            _pageCaption=new TextureRect {ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};AddChild(_pageCaption);
            _quickCard=new Wa2QuickSaveCard { Name="QuickSaveCard",ActionMode=BaseButton.ActionModeEnum.Release };
            AddChild(_quickCard);_quickCard.Pressed+=OpenQuickSave;
            ControllerNumbered=Wa2SettingFocus.Add(this,new Wa2SettingFocus {Name="ControllerNumberedSaves",Key="numbered",
                AccessibilityName="Numbered saves",FocusFrame=_saveScroll,Choices=_slots},_saveScroll.GetIndex()+1);
            ControllerQuick=Wa2SettingFocus.Add(this,new Wa2SettingFocus {Name="ControllerQuickSave",Key="quick",
                AccessibilityName="Quick Save Data",Choices=new Wa2Button[]{_quickCard}},_quickCard.GetIndex()+1);
            Wa2ShoulderPrompt.Attach(_previousPage,ExitBtn,JoyButton.LeftShoulder);
            Wa2ShoulderPrompt.Attach(_nextPage,ExitBtn,JoyButton.RightShoulder);
            var quickButtons=new Wa2Button[]{_quickCard};
            _quickSaveInput=new Wa2MobileTouchList {TouchSurface=_quickCard,Buttons=()=>quickButtons,
                Active=CanInteractWithSlots,LongPress=_=>ConfirmDeleteQuickSave()};
            AddChild(_quickSaveInput);
            var backdrop=new TextureRect {Name="MobileTitleBackdrop",Texture=Wa2Resource.GetTgaImage("t0000.tga"),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered,MouseFilter=MouseFilterEnum.Ignore};
            AddChild(backdrop);MoveChild(backdrop,0);
        }
        GetNode<Control>("TextureRect4").Hide();GetNode<Control>("TextureRect").Hide();
        var titleBackdrop=GetNode<TextureRect>("MobileTitleBackdrop");titleBackdrop.Size=viewport;
        titleBackdrop.Hide(); // The actual title remains beneath the translucent menu.
        var content=MobileFrame.ContentArea;
        _savePadFooter=UsesControllerFooter;
        if(_savePadFooter)FitSettingsFooter(content,false);
        else MobileFrame.SafeFooterDepth=Wa2MobileMenuFrame.FooterControlHeight;
        var logo=GetNode<TextureRect>("Logo");logo.Scale=Vector2.One*0.55f;logo.Position=new Vector2(content.Position.X+8,MobileFrame.BodyTop-8);
        bool portrait=viewport.X<viewport.Y;
        float width=Math.Min(900,content.Size.X-64),x=content.Position.X+12+(content.Size.X-64-width)/2;
        // Use the available landscape width for all ten 44-point page targets.
        // The old fixed span hid page 10 even on a wide iPhone. Compact/portrait
        // layouts retain horizontal scrolling rather than shrinking targets.
        float tabSpan=portrait?width:Math.Min(488,content.Size.X-232);
        _tabScroll.Position=new Vector2(portrait ? x : content.End.X-12-tabSpan,MobileFrame.BodyTop+(portrait ? 72 : 4));
        _tabScroll.Size=new Vector2(tabSpan-48,44);
        _pageStrip.Position=_tabScroll.Position-new Vector2(12,0);
        _pageStrip.Size=new Vector2(_tabScroll.Size.X+60,48);_pageStrip.QueueRedraw();
        _tabScroll.Position+=new Vector2(48,0);
        float top=_tabScroll.Position.Y+50;
        _saveScroll.Position=new Vector2(x,top);
        // A compact landscape pair reduced chapter captions to five points.
        // Keep a chronological column until two readable original cards fit.
        int columns=portrait || width<732 ? 1 : 2;DataSlots.Columns=columns;
        float cardWidth=(width-(columns-1)*12)/columns;
        foreach(DataSlot slot in DataSlots.GetChildren())slot.ConfigureMobile(cardWidth);
        DataSlots.CustomMinimumSize=new Vector2(width,0);
        // Reparenting retains the desktop grid's actual width independently
        // of its minimum. Reset both, then the scroll clip: otherwise the
        // invisible hit area can extend through the right-hand scroll track.
        DataSlots.Size=new Vector2(width,0);
        _saveScroll.Size=new Vector2(width,_saveScroll.Size.Y);
        _engine.UiMgr.UIConfirm.ConfigureMobileViewport(viewport,safe);
        RefreshMobileSavePage();
        Callable.From(RevealSelectedSavePage).CallDeferred();
    }

#if DEBUG
    public bool InspectLandscapeSaveFooter() =>
        (!_quickCard.Disabled || _saveScroll.GetGlobalRect().End.Y + DataSlots.GetThemeConstant("v_separation") <=
            (_quickCard.Visible ? _quickCard.GetGlobalRect() : _previousPage.GetGlobalRect()).Position.Y + .01f) &&
        (!_quickCard.Visible || _quickCard.GetGlobalRect().End.Y<=_pageCaption.GetGlobalRect().Position.Y &&
            Mathf.IsEqualApprox(_quickCard.GetGlobalRect().GetCenter().X,_pageCaption.GetGlobalRect().GetCenter().X)) &&
        _previousPage.GetGlobalRect().End.X<=_pageCaption.GetGlobalRect().Position.X &&
        _pageCaption.GetGlobalRect().End.X<=_nextPage.GetGlobalRect().Position.X;
#endif

    private void LayoutMobileSaveFooter()
    {
        var content=MobileFrame.ContentArea;
        float navY=_saveViewport.Y-MobileFrame.FooterHeight-46;
        var nav=CenterPageControls(content,_saveViewport.X/2,navY,Math.Min(316,_saveScroll.Size.X));
        _previousPage.Position=nav.Position;
        _nextPage.Position=new Vector2(nav.End.X-44,navY);
        _previousPage.Size=_nextPage.Size=new Vector2(44,44);
        _pageCaption.Position=nav.Position+new Vector2(48,0);
        _pageCaption.Size=new Vector2(nav.Size.X-96,44);
        // An occupied quick save can also be managed from Save.
        var quick=CenterPageControls(content,_saveViewport.X/2,navY-44,Math.Min(228,_saveScroll.Size.X));
        _quickCard.Position=quick.Position;
        _quickCard.Size=quick.Size;
        float footerTop=_quickCard.Visible?quick.Position.Y:navY;
        float gap=_quickCard.Disabled?DataSlots.GetThemeConstant("v_separation"):6;
        float bottom=footerTop-gap;
        _saveScroll.Size=new Vector2(_saveScroll.Size.X,Math.Max(44,bottom-_saveScroll.Position.Y));
        _saveTrack.Position=new Vector2(_saveScroll.Position.X+_saveScroll.Size.X,_saveScroll.Position.Y);
        _saveTrack.Size=new Vector2(44,_saveScroll.Size.Y);
    }

    internal void StepControllerPage(int direction)
    {
        if(!CanInteractWithSlots())return;
        _pageNum=(_pageNum+direction+10)%10;
        UpdatePage();
    }

    private void CancelMobilePageInput(bool preserveRow=false)
    {
        if(_saveListInput==null)return;
        if(preserveRow)_saveListInput.PreserveVerticalPosition(DataSlots);
        else _saveListInput.CancelGesture();
        _saveTabInput.CancelGesture();
        _quickSaveInput.CancelGesture();
        _saveTrack.ReleaseGrip();
        foreach(var button in GetAllButtons(this))button.CancelHeldPhonePress();
    }

    private void RevealSelectedSavePage()
    {
        if(IsInstanceValid(_tabScroll) && _tabScroll.IsVisibleInTree())
            _tabScroll.EnsureControlVisible(Tabs.GetChild<Control>(_pageNum));
    }
    private void RefreshMobileSavePage()
    {
        if(_saveScroll==null)return;
        _quickCard.Refresh(_engine,_mode==DataMode.Save);
        _quickCard.Visible=_mode==DataMode.Load || !_quickCard.Disabled;
        LayoutMobileSaveFooter();
        // The numbered layout reads down each original column.
        for(int i=0;i<_slots.Length;i++)
        {
            int index=DataSlots.Columns==1 ? i : i/2+5*(i%2);
            if(_slots[index].GetIndex()!=i)DataSlots.MoveChild(_slots[index],i);
        }
        MobileFrame.Header=PageTop.Texture;MobileFrame.QueueRedraw();
        GetNode<TextureRect>("MobileTitleBackdrop").Hide();
        _pageCaption.Texture=new AtlasTexture {Atlas=Wa2Resource.GetTgaImage("sys_01022.tga"),Region=new Rect2(144,_mode==DataMode.Save?0:40,288,40)};
        NewDataTexture.Hide(); // New Data is placed inside its actual card below.
        var outline=Wa2Resource.GetTgaImage(_mode==DataMode.Save?"sys_01011.tga":"sys_02011.tga");
        foreach(DataSlot slot in DataSlots.GetChildren())
        {
            slot.SetMobileSlotOutline(outline);
            slot.SetMobileNewest(slot.SlotIndex==_newDataIdx);
        }
        _saveTrack.QueueRedraw();
    }
    private void ResetMobileSaveScroll()
    {
        if(_saveScroll==null)return;
        _saveListInput.CancelLayoutRestore();
        _saveScroll.ScrollVertical=0;
        RefreshMobileSavePage();
        _saveTrack.ShowIdleIndicator();
        RevealSelectedSavePage();
    }
    internal void ClearMobilePointerHover()
    {
        foreach(var slot in _slots)slot.ClearMobileSlotPointerHover();
    }
    private void OpenQuickSave()
    {
        if(!CanInteractWithSlots() || _quickCard.Disabled)return;
        if(_mode==DataMode.Save)
        {
            if(_engine.CanSavePassage)_engine.UiMgr.OpenConfirm("Overwrite quick save?","File Saved",true,()=>SaveData(null));
            return;
        }
        _engine.UiMgr.OpenConfirm("Load Quicksave?","",_engine.Prefs.GetConfig("yes_no")==1,
            ()=>LoadSelected(_engine.GameSav.LoadQuickSave));
    }

    private bool CanDeleteSave(Control target) => CanInteractWithSlots() &&
        (target==_quickCard && _quickCard is {Visible:true,Disabled:false} ||
         target is DataSlot {HasMobileSave:true,Disabled:false} slot && DataSlots.IsAncestorOf(slot));

    internal void DeleteControllerSelection(Wa2Button target)
    {
        if(!CanDeleteSave(target))return;
        if(target is DataSlot slot)ConfirmDelete(slot);
        else ConfirmDeleteQuickSave();
    }

}

public partial class DataSlot
{
    public int SlotIndex {get;private set;}
    private Wa2SaveDigits _mobileIndex;
    private Wa2SaveDigits _mobileDate;
    private Wa2SaveDigits _mobileStoryDay;
    private Wa2ChapterPercentage? _mobilePercentage;
    private Wa2SaveProgressInk _mobileProgressInk;
    public bool MobileStoryDateVisible=>_mobileStoryDay?.Visible==true && Month.Visible;
    public float MobileDateInkHeight=>_mobileDate==null?0:16*_mobileDate.Scale.Y;
    public Rect2 MobileDateRect=>_mobileDate==null?default:new Rect2(_mobileDate.Position,new Vector2(_mobileDate.Text.Length*12,16)*_mobileDate.Scale);
    public Rect2 MobileIndexRect=>_mobileIndex==null?default:new Rect2(_mobileIndex.Position,_mobileIndex.Size*_mobileIndex.Scale);
    internal Rect2 MobileIndexInkRect=>_mobileIndex==null?default:new Rect2(
        new Vector2(MobileIndexRect.End.X-_mobileIndex.Text.Length*12*_mobileIndex.Scale.X,MobileIndexRect.Position.Y),
        new Vector2(_mobileIndex.Text.Length*12,16)*_mobileIndex.Scale);
    public Rect2 MobileChapterRect=>new Rect2(Category.Position,Category.Size);
    public Rect2 MobileExcerptRect=>new Rect2(FirstSentenceLabel.Position,FirstSentenceLabel.TextBounds.Size);
    private TextureRect _mobileNew;
    private TextureRect _mobileSlotOutline;
    private bool _mobileSlotSelected,_mobileSlotHovered,_mobileSlotHeld,_mobileSlotControllerHover;
    private float _mobileCardWidth;
    private string _previewText="";
    internal bool HasMobileSave=>ExistData.Visible;
    internal void SetMobileSlotOutline(Texture2D texture)
    {
        if(_mobileSlotOutline!=null)_mobileSlotOutline.Texture=texture;
    }
    internal void SetMobileSlotSelected(bool selected)
    {
        _mobileSlotSelected=selected;
        RefreshMobileSlotState();
    }
    internal void ClearMobileSlotState()
    {
        _mobileSlotSelected=_mobileSlotHovered=_mobileSlotHeld=false;
        RefreshMobileSlotState();
    }
    internal void ClearMobileSlotPointerHover()
    {
        if(!_mobileSlotHovered)return;
        _mobileSlotHovered=false;
        RefreshMobileSlotState();
    }
    private void RefreshMobileSlotState()
    {
        if(_mobileSlotOutline!=null)_mobileSlotOutline.Visible=!Disabled &&
            (_mobileSlotSelected || _mobileSlotHeld || _mobileSlotHovered || _mobileSlotControllerHover);
    }

    public void ConfigureMobile(float width)
    {
        _mobileCardWidth=width;IgnoreTextureSize=true;ActionMode=BaseButton.ActionModeEnum.Release;
        CustomMinimumSize=new Vector2(width,Math.Max(64,width*96/632));Size=CustomMinimumSize;
        float s=width/632,top=(Size.Y-96*s)/2;
        foreach(var plate in new[]{NoData,ExistData})
        {plate.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;plate.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;plate.Position=new Vector2(0,top);plate.Size=new Vector2(width,96*s);plate.MouseFilter=MouseFilterEnum.Ignore;}
        if(_mobileIndex==null)
        {
            _mobileSlotOutline=new TextureRect {Name="SlotSelection",Visible=false,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};
            AddChild(_mobileSlotOutline);
            ControllerHoverFeedback=hovered=>{_mobileSlotControllerHover=hovered;RefreshMobileSlotState();};
            ButtonDown+=()=>{_mobileSlotHeld=true;RefreshMobileSlotState();};
            ButtonUp+=()=>{_mobileSlotHeld=false;RefreshMobileSlotState();};
            MouseExited+=ClearMobileSlotPointerHover;
            GuiInput+=input=>{
                if(input is not InputEventMouseMotion {Device:not -1})return;
                _mobileSlotHovered=true;RefreshMobileSlotState();
            };
            _mobileIndex=new Wa2SaveDigits {RightAligned=true,Size=new Vector2(48,16)};AddChild(_mobileIndex);
            _mobileDate=new Wa2SaveDigits();AddChild(_mobileDate);
            _mobileStoryDay=new Wa2SaveDigits();AddChild(_mobileStoryDay);
            _mobileNew=new TextureRect {Name="NewestSaveBadge",Texture=Wa2Resource.GetTgaImage("sys_01014.tga"),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};AddChild(_mobileNew);
        }
        _mobileSlotOutline.Position=new Vector2(0,top);
        _mobileSlotOutline.Size=new Vector2(width,96*s);
        foreach(var child in GetChildren())if(child is Control control)control.MouseFilter=MouseFilterEnum.Ignore;
        IdxLabel.Hide();DateLabel.Hide();DayLabel.Hide();Month.Hide();
        _mobileIndex.Text=IdxLabel.Text;
        float indexScale=width<560?Math.Max(s,.75f):s;
        // Slot 100 still uses the full-size archive digits. Extend only the
        // number gutter where they would otherwise extend left of the plate.
        float indexInset=(IdxLabel.Text.Length>2?12:5)*s;
        float indexRight=Math.Max(48*s,IdxLabel.Text.Length*12*indexScale+indexInset);
        float gutterExtra=indexRight-48*s;
        _mobileIndex.Size=new Vector2(indexRight/indexScale,16);
        _mobileIndex.Position=new Vector2(0,top+Math.Max(4,20*s));_mobileIndex.Scale=Vector2.One*indexScale;
        SaveTexture.CustomMinimumSize=Vector2.Zero;SaveTexture.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;
        SaveTexture.StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered;
        SaveTexture.TextureFilter=TextureFilterEnum.LinearWithMipmaps;
        SaveTexture.Position=new Vector2(54*s+gutterExtra,top+10*s);SaveTexture.Size=new Vector2(128*s,72*s);
        float textX=192*s+gutterExtra,textWidth=width-textX-12;
        _mobileDate.Position=new Vector2(textX,top+20*s);_mobileDate.Scale=Vector2.One*s;_mobileDate.Size=new Vector2(192,16);_mobileDate.Text=DateLabel.Text;_mobileDate.Visible=ExistData.Visible;
        // Roomier cards can keep the original date and chapter on the same
        // row. Leave a gutter between the complete timestamp and the chapter.
        float chapterScale=.9f*s,chapterX=400*s,chapterY=top+16*s;
        Category.Position=new Vector2(chapterX,chapterY);Category.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;
        Category.StretchMode=TextureRect.StretchModeEnum.KeepAspect;Category.Size=new Vector2(248,24)*chapterScale;
        Month.ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize;Month.StretchMode=TextureRect.StretchModeEnum.KeepAspect;
        Month.Position=new Vector2(chapterX+164*chapterScale,chapterY);Month.Size=new Vector2(40,24)*chapterScale;Month.Visible=_hasStoryDate;
        _mobileStoryDay.Position=new Vector2(chapterX+208*chapterScale,chapterY);_mobileStoryDay.Scale=Vector2.One*chapterScale;
        _mobileStoryDay.Text=DayLabel.Text;_mobileStoryDay.Visible=_hasStoryDate;
        FirstSentenceLabel.Position=new Vector2(textX,top+42*s);FirstSentenceLabel.FontSize=14;
        FirstSentenceLabel.MaxLines=1;FirstSentenceLabel.MaxChars=2000;
        var badgeSize=(_mobileNew.Texture?.GetSize()??Vector2.Zero)*Math.Min(1,s);
        _mobileNew.Position=new Vector2(textX,top+72*s);_mobileNew.Size=badgeSize;
        if(width<560)
        {
            // Keep the original plate and thumbnail proportional. On a phone,
            // move chapter metadata below the excerpt instead of shrinking
            // both the timestamp and chapter onto the same miniature row.
            float plateHeight=96*s,inkScale=Math.Max(s,.75f);
            _mobileDate.Scale=Vector2.One*inkScale;
            bool compact=plateHeight<56;
            _mobileDate.Position=new Vector2(textX,top+(compact?2:plateHeight*.08f));
            FirstSentenceLabel.FontSize=compact?11:14;
            const float categoryScale=.5f;
            float categoryY=top+plateHeight-24*categoryScale-(compact?2:5);
            float earliestExcerpt=_mobileDate.Position.Y+16*inkScale+1;
            int glyphPadding=FirstSentenceLabel.EnglishLayout?4:0;
            FirstSentenceLabel.FontSize=Math.Clamp((int)Math.Floor(categoryY-earliestExcerpt-glyphPadding),10,14);
            float excerptY=categoryY-FirstSentenceLabel.FontSize-glyphPadding;
            FirstSentenceLabel.Position=new Vector2(textX,Math.Max(earliestExcerpt,excerptY));
            Category.Position=new Vector2(textX,categoryY);Category.Size=new Vector2(248,24)*categoryScale;
            Month.Position=new Vector2(textX+164*categoryScale,categoryY);Month.Size=new Vector2(40,24)*categoryScale;
            _mobileStoryDay.Position=new Vector2(textX+208*categoryScale,categoryY);_mobileStoryDay.Scale=Vector2.One*categoryScale;
            // NEW DATA has its own space after the chapter label, never over
            // the preview image or the timestamp. The original atlas is used.
            float newWidth=Math.Min(badgeSize.X,Math.Max(0,textWidth-248*categoryScale-4));
            _mobileNew.Position=new Vector2(width-12-newWidth,categoryY);
            _mobileNew.Size=new Vector2(newWidth,Math.Min(badgeSize.Y,24*categoryScale));
        }
        if(ExistData.Visible)
        {
            SetMobilePreview();
            PositionMobileProgress(textX, top, width, s);
        }
    }
    private void PositionMobileProgress(float textX, float top, float width, float scale)
    {
        if (_mobilePercentage == null)
        {
            _mobileProgressInk?.Hide();
            return;
        }
        if (_mobileProgressInk == null)
        {
            _mobileProgressInk = new Wa2SaveProgressInk { Name = "ChapterProgress" };
            AddChild(_mobileProgressInk);
        }
        float right = width - 12;
        float rowHeight = MobileDateRect.Size.Y;
        int fontSize=Math.Clamp((int)Math.Round(rowHeight*1.02),11,15);
        Rect2 DateRow()
        {
            float start=MobileDateRect.End.X+7;
            return new Rect2(start,_mobileDate.Position.Y+4,right-start,rowHeight);
        }
        if (!_mobileProgressInk.Place(_mobilePercentage,DateRow(),fontSize,true))
        {
            // Keep the original day and time at the same size. On the
            // narrowest cards the full year remains in the accessible label.
            if (_mobileDate.Text.Length<=5 || _mobileDate.Text[4]!=' ') return;
            string fullDate=_mobileDate.Text;
            _mobileDate.Text=fullDate[5..];
            if (!_mobileProgressInk.Place(_mobilePercentage,DateRow(),fontSize,false))
            {
                _mobileDate.Text=fullDate;
                return;
            }
        }
        if (width < 560 || !Category.Visible) return;
        // Use the existing bottom metadata line on roomier cards when the
        // date row now contains progress. Keep NEW DATA in its own gutter.
        Vector2 offset = new(textX-Category.Position.X,top+66*scale-Category.Position.Y);
        Category.Position += offset;
        Month.Position += offset;
        _mobileStoryDay.Position += offset;
        _mobileNew.Position = new Vector2(right-_mobileNew.Size.X, top+71*scale);
    }
    private void SetMobilePreview()
    {
        if(_mobileCardWidth<=0)return;
        string text=Wa2PhoneUi.Clean(_previewText);
        // Measure the actual installed font. Long text never grows the card,
        // thumbnail or decoration and never spills into the neighbouring slot.
        float width=_mobileCardWidth-FirstSentenceLabel.Position.X-12;
        FirstSentenceLabel.SetText(text);
        while(text.Length>0 && FirstSentenceLabel.TextBounds.Size.X>width)
        {text=text[..^1];FirstSentenceLabel.SetText(text+"…");}
    }
    public void SetMobileNewest(bool newest)
    {
        if(_mobileNew==null)return;
        _mobileNew.Visible=newest && ExistData.Visible;
        AccessibilityDescription=_mobileNew.Visible?"Newest numbered save":"";
    }
}
