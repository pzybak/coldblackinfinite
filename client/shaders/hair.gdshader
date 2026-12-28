shader_type spatial;
render_mode cull_disabled;
// Hair and brows, dyed. The sheet is divided by its mean, or flat (brows). Grey hairs come one at a time.
uniform sampler2D tex : source_color, filter_linear_mipmap_anisotropic;
uniform vec3 hair : source_color = vec3(0.1, 0.06, 0.04);
uniform float grey = 0.0;
uniform bool flat_ = false;
uniform float cut = 0.4;
void fragment() {
	vec4 t = texture(tex, UV); float strand = fract(sin(floor(UV.x * 900.0) * 12.9898) * 43758.5453); vec3 hc = 0.85 * mix(hair, vec3(dot(hair, vec3(0.25, 0.65, 0.1))), 0.3); vec3 h = mix(hc, vec3(0.42, 0.42, 0.43), grey * mix(1.0, 0.55 + 0.9 * strand, 1.0 - grey));
	ALBEDO = flat_ ? h * 0.7 : h * clamp(dot(t.rgb, vec3(0.333)) / 0.214, 0.3, 2.2); ALPHA = t.a; ALPHA_SCISSOR_THRESHOLD = cut; ROUGHNESS = 0.6; SPECULAR = 0.3;
}
