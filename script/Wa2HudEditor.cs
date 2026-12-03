// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Collections.Generic;

public partial class Wa2PhoneUi
{
    private Wa2HudEditor _hudEditor;
    internal Wa2LayoutSample LayoutSample {get;private set;}
    internal Rect2 CastPlacementBand => LayoutSample?.CastBand??_stage?.CastPlacementBand??default;

    private void OpenHudEditor()
    {
        var game=Wa2EngineMain.Engine;
        if(_hudEditor!=null || game==null || SharedExtras==null)return;
        bool title=game.State==Wa2EngineMain.GameState.TITLE;
        if(!title && (game.State!=Wa2EngineMain.GameState.GAME || !game.UiMgr.UiQueue.Contains(game.AdvMain) || game.IsMovieActive))return;
        int readerZ=SharedReader.ZIndex,dockZ=SharedDock.ZIndex;
        if(title) {
            LayoutSample=new Wa2LayoutSample {Name="LayoutSample",TopLevel=true,ZIndex=7,MouseFilter=Control.MouseFilterEnum.Ignore};
            game.UiMgr.AddChild(LayoutSample);
            SharedReader.ZIndex=8;SharedDock.ZIndex=9;
        }
        bool wasExpanded=SharedDock?.DrawerExpanded==true;
        game.Prefs.Placement.Begin();
        SharedExtras.Hide();
        _hudEditor=new Wa2HudEditor { Name="ReadingLayoutEditor", TopLevel=true, ZIndex=100 };
        var editor=_hudEditor;
        game.UiMgr.AddChild(editor);
        editor.TreeExiting+=()=>{
            if(_hudEditor!=editor)return;
            game.Prefs.Placement.Finish(false);
            _hudEditor=null;
            LayoutSample=null;
        };
        editor.Initialize(this,game,save=>{
            game.Prefs.Placement.Finish(save);
            if(LayoutSample!=null){
                LayoutSample.Hide();LayoutSample.QueueFree();LayoutSample=null;
                SharedReader.ZIndex=readerZ;SharedDock.ZIndex=dockZ;
            }else SharedDock?.RestoreDrawerAfterEditing(wasExpanded);
            _hudEditor=null;
            editor.Hide();
            editor.QueueFree();
            SharedExtras.Show();
        });
        _hudEditor.Arrange(_screen,_safeArea,_stage?.Recomposed==true,game.BgInfo.Type!=1,SharedReader?.FullPage==true);
    }
}

public partial class Wa2HudEditor : Control
{
    private Wa2EngineMain _game;
    private Wa2PhoneUi _bridge;
    private Action<bool> _finish;
    private static readonly Color IdleControls = new(1,1,1,.82f);
    private static readonly Color DragControls = new(.86f,.88f,.89f,.25f);
    private Control _chrome,_toolbarIcon;
    private readonly Dictionary<string,Wa2Button> _controls=new();
    private string _group="dialogue";
    private bool _preview, _experimental, _layered, _book;
    private Rect2 _safe;
    private (bool Scene,bool Reader,bool Dock)? _availability;
    private int? _pointer,_second;
    private readonly HashSet<int> _captured=new();
    private int? _toolFinger;
    private Wa2Button _pressedTool;
    private Vector2 _toolPoint;
    private Vector2 _firstPoint,_secondPoint,_pinchCenter,_pinchAnchor;
    private float _pinchDistance;
    private bool _toolsBelow;
    private Vector2 _origin,_start,_factor;
    private Rect2 _initialRect;
    private bool _snap=true,_resize,_resetMenu;
    private enum Confirmation { None, Discard, Element, All }
    private Confirmation _pending;
    private bool _confirmed;
    private string _resetGroup;
    private Vector2 _resetView;
    private Vector2I _edges;
    private float? _guideX,_guideY;

