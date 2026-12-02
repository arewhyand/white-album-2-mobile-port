using Godot;
public partial class SceneReplayMenu : BasePage
{
  [Export]
  public HBoxContainer Tabs;
  [Export]
  public GridContainer SceneSlots;
  public int _pageNum = 0;
  private (Control item,float fraction)? _replayAnchor;
  private Rect2 _replayListBounds;
  private int _departedReplay;
  private bool _returningToReplay;
  public override void _Ready()
  {
    base._Ready();
    for (int i = 0; i < 2; i++)
    {
      int idx = i;
      Tabs.GetChild<Wa2Button>(i).Pressed += () =>
      {
        if(!IsVisibleInTree() || AnimationPlayer.IsPlaying() || _engine.UiMgr.Transition.Busy || _engine.UiMgr.UiQueue.Count==0 || _engine.UiMgr.UiQueue.Peek()!=this)return;
        if(GalleryLayout!=null && idx==_pageNum)return;
        _pageNum = idx;

        UpdatePage();
      };
    }
    for (int i = 0; i < 12; i++)
    {
      int idx = i;
      SceneSlots.GetChild<Wa2Button>(i).Pressed += () => OnSelectScene(idx + _pageNum*12+1);
    }
  }
  public override void OnCloseAnimationFinished()
  {
    base.OnCloseAnimationFinished();
    _engine.SoundMgr.PlayBgm(31);
  }
  public override void Open()
  {
    _engine.SoundMgr.PlayBgm(15);
    base.Open();
    _engine.ReplayMode = 0;
    UpdatePage();
    if (_returningToReplay && GalleryLayout != null)
    {
      // A tall grid may have needed no scroll. After rotating to a shorter
      // layout, the same offset can hide the scene the player just watched.
      var selected = GalleryLayout.ListLayout != _replayListBounds
        ? SceneSlots.GetChild<Control>((_departedReplay-1)%12) : null;
      GalleryLayout.RestoreScrollAnchor(_replayAnchor,selected);
    }
    _returningToReplay=false;
    _replayAnchor=null;
    _departedReplay=0;
  }
  internal void PrepareReplayReturn(int replay)
  {
    _pageNum=Mathf.Clamp((replay-1)/12,0,Tabs.GetChildCount()-1);
    _returningToReplay=_departedReplay==replay;
  }
  public async void OnSelectScene(int idx)
  {
    if(!IsVisibleInTree() || AnimationPlayer.IsPlaying() || _engine.UiMgr.UiQueue.Count==0 || _engine.UiMgr.UiQueue.Peek()!=this ||
        _engine.UiMgr.Transition.Busy || idx<1 || idx>Wa2Def.SceneSlots.Length || _engine.ReadSysFlag(Wa2Def.SceneSlots[idx-1].Item5)!=1)return;
    _departedReplay=idx;
    _replayAnchor=GalleryLayout?.CaptureScrollAnchor();
    _replayListBounds=GalleryLayout?.ListLayout??default;
    await _engine.UiMgr.Transition.Run(()=>{
      _engine.ReplayMode=idx;_engine.StartScript("9999");_engine.UiMgr.OpenGame();
    });
  }
  public void UpdatePage()

  {
    _pageNum=Mathf.Clamp(_pageNum,0,Tabs.GetChildCount()-1);
    GalleryLayout?.CancelHeldControls();
    if(GalleryLayout==null)Tabs.GetChild<Wa2Button>(_pageNum).ButtonPressed=true;
    for (int i = 0; i < 12; i++)
    {
      Wa2Button cgBtn = SceneSlots.GetChild<Wa2Button>(i);
      cgBtn.AccessibilityName=$"Scene {_pageNum*12+i+1}";
      cgBtn.GetChild<TextureRect>(0).Texture = null;
      (int, int, string, string, int) slot = Wa2Def.SceneSlots[i + _pageNum * 12];
      bool flag = _engine.ReadSysFlag(slot.Item5) == 1;
      if (flag)
      {
        cgBtn.Disabled = false;
        cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05903.png");
        cgBtn.GetChild<TextureRect>(0).Texture = Wa2Resource.GetTvImage(slot.Item1);
      }
      else
      {
        cgBtn.Disabled = true;
        if (slot.Item2 == 0)
        {
          cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05900.png");
        }
        else if (slot.Item2 == 1)
        {
          cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05901.png");
        }
        else if (slot.Item2 == 2)
        {
          cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05902.png");
        }
      }
    }
    GalleryLayout?.SelectPage(_pageNum);
  }
}
