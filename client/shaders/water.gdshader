shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Still, shallow, dark water: mostly what it reflects, with slow ripples.
uniform sampler2D noise_ : repeat_enable, filter_linear_mipmap; uniform vec3 deep : source_color = vec3(0.012, 0.03, 0.024); varying vec3 w;
void vertex() { w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float h(vec2 p) { return texture(noise_, p * 0.21 + TIME * vec2(0.006, 0.004)).r + texture(noise_, p * 0.37 - TIME * vec2(0.005, 0.009)).r; }
void fragment() {
	vec2 p = w.xz; float e = 0.06, a = h(p); vec3 n = normalize(vec3((a - h(p + vec2(e, 0))) * 0.5, 1.0, (a - h(p + vec2(0, e))) * 0.5));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); ALBEDO = deep; ROUGHNESS = 0.06; SPECULAR = 0.75; METALLIC = 0.0;
}
