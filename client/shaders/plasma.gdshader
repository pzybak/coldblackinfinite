// The glow of air squeezed against a hull that comes in too fast. Drawn on a stretched ball round the ship, -Z into the wind.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled;
uniform float heat = 0.0; varying vec3 o;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void vertex() { o = normalize(VERTEX); }
void fragment() {
	float face = abs(dot(normalize(NORMAL), normalize(VIEW))), an = atan(o.y, o.x) * 3.0; float streak = n(vec2(an * 2.0, o.z * 2.0 - TIME * 7.0)) * 0.6 + n(vec2(an * 7.0, o.z * 4.0 - TIME * 15.0)) * 0.4;
	float bow = smoothstep(0.1, -1.0, o.z), tail = smoothstep(1.0, -0.2, o.z), a = heat * face * face * (bow * 0.55 + tail * tail * streak * streak * 0.9);   // nothing at its own outline, so no edge shows
	ALBEDO = mix(vec3(1.0, 0.20, 0.04), vec3(1.0, 0.52, 0.24), clamp(heat * bow, 0.0, 1.0)) * a * 0.55;
}
