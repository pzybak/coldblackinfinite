shader_type canvas_item;
// Behind the pause menu: the game blurred, washed out and darker, as in the approved mockups (blur 6 px, saturation 0.6, brightness 0.7). fade runs 0 to 1 as it opens.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap; uniform float fade = 1.0;
void fragment() {
	vec3 c = textureLod(screen, SCREEN_UV, 2.6).rgb; float g = dot(c, vec3(0.299, 0.587, 0.114)); c = mix(vec3(g), c, 0.6) * 0.7;
	COLOR = vec4(c, fade);
}