    internal void Initialize(Wa2PhoneUi bridge,Wa2EngineMain game,Action<bool> finish)
    {
        _game=game;_bridge=bridge;_finish=finish;
        MouseFilter=MouseFilterEnum.Stop;
        _chrome=new Control {MouseFilter=MouseFilterEnum.Ignore,Modulate=IdleControls};AddChild(_chrome);
        foreach(string label in new[]{"Scene","Cast","Dialogue","Reader","Dock","Style","Preview","Edit","Reset","Element","All","Move","Size","Snap","Toolbar","Cancel","Apply"})
        {
            var button=new Wa2Button {Name=label, AccessibilityName=label, IgnoreTextureSize=true,
                ActionMode=BaseButton.ActionModeEnum.Release,FocusMode=FocusModeEnum.All};
            _chrome.AddChild(button);_controls.Add(label,button);
            bool target=label is "Scene" or "Cast" or "Dialogue" or "Reader" or "Dock";
            bool icon=label is "Move" or "Size" or "Preview" or "Apply" or "Cancel" or "Toolbar";
            var art=Wa2MobileSettingsButtonArt.AddCaption(button,label,15,26,target,label=="Toolbar"?18:icon?14:0);
            if(icon) {
                var glyph=new Control {MouseFilter=MouseFilterEnum.Ignore};
                art.AddChild(glyph);
                glyph.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
                glyph.Draw+=()=>DrawToolIcon(glyph,label);
                if(label=="Toolbar")_toolbarIcon=glyph;
            }
            button.Pressed+=()=>Command(label);
        }
    }
    private void DrawToolIcon(Control art,string command)
    {
        var origin=new Vector2(art.Size.X<80?6:8,art.Size.Y/2);
        var ink=new Color(.72f,.93f,.94f);
        void Line(int x,int y,int xx,int yy) =>
            art.DrawLine(origin+new Vector2(x,y),origin+new Vector2(xx,yy),ink,1.5f,true);
        switch(command){
            case "Move":
                Line(0,0,12,0);Line(6,-6,6,6);
                Line(0,0,2,-2);Line(0,0,2,2);Line(12,0,10,-2);Line(12,0,10,2);
                Line(6,-6,4,-4);Line(6,-6,8,-4);Line(6,6,4,4);Line(6,6,8,4);break;
            case "Size":
                Line(1,5,11,-5);Line(1,5,1,0);Line(1,5,6,5);Line(11,-5,6,-5);Line(11,-5,11,0);break;
            case "Preview":
                art.DrawPolyline(new[]{origin,origin+new Vector2(3,-3),origin+new Vector2(7,-4),origin+new Vector2(13,0),
                    origin+new Vector2(9,3),origin+new Vector2(6,4),origin},ink,1.3f,true);
                art.DrawCircle(origin+new Vector2(6,0),1.8f,ink);break;
            case "Toolbar":
                int d=_toolsBelow?-1:1;
                Line(1,-3*d,6,2*d);Line(6,2*d,11,-3*d);Line(1,d,6,6*d);Line(6,6*d,11,d);break;
            case "Cancel":Line(2,-4,10,4);Line(2,4,10,-4);break;
            case "Apply":Line(0,0,4,4);Line(4,4,12,-5);break;
        }
    }
    internal void Cancel() {
        if(_pending!=Confirmation.None)_game.UiMgr.UIConfirm.OnCancelBtnDown();
        else Command("Cancel");
    }
    public override void _ExitTree()
    {
        if (_pending != Confirmation.None) _game.UiMgr.UIConfirm.Closed -= FinishPrompt;
    }
    private void Ask(Confirmation kind,string message) {
        var prompt=_game.UiMgr.UIConfirm;
        if(prompt.Visible)return;
        _pending=kind;_confirmed=false;
        Hide();
        prompt.Closed+=FinishPrompt;
        _game.UiMgr.OpenConfirm(message,"",true,()=>_confirmed=true);
        prompt.ConfigureMobileViewport(Size,_safe);
    }
    private void FinishPrompt() {
        _game.UiMgr.UIConfirm.Closed-=FinishPrompt;
        var kind=_pending;_pending=Confirmation.None;
        if(_confirmed){
            if(kind==Confirmation.Discard){_finish(false);return;}
            if(kind==Confirmation.Element)_game.Prefs.Placement.ResetElement(_resetView,_resetGroup);
            if(kind==Confirmation.All)_game.Prefs.Placement.ResetAll();
            _resetMenu=false;
        }
        Show();StyleButtons();
    }
    private void Command(string label)
    {
        EndDrag();
        switch(label){
            case "Apply":_game.Prefs.Placement.Apply();break;
            case "Cancel":
                if(_resetMenu){_resetMenu=false;break;}
                if(!_game.Prefs.Placement.HasUnsavedChanges){_finish(false);return;}
                Ask(Confirmation.Discard,"Discard unsaved layout changes?");return;
            case "Preview":_game.Prefs.Placement.Previewing=_preview=true;break;
            case "Edit":_game.Prefs.Placement.Previewing=_preview=false;break;
            case "Style":_game.Prefs.Placement.PreviewDockStyle=((_game.Prefs.Placement.PreviewDockStyle??_game.Prefs.GetConfig("dock_style"))+1)%3;break;
            case "Toolbar":_toolsBelow=!_toolsBelow;_toolbarIcon.QueueRedraw();break;
            case "Move":_resize=false;break;
            case "Size":_resize=true;break;
            case "Snap":_snap=!_snap;break;
            case "Reset":_resetMenu=true;break;
            case "Element":
                _resetView=Size;_resetGroup=_group;
                Ask(Confirmation.Element,"Reset "+(_group=="cast"?"portraits":_group)+" in "+(Size.Y>Size.X?"portrait?":"landscape?"));return;
            case "All":Ask(Confirmation.All,"Reset all elements in both orientations?");return;
            case "Cast" when _bridge.LayoutSample!=null:_bridge.LayoutSample.PreviewPortraits=true;_group="cast";break;
            case "Scene" when _bridge.LayoutSample!=null:_bridge.LayoutSample.PreviewPortraits=false;_group="scene";break;
            default:_group=label.ToLowerInvariant();break;
        }
        StyleButtons();
    }
    internal void Arrange(Vector2 size,Rect2 safe,bool experimental,bool layered,bool book)
    {
        bool sceneAvailable=layered;
        var available=(sceneAvailable,_bridge.SharedReader?.IsVisibleInTree()==true,_bridge.SharedDock?.IsVisibleInTree()==true);
        if(Size==size && _safe==safe && _experimental==experimental && _layered==layered && _book==book && _availability==available){QueueRedraw();return;}
        _availability=available;EndDrag();
        Size=size; Position=Vector2.Zero;_safe=safe;
        _experimental=experimental;_layered=layered;_book=book;
        if(_group=="dialogue" && book)_group="reader";
        if(_group=="reader" && !book)_group="dialogue";
        if(_group=="scene" && experimental)_group="cast";
        if(_group=="cast" && !experimental)_group="scene";
        if((_group=="cast" || _group=="scene") && !SceneAvailable())_group=book?"reader":"dialogue";
        StyleButtons();
    }
    private bool SceneAvailable() => _availability?.Scene==true;
    private static readonly Color DisabledTint=new(.75f,.8f,.82f,.55f);
    private void UpdateApply()
    {
        var apply=_controls["Apply"];
        apply.Disabled=!_game.Prefs.Placement.HasUnsavedChanges;
        apply.Modulate=apply.Disabled?DisabledTint:Colors.White;
    }
    private void StyleButtons()
    {
        if(_controls.Count==0)return;
        foreach(var button in _controls.Values)button.Hide();
        _chrome.Modulate=IdleControls;
        float width=Math.Min(390,_safe.Size.X-12);
        float x=_safe.GetCenter().X-width/2;
        float top=_toolsBelow?_safe.End.Y-140:_safe.Position.Y;
        void Row(string[] labels,float y,int divideAt=-1){
            float gap=divideAt<0?0:width<330?6:10;
            float cell=(width-gap)/labels.Length;
            // Reserve space for the directional chevrons and the full two-word label.
            float toolbarExtra=labels[0]=="Toolbar"?Math.Max(0,Math.Min(112,width*.34f)-cell):0;
            float cursor=x;
            for(int i=0;i<labels.Length;i++){
                float column=cell+(i==0?toolbarExtra:-toolbarExtra/(labels.Length-1));
                if(i==divideAt)cursor+=gap;
                var b=_controls[labels[i]];b.Position=new Vector2(cursor,y);
                cursor+=column;
                b.Size=new Vector2(column-3,44);b.Show();
                b.Disabled=labels[i] switch {"Scene" or "Cast"=>!SceneAvailable(),"Reader" or "Dialogue"=>_availability?.Reader!=true,"Dock" or "Style"=>_availability?.Dock!=true,
                    "Element"=>!_game.Prefs.Placement.CanResetElement(Size,_group),"All"=>!_game.Prefs.Placement.CanResetAll,_=>false};
                b.Modulate=b.Disabled?DisabledTint:Colors.White;
                var art=b.GetChild<Wa2MobileSettingsButtonArt>(0);
                string caption=labels[i] switch {
                    "Toolbar"=>_toolsBelow?"Raise tools":"Lower tools",
                    "Size"=>"Resize", "Snap"=>_snap?"Snap On":"Snap Off",
                    "Reset"=>"Reset…", "Element"=>"Reset "+_group, "All"=>"Reset all…",
                    "Cast"=>"Portraits",_=>labels[i]};
                if(labels[i]!="Style")art.Caption.Text=labels[i] switch {
                    "Preview" when column<82=>"View",
                    _=>caption};
                b.AccessibilityName=caption;
                bool selected=_group==labels[i].ToLowerInvariant() || labels[i]=="Snap" && _snap || labels[i]=="Size" && _resize || labels[i]=="Move" && !_resize;
                art.Selected=selected;art.QueueRedraw();
            }
        }
        if(_preview){
            var edit=_controls["Edit"];edit.Position=new Vector2(_safe.End.X-76,_toolsBelow?_safe.End.Y-44:_safe.Position.Y);edit.Size=new Vector2(72,44);edit.Show();
        }else if(_resetMenu){
            Row(new[]{"Element","All","Cancel"},_toolsBelow?_safe.End.Y-44:_safe.Position.Y);
        }else{
            var targets=new List<string>{_experimental?"Cast":"Scene",_book?"Reader":"Dialogue","Dock"};
            if(_bridge.LayoutSample!=null && Size.Y>Size.X)targets.Insert(_experimental?0:1,_experimental?"Scene":"Cast");
            if(_group=="dock"){
                targets.Add("Style");
                var style=(Wa2DockStyle)(_game.Prefs.Placement.PreviewDockStyle??_game.Prefs.GetConfig("dock_style"));
                _controls["Style"].GetChild<Wa2MobileSettingsButtonArt>(0).Caption.Text=style.ToString();
            }
            Row(targets.ToArray(),top);
            Row(new[]{"Move","Size","Snap","Reset"},top+44,2);
            Row(new[]{"Toolbar","Preview","Cancel","Apply"},top+96,2);
            UpdateApply();
        }
        QueueRedraw();
    }
    private Rect2 TargetRect(string group) => group switch {
        "dock"=>_bridge.SharedDock.InputRect,
        "reader" or "dialogue"=>_bridge.SharedReader.InputRect,
        "cast"=>_bridge.CastPlacementBand,
        _=>_bridge.LayoutSample?.SceneFrame??new Rect2(_game.Position,_game.Size*_game.Scale)
    };
    private bool GroupVisible()=>_group switch {"scene" or "cast"=>SceneAvailable(),"dock"=>_availability?.Dock==true,_=>_availability?.Reader==true};
    public override void _Draw()
    {
        if(_game==null || _preview || _pending!=Confirmation.None || _resetMenu || !GroupVisible())return;
        Rect2 frame=TargetRect(_group).Intersection(_safe).Grow(-2);
        var guideColor=new Color(.65f,.96f,.99f,.75f);
        if(_guideX is float x)DrawLine(new Vector2(x,_safe.Position.Y),new Vector2(x,_safe.End.Y),guideColor);
        if(_guideY is float y)DrawLine(new Vector2(_safe.Position.X,y),new Vector2(_safe.End.X,y),guideColor);
        if(frame.HasArea())DrawRect(frame,new Color(.46f,.89f,.94f,.85f),false,2);
        if(_group=="reader"){
            var bounds=TargetRect(_group);
            foreach(int axis in new[]{0,1}){
                foreach(float side in new[]{bounds.Position[axis],bounds.End[axis]}){
                    var center=bounds.GetCenter();center[axis]=side;
                    var tick=axis==0?new Vector2(0,8):new Vector2(8,0);
                    if(_safe.HasPoint(center))DrawLine(center-tick,center+tick,guideColor,4);
                }
            }
        }
    }
    private void EndDrag()
    {
        _pointer=_second=_toolFinger=null;_edges=Vector2I.Zero;_guideX=_guideY=null;QueueRedraw();
        if(_chrome!=null)_chrome.Modulate=_pending!=Confirmation.None?Colors.White:IdleControls;
    }
    public override void _Notification(int what)
    {
        if(what==NotificationApplicationFocusOut || what==NotificationApplicationPaused){_captured.Clear();EndDrag();}
    }
    // All distances are in viewport points. Always measure from the original
    // press so a slow drag can leave a magnet without accumulating error.
    private float SnapAxis(int axis,float start,float length,bool resize,out float? guide,bool leading=false)
    {
        float nearest=7,correction=0;
        float? line=null;
        void Match(float edge,float target) {
            float delta=target-edge;
            if(Math.Abs(delta)>=nearest)return;
            nearest=Math.Abs(delta);correction=delta;line=target;
        }
        void Compare(Rect2 rect,bool neighbor) {
            float lo=rect.Position[axis],hi=rect.End[axis],mid=(lo+hi)/2;
            if(leading){
                Match(start,lo);Match(start,mid);
                if(neighbor)Match(start,hi+6);
                return;
            }
            Match(start+length,hi);
            if(resize)Match(start+length,mid);
            else {Match(start,lo);Match(start+length/2,mid);}
            if(neighbor){Match(start+length,lo-6);if(!resize)Match(start,hi+6);}
        }
        Compare(_safe,false);
        foreach(string other in new[]{_experimental?"cast":"scene",_book?"reader":"dialogue","dock"}){
            if(other==_group || (other is "cast" or "scene") && !SceneAvailable())continue;
            var rect=TargetRect(other);
            if(rect.HasArea())Compare(rect,true);
        }
        guide=line;return correction;
    }
    private void ReadPlacement()
    {
        _start=_game.Prefs.Placement.Offset(Size,_group);
        _factor=_game.Prefs.Placement.Factor(Size,_group);
        _initialRect=TargetRect(_group);
    }
    private void StartDrag(int id,Vector2 at)
    {
        ReadPlacement();
        _pointer=id;_firstPoint=_origin=at;
        _edges=Vector2I.Zero;
        if(_group=="reader" && _initialRect.Grow(18).HasPoint(at)){
            for(int axis=0;axis<2;axis++){
                float near=Math.Abs(at[axis]-_initialRect.Position[axis]);
                float far=Math.Abs(at[axis]-_initialRect.End[axis]);
                if(Math.Min(near,far)<=18)_edges[axis]=near<far?-1:1;
            }
        }
    }
    private void BeginPinch(int id,Vector2 at)
    {
        ReadPlacement();
        _edges=Vector2I.Zero;_second=id;_secondPoint=at;
        _pinchCenter=(_firstPoint+at)/2;
        _pinchDistance=_firstPoint.DistanceTo(at);
        _pinchAnchor=((_pinchCenter-_initialRect.Position)/_initialRect.Size).Clamp(Vector2.Zero,Vector2.One);
        _guideX=_guideY=null;
        _chrome.Modulate=DragControls;
        QueueRedraw();
    }
    private void Pinch()
    {
        float distance=_firstPoint.DistanceTo(_secondPoint);
        if(_pinchDistance<4) {
            if(distance>=4)BeginPinch(_second.Value,_secondPoint);
            return;
        }
        var placement=_game.Prefs.Placement;
        // Clamp the ratio once to preserve a previously customized aspect ratio.
        float ratio=Math.Clamp(distance/_pinchDistance,
            Wa2HudPlacement.MinScale/Math.Min(_factor.X,_factor.Y),
            Wa2HudPlacement.MaxScale/Math.Max(_factor.X,_factor.Y));
        var center=(_firstPoint+_secondPoint)/2;
        placement.Resize(Size,_group,_factor*ratio);
        placement.Move(Size,_group,_start+center-_pinchCenter+_initialRect.Size*(1-ratio)*_pinchAnchor);
        UpdateApply();
        QueueRedraw();
    }
    private Wa2Button ToolAt(Vector2 point)
    {
        foreach(var button in _controls.Values)
            if(button.Visible && button.GetGlobalRect().HasPoint(point))return button;
        return null;
    }
    public override void _Input(InputEvent input)
    {
        if(_game==null || !IsVisibleInTree() || _preview || _resetMenu || _pending!=Confirmation.None)return;
        if(input is InputEventScreenTouch touch){
            if(touch.Pressed && !touch.Canceled){
                if(_captured.Count==0){
                    if(!GroupVisible())return;
                    if(_toolFinger is int first && first!=touch.Index){
                        _pressedTool.CancelHeldPhonePress();
                        StartDrag(first,_toolPoint);
                        _captured.Add(first);
                        _toolFinger=null;
                        BeginPinch(touch.Index,touch.Position);
                    }else if(ToolAt(touch.Position) is Wa2Button tool){
                        _toolFinger=touch.Index;_toolPoint=touch.Position;_pressedTool=tool;
                        return;
                    }else StartDrag(touch.Index,touch.Position);
                }else if(_pointer.HasValue && !_second.HasValue && touch.Index!=_pointer)
                    BeginPinch(touch.Index,touch.Position);
                _captured.Add(touch.Index);
            }else{
                if(touch.Index==_toolFinger)_toolFinger=null;
                if(!_captured.Remove(touch.Index))return;
                if(touch.Index==_pointer || touch.Index==_second)EndDrag();
            }
        }else if(input is InputEventScreenDrag toolDrag && toolDrag.Index==_toolFinger){
            _toolPoint=toolDrag.Position;
            return;
        }else if(input is InputEventScreenDrag drag && _captured.Contains(drag.Index)){
            if(drag.Index==_pointer)_firstPoint=drag.Position;
            else if(drag.Index==_second)_secondPoint=drag.Position;
            if(_second.HasValue && (drag.Index==_pointer || drag.Index==_second))Pinch();
            else if(drag.Index==_pointer)Drag(drag.Index,drag.Position);
        }else return;
        // Claim subsequent contacts before buttons see them, even when the
        // second finger lands on Apply or crosses a toolbar during a pinch.
        GetViewport().SetInputAsHandled();
    }
    private void ResizeEdges(Vector2 delta)
    {
        var original=_bridge.SharedReader.DefaultFrame;
        var position=_initialRect.Position;
        var extent=_initialRect.Size;
        _guideX=_guideY=null;
        for(int axis=0;axis<2;axis++){
            int side=_edges[axis];
            if(side==0)continue;
            bool leading=side<0;
            float edge=(leading?_initialRect.Position[axis]:_initialRect.End[axis])+delta[axis];
            float anchor=leading?_initialRect.End[axis]:_initialRect.Position[axis];
            float? guide=null;
            if(_snap)edge+=SnapAxis(axis,edge,0,true,out guide,leading);
            extent[axis]=Mathf.Clamp((edge-anchor)*side,original.Size[axis]*Wa2HudPlacement.MinScale,
                original.Size[axis]*Wa2HudPlacement.MaxScale);
            if(leading)position[axis]=anchor-extent[axis];
            if(Mathf.IsEqualApprox(edge,anchor+side*extent[axis])){
                if(axis==0)_guideX=guide;else _guideY=guide;
            }
        }
        _game.Prefs.Placement.Resize(Size,_group,extent/original.Size);
        _game.Prefs.Placement.Move(Size,_group,position-original.Position);
        UpdateApply();
        QueueRedraw();
    }
    private void Drag(int id,Vector2 point){
        if(_pointer!=id)return;
        if(_chrome.Modulate!=DragControls)_chrome.Modulate=DragControls;
        var delta=point-_origin;
        if(_edges!=Vector2I.Zero){ResizeEdges(delta);return;}
        var rect=_initialRect;
        if(_resize)rect.Size=(rect.Size+delta).Max(new Vector2(1,1));
        else rect.Position+=delta;
        var correction=Vector2.Zero;
        if(_snap){
            correction.X=SnapAxis(0,rect.Position.X,rect.Size.X,_resize,out _guideX);
            correction.Y=SnapAxis(1,rect.Position.Y,rect.Size.Y,_resize,out _guideY);
        }
        if(_resize){
            var scale=_factor*(rect.Size+correction)/_initialRect.Size;
            if(_group is "scene" or "cast" or "dock"){
                bool horizontal=Math.Abs(delta.X/_initialRect.Size.X)>=Math.Abs(delta.Y/_initialRect.Size.Y);
                scale=Vector2.One*(horizontal?scale.X:scale.Y);
                if(horizontal)_guideY=null;else _guideX=null;
            }
            _game.Prefs.Placement.Resize(Size,_group,scale);
        }else _game.Prefs.Placement.Move(Size,_group,_start+delta+correction);
        UpdateApply();
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent e)
    {
        if(_game==null)return;
        if(_pending!=Confirmation.None || _resetMenu){AcceptEvent();return;}
        if(_preview){
            if(e is InputEventScreenTouch {Pressed:false,Canceled:false} touch)_bridge.SharedDock.TogglePreviewDrawer(touch.Position);
            else if(e is InputEventMouseButton {Pressed:false,ButtonIndex:MouseButton.Left} mouse && mouse.Device!=-1)
                _bridge.SharedDock.TogglePreviewDrawer(mouse.Position);
            AcceptEvent();return;
        }
        switch(e){
            case InputEventMouseButton m when m.Device!=-1 && m.ButtonIndex==MouseButton.Left:
                if(m.Pressed && _pointer==null && !_resetMenu && GroupVisible())StartDrag(-1,m.Position);
                else if(!m.Pressed && _pointer==-1)EndDrag();
                break;
            case InputEventMouseMotion m when m.Device!=-1 && (m.ButtonMask&MouseButtonMask.Left)!=0:Drag(-1,m.Position);break;
            default:return;
        }
        AcceptEvent();
    }
}

