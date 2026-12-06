// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;

internal partial class Wa2SettingsControllerFooter : Control
{
    internal Wa2MobileMenuFrame Frame;
    internal Wa2Button Exit;
    internal Func<Wa2ControllerAction,JoyButton> Shortcut;
    private Texture2D _confirm,_delete;
    private Texture2D _meterSource,_meterCrop;
    internal const float PromptGap=7;
    internal float ArtworkWidth=>_confirm.GetWidth();
    private (Texture2D Atlas,Rect2 Region,bool Visible) _musicCaption;
    private float _musicInkWidth;
    private (Vector2 Position,float Scale,Rect2 Exit,Texture2D Art,string Confirm,string Delete) _last;

    public override void _Ready()
    {
        Name="ControllerFooterHints";ZIndex=6;MouseFilter=MouseFilterEnum.Ignore;
        _confirm=Wa2ControllerPrompt.DeriveFooterPrompt(Exit.TextureNormal,"CONFIRM");
        if(GetParent() is LoadSaveMenu)_delete=Wa2ControllerPrompt.DeriveFooterPrompt(Exit.TextureNormal,"DELETE");
        _meterSource=((BasePage)GetParent()).BgmPlayer.BgmVolume.TextureProgress;
    }

    public override void _Process(double delta)
    {
        var music=((BasePage)GetParent()).BgmPlayer;
        if(!GetParent<Control>().IsVisibleInTree() || !Wa2ControllerSettings.ControllerPresent)
        {
            FitMeter(music.BgmVolume,null);
            Hide();
            return;
        }
        Show();
        var source=Exit.TextureNormal;
        bool landscape=Frame.Size.X>=Frame.Size.Y;
        float x=Frame.ContentArea.Position.X+8;
        var backSize=Wa2ControllerPrompt.BackPromptSize(source);
        float scale=Math.Min(Exit.Size.X/backSize.X,Exit.Size.Y/backSize.Y);
        float musicWidth=MusicInkWidth(music);
        float room=Math.Max(1,Frame.LeafCenter-Frame.LeafWidth/2-music.Position.X-16-PromptGap);
        float minimumPromptWidth=ArtworkWidth*scale*.76f;
        bool inline=landscape || Math.Min(musicWidth*.75f,72)+6+minimumPromptWidth<=room;
        // The meter's transparent tail is wider than most song captions.
        // Keep its peaks in the music column without moving the prompts.
        FitMeter(music.BgmVolume,inline?musicWidth:null);
        if(inline)(x,scale)=FitMusicAndPrompts(music,musicWidth,room,scale,landscape?0:minimumPromptWidth);
        var position=new Vector2(x,Exit.Position.Y-(inline?0:Wa2MobileMenuFrame.FooterControlHeight));
        var state=(position,scale,Exit.GetRect(),source,
            Wa2ControllerSettings.Glyph(Wa2ControllerSettings.Family,Shortcut(Wa2ControllerAction.Confirm)),
            GetParent() is LoadSaveMenu {ControllerDeleteAvailable:true}?
                Wa2ControllerSettings.Glyph(Wa2ControllerSettings.Family,Shortcut(Wa2ControllerAction.Dock)):null);
        if(state==_last)return;
        _last=state;QueueRedraw();
    }

    private float MusicInkWidth(BgmPlayer music)
    {
        var name=music.BgmName;
        var atlas=name.Texture as AtlasTexture;
        var caption=(atlas?.Atlas??name.Texture,atlas?.Region??default,name.IsVisibleInTree());
        if(caption!=_musicCaption || _musicInkWidth<=0)
        {
            _musicCaption=caption;
            using var ink=caption.Item3?name.Texture?.GetImage():null;
            float title=ink==null?0:name.Position.X+ink.GetUsedRect().End.X;
            _musicInkWidth=title>0?title:Math.Max(1,music.BgmVolume.Position.X+music.BgmVolume.Size.X);
        }
        return _musicInkWidth;
    }

    private void FitMeter(TextureProgressBar meter,float? width)
    {
        if(_meterSource==null)return;
        Texture2D texture=_meterSource;
        if(width is float maximum && maximum<meter.Position.X+_meterSource.GetWidth())
        {
            int span=Math.Max(1,Mathf.FloorToInt(maximum-meter.Position.X));
            if(_meterCrop==null || _meterCrop.GetWidth()!=span)
                _meterCrop=new AtlasTexture {Atlas=_meterSource,Region=new Rect2(0,0,span,_meterSource.GetHeight()),FilterClip=true};
            texture=_meterCrop;
        }
        if(meter.TextureProgress!=texture)meter.TextureProgress=texture;
    }

    private (float X,float Scale) FitMusicAndPrompts(BgmPlayer music,float inkWidth,float room,float exitScale,float minimumPromptWidth)
    {
        float musicSpan=Math.Min(inkWidth*.75f,Math.Min(room*.55f,room-6-minimumPromptWidth));
        var musicScale=Vector2.One*(musicSpan/inkWidth);
        if(music.Scale!=musicScale)music.Scale=musicScale;
        return (music.Position.X+musicSpan+6,Math.Max(.15f,Math.Min(exitScale,(room-musicSpan)/ArtworkWidth)));
    }

