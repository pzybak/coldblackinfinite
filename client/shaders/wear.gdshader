// Wear on a base module, drawn over its own materials (MaterialOverlay): dust kicked up round its feet and settled on what faces up,
// dark streaks run down from seams, pale scuffs where hands and boots go. Strength follows the module's wear (sim Module.Wear).
// Positions are in the module's own space: row_x, row_y, row_z carry a mesh's vertices into it (the mesh's place under the model's root).
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, specular_schlick_ggx;

instance uniform float wear = 0.0;
instance uniform vec4 row_x = vec4(1.0, 0.0, 0.0, 0.0);
instance uniform vec4 row_y = vec4(0.0, 1.0, 0.0, 0.0);
instance uniform vec4 row_z = vec4(0.0, 0.0, 1.0, 0.0);
uniform vec3 dust : source_color = vec3(0.44, 0.42, 0.39);

varying vec3 mp;
varying vec3 mn;

void vertex() {
	vec4 v = vec4(VERTEX, 1.0);
	mp = vec3(dot(row_x, v), dot(row_y, v), dot(row_z, v));
	mn = normalize(vec3(dot(row_x.xyz, NORMAL), dot(row_y.xyz, NORMAL), dot(row_z.xyz, NORMAL)));
}

float hash(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
	vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
	           mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm(vec3 p) { return noise(p) * 0.55 + noise(p * 2.13) * 0.3 + noise(p * 4.7) * 0.15; }

void fragment() {
	float w = clamp(wear, 0.0, 1.0);
	float n = fbm(mp * 3.1);
	// dust: kicked up round the feet, thinning upwards in ragged tongues; settled on what faces up
	float kick = (1.0 - smoothstep(0.05, 0.7 + 1.6 * w, mp.y + (n - 0.5) * 0.7)) * smoothstep(0.15, 0.6, n + 0.3 * w);
	float settle = smoothstep(0.55, 0.95, mn.y) * smoothstep(0.35, 0.75, n + 0.25 * w);
	float d = max(kick, settle * 0.8);
	// streaks: thin, long down the sides
	float st = noise(vec3(mp.x * 14.0 + mp.z * 9.0, mp.y * 0.9, mp.z * 14.0 - mp.x * 7.0));
	float streak = smoothstep(0.6, 0.85, st) * (1.0 - abs(mn.y)) * smoothstep(0.3, 1.0, w);
	// scuffs: small pale scratches, more where it is handled (chest height)
	float sc = noise(mp * vec3(40.0, 9.0, 40.0));
	float scuff = smoothstep(0.82, 0.92, sc) * smoothstep(1.6, 0.8, abs(mp.y - 1.0)) * smoothstep(0.4, 1.0, w);
	vec3 col = mix(dust, dust * 0.32, streak / max(0.001, streak + d));
	col = mix(col, vec3(0.78, 0.77, 0.74), scuff / max(0.001, scuff + d + streak));
	ALBEDO = col;
	ROUGHNESS = 0.95;
	SPECULAR = 0.2;
	ALPHA = clamp((d * 0.95 + streak * 0.75 + scuff * 0.6) * (0.2 + 0.8 * w), 0.0, 0.92);
}