// The title preview owns its textures and geometry. It never opens a script or writes to the live scene.
internal partial class Wa2LayoutSample : Control
{
    internal bool? PreviewPortraits {get;set;}
    internal Rect2 SceneFrame {get;private set;}
    internal Rect2 CastBand {get;private set;}
    private Texture2D _background;
    private readonly Texture2D[] _portraits=new Texture2D[2];
    private bool _composed,_showCast;
    private float _shade;
    public override void _Ready()
    {
        _background=Wa2Resource.GetTgaImage("b102210.tga");
        _portraits[0]=Wa2Resource.GetTgaImage("kaz001101.tga");
        _portraits[1]=Wa2Resource.GetTgaImage("set001102.tga");
    }
    internal void Arrange(Wa2EngineMain game,Vector2 size,Rect2 safe,Rect2 art,bool composed)
    {
        var prefs=game.Prefs;
        bool portrait=size.Y>size.X;
        art.Position+=new Vector2(0,Wa2PhoneOptions.PortraitOffset(prefs,"portrait_scene_y",portrait,44));
        var scene=composed?new Rect2(Vector2.Zero,size):prefs.Placement.Transform(art,safe,size,"scene");
        float top=Math.Max(safe.Position.Y+12,size.Y*.15f);
        float offset=Wa2PhoneOptions.PortraitOffset(prefs,"portrait_scene_y",portrait,44,"cast");
        var band=composed?prefs.Placement.Transform(new Rect2(0,top+offset,size.X,Math.Max(1,size.Y*.68f-top)),safe,size,"cast"):scene;
        bool show=prefs.GetConfig("hide_character_portraits")==0;
        float shade=game.Prefs.GetConfig("background_dim");
        if(Size==size && scene==SceneFrame && band==CastBand && _composed==composed && _showCast==show && _shade==shade)return;
        Size=size;SceneFrame=scene;CastBand=band;_composed=composed;_showCast=show;_shade=shade;QueueRedraw();
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color(.07f,.1f,.13f));
        if(_background!=null && SceneFrame.HasArea()){
            var tex=_background.GetSize();
            float zoom=Math.Max(SceneFrame.Size.X/tex.X,SceneFrame.Size.Y/tex.Y);
            var region=SceneFrame.Size/zoom;
            DrawTextureRectRegion(_background,SceneFrame,new Rect2((tex-region)/2,region));
        }
        for(int i=0;_showCast && i<_portraits.Length;i++){
            var pose=_portraits[i];
            if(pose==null || !CastBand.HasArea())continue;
            var ink=pose.GetMeta("wa2_ink",new Rect2(Vector2.Zero,pose.GetSize())).AsRect2();
            if(!ink.HasArea())continue;
            float zoom=Math.Min(CastBand.Size.Y/ink.Size.Y,CastBand.Size.X*(_composed?.68f:.50f)/ink.Size.X);
            var extent=ink.Size*zoom;
            float center=CastBand.Position.X+CastBand.Size.X*(i==0?.33f:.67f);
            var bounds=new Rect2(center-extent.X/2,CastBand.End.Y-extent.Y,extent.X,extent.Y);
            if(!_composed){DrawTextureRectRegion(pose,bounds,ink);continue;}
            // Match the soft ends of the gameplay portrait band.
            float upper=Math.Min(extent.Y*.25f,Math.Clamp(Size.Y*.023f,10,24));
            float lower=Math.Min(extent.Y*.35f,Math.Clamp(Size.Y*.065f,26,58));
            float[] heights={0,upper,extent.Y-lower,extent.Y};
            for(int strip=0;strip<3;strip++){
                float y0=heights[strip],y1=heights[strip+1];
                var a=bounds.Position+new Vector2(0,y0);var b=bounds.Position+new Vector2(extent.X,y1);
                var uv0=(ink.Position+new Vector2(0,y0/zoom))/pose.GetSize();
                var uv1=(ink.Position+new Vector2(ink.Size.X,y1/zoom))/pose.GetSize();
                var c0=new Color(1,1,1,strip==0?0:1);var c1=new Color(1,1,1,strip==2?0:1);
                DrawPolygon(new[]{a,new Vector2(b.X,a.Y),b,new Vector2(a.X,b.Y)},new[]{c0,c0,c1,c1},
                    new[]{uv0,new Vector2(uv1.X,uv0.Y),uv1,new Vector2(uv0.X,uv1.Y)},pose);
            }
        }
        if(_shade>0)DrawRect(SceneFrame,new Color(0,0,0,Mathf.Clamp(_shade*.15f,0,.45f)));
    }
}
