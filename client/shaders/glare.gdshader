shader_type spatial;
// Light scattered in the lens around a bright star. Falls to nothing, with noise so the dark end does not band.
render_mode unshaded, blend_add, depth_test_disabled, depth_draw_never, shadows_disabled, cull_disabled;
uniform float a = 1.0;
float h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p); float end = smoothstep(1.0, 0.2, r);
	float core = exp(-r * r * 2200.0) * 3.0, soft = 0.0042 / (r * r * 4.0 + 0.012) * end; float streak = exp(-abs(p.y) * 190.0) * exp(-abs(p.x) * 5.0) * 0.16 * end;
	vec3 c = vec3(1.0, 0.95, 0.86) * core + vec3(1.0, 0.66, 0.40) * soft + vec3(1.0, 0.78, 0.56) * streak; ALBEDO = max(c * a + (h(FRAGCOORD.xy + fract(TIME) * 61.0) - 0.5) * 0.004 * end, vec3(0.0));
}
