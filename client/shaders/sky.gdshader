shader_type sky;
#include "res://shaders/skyfn.gdshaderinc"
void sky() { COLOR = sky_at(normalize(to_space * EYEDIR)) * bright; }
