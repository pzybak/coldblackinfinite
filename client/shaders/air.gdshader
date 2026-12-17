// The air of a world, over the whole picture: blue or dusty sky, haze over distance, sunset, the bright limb from orbit, and the cloud sheet (client/src/AirView.cs).
// One layer drawn before everything else that is see-through, so cockpit glass and screens lie over it. Distances are in km from the body's centre.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_test_disabled, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
#include "res://shaders/clouds.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 center; uniform float height;      // the body's centre from the eye, in the picture's axes; the eye over the mean radius
uniform float radius; uniform float top;        // of the body; of the air over it
uniform vec3 ray; uniform float ray_h;          // light scattered by the gas itself, per km at the ground, and its scale height
uniform vec3 haze; uniform vec3 haze_out; uniform float haze_h; uniform float haze_g;   // by dust and droplets: scattered, lost, scale height, how much goes on forwards
uniform vec3 sun_dir; uniform vec3 sun; uniform mat3 to_body;
uniform float weight = 1.0; uniform bool chunks = false; uniform float near_km = 20.0; uniform float squeeze = 1.0;
uniform float cloud_h = 3.0; uniform float cover = 0.0; uniform float seed = 0.0; uniform float hours = 0.0; uniform vec3 cloud_col = vec3(0.9); uniform float pix = 0.001;
void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }
vec2 sphere(vec3 d, float r) { float b = dot(-center, d), c = (height + radius - r) * (height + radius + r), q = b * b - c; if (q < 0.0) return vec2(1.0, -1.0); q = sqrt(q); return vec2(-b - q, -b + q); }
// air between a point and the sun, in scale heights at the ground: Chapman's function, near enough
float column(float h, float mu, float sc) {
	float x = (radius + h) / sc, c = sqrt(1.5707963 * x), d = exp(-max(h, 0.0) / sc); if (mu >= 0.0) return d * c / ((c - 1.0) * mu + 1.0);
	float s = sqrt(max(1.0 - mu * mu, 1e-6)), xh = x * s; return 2.0 * sqrt(1.5707963 * xh) * exp(clamp((radius - (radius + h) * s) / sc, -60.0, 12.0)) - d * c / ((c - 1.0) * -mu + 1.0);
}
vec3 sunlight(float h, float mu) {
	float s = sqrt(max(1.0 - mu * mu, 0.0)), low = mu < 0.0 ? (radius + h) * s - radius : 1.0; float up = smoothstep(-0.35, 0.35, low / (0.006 * radius + 1.0) * 1.5);
	return up * exp(-min(ray * ray_h * column(h, mu, ray_h) + haze_out * haze_h * column(h, mu, haze_h), vec3(60.0)));
}
void fragment() {
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v4 = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, max(z, 1e-7), 1.0); vec3 vd = v4.xyz / v4.w; float t1 = length(vd) * 0.001; vec3 d = normalize(mat3(INV_VIEW_MATRIX) * vd);
	bool far = z <= 0.0; if (!far && t1 > near_km) { if (!chunks || t1 > 216.0) far = true;   /* past the last ground: other bodies stand there */
		 else t1 = near_km + (t1 - near_km) / squeeze; }
	vec2 g = sphere(d, radius); if (far) t1 = 1e9; if (far && !chunks && g.x > 0.0) t1 = g.x;
	vec2 a = sphere(d, radius + top); if (a.y <= 0.0 || a.x >= t1) discard;
	float t0 = max(a.x, 0.0), t2 = min(a.y, t1), span = t2 - t0; bool inside = a.x < 0.0; float mu = dot(d, sun_dir), r0 = radius + height;
	float pr = 0.0596831 * (1.0 + mu * mu), gg = haze_g * haze_g, pm = 0.0795775 * (1.0 - gg) / pow(max(1.0 + gg - 2.0 * haze_g * mu, 1e-3), 1.5); pm = min(pm, 3.0);
	// where the cloud sheet is met
	float tc = 1e9; if (cover > 0.0) { vec2 c = sphere(d, radius + cloud_h); if (c.y > c.x) tc = c.x > 0.0 ? c.x : height < cloud_h && c.y > 0.0 ? c.y : 1e9; if (tc >= t2) tc = 1e9; }
	vec3 L = vec3(0.0), T = vec3(1.0), Lc = vec3(0.0), Tc = vec3(1.0); const int N = 18; float ta = t0; vec3 up0 = -center / r0; float mud = dot(up0, d), mus = dot(up0, sun_dir);
	for (int i = 0; i < N; i++) {
		float f = float(i + 1) / float(N); float tb = t0 + span * (inside ? f * f : f), dt = tb - ta, tm = ta + dt * 0.5; float r = sqrt(max(r0 * r0 + tm * tm + 2.0 * r0 * tm * mud, 1.0)), h = r - radius, ms = (r0 * mus + tm * mu) / r;
		float dr = exp(-max(h, 0.0) / ray_h), dm = exp(-max(h, 0.0) / haze_h); vec3 ext = ray * dr + haze_out * dm, st = sunlight(h, ms);
		vec3 many = sqrt(st) * 0.0795775 * 0.75 * smoothstep(-0.16, 0.12, ms);   /* light that has bounced more than once comes from everywhere, and reaches where the sun itself does not */
		vec3 src = ray * dr * (st * pr + many) + haze * dm * (st * pm + many); vec3 tr = exp(-ext * dt), Ln = L + T * src * (1.0 - tr) / max(ext, vec3(1e-9)), Tn = T * tr;
		if (tc >= ta && tc < tb) { float k = (tc - ta) / max(dt, 1e-6); Lc = mix(L, Ln, k); Tc = mix(T, Tn, k); } L = Ln; T = Tn; ta = tb;
	}
	float ca = 0.0; vec3 cc = vec3(0.0);
	if (tc < 1e8) {
		vec3 q = normalize(d * tc - center), n = q; float ms = dot(n, sun_dir), km = tc * pix / max(abs(dot(n, d)), 0.12); vec3 b = to_body * q; ca = cl_cover(b, seed, cover, hours, radius, km);
		if (ca > 0.003) {
			float toward = cl_cover(normalize(b + to_body * (sun_dir - n * ms) * (0.9 + cloud_h * 0.3) / radius), seed, cover, hours, radius, max(km, 0.3)); vec3 st = sunlight(cloud_h, ms), soft = sqrt(st) * smoothstep(-0.14, 0.15, ms);
			float thick = ca * ca, lit = height > cloud_h ? mix(1.0, 0.55, toward * (1.0 - ca * 0.5)) * mix(0.6, 1.0, thick) : mix(0.95, 0.2, thick) * mix(1.0, 0.6, toward); float gl = height < cloud_h ? pow(max(mu, 0.0), 24.0) * (1.0 - ca) * 1.5 : 0.0;
			cc = cloud_col * sun * (st * (lit * 0.23 * max(ms + 0.15, 0.0) + gl * 0.25) + soft * 0.055); ca *= height < cloud_h ? 0.97 : 0.95; ca *= smoothstep(0.0, 0.25, tc);
		}
	}
	vec3 outl = mix(L, Lc, ca) * sun + Tc * ca * cc; float tr = dot(T, vec3(0.3, 0.5, 0.2)) * (1.0 - ca);
	if (cover > 0.0 && abs(height - cloud_h) < 0.5) {   /* inside the sheet: white all round, thinning at its top and bottom */
		float in_it = cl_cover(to_body * up0, seed, cover, hours, radius, 0.3) * smoothstep(0.5, 0.1, abs(height - cloud_h)), f = in_it * (1.0 - exp(-min(t2, 50.0) / 0.12)); vec3 st = sunlight(cloud_h, mus); outl = mix(outl, cloud_col * sun * (st * 0.14 * max(mus + 0.1, 0.0) + sqrt(st) * 0.045 * smoothstep(-0.14, 0.15, mus)), f); tr *= 1.0 - f;
	}
	if (far && t1 > 1e8) tr *= exp(-dot(outl, vec3(0.3, 0.5, 0.2)) * 60.0);   /* stars go out as the sky brightens: eyes cannot hold both */
	ALBEDO = outl * weight; ALPHA = (1.0 - tr) * weight;
}
