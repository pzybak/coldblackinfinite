shader_type spatial;
uniform vec3 base : source_color = vec3(0.30, 0.265, 0.235); varying vec3 o;
float h31(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
// Whole numbers only: neighbouring cells must agree exactly on a shared corner, or the cloud shows a straight seam.
float hi(ivec3 p) { uvec3 q = uvec3(p) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return float(n >> 8u) / 16777215.0; }
float n3(vec3 p) { ivec3 i = ivec3(floor(p)); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hi(i), hi(i + ivec3(1,0,0)), f.x), mix(hi(i + ivec3(0,1,0)), hi(i + ivec3(1,1,0)), f.x), f.y), mix(mix(hi(i + ivec3(0,0,1)), hi(i + ivec3(1,0,1)), f.x), mix(hi(i + ivec3(0,1,1)), hi(i + ivec3(1,1,1)), f.x), f.y), f.z); }
float fb(vec3 p) { return n3(p) * 0.5 + n3(p * 2.1) * 0.25 + n3(p * 4.3) * 0.13 + n3(p * 9.1) * 0.08 + n3(p * 21.0) * 0.04; }
void vertex() { o = VERTEX; }
void fragment() { float e = 0.04; float h = fb(o * 0.6); vec3 g = vec3(fb((o + vec3(e,0,0)) * 0.6) - h, fb((o + vec3(0,e,0)) * 0.6) - h, fb((o + vec3(0,0,e)) * 0.6) - h) / e; vec3 vg = (VIEW_MATRIX * MODEL_MATRIX * vec4(g, 0.0)).xyz; NORMAL = normalize(NORMAL - vg * 0.9);
	ALBEDO = base * (0.45 + h * 1.1) * mix(vec3(1.0), vec3(1.15, 0.95, 0.8), n3(o * 0.11)); ROUGHNESS = 0.95; }
