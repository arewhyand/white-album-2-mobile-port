using Godot;
using System;
using System.Collections.Generic;
[GlobalClass]
public partial class Wa2Button : TextureButton
{
	private const double TouchHoldCueDelaySeconds=.12;
	[Export]
	public AudioStream HoverStream;
	[Export]
	public AudioStream ClickStream;
	private Wa2EngineMain _engine;
	private bool _phonePressHeld;
	private bool _phoneGestureCuePlayed;
	private int _holdSoundRevision;
	internal Action<bool> ControllerHoverFeedback;
	internal Texture2D ControllerHoverArtwork;
	internal Texture2D ActiveControllerHover { get; private set; }
	private Texture2D _previousFocusArtwork;

	internal bool BeginControllerHover()
	{
		ControllerHoverFeedback?.Invoke(true);
		var artwork=ControllerHoverArtwork??TextureHover;
		if(!DifferentArtwork(artwork,TextureNormal))artwork=TextureFocused;
		if(!DifferentArtwork(artwork,TextureNormal))return ControllerHoverFeedback!=null;
		_previousFocusArtwork=TextureFocused;
		ActiveControllerHover=TextureFocused=artwork;
		return true;
	}

	internal void EndControllerHover()
	{
		ControllerHoverFeedback?.Invoke(false);
		if(ActiveControllerHover!=null && TextureFocused==ActiveControllerHover)
			TextureFocused=_previousFocusArtwork;
		ActiveControllerHover=_previousFocusArtwork=null;
	}

	private static bool DifferentArtwork(Texture2D artwork,Texture2D original) =>
		artwork!=null && artwork!=original &&
		!(artwork is AtlasTexture a && original is AtlasTexture b && a.Atlas==b.Atlas && a.Region==b.Region && a.Margin==b.Margin);

	// Apple port: touch targets are enlarged on iOS/iPadOS/visionOS without
	// changing artwork. Registered buttons let a margin yield to neighbours.
	private static bool TouchTargets => Wa2PhoneUi.IsNativeMobile ||
		(Wa2UiInspection.Enabled && Wa2UiInspection.Plan()["mobile"].AsBool());
	private static readonly HashSet<Wa2Button> Registered = new();
	public override void _EnterTree()
	{
		if (TouchTargets) Registered.Add(this);
	}
	public override void _ExitTree()
	{
		Registered.Remove(this);
	}
	public override void _Ready()
	{
		_engine=Wa2EngineMain.Engine;
		if(TouchTargets)
		{
			Pressed+=OnClick;
			ButtonDown+=BeginMobileHold;
			ButtonUp+=EndMobileHold;
		}
		else
		{
			ButtonDown+=OnClick;
			MouseEntered+=OnHover;
		}

	}
	private async void BeginMobileHold()
	{
		_phonePressHeld=true;
		_phoneGestureCuePlayed=false;
		int revision=++_holdSoundRevision;
		if(Wa2ControllerSettings.ActiveDevice.HasValue || !BelongsToActiveMenu())return;
		await ToSignal(GetTree().CreateTimer(TouchHoldCueDelaySeconds,ignoreTimeScale:true),SceneTreeTimer.SignalName.Timeout);
		if(GodotObject.IsInstanceValid(this) && !Wa2ControllerSettings.ActiveDevice.HasValue &&
		   revision==_holdSoundRevision && _phonePressHeld && !_phoneGestureCuePlayed &&
		   BelongsToActiveMenu() && _HasPoint(GetLocalMousePosition()))
			_phoneGestureCuePlayed=PlayHoverCue();
	}

	private void EndMobileHold()
	{
		_phonePressHeld=false;
		int revision=++_holdSoundRevision;
		// ButtonUp can precede Pressed on release. Keep the cue state through
		// both signals so a held press still activates without a second sound.
		Callable.From(()=>{
			if(GodotObject.IsInstanceValid(this) && revision==_holdSoundRevision)
				_phoneGestureCuePlayed=false;
		}).CallDeferred();
	}

	private bool BelongsToActiveMenu() => _engine?.UiMgr.UiQueue.TryPeek(out var menu)==true &&
		menu!=_engine.AdvMain && menu.IsAncestorOf(this);
	public override void _Notification(int what)
	{
		if(what==NotificationApplicationFocusOut || what==NotificationApplicationPaused ||
		   what==NotificationVisibilityChanged && !IsVisibleInTree())CancelHeldPhonePress();
	}
	internal void CancelHeldPhonePress()
	{
		if(!_phonePressHeld || Disabled)return;
		// Cancel BaseButton's held press without changing its selected state.
		// A release delivered after foregrounding must not activate this button.
		Disabled=true;
		if(_phonePressHeld)EmitSignal(BaseButton.SignalName.ButtonUp);
		Disabled=false;
	}
	public override bool _HasPoint(Vector2 point)
	{
		var own = new Wa2FocusRect(0, 0, Size.X, Size.Y);
		bool inside = Wa2TouchInput.Contains(own, point.X, point.Y);
		if (inside || !TouchTargets) return inside;
		if (!Wa2TouchInput.Contains(Wa2TouchInput.Expanded(own), point.X, point.Y)) return false;
		Vector2 global = GetGlobalTransform() * point;
		return Wa2TouchInput.Hit(ToRect(GetGlobalRect()), global.X, global.Y, Neighbours());
	}
	private IEnumerable<Wa2FocusRect> Neighbours()
	{
		foreach (Wa2Button button in Registered)
		{
			if (button == this || !GodotObject.IsInstanceValid(button) || !button.IsVisibleInTree() ||
				button.MouseFilter == MouseFilterEnum.Ignore) continue;
			yield return ToRect(button.GetGlobalRect());
		}
	}
	private static Wa2FocusRect ToRect(Rect2 rect) => new(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
	public void OnClick(){
		if(_engine==null)return;
		var stream=ClickStream??(Wa2ControllerSettings.ControllerPresent?Wa2Resource.GetSeStream(9212):null);
		if(stream==null)return;
		if(TouchTargets && !Wa2ControllerSettings.ActiveDevice.HasValue)
		{
			if(_phoneGestureCuePlayed)return;
			if(_phonePressHeld)_phoneGestureCuePlayed=true;
		}
		_engine.SoundMgr.PlayMenuCue(stream);
	}
	private void OnHover(){
		if(BelongsToActiveMenu())PlayHoverCue();
	}
	internal bool PlayHoverCue()
	{
		if(_engine==null || Disabled || !IsVisibleInTree())return false;
		var stream=HoverStream??Wa2Resource.GetSeStream(9211);
		if(stream==null)return false;
		_engine.SoundMgr.PlayMenuCue(stream);
		return true;
	}
}
