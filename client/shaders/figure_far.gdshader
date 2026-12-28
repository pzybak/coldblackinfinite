shader_type spatial;
// The rough body of a person: colours at its corners, alpha 0 where the wearer's own colour goes.
uniform vec3 tint : source_color = vec3(0.55, 0.08, 0.013);
void fragment() { ALBEDO = mix(tint, COLOR.rgb, COLOR.a); ROUGHNESS = 0.8; SPECULAR = 0.3; }
