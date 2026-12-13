#version 450

layout(location = 0) out vec4 outColor;

void main()
{
    // F8 disables scene colour output completely. Texture resources remain resident.
    outColor = vec4(0.0, 0.0, 0.0, 0.0);
}
