#version 330
layout (triangles) in;
layout (line_strip, max_vertices = 6) out;

in vec3 gNormal[];

uniform mat4 projection;

uniform float magnitude;

void generateLine(int index) {
    gl_Position = projection * gl_in[index].gl_Position;
    EmitVertex();
    gl_Position = projection * ( gl_in[index].gl_Position + vec4(gNormal[index], 0.0) * magnitude);
    EmitVertex();
    EndPrimitive();
}

void main() {
    generateLine(0);
    generateLine(1);
    generateLine(2);
}