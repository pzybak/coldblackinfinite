shader_type spatial;
render_mode depth_draw_opaque;
// Skin (art/figures/heads.py): the sheets are divided by their own mean, so the tone alone sets the colour. Corner colours: red where a beard grows, green the lips, blue the scalp.
uniform sampler2D young : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D grown : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D aged : source_color, filter_linear_mipmap_anisotropic;
uniform vec3 tone : source_color = vec3(0.6, 0.4, 0.3);
uniform vec3 hair : source_color = vec3(0.1, 0.06, 0.04);
uniform float age = 0.0;
uniform float stubble = 0.0;
uniform float scalp = 0.0;
uniform bool head = true;

/* how far the scalp is drawn in under hair or a hat, in metres: they were shaped on the first head, and others come through at the back */
uniform float tuck = 0.0;
void vertex() { if (head) VERTEX -= NORMAL * tuck * smoothstep(0.25, 0.9, COLOR.b); }

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
	vec3 y = texture(young, UV).rgb; vec3 c = y;
	if (head) { c = age < 0.5 ? mix(y, texture(grown, UV).rgb, age * 2.0) : mix(texture(grown, UV).rgb, texture(aged, UV).rgb, age * 2.0 - 1.0); }
	if (head) { c = mix(vec3(dot(c, vec3(0.3, 0.55, 0.15))), c, 0.6); c = mix(c, vec3(0.2), smoothstep(0.05, 0.8, COLOR.a) * 0.9); }   /* the sheets have cropped hair of their own on the scalp, and the colour of the skin they came from */
	c = min(tone * 0.86 * c / 0.214, vec3(0.8));
	if (head) {
		c = mix(c, c * vec3(1.0, 0.72, 0.7), COLOR.g * 0.6);
		float far = clamp(length(fwidth(UV)) * 500.0, 0.0, 1.0); float dots = mix(step(0.45, hash(floor(UV * 1500.0))), 0.55, far);
		float grown_ = max(COLOR.r * stubble * 0.75, smoothstep(0.1, 1.0, COLOR.b) * scalp); c = mix(c, hair * 0.8, clamp(grown_ * dots, 0.0, 0.95));
	}
	ALBEDO = c; ROUGHNESS = 0.6; SPECULAR = 0.35; SSS_STRENGTH = 0.2;
}
