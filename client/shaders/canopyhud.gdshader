shader_type spatial;
render_mode unshaded, shadows_disabled, blend_add, depth_draw_never, cull_back, fog_disabled;   // the canopy's panes from inside: they show the marks where the eye sees the world behind them (client/src/CanopyHud.cs)
uniform sampler2D tex : source_color, filter_linear; uniform float power = 1.0;
void fragment() { vec4 c = texture(tex, SCREEN_UV); ALBEDO = c.rgb * c.a * 1.7 * power; ALPHA = 1.0; }
