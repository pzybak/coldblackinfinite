// The sea near the eye (client/src/GroundWater.cs): a surface at sea level over the bed drawn at its true depth. How much of the bed shows goes by how much water the eye looks through,
// read from the depth of what is behind; the sky in it by Fresnel; the sun's glint as on the ground's far water; a little foam where it is only a hand deep.
shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_never, ambient_light_disabled, shadows_disabled;
#include "res://shaders/regolith.gdshaderinc"
#include "res://shaders/clouds.gdshaderinc"
uniform vec3 sky_light = vec3(0.0); uniform float cover = 0.0; uniform float cloud_h = 3.0; uniform float seed = 0.0; uniform float hours = 0.0; uniform float radius = 1000.0; uniform vec3 sun_body = vec3(0.0, 1.0, 0.0); uniform float eye_shade = 1.0; uniform float secs = 0.0; uniform float eye_sun = 1.0;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
instance uniform vec3 base = vec3(0.0); instance uniform float scale = 1.0; uniform float near = 20000.0; uniform float squeeze = 1.0;
varying vec3 bp; varying vec3 bdir; varying float sun_vis; varying float rough;
void vertex() {
	bdir = vec3(UV.x, UV.y, UV2.x); bp = VERTEX + base;
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; if (scale < 1.0) { v /= scale; float t = length(v); v *= t <= near ? 1.0 : (near + (t - near) * squeeze) / t; }
	POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}
void fragment() {
	float d = length(VERTEX), px = reg_px(dFdx(bp), dFdy(bp)); vec3 up = normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * bdir);
	// waves: the same as the far water's, so the two agree where they meet
	vec3 g = vec3(0.0); const vec3 K[8] = { vec3(2, 1, 1), vec3(-1, 3, 2), vec3(4, -2, 5), vec3(-7, 5, 3), vec3(11, 4, -9), vec3(-13, 17, 8), vec3(29, -19, 23), vec3(-37, 41, 31) };
	for (int i = 0; i < 8; i++) { float k = length(K[i]) * 0.0981748; g += K[i] / length(K[i]) * cos(dot(K[i], bp) * 0.0981748 + secs * sqrt(9.0 * k)) * 0.07 * reg_w(6.2831853 / k, px); }
	vec3 b = normalize(bdir); g -= b * dot(b, g); vec3 n = normalize(up - mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * g); if (!FRONT_FACING) n = -n;
	// how much water lies between the surface and what is behind it
	float z = texture(depth_tex, SCREEN_UV).r; vec4 bv = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); bv.xyz /= bv.w; float thick = max(length(bv.xyz) - d, 0.0), down = thick * abs(dot(normalize(VERTEX), up));
	float fr = min(0.02 + 0.98 * pow(1.0 - max(dot(n, VIEW), 0.0), 5.0), 0.8);
	vec3 deep = vec3(0.006, 0.028, 0.040), shallow = vec3(0.05, 0.11, 0.10); float murk = 1.0 - exp(-thick * 0.22);
	float foam = smoothstep(0.18, 0.0, down) * (0.55 + 0.45 * sin(dot(bp, vec3(0.9, 0.7, 1.1)) * 0.8 + secs * 1.3)) * smoothstep(60.0, 5.0, d);
	vec3 col = mix(shallow, deep, smoothstep(0.0, 8.0, down)); col = mix(col, vec3(0.75, 0.77, 0.76), foam * 0.6);
	float sv = 1.0; if (cover > 0.0) { float ms = max(dot(b, sun_body), 0.06); sv *= (1.0 - 0.8 * cl_cover(normalize(b + (sun_body - b * ms) * cloud_h / (radius * ms)), seed, cover, hours, radius, 0.4)) / max(eye_shade, 0.1); }
	sun_vis = sv / max(eye_sun, 0.002); rough = mix(0.10, 0.22, smoothstep(0.05, 30.0, px));
	ALBEDO = col; NORMAL = n; ROUGHNESS = 1.0; METALLIC = 0.0; SPECULAR = 0.0; ALPHA = clamp(max(murk, fr) + foam * 0.5, 0.0, 1.0) * smoothstep(0.0, 0.04, down);
	EMISSION = col * sky_light * 0.6 + sky_light * fr * 1.2;
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { float nv = max(dot(NORMAL, VIEW), 0.0); vec3 h = normalize(LIGHT + VIEW); float nh = max(dot(NORMAL, h), 0.0), a2 = rough * rough, q = nh * nh * (a2 - 1.0) + 1.0;
		SPECULAR_LIGHT += LIGHT_COLOR / PI * ATTENUATION * sun_vis * nl * min(a2 / (q * q * 4.0 * max(nv, 0.15)), 80.0) * (0.02 + 0.98 * pow(1.0 - max(dot(VIEW, h), 0.0), 5.0)); DIFFUSE_LIGHT += LIGHT_COLOR / PI * nl * ATTENUATION * sun_vis * 0.6; }
}
