// The ground of a landable body, drawn in chunks (client/src/GroundView.cs). Colours come per vertex from the same function that bakes the far sphere's map;
// far off, the baked map takes over from the mesh, so the hand-over from the sphere does not show. Lunar light: half Lommel-Seeliger, so the disc stays flat-lit like the Moon's,
// and a sun shadow worked out per vertex by marching through the heights toward the sun, which reaches kilometres where the shadow map reaches metres.
shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
#include "res://shaders/regolith.gdshaderinc"
instance uniform vec3 base = vec3(0.0);   // the chunk's origin in the body's axes, modulo REG_SPAN: where the fine grain is measured from
uniform sampler2D albedo_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_map : filter_linear_mipmap, repeat_enable;
uniform bool has_map = false;
uniform float map_from = 400000.0; uniform float map_full = 1000000.0;   // true distances, metres
instance uniform float scale = 1.0;   // each chunk is drawn with its distances times this, which puts it inside the camera's reach
uniform float near = 20000.0; uniform float squeeze = 1.0;   // then each vertex: true distance within near, distances beyond squeezed evenly, so neighbouring chunks meet without cracks
varying vec3 bp; varying vec3 bn; varying vec3 bdir; varying float vis; varying float sun_vis;
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
void vertex() {
	bdir = vec3(UV.x, UV.y, UV2.x); vis = UV2.y; bp = VERTEX + base; bn = NORMAL;
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;   // once POSITION is written anywhere it must be written everywhere
	if (scale < 1.0) { v /= scale; float t = length(v); v *= t <= near ? 1.0 : (near + (t - near) * squeeze) / t; }   // far chunks only, which cast no shadow that matters
	POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}
void fragment() {
	vec3 col = lin(COLOR.rgb); vec3 n = NORMAL; float d = length(VERTEX) / scale; float sv = vis;
	if (has_map) {
		float w = smoothstep(map_from, map_full, d);
		if (w > 0.0) {
			vec3 p = normalize(bdir); float u1 = atan(p.x, p.z) / 6.2831853 + 0.5, u2 = fract(u1 + 0.5) - 0.5; vec2 uv = vec2(u1, acos(clamp(p.y, -1.0, 1.0)) / 3.14159265); vec2 gx = vec2(abs(dFdx(u1)) < abs(dFdx(u2)) ? dFdx(u1) : dFdx(u2), dFdx(uv.y)), gy = vec2(abs(dFdy(u1)) < abs(dFdy(u2)) ? dFdy(u1) : dFdy(u2), dFdy(uv.y));   /* the smaller of the two longitudes' steps, so the seam does not pick the smallest mip */
			vec3 mc = textureGrad(albedo_map, uv, gx, gy).rgb; vec3 mn = textureGrad(normal_map, uv, gx, gy).rgb * 2.0 - 1.0; vec3 mv = normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * mn);
			col = mix(col, mc, w); n = normalize(mix(n, mv, w)); sv = mix(sv, 1.0, w);
		}
	}
	float px = reg_px(dFdx(bp), dFdy(bp)); if (px < 1.2) {   /* close enough to see the soil itself */
		vec3 m = normalize(bn); vec4 r = regolith(bp, m, px); n = normalize(n - normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * (r.xyz + 1e-7)) * length(r.xyz)); col *= r.w;
	}
	sun_vis = sv; ALBEDO = col; NORMAL = n; ROUGHNESS = 1.0; METALLIC = 0.0; SPECULAR = 0.0; EMISSION = col * 0.0025;
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { float nv = max(dot(NORMAL, VIEW), 0.0); float brdf = mix(nl, 2.0 * nl / (nl + nv + 1e-4), 0.6); DIFFUSE_LIGHT += LIGHT_COLOR / PI * brdf * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0); }
}
