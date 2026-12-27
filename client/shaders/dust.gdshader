// Space dust: motes in a box of side `cell` that wraps round the eye, fixed in the local frame, so they slide past at the ship's own speed. Each is a thin line from where it is back along the velocity, a little over a frame's travel long, so at speed they streak.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, skip_vertex_transform, fog_disabled;
uniform vec3 offset;          // how far the eye has moved through the dust, wrapped into one cell, m
uniform float cell = 160.0;
uniform vec3 vel;             // the eye's velocity through the dust, world axes, m/s
uniform float trail = 0.045;  // how many seconds of travel each streak shows
uniform float amount = 0.0;   // 0 hides the dust
uniform mat4 hull;            // from the world to the ship's own axes, and the box of her hull there: no dust inside her
uniform vec3 hull_mid; uniform vec3 hull_half = vec3(0.0);
varying float glow; varying vec3 own;

void vertex() {
	vec3 p = fract(COLOR.rgb - offset / cell) * cell - cell * 0.5;    // about the eye
	float sp = length(vel), L = min(sp * trail, cell * 0.22);
	vec3 dir = sp > 0.01 ? vel / sp : vec3(0.0, 0.0, 1.0);
	vec3 head = (MODEL_MATRIX * vec4(p, 1.0)).xyz, tail = head - dir * L;
	vec3 vh = (VIEW_MATRIX * vec4(head, 1.0)).xyz, vt = (VIEW_MATRIX * vec4(tail, 1.0)).xyz;
	vec3 c = mix(vh, vt, UV.x);
	vec2 sh = vh.xy / max(-vh.z, 0.05), st = vt.xy / max(-vt.z, 0.05), d = sh - st;
	vec2 side = length(d) > 1e-5 ? normalize(vec2(-d.y, d.x)) : vec2(1.0, 0.0);
	float px = 2.0 * max(-c.z, 0.05) / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y);  // one pixel at that depth, m
	float w = 1.3 * px * (0.6 + COLOR.a * 0.8);
	c.xy += side * (UV.y * 2.0 - 1.0) * w;
	VERTEX = c;
	own = (hull * INV_VIEW_MATRIX * vec4(c, 1.0)).xyz - hull_mid;
	float r = length(p) / (cell * 0.5);
	float smear = clamp(1.6 * px * 1.3 / max(length(vh - vt) + 1.3 * px, 1e-4), 0.18, 1.0);  // a long streak spreads the same light thinner
	glow = amount * (1.0 - smoothstep(0.55, 1.0, r)) * smoothstep(2.0, 9.0, length(p)) * (0.35 + 0.65 * COLOR.a) * smear;
}

void fragment() {
	if (all(lessThan(abs(own), hull_half))) discard;
	float e = 1.0 - abs(UV.y * 2.0 - 1.0);
	ALBEDO = vec3(0.78, 0.82, 0.9) * glow * e * (1.0 - 0.8 * UV.x) * 1.2;   // bright at the mote, fading back along its streak
}
