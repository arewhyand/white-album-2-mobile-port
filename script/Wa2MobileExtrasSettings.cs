// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;
using GDict=Godot.Collections.Dictionary;
using GArray=Godot.Collections.Array;

public partial class Wa2MobileExtrasMenu
{
    private Control _settingsChrome,_pageFurniture,_subNavigation,_settingsDetails;
    private Label _details;
    private string _detailText="";
    private static readonly SystemFont MenuSerif=Wa2MenuTypography.Heading;
    private static readonly SystemFont BodySerif=Wa2MenuTypography.Body;
    private static readonly SystemFont TabSerif=Wa2MenuTypography.Tab;
    private Label Serif(string text,int size=16,bool italic=false,bool measure=true)
    {
        var label=new Label {ClipText=true,Text=text,MouseFilter=MouseFilterEnum.Ignore,VerticalAlignment=VerticalAlignment.Center};
        label.AddThemeFontOverride("font",italic?TabSerif:MenuSerif);label.AddThemeFontSizeOverride("font_size",size);
        label.AddThemeColorOverride("font_color",new Color(.85f,.94f,.94f));label.AddThemeColorOverride("font_outline_color",new Color(.02f,.12f,.15f,.8f));label.AddThemeConstantOverride("outline_size",1);
        if(measure)label.Size=new Vector2((italic?TabSerif:MenuSerif).GetStringSize(text,fontSize:size).X+4,size+6);
        return label;
    }
    private Wa2Button SettingsButton(Control parent,string text,string action,Rect2 rect,bool selected=false,bool tab=false,int tabFont=14,GDict command=null,string detail=null)
    {
        var button=new Wa2Button {Position=rect.Position,Size=rect.Size,IgnoreTextureSize=true,FocusMode=FocusModeEnum.None,AccessibilityName=text,
            ActionMode=BaseButton.ActionModeEnum.Release,ClickStream=Wa2Resource.GetSeStream(9212)};
        parent.AddChild(button);button.SetMeta("action",action);_buttons.Add(button);
        var art=new Wa2MobileSettingsButtonArt {Button=button,Selected=selected,Tab=tab,PlateHeight=rect.Size.Y>=OptionsMenu.MobileOptionHeight?36:30,MouseFilter=MouseFilterEnum.Ignore,
            Base=Wa2Resource.GetTgaImage(tab?"sys_03011.tga":"sys_03100.tga"),Active=tab?null:Wa2Resource.GetTgaImage("sys_03201.tga")};button.AddChild(art);
        var label=new Wa2MenuSmallCaps {Text=text,FontSize=tab?tabFont:rect.Size.Y>=OptionsMenu.MobileOptionHeight?17:16,Centered=true};
        label.Position=new Vector2(8,0);label.Size=new Vector2(rect.Size.X-16,rect.Size.Y);button.AddChild(label);
        var normal=selected?Colors.White:new Color(.48f,.67f,.69f);label.Tint=normal;
        button.ButtonDown+=()=>label.Tint=new Color(1,.9f,.38f);button.ButtonUp+=()=>label.Tint=normal;
        void Describe()
        {
            if(detail==null || !button.IsVisibleInTree() || PageTransitionBusy || AnimationPlayer.IsPlaying() ||
                !_engine.UiMgr.UiQueue.TryPeek(out var top) || top!=this)return;
            _detailText=detail;
            OptionsMenu.SetOptionsGuideText(_details,detail);
        }
        if(detail!=null && OS.GetName()!="iOS")button.MouseEntered+=Describe;
        button.Pressed+=()=>
        {
            if(button.Disabled || !_engine.UiMgr.UiQueue.TryPeek(out var top) || top!=this)return;
            Describe();
            _activatingRow=action;
            try{_activate?.Invoke(command??new GDict {["action"]=action});}
            finally{_activatingRow=null;}
        };
        return button;
    }
    private void ConfigureSettingsChrome()
    {
        _pageFurniture=null;
        _subNavigation=null;
        _settingsDetails=null;
        bool portrait=_viewport.Y>_viewport.X;
        var content=MobileFrame.ContentArea;
        ConfigureMobileSettingsTitle(content);
        if(IsTabbed)FitRestoreFooter(content);
        else MobileFrame.SafeFooterDepth=Wa2MobileMenuFrame.FooterControlHeight;
        MobileFrame.QueueRedraw();
        if(_settingsChrome!=null){RemoveChild(_settingsChrome);_settingsChrome.QueueFree();_settingsChrome=null;}
        if(!IsTabbed){
            float detailTop=MobileFrame.BodyTop+(_viewport.Y>_viewport.X?112:78);
            _scroll.Position=new Vector2(_scroll.Position.X,detailTop);_scroll.Size=new Vector2(_scroll.Size.X,Math.Max(44,_viewport.Y-MobileFrame.FooterHeight-detailTop-10));
            _track.Position=new Vector2(_scroll.Position.X+_scroll.Size.X,detailTop);_track.Size=new Vector2(44,_scroll.Size.Y);return;
        }
        _heading.Hide();_settingsChrome=new Control {Name="MobileSettingsChrome",MouseFilter=MouseFilterEnum.Ignore,Modulate=new Color(1,1,1,_fadePageChrome?_scroll.Modulate.A:1)};AddChild(_settingsChrome);
        float width=_scroll.Size.X,x=_scroll.Position.X;
        var primaryTabs=Wa2OptionTabArt.GetMobileStrip(content,portrait,MobileFrame.BodyTop);
        float tabWidth=primaryTabs.Size.X,tabX=primaryTabs.Position.X,tabY=primaryTabs.Position.Y;
        var strip=new Wa2MobilePageStrip {Atlas=Wa2Resource.GetTgaImage("sys_03010.tga"),ArtworkHeight=tabWidth/24,Position=new Vector2(tabX-60,tabY),Size=new Vector2(tabWidth+72,48),MouseFilter=MouseFilterEnum.Ignore};_settingsChrome.AddChild(strip);
        for(int i=0;i<4;i++){
            var rect=new Rect2(tabX+i*tabWidth/4,tabY,tabWidth/4,Wa2OptionTabArt.MobileTabHeight);
            int page=i;var atlas=Wa2Resource.GetTgaImage("sys_03011.tga");
            var button=new Wa2Button {Name=$"PrimaryTab{i}",AccessibilityName=i<3?$"Option {i+1}":"Mobile",IgnoreTextureSize=true,Position=rect.Position,Size=rect.Size,StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered,FocusMode=FocusModeEnum.None,
                ClickStream=_engine.UiMgr.OptionsMenu.OptionButtonList.GetChild<Wa2Button>(i<3?i:0).ClickStream,
                ActionMode=BaseButton.ActionModeEnum.Release};
            _settingsChrome.AddChild(button);
            var artwork=new Wa2OptionTabArt {Name="TabArtwork",Button=button,Atlas=atlas,OriginalIndex=i<3?i:-1,Selected=i==3};
            button.AddChild(artwork);artwork.SetPending(i==_pendingOriginalPage);
            string action=i<3?"phone_original:"+page:"phone_category:"+_model["activeTab"].AsString();
            button.SetMeta("action",action);_buttons.Add(button);
            button.Pressed+=()=>_activate(new GDict {["action"]=action});
        }
        _pageFurniture=new Control {MouseFilter=MouseFilterEnum.Ignore};_settingsChrome.AddChild(_pageFurniture);
        _subNavigation=new Control {MouseFilter=MouseFilterEnum.Ignore,Modulate=new Color(1,1,1,_categoryOpacity)};_settingsChrome.AddChild(_subNavigation);
        string[] tabs={"Display","Reading","Touch","System"};
        float subY=tabY+Wa2OptionTabArt.MobileTabHeight+4;
        bool compactLandscape=!portrait && _viewport.Y<=360;
        float categoryHeight=compactLandscape?44:48;
        var navigationSurface=new Wa2MobileOptionsGroup {Atlas=_sectionAtlas,Position=new Vector2(x,subY),Size=new Vector2(width,categoryHeight),MouseFilter=MouseFilterEnum.Ignore};_subNavigation.AddChild(navigationSurface);
        var navigationRule=new Wa2MobileSettingsRule {Atlas=_sectionInk,Position=new Vector2(x+8,subY+42),Size=new Vector2(width-16,1),MouseFilter=MouseFilterEnum.Ignore};_subNavigation.AddChild(navigationRule);
        for(int i=0;i<tabs.Length;i++){
            string category=tabs[i];bool selected=category==_model["activeTab"].AsString();
            var button=new Wa2Button {Position=new Vector2(x+i*width/4,subY),Size=new Vector2(width/4,44),IgnoreTextureSize=true,FocusMode=FocusModeEnum.None,ActionMode=BaseButton.ActionModeEnum.Release,ClickStream=Wa2Resource.GetSeStream(9212)};
            _subNavigation.AddChild(button);button.SetMeta("action","phone_category:"+category);_buttons.Add(button);
            var label=new Wa2MenuSmallCaps {Text=category,FontSize=portrait?14:15,Centered=true,Size=new Vector2(width/4,44)};
            var normal=selected?Colors.White:new Color(.55f,.70f,.73f);label.Tint=normal;button.AddChild(label);
            var light=new TextureRect {Texture=new AtlasTexture {Atlas=Wa2Resource.GetTgaImage("sys_03011.tga"),Region=new Rect2(8,27,1,4)},ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                Position=new Vector2(12,40),Size=new Vector2(width/4-24,2),Visible=selected,MouseFilter=MouseFilterEnum.Ignore};button.AddChild(light);
            button.ButtonDown+=()=>{label.Tint=new Color(1,.957f,.361f);light.Show();};
            button.ButtonUp+=()=>{label.Tint=normal;light.Visible=selected;};
            button.Pressed+=()=>_activate(new GDict {["action"]="phone_category:"+category});
        }
        float top=subY+categoryHeight+4;
        float navigationTop=_viewport.Y-MobileFrame.FooterHeight-46;
        float guideHeight=OptionsGuideHeight(_viewport);
        float bottom=navigationTop-guideHeight-2;
        _scroll.Position=new Vector2(x,top);_scroll.Size=new Vector2(width,Math.Max(0,bottom-top));_track.Position=new Vector2(x+width,top);_track.Size=new Vector2(44,_scroll.Size.Y);
        var nav=CenterPageControls(new Rect2(x,0,width,0),_viewport.X/2,navigationTop,portrait?328:260);
        float navWidth=nav.Size.X;
        var guide=OptionsMenu.CreateOptionsGuide(Wa2Resource.GetTgaImage("sys_03100.tga"),"MobileDetailsBand","MobileContextDetails",out _details);
        _settingsDetails=guide;
        guide.Position=new Vector2(x,bottom+2);
        guide.Modulate=new Color(1,1,1,_fadePageChrome?1:_scroll.Modulate.A);
        _details.Text=_detailText;
        // Details follows the scrolling settings' fade, not the navigation
        // fade. Parenting it under both made it dim twice on the fourth tab.
        _settingsChrome.AddChild(_settingsDetails);
        OptionsMenu.SizeOptionsGuide(guide,_details,new Vector2(width,guideHeight));
        var options=_engine.UiMgr.OptionsMenu;
        var defaults=new Wa2Button {Name="MobileRestoreDefaults",AccessibilityName="Restore default settings",
            IgnoreTextureSize=true,StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered,ZIndex=6,
            ActionMode=BaseButton.ActionModeEnum.Release,ClickStream=options.DefaultBtn.ClickStream};
        defaults.SetMeta("action","restore_mobile_defaults");
        defaults.Pressed+=()=>_activate(new GDict {["action"]="restore_mobile_defaults"});
        _settingsChrome.AddChild(defaults);_buttons.Add(defaults);
        PlaceRestoreDefaults(defaults,content,options.RestoreDefaultsArtwork);
        float navY=nav.Position.Y,navX=nav.Position.X;
        var caption=new TextureRect {Name="MobileNavigationCaption",ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=new AtlasTexture {Atlas=Wa2Resource.GetTgaImage("sys_03020.tga"),Region=new Rect2(144,0,288,40)},Position=new Vector2(navX+48,navY),Size=new Vector2(navWidth-96,nav.Size.Y),StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};_pageFurniture.AddChild(caption);
        int current=Array.IndexOf(tabs,_model["activeTab"].AsString());
        for(int n=0;n<2;n++){
            var arrow=new Wa2Button {Position=new Vector2(n==0?navX:navX+navWidth-44,navY),Size=new Vector2(44,44),IgnoreTextureSize=true,StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered,ClickStream=Wa2Resource.GetSeStream(9212)};
            var atlas=Wa2Resource.GetTgaImage("sys_03020.tga");arrow.TextureNormal=new AtlasTexture {Atlas=atlas,Region=new Rect2(0,n*64,48,64)};arrow.TexturePressed=new AtlasTexture {Atlas=atlas,Region=new Rect2(96,n*64,48,64)};
            _pageFurniture.AddChild(arrow);_buttons.Add(arrow);
            arrow.AccessibilityName=n==0?"Previous category":"Next category";
            int next=(current+(n==0?3:1))%4;arrow.Pressed+=()=>_activate(new GDict {["action"]="phone_category:"+tabs[next]});
        }
    }
    private void AddSettingHeading(string group,float y,float width)
    {
        // Match the size, color and baseline of the imported Options'
        // Character Setting caption, including its mobile contrast lift.
        var rule=new Wa2MobileSettingsRule {Atlas=_sectionInk,Position=new Vector2(8,y+4),Size=new Vector2(width-16,20),MouseFilter=MouseFilterEnum.Ignore};
        _content.AddChild(rule);
        var heading=new Wa2MenuSmallCaps {
            Text=System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(group.ToLowerInvariant()),
            FontSize=14,UseCaptionInk=false,Position=new Vector2(14,y+4),Size=new Vector2(width-28,18),
            Tint=Color.Color8(54,114,166)
        };
        _content.AddChild(heading);
    }
    private void RebuildServicePage()
    {
        float width=_scroll.Size.X,y=0;bool portrait=_viewport.Y>_viewport.X;
        bool transfer=PageTitle==Wa2PhoneUi.TransferTitle;
        string body=_model.TryGetValue("message",out var message)?message.AsString():_model.TryGetValue("body",out var document)?document.AsString():"";
        Label ServiceParagraph(string text,int font)
        {
            var label=Serif(text,font,measure:false);
            label.Name="ServiceParagraph"+_content.GetChildCount();
            if(!transfer)label.AddThemeFontOverride("font",BodySerif);
            return label;
        }
        float Paragraph(string text,float x,float top,float available,int font)
            =>PlaceWrappedText(ServiceParagraph(text,font),new Vector2(x,top),available);
        if(body.Length>0){
            var rule=new Wa2MobileSettingsRule {Atlas=_sectionInk,Position=new Vector2(8,2),Size=new Vector2(width-16,20),MouseFilter=MouseFilterEnum.Ignore};_content.AddChild(rule);
            var bodyPanel=new Wa2MobileOptionsGroup {Atlas=_sectionAtlas,MouseFilter=MouseFilterEnum.Ignore};_content.AddChild(bodyPanel);_content.MoveChild(bodyPanel,0);
            bool shortLandscape=_viewport.X>_viewport.Y && _viewport.Y<=400;
            _documentBody=ServiceParagraph(body,16);
            y=PlaceWrappedText(_documentBody,new Vector2(16,shortLandscape?8:16),width-32)+(shortLandscape?16:32);
            bodyPanel.Size=new Vector2(width,y-(shortLandscape?4:8));
        }
        var rows=_model.TryGetValue("rows",out var entries)?entries.AsGodotArray():new GArray();
        string group="";Wa2MobileOptionsGroup panel=null;float start=0;
        foreach(var item in rows){
            var row=item.AsGodotDictionary();string action=row["action"].AsString(),title=row["title"].AsString();
            bool profile=action.StartsWith("translation:")||action.StartsWith("language:");
            string nextGroup=row.TryGetValue("group",out var rowGroup)?rowGroup.AsString():
                profile?"INSTALLED LANGUAGES":action=="apply_translation"?"APPLY SELECTION":"ACTIONS";
            if(nextGroup!=group){
                if(panel!=null)panel.Size=new Vector2(width,y-start-8);
                group=nextGroup;start=y;panel=new Wa2MobileOptionsGroup {Atlas=_sectionAtlas,Position=new Vector2(0,y),MouseFilter=MouseFilterEnum.Ignore};_content.AddChild(panel);
                AddSettingHeading(group,y,width);y+=29;
            }
            _rowAnchors.Add((action,(int)y));
            bool primary=row.TryGetValue("primary",out var p)&&p.AsBool();
            string badge=row.TryGetValue("badge",out var b)?b.AsString():"";
            bool selected=badge is "Active" or "Selected";
            string buttonText=row.TryGetValue("buttonCaption",out var caption)?caption.AsString():
                profile?(selected?badge:"Select"):primary?title:action=="phone_files"?"Choose file":"Open";
            float buttonWidth=primary?Math.Min(width-32,300):Math.Min(120,width*.36f);
            float buttonX=primary?(width-buttonWidth)/2:width-buttonWidth-16;
            string detail=row.TryGetValue("detail",out var d)?d.AsString():"";
            bool sideBySideDetail=!primary && _viewport.X>_viewport.Y && detail.Length>0;
            float rowHeight=44;
            if(!primary){
                float titleHeight;
                if(transfer)
                {
                    titleHeight=26;
                    _content.AddChild(new Wa2MenuSmallCaps {Text=title,FontSize=17,
                        Position=new Vector2(16,y+5),Size=new Vector2(buttonX-26,titleHeight)});
                }
                else
                {
                    var label=Serif(title,17);
                    if(selected)label.AddThemeColorOverride("font_color",new Color(1,.9f,.38f));
                    titleHeight=PlaceWrappedText(label,new Vector2(16,y+5),buttonX-26);
                }
                rowHeight=Math.Max(rowHeight,titleHeight+10);
                if(sideBySideDetail)
                    rowHeight=Math.Max(rowHeight,5+titleHeight+Paragraph(detail,16,y+5+titleHeight,buttonX-26,14));
            }
            var button=SettingsButton(_content,buttonText,action,new Rect2(buttonX,y+(rowHeight-44)/2,buttonWidth,44),selected||primary,command:row);
            button.Disabled=row.TryGetValue("enabled",out var enabled)&&!enabled.AsBool();button.Modulate=new Color(1,1,1,button.Disabled?.5f:1);
            y+=rowHeight+2;
            if(detail.Length>0 && !sideBySideDetail)y+=Paragraph(detail,16,y,width-32,14);
            y+=_viewport.X>_viewport.Y?8:14;
        }
        if(panel!=null)panel.Size=new Vector2(width,y-start-4);
        _content.CustomMinimumSize=new Vector2(width,Math.Max(1,y));_content.Size=_content.CustomMinimumSize;_track.QueueRedraw();
    }
    private float PlaceWrappedText(Label label,Vector2 position,float width)
    {
        label.AutowrapMode=TextServer.AutowrapMode.WordSmart;label.VerticalAlignment=VerticalAlignment.Top;
        label.Position=position;label.Size=new Vector2(width,1);_content.AddChild(label);
        int lines=label.GetLineCount();float height=6+Math.Max(0,lines-1)*label.GetThemeConstant("line_spacing");
        for(int line=0;line<lines;line++)height+=label.GetLineHeight(line);
        label.Size=new Vector2(width,height);return height;
    }
    private void RebuildSettings()
    {
        float width=_scroll.Size.X,y=0;bool portrait=_viewport.Y>_viewport.X;
        bool display=_model["activeTab"].AsString()=="Display";
        bool compactDisplay=!portrait && display;
        float controlHeight=compactDisplay?44:OptionsMenu.MobileOptionHeight;
        // Portrait is not necessarily narrow. Tablets have room for the
        // original label/leader/control composition, without long full-width
        // phone buttons or smaller touch targets.
        bool stacked=portrait && width<600;
        // Short phones retain full touch targets. Reduce the space around
        // labels rather than forcing an otherwise fitting row below the fold.
        bool compactPortrait=stacked && _scroll.Size.Y<360;
        bool compactLandscape=!portrait && _scroll.Size.Y<190;
        var rows=_model["rows"].AsGodotArray().Select(entry=>entry.AsGodotDictionary()).ToArray();
        var inlineApply=compactLandscape && rows.Any(row=>row.TryGetValue("badge",out var badge) && badge.AsString()=="Selected")
            ? rows.FirstOrDefault(row=>row["action"].AsString()=="apply_translation") : null;
        string group="";Wa2MobileOptionsGroup panel=null;float groupStart=0;
        bool previousProfile=false;
        foreach(var row in rows)
        {
            string nextGroup=row["group"].AsString(),action=row["action"].AsString();
            if(inlineApply!=null && action=="apply_translation")continue;
            if(nextGroup!=group){
                if(panel!=null)panel.Size=new Vector2(width,y-groupStart-4);
                group=nextGroup;groupStart=y;panel=new Wa2MobileOptionsGroup {Atlas=_sectionAtlas,Position=new Vector2(0,y),MouseFilter=MouseFilterEnum.Ignore};_content.AddChild(panel);
                previousProfile=false;
                AddSettingHeading(group,y,width);
                y+=compactLandscape || compactDisplay?20:compactPortrait?26:stacked?32:28;
            }
            _rowAnchors.Add((action,(int)y));
            if(row.TryGetValue("presentation",out var presentation)){
                bool profile=presentation.AsString()=="translation";
                string badge=row.TryGetValue("badge",out var badgeValue)?badgeValue.AsString():"";
                bool current=badge=="Active",selected=badge=="Selected",primary=row.TryGetValue("primary",out var primaryValue)&&primaryValue.AsBool();
                bool keepCurrent=current && row.TryGetValue("offerKeepCurrent",out var keep)&&keep.AsBool();
                bool applyHere=profile && selected && inlineApply!=null;
                float buttonWidth=primary?Math.Min(width-32,280):Math.Min(applyHere?140:108,width*.34f),buttonX=primary?(width-buttonWidth)/2:width-buttonWidth-16;
                string rowTitle=row.TryGetValue("displayTitle",out var displayTitle)?displayTitle.AsString():row["title"].AsString();
                float titleHeight=32;
                if(profile && previousProfile)
                    _content.AddChild(new Wa2MobileSettingsRule {Atlas=_sectionInk,Position=new Vector2(16,y-4),
                        Size=new Vector2(width-32,1),Modulate=new Color(1,1,1,.42f),MouseFilter=MouseFilterEnum.Ignore});
                previousProfile=profile;
                if(!primary){
                    var titleLabel=Serif(rowTitle,profile?20:17,italic:true);titleLabel.Name="TranslationTitle"+_content.GetChildCount();
                    titleLabel.AddThemeConstantOverride("outline_size",1);
                    titleLabel.AddThemeColorOverride("font_outline_color",new Color(.025f,.12f,.14f,.9f));
                    if(current)titleLabel.AddThemeColorOverride("font_color",new Color(1,.9f,.38f));
                    titleHeight=PlaceWrappedText(titleLabel,new Vector2(16,y+4),buttonX-26);
                }
                if(current && !keepCurrent || selected && !applyHere){
                    var state=Serif(current?"Current":"Selected",13);state.Position=new Vector2(buttonX,y);state.Size=new Vector2(buttonWidth,controlHeight);state.HorizontalAlignment=HorizontalAlignment.Right;
                    state.AddThemeColorOverride("font_color",new Color(.68f,.88f,.91f));_content.AddChild(state);
                }else{
                    string caption=(applyHere,keepCurrent,profile,primary) switch
                    {
                        (true,_,_,_)=>"Apply & reload",
                        (_,true,_,_)=>"Keep current",
                        (_,_,true,_)=>"Select",
                        (_,_,_,true)=>rowTitle,
                        _=>action=="native_import_translation"?"Browse":"View ›"
                    };
                    var command=applyHere?inlineApply:row;
                    string detail=command.TryGetValue("detail",out var details)?details.AsString():"";
                    var control=SettingsButton(_content,caption,command["action"].AsString(),new Rect2(buttonX,y,buttonWidth,controlHeight),primary||applyHere,command:command,detail:detail);
                    control.Disabled=command.TryGetValue("enabled",out var enabled)&&!enabled.AsBool();
                }
                string subtitle=row.TryGetValue("subtitle",out var sub)?sub.AsString():"";
                float textHeight=titleHeight+4;
                if(subtitle.Length>0){var note=Serif(subtitle,13);note.Name="TranslationSubtitle"+_content.GetChildCount();note.AddThemeFontOverride("font",BodySerif);note.AddThemeColorOverride("font_color",new Color(.55f,.70f,.73f));textHeight+=PlaceWrappedText(note,new Vector2(16,y+textHeight),buttonX-28);}
                y+=Math.Max(controlHeight,textHeight)+8;
                continue;
            }
            string title=row["title"].AsString();
            title=action switch {"setting:read_per_translation"=>"Read history","setting:auto_resume"=>"Resume at launch","setting:yes_no"=>"Confirmations","restore_notices"=>"Dismissed notices","licenses"=>"About & licenses",_=>title};
            var label=new Wa2MenuSmallCaps {Text=title,FontSize=stacked?18:17};label.Position=new Vector2(16,y+(stacked?0:(controlHeight-30)/2));label.Size=new Vector2(stacked?width-32:190,30);_content.AddChild(label);
            float labelBand=compactPortrait?24:30;
            float controlX=stacked?16:Math.Max(200,width*.42f),controlY=y+(stacked?labelBand:0),controlWidth=width-controlX-16;
            if(!stacked && controlX>208){var leaders=new Wa2MobileSettingsRule {Atlas=_sectionInk,Dots=true,Position=new Vector2(200,y+(controlHeight-8)/2),Size=new Vector2(controlX-208,8),MouseFilter=MouseFilterEnum.Ignore};_content.AddChild(leaders);}
            bool option=row.TryGetValue("kind",out var kind)&&kind.AsString()=="option";
            bool rowEnabled=!row.TryGetValue("enabled",out var available)||available.AsBool();
            var labels=option?row["choices"].AsGodotArray():new GArray {action=="restore_notices"?"Restore":"Open"};
            var values=option?row["values"].AsGodotArray():new GArray();
            bool wideOptions = action == "setting:" + Wa2ChapterProgress.Preference;
            int cols=wideOptions && controlWidth<510 ? 1 : stacked && !display && labels.Count==4 ? 2 : labels.Count;
            float cell=(controlWidth-4*(cols-1))/cols;
            if(!option){cell=Math.Min(128,controlWidth);controlX=width-cell-16;controlY=y;label.Position=new Vector2(16,y+7);label.Size=new Vector2(controlX-28,34);}
            for(int i=0;i<labels.Count;i++){
                string command=option?(row.TryGetValue("choicePrefix",out var prefix)?prefix.AsString():action)+":"+values[i].AsInt32():action;
                bool selected=option && row.TryGetValue("selected",out var value)&&value.AsInt32()==values[i].AsInt32();
                string detail=row.TryGetValue("detail",out var info)?info.AsString():"";
                if(row.TryGetValue("choiceDetails",out var detailsByChoice) && i<detailsByChoice.AsGodotArray().Count)
                    detail=detailsByChoice.AsGodotArray()[i].AsString();
                var button=SettingsButton(_content,labels[i].AsString(),command,new Rect2(controlX+(i%cols)*(cell+4),controlY+(i/cols)*controlHeight,cell,controlHeight),selected,detail:detail);
                button.Disabled=!rowEnabled;
                if(!rowEnabled)button.Modulate=new Color(1,1,1,selected?.65f:.45f);
            }
            int optionRows=(int)Math.Ceiling(labels.Count/(double)cols);
            y+=stacked&&option?labelBand+controlHeight*optionRows+(compactPortrait?2:10):controlHeight*optionRows+(stacked?4:0);
            if(row.TryGetValue("status",out var status))
            {
                var note=Serif(status.AsString(),13,measure:false);
                note.AddThemeFontOverride("font",BodySerif);
                note.AddThemeColorOverride("font_color",Color.Color8(158,205,211));
                y+=PlaceWrappedText(note,new Vector2(controlX,y-3),controlWidth);
            }
        }
        if(panel!=null)panel.Size=new Vector2(width,y-groupStart+4);
        _content.CustomMinimumSize=new Vector2(width,y+(portrait?8:4));_content.Size=_content.CustomMinimumSize;_track.QueueRedraw();
        // Short portrait pages read as one group, even on tall devices.
        // Scrolling pages keep their detail band above the fixed navigation.
        if(portrait)_settingsDetails.Position=new Vector2(_settingsDetails.Position.X,
            Math.Min(_settingsDetails.Position.Y,_scroll.Position.Y+_content.Size.Y+8));
    }
}

