shader_type spatial;
// Scanned surface for modelled parts. UV is in metres. Vertex colour from art/kit.py: r exposed edge, g openness, b part number.
uniform sampler2D col : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D nrm : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D orm : repeat_enable, filter_linear_mipmap_anisotropic;   // height, roughness, metalness
uniform sampler2D grime : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 tint : source_color = vec3(1.0);
uniform vec3 tint2 : source_color = vec3(0.02);
uniform float size = 1.0;        // metres one scan covers
uniform bool paint = false;      // recolour the scan as paint over metal, using its chips
uniform float chips = 0.5;       // how much of the scan's own damage shows
uniform float edges = 1.0;       // paint worn off exposed edges
uniform float dirt = 0.7;
uniform float rough_mul = 1.0;
uniform float rough_add = 0.0;
uniform float bump = 1.0;
uniform float stripes = 0.0;     // hazard stripe width in metres
uniform float metal_mul = 1.0;
uniform float print = 0.0;       // rows of small print, this far apart in metres
uniform float wet = 0.0;         // standing water in the low places, 0 to 1
uniform bool recolor = false;    // keep only the light and dark of the scan and colour it with the tint

float hsh(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float lump(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hsh(i), hsh(i + vec2(1, 0)), f.x), mix(hsh(i + vec2(0, 1)), hsh(i + vec2(1, 1)), f.x), f.y); }
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	vec2 uv = UV / size; vec3 c = texture(col, uv).rgb; vec3 o = texture(orm, uv).rgb; float part = COLOR.b;
	float g1 = texture(grime, UV / 1.35 + part).r, g2 = texture(grime, UV.yx / 0.31 + part * 3.0).r; float n1 = clamp((g1 - 0.62) * 3.2, 0.0, 1.0), n2 = clamp((g2 - 0.62) * 3.2, 0.0, 1.0);
	vec3 a; float m, r;
	if (paint) {
		vec3 p = tint; if (stripes > 0.0) p = mix(tint, tint2, smoothstep(0.48, 0.5, abs(fract((UV.x + UV.y) / (stripes * 2.83)) - 0.5) * 2.0));
		p *= mix(0.86, 1.1, part) * mix(0.84, 1.08, n1); p = mix(p, p * vec3(1.02, 0.97, 0.86), n2 * 0.5);
		if (print > 0.0) { vec2 q = UV / print; float row = floor(q.y); float word = fract(sin(floor(q.x * 1.7 + row * 3.3) * 91.7 + row * 17.3) * 4375.5); p = mix(p, vec3(0.03), step(0.35, fract(q.y)) * step(fract(q.y), 0.78) * step(0.28, word) * step(0.18, fract(q.x * 1.7 + row * 3.3)) * (0.6 + 0.4 * step(0.4, fract(q.x * 9.0)))); }
		float k = smoothstep(0.35, 0.65, o.b) * smoothstep(1.25 - chips * 0.9, 1.35 - chips * 0.9, n1 * 0.7 + n2 * 0.4);
		k = max(k, smoothstep(0.42, 0.62, COLOR.r * (0.25 + 0.75 * n2 + 0.3 * n1)) * edges);
		a = mix(p, vec3(0.36, 0.35, 0.335) * mix(0.7, 1.1, n2), k); m = k * 0.95; r = mix(0.42 + 0.22 * n1 + 0.1 * n2, 0.42 + 0.2 * n2, k);
	} else { if (recolor) c = vec3(clamp(0.75 + (dot(c, vec3(0.333)) - 0.012) * 6.0, 0.55, 1.3)); a = c * tint * mix(0.88, 1.08, part); m = o.b * metal_mul; r = clamp(o.g * rough_mul + rough_add + (n1 - 0.5) * 0.16, 0.06, 1.0); a *= mix(0.86, 1.06, n1); }
	float open = COLOR.g; float d = smoothstep(0.86, 0.3, open + (n2 - 0.5) * 0.35 + (n1 - 0.5) * 0.25) * dirt; d = max(d, smoothstep(0.62, 1.0, 1.0 - n1) * 0.18 * dirt);
	a = mix(a, vec3(0.028, 0.022, 0.016), d * 0.85); m *= 1.0 - d * 0.85; r = mix(r, 0.88, d);
	float pool = 0.0; if (wet > 0.0) { float w1 = lump(lp.xz / 1.7 + 53.1) * 0.55 + lump(lp.xz / 0.62 + 79.7) * 0.28 + lump(lp.xz / 0.21 + 150.0) * 0.08 + o.r * 0.09 - wet; pool = smoothstep(0.02, -0.02, w1); float damp = smoothstep(0.16, -0.02, w1); a *= mix(1.0, 0.42, damp); r = mix(mix(r, 0.22, damp), 0.035, pool); m *= 1.0 - damp; }
	ALBEDO = a; METALLIC = m; ROUGHNESS = r; NORMAL_MAP = texture(nrm, uv).rgb; NORMAL_MAP_DEPTH = bump * (1.0 - pool); AO = mix(1.0, open, 0.75); AO_LIGHT_AFFECT = 0.25; SPECULAR = 0.5;
}
