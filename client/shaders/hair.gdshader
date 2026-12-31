shader_type spatial;
render_mode cull_disabled, depth_prepass_alpha;
// Hair and brows, dyed. The sheet is divided by its mean, or flat (brows). Grey hairs come one at a time.
uniform sampler2D tex : source_color, filter_linear_mipmap_anisotropic;
uniform vec3 hair : source_color = vec3(0.1, 0.06, 0.04);
uniform float grey = 0.0;
uniform bool flat_ = false;
uniform float cut = 0.4;
uniform bool matt = false;
uniform float calm = 0.6;
void fragment() {
	vec4 t = texture(tex, UV); float strand = fract(sin(floor(UV.x * 900.0) * 12.9898) * 43758.5453); vec3 hc = 0.85 * mix(hair, vec3(dot(hair, vec3(0.25, 0.65, 0.1))), 0.3); vec3 h = mix(hc, vec3(0.42, 0.42, 0.43), grey * mix(1.0, 0.55 + 0.9 * strand, 1.0 - grey));
	ALBEDO = flat_ ? h * 0.7 : h * clamp(pow(dot(t.rgb, vec3(0.333)) / 0.214, calm), matt ? 0.8 : 0.35, 1.7); if (!FRONT_FACING) { ALBEDO *= matt ? 0.9 : 0.45; if (matt) NORMAL = -NORMAL; }   /* the inside of a head of hair is dark */ ALPHA = smoothstep(cut * 0.4, cut * 1.5, t.a); ROUGHNESS = matt ? 0.95 : 0.6; SPECULAR = matt ? 0.0 : 0.15;
}
