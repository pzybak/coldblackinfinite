shader_type spatial;
render_mode cull_back, depth_draw_opaque;
// Printed or painted graphics: ink wears off at the scratches. glow > 0 turns it into a backlit panel.
uniform sampler2D tex : source_color, filter_linear_mipmap_anisotropic;
uniform float wear = 0.4; uniform float glow = 0.0; uniform float seed = 0.0; uniform float flicker = 0.0;
float h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	vec4 t = texture(tex, UV); vec2 m = UV * 9.0 + seed; float n = vn(m * 1.1) * 0.5 + vn(m * 4.0) * 0.3 + vn(m * vec2(14.0, 3.0)) * 0.2;
	float chip = smoothstep(0.80 - wear * 0.28, 0.86 - wear * 0.28, n); float dirt = vn(m * 0.7 + 3.0) * 0.35 * wear;
	ALBEDO = t.rgb * (1.0 - dirt) * (glow > 0.0 ? 0.25 : 0.85); ALPHA = t.a * (1.0 - chip * step(0.001, wear)); ROUGHNESS = 0.6; METALLIC = 0.0;
	float f = 1.0 - flicker * step(0.93, h(vec2(floor(TIME * 14.0), seed))) * 0.7; float tube = 0.86 + 0.14 * sin(UV.x * 19.0 + seed); EMISSION = t.rgb * glow * f * tube;
}
