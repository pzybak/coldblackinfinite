shader_type canvas_item;
// Paint on a hull: worn, and lit from wherever the star is on screen.
uniform vec2 sun = vec2(0.8, 0.4); uniform float light = 1.0; uniform vec3 warm : source_color = vec3(1.0, 0.86, 0.68);
varying vec2 lp;
float h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void vertex() { lp = VERTEX; }
void fragment() {
	vec2 d = (SCREEN_UV - sun) * vec2(1.78, 1.0); float f = exp(-dot(d, d) * 1.7);
	float wear = n(lp * vec2(0.05, 0.35)) * 0.55 + n(lp * 0.6) * 0.3 + n(lp * 2.1) * 0.15; float chip = smoothstep(0.74, 0.8, wear);
	vec3 c = mix(vec3(0.50, 0.53, 0.56), warm * 1.05, f * light); COLOR = vec4(c * (0.35 + 0.65 * light) * (0.9 + 0.1 * n(lp * 0.9)), COLOR.a * (1.0 - chip * 0.8));
}
