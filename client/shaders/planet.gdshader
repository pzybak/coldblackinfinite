shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform vec3 sun_dir; uniform vec3 sun_col : source_color = vec3(1.0);
uniform int kind = 1; uniform float seed = 0.0; uniform mat3 spin; uniform float atmo = 0.0; uniform vec3 atmo_col : source_color = vec3(0.4, 0.6, 1.0);
// a landable body wears a map baked from its own ground (client/src/GroundView.cs), lit like the chunks that take over from it
uniform bool use_map = false; uniform sampler2D albedo_map : source_color, filter_linear_mipmap, repeat_enable; uniform sampler2D normal_map : filter_linear_mipmap, repeat_enable; uniform float map_gain = 2.6;
uniform vec3 c0 : source_color; uniform vec3 c1 : source_color; uniform vec3 c2 : source_color; uniform float time = 0.0;
uniform float cover = 0.0; uniform float hours = 0.0; uniform float radius = 1000.0; uniform float air_drawn = 0.0;   // clouds of a landable world; how far client/src/AirView.cs has taken over drawing its air
#include "res://shaders/clouds.gdshaderinc"
varying vec3 obj; varying vec3 wn; varying vec3 wp;
float h31(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
// Whole numbers only: neighbouring cells must agree exactly on a shared corner, or the cloud shows a straight seam.
float hi(ivec3 p) { uvec3 q = uvec3(p) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return float(n >> 8u) / 16777215.0; }
float n3(vec3 p) { ivec3 i = ivec3(floor(p)); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hi(i), hi(i + ivec3(1,0,0)), f.x), mix(hi(i + ivec3(0,1,0)), hi(i + ivec3(1,1,0)), f.x), f.y), mix(mix(hi(i + ivec3(0,0,1)), hi(i + ivec3(1,0,1)), f.x), mix(hi(i + ivec3(0,1,1)), hi(i + ivec3(1,1,1)), f.x), f.y), f.z); }
float fb(vec3 p) { float a = 0.5, s = 0.0; for (int i = 0; i < 7; i++) { s += a * n3(p); p = mat3(vec3(0.0, 0.8, 0.6), vec3(-0.8, 0.36, -0.48), vec3(-0.6, -0.48, 0.64)) * p * 2.07 + 3.1; a *= 0.5; } return s; }
void vertex() { obj = normalize(VERTEX); wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float terrain(vec3 p) { float r = fb(p * 2.3 + seed); float m = abs(fb(p * 5.0 + seed * 2.0) - 0.5) * 2.0; return r + (0.5 - m) * 0.25; }
void fragment() {
	vec3 p = spin * normalize(wn); vec3 n = normalize(wn); vec3 v = normalize(CAMERA_POSITION_WORLD - wp); vec3 s = p + seed * 0.013; vec3 col; float spec = 0.0; vec3 glow = vec3(0.0);
	if (kind == 6 || kind == 7) {
		float turb = fb(p * vec3(3.0, 9.0, 3.0) + seed + time * 0.002); float b = fb(vec3(p.y * 7.0 + turb * 0.9, seed, 1.0)); float fine = fb(vec3(p.y * 30.0 + turb * 3.0, seed, 4.0));
		col = mix(c0, c1, smoothstep(0.3, 0.65, b)); col = mix(col, c2, smoothstep(0.45, 0.75, fine) * 0.6); if (kind == 7) col = mix(col, c0, 0.55);
	} else if (use_map) {
		float u1 = atan(p.x, p.z) / 6.2831853 + 0.5, u2 = fract(u1 + 0.5) - 0.5; vec2 uv = vec2(u1, acos(clamp(p.y, -1.0, 1.0)) / 3.14159265); vec2 gx = vec2(abs(dFdx(u1)) < abs(dFdx(u2)) ? dFdx(u1) : dFdx(u2), dFdx(uv.y)), gy = vec2(abs(dFdy(u1)) < abs(dFdy(u2)) ? dFdy(u1) : dFdy(u2), dFdy(uv.y));   /* the smaller of the two longitudes' steps, so the seam does not pick the smallest mip */
		vec4 mt = textureGrad(albedo_map, uv, gx, gy); col = mt.rgb; if (kind == 3) { spec = smoothstep(0.502, 0.495, mt.a); col = mix(col, mix(col * 0.5, vec3(0.010, 0.040, 0.062), 1.0 - exp(-max(0.5 - mt.a, 0.0) * 70.0)), spec); } n = normalize(transpose(spin) * (textureGrad(normal_map, uv, gx, gy).rgb * 2.0 - 1.0));
		if (cover > 0.0) { float cv = cl_cover(p, seed, cover, hours, radius, length(fwidth(p)) * radius * 0.7) * (1.0 - air_drawn); col = mix(col, vec3(0.62), cv * 0.9);   /* nearer the drawn air's white clouds, which take over from 40 radii */ n = normalize(mix(n, normalize(wn), cv)); spec *= 1.0 - cv; }
	} else {
		float h = terrain(p); const float e = 0.012; vec3 tx = normalize(cross(p, vec3(0.1, 1.0, 0.2))), ty = cross(p, tx); vec3 g = tx * (terrain(p + tx * e) - h) + ty * (terrain(p + ty * e) - h);
		float crater = 0.0; if (atmo < 0.1) { vec3 q = p * 9.0 + seed; vec3 i = floor(q); float dd = length(fract(q) - 0.5 - (vec3(h31(i), h31(i + 5.0), h31(i + 9.0)) - 0.5) * 0.3); crater = smoothstep(0.34, 0.3, dd) * 0.25 - smoothstep(0.05, 0.0, abs(dd - 0.33)) * 0.3; }
		col = mix(c0, c1, smoothstep(0.38, 0.62, h)); col = mix(col, c2, smoothstep(0.58, 0.74, h)); col *= 0.75 + 0.5 * fb(p * 22.0) - crater;
		float sea = 0.0; if (kind == 3) { sea = smoothstep(0.51, 0.5, h); col = mix(col, mix(vec3(0.008, 0.03, 0.06), vec3(0.02, 0.09, 0.11), smoothstep(0.4, 0.51, h)), sea); float ice = smoothstep(0.8, 0.9, abs(p.y) + (h - 0.5) * 0.4); col = mix(col, vec3(0.75, 0.8, 0.85), ice); }
		if (kind == 4) { float cr = abs(fb(p * 7.0 + seed) - 0.5); col = mix(col * 0.6, col, smoothstep(0.0, 0.04, cr)); }
		if (kind == 5) { float cr = 1.0 - smoothstep(0.0, 0.06, abs(fb(p * 4.0 + seed) - 0.5)); glow = vec3(1.0, 0.22, 0.03) * cr * cr * 1.6; }
		mat3 back = transpose(spin); n = normalize(n - back * g * (1.0 - sea) * 4.0); spec = sea;
		if (atmo > 0.3) { float c = fb(p * vec3(3.5, 6.0, 3.5) + seed * 3.0 + fb(p * 4.0 + time * 0.001) * 1.2); float cv = smoothstep(0.5, 0.74, c) * (kind == 3 ? 0.85 : 0.35); col = mix(col, vec3(0.72), cv); n = normalize(mix(n, normalize(wn), cv)); spec *= 1.0 - cv; }
	}
	float l = dot(n, sun_dir), geo = dot(normalize(wn), sun_dir); float day = max(l, 0.0) * smoothstep(-0.08, 0.12, geo); vec3 lit = col * sun_col * day * 1.5 + glow + col * vec3(0.004, 0.005, 0.007);
	if (use_map) { float lm = max(l, 0.0), nv = max(dot(normalize(wn), v), 0.08); lit = col * sun_col * mix(lm, 2.0 * lm / (lm + nv), 0.6) * smoothstep(-0.03, 0.05, geo) * map_gain + col * 0.0025;
		float u1 = atan(p.x, p.z) / 6.2831853 + 0.5; vec2 uv = vec2(u1, acos(clamp(p.y, -1.0, 1.0)) / 3.14159265); float town = texture(normal_map, uv).a; lit += vec3(1.0, 0.66, 0.36) * town * town * 0.35 * smoothstep(0.02, -0.12, geo); }   // cities' lights on the night side
	lit += spec * sun_col * pow(max(dot(reflect(-sun_dir, normalize(wn)), v), 0.0), 60.0) * 0.8 * smoothstep(0.0, 0.2, geo);
	if (atmo * (1.0 - air_drawn) > 0.0) { float rim = pow(1.0 - max(dot(normalize(wn), v), 0.0), 3.0); float tw = smoothstep(-0.25, 0.3, geo); vec3 ac = mix(vec3(1.0, 0.42, 0.18), atmo_col, smoothstep(-0.1, 0.35, geo)); lit = mix(lit, ac * sun_col * tw, rim * atmo * 0.75 * (1.0 - air_drawn)); }
	ALBEDO = lit;
}
