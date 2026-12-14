using Godot;
using System.Linq;
using System.Collections.Generic;
using static Skin;

public partial class App : Node
{
    private enum Page { Menu,Lobby,Game,Pause,Settings,Results }
    private Page page;
    private Control ui=null!;
    private MatchRules rules=null!;
    private Preferences prefs=null!;
    private MatchController? match;
    private bool fromPause,reduce;
    private int volume, resolution;
    private string language="en";
    private readonly Dictionary<string,AudioStream> clips=new();
    private AudioStreamPlayer sound=null!;
    private Label? timer,roundNo,centerMessage;
    private readonly List<Label> scoreLabels=new();
    private readonly List<Label> statusLabels=new();
    private readonly List<Label> effectLabels=new();
    private static readonly Vector2I[] Resolutions=[new(960,600),new(1280,800),new(1600,1000)];
    private string T(string key)=>TranslationServer.Translate(key);
    public override void _Ready()
    {
        ProcessMode=ProcessModeEnum.Always;
        rules=GD.Load<MatchRules>("res://resources/MatchRules.tres");
        prefs=new Preferences();
        language=prefs.Str("screen","language",OS.GetLocaleLanguage()=="zh"?"zh":"en");
        TranslationServer.SetLocale(language=="zh"?"zh":"en");
        reduce=prefs.Int("screen","reduce",0,0,1)==1;
        volume=prefs.Int("audio","volume",65,0,100);
        resolution=prefs.Int("screen","resolution",1,0,2);
        if(DisplayServer.GetName()!="headless")
        {
            GetWindow().MinSize=new(640,400);
            ApplyWindow();
        }
        var layer=new CanvasLayer {Layer=10}; AddChild(layer);
        ui=new Control {Theme=Skin.Create(),MouseFilter=Control.MouseFilterEnum.Ignore};
        layer.AddChild(ui); ui.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(string name in new[]{"fire","out","pickup","tick","go"}) clips[name]=GD.Load<AudioStream>("res://assets/"+name+".wav");
        sound=new AudioStreamPlayer {Bus="SFX",MaxPolyphony=8}; AddChild(sound);
        SetVolume(volume);
        Input.JoyConnectionChanged+=PadChanged;
        Menu();
    }
    public override void _ExitTree() => Input.JoyConnectionChanged-=PadChanged;
    private void ApplyWindow()
    {
        var window=GetWindow();
        window.Mode=prefs.Int("screen","full",0,0,1)==1?Window.ModeEnum.Fullscreen:Window.ModeEnum.Windowed;
        if(window.Mode==Window.ModeEnum.Windowed) window.Size=Resolutions[resolution];
    }
    private void Play(string cue) { sound.Stream=clips[cue]; sound.Play(); }
    private void SetVolume(int value) { volume=value; AudioServer.SetBusVolumeDb(0,Mathf.LinearToDb(Mathf.Max(.00001f,value/100f))); }
    private void Clear(Page next,bool background=true)
    {
        page=next;
        foreach(var child in ui.GetChildren()) { ui.RemoveChild(child); child.QueueFree(); }
        if(background) Rect(ui,Back,0,0,1280,800);
    }
    private void Menu()
    {
        StopMatch(); Clear(Page.Menu);
        var poster=new Poster {MouseFilter=Control.MouseFilterEnum.Ignore,ClipContents=true};
        Place(ui,poster,608,126,624,562);
        Label(ui,"TANK",48,126,554,108,106,Ink,true);
        Label(ui,"TROUBLE",45,229,565,117,105,Accent,true);
        Button(ui,T("START"),53,466,491,61,OpenLobby,true).GrabFocus();
        Button(ui,T("SETTINGS"),49,648,120,40,()=>OpenSettings(false),quiet:true);
        Button(ui,T("QUIT"),169,648,160,40,()=>GetTree().Quit(),quiet:true);
    }
    private void StopMatch()
    {
        GetTree().Paused=false;
        if(match==null) return;
        match.Changed-=UpdateHud;
        RemoveChild(match); match.QueueFree(); match=null;
        prefs.Bindings.Clear();
    }
    private void Start(MatchConfig config)
    {
        StopMatch();
        match=GD.Load<PackedScene>("res://scenes/Match.tscn").Instantiate<MatchController>();
        match.Config=config; match.Rules=rules; match.Inputs=prefs.Bindings; match.Sound=Play; match.ReduceMotion=reduce;
        try { match.PrepareModels(); }
        catch(Exception error)
        {
            match.Free(); match=null; Lobby();
            lobbyNote.Text=T("MODEL_ERROR")+" "+error.Message;
            return;
        }
        match.ModelFailed+=error=>
        {
            StopMatch();
            Lobby();
            lobbyNote.Text=T("MODEL_ERROR")+" "+error.Message;
        };
        AddChild(match);
        Hud(); match.Changed+=UpdateHud;
    }
    private string SourceName(Seat seat)=>seat.Source switch {
        Source.Bot=>string.Format(T("BOT_LABEL"),T(Difficulties[seat.Difficulty])),
        Source.Pad=>T("PAD")+" "+(seat.Device+1),
        _=>T("KEYBOARD")+" "+(seat.Device+1)
    };
    private void Hud()
    {
        Clear(Page.Game,false);
        Rect(ui,Skin.Panel,0,0,280,800);
        Rect(ui,Line,279,0,1,800);
        roundNo=Label(ui,"",26,24,230,30,20,Ink,true);
        timer=Label(ui,"",24,54,232,68,52,Ink,true);
        centerMessage=Label(ui,"",26,132,230,34,20,Ink,true);
        Label(ui,T("GOAL")+"   "+match!.Config.Goal,26,176,230,28,18,Ink);
        scoreLabels.Clear(); statusLabels.Clear(); effectLabels.Clear();
        for(int i=0;i<match.Tanks.Count;i++)
        {
            var t=match.Tanks[i]; int y=220+i*108;
            Rect(ui,Line,24,y-10,230,1); Rect(ui,Tank.Inks[t.Mark],24,y+4,10,72);
            Label(ui,"P"+(t.Mark+1),48,y,90,28,22,Ink,true);
            var score=Label(ui,"",186,y,68,36,32,Tank.Inks[t.Mark],true);
            score.HorizontalAlignment=HorizontalAlignment.Right;
            scoreLabels.Add(score);
            statusLabels.Add(Label(ui,"",48,y+30,210,22,16,Ink));
            effectLabels.Add(Label(ui,"",48,y+52,210,22,16,Ink));
        }
        Button(ui,T("PAUSE"),24,723,231,50,Pause);
        UpdateHud();
    }
    private void UpdateHud()
    {
        if(page!=Page.Game || match==null) return;
        var state=match.State;
        int sec=Mathf.CeilToInt(match.Clock);
        timer!.Text=$"{sec/60:00}:{sec%60:00}";
        roundNo!.Text=T("ROUND")+"   "+state.Number.ToString("00");
        centerMessage!.Text=state.Phase switch {
            Phase.Countdown=>T("READY")+"   "+Math.Max(1,Mathf.CeilToInt(match.PhaseClock)),
            Phase.Resolving=>WinnerText(),
            _=>""
        };
        for(int i=0;i<scoreLabels.Count;i++)
        {
            var t=match.Tanks[i];
            scoreLabels[i].Text=state.Scores[i].ToString();
            statusLabels[i].Text=!state.Alive.Contains(i)?T("OUT"):SourceName(match.Config.Seats[i]);
            effectLabels[i].Text=!state.Alive.Contains(i)?"":EffectName(t.Effect);
        }
        if(state.Phase==Phase.Finished) Results();
    }
    private string WinnerText()=>match!.State.Winner<0?T("DRAW"):string.Format(T("ROUND_WIN"),"P"+(match.Tanks[match.State.Winner].Mark+1));
    private string EffectName(Power effect)=>effect switch { Power.Shield=>T("SHIELD"), Power.Boost=>T("BOOST"), Power.Burst=>T("BURST"), Power.Laser=>T("LASER"), _=>"" };
    private void Pause()
    {
        if(match==null || page!=Page.Game) return;
        GetTree().Paused=true; prefs.Bindings.Clear(); PausePanel();
    }
    private bool MissingPad()=>match!.Config.Seats.Any(s=>s.Source==Source.Pad && !Input.GetConnectedJoypads().Contains(s.Device));
    private void PausePanel()
    {
        Clear(Page.Pause,false);
        Rect(ui,new Color(Ink,.16f),0,0,1280,800);
        Rect(ui,Skin.Panel,400,122,480,552);
        Label(ui,T("PAUSED"),440,158,410,82,45,Ink,true);
        bool missing=MissingPad();
        if(missing) Label(ui,T("RECONNECT"),440,240,410,55,18,Accent);
        var actions=new VBoxContainer();
        actions.AddThemeConstantOverride("separation",15);
        Place(ui,actions,440,310,400,280);
        var resume=Button(actions,T("RESUME"),0,0,400,56,Resume,true); resume.Disabled=missing;
        if(!missing) resume.GrabFocus();
        Button(actions,T("SETTINGS"),0,0,400,54,()=>OpenSettings(true));
        Button(actions,T("LOBBY"),0,0,400,54,OpenLobby);
        Button(actions,T("MENU"),0,0,400,54,Menu);
    }
    private void Resume()
    {
        if(MissingPad()) return;
        prefs.Bindings.Clear(); GetTree().Paused=false; Hud();
    }
    private void Results()
    {
        Clear(Page.Results);
        var state=match!.State;
        Label(ui,string.Format(T("CHAMPION"),"P"+(match.Tanks[state.Winner].Mark+1)),60,48,1160,110,65,Ink,true);
        var order=Enumerable.Range(0,match.Tanks.Count).OrderByDescending(i=>state.Scores[i]);
        int rank=0;
        foreach(int i in order)
        {
            int y=200+rank++*72; var seat=match.Config.Seats[i];
            Rect(ui,Line,62,y-8,1155,1); Rect(ui,Tank.Inks[seat.Color],64,y+5,10,41);
            Label(ui,"P"+(seat.Color+1),100,y,140,54,32,Ink,true);
            Label(ui,SourceName(seat),290,y,600,54,23,Ink);
            Label(ui,state.Scores[i].ToString(),1100,y,101,54,34,Ink,true);
        }
        Button(ui,T("MENU"),62,666,360,67,Menu);
        Button(ui,T("LOBBY"),450,666,767,67,OpenLobby,true).GrabFocus();
    }
    private void PadChanged(long id,bool connected)
    {
        if(page==Page.Lobby) Lobby();
        if(!connected && page==Page.Game && MissingPad()) Pause();
        if(page==Page.Pause) PausePanel();
    }
    public override void _Notification(int what)
    {
        if(what==NotificationApplicationFocusOut && page==Page.Game) Pause();
    }
    public override void _Input(InputEvent e)
    {
        if(page==Page.Settings && CaptureKey(e)) { GetViewport().SetInputAsHandled(); return; }
        if(e is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape} || e is InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.Start or JoyButton.B})
        {
            switch(page)
            {
                case Page.Game: Pause(); break;
                case Page.Pause: Resume(); break;
                case Page.Settings: CloseSettings(); break;
                case Page.Lobby: case Page.Results: Menu(); break;
                default: return;
            }
            GetViewport().SetInputAsHandled();
        }
        else if(page==Page.Game && match?.State.Phase==Phase.Playing) { prefs.Bindings.Buffer(e); if(e is InputEventKey or InputEventJoypadButton) GetViewport().SetInputAsHandled(); }
    }
}
