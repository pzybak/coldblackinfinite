shader_type spatial;
render_mode unshaded;
uniform sampler2D tex : source_color, filter_linear; uniform float power = 1.0;
void fragment() { vec2 uv = UV; vec3 c = texture(tex, uv).rgb; c += textureLod(tex, uv, 2.0).rgb * 0.25; float s = 0.88 + 0.12 * sin(uv.y * 420.0); float v = smoothstep(0.0, 0.03, min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)));
	vec3 bg = vec3(0.004, 0.011, 0.010); ALBEDO = (bg + c * s * 1.5) * v * power * (0.97 + 0.03 * sin(TIME * 50.0)); }
