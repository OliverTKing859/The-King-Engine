#version 450

layout(location = 0) in vec2 inPosition;
layout(location = 1) in vec2 inUv;
layout(location = 2) in uint inColor;

layout(location = 0) out vec2 fragUv;
layout(location = 1) out vec4 fragColor;

void main()
{
    gl_Position = vec4(inPosition, 0.0, 1.0);
    fragUv = inUv;
    fragColor = vec4(
        float(inColor & 0xffu) / 255.0,
        float((inColor >> 8u) & 0xffu) / 255.0,
        float((inColor >> 16u) & 0xffu) / 255.0,
        float((inColor >> 24u) & 0xffu) / 255.0);
}
