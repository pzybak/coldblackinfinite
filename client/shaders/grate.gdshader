shader_type spatial;
render_mode cull_disabled;
// Steel grating: bearing bars one way, cross bars the other, holes you can see the drop through. UV is in metres.
uniform vec3 tint : source_color = vec3(0.16); uniform sampler2D grime : source_color, repeat_enable, filter_linear_mipmap_anisotropic; uniform vec2 pitch = vec2(0.036, 0.1);
void fragment() {
	vec2 g = UV / pitch, w = fwidth(g); vec2 d = abs(fract(g) - 0.5); float bar = max(step(0.36, d.x), step(0.45, d.y)); float far_ = smoothstep(0.45, 1.1, max(w.x, w.y));
	float n = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)))); if (mix(bar, step(n, 0.46), far_) < 0.5) discard;
	float dirt = texture(grime, UV / 1.3).r; float edge = COLOR.r; ALBEDO = mix(tint * mix(0.5, 1.2, dirt), vec3(0.3, 0.29, 0.28), edge * 0.5) * mix(0.5, 1.0, COLOR.g); METALLIC = 0.6; ROUGHNESS = 0.55 + 0.25 * dirt; AO = COLOR.g;
}
