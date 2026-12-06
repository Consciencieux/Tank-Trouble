using Godot;
using System.Linq;
using static Skin;

public partial class App
{
    private int keySet,listen=-1;
    private Label keyMessage=null!;
    private static readonly string[] KeyActions=["FORWARD","REVERSE","LEFT","RIGHT","FIRE"];
    private static string KeyName(Key key)=>key switch {Key.Up=>"↑",Key.Down=>"↓",Key.Left=>"←",Key.Right=>"→",_=>OS.GetKeycodeString(DisplayServer.GetName()=="headless"?key:DisplayServer.KeyboardGetKeycodeFromPhysical(key))};
    private void OpenSettings(bool paused) { fromPause=paused; listen=-1; Settings(); }
    private void CloseSettings() { listen=-1; if(fromPause) PausePanel(); else Menu(); }
    private void Settings()
    {
        Clear(Page.Settings); Header(T("SETTINGS"));
        Label(ui,T("SETTINGS"),50,105,990,70,48,Light,true);
        Label(ui,T("DISPLAY"),51,198,535,52,25,Lime,true);
        Label(ui,T("CONTROLS"),684,198,350,52,25,Lime,true);
        void Caption(string key,int y)=>Label(ui,T(key),51,y,202,48,20,Muted);
        Caption("LANGUAGE",278);
        Options(ui,["English","简体中文"],language=="zh"?1:0,270,278,290,i=>{
            language=i==1?"zh":"en"; TranslationServer.SetLocale(language); prefs.Set("screen","language",language); Settings();
        });
        Caption("WINDOW",341);
        Options(ui,[T("WINDOWED"),T("FULLSCREEN")],prefs.Int("screen","full",0,0,1),270,341,290,i=>{prefs.Set("screen","full",i); ApplyWindow();});
        Caption("RESOLUTION",404);
        Options(ui,Resolutions.Select(v=>$"{v.X} × {v.Y}").ToArray(),resolution,270,404,290,i=>{resolution=i;prefs.Set("screen","resolution",i);ApplyWindow();});
        Caption("MOTION",467);
        Options(ui,[T("ON"),T("OFF")],reduce?1:0,270,467,290,i=>{reduce=i==1; if(match!=null)match.ReduceMotion=reduce;prefs.Set("screen","reduce",i);});
        Caption("VOLUME",532);
        var slider=new HSlider {MinValue=0,MaxValue=100,Step=1,Value=volume};
        var level=Label(ui,volume+"%",486,531,90,47,18,Light);
        slider.ValueChanged+=n=>{SetVolume((int)n); level.Text=volume+"%"; prefs.Set("audio","volume",volume);};
        Place(ui,slider,270,545,198,27);
        Rect(ui,Line,622,207,1,407);
        Options(ui,Enumerable.Range(1,4).Select(i=>T("KEYBOARD")+" "+i).ToArray(),keySet,948,200,275,i=>{keySet=i;listen=-1;Settings();});
        for(int i=0;i<5;i++)
        {
            int index=i,y=278+i*63;
            Label(ui,T(KeyActions[i]),687,y,237,49,21,Muted);
            Button(ui,listen==i?T("PRESS_KEY"):KeyName(prefs.Bindings.Keys[keySet][i]),948,y,275,48,()=>{listen=index; Settings();});
        }
        keyMessage=Label(ui,T("PAD_HELP"),684,608,545,50,16,Muted);
        Rect(ui,Line,48,682,1184,1);
        Button(ui,T("BACK"),50,706,210,58,CloseSettings).GrabFocus();
    }
    private bool CaptureKey(InputEvent evt)
    {
        if(listen<0 || evt is not InputEventKey {Pressed:true,Echo:false} key) return false;
        if(key.Keycode==Key.Escape) {listen=-1;Settings();return true;}
        var code=key.PhysicalKeycode;
        if(prefs.Bindings.Keys[keySet][listen]!=code && prefs.Bindings.Keys.Any(group=>group.Contains(code)))
        {keyMessage.Text=T("KEY_USED");return true;}
        prefs.Bindings.Keys[keySet][listen]=code;
        prefs.Bindings.Apply(); prefs.Set("keys",$"{keySet}_{listen}",(int)code);
        listen=-1; Settings(); return true;
    }
}
