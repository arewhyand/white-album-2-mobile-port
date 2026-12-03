// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;

// The Special Contents edition supplies its own title art and section strips.
// Its story entries still launch through the same engine as the main title.
public partial class Wa2SpecialMenu : Control
{
    private Wa2EngineMain _game;
    private ScrollContainer _scroll;
    private VBoxContainer _entries;
    private Wa2MobileBacklogTrack _track;
    private Wa2MobileTouchList _touchList;
    private TextureRect _street, _logo, _credit, _heading;
    private Texture2D _glows, _sectionArt, _letters;
    private Texture2D _continueCaption, _optionsCaption;
    private AudioStream _selectSound;
    private Wa2Button _back;
    private Vector2 _viewport;
    private Rect2 _safe;
    private int _section;
    private Tween _sectionFade;
    private static readonly string[] Sections = { "Title Menu", "Mini After Story", "Digital Novel", "Voice Drama", "Extra Episode" };
    private static readonly string[] DramaNames = { "Before the Festival", "Day of the Festival", "One-Night Triumphant Return",
        "Reunion and Redemption During New Year", "New Year’s Eve 2016", "Bedtime Stories" };
    internal static string DramaTitle(int collection)=>DramaNames[collection-80];
    private static readonly string[][] Stories = {
        Array.Empty<string>(), new[]{"6001","6101"}, new[]{"5400","5000","5300","5200","5100","7000","7100","7200","7300"},
        Array.Empty<string>(), new[]{"4000"}
    };
    public bool AtTitle => _section==0;
    public bool UsesSharedMobileLayout { get; private set; }
    public Rect2 CatalogBounds => _scroll.GetGlobalRect();

    public override void _Ready()
    {
        _game = Wa2EngineMain.Engine;
        _glows = Wa2Resource.GetTgaImage("t0101.tga");
        _sectionArt = Wa2Resource.GetTgaImage("t0201.tga");
        _letters = Wa2Resource.GetTgaImage("t0100.tga");
        _selectSound = Wa2Resource.GetSeStream(9212);
        _street = Artwork(this,Wa2Resource.GetTgaImage("t0000.tga"),TextureRect.StretchModeEnum.KeepAspectCovered);
        _street.SelfModulate = new Color(.82f,.84f,.86f);
        _logo = Artwork(this,Wa2Resource.GetTgaImage("t0011.tga"));
        _logo.Name = "EditionLogo";
        _credit = Artwork(this,Wa2Resource.GetTgaImage("t0020.tga"));
        _heading = Artwork(this,Region(_sectionArt,0,288,40));
        _scroll = new ScrollContainer { Name="Catalog", HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode=ScrollContainer.ScrollMode.ShowNever, FollowFocus=false };
        AddChild(_scroll);
        _entries = new VBoxContainer { Name="Contents", SizeFlagsHorizontal=SizeFlags.ExpandFill };
        _entries.AddThemeConstantOverride("separation",1);
        _scroll.AddChild(_entries);
        _entries.MinimumSizeChanged+=()=>{if(_viewport.X>0)Layout(_viewport,_safe);};
        _track = new Wa2MobileBacklogTrack { Bar=_scroll.GetVScrollBar(), Atlas=Wa2Resource.GetTgaImage("sys_00030.tga"), Active=CanInteract };
        AddChild(_track);
        _track.Bar.Changed += RefreshTrack;
        _track.Bar.ValueChanged += _ => _track.QueueRedraw();
        _touchList = new Wa2MobileTouchList { Scroll=_scroll, Buttons=()=>_entries.GetChildren().OfType<Wa2Button>().ToArray(), Active=CanInteract };
        AddChild(_touchList);
        _track.UserInteraction=_touchList.CancelLayoutRestore;
        var backRow = new HBoxContainer { Name="Navigation", Alignment=BoxContainer.AlignmentMode.Center };
        AddChild(backRow);
        _back = AddRow(backRow,"Back","Back",23,()=>Navigate(0));
        _back.CustomMinimumSize = new Vector2(128,44);
        SelectSection(0);
        Layout(new Vector2(1280,720),new Rect2(0,0,1280,720));
        Hide();
    }

    public void ShowTitle()
    {
        _sectionFade?.Kill();
        _sectionFade=null;
        _scroll.Modulate=_heading.Modulate=Colors.White;
        SelectSection(0);
    }

