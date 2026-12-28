shader_type spatial;
// The rough body of somebody in a pressure suit: colours at its corners, alpha 0 where the bands are.
uniform vec3 fabric : source_color = vec3(0.4);
uniform vec3 bands : source_color = vec3(0.5, 0.1, 0.02);
void fragment() { float l = dot(COLOR.rgb, vec3(0.25, 0.65, 0.1)); ALBEDO = mix(bands, mix(COLOR.rgb, fabric * l / 0.3, smoothstep(0.1, 0.25, l)), COLOR.a); ROUGHNESS = 0.8; SPECULAR = 0.3; }
