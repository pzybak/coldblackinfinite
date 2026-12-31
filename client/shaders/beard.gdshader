shader_type spatial;
render_mode cull_disabled;
// A beard: the skin it grows on, eight times over, each standing further out (the shapes "short" and "full", art/figures/heads.py). Colour: red how thick it grows, green how far out this layer is (0 to 1).
uniform vec3 hair : source_color = vec3(0.1, 0.06, 0.04);
uniform float grey = 0.0;
varying float layer;
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void vertex() { layer = COLOR.g; }
void fragment() {
	vec2 at = UV * vec2(760.0, 300.0); at.y += hash(vec2(floor(at.x), 3.0)); vec2 cell = floor(at); float r = hash(cell); float wide = 1.0 - abs(fract(at.x) - 0.5) * 2.0;
	float tall = (0.5 + 0.5 * r) * smoothstep(0.1, 0.75, COLOR.r + (r - 0.5) * 0.35) * mix(1.0, 0.45 + 0.75 * wide, layer);
	if (tall < layer * 0.92) discard;
	vec3 h = mix(hair, vec3(0.42, 0.42, 0.43), step(r, grey)); ALBEDO = h * (0.4 + 0.65 * layer) * (0.8 + 0.4 * hash(cell + 7.0)); ROUGHNESS = 0.75; SPECULAR = 0.2;
}
