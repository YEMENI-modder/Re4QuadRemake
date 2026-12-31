#version 330 core

layout(location = 0) in vec3 aPosition;

layout(location = 1) in vec2 aTexCoord;

// vertex normal, only used by the in-game LIT lighting (View > Light Options > Show In game)
layout(location = 2) in vec3 aNormal;

// baked color of the models of a map (Edit Map Mode), only read with vertexColorOn
layout(location = 3) in vec4 aColor;
uniform int vertexColorOn;

out vec2 texCoord;
out vec4 vColor;
out float fogDepth;

uniform mat4 mRotation;
uniform vec3 mPosition;
uniform vec3 mScale;
uniform mat4 view;
uniform mat4 projection;

// In-game LIT lighting, GX style (per vertex): colour = clamp(ambient + sum(light * diffuse * attenuation)) * TEV scale.
// Everything is in GAME units (editor units * 100). litEnabled = 0 -> colour (1,1,1), the model is drawn as before.
uniform int litEnabled;
uniform int litCount;
uniform vec4 litAmbient;     // rgb = ambient 0..1, w = TEV scale (1, 2 or 4)
uniform vec4 litPos[8];      // xyz = light position
uniform vec4 litDir[8];      // xyz = light direction (spot lights), (0,0,1) otherwise
uniform vec4 litCol[8];      // rgb = light colour 0..1
uniform vec4 litAtt[8];      // x,y,z = angular attenuation a0,a1,a2 ; w = distance attenuation k0
uniform vec4 litAtt2[8];     // x,y = distance attenuation k1,k2

void main(void)
{
    texCoord = aTexCoord;

    vec4 temp1 = vec4(aPosition, 1.0) * vec4(mScale, 1.0);
    vec4 temp2 = temp1 * mRotation;
    vec4 temp3 = temp2.xyzw + vec4(mPosition, 0).xyzw;

    gl_Position = temp3 * view * projection;

    // eye-space depth in GAME units (GX fog works on it, same value as the room shader)
    fogDepth = -(vec4(temp3.xyz, 1.0) * view).z * 100.0;

    vColor = vec4(1.0, 1.0, 1.0, 1.0);

    if (litEnabled != 0)
    {
        vec3 worldPos = temp3.xyz * 100.0;

        vec3 safeScale = mScale;
        if (abs(safeScale.x) < 1e-6) { safeScale.x = 1.0; }
        if (abs(safeScale.y) < 1e-6) { safeScale.y = 1.0; }
        if (abs(safeScale.z) < 1e-6) { safeScale.z = 1.0; }
        vec3 n = (vec4(aNormal / safeScale, 0.0) * mRotation).xyz;
        float nl = length(n);
        bool hasNormal = nl > 1e-6;
        if (hasNormal) { n = n / nl; }

        vec3 sum = vec3(0.0);
        for (int i = 0; i < litCount; i++)
        {
            vec3 toLight = litPos[i].xyz - worldPos;
            float d = length(toLight);
            vec3 l = vec3(0.0);
            if (d > 1e-6) { l = toLight / d; }

            // no normal data: pretend the surface faces the light (same as the room baker)
            float diff = hasNormal ? max(dot(n, l), 0.0) : 1.0;
            float cs = max(-dot(litDir[i].xyz, l), 0.0);
            float aatt = max(litAtt[i].x + litAtt[i].y * cs + litAtt[i].z * cs * cs, 0.0);
            float datt = litAtt[i].w + litAtt2[i].x * d + litAtt2[i].y * d * d;
            float att = datt > 0.0 ? aatt / datt : 0.0;
            sum += litCol[i].rgb * (diff * att);
        }

        vec3 c = clamp(litAmbient.rgb + sum, 0.0, 1.0) * litAmbient.w;
        vColor = vec4(c, 1.0);
    }

    if (vertexColorOn != 0) { vColor *= aColor; }
}
