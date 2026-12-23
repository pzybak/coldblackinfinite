// A ship's shield, seen only when something strikes it: a bright spot where it was hit, a ring spreading from there, and a faint rim over the whole bubble, all fading within a second.
// The mesh is a unit sphere scaled to the shield's half-axes; hit is the point struck, in the sphere's own units.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 hit = vec3(0.0, 0.0, 1.0);
uniform float age = 9.0;
uniform float strength = 1.0;
uniform vec4 tint : source_color = vec4(0.42, 0.72, 1.0, 1.0);
varying vec3 lp;
void vertex() { lp = VERTEX; }
float cells(vec3 p) { vec3 q = abs(fract(p * 7.0) - 0.5); return 0.55 + 0.45 * smoothstep(0.32, 0.5, max(q.x, max(q.y, q.z))); }
void fragment() {
	float fres = pow(1.0 - abs(dot(NORMAL, VIEW)), 3.0);
	float d = distance(lp, hit);
	float ring = exp(-pow((d - age * 2.2) * 7.0, 2.0)) * exp(-age * 2.0);
	float spot = exp(-d * 9.0) * exp(-age * 6.0);
	float fade = exp(-age * 2.6);
	vec3 c = tint.rgb * (spot * 3.0 + ring * 0.9 * cells(lp) + fres * 0.22 * fade);
	ALBEDO = c * strength;
}
