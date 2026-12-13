shader_type spatial;
render_mode unshaded, shadows_disabled;
// A modern ship display: crisp, faintly lit, falling off at the bezel.
uniform sampler2D tex : source_color, filter_linear_mipmap; uniform float power = 1.0; uniform float gain = 1.25;
void fragment() { vec3 c = texture(tex, UV).rgb; float e = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y)); ALBEDO = (c * gain + textureLod(tex, UV, 3.0).rgb * 0.10 + vec3(0.003, 0.005, 0.006)) * smoothstep(0.0, 0.012, e) * power; }
