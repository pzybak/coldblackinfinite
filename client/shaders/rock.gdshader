// Loose rock on a body's ground (client/src/RockView.cs). Each instance: COLOR the rock's own colour (sRGB), INSTANCE_CUSTOM x how much sun its spot gets, y how far off it is drawn, z a number of its own.
// Lit like the ground it lies on (ground.gdshader), with soil settled on what faces up.
shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;
#include "res://shaders/regolith.gdshaderinc"
uniform float rough = 1.0; uniform vec3 sky_light = vec3(0.0); uniform float eye_sun = 1.0;   // as the ground's: the dimming for the eye in the body's shadow, put back
varying vec3 bp; varying vec3 bn; varying flat vec4 own; varying float sun_vis;
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
void vertex() {
	own = INSTANCE_CUSTOM; mat3 m = mat3(MODEL_MATRIX); vec3 s2 = vec3(dot(m[0], m[0]), dot(m[1], m[1]), dot(m[2], m[2])); NORMAL = normalize(NORMAL / s2);   /* the engine turns normals by the stretched axes; this undoes the stretch twice over, which is right */
	float far = length((VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz); VERTEX *= smoothstep(own.y, own.y * 0.8, far);   // rocks at the edge of their reach shrink into the ground rather than pop
	bp = VERTEX * sqrt(s2); bn = NORMAL;
}
void fragment() {
	vec3 q = mod(bp + own.z * 61.0, REG_SPAN), n = normalize(bn); float px = reg_px(dFdx(bp), dFdy(bp));
	vec3 g = vec3(0.0); float b = 1.0, w; w = reg_w(0.5, px); if (w > 0.0) { vec4 a = reg_n(q * 2.0, 128, 31u); g += a.xyz * 0.22 * w; b += a.w * 0.2 * w; } w = reg_w(0.125, px); if (w > 0.0) { vec4 a = reg_n(q * 8.0, 512, 32u); g += a.xyz * 0.22 * w; b += a.w * 0.2 * w; } w = reg_w(0.03125, px); if (w > 0.0) { vec4 a = reg_n(q * 32.0, 2048, 33u); g += a.xyz * 0.2 * w; b += a.w * 0.3 * w; }
	g -= n * dot(g, n); vec3 bent = normalize(n - g * rough); vec3 nv = normalize(NORMAL + (VIEW_MATRIX * MODEL_MATRIX * vec4(normalize(bent - n + 1e-6) * length(bent - n) / max(length(MODEL_MATRIX[0].xyz), 1e-4), 0.0)).xyz);
	vec3 soil = lin(COLOR.rgb), stone = soil * 0.72 * (0.85 + 0.3 * own.z); float dust = smoothstep(0.72, 0.95, bent.y + (b - 1.0) * 0.8); ALBEDO = mix(stone, soil, dust * 0.8) * b;
	sun_vis = own.x / max(eye_sun, 0.002); NORMAL = nv; ROUGHNESS = 1.0; METALLIC = 0.0; SPECULAR = 0.0; EMISSION = ALBEDO * (0.0025 + sky_light * (0.6 + 0.4 * n.y));
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { float nv = max(dot(NORMAL, VIEW), 0.0); float brdf = mix(nl, 2.0 * nl / (nl + nv + 1e-4), 0.35); DIFFUSE_LIGHT += LIGHT_COLOR / PI * brdf * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0); }
}