public partial class Wa2MobileSettingsButtonArt : Control
{
    public Texture2D Base,Active;public Wa2Button Button;public bool Selected,Tab;
    public float PlateHeight=30;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,ImageTexture> CleanButtons=new();
    private Texture2D _baseButton,_activeButton;
    public Wa2MenuSmallCaps Caption {get;private set;}
    internal static Wa2MobileSettingsButtonArt AddCaption(Wa2Button button,string text,int fontSize=16,float plateHeight=30,bool tab=false,int iconGutter=0)
    {
        var art=new Wa2MobileSettingsButtonArt {Button=button,MouseFilter=MouseFilterEnum.Ignore,PlateHeight=plateHeight,Tab=tab,
            Base=Wa2Resource.GetTgaImage(tab?"sys_03011.tga":"sys_03100.tga"),Active=tab?null:Wa2Resource.GetTgaImage("sys_03201.tga")};
        button.AddChild(art);
        var caption=new Wa2MenuSmallCaps {Text=text,FontSize=fontSize,Centered=true,ClipContents=iconGutter>0};
        art.Caption=caption;art.AddChild(caption);
        void Align(){
            bool compactIcon=iconGutter>0 && button.Size.X<80;
            float left=(compactIcon?5:7)+iconGutter;
            float right=compactIcon?3:7;
            caption.Position=new Vector2(left,0);
            caption.Size=new Vector2(Math.Max(1,button.Size.X-left-right),button.Size.Y);
        }
        button.Resized+=Align;Align();
        button.ButtonDown+=()=>caption.Tint=new Color(1,.957f,.361f);
        button.ButtonUp+=()=>caption.Tint=Colors.White;
        return art;
    }
    private static ImageTexture ExtractButton(Texture2D atlas,bool removePanel)
    {
        using var image=atlas.GetImage();
        using var clean=removePanel?Wa2PhoneTheme.RemoveButtonMatte(image):null;
        using var crop=(clean??image).GetRegion(new Rect2I(458,14,252,36));
        return ImageTexture.CreateFromImage(crop);
    }
    public override void _Ready(){
        if(!Tab){_baseButton=CleanButtons.GetValue(Base,texture=>ExtractButton(texture,true));_activeButton=CleanButtons.GetValue(Active,texture=>ExtractButton(texture,false));}
        Size=Button.Size;Button.ButtonDown+=QueueRedraw;Button.ButtonUp+=QueueRedraw;Button.Resized+=()=>{Size=Button.Size;QueueRedraw();};
    }
    public override void _Draw()
    {
        bool pressed=Button.IsPressed();
        if(Tab){float sy=pressed?32:Selected?0:64,h=Math.Min(28,Size.X/6),y=(Size.Y-h)/2;DrawTextureRectRegion(Base,new Rect2(0,y,8,h),new Rect2(0,sy,8,32));DrawTextureRectRegion(Base,new Rect2(8,y,Size.X-24,h),new Rect2(8,sy,1,32));DrawTextureRectRegion(Base,new Rect2(Size.X-16,y,16,h),new Rect2(176,sy,16,32));return;}
        var source=Selected||pressed?_activeButton:_baseButton;
        float height=Math.Min(Size.Y,PlateHeight),top=(Size.Y-height)/2,cap=Math.Min(height*32/30,Size.X/3);
        DrawTextureRectRegion(source,new Rect2(0,top,cap,height),new Rect2(0,0,48,36));
        DrawTextureRectRegion(source,new Rect2(cap,top,Math.Max(0,Size.X-2*cap),height),new Rect2(48,0,1,36));
        DrawTextureRectRegion(source,new Rect2(Size.X-cap,top,cap,height),new Rect2(204,0,48,36));
    }
}
public partial class Wa2MobileSettingsRule : Control
{
    public Texture2D Atlas;public bool Dots;
    private Texture2D _dots;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,ImageTexture> DotTiles=new();

    public override void _Ready()
    {
        if(!Dots)return;
        var original=Wa2Resource.GetTgaImage("sys_03100.tga");
        _dots=DotTiles.GetValue(original,texture=>{
            using var source=texture.GetImage();
            using var cleaned=Wa2PhoneTheme.RemoveButtonMatte(source);
            using var tile=(cleaned??source).GetRegion(new Rect2I(268,28,8,6));
            return ImageTexture.CreateFromImage(tile);
        });
    }
    public override void _Draw()
    {
        if(Dots){
            for(float x=0;x<Size.X;x+=8)
            {
                float width=Math.Min(8,Size.X-x);
                DrawTextureRectRegion(_dots,new Rect2(x,0,width,6),new Rect2(0,0,width,6));
            }
        }
        else if(Size.Y<=1)DrawTextureRectRegion(Atlas,new Rect2(0,0,Size.X,1),new Rect2(980,6,1,1));
        else {DrawTextureRectRegion(Atlas,new Rect2(0,0,3,17),new Rect2(26,6,4,24));DrawTextureRectRegion(Atlas,new Rect2(3,0,Size.X-3,1),new Rect2(980,6,1,1));}
    }
}
