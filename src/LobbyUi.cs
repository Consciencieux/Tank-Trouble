using Godot;
using System.Collections.Generic;
using System.Linq;
using static Skin;

public partial class App
{
    private static readonly string[] Difficulties=["EASY","NORMAL","HARD","AI"];
    private const int Learned=3;
    private readonly string[] modelPaths=new string[4],modelNames=new string[4];
    private int count,size,loops,goal,seconds;
    private bool items;
    private string seedText="";
    // 0..3 are keyboard sets, 4 is a bot, 5+ represents a specific pad device.
    private readonly int[] sources=new int[4], difficulties=new int[4];
    private Label lobbyNote=null!;
    private Button launch=null!;
    private const string Group="match";
    private int LoadInt(string key,int fallback,int min,int max)
    {
        foreach(string group in new[]{Group,"local","solo"})
            if(prefs.File.HasSectionKey(group,key)) return prefs.Int(group,key,fallback,min,max);
        return fallback;
    }
    private string LoadStr(string key,string fallback)
    {
        foreach(string group in new[]{Group,"local","solo"})
            if(prefs.File.HasSectionKey(group,key)) return prefs.Str(group,key,fallback);
        return fallback;
    }
    private void OpenLobby()
    {
        StopMatch();
        count=LoadInt("count",2,2,4);
        size=LoadInt("size",1,0,2); loops=LoadInt("loops",rules.Loops,0,40);
        goal=LoadInt("goal",rules.Goal,1,20); seconds=LoadInt("seconds",rules.Seconds,30,180);
        items=LoadInt("items",0,0,1)==1; seedText=LoadStr("seed","");
        for(int i=0;i<4;i++)
        {
            sources[i]=LoadInt("source"+i,i==0?0:4,0,1000);
            difficulties[i]=LoadInt("difficulty"+i,1,0,Learned);
            string saved=LoadStr("model"+i,"");
            modelPaths[i]=saved.StartsWith("user://models/",StringComparison.Ordinal) && Godot.FileAccess.FileExists(saved) ? saved : "";
            modelNames[i]=LoadStr("modelName"+i,"");
            if(sources[i]>=5 && !Input.GetConnectedJoypads().Contains(sources[i]-5)) sources[i]=i==0?0:4;
        }
        Lobby();
    }
    private void Lobby()
    {
        Clear(Page.Lobby);
        Label(ui,T("LOBBY"),48,48,700,72,48,Ink,true);
        Label(ui,T("CREW"),50,143,540,46,25,Ink,true);
        Options(ui,["2","3","4"],count-2,535,144,108,i=>{count=i+2; Lobby();});
        Rect(ui,Line,50,200,592,1);
        var devices=Input.GetConnectedJoypads();
        for(int i=0;i<count;i++)
        {
            int index=i, y=228+i*89;
            Rect(ui,Tank.Inks[i],51,y+4,7,45);
            Label(ui,"P"+(i+1),70,y,59,52,25,Ink,true);
            var ids=new List<int>{0,1,2,3};
            ids.AddRange(devices.Select(j=>5+j));
            ids.Add(4);
            if(!ids.Contains(sources[i])) sources[i]=ids[0];
            string Title(int id)=> id==4?T("BOT"):id<4?T("KEYBOARD")+" "+(id+1):T("PAD")+" "+(id-4);
            Options(ui,ids.Select(Title).ToArray(),ids.IndexOf(sources[i]),140,y,239,n=>{sources[index]=ids[n];Lobby();});
            if(sources[i]==4)
            {
                Options(ui,Difficulties.Select(T).ToArray(),difficulties[i],392,y,250,n=>{difficulties[index]=n; Lobby();});
                if(difficulties[i]==Learned)
                {
                    var name=Label(ui,modelPaths[i]==""?"":modelNames[i],140,y+46,236,37,16,Ink);
                    name.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
                    Button(ui,T("IMPORT_DRIVER"),392,y+46,146,37,()=>ImportDriver(index),quiet:true);
                }
            }
            else
            {
                string key=sources[i]<4?string.Join("  ",prefs.Bindings.Keys[sources[i]].Select(KeyName)):T("PAD_KEYS");
                Label(ui,key,393,y,263,50,15,Ink);
            }
        }
        Rect(ui,Ink,728,143,2,420);
        Label(ui,T("MAZE"),792,142,200,42,25,Ink,true);
        Label(ui,T("MATCH"),792,360,200,42,25,Ink,true);
        void Caption(string key,int y)=>Label(ui,T(key),792,y,180,46,20,Ink);
        Caption("MAP",190); Options(ui,[T("SMALL"),T("MEDIUM"),T("LARGE")],size,980,190,260,i=>size=i);
        Caption("LOOPS",244); Stepper(loops,0,40,1,244,n=>loops=n,"%");
        Caption("SEED",298);
        var seed=new LineEdit {Text=seedText,PlaceholderText=T("SEED_HINT"),MaxLength=11};
        seed.TextChanged+=s=>{seedText=s;ValidateLobby();}; Place(ui,seed,980,298,260,46);
        Caption("ITEMS",408); Options(ui,[T("OFF"),T("ON")],items?1:0,980,408,260,i=>items=i==1);
        Caption("GOAL",462); Stepper(goal,1,20,1,462,n=>goal=n,"");
        Caption("DURATION",516); Stepper(seconds,30,180,1,516,n=>seconds=n,"s");
        lobbyNote=Label(ui,"",49,607,1170,40,17,Accent);
        Button(ui,T("BACK"),50,687,210,62,Menu);
        launch=Button(ui,T("PLAY"),891,687,338,62,Launch,true);
        ValidateLobby();
        if(!launch.Disabled) launch.GrabFocus();
    }
    private void Stepper(int value,int min,int max,int step,int y,Action<int> change,string suffix)
    {
        var panel=new PanelContainer();
        var frame=Box(Raised,1);
        frame.SetContentMarginAll(0);
        panel.AddThemeStyleboxOverride("panel",frame);
        Place(ui,panel,980,y,260,46);
        var row=new HBoxContainer();
        row.AddThemeConstantOverride("separation",0);
        panel.AddChild(row);
        void Set(int next)
        {
            next=Mathf.Clamp(next,min,max);
            if(next==value) return;
            change(next); Lobby();
        }
        Button(row,"−",0,0,48,46,()=>Set(value-step),quiet:true);
        var read=new Label{Text=value+suffix,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        row.AddChild(read);
        Button(row,"+",0,0,48,46,()=>Set(value+step),quiet:true);
    }
    private void ValidateLobby()
    {
        var used=sources.Take(count).Where(x=>x!=4).ToArray();
        string message=used.Length==0?"HUMAN_REQUIRED":used.Distinct().Count()!=used.Length?"DUPLICATE":
            seedText.Length>0 && !int.TryParse(seedText,out _)?"BAD_SEED":"";
        string note=message==""?"":T(message);
        for(int i=0;i<count && note=="";i++)
            if(sources[i]==4 && difficulties[i]==Learned && modelPaths[i]=="")
                note=T("MODEL_REQUIRED")+" P"+(i+1);
        lobbyNote.Text=note;
        launch.Disabled=note!="";
    }
    private void Launch()
    {
        if(launch.Disabled) return;
        for(int i=0;i<4;i++)
        {
            prefs.File.SetValue(Group,"model"+i,modelPaths[i]); prefs.File.SetValue(Group,"modelName"+i,modelNames[i]);
            prefs.File.SetValue(Group,"source"+i,sources[i]); prefs.File.SetValue(Group,"difficulty"+i,difficulties[i]);
        }
        foreach(var (key,value) in new[]{("count",count),("size",size),("loops",loops),("goal",goal),("seconds",seconds),("items",items?1:0)})
            prefs.File.SetValue(Group,key,value);
        prefs.Set(Group,"seed",seedText);
        var seats=Enumerable.Range(0,count).Select(i=>new Seat(i,sources[i]==4?Source.Bot:sources[i]<4?Source.Keyboard:Source.Pad,
            sources[i]>=5?sources[i]-5:sources[i],difficulties[i],sources[i]==4 && difficulties[i]==Learned?modelPaths[i]:null)).ToArray();
        Start(new MatchConfig(seats,size,loops,goal,seconds,int.TryParse(seedText,out int seed)?seed:Random.Shared.Next(),items));
    }
}
