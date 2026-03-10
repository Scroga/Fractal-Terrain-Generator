#version 330 core

layout (location = 0) in vec3 vPos;
layout (location = 1) in vec3 vColor;
layout (location = 2) in vec3 vNormal;
layout (location = 3) in vec2 vTxt;
layout (location = 4) in vec2 vOffset;
layout (location = 5) in vec2 vScale;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

out vec3 fColor;
out vec2 fTxt;
out vec3 fNormal;
out vec4 fWorld;

void main()
{
    vec3 scaledPos = vPos * vec3(vScale.x, 1.0, vScale.y);
    vec3 instancePos = scaledPos + vec3(vOffset.x, 0.0, vOffset.y);

    gl_Position = projection * view * model * vec4(instancePos, 1.0);    
    fNormal = mat3(transpose(inverse(model))) * vNormal;
    fColor = vColor;
    fTxt = vTxt;
}
