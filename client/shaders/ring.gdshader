shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, shadows_disabled;
uniform vec3 col : source_color = vec3(0.6, 0.55, 0.45); uniform float seed = 0.0; uniform vec3 sun_dir; uniform float inner = 0.55;
varying vec3 lp; varying vec3 wp; uniform vec3 center; uniform float planet_r = 1.0;
float h(float x) { return fract(sin(x * 127.1 + seed) * 43758.5); } float n(float x) { float i = floor(x), f = fract(x); return mix(h(i), h(i + 1.0), f * f * (3.0 - 2.0 * f)); }
void vertex() { lp = VERTEX; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { float r = length(lp.xz); if (r > 1.0 || r < inner) discard; float b = n(r * 40.0) * 0.5 + n(r * 130.0) * 0.3 + n(r * 400.0) * 0.2; float edge = smoothstep(inner, inner + 0.05, r) * smoothstep(1.0, 0.95, r);
	vec3 q = wp - center; float a = dot(q, sun_dir); float sh = a < 0.0 ? smoothstep(planet_r * 0.97, planet_r * 1.03, length(q - sun_dir * a)) : 1.0; ALBEDO = col * (0.5 + b * 0.6) * mix(0.04, 1.0, sh); ALPHA = edge * smoothstep(0.2, 0.7, b) * 0.85; }
