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
    private bool solo,fromPause,reduce;
    private int volume, resolution;
    private string language="en";
    private readonly Dictionary<string,AudioStream> clips=new();
    private AudioStreamPlayer sound=null!;
    private MatchConfig? lastConfig;
    private Label? timer,roundNo,centerMessage;
    private readonly List<Label> scoreLabels=new();
    private readonly List<Label> statusLabels=new();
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
    private void Header(string right)
    {
        Rect(ui,Lime,48,39,17,17);
        Label(ui,"TANK TROUBLE",78,23,315,46,25,Light,true);
        var hint=Label(ui,right,675,26,556,40,17,Muted);
        hint.HorizontalAlignment=HorizontalAlignment.Right;
        Rect(ui,Line,48,79,1184,1);
    }
    private void Menu()
    {
        StopMatch(); Clear(Page.Menu); Header(T("OFFLINE"));
        var poster=new Poster {MouseFilter=Control.MouseFilterEnum.Ignore,ClipContents=true};
        Place(ui,poster,608,126,624,562);
        Label(ui,"TANK",48,139,554,108,106,Light,true);
        Label(ui,"TROUBLE",45,242,565,117,105,Lime,true);
        Label(ui,T("TAGLINE"),54,380,540,56,22,Muted);
        var modes=new VBoxContainer();
        modes.AddThemeConstantOverride("separation",15);
        Place(ui,modes,53,487,491,137);
        Button(modes,T("SOLO"),0,0,491,61,()=>OpenLobby(true),true).GrabFocus();
        Button(modes,T("LOCAL"),0,0,491,59,()=>OpenLobby(false));
        Rect(ui,Line,48,716,1184,1);
        Button(ui,T("SETTINGS"),49,733,166,45,()=>OpenSettings(false));
        Button(ui,T("QUIT"),231,733,132,45,()=>GetTree().Quit());
        var info=Label(ui,T("PLAYERS"),780,731,452,48,18,Muted);
        info.HorizontalAlignment=HorizontalAlignment.Right;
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
        StopMatch(); lastConfig=config;
        match=GD.Load<PackedScene>("res://scenes/Match.tscn").Instantiate<MatchController>();
        match.Config=config; match.Rules=rules; match.Inputs=prefs.Bindings; match.Sound=Play; match.ReduceMotion=reduce;
        AddChild(match);
        Hud(); match.Changed+=UpdateHud;
    }
    private string SourceName(Seat seat)=>seat.Source switch {
        Source.Bot=>T("BOT")+" · "+T(Difficulties[seat.Difficulty]),
        Source.Pad=>T("PAD")+" "+(seat.Device+1),
        _=>T("KEYBOARD")+" "+(seat.Device+1)
    };
    private void Hud()
    {
        Clear(Page.Game,false);
        Rect(ui,Skin.Panel,0,0,280,800);
        Rect(ui,Line,279,0,1,800);
        Label(ui,"TANK TROUBLE",25,23,244,46,25,Lime,true);
        roundNo=Label(ui,"",26,92,237,39,24,Light,true);
        timer=Label(ui,"",23,128,245,77,56,Light,true);
        Label(ui,T("GOAL")+"   "+match!.Config.Goal,26,211,237,38,18,Muted);
        scoreLabels.Clear(); statusLabels.Clear();
        for(int i=0;i<match.Tanks.Count;i++)
        {
            var t=match.Tanks[i]; int y=279+i*87;
            Rect(ui,Line,24,y-7,230,1); Rect(ui,Tank.Inks[t.Mark],26,y+6,6,49);
            Label(ui,"P"+(t.Mark+1),44,y,75,32,22,Light,true);
            scoreLabels.Add(Label(ui,"",199,y,55,40,32,Lime,true));
            statusLabels.Add(Label(ui,"",44,y+32,205,32,16,Muted));
        }
        Button(ui,T("PAUSE"),24,723,231,50,Pause);
        centerMessage=Label(ui,"",350,14,870,52,30,Lime,true);
        centerMessage.HorizontalAlignment=HorizontalAlignment.Center;
        var mode=Label(ui,T(match.Config.Items?"ITEM_MODE":"CLASSIC"),350,738,870,45,17,Muted);
        mode.HorizontalAlignment=HorizontalAlignment.Center;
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
            statusLabels[i].Text=!state.Alive.Contains(i)?T("OUT"):t.Effect!=Power.None?T(t.Effect.ToString().ToUpperInvariant()):SourceName(match.Config.Seats[i]);
        }
        if(state.Phase==Phase.Finished) Results();
    }
    private string WinnerText()=>match!.State.Winner<0?T("DRAW"):string.Format(T("ROUND_WIN"),"P"+(match.Tanks[match.State.Winner].Mark+1));
    private void Pause()
    {
        if(match==null || page!=Page.Game) return;
        GetTree().Paused=true; prefs.Bindings.Clear(); PausePanel();
    }
    private bool MissingPad()=>match!.Config.Seats.Any(s=>s.Source==Source.Pad && !Input.GetConnectedJoypads().Contains(s.Device));
    private void PausePanel()
    {
        Clear(Page.Pause,false);
        Rect(ui,new Color("102223df"),0,0,1280,800);
        Rect(ui,Skin.Panel,400,122,480,552);
        Label(ui,T("PAUSED"),440,158,410,82,45,Light,true);
        bool missing=MissingPad();
        if(missing) Label(ui,T("RECONNECT"),440,240,410,55,18,Lime);
        var actions=new VBoxContainer();
        actions.AddThemeConstantOverride("separation",15);
        Place(ui,actions,440,310,400,280);
        var resume=Button(actions,T("RESUME"),0,0,400,56,Resume,true); resume.Disabled=missing;
        if(!missing) resume.GrabFocus();
        Button(actions,T("SETTINGS"),0,0,400,54,()=>OpenSettings(true));
        Button(actions,T("LOBBY"),0,0,400,54,()=>OpenLobby(solo));
        Button(actions,T("MENU"),0,0,400,54,Menu);
    }
    private void Resume()
    {
        if(MissingPad()) return;
        prefs.Bindings.Clear(); GetTree().Paused=false; Hud();
    }
    private void Results()
    {
        Clear(Page.Results); Header(T("MATCH_END"));
        var state=match!.State;
        Label(ui,string.Format(T("CHAMPION"),"P"+(match.Tanks[state.Winner].Mark+1)),60,138,1160,110,65,Lime,true);
        var order=Enumerable.Range(0,match.Tanks.Count).OrderByDescending(i=>state.Scores[i]);
        int rank=0;
        foreach(int i in order)
        {
            int y=300+rank++*72; var seat=match.Config.Seats[i];
            Rect(ui,Line,62,y-8,1155,1); Rect(ui,Tank.Inks[seat.Color],64,y+5,10,41);
            Label(ui,"P"+(seat.Color+1),100,y,140,54,32,Light,true);
            Label(ui,SourceName(seat),290,y,600,54,23,Muted);
            Label(ui,state.Scores[i].ToString(),1100,y,101,54,34,Lime,true);
        }
        Button(ui,T("REMATCH"),62,666,520,67,()=>Start(seedText.Length==0?lastConfig! with { Seed=Random.Shared.Next() }:lastConfig!),true).GrabFocus();
        Button(ui,T("LOBBY"),610,666,300,67,()=>OpenLobby(solo));
        Button(ui,T("MENU"),935,666,285,67,Menu);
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
