// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;

// Special Contents radio dramas are separate BGM chapter files, not VM scripts.
public partial class Wa2DramaPlayer : Control
{
    private readonly List<(int Id, int Chapter, string File)> _chapters = new();
    private readonly Wa2Audio _audio = new() { Name = "DramaAudio", Bus = "BGM" };
    private Label _dialogue, _lyrics, _status;
    private MarginContainer _margin;
    private BoxContainer _body;
    private ScrollContainer _scroll;
    private VBoxContainer _chapterButtons,_captions,_playback;
    private Wa2MobileTouchList _touchList;
    private Wa2MobileBacklogTrack _track;
    private Wa2Button _pause, _restart, _next;
    private Wa2MobileSettingsButtonArt _pauseArt;
    private Tween _fade;
    private Vector2 _viewport;
    private Rect2 _safe;
    private Wa2EngineMain _game;
    private int _current = -1;
    public int Collection { get; init; } = 80;
    private Wa2Button _previous;
    private HSlider _seek;
    private Label _clock;
    private TextureRect _cover;
    private bool _scrubbing;
    private float? _pausedPosition;
    public double PlaybackPosition=>_pausedPosition??_audio.GetPlaybackPosition();
    private double _tick;
    private int _lastSavedSecond = -1;
    private byte[] _audioHash;
    private string PositionPath => ProjectSettings.GlobalizePath(_game.SavPath+$"drama-{Collection}.position");
    public int CurrentChapter=>_current;
    private static string Local(string english,string japanese)=>Wa2GameData.Current.Language=="ja"?japanese:english;
    private static string ChapterLabel(int chapter)=>Local($"Chapter {chapter+1}",$"第{chapter+1}章");
    public Rect2 ChapterBounds=>_scroll.GetGlobalRect();
    public bool Transitioning=>IsInstanceValid(_fade) && _fade.IsRunning();

    public static bool HasAvailableAudio()=>FindChapters().Any();
    public static bool HasAvailableAudio(int id)=>FindChapters().Any(chapter=>chapter.Id==id);
    private static IEnumerable<(int Id,int Chapter,string File)> FindChapters()
    {
        for(int id=80;id<=85;id++)
            for(int chapter=0;chapter<26;chapter++)
            {
                string file=$"bgm_{id:D3}_{(char)('a'+chapter)}.ogg";
                if(chapter==0 && Wa2Resource.FileDic.ContainsKey($"bgm_{id:D3}.ogg"))file=$"bgm_{id:D3}.ogg";
                if(!Wa2Resource.FileDic.ContainsKey(file))continue;
                yield return (id,chapter,file);
            }
    }

