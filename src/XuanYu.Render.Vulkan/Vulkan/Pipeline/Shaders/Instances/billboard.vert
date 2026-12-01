#version 450
layout(location = 0) in vec3 position;
layout(location = 1) in vec4 color;
layout(location = 2) in vec2 demUv;
layout(location = 3) in vec3 baseColor;
layout(location = 4) in mat4 instanceMvp;
layout(location = 0) out vec4 shadedColor;
layout(location = 1) out float elevation;
layout(location = 2) flat out vec4 contourStyle;
layout(location = 3) out vec2 rawUv;
layout(location = 4) flat out int rawEnabled;
layout(location = 5) out vec2 waterUv;
layout(location = 6) out vec3 terrainBaseColor;
layout(location = 7) flat out float shadeSouth;
void main() {
    gl_Position = instanceMvp * vec4(position, 1.0);
    shadedColor = color;
    elevation = 0.0;
    contourStyle = vec4(0.0);
    rawUv = demUv;
    rawEnabled = 0;
    waterUv = vec2(-1.0);
    terrainBaseColor = baseColor;
    shadeSouth = 0.0;
}