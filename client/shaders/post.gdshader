shader_type canvas_item;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap; uniform float hurt = 0.0; uniform float blur = 0.0; uniform float suffocate = 0.0; uniform float cold = 0.0; uniform float fade = 0.0; uniform float visor = 0.0;
float h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
void fragment() {
	vec2 uv = SCREEN_UV; vec2 c = uv - 0.5; float r = dot(c, c); float ca = 0.0008 + hurt * 0.006 + blur * 0.004; float lod = blur * 3.5;
	vec3 col = vec3(textureLod(screen, uv + c * ca, lod).r, textureLod(screen, uv, lod).g, textureLod(screen, uv - c * ca, lod).b);
	col *= 1.0 - smoothstep(0.16, 0.62, r) * 0.55; float g = dot(col, vec3(0.3, 0.6, 0.1));
	col = mix(col, vec3(g), suffocate * 0.85); col *= 1.0 - smoothstep(0.32 - 0.3 * max(suffocate, blur * 0.7), 0.45, r) * max(suffocate, blur * 0.7);
	col = mix(col, vec3(0.5, 0.02, 0.01), hurt * smoothstep(0.05, 0.4, r) * 0.6); float fr = smoothstep(0.35, 0.8, h(floor(uv * vec2(240.0, 135.0))) * 0.4 + r * 2.0); col = mix(col, vec3(0.6, 0.75, 0.85), cold * fr * 0.4);
	col *= 1.0 - visor * smoothstep(0.27, 0.42, r) * 0.65; col += (h(uv * 900.0 + fract(TIME) * 31.0) - 0.5) * 0.022; COLOR = vec4(col * (1.0 - fade), 1.0);
}
