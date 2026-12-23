// The black hole at the galaxy's middle (client/src/HoleView.cs): its shadow, its disc of hot gas, and everything behind it bent round it, traced ray by ray through Schwarzschild's geometry.
// Lengths are in horizon radii (rs). A ray is followed back from the eye: far from the hole its bend is worked out in one go (weak lensing, 2 rs over the miss distance in all); inside lens_r it is stepped
// along the true path of light (x'' = -3/2 h² x / r⁵, h its angular momentum), crossing the disc's plane as often as it goes round. Light that falls inside the horizon is black.
// The disc glows by Shakura and Sunyaev's law (flux as r⁻³(1 − √(r_in/r))), shifted by its own speed and the hole's pull: g = √(1 − 3/(2r)) / (1 − Ω L), so the side coming toward the eye is brighter and whiter.
// What lies behind is read from the picture where the bent ray still lands on it, and from the sky's own sums (skyfn.gdshaderinc) where it lands off the screen or behind the cockpit.
shader_type spatial;
render_mode unshaded, blend_mix, depth_test_disabled, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
#include "res://shaders/skyfn.gdshaderinc"
#include "res://shaders/holefn.gdshaderinc"
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 hole;                 // the hole from the eye, in the picture's axes, rs
uniform float hole_at = 30000.0;   // how far off the hole is drawn: anything drawn nearer stands in front of it
uniform float lens_r = 40.0;       // inside this the ray is stepped along
uniform float pix = 0.0013;        // radians a pixel
uniform float shown = 1.0;
uniform float fog_t = 1.0;         // how much of what lies beyond the cockpit's own haze comes through it: the picture has it already, the disc and the sky worked out here do not

void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }

// What lies behind along a direction: the picture where the bent ray lands on it and nothing nearer stands there, else the sky.
vec3 behind(vec3 d, mat4 view, mat4 proj, mat4 iproj) {
	vec3 vv = mat3(view) * d; float k = 0.0; vec3 pic = vec3(0.0);
	if (vv.z < -0.01) { vec4 c = proj * vec4(vv, 1.0); vec2 uv = c.xy / c.w * 0.5 + 0.5; float m = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
		if (m > 0.0) { vec2 px = vec2(1.5) / vec2(textureSize(depth_tex, 0)); float z = max(max(texture(depth_tex, uv).r, texture(depth_tex, uv + vec2(px.x, 0.0)).r), max(texture(depth_tex, uv - vec2(px.x, 0.0)).r, max(texture(depth_tex, uv + vec2(0.0, px.y)).r, texture(depth_tex, uv - vec2(0.0, px.y)).r)));   /* the nearest of five: the edge of a strut is not let through */ vec4 q = iproj * vec4(uv * 2.0 - 1.0, max(z, 1e-7), 1.0); if (z <= 0.0 || length(q.xyz / q.w) >= hole_at * 0.98) { k = smoothstep(0.0, 0.03, m); pic = textureLod(screen_tex, uv, 0.0).rgb; } } }
	return k >= 1.0 ? pic : mix(sky_at(normalize(to_space * d)) * bright * fog_t, pic, k);
}

void fragment() {
	if (shown <= 0.0) discard;
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v4 = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, max(z, 1e-7), 1.0); vec3 vd = v4.xyz / v4.w;
	if (z > 0.0 && length(vd) < hole_at * 0.98) discard;   // a ship, a station or the cockpit in front of it
	vec3 v = normalize(mat3(INV_VIEW_MATRIX) * vd), x = -hole; float s1 = dot(x, v), b = length(cross(x, v)), rc = length(x); vec3 pc = x - v * s1;
	if (rc > lens_r && (b > lens_r || s1 >= 0.0)) {   // never inside: bent in one go
		float a = (1.0 - s1 / sqrt(s1 * s1 + b * b)) / b; if (a < pix * 0.25) discard;
		ALBEDO = behind(bend(v, pc, a), VIEW_MATRIX, PROJECTION_MATRIX, INV_PROJECTION_MATRIX);
	} else {
		if (rc > lens_r) { float se = -sqrt(lens_r * lens_r - b * b); float a = ((1.0 - s1 / sqrt(s1 * s1 + b * b)) - (1.0 - se / sqrt(se * se + b * b))) / b; x = x + v * (se - s1); v = bend(v, pc, a); }   // to the edge, bent on the way
		vec3 hv = cross(x, v); float h2 = dot(hv, hv), lz = -dot(hv, axis); vec3 col = vec3(0.0); float through = 1.0; bool lost = true;
		for (int i = 0; i < 360; i++) {
			float r = length(x); if (r < 1.0) break; if (r > lens_r * 1.01 && dot(x, v) > 0.0) { lost = false; break; }
			float dt = clamp(0.11 * (r - 0.85), 0.012, 6.0); vec3 acc = -1.5 * h2 * x / pow(r, 5.0); vec3 xn = x + v * dt + 0.5 * acc * dt * dt; float rn = length(xn); vec3 an = -1.5 * h2 * xn / pow(max(rn, 0.5), 5.0); v += 0.5 * (acc + an) * dt;
			float d0 = dot(x, axis), d1 = dot(xn, axis); if (d0 * d1 < 0.0) { vec4 g = gas(mix(x, xn, d0 / (d0 - d1)), lz); col += through * g.rgb; through *= 1.0 - g.a; if (through < 0.01) break; }
			x = xn;
		}
		vec3 back = vec3(0.0); if (!lost && through >= 0.01) { vec3 vn = normalize(v); back = behind(bend(vn, x - vn * dot(x, vn), rest(x, vn)), VIEW_MATRIX, PROJECTION_MATRIX, INV_PROJECTION_MATRIX); }
		ALBEDO = col * fog_t + through * back;
	}
	ALPHA = shown;
}