    public override void _Draw()
    {
        var (position,scale,exit,source,confirm,delete)=_last;
        if(source==null)return;
        float x=position.X,y=position.Y;
        void Item(Texture2D art,string glyph)
        {
            var size=new Vector2(art.GetWidth()*scale,exit.Size.Y);
            Wa2ControllerPrompt.DrawFooterPrompt(this,art,new Rect2(new Vector2(x,y),size),glyph,Colors.White);
            x+=size.X+PromptGap;
        }
        Item(_confirm,confirm);
        if(delete==null)return;
        bool landscape=Frame.Size.X>=Frame.Size.Y;
        float right=landscape?exit.Position.X-PromptGap:exit.End.X;
        float left=landscape?Frame.LeafCenter+Frame.LeafWidth/2+PromptGap:x;
        float width=Math.Min(_delete.GetWidth()*exit.Size.X/Wa2ControllerPrompt.BackPromptSize(source).X,right-left);
        if(width>0)Wa2ControllerPrompt.DrawFooterPrompt(this,_delete,
            new Rect2(right-width,landscape?y:exit.Position.Y-Wa2MobileMenuFrame.FooterControlHeight,width,exit.Size.Y),delete,Colors.White);
    }
}

internal partial class Wa2ShoulderPrompt : Control
{
    private Wa2Button _arrow,_exit;
    private JoyButton _shoulder;
    private bool _replacing;
    private Color _tint;
    private string _glyph;

    internal static void Attach(Wa2Button arrow,Wa2Button exit,JoyButton shoulder)
    {
        if(arrow.GetNodeOrNull("ShoulderPrompt")!=null)return;
        var prompt=new Wa2ShoulderPrompt {Name="ShoulderPrompt",_arrow=arrow,_exit=exit,_shoulder=shoulder,
            MouseFilter=MouseFilterEnum.Ignore};
        arrow.AddChild(prompt);
        prompt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Ready()=>Resized+=QueueRedraw;

    public override void _Process(double delta)
    {
        bool show=Wa2ControllerSettings.ControllerPresent;
        var glyph=Wa2ControllerSettings.Glyph(Wa2ControllerSettings.Family,_shoulder);
        if(show!=_replacing)
        {
            if(show){_tint=_arrow.SelfModulate;_arrow.SelfModulate=new Color(_tint,0);}
            else _arrow.SelfModulate=_tint;
            _replacing=show;QueueRedraw();
        }
        if(_glyph!=glyph){_glyph=glyph;QueueRedraw();}
    }

    public override void _Draw()
    {
        if(_replacing)Wa2ControllerPrompt.DrawBox(this,_exit.TextureNormal,
            new Rect2((Size-new Vector2(32,30))/2,new Vector2(32,30)),_glyph,_tint);
    }
}

internal partial class Wa2HudControllerHints : Control
{
    internal Texture2D Frame;
    private string _mode,_confirm,_back,_restore;
    private readonly System.Collections.Generic.Dictionary<string,Texture2D> _captions=new();

    internal void SetMode(string mode,bool canRestore)
    {
        var family=Wa2ControllerSettings.Family;
        string confirm=Wa2ControllerSettings.Glyph(family,Wa2ControllerSettings.OptionsButton(Wa2ControllerAction.Confirm));
        string back=Wa2ControllerSettings.Glyph(family,Wa2ControllerSettings.OptionsButton(Wa2ControllerAction.Back));
        string restore=canRestore?Wa2ControllerSettings.Glyph(family,Wa2ControllerSettings.OptionsButton(Wa2ControllerAction.Dock)):null;
        if(_mode==mode && _confirm==confirm && _back==back && _restore==restore)return;
        _mode=mode;_confirm=confirm;_back=back;_restore=restore;
        QueueRedraw();
    }

    public override void _Ready()=>Resized+=QueueRedraw;

    public override void _Draw()
    {
        if(Frame==null || _mode==null)return;
        (string glyph,string label)[] prompts=_mode switch {
            "preview"=>[(_back,"Return to editor")],
            "move"=>[("dpad","Move"),(_confirm,"Confirm"),(_back,"Cancel")],
            "resize"=>[("dpad","Resize"),(_confirm,"Confirm"),(_back,"Cancel")],
            _ when _restore!=null=>[("dpad","Navigate"),(_confirm,"Select"),(_restore,"Default")],
            _=>[("dpad","Navigate"),(_confirm,"Select")]};
        const float height=10,box=20,gap=5,spacing=15;
        var ink=new Color(.77f,.94f,.96f,.91f);
        float Width(Texture2D caption)=>caption.GetWidth()*height/caption.GetHeight();
        foreach(var (_,label) in prompts)
        {
            if(_captions.ContainsKey(label))continue;
            using var pixels=Wa2MenuTypography.RasterizeCapitals(label.ToUpperInvariant(),.46f);
            _captions[label]=ImageTexture.CreateFromImage(pixels);
        }
        float total=(prompts.Length-1)*spacing;
        foreach(var (_,label) in prompts)total+=box+gap+Width(_captions[label]);
        float x=(Size.X-total)/2,y=Size.Y/2;
        foreach(var (glyph,label) in prompts)
        {
            var caption=_captions[label];
            var textSize=new Vector2(Width(caption),height);
            Wa2ControllerPrompt.DrawBox(this,Frame,new Rect2(x,y-box/2,box,box),glyph,ink);
            DrawTextureRect(caption,new Rect2(new Vector2(x+box+gap,y-height/2),textSize),false,ink);
            x+=box+gap+textSize.X+spacing;
        }
    }
}

