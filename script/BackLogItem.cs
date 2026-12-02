using System.Collections.Generic;
using Godot;
public partial class BackLogItem : Control
{
  [Export]
  public Wa2Button VoiceBtn;
  [Export]
  public Wa2Label NmaeLabel;
  [Export]
  public Wa2Label TextLabel;
  public List<VoiceInfo> VoiceInfos;
  public Wa2EngineMain _engine;
  public override void _Ready()
  {
    _engine = Wa2EngineMain.Engine;
    VoiceBtn.ButtonDown += () => {
      if (!_engine.UiMgr.BackLogMenu.UsesSharedMobileLayout) OnViceoBtnDown();
    };
  }
  public void SetInfo(BacklogEntry e, string reachedText = null)
  {
    // GD.Print(e.Name);
    // GD.Print(e.Text);
    TextLabel.Segment = e.Segment;
    NmaeLabel.SetText(e.Name);
    TextLabel.SetText(reachedText ?? e.Text);
    
    VoiceInfos = e.VoiceInfos;
    if (VoiceInfos != null && VoiceInfos.Count > 0)
    {
      VoiceBtn.Show();
      var history = _engine.UiMgr.BackLogMenu;
      VoiceBtn.Disabled = history.UsesSharedMobileLayout
        ? !history.CanReplay(VoiceInfos)
        : !_engine.Prefs.CanPlayCharVoice(VoiceInfos[0].Chr);
    }
    else
    {
      VoiceBtn.Hide();
    }
  }
  public void OnViceoBtnDown()
  {
    if (VoiceInfos != null && VoiceInfos.Count > 0)
    {
      _engine.SoundMgr.PlayVoice(VoiceInfos[0].Label, VoiceInfos[0].Id, VoiceInfos[0].Chr, VoiceInfos[0].Volume, recordHistory:false);
    }
  }

}