    private void Navigate(int section)
    {
        if(!UsesSharedMobileLayout || !_game.UiMgr.MobileMotionEnabled){SelectSection(section);return;}
        _sectionFade=CreateTween();
        var duration=.12*_game.UiMgr.MobileMotionScale;
        _sectionFade.TweenProperty(_scroll,"modulate:a",0,duration);
        _sectionFade.Parallel().TweenProperty(_heading,"modulate:a",0,duration);
        _sectionFade.TweenCallback(Callable.From(()=>SelectSection(section)));
        _sectionFade.TweenProperty(_scroll,"modulate:a",1,duration);
        _sectionFade.Parallel().TweenProperty(_heading,"modulate:a",1,duration);
        _sectionFade.TweenCallback(Callable.From(()=>_sectionFade=null));
    }

    private void SelectSection(int section)
    {
        _touchList.ResetForReplacedContent();
        _track.ReleaseGrip();
        foreach (Node child in _entries.GetChildren()) { _entries.RemoveChild(child); child.QueueFree(); }
        _section=section;
        _scroll.ScrollVertical=0;
        _heading.Texture=Region(_sectionArt,section*40,288,40);
        _back.GetParent<Control>().Visible=section!=0;
        if(section==0)
        {
            for(int i=1;i<Sections.Length;i++)
            {
                int target=i;
                var button=AddRow(_entries,Sections[i],"Section"+i,i-1,()=>Navigate(target));
                SetAvailable(button,i==3 ? Wa2DramaPlayer.HasAvailableAudio() : Stories[i].Any(Wa2Resource.HasScriptPair));
            }
            AddRow(_entries,"Continue","Continue",21,()=>OpenPage(_game.UiMgr.LoadSaveMenu,_game.UiMgr.OpenLoadMenu));
            AddRow(_entries,"Options","Options",22,()=>OpenPage(_game.UiMgr.OptionsMenu,_game.UiMgr.OpenOptionsMenu));
        }
        else if(section==3)
        {
            for(int i=0;i<DramaNames.Length;i++)
            {
                int id=80+i;
                var button=AddRow(_entries,DramaNames[i],"DramaCollection"+id,14+i,()=>OpenRadioDramas(id));
                SetAvailable(button,Wa2DramaPlayer.HasAvailableAudio(id));
            }
        }
        else foreach(string script in Stories[section])
        {
            var entry=Wa2Content.SpecialEntries.First(e=>e.Script==script);
            int row=script switch { "6001"=>4,"6101"=>5,"5400"=>6,"5000"=>7,"5300"=>8,"5200"=>9,
                "5100"=>10,"7000"=>11,"7100"=>12,"7200"=>13,"4000"=>20,"7300"=>25,_=>-1 };
            if(section==2 && Wa2GameData.Current.UsesExternalNovels)
            {
                string file=script switch { "5000"=>"The Snow Melts and Until It Falls Again.pdf", "5100"=>"The Idol Who Forgot How to Sing.pdf", _=>null };
                string path=file==null?null:Wa2GameData.Current.Resolve("Digital Novel/"+file);
                bool available=path!=null && System.IO.File.Exists(path);
                string detail=file==null ? "Web edition" : available ? "PDF" : "PDF missing";
                var document=AddRow(_entries,entry.English,"Document"+script,-1,()=>OpenDocument(path,entry.English),detail);
                SetAvailable(document,available);
                continue;
            }
            var button=AddRow(_entries,entry.Label(Wa2GameData.Current.Language),"Story"+script,row,()=>Start(script));
            SetAvailable(button,Wa2Resource.HasScriptPair(script));
        }
        if(_viewport.X>0)Layout(_viewport,_safe);
    }

    private static void SetAvailable(Wa2Button button,bool available)
    {
        button.Disabled=!available;
        button.Modulate=available ? Colors.White : new Color(.72f,.77f,.78f);
    }

