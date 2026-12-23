shader_type canvas_item;
// Behind the hub: the game blurred, a little desaturated, darkened toward the edges. fade runs 0 to 1 as it opens.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap; uniform float fade = 1.0;
void fragment() {
	vec3 c = textureLod(screen, SCREEN_UV, 2.3).rgb; float g = dot(c, vec3(0.299, 0.587, 0.114)); c = mix(vec3(g), c, 0.7);
	float r = clamp(length((SCREEN_UV - 0.5) * 2.0) / 1.41421, 0.0, 1.0); c = mix(c, vec3(4.0, 6.0, 9.0) / 255.0, mix(0.45, 0.85, r));
	COLOR = vec4(c, fade);
}
