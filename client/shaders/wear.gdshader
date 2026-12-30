shader_type spatial;
// A piece of clothing (art/figures/parts.py). msk: red what is dyed, green what of it are straps and takes their colour; that cloth was baked a neutral grey, so its weave and dirt stay when it is dyed. orm: shade, roughness, metalness.
uniform sampler2D col : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D orm : filter_linear_mipmap_anisotropic;
uniform sampler2D msk : filter_linear_mipmap_anisotropic;
uniform sampler2D weave : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 main : source_color = vec3(0.1);
uniform vec3 straps : source_color = vec3(0.03);
const float GREY = 0.24;

void fragment() {
	vec3 c = texture(col, UV).rgb; vec3 o = texture(orm, UV).rgb; vec2 m = texture(msk, UV).rg; float dyed = smoothstep(0.3, 0.7, m.r), strap = smoothstep(0.3, 0.7, m.g);   // where the two meet it is one or the other, never bare cloth
	vec3 a = mix(main, vec3(dot(main, vec3(0.25, 0.65, 0.1))), 0.35), b = mix(straps, vec3(dot(straps, vec3(0.25, 0.65, 0.1))), 0.25);   // old cloth has lost some of its colour
	vec3 worn = c / GREY; c = mix(c, mix(a, b, strap) * worn, dyed);
	ALBEDO = c; ROUGHNESS = clamp(o.g, 0.12, 1.0); METALLIC = o.b; SPECULAR = 0.4;
	vec3 n = texture(nrm, UV).rgb * 2.0 - 1.0; vec3 w = texture(weave, UV * 34.0).rgb * 2.0 - 1.0; n.xy += w.xy * 0.22 * smoothstep(0.6, 0.8, o.g) * (1.0 - o.b);
	NORMAL_MAP = vec3(n.xy * 0.5 + 0.5, 1.0);
}
