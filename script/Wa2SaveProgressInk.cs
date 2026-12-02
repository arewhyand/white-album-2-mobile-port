// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;

internal partial class Wa2SaveProgressInk : Control
{
    private Wa2ChapterPercentage _percentage;
    private int _fontSize;
    private float _trackWidth;
    private float _labelWidth;
    private const float Gap = 5;
    private static readonly Color Ink = Color.Color8(191, 235, 244);

    public Wa2SaveProgressInk() => MouseFilter = MouseFilterEnum.Ignore;

    public bool Place(Wa2ChapterPercentage? progress, Rect2 row, int fontSize, bool allowBar)
    {
        if (progress is not {} value || row.Size.X <= 0)
        {
            Hide();
            return false;
        }
        _percentage = value;
        _fontSize = fontSize;
        _labelWidth = Mathf.Ceil(Wa2MenuTypography.Tab.GetStringSize(value.Label, fontSize:fontSize).X) + 2;
        if (_labelWidth > row.Size.X)
        {
            Hide();
            return false;
        }
        float maxBar = row.Size.X - _labelWidth - Gap;
        _trackWidth = allowBar && maxBar >= 26 ? Math.Min(maxBar, 96) : 0;
        float width = _labelWidth + (_trackWidth > 0 ? _trackWidth + Gap : 0);
        Position = new Vector2(row.End.X - width, row.Position.Y);
        Size = new Vector2(width, row.Size.Y);
        Show();
        QueueRedraw();
        return true;
    }

    public override void _Draw()
    {
        float labelX = _trackWidth > 0 ? _trackWidth + Gap : 0;
        if (_trackWidth > 0)
        {
            const float height = 4;
            float y = Mathf.Floor((Size.Y - height)/2);
            var track = new Rect2(0, y, _trackWidth, height);
            DrawRect(track, Color.Color8(11, 46, 59, 218));
            float filled = (_trackWidth - 2) * _percentage.Percent / 100f;
            if (filled > 0) DrawRect(new Rect2(1,y+1,filled,height-2), Color.Color8(127, 225, 241));
            DrawRect(track, Color.Color8(95, 168, 180, 162), false);
        }
        var font = Wa2MenuTypography.Tab;
        float baseline = Mathf.Floor((Size.Y - font.GetHeight(_fontSize))/2 + font.GetAscent(_fontSize));
        var origin = new Vector2(labelX,baseline);
        DrawStringOutline(font,origin,_percentage.Label,fontSize:_fontSize,size:1,modulate:Color.Color8(10, 55, 66));
        DrawString(font,origin,_percentage.Label,fontSize:_fontSize,modulate:Ink);
    }
}
