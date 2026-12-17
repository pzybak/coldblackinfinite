// Clouds as a thin sheet over a body, the same from the ground, from orbit and for the shadow they throw (client/src/AirView.cs has the same sums for the light on the ship).
// p: unit direction from the body's centre in its own axes. km: the size of a pixel there, so far clouds leave out what would only shimmer.
uint cl_h(ivec3 p) { uvec3 q = uvec3(p) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return n >> 8u; }
float cl_n(vec3 p) { ivec3 i = ivec3(floor(p)); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f); const float k = 1.0 / 16777215.0;
	return k * mix(mix(mix(float(cl_h(i)), float(cl_h(i + ivec3(1,0,0))), f.x), mix(float(cl_h(i + ivec3(0,1,0))), float(cl_h(i + ivec3(1,1,0))), f.x), f.y), mix(mix(float(cl_h(i + ivec3(0,0,1))), float(cl_h(i + ivec3(1,0,1))), f.x), mix(float(cl_h(i + ivec3(0,1,1))), float(cl_h(i + ivec3(1,1,1))), f.x), f.y), f.z); }
float cl_cover(vec3 at, float own, float share, float hrs, float wide, float km) {
	if (share <= 0.0) return 0.0; vec3 q = at * vec3(3.5, 6.0, 3.5) + own + vec3(hrs * 0.006, 0.0, hrs * 0.004); float s = 0.0, a = 0.5, sum = 0.0, wave = wide / 4.0;
	q += 1.1 * (cl_n(q * 0.7 + 3.0) - 0.5);
	for (int i = 0; i < 12; i++) { float w = clamp(wave / km - 1.5, 0.0, 1.0); if (w <= 0.0) break; s += a * w * (cl_n(q) - 0.5); sum += a * a; q = mat3(vec3(0.0, 0.8, 0.6), vec3(-0.8, 0.36, -0.48), vec3(-0.6, -0.48, 0.64)) * q * 2.13 + 7.1; wave /= 2.13; a *= 0.76; }
	float v = s / sqrt(sum), from = mix(0.26, -0.2, share); return smoothstep(from, from + 0.2, v);
}
