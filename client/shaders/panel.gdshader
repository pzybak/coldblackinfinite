shader_type spatial;
// One procedural surface for every built thing. UV is in metres on the face.
uniform vec3 base : source_color = vec3(0.2);
uniform vec3 accent : source_color = vec3(0.5, 0.25, 0.05);
uniform vec2 cell = vec2(1.2, 0.8);
uniform float metal = 0.6;
uniform float rough = 0.5;
uniform float grime = 0.5;
uniform float stripe = 0.0;      // amount of accent paint
uniform float tread = 0.0;       // raised floor pattern
uniform float windows = 0.0;     // lit station windows
uniform float rust = 0.0;

float h21(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1, 0)), f.x), mix(h21(i + vec2(0, 1)), h21(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return vn(p) * 0.5 + vn(p * 2.1 + 7.0) * 0.27 + vn(p * 4.3 + 3.0) * 0.15 + vn(p * 9.1) * 0.08; }
vec2 cell_of(vec2 uv, out vec2 id) {
	vec2 c = cell; float row = floor(uv.y / c.y); float sh = h21(vec2(row, 3.0)) * 0.5; vec2 q = vec2(uv.x / c.x + sh, uv.y / c.y);
	id = floor(q); vec2 f = fract(q); if (h21(id + 9.0) > 0.62) { f.x = fract(f.x * 2.0); id.x += 0.5 * step(0.5, fract(q.x)); c.x *= 0.5; }
	return min(f, 1.0 - f) * c;
}
float height(vec2 uv) {
	vec2 id; vec2 e = cell_of(uv, id); float d = min(e.x, e.y); float h = smoothstep(0.004, 0.016, d);
	vec2 b = e - 0.05; h += 0.35 * (1.0 - smoothstep(0.007, 0.011, length(b)));
	if (h21(id + 31.0) > 0.72) h -= 0.5 * smoothstep(0.1, 0.115, d);
	if (tread > 0.0) { vec2 t = uv * 14.0; float s = mod(floor(t.x) + floor(t.y), 2.0); vec2 f = fract(t) - 0.5; vec2 r = s > 0.5 ? vec2(f.x + f.y, f.x - f.y) : vec2(f.x - f.y, f.x + f.y); h += tread * 0.5 * (1.0 - smoothstep(0.1, 0.16, length(r * vec2(0.35, 1.3)))); }
	return h;
}
void fragment() {
	vec2 uv = UV; float px = length(fwidth(uv)); float detail = 1.0 - smoothstep(0.004, 0.05, px);
	vec2 id; vec2 e = cell_of(uv, id); float d = min(e.x, e.y); float tone = h21(id + 1.7);
	const float k = 0.004; float h0 = height(uv); vec2 g = vec2(height(uv + vec2(k, 0)) - h0, height(uv + vec2(0, k)) - h0) * detail;
	vec3 n = normalize(vec3(-g * 0.9, 1.0)); NORMAL = normalize(TANGENT * n.x + BINORMAL * n.y + NORMAL * n.z);
	float n1 = fbm(uv * 1.3), n2 = fbm(uv * vec2(9.0, 2.2) + 11.0), n3 = fbm(uv * 5.0 + 4.0);
	vec3 col = base * mix(0.78, 1.2, tone);
	if (stripe > 0.0 && tone < stripe) col = mix(col, accent, 0.75 * smoothstep(0.32, 0.4, n3 + 0.12));
	float seam = 1.0 - smoothstep(0.003, 0.014, d); float dirt = smoothstep(0.42, 0.85, n1 * 0.75 + (1.0 - smoothstep(0.0, 0.18, d)) * 0.35 + n2 * 0.25) * grime;
	col = mix(col, vec3(0.018, 0.016, 0.013), clamp(dirt * 0.8 + seam * 0.85 * detail, 0.0, 1.0));
	float wear = smoothstep(0.5, 0.75, n3) * smoothstep(0.004, 0.012, d) * (1.0 - smoothstep(0.012, 0.028, d)) * detail; col = mix(col, vec3(0.3), wear * 0.45);
	float r = rust * smoothstep(0.42, 0.62, n1 + n3 * 0.3); col = mix(col, mix(vec3(0.16, 0.055, 0.02), vec3(0.30, 0.12, 0.04), n3), r);
	ALBEDO = col; METALLIC = clamp(metal * (1.0 - dirt * 0.7) * (1.0 - r), 0.0, 1.0); ROUGHNESS = clamp(rough + dirt * 0.35 - wear * 0.25 + (n3 - 0.5) * 0.22 + r * 0.4, 0.08, 1.0);
	AO = 1.0 - seam * 0.6 * detail;
	if (windows > 0.0) {
		vec2 w = uv / vec2(1.6, 3.2); vec2 wi = floor(w), wf = fract(w); float block = step(0.52, vn(wi * vec2(0.09, 0.21) + 5.0)); float lit = step(0.45, h21(wi)) * block;
		float inside = step(0.25, wf.x) * step(wf.x, 0.75) * step(0.42, wf.y) * step(wf.y, 0.62); vec3 wc = mix(vec3(1.0, 0.72, 0.38), vec3(0.55, 0.8, 1.0), step(0.8, h21(wi + 7.0)));
		float far = smoothstep(0.1, 1.2, px); EMISSION = wc * lit * mix(inside, 0.1, far) * windows * (0.4 + h21(wi + 2.0));
	}
}