    public override void _Ready()
    {
        Name = "DramaPlayer";
        _game=Wa2EngineMain.Engine;
        Theme = new Theme { DefaultFont=Wa2EditionTypeface.Current };
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var street=Wa2SpecialMenu.Artwork(this,Wa2Resource.GetTgaImage("t0000.tga"),TextureRect.StretchModeEnum.KeepAspectCovered);
        street.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade=new ColorRect {Color=new Color(.025f,.045f,.065f,.82f),MouseFilter=MouseFilterEnum.Ignore};
        AddChild(shade);shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _margin=new MarginContainer();AddChild(_margin);_margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        SetMargin("left",24);SetMargin("top",24);SetMargin("right",24);SetMargin("bottom",24);
        var column=new VBoxContainer();_margin.AddChild(column);
        var header=Wa2SpecialMenu.Artwork(column,Wa2SpecialMenu.Region(Wa2Resource.GetTgaImage("t0201.tga"),120,288,40));
        header.CustomMinimumSize=new Vector2(0,40);
        _body=new BoxContainer {SizeFlagsVertical=SizeFlags.ExpandFill};column.AddChild(_body);
        _body.AddThemeConstantOverride("separation",12);
        _scroll=new ScrollContainer {Name="DramaChapters",SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,VerticalScrollMode=ScrollContainer.ScrollMode.ShowNever};
        var library=new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill, SizeFlagsVertical=SizeFlags.ExpandFill };
        _body.AddChild(library);
        var cover=Wa2Resource.GetTgaImage($"vd{Collection-79:D2}.tga");
        _cover=Wa2SpecialMenu.Artwork(library,CenterArtwork(cover,new Rect2I(Vector2I.Zero,(Vector2I)cover.GetSize())));
        _cover.Name="Cover";
        var titles=Wa2GameData.Current.Language=="ja"?Wa2Resource.GetTgaImage("vd_title.tga"):null;
        if(titles!=null)
        {
            int rowHeight=titles.GetHeight()/6;
            var row=new Rect2I(0,(Collection-80)*rowHeight,titles.GetWidth(),rowHeight);
            var title=Wa2SpecialMenu.Artwork(library,CenterArtwork(titles,row));
            title.CustomMinimumSize=new Vector2(0,28);
        }
        else
        {
            var title=Caption();
            title.Text=Wa2SpecialMenu.DramaTitle(Collection);
            library.AddChild(title);
        }
        var chapterPane=new HBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill};
        library.AddChild(chapterPane);
        var leftGutter=new Control {CustomMinimumSize=new Vector2(44,0),MouseFilter=MouseFilterEnum.Ignore};
        chapterPane.AddChild(leftGutter);
        chapterPane.AddChild(_scroll);
        _chapterButtons=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};_scroll.AddChild(_chapterButtons);
        var glows=Wa2Resource.GetTgaImage("t0101.tga");var sound=Wa2Resource.GetSeStream(9212);
        Wa2Button Button(Container parent,string title,Action action,string name)=>
            Wa2SpecialMenu.AddContentButton(parent,glows,sound,title,name,()=>{if(CanInteract())action();});
        _chapters.AddRange(FindChapters().Where(c=>c.Id==Collection));
        var selection=new ButtonGroup();
        for(int i=0;i<_chapters.Count;i++)
        {
            int index=i;
            var (id,chapter,_)=_chapters[i];
            var button=Button(_chapterButtons,ChapterLabel(chapter),()=>PlayChapter(index),$"Drama{id}Chapter{chapter}");
            button.ToggleMode=true;button.ButtonGroup=selection;
        }
        _track=new Wa2MobileBacklogTrack {Bar=_scroll.GetVScrollBar(),Atlas=Wa2Resource.GetTgaImage("sys_00030.tga"),
            CustomMinimumSize=new Vector2(44,0),Active=CanInteract};
        chapterPane.AddChild(_track);
        void AlignChapters()
        {
            bool scrolling=_track.Bar.MaxValue>_track.Bar.Page+1;
            leftGutter.Visible=_track.Visible=scrolling;
            _track.QueueRedraw();
        }
        _track.Bar.Changed+=AlignChapters;
        _track.Bar.ValueChanged+=_=>_track.QueueRedraw();
        AlignChapters();
        _touchList=new Wa2MobileTouchList {Scroll=_scroll,Buttons=()=>_chapterButtons.GetChildren().OfType<Wa2Button>().ToArray(),Active=CanInteract};
        AddChild(_touchList);_track.UserInteraction=_touchList.CancelLayoutRestore;
        _playback=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill,Alignment=BoxContainer.AlignmentMode.Center};
        _body.AddChild(_playback);
        _captions = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Alignment = BoxContainer.AlignmentMode.Center };
        _captions.AddThemeConstantOverride("separation", 12); _playback.AddChild(_captions);
        _status = Caption(); _captions.AddChild(_status);
        _status.Text=Local("Select a chapter","章を選択してください");
        _dialogue = Caption(); _dialogue.Name = "DramaCaption"; _captions.AddChild(_dialogue);_dialogue.Hide();
        _lyrics = Caption(); _lyrics.Name = "SongCaption"; _lyrics.AddThemeColorOverride("font_color", new Color(0.4f, 0.8f, 1)); _captions.AddChild(_lyrics);_lyrics.Hide();
        _clock=Caption(); _clock.Name="PlaybackTime"; _playback.AddChild(_clock);
        _seek=new HSlider { Name="Seek", AccessibilityName=Local("Playback position","再生位置"), Step=.25,
            CustomMinimumSize=new Vector2(0,44), SizeFlagsHorizontal=SizeFlags.ExpandFill, Editable=false };
        _playback.AddChild(_seek);
        StyleBoxFlat Rail(Color color)=>new() { BgColor=color,ContentMarginTop=2,ContentMarginBottom=2 };
        _seek.AddThemeStyleboxOverride("slider",Rail(new Color(.065f,.22f,.25f)));
        _seek.AddThemeStyleboxOverride("grabber_area",Rail(new Color(.31f,.78f,.81f)));
        _seek.AddThemeStyleboxOverride("grabber_area_highlight",Rail(new Color(.65f,.93f,.94f)));
        _seek.DragStarted+=()=>_scrubbing=true;
        _seek.DragEnded+=changed=>{_scrubbing=false; if(changed)SeekTo(_seek.Value);};
        _seek.ValueChanged+=value=>{if(!_scrubbing)SeekTo(value);};
        var controls = new HBoxContainer(); _playback.AddChild(controls);
        Wa2Button Transport(string name,string title,Action action)
        {
            var button=new Wa2Button {Name=name,AccessibilityName=title,IgnoreTextureSize=true,ClickStream=sound,
                SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(44,44),ActionMode=BaseButton.ActionModeEnum.Release};
            controls.AddChild(button);
            var art=Wa2MobileSettingsButtonArt.AddCaption(button,title,fontSize:17,plateHeight:28);
            art.Caption.Typeface=Wa2EditionTypeface.Current;
            art.Caption.TextureFilter=TextureFilterEnum.Linear;
            button.Pressed+=()=>{if(CanInteract())action();};
            return button;
        }
        _previous=Transport("PreviousDrama",Local("Previous","前へ"),()=>PlayChapter(_current-1));
        _pause=Transport("PauseDrama",Local("Pause","一時停止"),TogglePause);
        _pauseArt=_pause.GetChild<Wa2MobileSettingsButtonArt>(0);
        _restart=Transport("RestartDrama",Local("Restart","最初から"),()=>PlayChapter(_current));
        _next=Transport("NextDrama",Local("Next","次へ"),PlayNext);
        Transport("BackDrama",Local("Back","戻る"),Close);
        _cover.CustomMinimumSize=new Vector2(0,128);
        AddChild(_audio); _audio.Finished += OnAudioFinished;
        RefreshTransport();UpdateCaptionSpace();
        VisibilityChanged+=()=>{
            if(IsVisibleInTree())return;
            _fade?.Kill();_fade=null;
            SavePosition();
            StopPlayback();
        };
        Hide();
    }

    // Some source cells have uneven transparent margins. Center the visible
    // illustration and title while retaining every painted pixel and its aspect.
    private static Texture2D CenterArtwork(Texture2D atlas,Rect2I cell)
    {
        using var image=atlas.GetImage();
        using var content=image.GetRegion(cell);
        var ink=content.GetUsedRect();
        if(!ink.HasArea())return new AtlasTexture {Atlas=atlas,Region=cell};
        return new AtlasTexture {Atlas=atlas,Region=new Rect2I(cell.Position+ink.Position,ink.Size)};
    }

    private static Label Caption()
    {
        var label=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,SizeFlagsHorizontal=SizeFlags.ExpandFill,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        label.AddThemeFontOverride("font",Wa2EditionTypeface.Current);
        label.AddThemeFontSizeOverride("font_size",18);
        label.TextureFilter=TextureFilterEnum.Linear;
        return label;
    }

    private void SetMargin(string edge,float value)=>_margin.AddThemeConstantOverride("margin_"+edge,(int)value);
    public void ConfigureMobileViewport(Vector2 viewport,Rect2 safe)
    {
        if(_viewport==viewport && _safe==safe)return;
        _touchList.PreserveVerticalPosition(_chapterButtons);
        _track.ReleaseGrip();
        foreach(var button in FindChildren("*","TextureButton",true,false).OfType<Wa2Button>())button.CancelHeldPhonePress();
        _viewport=viewport;_safe=safe;
        _body.Vertical=viewport.Y>viewport.X;
        _cover.CustomMinimumSize=new Vector2(0,Math.Clamp(safe.Size.Y*(_body.Vertical?.18f:.24f),48,168));
        UpdateCaptionSpace();
        SetMargin("left",safe.Position.X+12);SetMargin("top",safe.Position.Y+8);
        SetMargin("right",viewport.X-safe.End.X+12);SetMargin("bottom",viewport.Y-safe.End.Y+8);
        TopLevel=true;SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);Position=Vector2.Zero;Size=viewport;
    }
    private void UpdateCaptionSpace()
    {
        // Keep a short, stable portrait band even between timed cues. The
        // chapter list takes the other space. Landscape has a separate pane.
        bool hasCues=_dialogue.Visible || _lyrics.Visible;
        _playback.SizeFlagsVertical=_body.Vertical?SizeFlags.Fill:SizeFlags.ExpandFill;
        _captions.SizeFlagsVertical=!_body.Vertical && hasCues?SizeFlags.ExpandFill:SizeFlags.Fill;
        _dialogue.CustomMinimumSize=new Vector2(0,_body.Vertical && _dialogue.Visible?96:0);
        _lyrics.CustomMinimumSize=new Vector2(0,_body.Vertical && _lyrics.Visible?48:0);
    }
    private bool IsActivePage()=>IsVisibleInTree() && _game.UiMgr.UiQueue.TryPeek(out var top) && top==this;
    private bool CanInteract()=>IsActivePage() && !Transitioning && !_game.UiMgr.Transition.Busy;
    private void FadeTo(float alpha,Action complete=null)
    {
        var ui=_game.UiMgr;
        if(_viewport.X<=0 || !ui.MobileMotionEnabled){Modulate=new Color(1,1,1,alpha);complete?.Invoke();return;}
        var buttons=FindChildren("*","TextureButton",true,false).OfType<Wa2Button>().ToArray();
        foreach(var button in buttons){button.CancelHeldPhonePress();button.MouseFilter=MouseFilterEnum.Ignore;}
        _fade=CreateTween();
        _fade.TweenProperty(this,"modulate:a",alpha,.3*ui.MobileMotionScale);
        _fade.TweenCallback(Callable.From(()=>{
            _fade=null;
            foreach(var button in buttons)button.MouseFilter=MouseFilterEnum.Stop;
            complete?.Invoke();
        }));
    }
    public void Open()
    {
        _game.SoundMgr.StopAll();
        _game.UiMgr.UiQueue.Push(this);
        Modulate=Colors.Transparent;
        Show();
        FadeTo(1,RestorePosition);
    }

    public void PlayChapter(int index) => PlayChapterAt(index,null);
    private void PlayChapterAt(int index, byte[] saved)
    {
        if (!CanInteract() || index < 0 || index >= _chapters.Count) return;
        var chapter = _chapters[index];
        // Decode before replacing the current track so failure leaves playback intact.
        var data = Wa2Resource.LoadFileBuffer(chapter.File);
        var stream = data == null ? null : AudioStreamOggVorbis.LoadFromBuffer(data);
        if (stream == null)
        {
            _chapterButtons.GetChild<Wa2Button>(index).ButtonPressed=false;
            if(_current>=0)_chapterButtons.GetChild<Wa2Button>(_current).ButtonPressed=true;
            _status.Text = Local("Could not open this audio chapter.","この章の音声を開けませんでした。");
            return;
        }
        var hash=SHA256.HashData(data);
        if(saved!=null && !saved.AsSpan(9,32).SequenceEqual(hash))return;
        _audio.StreamPaused = false;
        _audio.StopStream(0);
        _audio.Stream = stream;
        // BGM and Master gains are already applied by the shared mixer.
        _audio.SetVolume(256, 0);
        _audioHash=hash;
        bool restore=saved!=null && saved.AsSpan(9,32).SequenceEqual(_audioHash);
        int seconds=restore?BitConverter.ToInt32(saved,5):0;
        float duration=(float)stream.GetLength();
        float start=Math.Clamp(seconds,0,Math.Max(0,duration-.1f));
        _pausedPosition=restore?start:null;
        _audio.Play(start); _current=index;
        _audio.StreamPaused=restore;
        _lastSavedSecond=-1;
        _seek.MaxValue=Math.Max(.25,duration);
        UpdateTime();
        var selected=_chapterButtons.GetChild<Wa2Button>(index);
        selected.ButtonPressed=true;
        _game.SubtitleMgr.ListenDrama(chapter.Id, chapter.Chapter, data, _audio, _dialogue, _lyrics);
        UpdateCaptionSpace();
        RefreshTransport();
        _touchList.CancelLayoutRestore();
        _scroll.EnsureControlVisible(selected);
    }

    public void TogglePause()
    {
        if(!CanInteract() || _current<0 || (!_audio.Playing && !_audio.StreamPaused))return;
        if(_audio.StreamPaused)
        {
            float position=(float)PlaybackPosition;
            _audio.StreamPaused=false;
            _audio.Play(position);
            _pausedPosition=null;
        }
        else
        {
            _pausedPosition=_audio.GetPlaybackPosition();
            _audio.StreamPaused=true;
        }
        RefreshTransport();
        SavePosition();
    }

    private bool HasNext()=>_current>=0 && _current+1<_chapters.Count && _chapters[_current+1].Id==_chapters[_current].Id;
    private void PlayNext(){if(HasNext())PlayChapter(_current+1);}
    private void RefreshTransport()
    {
        bool paused=_audio.StreamPaused;
        _pause.Disabled=!_audio.Playing && !paused;
        _seek.Editable=!_pause.Disabled;
        _previous.Disabled=_current<1;
        _restart.Disabled=_current<0;
        _next.Disabled=!HasNext();
        string action=paused?Local("Resume","再開"):Local("Pause","一時停止");
        _pause.AccessibilityName=action;
        _pauseArt.Caption.Text=action;
        foreach(var button in new[]{_previous,_pause,_restart,_next})button.Modulate=button.Disabled?new Color(.47f,.63f,.66f):Colors.White;
        if(_current<0)return;
        var chapter=_chapters[_current];
        string state=paused?Local("Paused","一時停止"): _audio.Playing?Local("Playing","再生中"):Local("Finished","再生終了");
        _status.Text=$"{state} · {ChapterLabel(chapter.Chapter)}";
        if(!_pause.Disabled && Wa2GameData.Current.Language is ("zh-Hans" or "en") && !_dialogue.Visible)
            _status.Text+="\nNo captions supplied for this chapter";
    }
    private void OnAudioFinished()
    {
        if(!CanInteract())return;
        _pause.CancelHeldPhonePress();_restart.CancelHeldPhonePress();_next.CancelHeldPhonePress();
        if(HasNext()){PlayNext();return;}
        SavePosition(0);
        _clock.Text=TimeLabel(_audio.Stream.GetLength())+"    /    −0:00";
        _seek.SetValueNoSignal(_seek.MaxValue);
        StopPlayback();
        _dialogue.Hide();_lyrics.Hide();UpdateCaptionSpace();
        RefreshTransport();
    }

    public void Close()
    {
        if(!CanInteract())return;
        FadeTo(0,()=>{
            if(!IsActivePage()){Modulate=Colors.White;return;}
            _game.UiMgr.ReturnScene();
            QueueFree();
        });
    }

    public void SeekTo(double seconds)
    {
        if(!CanInteract() || _current<0 || _audio.Stream==null || !double.IsFinite(seconds))return;
        float time=(float)Math.Clamp(seconds,0,Math.Max(0,_audio.Stream.GetLength()-.05));
        if(_audio.StreamPaused)_pausedPosition=time;
        else _audio.Seek(time);
        UpdateTime();
        SavePosition((int)time);
    }

    private static string TimeLabel(double seconds)
    {
        var time=TimeSpan.FromSeconds(Math.Max(0,seconds));
        return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
    }

    private void UpdateTime()
    {
        if(_audio.Stream==null)return;
        double elapsed=PlaybackPosition;
        if(!_scrubbing)_seek.SetValueNoSignal(elapsed);
        _clock.Text=TimeLabel(elapsed)+"    /    −"+TimeLabel(_audio.Stream.GetLength()-elapsed);
    }

    public override void _Process(double delta)
    {
        if(_audio.Stream==null || !_audio.Playing || _audio.StreamPaused)return;
        _tick+=delta;
        if(_tick<.25)return;
        _tick=0;
        UpdateTime();
        int second=(int)_audio.GetPlaybackPosition();
        if(Math.Abs(second-_lastSavedSecond)>=15)SavePosition(second);
    }

    public override void _Notification(int what)
    {
        if(what!=NotificationApplicationPaused && what!=NotificationApplicationFocusOut)return;
        if(_current<0 || !IsInstanceValid(_audio) || _audio.Stream==null)return;
        if(!_audio.StreamPaused)_pausedPosition=_audio.GetPlaybackPosition();
        SavePosition();
        _audio.StreamPaused=true;
        RefreshTransport();
    }

    private static void ValidatePosition(byte[] data)
    {
        if(data.Length!=41 || data[0]!=1 || BitConverter.ToInt32(data,1) is <0 or >25 || BitConverter.ToInt32(data,5)<0)
            throw new InvalidDataException("Invalid radio playback position.");
    }

    private void SavePosition(int? at=null)
    {
        if(_current<0 || _audio.Stream==null || _audioHash==null)return;
        int second=at??(int)PlaybackPosition;
        if(second==_lastSavedSecond)return;
        byte[] data=new byte[41];
        data[0]=1;
        BitConverter.TryWriteBytes(data.AsSpan(1),_chapters[_current].Chapter);
        BitConverter.TryWriteBytes(data.AsSpan(5),second);
        _audioHash.CopyTo(data,9);
        try { ReaderSaveStore.Write(PositionPath,data,ValidatePosition); _lastSavedSecond=second; }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        { GD.PushWarning("Could not store radio playback position: "+ex.Message); }
    }

    private void RestorePosition()
    {
        try
        {
            string path=ReaderSaveStore.Resolve(PositionPath,ValidatePosition);
            if(path==null)return;
            var data=ReaderSaveStore.Payload(ReaderSaveStore.ReadBounded(path));
            int index=_chapters.FindIndex(c=>c.Chapter==BitConverter.ToInt32(data,1));
            if(index>=0)PlayChapterAt(index,data);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException)
        { GD.PushWarning("Could not restore radio playback position: "+ex.Message); }
    }

    private void StopPlayback()
    {
        _pausedPosition=null;
        _audio.StreamPaused = false; _audio.StopStream(0);
        if(IsInstanceValid(_game) && IsInstanceValid(_game.SubtitleMgr))_game.SubtitleMgr.StopListening(_audio);
    }
}
