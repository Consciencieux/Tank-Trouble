using Godot;
using System.Linq;
using System.Collections.Generic;

public sealed class Preferences
{
    public readonly ConfigFile File=new();
    public readonly Bindings Bindings=new();
    public Preferences()
    {
        if(File.Load("user://settings.cfg")!=Error.Ok) File.Clear();
        var keys=Bindings.Keys.Select(s=>s.ToArray()).ToArray();
        var unique=new HashSet<Key>();
        bool valid=true;
        for(int s=0;s<4;s++) for(int i=0;i<5;i++)
        {
            keys[s][i]=(Key)Int("keys",$"{s}_{i}",(int)keys[s][i],1,0x7fffffff);
            valid &= Enum.IsDefined(keys[s][i]) && unique.Add(keys[s][i]);
        }
        if(valid) Bindings.Keys=keys;
        Bindings.Apply();
    }
    public int Int(string group,string key,int fallback,int min,int max)
    {
        var value=File.GetValue(group,key,fallback);
        return value.VariantType==Variant.Type.Int?Math.Clamp(value.AsInt32(),min,max):fallback;
    }
    public string Str(string group,string key,string fallback)
    {
        var value=File.GetValue(group,key,fallback);
        return value.VariantType==Variant.Type.String?value.AsString():fallback;
    }
    public void Set(string group,string key,Variant value) { File.SetValue(group,key,value); File.Save("user://settings.cfg"); }
}
