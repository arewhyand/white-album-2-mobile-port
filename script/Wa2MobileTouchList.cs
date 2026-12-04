// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;

// Shared drag arbitration for original menu buttons placed in a phone list.
// A swipe must not play the track or voice under the finger on release.
public partial class Wa2MobileTouchList : Node
{
    public ScrollContainer Scroll;
    public Control TouchSurface;
    public Action<float> Move;
    public Func<Wa2Button[]> Buttons;
    public Func<bool> Active;
    public Action<Wa2Button> LongPress;
    public Action PressCanceled;
    public Predicate<Wa2Button> CanLongPress;
    public bool Horizontal;
    public bool DimWhileDragging;
    private const ulong LongPressMilliseconds=550;
    private Vector2 _start;
    private ulong _pressTime;
    private Wa2Button _pressTarget;
    private Timer _holdTimer;
    private bool _ignoreFingerRelease,_ignoreMouseRelease;
    private bool _touch,_mouse,_drag;
    private Wa2Button[] _held;
    private bool[] _disabled;
    private Color[] _tints;
    private int _restoreSerial;
    private int _layoutSerial;
    private (Control item,float fraction)? _pendingLayoutAnchor,_restoredLayoutAnchor;
    private int _restoredOffset;
    public override void _Ready()
    {
        // Keep touch scrolling under this single ownership/cancellation guard,
        // including while a menu is fading. Child buttons and the separate
        // original scrollbar keep their own hit testing; wheel input is below.
        if(Scroll!=null)Scroll.MouseFilter=Control.MouseFilterEnum.Ignore;
        if(LongPress!=null)
        {
            _holdTimer=new Timer {OneShot=true,IgnoreTimeScale=true,WaitTime=LongPressMilliseconds/1000.0};
            AddChild(_holdTimer);
            _holdTimer.Timeout+=ShowHeldAction;
        }
    }
    public override void _Notification(int what)
    {
        if(what!=NotificationApplicationFocusOut && what!=NotificationApplicationPaused)return;
        PressCanceled?.Invoke();
        _ignoreFingerRelease=_ignoreMouseRelease=false;
        _holdTimer?.Stop();
        _touch=_mouse=_drag=false;
        _pressTarget=null;
        RestoreButtons();
    }
    internal void CancelGesture()
    {
        _holdTimer?.Stop();
        _touch=_mouse=_drag=false;
        _pressTarget=null;
        // Reflow runs outside the old gesture's input event. Restore now so
        // the controls are ready for the first press at their new positions.
        RestoreButtons(immediate:true);
    }
    private void HoldButtons()
    {
        // A new gesture can arrive before the previous release's deferred
        // restore. Keep the original states, and invalidate that older restore.
        _restoreSerial++;
        if(_held!=null)return;
        PressCanceled?.Invoke();
        _held=Buttons();_disabled=_held.Select(b=>b.Disabled).ToArray();
        if(DimWhileDragging)_tints=_held.Select(b=>b.Modulate).ToArray();
        for(int i=0;i<_held.Length;i++)
        {
            var button=_held[i];
            button.CancelHeldPhonePress();
            button.Disabled=true;
            if(_tints!=null)button.Modulate=_tints[i]*new Color(.63f,.63f,.63f,1);
        }
    }
    internal void SetScrollbarGrip(bool held)
    {
        if(held)HoldButtons();
        else RestoreButtons();
    }
    private void RestoreButtons(bool immediate=false)
    {
        var held=_held;var disabled=_disabled;var tints=_tints;
        if(held==null)return;
        int serial=++_restoreSerial;
        void Restore()
        {
            if(serial!=_restoreSerial)return;
            _held=null;_disabled=null;_tints=null;
            for(int i=0;i<held.Length;i++)if(IsInstanceValid(held[i]))
            {
                held[i].Disabled=disabled[i];
                if(tints!=null)held[i].Modulate=tints[i];
            }
        }
        if(immediate)Restore();
        else Callable.From(Restore).CallDeferred();
    }
    public void CancelLayoutRestore()
    {
        _layoutSerial++;
        _pendingLayoutAnchor=null;
        _restoredLayoutAnchor=null;
    }

