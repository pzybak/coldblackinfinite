shader_type canvas_item;
// Behind the pages that change a look: the game blurred, washed out and dark, darker still at both sides, with a soft light behind the person, as in the approved mockups.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
void fragment() {
	vec3 c = textureLod(screen, SCREEN_UV, 3.2).rgb; float g = dot(c, vec3(0.299, 0.587, 0.114)); c = mix(vec3(g), c, 0.6) * 0.55; vec3 dark = vec3(4.0, 6.0, 9.0) / 255.0;
	float x = UV.x, k = x < 0.38 ? mix(0.92, 0.5, x / 0.38) : x < 0.62 ? 0.5 : mix(0.5, 0.9, (x - 0.62) / 0.38); c = mix(c, dark, k);
	vec2 d = (UV - vec2(0.4625, 0.5)) * vec2(6.15, 2.3); c = mix(c, vec3(0.59, 0.67, 0.76), 0.2 * smoothstep(0.68, 0.0, length(d) * 0.5)); COLOR = vec4(c, 1.0);
}
