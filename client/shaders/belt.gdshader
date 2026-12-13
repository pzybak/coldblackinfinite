shader_type spatial;
// A moving floor: ribbed rubber that runs along the strip, with an arrow now and then. UV is in metres.
uniform float speed = 1.7; uniform sampler2D grime : source_color, filter_linear_mipmap_anisotropic, repeat_enable; varying vec2 m;
void vertex() { m = UV; }
void fragment() {
	float u = m.x, v = m.y - TIME * speed; float w = fwidth(u * 40.0) + 1e-4, keep = clamp(1.2 - w, 0.0, 1.0); float rib = mix(0.5, smoothstep(0.25, 0.45, abs(fract(u * 40.0) - 0.5) * 1.0), keep);
	float a = mod(v, 6.0) - 1.2 + abs(u - 0.55) * 0.9; float arrow = (1.0 - smoothstep(0.1, 0.1 + fwidth(v) * 1.5, abs(a))) * (1.0 - smoothstep(0.3, 0.32, abs(u - 0.55))); float seam = 1.0 - smoothstep(0.01, 0.01 + fwidth(v), abs(mod(v, 12.0) - 4.0)); float g = texture(grime, vec2(u, v) * 0.5).r;
	ALBEDO = mix(vec3(0.018) * (0.55 + 0.9 * rib) * (0.7 + 0.6 * g), vec3(0.42, 0.33, 0.14), arrow * 0.75) * (1.0 - 0.7 * seam); ROUGHNESS = 0.62 + 0.2 * g; SPECULAR = 0.35;
}
