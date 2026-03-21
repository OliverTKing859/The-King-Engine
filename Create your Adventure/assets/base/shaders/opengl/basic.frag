#version 460 core

in vec2 vTextureCoordinates;
out vec4 FragColor;

uniform sampler2D uTexture;
uniform int uDebugTriColor;
uniform vec4 uDebugColor;

void main()
{
    if (uDebugTriColor == 1)
        FragColor = uDebugColor; // ═══ Consistent debug color
    else
        FragColor = texture(uTexture, vTextureCoordinates);
}