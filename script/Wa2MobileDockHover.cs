// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;

public partial class Wa2MobileDock
{
    private Wa2Button _pointerHover,_controllerHover,_originalHover;
    private ulong _heldSince;
    private TextureRect _hoverCaption,_quickBadge;
    private AtlasTexture _hoverInk,_quickInk;
    private readonly Rect2[] _captionRegions=new Rect2[11];
    private Wa2QuickSaveCard _quickPreview;
    private float _hoverAge;
    private const float QuickCardFadeSeconds=.32f;

    private void InitializeOriginalHover()
    {
        var atlas=Wa2Resource.GetTgaImage("sys_00011.tga");
        using var pixels=atlas.GetImage();
        for(int row=0;row<_captionRegions.Length;row++)
        {
            var cell=new Rect2I(112,row*16,96,16);
            using var ink=pixels.GetRegion(cell);
            var bounds=ink.GetUsedRect();
            _captionRegions[row]=bounds.HasArea()?new Rect2(cell.Position+bounds.Position,bounds.Size):cell;
        }
        _hoverInk=new AtlasTexture {Atlas=atlas,FilterClip=true};
        _quickInk=new AtlasTexture {Atlas=atlas,FilterClip=true};
        _hoverCaption=MakeHoverArt("DockActionCaption",_hoverInk,12);
        _quickBadge=MakeHoverArt("DockQuickBadge",_quickInk,12);
        _quickPreview=new Wa2QuickSaveCard {Name="DockQuickPreview",DockPreview=true,TopLevel=true,
            MouseFilter=MouseFilterEnum.Ignore,Visible=false,ZIndex=11};
        AddChild(_quickPreview);
    }

    private TextureRect MakeHoverArt(string name,Texture2D texture,int order)
    {
        var art=new TextureRect {Name=name,Texture=texture,TopLevel=true,Visible=false,ZIndex=order,
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=MouseFilterEnum.Ignore};
        AddChild(art);
        return art;
    }

    private void BindOriginalHover(Wa2Button button)
    {
        button.ControllerHoverFeedback=on=>{
            if(on)_controllerHover=button;
            else if(_controllerHover==button)_controllerHover=null;
        };
        button.GuiInput+=input=>{
            if(input is not InputEventMouseMotion {Device:not -1} || _pointerHover==button)return;
            ClearOriginalHover();
            _pointerHover=button;
            button.TextureHover=button.ControllerHoverArtwork;
        };
        button.MouseExited+=()=>{if(_pointerHover==button)ClearOriginalHover();};
    }

    private void ClearOriginalHover()
    {
        if(_pointerHover==null)return;
        _pointerHover.TextureHover=_pointerHover.TextureNormal;
        _pointerHover=null;
    }

    public override void _Input(InputEvent input)
    {
        if(input is InputEventScreenTouch {Pressed:true})ClearOriginalHover();
    }

    public override void _Process(double delta)
    {
        if(_hoverCaption==null)return;
        bool active=IsVisibleInTree() && !_engine.Prefs.Placement.Editing && _footerOpacity>0 &&
            _engine.UiMgr.UiQueue.TryPeek(out var page) && page==_engine.AdvMain;
        bool controller=Wa2ControllerSettings.ControllerPresent;
        bool held=_heldButton!=null && Time.GetTicksMsec()-_heldSince>=120;
        var button=active?(controller?_controllerHover:held?_heldButton:_pointerHover):null;
        int index=button==null?-1:Array.IndexOf(_buttons,button);
        if(index<0 || button.Disabled || !button.IsVisibleInTree())button=null;
        if(button!=_originalHover)
        {
            bool previousQuick=_originalHover==QuickSave || _originalHover==QuickLoad;
            _originalHover=button;
            _hoverAge=0;
            if(button!=null && index<2 && !previousQuick)_quickPreview.Refresh(_engine);
        }
        _hoverCaption.Visible=button!=null;
        _quickPreview.Visible=_quickBadge.Visible=button!=null && index<2;
        if(button==null)return;

        // Keep the archive's trailing alignment and its separate quick-data badges.
        int row=index switch
        {
            6=>_engine.AutoMode?7:6,
            7=>_engine.SkipMode || _engine.Skipping?9:8,
            8=>10,
            _=>index
        };
        var captionRegion=_captionRegions[row];
        if(_hoverInk.Region!=captionRegion)_hoverInk.Region=captionRegion;
        _hoverAge+=(float)delta;
        float motion=_engine.UiMgr.MobileMotionEnabled?Mathf.SmoothStep(0,1,_hoverAge/.16f):1;
        float direction=_leftHanded?1:-1;
        var dock=GetGlobalRect();
        float x=_leftHanded?dock.Position.X+6:dock.End.X-captionRegion.Size.X-6;
        const float gap=5;
        float y=dock.Position.Y-gap-captionRegion.Size.Y;
        bool above=y>=_safe.Position.Y;
        if(!above)y=dock.End.Y+gap;
        _hoverCaption.Size=captionRegion.Size;
        _hoverCaption.Position=FitHoverPosition(new Vector2(x+direction*14*(1-motion),y),captionRegion.Size);
        _hoverCaption.Visible=y+captionRegion.Size.Y<=_safe.End.Y;
        _hoverCaption.Modulate=new Color(1,1,1,motion);
        if(index<2)
        {
            float duration=QuickCardFadeSeconds*_engine.UiMgr.MobileMotionScale;
            float quickMotion=_engine.UiMgr.MobileMotionEnabled?Mathf.SmoothStep(0,1,_hoverAge/duration):1;
            PlaceQuickHover(index,dock,_hoverCaption.GetGlobalRect(),above,quickMotion);
        }
    }

    private Vector2 FitHoverPosition(Vector2 position,Vector2 size) =>
        position.Clamp(_safe.Position,_safe.Position.Max(_safe.End-size));

    private void PlaceQuickHover(int index,Rect2 dock,Rect2 caption,bool captionAbove,float motion)
    {
        float width=Math.Min(_viewport.X>_viewport.Y?218:208,_safe.Size.X*.60f);
        float scale=width/312;
        float height=48*scale;
        float x=(_viewport.X-width)/2;
        const float rise=6,badgeDrop=8,gap=6;
        float badgeOffset=19*scale;
        float y=dock.Position.Y-height-gap;
        var motionBounds=new Rect2(x,y,width,height+rise);
        if(captionAbove && _hoverCaption.Visible && motionBounds.Intersects(caption))
            y=caption.Position.Y-height-rise-3;
        if(y-badgeOffset-badgeDrop<_safe.Position.Y)
        {
            float lowerEdge=!captionAbove && _hoverCaption.Visible?caption.End.Y:dock.End.Y;
            y=lowerEdge+badgeOffset+badgeDrop+gap;
        }
        _quickPreview.Visible=_quickBadge.Visible=y+height+rise<=_safe.End.Y;
        if(!_quickPreview.Visible)return;
        var size=new Vector2(width,height);
        var position=FitHoverPosition(new Vector2(x,y),size);
        _quickPreview.Size=size;
        _quickPreview.Position=position+new Vector2(0,rise*(1-motion));
        _quickPreview.Modulate=new Color(1,1,1,motion);
        _quickInk.Region=new Rect2(208,index*32,88,32);
        _quickBadge.Size=new Vector2(88,32)*scale;
        _quickBadge.Position=position+new Vector2(6*scale,-badgeOffset-badgeDrop*(1-motion));
        _quickBadge.Modulate=new Color(1,1,1,motion);
    }
}
