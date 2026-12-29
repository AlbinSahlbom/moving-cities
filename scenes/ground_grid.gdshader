shader_type spatial;

// World-space grid, so speed and turning are readable on flat ground.
uniform vec3 ground_color : source_color = vec3(0.42, 0.36, 0.27);
uniform vec3 line_color : source_color = vec3(0.30, 0.25, 0.19);
uniform float cell_size = 20.0;
uniform float line_width = 0.4;

varying vec2 world_xz;

void vertex() {
	world_xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
	vec2 to_line = (0.5 - abs(fract(world_xz / cell_size) - 0.5)) * cell_size;
	vec2 blur = max(fwidth(world_xz), vec2(0.001));
	vec2 line = 1.0 - smoothstep(vec2(line_width * 0.5), vec2(line_width * 0.5) + blur, to_line);
	// Fade the lines out where they get too thin to draw cleanly.
	line *= clamp(cell_size * 0.25 / blur, 0.0, 1.0);
	ALBEDO = mix(ground_color, line_color, max(line.x, line.y));
	ROUGHNESS = 1.0;
}
