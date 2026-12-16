shader_type spatial;
render_mode unshaded, shadows_disabled;
// A modern ship display: crisp, faintly lit, falling off at the bezel.
// wipe below 1 is a display being redrawn: the new picture comes down from the top behind a bright line, the rest dark.
uniform sampler2D tex : source_color, filter_linear_mipmap; uniform float power = 1.0; uniform float gain = 1.25; uniform float wipe = 1.0;
void fragment() {
	vec3 c = texture(tex, UV).rgb; float e = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y));
	vec3 col = (c * gain + textureLod(tex, UV, 3.0).rgb * 0.10 + vec3(0.003, 0.005, 0.006)) * smoothstep(0.0, 0.012, e) * power;
	if (wipe < 1.0) { float at = wipe * 1.15 - 0.05; col *= UV.y < at ? 1.0 : 0.04; col += vec3(0.55, 0.62, 0.7) * exp(-abs(UV.y - at) * 90.0) * (1.0 - wipe) * power; col *= 0.9 + 0.1 * sin(TIME * 90.0); }
	ALBEDO = col; }
