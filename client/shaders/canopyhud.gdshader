shader_type spatial;
render_mode unshaded, shadows_disabled, blend_add, depth_draw_never, cull_back, fog_disabled;   // one pane of the canopy from inside, with its marks on the glass (client/src/CanopyHud.cs)
uniform sampler2D tex : source_color, filter_linear, repeat_disable;
void fragment()
{
	// nine samples over what one pixel covers: from the back of the cabin the picture is drawn many times smaller than it is
	vec4 c = vec4(0.0); vec2 a = dFdx(UV) / 3.0, b = dFdy(UV) / 3.0;
	for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { vec4 s = texture(tex, UV + a * float(i) + b * float(j)); c += vec4(s.rgb * s.a, s.a); }
	ALBEDO = c.rgb / 9.0 * 1.7; ALPHA = 1.0;
}
