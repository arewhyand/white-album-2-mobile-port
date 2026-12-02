// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// New words have no authored atlas cell. Choose among installed serif faces by
// comparing their rendered OPTION 1 against the imported caption. Nothing is
// downloaded or bundled, and the result is a measured fallback, not font identity.
public static class Wa2TabTypeface
{
    public const int CaptionSize=48;
    public sealed record Match(Texture2D Caption, Rect2 CaptionBounds, float Score, string Family, int ImportedGlyphs=0);
    private static readonly Dictionary<ulong,Match> Cache=new();
    public static Match For(Texture2D atlas)
    {
        if(Cache.TryGetValue(atlas.GetInstanceId(),out var cached))return cached;
        using var source=atlas.GetImage();
        using var mask=Image.CreateEmpty(192,32,false,Image.Format.Rgba8);
        // Gold glyphs are composited on the translucent held plate. Recover
        // their coverage from its alpha instead of thresholding yellow RGB.
        // The T has a higher corner and the numeral sits above the cap line.
        for(int y=9;y<=25;y++){
            float plateAlpha=source.GetPixel(20,y+32).A;
            if(plateAlpha>=.99f)continue;
            for(int x=20;x<141;x++){
                float coverage=Mathf.Clamp((source.GetPixel(x,y+32).A-plateAlpha)/(1-plateAlpha),0,1);
                mask.SetPixel(x,y,new Color(1,1,1,coverage));
            }
        }
        var bounds=mask.GetUsedRect();
        if(bounds.Size.X<40 || bounds.Size.Y<8)bounds=new Rect2I(27,8,109,18);
        using var target=mask.GetRegion(bounds);
        // Use the complete caption's optical center. The numeral is omitted
        // from the font fit, but it contributes to placement on the tab.
        var captionBounds=(Rect2)bounds;
        int right=bounds.End.X;
        for(int y=5;y<27;y++)for(int x=right;x<160;x++){
            var p=source.GetPixel(x,y+32);
            if(p.A>.5f && p.R-p.B>.28f)right=x+1;
        }
        captionBounds.Size=new Vector2(right-bounds.Position.X,bounds.Size.Y);
        var installed=OS.GetSystemFonts();
        var families=new[]{"Cambria","Constantia","Perpetua","Book Antiqua","Palatino Linotype","Palatino","Georgia","Times New Roman","Times","Baskerville"}
            .Where(name=>installed.Contains(name,StringComparer.OrdinalIgnoreCase)).ToList();
        if(families.Count==0)families.Add("serif");
        float bestScore=float.NegativeInfinity,bestHorizontalScale=1;
        string bestFamily="";
        int bestWeight=700;
        foreach(string family in families)
        foreach(int weight in new[]{700,400}){
            var face=new SystemFont {FontNames=new[]{family},FontWeight=weight,FontItalic=true};
            using var candidate=Raster(face,"OPTION",out var originalInk);
            if(originalInk.Size.X<=0 || originalInk.Size.Y<=0){face.Dispose();continue;}
            var scale=new Vector2(bounds.Size.X/originalInk.Size.X,bounds.Size.Y/originalInk.Size.Y);
            using var fitted=candidate.GetRegion(candidate.GetUsedRect());
            fitted.Resize(bounds.Size.X,bounds.Size.Y,Image.Interpolation.Lanczos);
            float intersection=0,union=0,sourceInk=0,candidateInk=0;
            for(int y=0;y<bounds.Size.Y;y++)for(int x=0;x<bounds.Size.X;x++){
                float a=target.GetPixel(x,y).A,b=fitted.GetPixel(x,y).A;
                intersection+=Math.Min(a,b);union+=Math.Max(a,b);
                sourceInk+=a;candidateInk+=b;
            }
            // Reward silhouette overlap and similar stroke coverage. A heavier
            // serif can win on overlap alone while making MOBILE look oversized.
            float score=union>0?intersection/union-.5f*Math.Abs(sourceInk-candidateInk)/(intersection+union):0;
            if(score>bestScore){
                bestScore=score;bestFamily=family;bestWeight=weight;bestHorizontalScale=scale.X;
            }
            face.Dispose();
        }
        Match best=null;
        if(bestFamily.Length>0){
            using var face=new SystemFont {FontNames=new[]{bestFamily},FontWeight=bestWeight,FontItalic=true};
            using var cell=ComposeCaption(face,bestHorizontalScale,captionBounds,mask,out int importedGlyphs);
            if(cell!=null)best=new Match(ImageTexture.CreateFromImage(cell),captionBounds,bestScore,bestFamily,importedGlyphs);
        }
        // Some graphics backends cannot read font atlas pixels. Keep the
        // platform text fallback usable when starting or reopening Options.
        best??=new Match(null,captionBounds,0,"platform fallback");
        Cache[atlas.GetInstanceId()]=best;return best;
    }
    private static Image ComposeCaption(SystemFont face,float horizontalScale,Rect2 bounds,Image source,out int importedGlyphs)
    {
        importedGlyphs=0;
        const string text="MOBILE";
        int height=Mathf.RoundToInt(bounds.Size.Y);
        using var word=Raster(face,text,out var wordInk);
        if(wordInk.Size.X<=0 || wordInk.Size.Y<=0)return null;

        using var strip=Image.CreateEmpty(192,height,false,Image.Format.Rgba8);
        int shift=0;
        var rightEdge=new int[height];
        Array.Fill(rightEdge,-2);
        for(int index=0;index<text.Length;index++){
            string letter=text[index].ToString();
            using var raster=Raster(face,letter,out var ink);
            if(ink.Size.X<=0 || ink.Size.Y<=0)return null;
            int width=Mathf.RoundToInt(ink.Size.X*horizontalScale);
            float advance=face.GetStringSize(text[..(index+1)],fontSize:CaptionSize).X-face.GetStringSize(letter,fontSize:CaptionSize).X;
            int left=Mathf.RoundToInt((advance+ink.Position.X-wordInk.Position.X)*horizontalScale);
            using var glyph=ReadAuthoredGlyph(text[index],source,height);
            using var platform=raster.GetRegion(raster.GetUsedRect());
            if(glyph==null)platform.Resize(Math.Max(1,width),height,Image.Interpolation.Lanczos);
            else importedGlyphs++;
            var bitmap=glyph??platform;
            // Center the imported stroke in the letter's advance. Check actual
            // ink on each row so the italic overhang may share bounding boxes
            // without putting a neighboring serif into the same pixels.
            int intended=left+(width-bitmap.GetWidth())/2;
            int x=intended+shift;
            var rowEnds=new int[height];
            for(int y=0;y<height;y++){
                int first=int.MaxValue,last=-1;
                for(int n=0;n<bitmap.GetWidth();n++){
                    if(bitmap.GetPixel(n,y).A<.25f)continue;
                    first=Math.Min(first,n);last=n;
                }
                rowEnds[y]=last;
                if(last>=0)x=Math.Max(x,rightEdge[y]+2-first);
            }
            if(x+bitmap.GetWidth()>strip.GetWidth())return null;
            strip.BlendRect(bitmap,new Rect2I(Vector2I.Zero,bitmap.GetSize()),new Vector2I(x,0));
            for(int y=0;y<height;y++)if(rowEnds[y]>=0)rightEdge[y]=x+rowEnds[y];
            shift=x-intended;
        }
        var used=strip.GetUsedRect();
        var topLeft=bounds.GetCenter()-(Vector2)used.Size/2;
        var cell=Image.CreateEmpty(192,32,false,Image.Format.Rgba8);
        cell.BlitRect(strip,used,new Vector2I(Mathf.RoundToInt(topLeft.X),Mathf.RoundToInt(topLeft.Y)));
        return cell;
    }

