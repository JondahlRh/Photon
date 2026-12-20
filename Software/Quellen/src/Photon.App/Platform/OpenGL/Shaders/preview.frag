// -----------------------------------------------------------------------------
// Author:        BrackyDayn
// AI Assistance: ChatGPT Codex for help with light intensity, multiple lights, and marker shading.
// -----------------------------------------------------------------------------
// Inspiration (diffuse lighting): https://learnopengl.com/Lighting/Basic-Lighting
// Reference (adding light contributions): https://learnopengl.com/Lighting/Multiple-lights

in vec3 worldPosition;
in vec3 worldNormal;
in vec3 baseColor;

const int MAX_LIGHTS = 16;

uniform int lightCount;
uniform vec3 lightPositions[MAX_LIGHTS];
uniform vec3 lightIntensities[MAX_LIGHTS];
uniform bool drawLightMarkers;

out vec4 fragColor;

void main()
{
    if (drawLightMarkers)
    {
        vec3 markerNormal = normalize(worldNormal);
        vec3 shadingDirection = normalize(vec3(0.4, 0.8, 0.6));

        float brightness =
            0.4 + 0.6 * max(dot(markerNormal, shadingDirection), 0.0);

        fragColor = vec4(baseColor * brightness, 1.0);
        return;
    }

    vec3 normal = normalize(worldNormal);

    vec3 directLight = vec3(0.0);

    for (int i = 0; i < lightCount; i++)
    {
        vec3 toLight = lightPositions[i] - worldPosition;
        float distanceSquared = dot(toLight, toLight);

        if (distanceSquared > 1e-10)
        {
            vec3 direction = toLight * inversesqrt(distanceSquared);
            float diffuse = max(dot(normal, direction), 0.0);

            directLight += lightIntensities[i] * diffuse;
        }
    }

    vec3 ambientLight = vec3(0.15);
    vec3 color = baseColor * (ambientLight + directLight);

    fragColor = vec4(color, 1.0);
}