    internal void ResetForReplacedContent()
    {
        CancelLayoutRestore();
        _touch=_mouse=_drag=false;
        _pressTarget=null;
        // The footer can survive a content rebuild while its rows are replaced.
        RestoreButtons(immediate:true);
    }

    internal (Control item,float fraction)? CaptureVerticalPosition(Control list,Predicate<Control> itemFilter=null)
    {
        int offset=Scroll.ScrollVertical;
        // Two columns can share a row and a shorter list can clamp its
        // offset. Keep the original item until the reader moves the list.
        var retained=_pendingLayoutAnchor ?? (offset==_restoredOffset?_restoredLayoutAnchor:null);
        if(retained is { } anchor && IsInstanceValid(anchor.item) && anchor.item.GetParent()==list && anchor.item.Visible && (itemFilter?.Invoke(anchor.item)??true))
            return anchor;
        if(offset==0)return null;
        var current=list.GetChildren().OfType<Control>()
            .FirstOrDefault(item=>item.Visible && item.Position.Y+item.Size.Y>offset && (itemFilter?.Invoke(item)??true));
        if(current==null || current.Size.Y<=0)return null;
        return (current,Mathf.Clamp((offset-current.Position.Y)/current.Size.Y,0,1));
    }

    internal async void RestoreVerticalPosition((Control item,float fraction)? position,Control reveal=null)
    {
        int serial=++_layoutSerial;
        _pendingLayoutAnchor=position;
        _restoredLayoutAnchor=null;
        if(position==null && reveal==null)return;
        var tree=GetTree();
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        if(serial!=_layoutSerial)return;
        _pendingLayoutAnchor=null;
        if(!IsInstanceValid(Scroll) || !Scroll.IsVisibleInTree())return;
        if(position is { } mark && IsInstanceValid(mark.item) && mark.item.Visible)
        {
            Scroll.ScrollVertical=Mathf.RoundToInt(mark.item.Position.Y+mark.fraction*mark.item.Size.Y);
            _restoredLayoutAnchor=mark;
        }
        int restored=Scroll.ScrollVertical;
        if(IsInstanceValid(reveal) && reveal.Visible)
        {
            int top=Mathf.FloorToInt(reveal.Position.Y);
            int bottom=Mathf.CeilToInt(reveal.Position.Y+reveal.Size.Y-Scroll.Size.Y);
            Scroll.ScrollVertical=Mathf.Clamp(restored,Math.Min(top,bottom),top);
        }
        if(Scroll.ScrollVertical!=restored)_restoredLayoutAnchor=null;
        _restoredOffset=Scroll.ScrollVertical;
    }
    public void PreserveVerticalPosition(Control list,Predicate<Control> itemFilter=null)
    {
        // Retain the reading position, then require a fresh gesture for the
        // new geometry. Late drags must not displace the restored row.
        CancelGesture();
        RestoreVerticalPosition(CaptureVerticalPosition(list,itemFilter));
    }
    public override void _Input(InputEvent input)
    {
        // The modal opens under the held finger. Do not deliver the rest
        // of that press to the dialog or to the original card.
        if(_ignoreFingerRelease && input is InputEventScreenTouch {Index:0} fingerUp)
        {
            _ignoreFingerRelease=false;
            if(!fingerUp.Pressed){GetViewport().SetInputAsHandled();return;}
        }
        if(_ignoreMouseRelease && input is InputEventMouseButton {ButtonIndex:MouseButton.Left} mouseUp)
        {
            _ignoreMouseRelease=false;
            if(!mouseUp.Pressed){GetViewport().SetInputAsHandled();return;}
        }
        var surface=TouchSurface??Scroll;
        if(surface==null || !surface.IsVisibleInTree() || !Active()){_touch=_mouse=_drag=false;_pressTarget=null;RestoreButtons();return;}
        if(input is InputEventMouseButton {Pressed:true} wheel && surface.GetGlobalRect().HasPoint(wheel.Position))
        {
            int direction=wheel.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelRight?1:
                wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelLeft?-1:0;
            if(direction!=0 && (Move!=null || Scroll!=null)){
                CancelLayoutRestore();
                float amount=direction*60;
                if(Move!=null)Move(amount);
                else if(Horizontal)Scroll.ScrollHorizontal+=(int)amount;else Scroll.ScrollVertical+=(int)amount;
                GetViewport().SetInputAsHandled();return;
            }
        }
        switch(input)
        {
            case InputEventScreenTouch { Index: not 0, Pressed:true } when _touch:
                HoldButtons();_drag=true;
                break;
            case InputEventScreenTouch { Index:0, Pressed:true } finger:
                _touch=surface.GetGlobalRect().HasPoint(finger.Position);
                _mouse=false;
                if(_touch)Begin(finger.Position);
                break;
            case InputEventScreenTouch { Index:0 } finger when _touch:
                _touch=false;
                End(finger.Position,finger.Canceled);
                break;
            case InputEventScreenDrag { Index:0 } drag when _touch:
                Drag(drag.Position,drag.Relative);
                break;
            case InputEventMouseButton { ButtonIndex:MouseButton.Left, Device:not -1 } mouse when !_touch:
                if(mouse.Pressed)
                {
                    _mouse=surface.GetGlobalRect().HasPoint(mouse.Position);
                    if(_mouse)Begin(mouse.Position);
                }
                else if(_mouse)
                {
                    _mouse=false;
                    End(mouse.Position,false);
                }
                break;
            case InputEventMouseMotion { Device:not -1 } motion when _mouse:
                Drag(motion.Position,motion.Relative);
                break;
        }
    }