    private Wa2Button AddRow(Container parent,string title,string name,int row,Action action,string detail=null)
    {
        var button=AddContentButton(parent,_glows,_selectSound,title,name,()=>{if(CanInteract())action();});
        if(Wa2GameData.Current.Language=="ja" && _letters!=null && row>=0)
        {
            var text=Artwork(button,new AtlasTexture { Atlas=_letters, Region=new Rect2(0,row*40,400,40) });
            text.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            button.GetChild<Label>(0).Hide();
            button.ButtonDown+=()=>text.Texture=new AtlasTexture { Atlas=_letters,Region=new Rect2(400,row*40,400,40) };
            button.ButtonUp+=()=>text.Texture=new AtlasTexture { Atlas=_letters,Region=new Rect2(0,row*40,400,40) };
        }
        else if(Wa2GameData.Current.Language=="en" && (row is >=0 and <4 or 21 or 22))
        {
            var caption=Artwork(button,TitleCaption(row),TextureRect.StretchModeEnum.KeepCentered);
            caption.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            button.GetChild<Label>(0).Hide();
            button.ButtonDown+=()=>caption.Modulate=new Color(1,.93f,.48f);
            button.ButtonUp+=()=>caption.Modulate=Colors.White;
        }
        else FitTitleRow(button,detail);
        return button;
    }

    private static void FitTitleRow(Wa2Button button,string detail)
    {
        var title=button.GetChild<Label>(0);
        var captions=new VBoxContainer {Alignment=BoxContainer.AlignmentMode.Center,MouseFilter=MouseFilterEnum.Ignore};
        captions.AddThemeConstantOverride("separation",1);
        button.AddChild(captions);
        captions.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        captions.OffsetLeft=8;captions.OffsetRight=-8;
        title.Reparent(captions,false);
        if(detail!=null)
        {
            button.AccessibilityName=title.Text+", "+detail;
            var format=new Label {Name="DocumentFormat",Text=detail,HorizontalAlignment=HorizontalAlignment.Center,
                MouseFilter=MouseFilterEnum.Ignore,TextureFilter=TextureFilterEnum.Linear};
            format.AddThemeFontOverride("font",Wa2EditionTypeface.Current);
            format.AddThemeFontSizeOverride("font_size",15);
            format.AddThemeColorOverride("font_color",new Color(.80f,.94f,.95f));
            format.AddThemeColorOverride("font_shadow_color",new Color(.025f,.04f,.05f,.92f));
            format.AddThemeConstantOverride("shadow_offset_y",1);
            captions.AddChild(format);
        }
        void Fit()=>button.CustomMinimumSize=new Vector2(button.CustomMinimumSize.X,Math.Max(44,captions.GetCombinedMinimumSize().Y+8));
        captions.MinimumSizeChanged+=Fit;
        Fit();
    }

    private Texture2D TitleCaption(int row)
    {
        if(row==21)return _continueCaption??=ComposeTitleWord("Continue");
        if(row==22)return _optionsCaption??=ComposeTitleWord("Options");
        // Leave the decorative rule on the section heading only.
        return new AtlasTexture {Atlas=_sectionArt,Region=new Rect2(0,(row+1)*40+23,288,16)};
    }

    private Texture2D ComposeTitleWord(string word)
    {
        // These are the English glyphs in t0201's five headings. Preserve
        // the baked stroke, baseline and shaded ink of the neighboring items.
        // C and O use the same round letters raised to the original cap height.
        using var sheet=_sectionArt.GetImage();
        using var line=Image.CreateEmpty(96,16,false,Image.Format.Rgba8);
        int x=2;
        foreach(char letter in word)
        {
            var (row,left,width)=char.ToLowerInvariant(letter) switch {
                'c'=>(3,122,8),'o'=>(3,109,9),'n'=>(0,162,9),
                't'=>(0,120,6),'i'=>(1,113,5),'u'=>(0,171,9),
                'e'=>(0,130,8),'p'=>(4,146,9),'s'=>(4,158,8),
                _=>throw new ArgumentOutOfRangeException(nameof(word))};
            bool capital=char.IsUpper(letter);
            using var glyph=sheet.GetRegion(new Rect2I(left,row*40+(capital?27:23),width,capital?10:16));
            // The source letters touch their neighbors' dark outlines. Keep
            // the foreground coverage and reapply the outline to the whole
            // word so the edges of the cutouts never become visible.
            for(int gy=0;gy<glyph.GetHeight();gy++)
                for(int gx=0;gx<glyph.GetWidth();gx++){
                    var pixel=glyph.GetPixel(gx,gy);
                    if(pixel.A<=.801f)pixel.A=0;
                    glyph.SetPixel(gx,gy,pixel);
                }
            if(capital)glyph.Resize(width+2,14,Image.Interpolation.Cubic);
            line.BlitRect(glyph,new Rect2I(Vector2I.Zero,glyph.GetSize()),new Vector2I(x,0));
            x+=glyph.GetWidth()-1;
        }
        using var result=Image.CreateEmpty(x+2,16,false,Image.Format.Rgba8);
        var edge=sheet.GetPixel(125,30); // original deep teal outline ink
        for(int y=0;y<16;y++)
            for(int dx=0;dx<result.GetWidth();dx++){
                float coverage=0;
                for(int oy=-2;oy<=2;oy++)
                    for(int ox=-2;ox<=2;ox++){
                        if(dx+ox<0 || y+oy<0 || y+oy>=16)continue;
                        float weight=Math.Clamp(2.5f-MathF.Sqrt(ox*ox+oy*oy),0,1);
                        coverage=Math.Max(coverage,line.GetPixel(dx+ox,y+oy).A*weight);
                    }
                var stroke=new Color(edge.R,edge.G,edge.B,.8f*coverage);
                result.SetPixel(dx,y,stroke.Blend(line.GetPixel(dx,y)));
            }
        // Keep the same even-width cell as its neighbors. A tightly cropped
        // odd-width cell puts the entire small label on a half pixel.
        using var cell=Image.CreateEmpty(288,16,false,Image.Format.Rgba8);
        cell.BlitRect(result,new Rect2I(Vector2I.Zero,result.GetSize()),new Vector2I((288-result.GetWidth())/2,0));
        return ImageTexture.CreateFromImage(cell);
    }

