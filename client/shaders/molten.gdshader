shader_type spatial;
render_mode unshaded, shadows_disabled;
// Liquid metal: white hot where it moves, with a skin of darker slag that breaks and drifts. UV is in metres; it flows along +v.
uniform float speed = 0.6; uniform float gain = 5.0; uniform float skin = 0.5; uniform float size = 1.0; uniform sampler2D noise_ : repeat_enable, filter_linear_mipmap;
void fragment() {
	vec2 p = UV / size; float t = TIME * speed; float a = texture(noise_, p * 0.23 + vec2(0.02 * sin(t), -t * 0.23)).r, b = texture(noise_, p * 0.61 + vec2(a * 0.3, -t * 0.4)).r;
	float crust = smoothstep(0.62 - skin * 0.3, 0.72 - skin * 0.2, a * 0.6 + b * 0.4); float heat = mix(1.0 - 0.35 * b, 0.12 + 0.1 * b, crust * step(0.01, skin));
	ALBEDO = vec3(pow(heat, 0.7), pow(heat, 2.0) * 0.5, pow(heat, 4.5) * 0.22) * gain * (0.94 + 0.06 * sin(TIME * 7.0 + UV.y * 3.0));
}
