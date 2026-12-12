#ifndef BUNNYDASH_COMMON_INCLUDED
#define BUNNYDASH_COMMON_INCLUDED

// Set every frame by Mood (colours) and by the game (bend and hero position).
float4 _BunnySun;
float4 _BunnySky;
float4 _BunnyGround;
float4 _BunnyRim;
float _BunnyBend;       // how quickly the far track drops away
float _BunnyHeroZ;      // where the bunny is along the track
float _BunnyFade;       // 1 during a run, 0 in the menu and shop

// The track curves down into the distance, like running over a small planet.
float3 Bend(float3 ws)
{
    float d = max(0.0, ws.z - _WorldSpaceCameraPos.z - 20.0);
    ws.y -= d * d * _BunnyBend;
    return ws;
}

float Dither(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// Dissolve anything about to fill the screen, and obstacles the bunny has already passed.
void FadeClip(float3 flatWS, float2 pixel, float amount)
{
    if (amount * _BunnyFade < 0.5) return;
    float depth = -TransformWorldToView(flatWS).z;
    float keep = saturate((depth - 3.6) / 2.6);
    if (abs(flatWS.x) < 3.6)
        keep = min(keep, saturate((flatWS.z - (_BunnyHeroZ - 2.4)) / 1.4));
    clip(keep - Dither(pixel) - 0.001);
}

#endif
