// SPDX-License-Identifier: Apache-2.0
using Godot;
using System.Linq;

// Local children inherit the target's transform, opacity and scroll clipping.
// The two passes leave the original button and its press handling in place.
internal sealed class Wa2ControllerFocusLight
{
    private const float TransitionSeconds = .12f;
    private static StyleBoxEmpty _emptyFocus;
    private static Shader _shader;
    private readonly ColorRect _aura;
    private readonly ColorRect _ink;
    private readonly Texture2D _originalFocusTexture;
    private readonly StyleBox _originalFocusStyle;
    private Texture2D _artwork;
    private Vector2 _size;
    private float _level;
    private bool _restored;

    public BaseButton Target { get; }
    public bool Visible => GodotObject.IsInstanceValid(Target) && Target.IsVisibleInTree() &&
        !Target.Disabled && !Target.IsQueuedForDeletion();

    public Wa2ControllerFocusLight(BaseButton target,bool preserveFocusStyle=false)
    {
        Target = target;
        _restored=preserveFocusStyle;
        if (!preserveFocusStyle && target is TextureButton textureButton)
        {
            _originalFocusTexture = textureButton.TextureFocused;
            textureButton.TextureFocused = null;
        }
        else if (!preserveFocusStyle && target is Button button)
        {
            if (button.HasThemeStyleboxOverride("focus"))
                _originalFocusStyle = button.GetThemeStylebox("focus");
            _emptyFocus ??= new StyleBoxEmpty();
            button.AddThemeStyleboxOverride("focus", _emptyFocus);
        }
        _aura = CreatePass(false);
        _ink = CreatePass(true);
        UpdateArtwork();
    }

    private ColorRect CreatePass(bool ink)
    {
        _shader ??= GD.Load<Shader>("res://shader/controller_focus.gdshader");
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("ink_pass", ink);
        material.SetShaderParameter("setting_group",Target is Wa2SettingFocus);
        material.SetShaderParameter("focus_region",Target is Wa2SettingFocus { FocusFrame:not null });
        var pass = new ColorRect
        {
            Name = ink ? "ControllerInk" : "ControllerAura",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ShowBehindParent = !ink,
            Material = material
        };
        Target.AddChild(pass);
        return pass;
    }

    public bool Step(float elapsed, bool selected)
    {
        if (!Visible) return false;
        var normalArt = (Target as TextureButton)?.TextureNormal;
        if (_size != Target.Size || normalArt != _artwork) UpdateArtwork();
        float next = Mathf.MoveToward(_level, selected ? 1 : 0, elapsed / TransitionSeconds);
        if (next != _level)
        {
            _level = next;
            float opacity = Mathf.SmoothStep(0, 1, next);
            ((ShaderMaterial)_aura.Material).SetShaderParameter("strength", opacity);
            ((ShaderMaterial)_ink.Material).SetShaderParameter("strength", opacity);
        }
        return selected || _level > 0;
    }

    private void UpdateArtwork()
    {
        _size = Target.Size;
        var button = Target as TextureButton;
        var plate = Target.GetChildren().OfType<Wa2MobileSettingsButtonArt>().FirstOrDefault();
        bool editorPlate=plate!=null && Target.HasMeta("hud_toolbar");
        _artwork = button?.TextureNormal;
        var artSize = _size;
        if (_artwork != null)
        {
            Vector2 sourceSize = _artwork.GetSize();
            artSize = button.StretchMode switch
            {
                TextureButton.StretchModeEnum.Keep or TextureButton.StretchModeEnum.KeepCentered => sourceSize,
                TextureButton.StretchModeEnum.KeepAspect or TextureButton.StretchModeEnum.KeepAspectCentered =>
                    sourceSize * Mathf.Min(_size.X / sourceSize.X, _size.Y / sourceSize.Y),
                _ => _size
            };
        }
        else if (plate != null)
        {
            artSize=plate.PlateBounds.Size;
        }
        artSize = artSize.Clamp(Vector2.One, _size.Max(Vector2.One));
        bool trace = _artwork != null && artSize.X <= 2.0f * artSize.Y && artSize.Y <= 64;
        bool edgeGlint = plate is { Tab: false } || Target is DataSlot or Button ||
            _artwork != null && _artwork.GetHeight() == 24 && artSize.X >= 2 * artSize.Y;
        float reach = Mathf.Clamp(artSize.Y * .25f, 5, 12);
        var spread = new Vector2(trace ? reach : reach * 1.6f, reach);
        var center = button?.StretchMode is TextureButton.StretchModeEnum.Keep or TextureButton.StretchModeEnum.KeepAspect
            ? artSize / 2 : _size / 2;
        if(plate!=null)center=plate.Position+plate.PlateBounds.GetCenter();

        foreach (var pass in new[] { _aura, _ink })
        {
            pass.Position = center - artSize / 2 - spread;
            pass.Size = artSize + 2 * spread;
            var material = (ShaderMaterial)pass.Material;
            material.SetShaderParameter("art_size", artSize);
            material.SetShaderParameter("spread", spread);
            material.SetShaderParameter("trace_artwork", trace);
            material.SetShaderParameter("edge_glint", edgeGlint);
            material.SetShaderParameter("centered_plate",editorPlate);
            material.SetShaderParameter("tab_shape",editorPlate && plate.Tab);
            material.SetShaderParameter("weight",Target is Wa2QuickSaveCard ||
                Target is Wa2SettingFocus { Key:"quick" } ? .52f : 1f);
            if (!trace) continue;
            var atlas = _artwork as AtlasTexture;
            var texture = atlas?.Atlas ?? _artwork;
            var region = atlas?.Region ?? new Rect2(Vector2.Zero, texture.GetSize());
            material.SetShaderParameter("artwork", texture);
            var origin = (region.Position + Vector2.One * .5f) / texture.GetSize();
            var extent = (region.Size - Vector2.One) / texture.GetSize();
            material.SetShaderParameter("atlas_region", new Vector4(origin.X, origin.Y, extent.X, extent.Y));
        }
    }

    public void RestoreFocusStyle()
    {
        if (_restored || !GodotObject.IsInstanceValid(Target)) return;
        _restored = true;
        if (Target is TextureButton textureButton && textureButton.TextureFocused == null)
            textureButton.TextureFocused = _originalFocusTexture;
        else if (Target is Button button && button.GetThemeStylebox("focus") == _emptyFocus)
        {
            if (_originalFocusStyle == null) button.RemoveThemeStyleboxOverride("focus");
            else button.AddThemeStyleboxOverride("focus", _originalFocusStyle);
        }
    }

    public void Remove()
    {
        RestoreFocusStyle();
        foreach (var pass in new[] { _aura, _ink })
        {
            if (!GodotObject.IsInstanceValid(pass)) continue;
            pass.Hide();
            pass.GetParent()?.RemoveChild(pass);
            pass.QueueFree();
        }
    }
}
