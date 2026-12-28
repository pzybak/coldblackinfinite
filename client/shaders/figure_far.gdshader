shader_type spatial;
// The rough body of a person (art/figures/fars.py): its corners say what is there, and the colours are those of the look. Red the top, green the trousers, blue skin, no alpha hair, black boots.
uniform vec3 top : source_color = vec3(0.1);
uniform vec3 legs : source_color = vec3(0.08);
uniform vec3 skin : source_color = vec3(0.4, 0.25, 0.18);
uniform vec3 hair : source_color = vec3(0.05);
uniform vec3 boots : source_color = vec3(0.02);
void fragment() { float h = 1.0 - COLOR.a, r = COLOR.r, g = COLOR.g, b = COLOR.b; ALBEDO = (top * r + legs * g + skin * b + hair * h) * 0.75 + boots * clamp(1.0 - r - g - b - h, 0.0, 1.0); ROUGHNESS = 0.85; SPECULAR = 0.3; }
