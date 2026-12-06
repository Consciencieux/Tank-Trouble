using Godot;
using System.Collections.Generic;
using System.Linq;
using static Skin;

public partial class App
{
    private static readonly string[] Difficulties=["EASY","NORMAL","HARD"];
    private int count,size,loops,goal,seconds;
    private bool items;
    private string seedText="";
    // 0..3 are keyboard sets, 4 is a bot, 5+ represents a specific pad device.
    private readonly int[] sources=new int[4], difficulties=new int[4];
    private Label lobbyNote=null!;
    private Button launch=null!;
    private string Group=>solo?"solo":"local";
    private void OpenLobby(bool single)
    {
        StopMatch(); solo=single;
        count=prefs.Int(Group,"count",2,2,4);
        size=prefs.Int(Group,"size",1,0,2); loops=prefs.Int(Group,"loops",rules.Loops,0,40);
        goal=prefs.Int(Group,"goal",rules.Goal,1,20); seconds=prefs.Int(Group,"seconds",rules.Seconds,30,180);
        items=prefs.Int(Group,"items",0,0,1)==1; seedText=prefs.Str(Group,"seed","");
        for(int i=0;i<4;i++)
        {
            int fallback=i==0?0:i==1 && !solo?1:4;
            sources[i]=prefs.Int(Group,"source"+i,fallback,0,1000);
            difficulties[i]=prefs.Int(Group,"difficulty"+i,1,0,2);
            if(sources[i]>=5 && !Input.GetConnectedJoypads().Contains(sources[i]-5)) sources[i]=fallback;
        }
        Lobby();
    }
    private void Lobby()
    {
        Clear(Page.Lobby); Header(T(solo?"SOLO":"LOCAL"));
        Label(ui,T("LOBBY"),48,100,700,72,48,Light,true);
        Label(ui,T("CREW"),50,195,540,46,25,Lime,true);
        Options(ui,["2","3","4"],count-2,535,196,108,i=>{count=i+2; Lobby();});
        Rect(ui,Line,50,252,592,1);
        var devices=Input.GetConnectedJoypads();
        for(int i=0;i<count;i++)
        {
            int index=i, y=280+i*89;
            Rect(ui,Tank.Inks[i],51,y+4,7,45);
            Label(ui,"P"+(i+1),70,y,59,52,25,Light,true);
            var ids=new List<int>();
            if(!solo || i==0) { ids.AddRange(new[]{0,1,2,3}); ids.AddRange(devices.Select(j=>5+j)); }
            if(!solo || i>0) ids.Add(4);
            if(!ids.Contains(sources[i])) sources[i]=ids[0];
            string Title(int id)=> id==4?T("BOT"):id<4?T("KEYBOARD")+" "+(id+1):T("PAD")+" "+(id-4);
            Options(ui,ids.Select(Title).ToArray(),ids.IndexOf(sources[i]),140,y,239,n=>{sources[index]=ids[n];Lobby();});
            if(sources[i]==4) Options(ui,Difficulties.Select(T).ToArray(),difficulties[i],392,y,250,n=>difficulties[index]=n);
            else
            {
                string key=sources[i]<4?string.Join("  ",prefs.Bindings.Keys[sources[i]].Select(KeyName)):T("PAD_KEYS");
                Label(ui,key,393,y,263,50,15,Muted);
            }
        }
        Rect(ui,Line,688,195,1,436);
        Label(ui,T("RULES"),734,194,470,47,25,Lime,true);
        void Caption(string key,int y)=>Label(ui,T(key),735,y,206,46,20,Muted);
        Caption("MODE",257); Options(ui,[T("CLASSIC"),T("ITEM_MODE")],items?1:0,951,257,278,i=>items=i==1);
        Caption("MAP",316); Options(ui,[T("SMALL"),T("MEDIUM"),T("LARGE")],size,951,316,278,i=>size=i);
        Caption("LOOPS",375); Spin(loops,0,40,1,375,n=>loops=n,"%");
        Caption("GOAL",434); Spin(goal,1,20,1,434,n=>goal=n,"");
        Caption("DURATION",493); Spin(seconds,30,180,1,493,n=>seconds=n,"s");
        Caption("SEED",552);
        var seed=new LineEdit {Text=seedText,PlaceholderText=T("RANDOM"),MaxLength=11};
        seed.TextChanged+=s=>{seedText=s;ValidateLobby();}; Place(ui,seed,951,552,278,46);
        Rect(ui,Line,48,652,1184,1);
        lobbyNote=Label(ui,"",49,607,1170,40,17,new Color("ffc294"));
        Button(ui,T("BACK"),50,687,210,62,Menu);
        launch=Button(ui,T("PLAY"),891,687,338,62,Launch,true);
        ValidateLobby();
        if(!launch.Disabled) launch.GrabFocus();
    }
    private void Spin(int value,int min,int max,int step,int y,Action<int> change,string suffix)
    {
        var spin=new SpinBox {MinValue=min,MaxValue=max,Step=step,Value=value,Suffix=suffix,UpdateOnTextChanged=true};
        spin.ValueChanged+=n=>change((int)n); Place(ui,spin,951,y,278,46);
    }
    private void ValidateLobby()
    {
        var used=sources.Take(count).Where(x=>x!=4).ToArray();
        string message=used.Length==0?"HUMAN_REQUIRED":used.Distinct().Count()!=used.Length?"DUPLICATE":
            seedText.Length>0 && !int.TryParse(seedText,out _)?"BAD_SEED":"";
        lobbyNote.Text=message==""?"":T(message); launch.Disabled=message!="";
    }
    private void Launch()
    {
        for(int i=0;i<4;i++)
        {
            prefs.File.SetValue(Group,"source"+i,sources[i]); prefs.File.SetValue(Group,"difficulty"+i,difficulties[i]);
        }
        foreach(var (key,value) in new[]{("count",count),("size",size),("loops",loops),("goal",goal),("seconds",seconds),("items",items?1:0)})
            prefs.File.SetValue(Group,key,value);
        prefs.Set(Group,"seed",seedText);
        var seats=Enumerable.Range(0,count).Select(i=>new Seat(i,sources[i]==4?Source.Bot:sources[i]<4?Source.Keyboard:Source.Pad,
            sources[i]>=5?sources[i]-5:sources[i],difficulties[i])).ToArray();
        Start(new MatchConfig(seats,size,loops,goal,seconds,int.TryParse(seedText,out int seed)?seed:Random.Shared.Next(),items));
    }
}
