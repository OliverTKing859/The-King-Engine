#version 460 core

in vec2 vTextureCoordinates;
out vec4 FragColor;

uniform sampler2D uTexture;
uniform int uDebugTriColor;
uniform vec4 uDebugColor;

// ═══ Atlas region for tiling within the atlas
uniform vec2 uAtlasMin; // ═══ U0, V0
uniform vec2 uAtlasMax; // ═══ U1, V1

void main()
{
    if (uDebugTriColor == 1)
    {
        FragColor = uDebugColor; // ═══ Consistent debug color
        return;
    }

    // ═══ Scale UVs to 0–1, then map to the atlas region
    // ═══ fract() returns the fractional part → 0.0 to 1.0
    // ═══ Then scale to the atlas region
    vec2 tileUV = fract(vTextureCoordinates) * (uAtlasMax - uAtlasMin) + uAtlasMin;
    FragColor = texture(uTexture, tileUV);
}