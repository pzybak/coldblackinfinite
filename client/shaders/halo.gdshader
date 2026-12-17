shader_type spatial;
render_mode unshaded, blend_add, cull_front, shadows_disabled, depth_draw_never;
uniform vec3 sun_dir; uniform vec3 col : source_color = vec3(0.4, 0.6, 1.0); uniform float strength = 1.0; uniform float air_drawn = 0.0; varying vec3 wn; varying vec3 wp;
void vertex() { wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { vec3 v = normalize(wp - CAMERA_POSITION_WORLD); float f = max(dot(normalize(wn), v), 0.0); float g = dot(normalize(wn), sun_dir); ALBEDO = col * pow(f, 3.0) * 2.6 * smoothstep(-0.3, 0.4, g) * strength * (1.0 - air_drawn); }