    private void Begin(Vector2 position)
    {
        _start=position;_drag=false;
        _pressTarget=LongPress==null?null:Buttons().FirstOrDefault(button=>button.IsVisibleInTree() &&
            !button.Disabled && button.GetGlobalRect().HasPoint(position) && (CanLongPress?.Invoke(button)??true));
        _pressTime=Time.GetTicksMsec();
        if(_pressTarget!=null)_holdTimer.Start();
        CancelLayoutRestore();
    }

    private void ShowHeldAction()
    {
        var target=_pressTarget;
        if(!_drag && (_touch || _mouse) && Active() && IsInstanceValid(target) &&
            target.IsVisibleInTree() && !target.Disabled && (CanLongPress?.Invoke(target)??true))
        {
            _pressTarget=null;
            _ignoreFingerRelease=_touch;
            _ignoreMouseRelease=_mouse || _touch;
            _mouse=_touch=false;
            target.CancelHeldPhonePress();
            LongPress(target);
        }
    }

    private void End(Vector2 position,bool canceled)
    {
        _holdTimer?.Stop();
        var target=_pressTarget;_pressTarget=null;
        if(!_drag && !canceled && position.DistanceSquaredTo(_start)<=64)
        {
            if(!IsInstanceValid(target) || target.Disabled || Time.GetTicksMsec()-_pressTime<LongPressMilliseconds)return;
            target.CancelHeldPhonePress();
            GetViewport().SetInputAsHandled();
            LongPress?.Invoke(target);
            return;
        }
        HoldButtons();
        _drag=false;
        GetViewport().SetInputAsHandled();
        RestoreButtons();
    }

    private void Drag(Vector2 position,Vector2 delta)
    {
        if(!_drag && position.DistanceSquaredTo(_start)<=64)return;
        HoldButtons();_drag=true;
        float amount=-(Horizontal?delta.X:delta.Y);
        if(Move!=null)Move(amount);
        else if(Scroll!=null)
        {
            if(Horizontal)Scroll.ScrollHorizontal+=(int)amount;
            else Scroll.ScrollVertical+=(int)amount;
        }
        GetViewport().SetInputAsHandled();
    }
}
