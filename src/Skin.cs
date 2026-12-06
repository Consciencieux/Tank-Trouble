using Godot;

public static class Skin
{
    public static readonly Color Back=new("142021"), Panel=new("203031"), Muted=new("b0c1b7"), Light=new("edf3df"), Lime=new("b9ed78"), Line=new("495e56");
    public static readonly SystemFont Font=new() { FontNames=["Avenir Next","Segoe UI","Noto Sans CJK SC","PingFang SC","Microsoft YaHei","sans-serif"] };
    public static readonly SystemFont Bold=new() { FontNames=["Avenir Next","Segoe UI","PingFang SC","Microsoft YaHei","sans-serif"],FontWeight=800 };
    public static StyleBoxFlat Box(Color fill,int border=0)
    {
        var box=new StyleBoxFlat { BgColor=fill,BorderColor=Line,ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=7,ContentMarginBottom=7 };
        box.SetBorderWidthAll(border);
        box.SetCornerRadiusAll(4);
        return box;
    }
    public static Theme Create()
    {
        var theme=new Theme { DefaultFont=Font,DefaultFontSize=20 };
        foreach(string type in new[]{"Button","OptionButton","CheckButton"})
        {
            theme.SetStylebox("normal",type,Box(Panel,1));
            theme.SetStylebox("hover",type,Box(new Color("364c43"),1));
            theme.SetStylebox("pressed",type,Box(new Color("49604a"),1));
            var focus=Box(Colors.Transparent,2); focus.BorderColor=Lime;
            theme.SetStylebox("focus",type,focus);
            theme.SetColor("font_color",type,Light);
        }
        theme.SetColor("font_color","Label",Light);
        theme.SetStylebox("normal","LineEdit",Box(Panel,1));
        return theme;
    }
    public static void Place(Control parent,Control child,float x,float y,float w,float h)
    {
        parent.AddChild(child);
        child.Position=new(x,y); child.Size=new(w,h);
    }
    public static Label Label(Control p,string value,int x,int y,int w,int h,int px,Color color,bool bold=false)
    {
        var l=new Label { Text=value,VerticalAlignment=VerticalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore };
        l.AddThemeFontOverride("font",bold?Bold:Font);
        l.AddThemeFontSizeOverride("font_size",px);
        l.AddThemeColorOverride("font_color",color);
        Place(p,l,x,y,w,h);
        return l;
    }
    public static Button Button(Control p,string title,int x,int y,int w,int h,Action act,bool primary=false)
    {
        var b=new Button { Text=title,MouseDefaultCursorShape=Control.CursorShape.PointingHand };
        if(primary)
        {
            foreach(var (state,color) in new[]{("normal",Lime),("hover",Lime.Lightened(.18f)),("pressed",Lime.Darkened(.12f))})
                b.AddThemeStyleboxOverride(state,Box(color));
            foreach(string key in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"}) b.AddThemeColorOverride(key,Back);
            b.AddThemeFontOverride("font",Bold);
        }
        if(p is Container) b.CustomMinimumSize=new(w,h);
        b.Pressed+=act; Place(p,b,x,y,w,h);
        return b;
    }
    public static ColorRect Rect(Control p,Color color,int x,int y,int w,int h)
    {
        var r=new ColorRect { Color=color,MouseFilter=Control.MouseFilterEnum.Ignore };
        Place(p,r,x,y,w,h);
        return r;
    }
    public static OptionButton Options(Control p,string[] values,int selected,int x,int y,int w,Action<int> change)
    {
        var option=new OptionButton();
        foreach(string value in values) option.AddItem(value);
        option.Selected=Mathf.Clamp(selected,0,values.Length-1);
        option.ItemSelected+=i=>change((int)i);
        Place(p,option,x,y,w,45);
        return option;
    }
}
