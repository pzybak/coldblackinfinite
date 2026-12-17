shader_type spatial;
// Bare rock with no UVs: two scans laid on from three sides, plus the stain and veins round each ore seam. Vertex colour r: 1 in pits and cracks, 0 on ridges.
uniform sampler2D rock_col : source_color, repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D rock_nrm : repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D rock_orm : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D slab_col : source_color, repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D slab_nrm : repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2D slab_orm : repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 tone : source_color = vec3(0.5); uniform vec3 tone2 : source_color = vec3(0.4); uniform vec4 seams[8]; uniform int count = 0; uniform float shift = 0.0; uniform float reach = 6.5;   // how far round a seam the stone is stained, m
varying vec3 o; varying vec3 on;
float hi(ivec3 p) { uvec3 q = uvec3(p) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return float(n >> 8u) / 16777215.0; }
float n3(vec3 p) { ivec3 i = ivec3(floor(p)); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hi(i), hi(i + ivec3(1,0,0)), f.x), mix(hi(i + ivec3(0,1,0)), hi(i + ivec3(1,1,0)), f.x), f.y), mix(mix(hi(i + ivec3(0,0,1)), hi(i + ivec3(1,0,1)), f.x), mix(hi(i + ivec3(0,1,1)), hi(i + ivec3(1,1,1)), f.x), f.y), f.z); }
vec3 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy).rgb * w.x + texture(t, p.xz).rgb * w.y + texture(t, p.xy).rgb * w.z; }
vec3 trin(sampler2D t, vec3 p, vec3 w, vec3 n) {
	vec3 x = texture(t, p.zy).rgb * 2.0 - 1.0, y = texture(t, p.xz).rgb * 2.0 - 1.0, z = texture(t, p.xy).rgb * 2.0 - 1.0;
	return vec3(0.0, x.y, x.x) * w.x + vec3(y.x, 0.0, y.y) * w.y + vec3(z.xy, 0.0) * w.z; }
void vertex() { o = VERTEX; on = NORMAL; }
void fragment() {
	vec3 n = normalize(on), w = pow(abs(n), vec3(5.0)); w /= w.x + w.y + w.z; vec3 p = o + shift; float low = COLOR.r;
	float m1 = n3(p * 0.09), m2 = n3(p * 0.37), m3 = n3(p * 1.9); float steep = smoothstep(0.42, 0.62, m1 * 0.7 + m2 * 0.4 - low * 0.25);
	vec3 pa = p / 3.4, pb = p / 8.5; vec3 oa = tri(rock_orm, pa, w), ob = tri(slab_orm, pb, w); float k = smoothstep(0.35, 0.65, steep + (ob.r - oa.r) * 0.5);
	vec3 ca = tri(rock_col, pa, w), cb = tri(slab_col, pb, w); float la = dot(ca, vec3(0.333)), lb = dot(cb, vec3(0.333));
	vec3 a = mix(tone * (0.35 + la * 5.2), tone2 * (0.4 + lb * 3.4), k); a *= mix(0.72, 1.2, m2) * mix(0.9, 1.1, m3);
	a = mix(a, a * 0.42, smoothstep(0.2, 0.9, low)); a = mix(a, vec3(dot(a, vec3(0.333))) * 1.5 + 0.015, (1.0 - low) * smoothstep(0.55, 0.8, m3) * 0.35);   // dust lies in the hollows, bare stone shows on the ridges
	float r = mix(mix(oa.g, ob.g, k) * 0.5 + 0.5, 0.97, low), me = 0.0, glowing = 0.0; vec3 d = trin(rock_nrm, pa, w, n) * (1.0 - k) * 0.9 + trin(slab_nrm, pb, w, n) * (0.35 + k) + trin(rock_nrm, p / 0.83, w, n) * 0.45;
	for (int i = 0; i < count; i++) {
		float q = length(o - seams[i].xyz); if (q > 8.0) continue; int t = int(seams[i].w);
		vec3 c = t == 0 ? vec3(0.19, 0.075, 0.04) : t == 1 ? vec3(0.07, 0.155, 0.125) : vec3(0.21, 0.185, 0.24);
		float nn = n3(o * 0.8 + float(i) * 7.0), v = abs(n3(o * 1.15 + float(i) * 3.0) + 0.35 * n3(o * 4.7) + 0.1 * n3(o * 17.0) - 0.72); float near = 1.0 - smoothstep(0.8 * reach / 6.5, reach - nn * reach * 0.38, q);
		float stain = near * near * smoothstep(0.35, 0.85, nn * 0.8 + (oa.r - 0.5) * 0.6 + near * 0.3) * 0.7; a = mix(a, c * (0.35 + la * 3.2), stain);
		float vein = smoothstep(0.012 + 0.03 * near * n3(o * 2.3 + 9.0), 0.002, v) * smoothstep(0.05, 0.45, near) * smoothstep(0.25, 0.5, n3(o * 1.7 + 31.0) + near * 0.25); vec3 vc = t == 0 ? vec3(0.30, 0.27, 0.255) : t == 1 ? vec3(0.5, 0.21, 0.12) : vec3(0.27, 0.235, 0.34);
		a = mix(a, vc, vein * 0.85); me = max(me, vein * (t == 2 ? 0.1 : 0.85)); r = mix(r, t == 2 ? 0.2 : 0.36, vein); if (t == 2) glowing = max(glowing, vein * 0.05);
	}
	ALBEDO = clamp(a, 0.0, 0.9); ROUGHNESS = r; METALLIC = me; SPECULAR = 0.35; AO = mix(1.0, 0.45, low); AO_LIGHT_AFFECT = 0.3; EMISSION = vec3(0.6, 0.35, 1.0) * glowing;
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(normalize(n + d * 1.1), 0.0)).xyz);
}
