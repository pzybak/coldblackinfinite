shader_type spatial;
render_mode cull_disabled, diffuse_burley;
// Leaves and stalks. Blue in the vertex colour is a number per leaf, green is openness. They lean with height above the plant's own foot.
uniform vec3 tint : source_color = vec3(0.2, 0.35, 0.12); uniform vec3 tip : source_color = vec3(0.35, 0.45, 0.15); uniform float sway = 0.0; uniform float rough = 0.5; varying float tone; varying float open;
void vertex() {
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; tone = COLOR.b; open = COLOR.g; float k = sway * clamp(VERTEX.y, 0.0, 3.0);
	VERTEX.x += k * (sin(TIME * 0.9 + w.x * 0.7 + w.z * 0.45) + 0.4 * sin(TIME * 2.3 + w.z * 1.9)); VERTEX.z += k * 0.6 * sin(TIME * 0.7 + w.x * 0.9);
}
void fragment() {
	if (!FRONT_FACING) NORMAL = -NORMAL; vec3 c = mix(tint, tip, tone * tone) * (0.7 + 0.5 * fract(tone * 7.3)) * mix(0.35, 1.0, open);
	ALBEDO = c; ROUGHNESS = rough; SPECULAR = 0.35; BACKLIGHT = c * 0.7;
}
