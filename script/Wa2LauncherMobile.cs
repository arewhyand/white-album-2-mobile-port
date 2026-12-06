// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public partial class Wa2Launcher
{
    private Control _phoneSetup;
    private ScrollContainer _phoneScroll;
    private VBoxContainer _phoneActions;
    private BoxContainer _phoneBody;
    private VBoxContainer _phoneColumn,_phoneInfo;
    private Label _folderCaption,_readiness,_instructions,_fileDiagnostics,_phoneName,_phoneBuild;
    private TextureRect _streetPreview,_logoPreview;
    private Button _phonePlay,_phoneCheck,_chooseMain,_chooseSpecial,_androidImport;
    private bool _androidImportBusy;
    private Action<string> _setupCommand;
    private Vector2 _phoneSize;
    private Rect2 _phoneSafe;
    private int _setupLayoutRevision;
    private string _phoneLaunchError="",_phoneStorageWarning="",_previewFolder;
    public bool SharedPhoneSetupVisible=>_phoneSetup?.IsVisibleInTree()==true;

    public void ConfigurePhoneSetup(Vector2 viewport,Rect2 safe,bool shared,Action<string> command,string buildLabel="")
    {
        if(!shared)
        {
            if(Visible)_setupLayoutRevision++;
            Hide();
            return;
        }
        _setupCommand=command;
        if(_phoneSetup==null)BuildPhoneSetup();
        if(_phoneBuild.Text!=buildLabel)_phoneBuild.Text=buildLabel;
        _phoneBuild.Visible=buildLabel.Length>0;
        Show();
        if(_phoneSize==viewport && _phoneSafe==safe)return;
        _setupLayoutRevision++;
        _phoneSize=viewport;_phoneSafe=safe;
        Size=viewport;
        _phoneSetup.Size=viewport;
        bool portrait=viewport.Y>viewport.X;
        float width=Math.Min(portrait?500:740,safe.Size.X-32);
        _phoneScroll.Position=new Vector2(safe.GetCenter().X-width/2,safe.Position.Y+12);
        _phoneScroll.Size=new Vector2(width,safe.Size.Y-24);
        _phoneBody.Vertical=portrait || width<560;
        _logoPreview.CustomMinimumSize=new Vector2(0,portrait?108:74);
        var diagnosticsParent=portrait?_phoneColumn:_phoneInfo;
        if(_fileDiagnostics.GetParent()!=diagnosticsParent)
            _fileDiagnostics.Reparent(diagnosticsParent,false);
    }

    private void BuildPhoneSetup()
    {
        // The original desktop form still owns the selected folder and language.
        // Phones use the same values through controls that don't require a path keyboard.
        foreach(var child in GetChildren().OfType<CanvasItem>())child.Hide();
        _phoneSetup=new Control {Name="PhoneSetup"};AddChild(_phoneSetup);
        var baseColor=new ColorRect {Color=new Color(.04f,.08f,.11f),MouseFilter=MouseFilterEnum.Ignore};
        _phoneSetup.AddChild(baseColor);baseColor.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _streetPreview=Wa2SpecialMenu.Artwork(_phoneSetup,null,TextureRect.StretchModeEnum.KeepAspectCovered);
        _streetPreview.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade=new ColorRect {Color=new Color(.02f,.045f,.065f,.77f),MouseFilter=MouseFilterEnum.Ignore};
        _phoneSetup.AddChild(shade);shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _phoneScroll=new ScrollContainer {Name="SetupScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        _phoneSetup.AddChild(_phoneScroll);
        var track=_phoneScroll.GetVScrollBar();
        var fade=new Wa2MobileBacklogTrack {Name="SetupScrollFade",Bar=track,Indicator=track,MouseFilter=MouseFilterEnum.Ignore};
        _phoneSetup.AddChild(fade);
        track.GuiInput+=input=>{if(input is InputEventMouseButton {Pressed:true} || input is InputEventScreenDrag)fade.FlashScrollIndicator();};
        track.AddThemeStyleboxOverride("scroll",new StyleBoxFlat
        {
            BgColor=new Color(.045f,.13f,.17f,.9f),ContentMarginLeft=6,ContentMarginRight=6
        });
        foreach(string state in new[]{"grabber","grabber_highlight","grabber_pressed"})
            track.AddThemeStyleboxOverride(state,new StyleBoxFlat
            {
                BgColor=state=="grabber"?new Color(.34f,.64f,.69f):new Color(.53f,.85f,.89f)
            });
        _phoneColumn=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};_phoneScroll.AddChild(_phoneColumn);
        _phoneColumn.AddThemeConstantOverride("separation",12);
        _logoPreview=Wa2SpecialMenu.Artwork(_phoneColumn,null);
        _logoPreview.CustomMinimumSize=new Vector2(0,100);
        _phoneName=SetupLabel(_phoneColumn,"WHITE ALBUM 2",29,true);
        _phoneName.HorizontalAlignment=HorizontalAlignment.Center;
        _phoneBuild=SetupLabel(_phoneColumn,"",14,false);
        _phoneBuild.Name="SetupBuild";
        _phoneBuild.HorizontalAlignment=HorizontalAlignment.Center;
        var divider=new HSeparator {MouseFilter=MouseFilterEnum.Ignore};
        divider.AddThemeStyleboxOverride("separator",new StyleBoxLine {Color=new Color(.30f,.52f,.57f,.72f),Thickness=1});
        _phoneColumn.AddChild(divider);
        var editions=new HBoxContainer();editions.AddThemeConstantOverride("separation",8);_phoneColumn.AddChild(editions);
        _chooseMain=SetupButton(editions,"Main game","MainEdition",()=>SelectPhoneEdition("Wa2Res"));
        _chooseSpecial=SetupButton(editions,"Special Contents","SpecialEdition",()=>SelectPhoneEdition("Wa2SC"));
        _chooseMain.ToggleMode=_chooseSpecial.ToggleMode=true;
        _phoneBody=new BoxContainer {Vertical=true};
        _phoneBody.AddThemeConstantOverride("separation",16);_phoneColumn.AddChild(_phoneBody);
        _phoneInfo=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};_phoneBody.AddChild(_phoneInfo);
        _phoneInfo.AddThemeConstantOverride("separation",8);
        _readiness=SetupLabel(_phoneInfo,"",19,true);
        _readiness.Name="SetupReadiness";
        _folderCaption=SetupLabel(_phoneInfo,"",15,false);
        _folderCaption.Name="SetupFolder";
        _instructions=SetupLabel(_phoneInfo,"",15,false);
        _instructions.Name="SetupInstructions";
        _phoneActions=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        _phoneActions.AddThemeConstantOverride("separation",8);
        _phoneBody.AddChild(_phoneActions);
        _phonePlay=SetupButton(_phoneActions,"Play","SetupPlay",Play,true);
        var services=new GridContainer {Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};
        services.AddThemeConstantOverride("h_separation",8);services.AddThemeConstantOverride("v_separation",8);
        _phoneActions.AddChild(services);
        _phoneCheck=SetupButton(services,"Check files","SetupCheck",()=>RecheckPhoneSetup(recheckArt:true));
        SetupButton(services,"Game language","SetupLanguage",()=>_setupCommand?.Invoke("languages"));
        SetupButton(services,"Translations","SetupTranslations",()=>_setupCommand?.Invoke("translations"));
        SetupButton(services,"About & licenses","SetupLicenses",()=>_setupCommand?.Invoke("licenses"));
        if(OS.GetName()=="Android")_androidImport=SetupButton(_phoneActions,"Import game folder","SetupImport",()=>_setupCommand?.Invoke("android_import_game"));
        _fileDiagnostics=SetupLabel(_phoneColumn,"",14,false);
        _fileDiagnostics.Name="SetupFileDetails";
        RefreshPhoneSetup();
    }

    private static Label SetupLabel(Container parent,string text,int size,bool heading)
    {
        var label=new Label {Text=text,AutowrapMode=TextServer.AutowrapMode.WordSmart,
            MouseFilter=MouseFilterEnum.Ignore};
        label.AddThemeFontOverride("font",heading?Wa2MenuTypography.Heading:Wa2MenuTypography.Body);
        label.AddThemeFontSizeOverride("font_size",size);
        label.AddThemeColorOverride("font_color",new Color(.86f,.94f,.96f));
        parent.AddChild(label);return label;
    }

    private Button SetupButton(Container parent,string title,string name,Action invoke,bool primary=false)
    {
        var button=new Button {Text=title,Name=name,CustomMinimumSize=new Vector2(96,primary?52:44),
            TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,
            SizeFlagsHorizontal=SizeFlags.ExpandFill,ActionMode=BaseButton.ActionModeEnum.Release,AccessibilityName=title};
        button.AddThemeFontOverride("font",Wa2MenuTypography.Heading);
        button.AddThemeFontSizeOverride("font_size",primary?22:16);
        StyleBoxFlat Plate(Color color)=>new(){BgColor=color,BorderColor=new Color(.36f,.69f,.74f,.9f),
            BorderWidthTop=1,BorderWidthBottom=1,BorderWidthLeft=1,BorderWidthRight=1,
            ContentMarginLeft=10,ContentMarginRight=10,CornerRadiusTopLeft=4,CornerRadiusTopRight=4,CornerRadiusBottomLeft=4,CornerRadiusBottomRight=4};
        button.AddThemeStyleboxOverride("normal",Plate(primary?new Color(.26f,.68f,.73f):new Color(.06f,.15f,.19f,.96f)));
        button.AddThemeStyleboxOverride("hover",Plate(primary?new Color(.36f,.78f,.82f):new Color(.08f,.28f,.33f)));
        button.AddThemeStyleboxOverride("pressed",Plate(primary?new Color(.18f,.57f,.62f):new Color(.13f,.39f,.42f)));
        button.AddThemeStyleboxOverride("disabled",Plate(new Color(.09f,.15f,.19f,.94f)));
        if(primary)
        {
            foreach(string state in new[]{"font_color","font_hover_color","font_focus_color","font_pressed_color"})
                button.AddThemeColorOverride(state,new Color(.025f,.11f,.15f));
            button.AddThemeColorOverride("font_disabled_color",new Color(.47f,.60f,.65f));
        }
        var focus=new StyleBoxFlat {DrawCenter=false,BorderColor=new Color(.56f,.84f,.88f)};
        focus.SetCornerRadiusAll(4);
        focus.SetBorderWidthAll(1);
        button.AddThemeStyleboxOverride("focus",focus);
        if(!primary)button.AddThemeColorOverride("font_pressed_color",new Color(1,.93f,.56f));
        int pressedRevision=-1;
        bool previousSelection=false;
        button.ButtonDown+=()=>
        {
            pressedRevision=_setupLayoutRevision;
            previousSelection=button.ButtonPressed;
        };
        button.Pressed+=()=>
        {
            if(pressedRevision==_setupLayoutRevision)invoke();
            else if(button.ToggleMode)button.SetPressedNoSignal(previousSelection);
        };
        parent.AddChild(button);
        return button;
    }

    private void SelectPhoneEdition(string folder)
    {
        string documents=Wa2UiInspection.Enabled ? Path.Combine(Wa2UiInspection.Root,"documents") : ProjectSettings.GlobalizePath("user://");
        _directory.Text=Path.Combine(documents,folder);
        _phoneLaunchError="";
        RefreshPhoneSetup();
        _phoneScroll.ScrollVertical=0;
    }

    public void SetSetupLanguage(string language)
    {
        int index=Array.IndexOf(_languages,language);
        if(index<0)return;
        _hasLanguageChoice=true;
        _language.Selected=index;_phoneLaunchError="";
        RefreshPhoneSetup();
    }

    public void RecheckPhoneSetup(bool recheckArt=false)
    {
        _phoneLaunchError="";
        RefreshPhoneSetup(recheckArt);
        if(_phoneScroll!=null)_phoneScroll.ScrollVertical=0;
    }

    internal void SetAndroidImportBusy(bool busy)
    {
        _androidImportBusy=busy;
        RefreshPhoneSetup();
    }

    private void RefreshPhoneSetup(bool recheckArt=false)
    {
        if(_phoneSetup==null)return;
        // Game files may arrive from Files after the first launch.
        if(!_hasLanguageChoice)_language.Selected=Array.IndexOf(_languages,InstalledLanguage);
        string folder=PhoneResourceDirectory;
        string name=Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        string language=PhoneLanguage switch {"en"=>"English","zh-Hans"=>"Simplified Chinese","zh-Hant"=>"Traditional Chinese",_=>"Japanese"};
        string identity=$"{name}  ·  {language}";
        string detail;
        string missingDetails="";
        bool ready=false;
        bool main=name.Equals("Wa2Res",StringComparison.OrdinalIgnoreCase);
        try
        {
            if(!Directory.Exists(folder))detail=OS.GetName()=="Android"
                ? $"Select Import game folder and choose your prepared {name} folder."
                : $"In Files, copy your prepared {name} folder into WHITE ALBUM 2 under On My iPhone. Then select Check files.";
            else if(main && new Wa2GameData(folder,"ja").IsSpecialContents)
                detail="The Introductory Chapter folder (IC) is missing. Copy the full installation, with IC inside Wa2Res.";
            else
            {
                var data=new Wa2GameData(folder,PhoneLanguage);
                main=!data.IsSpecialContents;
                if(data.TranslationLabel.Length>0)identity+="\n"+data.TranslationLabel;
                var missing=data.MissingArchives();
                if (missing.Length == 0)
                {
                    if (recheckArt) data.CheckResources();
                    ready = true;
                    detail = recheckArt ? "Archive indexes, chapter entries, and font entries checked." :
                        "Select Check files to validate this installation.";
                }
                else
                {
                    detail = $"{missing.Length} {(missing.Length == 1 ? "file is" : "files are")} missing. Follow the paths below, then select Check files.";
                    missingDetails = "Missing files\n" + string.Join("\n", missing);
                }
            }
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException)
        {
            detail=ex.Message;
            if(PhoneLanguage=="en" && Directory.Exists(folder))detail+="\nUse Game language for the original Japanese installation.";
        }
        _folderCaption.Text=identity;
        _readiness.Text=_phoneLaunchError.Length>0?"Launch could not finish":ready?"Required files found":"Game files needed";
        _readiness.Modulate=ready && _phoneLaunchError.Length==0?new Color(.71f,1,.94f):new Color(1,.85f,.54f);
        _instructions.Text=_phoneLaunchError.Length>0 && ready?_phoneLaunchError:
            string.Join("\n\n",new[]{_phoneLaunchError,detail}.Where(s=>s.Length>0));
        if(!ready && _phoneLaunchError.Length==0)
        {
            string size=main?"8–9 GB":"4–5 GB";
            _instructions.Text+="\n\n"+(OS.GetName()=="Android"
                ? $"Allow about {size} of free internal space for the app’s copy, in addition to the source folder."
                : $"Allow about {size} of free storage for this edition. The exact size depends on your files.");
        }
        _fileDiagnostics.Text=string.Join("\n\n",new[]{missingDetails,_phoneStorageWarning}.Where(s=>s.Length>0));
        _fileDiagnostics.Visible=_fileDiagnostics.Text.Length>0;
        _phonePlay.Disabled=!ready || _androidImportBusy ||
            (Wa2PhoneUi.IsNativeMobile || Wa2UiInspection.Enabled) && Wa2FactoryReset.Pending(FactoryResetRoot);
        if (_androidImport != null)
        {
            _androidImport.Disabled=_chooseMain.Disabled=_chooseSpecial.Disabled=_androidImportBusy;
            if (_androidImportBusy) _instructions.Text="Choose a folder in Android Files. Leave the app open while the archives are copied and checked.";
        }
        _chooseMain.SetPressedNoSignal(main);
        _chooseSpecial.SetPressedNoSignal(!main);
        if(recheckArt || folder!=_previewFolder)LoadPhoneArtwork(folder);
        _phoneCheck.AddThemeColorOverride("font_color",ready?new Color(.86f,.94f,.96f):new Color(.72f,1,.95f));
    }

    private void LoadPhoneArtwork(string folder)
    {
        _previewFolder=folder;
        _streetPreview.Texture=_logoPreview.Texture=null;
        try
        {
            string archive=Path.Combine(folder,"grp.pak");
            if(System.IO.File.Exists(archive))
            {
                var entries=new Dictionary<string,FileEntry>();
                Wa2Resource.LoadPak(archive,entries);
                _logoPreview.Texture=Preview(archive,entries.GetValueOrDefault("t0011.tga"));
                _streetPreview.Texture=Preview(archive,entries.GetValueOrDefault("t0000.tga"));
            }
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or IndexOutOfRangeException)
        {
            GD.PushWarning("Setup artwork could not be read: "+ex.Message);
        }
        _phoneName.Visible=_logoPreview.Texture==null;
        _logoPreview.Visible=!_phoneName.Visible;
    }

    private static Texture2D Preview(string archive,FileEntry entry)
    {
        const int limit=16*1024*1024;
        if(entry==null || entry.Size<18 || entry.Size>limit)return null;
        var data=Wa2Resource.ReadArchiveMember(archive,entry,limit);
        if(data.Length<18)return null;
        int width=data[12]|data[13]<<8,height=data[14]|data[15]<<8;
        if(width==0 || height==0 || (long)width*height>4_000_000)return null;
        using var image=Wa2Resource.DecodeTga(data);
        return ImageTexture.CreateFromImage(image);
    }
}
