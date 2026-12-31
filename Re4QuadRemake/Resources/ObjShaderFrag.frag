#version 330

out vec4 outputColor;

in vec2 texCoord;
in vec4 vColor;
in float fogDepth;

uniform sampler2D texture0;

// Effect models of the item auras (core EFF): colour / alpha of the effect. effTintOn = 0 -> nothing changes for the other objects.
uniform int effTintOn;
uniform vec4 effTint;

// In-game LIT fog (same values and formulas as the room shader). FogType 0 = off.
uniform int FogType;
uniform float FogStart;
uniform float FogEnd;
uniform vec3 FogColor;

float GxFogFactor(float z)
{
    float range = FogEnd - FogStart;
    float x = (range != 0.0) ? clamp((z - FogStart) / range, 0.0, 1.0) : (z >= FogEnd ? 1.0 : 0.0);
    if (FogType == 2) { return x; }
    if (FogType == 4) { return 1.0 - exp2(-8.0 * x); }
    if (FogType == 5) { return 1.0 - exp2(-8.0 * x * x); }
    if (FogType == 6) { float b = 1.0 - x; return exp2(-8.0 * b); }
    if (FogType == 7) { float b = 1.0 - x; return exp2(-8.0 * b * b); }
    return 0.0;
}

void main()
{
    vec4 texColor = texture(texture0, texCoord);
    outputColor = vec4(texColor.rgb * vColor.rgb, texColor.a * vColor.a);
    if (effTintOn != 0) { outputColor *= effTint; }

    if (FogType != 0)
    {
        outputColor.rgb = mix(outputColor.rgb, FogColor, GxFogFactor(fogDepth));
    }
}
