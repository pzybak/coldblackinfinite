shader_type spatial;
// A person's clothes, baked by art/people/light.py: orm holds the mask of the wearer's own colour, roughness and metalness.
uniform sampler2D col : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D orm : filter_linear_mipmap_anisotropic;
uniform sampler2D glow : source_color, filter_linear_mipmap;
uniform sampler2D weave : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 tint : source_color = vec3(0.55, 0.08, 0.013);
uniform float shine = 2.0;

void fragment() {
	vec3 c = texture(col, UV).rgb; vec3 o = texture(orm, UV).rgb; float own = smoothstep(0.35, 0.65, o.r); float l = dot(c, vec3(0.3, 0.6, 0.1));
	ALBEDO = mix(c, tint * clamp(l / 0.11, 0.45, 1.3), own); ROUGHNESS = clamp(o.g, 0.12, 1.0); METALLIC = o.b; SPECULAR = 0.4;
	vec3 n = texture(nrm, UV).rgb * 2.0 - 1.0; vec3 w = texture(weave, UV * 34.0).rgb * 2.0 - 1.0; n.xy += w.xy * 0.22 * smoothstep(0.6, 0.8, o.g) * (1.0 - o.b);
	NORMAL_MAP = vec3(n.xy * 0.5 + 0.5, 1.0); EMISSION = texture(glow, UV).rgb * shine;
}
