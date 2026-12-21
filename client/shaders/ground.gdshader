// The ground of a landable body, drawn in chunks (client/src/GroundView.cs). Colours come per vertex from the same function that bakes the far sphere's map;
// far off, the baked map takes over from the mesh, so the hand-over from the sphere does not show. Lunar light: half Lommel-Seeliger, so the disc stays flat-lit like the Moon's,
// and a sun shadow worked out per vertex by marching through the heights toward the sun, which reaches kilometres where the shadow map reaches metres.
shader_type spatial;
render_mode cull_disabled, ambient_light_disabled;
#include "res://shaders/regolith.gdshaderinc"
#include "res://shaders/clouds.gdshaderinc"
// where there is air (client/src/AirView.cs): light from the whole sky, cloud shadow, and water (COLOR.a under a half: the sea, deeper toward nothing)
uniform float worn = 0.0; uniform float sand = 0.0; uniform vec3 sky_light = vec3(0.0); uniform float cover = 0.0; uniform float cloud_h = 3.0; uniform float seed = 0.0; uniform float hours = 0.0; uniform float radius = 1000.0; uniform vec3 sun_body = vec3(0.0, 1.0, 0.0); uniform float eye_shade = 1.0; uniform bool sea = false; uniform float secs = 0.0; uniform float eye_sun = 1.0;   // how much the sun light was dimmed for the eye being in this body's shadow: put back here, since the ground has its own
varying float wet; varying float rough;
instance uniform vec3 base = vec3(0.0);   // the chunk's origin in the body's axes, modulo REG_SPAN: where the fine grain is measured from
uniform sampler2D albedo_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_map : filter_linear_mipmap, repeat_enable;
uniform bool has_map = false;
uniform float map_from = 400000.0; uniform float map_full = 1000000.0;   // true distances, metres
instance uniform float scale = 1.0;   // each chunk is drawn with its distances times this, which puts it inside the camera's reach
uniform float near = 20000.0; uniform float squeeze = 1.0;   // then each vertex: true distance within near, distances beyond squeezed evenly, so neighbouring chunks meet without cracks
varying vec3 bp; varying vec3 bn; varying vec3 bdir; varying float vis; varying float sun_vis; varying vec2 town;
uniform float night = 0.0;   // how dark it is where the eye is: a city's street lights are on
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
void vertex() {
	bdir = vec3(UV.x, UV.y, UV2.x); vis = UV2.y; bp = VERTEX + base; bn = NORMAL; town = CUSTOM0.xy;   // how built up, and how much street
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;   // once POSITION is written anywhere it must be written everywhere
	if (scale < 1.0) { v /= scale; float t = length(v); v *= t <= near ? 1.0 : (near + (t - near) * squeeze) / t; }   // far chunks only, which cast no shadow that matters
	POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}
