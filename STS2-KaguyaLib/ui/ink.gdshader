shader_type canvas_item;

void fragment() {
	vec2 p = UV - vec2(0.47, 0.36);
	float glow = 1.0 - smoothstep(0.0, 0.78, length(p));
	float grain = fract(52.982 * fract(dot(FRAGCOORD.xy, vec2(0.06711, 0.00583)))) - 0.5;
	vec3 ink = mix(vec3(0.085, 0.081, 0.105), vec3(0.235, 0.231, 0.25), glow);
	COLOR = vec4(ink + grain * 0.019, 0.94);
}
