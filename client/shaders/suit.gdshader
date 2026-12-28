shader_type spatial;
// A pressure suit, painted (art/figures/light.py with SUIT=1). id1: red the fabric, green the hard parts, blue the bands; id2: red the helmet's shell, green the oxygen tank, blue the lamp on one side; id3: red the lamp on the other.
// crest, stripe and tape hold one pattern in each channel.
uniform sampler2D col : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D orm : filter_linear_mipmap_anisotropic;
uniform sampler2D glow : source_color, filter_linear_mipmap;
uniform sampler2D weave : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D id1 : filter_linear_mipmap_anisotropic;
uniform sampler2D id2 : filter_linear_mipmap_anisotropic;
uniform sampler2D id3 : filter_linear_mipmap;
uniform sampler2D crest : filter_linear_mipmap_anisotropic;
uniform sampler2D stripe : filter_linear_mipmap_anisotropic;
uniform sampler2D tape : filter_linear_mipmap_anisotropic;
uniform vec3 fabric : source_color; uniform vec3 hard : source_color; uniform vec3 bands : source_color; uniform vec3 shell : source_color; uniform vec3 tank : source_color; uniform vec3 crest_c : source_color; uniform vec3 stripe_c : source_color; uniform vec3 lamp : source_color;
uniform vec3 crest_on; uniform vec3 stripe_on; uniform vec2 tape_on; uniform vec2 lamps = vec2(1.0);
uniform float shine = 2.0;
vec3 worn(vec3 c, vec3 to, float was) { return to * clamp(dot(c, vec3(0.25, 0.65, 0.1)) / was, 0.25, 1.5); }

void fragment() {
	vec3 c = texture(col, UV).rgb; vec3 o = texture(orm, UV).rgb; vec3 a = smoothstep(0.3, 0.7, texture(id1, UV).rgb); vec3 b = smoothstep(0.3, 0.7, texture(id2, UV).rgb); float l3 = smoothstep(0.3, 0.7, texture(id3, UV).r); vec3 c0 = c;
	c = mix(c, worn(c0, fabric, 0.33), a.r); c = mix(c, worn(c0, hard, 0.35), a.g); c = mix(c, worn(c0, bands, 0.10), a.b); c = mix(c, worn(c0, tank, 0.11), b.g);
	float k = dot(c0, vec3(0.25, 0.65, 0.1)) < 0.2 && c0.r > c0.b * 2.0 ? 0.10 : 0.35; c = mix(c, worn(c0, shell, k), b.r);
	c = mix(c, worn(c0, crest_c, k), smoothstep(0.3, 0.7, dot(texture(crest, UV).rgb, crest_on)) * b.r); c = mix(c, worn(c0, stripe_c, 0.33), smoothstep(0.3, 0.7, dot(texture(stripe, UV).rgb, stripe_on)));
	float t = smoothstep(0.3, 0.7, dot(texture(tape, UV).rg, tape_on)); c = mix(c, vec3(0.62, 0.64, 0.62), t);
	ALBEDO = c; ROUGHNESS = mix(clamp(o.g, 0.12, 1.0), 0.28, t); METALLIC = mix(o.b, 0.35, t); SPECULAR = 0.4;
	vec3 n = texture(nrm, UV).rgb * 2.0 - 1.0; vec3 w = texture(weave, UV * 34.0).rgb * 2.0 - 1.0; n.xy += w.xy * 0.22 * smoothstep(0.6, 0.8, o.g) * (1.0 - o.b); NORMAL_MAP = vec3(n.xy * 0.5 + 0.5, 1.0);
	float side = max(b.b, l3); vec3 g = texture(glow, UV).rgb; float on = b.b * lamps.x + l3 * lamps.y; EMISSION = mix(g * shine, g.g * lamp * shine * on, side); if (side > 0.5 && on < 0.5) ALBEDO = vec3(0.25);
}
