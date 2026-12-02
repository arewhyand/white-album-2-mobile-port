using System.Collections.Generic;
using System.Linq;
using Godot;
public partial class CGModeMenu : BasePage
{
  [Export]
  public HBoxContainer Tabs;
  [Export]
  public GridContainer CGSlots;
  [Export]
  public CGViewer CGViewer;

  public List<int> CurCgList = new();
  public int _pageNum;
  public override void Open()
  {
    CGViewer.Close();
    _engine.SoundMgr.PlayBgm(41);
    base.Open();
    UpdatePage();
    Tabs.GetChild<Wa2Button>(_pageNum).GrabFocus();
  }
  public override void Close()
  {
    if (!CGViewer.Visible)
    {
      base.Close();
    }
    else
    {
      CGViewer.Close();
    }
  }
  public override void _Ready()
  {
    base._Ready();
    Tabs.GetChild<Wa2Button>(_pageNum).ButtonPressed = true;
    CurCgList.Clear();
    for (int i = 0; i < 12; i++)
    {
      int idx = i;
      CGSlots.GetChild<Wa2Button>(i).Pressed += () =>
      {
        if(!IsVisibleInTree() || AnimationPlayer.IsPlaying() || _engine.UiMgr.Transition.Busy ||
            _engine.UiMgr.UiQueue.Count==0 || _engine.UiMgr.UiQueue.Peek()!=this || CGViewer.Visible)return;
        bool flag = false;
        for (int k = 0; k < Wa2Def.CgSlot[idx + _pageNum * 12].Length; k++)
        {
          // GD.Print(_engine.GetCgFlag(Wa2Def.CgSlot[idx + _pageNum * 12][k]));
          if (_engine.GetCgFlag(Wa2Def.CgSlot[idx + _pageNum * 12][k]) == 1)
          {
            flag = true;
            CurCgList = Wa2Def.CgSlot[idx + _pageNum * 12].Where(id=>_engine.GetCgFlag(id)==1).ToList();
            break;
          }
        }
        if (flag)
        {
          CGViewer.Open(CurCgList);
        }

      };
    }
    for (int i = 0; i < 14; i++)
    {
      int idx = i;
      Tabs.GetChild<Wa2Button>(i).Pressed += () =>
      {
        if(!IsVisibleInTree() || AnimationPlayer.IsPlaying() || _engine.UiMgr.Transition.Busy || _engine.UiMgr.UiQueue.Count==0 ||
            _engine.UiMgr.UiQueue.Peek()!=this || CGViewer.Visible)return;
        if(GalleryLayout!=null && idx==_pageNum)return;
        _pageNum = idx;

        UpdatePage();
      };
    }
  }
  public void UpdatePage()

  {
    _pageNum=Mathf.Clamp(_pageNum,0,Tabs.GetChildCount()-1);
    GalleryLayout?.CancelHeldControls();
    if(GalleryLayout==null)Tabs.GetChild<Wa2Button>(_pageNum).ButtonPressed=true;
    for (int i = 0; i < 12; i++)
    {
      bool flag = false;
      Wa2Button cgBtn = CGSlots.GetChild<Wa2Button>(i);
      cgBtn.GetChild<TextureRect>(0).Texture = null;
      int[] slots = Wa2Def.CgSlot[i + _pageNum * 12];
      if(GalleryLayout!=null)cgBtn.Visible=slots.Length>0;
      if (slots.Length == 0)
      {
        cgBtn.Disabled = true;
        cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05903.png");
        continue;
      }
      for (int k = 0; k < slots.Length; k++)
      {
        if (_engine.GetCgFlag(slots[k]) == 1)
        {
          flag = true;
          break;
        }
      }
      if (flag)
      {
        cgBtn.Disabled = false;
        cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05903.png");
        cgBtn.GetChild<TextureRect>(0).Texture = Wa2Resource.GetTvImage(slots.First(id=>_engine.GetCgFlag(id)==1));
      }
      else
      {
        cgBtn.Disabled = true;
        if (_pageNum < 3)
        {
          cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05900.png");
        }
        else if (_pageNum < 10)
        {
          cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05901.png");
        }
        else
        {
          cgBtn.TextureNormal = ResourceLoader.Load<Texture2D>("res://assets/grp/sys_05902.png");
        }
      }
    }
    GalleryLayout?.SelectPage(_pageNum);
  }
  public override void OnCloseAnimationFinished()
  {
    base.OnCloseAnimationFinished();
    _engine.SoundMgr.PlayBgm(31);
    // CGViewer.Close();
  }
}