void fragment() {
	vec3 col = lin(COLOR.rgb); vec3 n = NORMAL; float d = length(VERTEX) / scale; float sv = vis, alpha = COLOR.a; vec2 tw = town;
	if (has_map) {
		float w = smoothstep(map_from, map_full, d);
		if (w > 0.0) {
			vec3 p = normalize(bdir); float u1 = atan(p.x, p.z) / 6.2831853 + 0.5, u2 = fract(u1 + 0.5) - 0.5; vec2 uv = vec2(u1, acos(clamp(p.y, -1.0, 1.0)) / 3.14159265); vec2 gx = vec2(abs(dFdx(u1)) < abs(dFdx(u2)) ? dFdx(u1) : dFdx(u2), dFdx(uv.y)), gy = vec2(abs(dFdy(u1)) < abs(dFdy(u2)) ? dFdy(u1) : dFdy(u2), dFdy(uv.y));   /* the smaller of the two longitudes' steps, so the seam does not pick the smallest mip */
			vec4 mt = textureGrad(albedo_map, uv, gx, gy); vec3 mc = mt.rgb; alpha = mix(alpha, mt.a, w); vec3 mn = textureGrad(normal_map, uv, gx, gy).rgb * 2.0 - 1.0; vec3 mv = normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * mn);
			col = mix(col, mc, w); n = normalize(mix(n, mv, w)); sv = mix(sv, 1.0, w); float mu = textureGrad(normal_map, uv, gx, gy).a; tw = mix(tw, vec2(mu * mu, 0.4 * mu * mu), w);
		}
	}
	float px = reg_px(dFdx(bp), dFdy(bp)); wet = sea ? smoothstep(0.502, 0.499, alpha) : 0.0; rough = 0.5; if (px < 1.2 && wet < 1.0) {   /* close enough to see the soil itself */
		vec3 m = normalize(bn); vec4 r = regolith(bp, m, px, worn, sand); float soil = 1.0 - smoothstep(0.0, 0.25, tw.x); n = normalize(n - normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * (r.xyz + 1e-7)) * length(r.xyz) * soil); col *= mix(1.0, r.w, soil);   /* a city's ground is paved, not soil */
	}
	vec3 up = normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * bdir); vec3 shine = vec3(0.0);
	if (wet > 0.0) {   /* waves: whole numbers of them to the span, so chunks agree */
		vec3 g = vec3(0.0); const vec3 K[8] = { vec3(2, 1, 1), vec3(-1, 3, 2), vec3(4, -2, 5), vec3(-7, 5, 3), vec3(11, 4, -9), vec3(-13, 17, 8), vec3(29, -19, 23), vec3(-37, 41, 31) };
		for (int i = 0; i < 8; i++) { float k = length(K[i]) * 0.0981748; g += K[i] / length(K[i]) * cos(dot(K[i], bp) * 0.0981748 + secs * sqrt(9.0 * k)) * 0.07 * reg_w(6.2831853 / k, px); }
		vec3 b = normalize(bdir); g -= b * dot(b, g); vec3 wn = normalize(up - mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * g); rough = mix(0.10, 0.22, smoothstep(0.05, 30.0, px));
		float deep = (0.5 - alpha) * 200.0; vec3 water = mix(col * 0.5, vec3(0.006, 0.028, 0.040), 1.0 - exp(-max(deep, 0.0) * 0.35)); float fr = 0.02 + 0.98 * pow(1.0 - max(dot(wn, VIEW), 0.0), 5.0); fr = min(fr, 0.75);
		col = mix(col, water, wet); n = normalize(mix(n, wn, wet)); shine = sky_light * fr * 1.2 * wet;
	}
	if (cover > 0.0) { vec3 p = normalize(bdir); float ms = max(dot(p, sun_body), 0.06); sv *= (1.0 - 0.8 * cl_cover(normalize(p + (sun_body - p * ms) * cloud_h / (radius * ms)), seed, cover, hours, radius, max(d * 0.000002, 0.4))) / max(eye_shade, 0.1); }
	sun_vis = sv / max(eye_sun, 0.002); ALBEDO = col; NORMAL = n; ROUGHNESS = 1.0; METALLIC = 0.0; SPECULAR = 0.0; EMISSION = col * 0.0025 + col * sky_light * (0.55 + 0.45 * dot(n, up)) + shine + vec3(1.0, 0.64, 0.33) * (tw.y * 0.05 + tw.x * 0.012) * night;
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { float nv = max(dot(NORMAL, VIEW), 0.0); float brdf = mix(nl, 2.0 * nl / (nl + nv + 1e-4), mix(0.6, 0.15, worn));
	if (wet > 0.0) { vec3 h = normalize(LIGHT + VIEW); float nh = max(dot(NORMAL, h), 0.0), a2 = rough * rough, q = nh * nh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += LIGHT_COLOR / PI * ATTENUATION * sun_vis * wet * nl * min(a2 / (q * q * 4.0 * max(nv, 0.15)), 80.0) * (0.02 + 0.98 * pow(1.0 - max(dot(VIEW, h), 0.0), 5.0)); } DIFFUSE_LIGHT += LIGHT_COLOR / PI * brdf * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0); }
}
