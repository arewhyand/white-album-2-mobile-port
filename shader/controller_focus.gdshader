// SPDX-License-Identifier: Apache-2.0
shader_type canvas_item;

uniform sampler2D artwork : filter_linear, repeat_disable;
uniform vec4 atlas_region;
uniform bool trace_artwork = false;
uniform bool ink_pass = false;
uniform bool setting_group = false;
uniform bool focus_region = false;
uniform bool centered_plate = false;
uniform bool tab_shape = false;
uniform float weight = 1.0;
uniform bool edge_glint = false;
uniform float strength = 0.0;
uniform vec2 art_size;
uniform vec2 spread;
varying float parent_alpha;

void vertex() {
    parent_alpha = COLOR.a;
}

float ink_mask(vec2 p) {
    vec2 uv = p / art_size + 0.5;
    vec2 inside = step(vec2(0.0), uv) * step(uv, vec2(1.0));
    vec4 pixel = texture(artwork, atlas_region.xy + clamp(uv, vec2(0.0), vec2(1.0)) * atlas_region.zw);
    // The dock art includes a dim reflection. The light follows the icon's
    // painted highlights, with very little spill below it.
    return inside.x * inside.y * pixel.a * smoothstep(0.10, 0.60, max(pixel.r, max(pixel.g, pixel.b)));
}

void fragment() {
    vec2 p = (UV - 0.5) * (art_size + 2.0 * spread);
    float alpha;
    vec3 color;
    if (focus_region) {
        vec2 edge = abs(p) - art_size * 0.5;
        float rim = max(edge.x, edge.y);
        float glow = 1.0 - smoothstep(0.0, 10.0, abs(rim + 1.5));
        float inside = 1.0 - smoothstep(-8.0, 1.0, rim);
        alpha = ink_pass ? glow * 0.20 : inside * 0.09;
        color = vec3(0.31, 0.81, 0.94);
    } else if (centered_plate) {
        vec2 half_size = art_size * 0.5;
        float radius = min(5.0, half_size.y * 0.45);
        vec2 corner = abs(p) - half_size + radius;
        float edge = length(max(corner, vec2(0.0))) + min(max(corner.x, corner.y), 0.0) - radius;
        if (tab_shape) {
            float taper = min(14.0, art_size.x * 0.18);
            float bevel = p.x - half_size.x + taper * (0.5 - p.y / art_size.y);
            edge = max(edge, bevel / length(vec2(1.0, taper / art_size.y)));
        }
        float glow = 1.0 - smoothstep(0.0, 4.2, abs(edge + 0.85));
        float fill = 1.0 - smoothstep(-4.5, 0.0, edge);
        alpha = ink_pass ? glow * 0.15 + fill * 0.035 : glow * 0.16;
        color = vec3(0.24, 0.76, 0.92);
    } else if (setting_group) {
        vec2 falloff = abs(p) / (art_size * 0.5 + spread);
        float field = (1.0 - smoothstep(0.55, 1.0, falloff.x))
                    * (1.0 - smoothstep(0.05, 1.0, falloff.y));
        alpha = ink_pass ? 0.0 : field * 0.26;
        color = vec3(0.24, 0.70, 0.80);
    } else if (trace_artwork) {
        float center = ink_mask(p);
        if (ink_pass) {
            alpha = center * 0.22;
            color = vec3(0.75, 0.97, 1.0);
        } else {
            vec2 d = spread * 0.44;
            float near = ink_mask(p + vec2(d.x, 0.0)) + ink_mask(p - vec2(d.x, 0.0))
                       + ink_mask(p + vec2(0.0, d.y)) + ink_mask(p - vec2(0.0, d.y));
            float corners = ink_mask(p + d) + ink_mask(p - d)
                          + ink_mask(p + vec2(d.x, -d.y)) + ink_mask(p + vec2(-d.x, d.y));
            float halo = center * 0.25 + near * 0.13 + corners * 0.055;
            alpha = smoothstep(0.005, 0.46, halo) * 0.70;
            color = mix(vec3(0.07, 0.48, 0.70), vec3(0.31, 0.82, 0.99), smoothstep(0.02, 0.4, halo));
        }
    } else {
        // Let long buttons carry light along their text baseline. The lens
        // falls away at the ends and follows the height of the visible art.
        vec2 lens = p / (art_size * vec2(0.60, 0.49) + spread * 0.64);
        float field = 1.0 - smoothstep(0.02, 1.0, length(lens));
        if (ink_pass) {
            // A quiet highlight on the upper edge of a solid plate helps it
            // read over bright artwork. It fades out before either corner.
            float rim = 1.0 - smoothstep(0.15, 1.25, abs(p.y + art_size.y * 0.5 - 1.0));
            float along_edge = 1.0 - smoothstep(0.07, 0.40, abs(p.x) / art_size.x);
            float glint = edge_glint ? rim * along_edge * 0.20 : 0.0;
            alpha = field * 0.22 + glint;
            color = mix(vec3(0.56, 0.93, 1.0), vec3(0.82, 0.97, 1.0), glint * 3.0);
        } else {
            alpha = field * 0.55;
            color = mix(vec3(0.05, 0.39, 0.59), vec3(0.24, 0.73, 0.95), field);
        }
    }
    COLOR = vec4(color, alpha * strength * parent_alpha * weight);
}
