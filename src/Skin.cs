using Godot;

public static class Skin
{
    public static readonly Color Back=new("f5f5f5"), Panel=new("ffffff"), Raised=new("ffffff"), Light=new("ffffff"), Accent=new("dc2626"), Line=new("c6c6c6");
    public static readonly Color AccentHover=new("c81d25"), AccentPressed=new("b91c1c"), RaisedHover=new("f3f3f3"), RaisedPressed=new("e8e8e8");
    public static readonly Color Paper=new("ffffff"), Ink=new("000000"), Grid=new("c6c6c6"), Hint=new("8a8a8a");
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
            theme.SetStylebox("normal",type,Box(Raised,1));
            theme.SetStylebox("hover",type,Box(RaisedHover,1));
            theme.SetStylebox("pressed",type,Box(RaisedPressed,1));
            theme.SetStylebox("disabled",type,Box(Panel,1));
            var focus=Box(Colors.Transparent,2); focus.BorderColor=Accent;
            theme.SetStylebox("focus",type,focus);
            foreach(string key in new[]{"font_color","font_hover_color","font_pressed_color","font_hover_pressed_color","font_focus_color","font_disabled_color"})
                theme.SetColor(key,type,Ink);
        }
        theme.SetColor("font_color","Label",Ink);
        theme.SetStylebox("normal","LineEdit",Box(Raised,1));
        theme.SetColor("font_color","LineEdit",Ink);
        theme.SetColor("font_placeholder_color","LineEdit",Hint);
        theme.SetColor("font_uneditable_color","LineEdit",Ink);
        theme.SetColor("font_selected_color","LineEdit",Light);
        theme.SetColor("caret_color","LineEdit",Ink);
        theme.SetColor("selection_color","LineEdit",Accent);
        foreach(string type in new[]{"SpinBox","HSlider"})
            foreach(string key in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})
                theme.SetColor(key,type,Ink);
        theme.SetStylebox("normal","SpinBox",Box(Raised,1));
        theme.SetStylebox("slider","HSlider",Bar(Line));
        theme.SetStylebox("grabber_area","HSlider",Bar(Accent));
        theme.SetStylebox("grabber_area_highlight","HSlider",Bar(AccentHover));
        var knob=Knob(Ink,16);
        theme.SetIcon("grabber","HSlider",knob);
        theme.SetIcon("grabber_highlight","HSlider",knob);
        theme.SetStylebox("panel","PopupMenu",Box(Panel,1));
        theme.SetStylebox("hover","PopupMenu",Box(RaisedHover,0));
        foreach(string key in new[]{"font_color","font_hover_color","font_disabled_color","font_accelerator_color"})
            theme.SetColor(key,"PopupMenu",Ink);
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
    public static Button Button(Control p,string title,int x,int y,int w,int h,Action act,bool primary=false,bool quiet=false)
    {
        var b=new Button { Text=title,MouseDefaultCursorShape=Control.CursorShape.PointingHand };
        if(primary)
        {
            b.AddThemeStyleboxOverride("normal",Box(Accent));
            b.AddThemeStyleboxOverride("hover",Box(AccentHover));
            b.AddThemeStyleboxOverride("pressed",Box(AccentPressed));
            var focus=Box(Colors.Transparent,2); focus.BorderColor=Light;
            b.AddThemeStyleboxOverride("focus",focus);
            foreach(string key in new[]{"font_color","font_hover_color","font_pressed_color","font_hover_pressed_color","font_focus_color"}) b.AddThemeColorOverride(key,Light);
            b.AddThemeFontOverride("font",Bold);
        }
        else if(quiet)
        {
            b.AddThemeStyleboxOverride("normal",Box(Colors.Transparent));
            b.AddThemeStyleboxOverride("hover",Box(RaisedHover));
            b.AddThemeStyleboxOverride("pressed",Box(RaisedPressed));
            var quietFocus=Box(Colors.Transparent,2); quietFocus.BorderColor=Accent;
            b.AddThemeStyleboxOverride("focus",quietFocus);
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
    private static StyleBoxFlat Bar(Color fill)
    {
        var box=new StyleBoxFlat { BgColor=fill };
        box.SetCornerRadiusAll(3);
        box.ContentMarginTop=4; box.ContentMarginBottom=4;
        return box;
    }
    private static Texture2D Knob(Color color,int diameter)
    {
        var image=Image.CreateEmpty(diameter,diameter,false,Image.Format.Rgba8);
        float center=(diameter-1)/2f, radius=diameter/2f-.2f;
        for(int y=0;y<diameter;y++) for(int x=0;x<diameter;x++)
        {
            float dx=x-center, dy=y-center;
            if(dx*dx+dy*dy<=radius*radius) image.SetPixel(x,y,color);
        }
        return ImageTexture.CreateFromImage(image);
    }
}
