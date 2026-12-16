shader_type spatial;
render_mode unshaded, shadows_disabled, blend_add, depth_draw_never, cull_disabled, fog_disabled;   // fog would light the whole pane grey
uniform sampler2D tex : source_color, filter_linear; uniform float power = 1.0;
void fragment() { vec4 c = texture(tex, UV); float e = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y)); ALBEDO = c.rgb * c.a * 1.7 * power + vec3(0.0004, 0.001, 0.0008) * power; ALPHA = 1.0; }
