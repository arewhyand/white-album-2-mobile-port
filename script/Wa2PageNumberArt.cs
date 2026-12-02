// SPDX-License-Identifier: Apache-2.0
using Godot;

// Separate the full-height touch target from the original tab's visible
// baseline. Used by save/load and gallery page numbers.
public partial class Wa2PageNumberArt : Control
{
    public Wa2Button Button;
    public float Baseline=38;
    private bool _held;
    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;Button.SelfModulate=Colors.Transparent;
        Button.Resized+=QueueRedraw;Button.Toggled+=_=>QueueRedraw();
        Button.ButtonDown+=()=>{_held=true;QueueRedraw();};Button.ButtonUp+=()=>{_held=false;QueueRedraw();};
    }
    public override void _Draw()
    {
        var texture=_held?(Button.TextureHover??Button.TexturePressed):Button.ButtonPressed?Button.TexturePressed:Button.TextureNormal;
        if(texture==null)return;
        float scale=Button.Size.X/texture.GetWidth(),height=texture.GetHeight()*scale;
        // Overlap the rule by one logical pixel, as in the authored page strip.
        // Keeping a gap here isolates the cyan foot of the selected tab.
        DrawTextureRect(texture,new Rect2(0,Baseline+1-height,Button.Size.X,height),false);
    }
}
