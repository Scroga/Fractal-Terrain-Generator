#version 330 core

layout (location = 0) in vec3 vPos;
layout (location = 1) in vec3 vColor;
layout (location = 2) in vec3 vNormal;
layout (location = 3) in vec2 vTxt;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

out vec3 gNormal;

void main() {
	gl_Position = view * model * vec4(vPos, 1.0);
    mat3 normalMatrix = mat3(transpose(inverse(view * model)));
    gNormal = normalize(vec3(vec4(normalMatrix * vNormal, 0.0)));
}
