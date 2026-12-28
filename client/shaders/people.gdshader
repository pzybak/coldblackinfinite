// People walking round a city's blocks (client/src/PeopleView.cs). Each instance is a slot on one stretch of one stream of walkers: its frame X the way round the block, Y up, Z inward, at the start of the stretch, on the stream's line.
// COLOR: the stretch's slope; lane * 3 + stream (whole part) and how built up the city is there (fraction); where along the stretch a shelter and a pillar stand (m; far off for none).
// INSTANCE_CUSTOM: where the stretch starts round the block (m) + 1024 * the slot; its length; the way round the block; the block's salt.
// From the clock: which walker is in the slot, if any, where they are, and the stride; from a hash of who they are, their looks. The bodies stand on y = 0 and look along -z (art/walkers.py, art/figures/walk.py).
// UV2 x: the part. CUSTOM0: how much a corner goes with the arm, the forearm, the leg, the shin. The sheet: red how light it is against its own colour (0.4 is even), green the straps, blue what is not dyed.
shader_type spatial;
render_mode ambient_light_disabled;
uniform float tau = 0.0;   // seconds into the clock's cycle (PeopleView.T)
uniform int cyc = 0;       // which cycle
uniform vec3 sky_light = vec3(0.0); uniform float eye_sun = 1.0; uniform float night = 0.0;
uniform sampler2D col : filter_linear_mipmap_anisotropic; uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic;
varying flat vec3 c_skin; varying flat vec3 c_hair; varying flat vec3 c_top; varying flat vec3 c_legs; varying flat vec3 c_shoe; varying flat vec3 c_trim; varying flat vec3 c_helm; varying flat float part; varying float sun_vis;
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
uint hsh(uint x) { x ^= x >> 16u; x *= 0x7feb352du; x ^= x >> 15u; x *= 0x846ca68bu; x ^= x >> 16u; return x; }
float rn(uint h, uint k) { return float(hsh(h ^ (k * 0x9e3779b9u)) & 65535u) / 65535.0; }
// p turned about the x axis by a, round a pivot at (y, z) = o
vec3 swing(vec3 p, vec2 o, float a) { vec2 q = p.yz - o; return vec3(p.x, o + vec2(q.x * cos(a) - q.y * sin(a), q.x * sin(a) + q.y * cos(a))); }
void vertex() {
	vec4 cu = INSTANCE_CUSTOM; float k = floor(cu.x / 1024.0), p0 = cu.x - 1024.0 * k, L = cu.y, P = cu.z; int code = int(floor(COLOR.g)); float dens = fract(COLOR.g); int lane = code / 3, strm = code - lane * 3;
	uint salt = uint(cu.w); float dir = lane == 1 ? -1.0 : (lane == 2 && (salt & 1u) == 1u ? -1.0 : 1.0);
	float S0 = 27.0 / (0.25 + 0.75 * dens); float Nw = max(1.0, floor(P / S0 + 0.5)), S = P / Nw;
	bool stand = code >= 9;   // somebody standing: at a shelter, at a corner, at a pillar; the instance's frame faces them, nothing moves them
	bool sit = stand && COLOR.a > 0.5;   // sitting on a bench: the frame at the seat, facing out
	if (stand) { P = 1.0; S = 1.0; Nw = 1.0; dir = 1.0; }
	uint Pc = uint(P * 100.0 + 0.5); float d = mod(float(((uint(cyc) % Pc) * (130000u % Pc)) % Pc) / 100.0 + 1.3 * tau, P); float shift = dir > 0.0 ? d : P - d;
	float base = floor(mod(p0 - shift, P) / S); float w = mod(base + k - 1.0, Nw);
	uint h = hsh(uint(w) * 2654435761u ^ salt * 40503u ^ uint(code) * 9176u);
	if (stand) h = hsh(salt * 40503u ^ uint(code) * 9176u ^ 0x5bd1e995u);
	float s = mod(w * S + (rn(h, 1u) - 0.5) * 0.7 * S + shift, P), rel = mod(s - p0, P); float show = step(rel, L - 1e-3) * step(rn(h, 2u), 0.9); if (stand) { s = 0.0; rel = 0.0; show = step(rn(h, 2u), COLOR.b); }
	// stepping round what stands on the pavement
	float lat = stand ? 0.0 : (rn(h, 3u) - 0.5) * 0.16; float ds = abs(rel - COLOR.b), dp = abs(rel - COLOR.a);
	if (lane < 2 && !stand) { lat += (lane == 0 ? 1.45 : 0.9) * smoothstep(3.8, 2.6, ds); lat += (lane == 0 ? -0.35 : 0.8) * smoothstep(1.7, 0.7, dp); }
	// the stride: legs about the hips, the lower legs about the knees, arms about the shoulders, the body bobbing
	float ph = (s * dir) * 6.2831853 / 1.45 + rn(h, 4u) * 6.28; vec3 p = VERTEX, nn = NORMAL; float q = sign(p.x + 1e-5);
	float leg = CUSTOM0.b * smoothstep(0.0, 0.05, abs(p.x)), shin = CUSTOM0.a * smoothstep(0.0, 0.05, abs(p.x)), arm = CUSTOM0.r, fore = CUSTOM0.g;
	float go = stand ? 0.0 : 1.0, idle = TIME * (0.35 + 0.3 * rn(h, 13u)) + rn(h, 14u) * 6.28;   // standing: a slow shift of weight, the arms hardly moving
	float a = q * 0.42 * sin(ph) * leg * go, kb = max(0.0, -q * cos(ph)) * 0.75 * shin * go, aa = (-q * 0.32 * sin(ph) * go + (1.0 - go) * 0.05 * sin(idle * 1.3 + q)) * arm;
	if (sit) { float lean = 0.08 * rn(h, 15u); a = -(1.5708 - lean) * leg; kb = (1.5708 - lean) * shin; aa = (-0.7 + 0.04 * sin(idle * 1.3 + q)) * arm; }   // thighs along the seat, shins down, hands in the lap
	float eb = (sit ? 0.75 : 0.22 + 0.2 * rn(h, 16u) + 0.16 * max(0.0, -q * sin(ph)) * go) * fore;   // the elbows, a little bent, more as the arm comes forward
	p = swing(p, vec2(1.165, 0.0), -eb); nn = swing(nn, vec2(0.0), -eb);
	p = swing(p, vec2(0.5, 0.0), -kb); nn = swing(nn, vec2(0.0), -kb); p = swing(p, vec2(0.93, 0.0), -a); nn = swing(nn, vec2(0.0), -a); p = swing(p, vec2(1.41, 0.01), -aa); nn = swing(nn, vec2(0.0), -aa);
	p.y += 0.025 * abs(cos(ph)) * (rn(h, 5u) * 0.4 + 0.8) * go; p.x += (1.0 - go) * p.y * (sit ? 0.004 : 0.012) * sin(idle); if (sit) p.y -= 0.41; p *= mix(0.94, 1.06, rn(h, 6u));
	// facing the way they walk: the body's -z along +X times dir
	vec3 o = vec3(-p.z * dir, p.y, p.x * dir); vec3 on = vec3(-nn.z * dir, nn.y, nn.x * dir);
	VERTEX = (o + vec3(rel, rel * COLOR.r, lat)) * show; NORMAL = on;
	// their looks
	vec3 skins[6] = { vec3(0.95, 0.78, 0.66), vec3(0.85, 0.64, 0.5), vec3(0.7, 0.5, 0.36), vec3(0.55, 0.37, 0.25), vec3(0.4, 0.27, 0.18), vec3(0.28, 0.19, 0.13) };
	vec3 hairs[6] = { vec3(0.06, 0.05, 0.04), vec3(0.18, 0.12, 0.07), vec3(0.4, 0.28, 0.15), vec3(0.75, 0.62, 0.42), vec3(0.62, 0.62, 0.62), vec3(0.38, 0.17, 0.1) };
	vec3 tops[12] = { vec3(0.35, 0.38, 0.37), vec3(0.36, 0.29, 0.23), vec3(0.22, 0.31, 0.42), vec3(0.54, 0.44, 0.26), vec3(0.31, 0.38, 0.27), vec3(0.235, 0.25, 0.27), vec3(0.66, 0.64, 0.59), vec3(0.5, 0.27, 0.18), vec3(0.18, 0.36, 0.38), vec3(0.37, 0.18, 0.21), vec3(0.8, 0.79, 0.75), vec3(0.62, 0.48, 0.18) };
	vec3 lows[6] = { vec3(0.17, 0.18, 0.19), vec3(0.23, 0.25, 0.3), vec3(0.36, 0.3, 0.24), vec3(0.5, 0.48, 0.44), vec3(0.14, 0.15, 0.18), vec3(0.3, 0.34, 0.27) };
	vec3 trims[6] = { vec3(0.17, 0.17, 0.16), vec3(0.17, 0.17, 0.16), vec3(0.29, 0.25, 0.2), vec3(0.42, 0.42, 0.37), vec3(0.54, 0.35, 0.16), vec3(0.2, 0.25, 0.31) };
	vec3 helms[4] = { vec3(0.82, 0.6, 0.12), vec3(0.8, 0.79, 0.75), vec3(0.75, 0.34, 0.12), vec3(0.82, 0.6, 0.12) }; c_helm = lin(helms[int(rn(h, 17u) * 3.99)]);
	c_skin = lin(skins[int(rn(h, 7u) * 5.99)]); c_hair = lin(hairs[int(rn(h, 8u) * 5.99)]); c_top = lin(tops[int(rn(h, 9u) * 11.99)]); c_legs = lin(lows[int(rn(h, 10u) * 5.99)]); c_shoe = lin(rn(h, 11u) < 0.75 ? vec3(0.12, 0.12, 0.115) : vec3(0.32, 0.25, 0.18)); c_trim = lin(trims[int(rn(h, 12u) * 5.99)]);
	c_top = mix(c_top, vec3(dot(c_top, vec3(0.25, 0.65, 0.1))), 0.35); c_legs = mix(c_legs, vec3(dot(c_legs, vec3(0.25, 0.65, 0.1))), 0.35); c_trim = mix(c_trim, vec3(dot(c_trim, vec3(0.25, 0.65, 0.1))), 0.25);   // old cloth has lost some of its colour
	part = UV2.x;
}
void fragment() {
	vec3 col_ = part < 0.5 ? c_skin : part < 1.5 ? c_hair : part < 2.5 ? c_top : part < 3.5 ? c_legs : part < 4.5 ? c_shoe : part < 6.5 ? c_trim : c_helm; float rough = part < 0.5 ? 0.55 : part < 1.5 ? 0.6 : 0.85;
	if (UV.x >= 0.0) {
		vec3 s = texture(col, UV).rgb; float even = s.r / 0.4; vec3 dyed = part > 1.5 && part < 6.5 ? mix(col_, c_trim, smoothstep(0.3, 0.7, s.g)) : col_; col_ = (part < 6.5 ? mix(dyed, vec3(0.24), smoothstep(0.3, 0.7, s.b)) : dyed) * min(even, 2.2);
		NORMAL_MAP = texture(nrm, UV).rgb;
	}
	vec3 n = NORMAL; vec3 up = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
	sun_vis = 1.0 / max(eye_sun, 0.002); ALBEDO = col_; ROUGHNESS = rough; METALLIC = 0.0; SPECULAR = 0.35;
	EMISSION = col_ * (0.0025 + sky_light * (0.55 + 0.45 * max(dot(n, up), 0.0)) + vec3(1.0, 0.82, 0.62) * 0.3 * night);   // the street lamps, which light the pavement in the ground shader rather than as lights
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) DIFFUSE_LIGHT += LIGHT_COLOR / PI * nl * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0);
}
