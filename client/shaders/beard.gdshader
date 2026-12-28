shader_type spatial;
render_mode cull_disabled;
// A beard: the skin it grows on, five times over, each standing further out. Colour: red how thick it grows, green how far out this layer is (0 to 1).
uniform vec3 hair : source_color = vec3(0.1, 0.06, 0.04);
uniform float grey = 0.0;
uniform float len = 0.006;
varying float layer;
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void vertex() { layer = COLOR.g; VERTEX += (NORMAL * 0.8 + vec3(0.0, -0.75, 0.0) * layer) * len * layer * smoothstep(0.25, 0.8, COLOR.r); }
void fragment() {
	vec2 at = UV * vec2(620.0, 420.0); vec2 cell = floor(at); float r = hash(cell); float tall = (0.45 + 0.55 * r) * smoothstep(0.25, 0.6, COLOR.r);
	if (tall < layer * 0.95) discard;
	vec3 h = mix(hair, vec3(0.42, 0.42, 0.43), step(r, grey)); ALBEDO = h * (0.45 + 0.75 * layer) * (0.8 + 0.4 * hash(cell + 7.0)); ROUGHNESS = 0.75; SPECULAR = 0.25;
}
