// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Collections.Generic;
using System.Text;

// New captions use the original Options vocabulary: larger word initials,
// small capitals, a restrained dark edge and no added letter spacing. Existing
// baked labels remain untouched. The platform face is resolved, never bundled.
public partial class Wa2MenuSmallCaps : Control
{
    public Font Typeface { get; set; }
    private Font Face=>Typeface??Wa2MenuTypography.Heading;
    private static Texture2D _sourceInk;
    private ShaderMaterial _ink;
    private string _text="";
    public string Text {get=>_text;set{if(_text!=value){_text=value;QueueRedraw();}}}
    public int FontSize=17;
    public bool Centered;
    public bool UseCaptionInk=true;
    private Color _tint=Colors.White;
    public Color Tint {get=>_tint;set{_tint=value;QueueRedraw();}}
    public override void _Ready(){
        MouseFilter=MouseFilterEnum.Ignore;Resized+=QueueRedraw;
        if(!UseCaptionInk)return;
        if(_sourceInk==null){
            // Use the imported Display Mode caption's actual light-to-cyan
            // ink. New labels should not be flat system-font text over art.
            using var source=Wa2Resource.GetTgaImage("sys_03100.tga").GetImage();
            using var strip=Image.CreateEmpty(1,20,false,Image.Format.Rgba8);
            for(int y=0;y<20;y++){
                Color best=Colors.Black;
                for(int x=58;x<210;x++){
                    var c=source.GetPixel(x,26+y);
                    if(c.R>best.R)best=c;
                }
                strip.SetPixel(0,y,new Color(best.R,best.G,best.B,1));
            }
            _sourceInk=ImageTexture.CreateFromImage(strip);
        }
        _ink=new ShaderMaterial {Shader=GD.Load<Shader>("res://shader/menu_caption_ink.gdshader")};
        _ink.SetShaderParameter("ink_strip",_sourceInk);Material=_ink;
    }
    public override void _Draw()
    {
        int large=FontSize;float width;List<(string text,int size)> runs;
        do{
            runs=Typeface!=null?new(){(Text,large)}:BuildRuns(large);width=0;
            foreach(var run in runs)width+=Face.GetStringSize(run.text,fontSize:run.size).X;
            if(width<=Size.X-2 || large<=10)break;large--;
        }while(true);
        float x=Centered?(Size.X-width)/2:0,baseline=(Size.Y-(Face.GetAscent(large)+Face.GetDescent(large)))/2+Face.GetAscent(large);
        _ink?.SetShaderParameter("ink_top",baseline-large*.72f);
        _ink?.SetShaderParameter("ink_height",large*.72f);
        foreach(var run in runs){
            // Shape complete same-size runs. Drawing individual letters loses
            // the original serif face's kerning (notably AV, VA and AT pairs).
            DrawStringOutline(Face,new Vector2(x,baseline+1),run.text,fontSize:run.size,size:1,modulate:new Color(.01f,.06f,.08f,.85f));
            DrawString(Face,new Vector2(x,baseline),run.text,fontSize:run.size,modulate:_tint);
            x+=Face.GetStringSize(run.text,fontSize:run.size).X;
        }
    }
    private List<(string text,int size)> BuildRuns(int large)
    {
        int small=Math.Max(9,(int)Math.Round(large*.75)),previous=-1;
        var runs=new List<(string,int)>();var text=new StringBuilder();
        foreach(char c in Text){
            int size=char.IsLower(c)?small:large;
            if(size!=previous && text.Length>0){runs.Add((text.ToString(),previous));text.Clear();}
            text.Append(char.ToUpperInvariant(c));previous=size;
        }
        if(text.Length>0)runs.Add((text.ToString(),previous));return runs;
    }
}