    private static Image ReadAuthoredGlyph(char letter,Image source,int height)
    {
        if(height!=17 || letter is not ('O' or 'I'))return null;
        var region=letter=='O'?new Rect2I(27,9,20,17):new Rect2I(83,9,11,17);
        var glyph=source.GetRegion(region);
        // The T's upper-right serif touches the I crop at x=83.
        if(letter=='I')glyph.FillRect(new Rect2I(0,0,1,5),Colors.Transparent);
        if(glyph.GetUsedRect().Size.Y==height && glyph.GetUsedRect().Size.X>=5)return glyph;
        glyph.Dispose();
        return null;
    }

    private static Image Raster(SystemFont face,string text,out Rect2 ink)
    {
        const int size=CaptionSize,originX=12,baseline=58,width=336,height=80;
        var result=Image.CreateEmpty(width,height,false,Image.Format.Rgba8);
        var server=TextServerManager.GetPrimaryInterface();var rid=face.GetRids()[0];
        string prefix="";
        for(int index=0;index<text.Length;index++){
            char c=text[index];
            prefix+=c;
            float advance=face.GetStringSize(prefix,fontSize:size).X-face.GetStringSize(c.ToString(),fontSize:size).X;
            long glyph=server.FontGetGlyphIndex(rid,size,c,0);
            server.FontRenderGlyph(rid,new Vector2I(size,0),glyph);
            var uv=server.FontGetGlyphUVRect(rid,new Vector2I(size,0),glyph);
            if(uv.Size.X<=0 || uv.Size.Y<=0)continue;
            var offset=server.FontGetGlyphOffset(rid,new Vector2I(size,0),glyph);
            using var bitmap=RenderingServer.Texture2DGet(server.FontGetGlyphTextureRid(rid,new Vector2I(size,0),glyph));
            if(bitmap==null)continue;
            int left=originX+(int)Math.Round(advance+offset.X),top=baseline+(int)offset.Y;
            for(int y=0;y<(int)uv.Size.Y;y++)for(int x=0;x<(int)uv.Size.X;x++){
                int dx=left+x,dy=top+y;if(dx<0||dx>=width||dy<0||dy>=height)continue;
                float a=bitmap.GetPixel((int)uv.Position.X+x,(int)uv.Position.Y+y).A;
                if(a<=0)continue;
                float previous=result.GetPixel(dx,dy).A;
                result.SetPixel(dx,dy,new Color(1,1,1,a+previous*(1-a)));
            }
        }
        var used=result.GetUsedRect();ink=new Rect2(used.Position-new Vector2I(originX,baseline),used.Size);return result;
    }
}