    public void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)
    {
        if(UsesSharedMobileLayout && viewport==_viewport && safe==_safe)return;
        UsesSharedMobileLayout=true;
        TopLevel=true;
        Layout(viewport,safe);
    }

    private void RefreshTrack()
    {
        _track.Visible=_track.Bar.MaxValue>_track.Bar.Page+1;
        _track.QueueRedraw();
    }

    private void Layout(Vector2 viewport,Rect2 safe)
    {
        _touchList.PreserveVerticalPosition(_entries);
        _track.ReleaseGrip();
        _viewport=viewport;
        _safe=safe;
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        Position=Vector2.Zero; Size=viewport; _street.Size=viewport;
        bool portrait=viewport.Y>viewport.X;
        // Narrow screens stack the original logo and menu. Wide screens leave
        // the street and logo visible alongside the taller lists.
        float center=safe.Position.X+safe.Size.X*(portrait?.5f:.70f);
        float width=Math.Min(portrait?safe.Size.X-52:safe.Size.X*.50f,420);
        float logoWidth=Math.Min(portrait?safe.Size.X*.88f:safe.Size.X*.43f,520);
        _logo.Size=new Vector2(logoWidth,logoWidth*448/752);
        _logo.Position=new Vector2((portrait?safe.GetCenter().X:safe.Position.X+safe.Size.X*.23f)-logoWidth/2,
            portrait?safe.Position.Y:safe.GetCenter().Y-_logo.Size.Y*.58f);
        float start=portrait?safe.Position.Y+_logo.Size.Y*.84f:safe.Position.Y+8;
        float end=safe.End.Y-(_section==0?32:76);
        float desired=_entries.GetCombinedMinimumSize().Y;
        float height=Math.Min(desired,Math.Max(44,end-start-36));
        float top=start+Math.Max(0,end-start-height-36)*.36f;
        _heading.Position=new Vector2(center-width/2,top);
        _heading.Size=new Vector2(width,36);
        _scroll.Position=new Vector2(center-width/2,top+36);
        _scroll.Size=new Vector2(width,height);
        _track.Position=new Vector2(_scroll.Position.X+width,_scroll.Position.Y);
        _track.Size=new Vector2(Math.Min(44,safe.End.X-_track.Position.X),height);
        var nav=_back.GetParent<Control>();
        nav.Position=new Vector2(center-width/2,Math.Min(end,_scroll.Position.Y+height)+2);
        nav.Size=new Vector2(width,44);
        _credit.Size=new Vector2(194,18);
        _credit.Position=new Vector2(safe.End.X-202,safe.End.Y-22);
        RefreshTrack();
    }

    internal static Wa2Button AddContentButton(Container parent,Texture2D glows,AudioStream sound,string title,string name,Action action)
    {
        var button=new Wa2Button {Name=name,AccessibilityName=title,IgnoreTextureSize=true,
            StretchMode=TextureButton.StretchModeEnum.Scale,
            ActionMode=BaseButton.ActionModeEnum.Release,
            CustomMinimumSize=new Vector2(0,44),SizeFlagsHorizontal=SizeFlags.ExpandFill,
            TextureNormal=Region(glows,0,320,40),TexturePressed=Region(glows,40,320,40),ClickStream=sound};
        parent.AddChild(button);
        var label=new Label {Text=title,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
            AutowrapMode=TextServer.AutowrapMode.WordSmart,MouseFilter=MouseFilterEnum.Ignore};
        label.AddThemeFontOverride("font",Wa2EditionTypeface.Current);label.AddThemeFontSizeOverride("font_size",19);
        label.TextureFilter=TextureFilterEnum.Linear;
        label.AddThemeColorOverride("font_shadow_color",new Color(.025f,.04f,.05f,.92f));
        label.AddThemeConstantOverride("shadow_offset_x",1);label.AddThemeConstantOverride("shadow_offset_y",1);
        label.AddThemeConstantOverride("outline_size",3);label.AddThemeColorOverride("font_outline_color",new Color(.025f,.04f,.05f));
        button.AddChild(label);label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        label.OffsetLeft=8;label.OffsetRight=-8;
        var selectedInk=new Color(1,.93f,.48f);
        void RestoreInk()=>label.Modulate=button.ToggleMode && button.ButtonPressed?selectedInk:Colors.White;
        button.Toggled+=_=>RestoreInk();
        button.ButtonDown+=()=>label.Modulate=selectedInk;
        button.ButtonUp+=RestoreInk;
        button.Pressed+=action;
        return button;
    }

    internal static TextureRect Artwork(Control parent,Texture2D texture,TextureRect.StretchModeEnum stretch=TextureRect.StretchModeEnum.KeepAspectCentered)
    {
        var image=new TextureRect {Texture=texture,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=stretch,MouseFilter=MouseFilterEnum.Ignore};
        parent.AddChild(image);
        return image;
    }
    internal static AtlasTexture Region(Texture2D texture,int y,int width,int height)=>
        new(){Atlas=texture,Region=new Rect2(0,y,width,height)};
    private bool CanInteract()=>IsVisibleInTree() && _sectionFade==null && !_game.UiMgr.Transition.Busy &&
        _game.UiMgr.UiQueue.TryPeek(out var top) && top==this;
    private void OpenPage(BasePage page,Action open)
    {
        if(UsesSharedMobileLayout)page.ConfigureMobileViewport(_viewport,_safe);
        open();
    }
    private void OpenDocument(string path,string title)
    {
        if (path == null || !System.IO.File.Exists(path))
        {
            _game.UiMgr.OpenNotice("This document is missing from the imported edition.");
            return;
        }
        try
        {
            using var file = System.IO.File.OpenRead(path);
            Span<byte> signature = stackalloc byte[5];
            if (file.Length > 128L * 1024 * 1024 || file.Read(signature) != signature.Length ||
                !signature.SequenceEqual("%PDF-"u8))
            {
                _game.UiMgr.OpenNotice("This story PDF is unreadable or too large. Copy it again from your Special Contents edition.");
                return;
            }
            if (Wa2PhoneUi.IsNativeMobile) Wa2PhoneUi.PreviewLocalDocument(path, title);
            else if (OS.ShellOpen(new Uri(path).AbsoluteUri) != Error.Ok)
                _game.UiMgr.OpenNotice("This device could not open the PDF.");
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            _game.UiMgr.OpenNotice("This story PDF could not be read. Check the file in your imported edition.");
        }
    }

    private void OpenRadioDramas(int collection)
    {
        if(!Wa2DramaPlayer.HasAvailableAudio())return;
        var player=new Wa2DramaPlayer { Collection=collection };
        _game.UiMgr.AddChild(player);
        if(UsesSharedMobileLayout)player.ConfigureMobileViewport(_viewport,_safe);
        player.Open();
    }
    private async void Start(string script)
    {
        if(!Wa2Resource.HasScriptPair(script))return;
        try
        {
            await _game.UiMgr.Transition.Run(()=>{
                _game.StartScript(script);
                _game.UiMgr.OpenGame();
            });
        }
        catch(Exception ex){_game.UiMgr.OpenNotice("This story could not be opened.\n\n"+ex.Message);}
    }
}
