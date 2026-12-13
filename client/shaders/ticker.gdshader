shader_type spatial;
render_mode unshaded, shadows_disabled;
// A strip of lamps that a line of text runs along. Each lamp takes one sample of the text, so letters are built from dots.
uniform sampler2D tex : source_color, filter_linear, repeat_enable; uniform float metres = 10.0; uniform float turns = 1.0; uniform float start = 0.0; uniform float rows = 28.0; uniform float speed = 0.045; uniform float gain = 2.0;
void fragment() {
	vec2 cells = vec2(floor(metres * rows / 0.4), rows); vec2 g = UV * cells; vec2 c = (floor(g) + 0.5) / cells; float step_ = turns / cells.x; float u = c.x * turns + start + floor(TIME * speed / step_) * step_;
	vec3 t = texture(tex, vec2(u, c.y)).rgb; float px = max(fwidth(g.x), fwidth(g.y)); float d = length(fract(g) - 0.5); float dot_ = mix(smoothstep(0.46, 0.3, d), 0.42, clamp(px * 1.4, 0.0, 1.0));
	ALBEDO = (t * gain + vec3(0.012, 0.009, 0.006)) * dot_;
}
