// What Triforge gives a mod's shader (docs/wiki/Shaders.md). Include it at the top of a .fx file of this folder and write a
// function that gives each pixel's color:
//
//   #include "Triforge.fxh"
//
//   float4 WarmPS(PixelInput input) : COLOR
//   {
//       float3 c = PictureAt(input.Uv);              // the picture so far, there
//       return Result(c * float3(1.1, 1.0, 0.85), input.Uv);
//   }
//   TECHNIQUE(Warm, WarmPS)
//
// Everything here is optional: what a shader does not use is not in its compiled file, and the game makes only the maps that some
// shader reads. The mod adds values and pictures of its own by declaring them, and gives them with ModShader.Set.
// Pictures repeat or not, smoothed or not, as their sampler_state says; smoothed and not repeated when it says nothing.

#ifndef TRIFORGE_FXH
#define TRIFORGE_FXH

#define PS_SHADERMODEL ps_3_0
#define VS_SHADERMODEL vs_3_0

// ---- the picture

Texture2D PictureTexture;      // the picture so far: what the steps before drew (a map: the game's own picture)
sampler2D PictureSampler = sampler_state { Texture = <PictureTexture>; };
float2 SourceSize;             // the picture in the game's pixels (256 x 224, wider in 16:9)
float2 TextureSize;            // PictureTexture in its own pixels
float2 OutputSize;             // what is being drawn, in the screen's pixels (a map: in its own)
float Filtered;                // 1: PictureTexture is at the screen's size already; 0: it has the game's own pixels
float Fade;                    // the game's brightness: 0 black .. 1 (PictureAt and Result take care of it)
float White;                   // how far the game takes the picture to white (a flash): 0 .. 1 (Result takes care of it)
float Spotlight;               // 1 while the game's black circle closes on a door or opens (Result takes care of it)

float4 ZoomView;               // the part of the picture a camera brought nearer shows (Game.Camera.ZoomTo): its left, top, width, height; 0 0 1 1: all

// ---- where and when

float Time;                    // seconds, of the game's frames: it stops with the game
float2 WorldOrigin;            // the place in the world of the picture's top left, in the game's pixels, 0 .. 4096
float Indoors, Outdoors;       // 1 or 0
float DarkWorld;               // 1 in the Dark World
float Raining, RainFalls;      // 1 while the story's rain falls; the drops themselves (none under cover)
float NightLevel;              // a mod's night (Game.Graphics.Grade.Darkness): 0 .. 1
float CloudCover;              // a mod's clouds (Game.Graphics.Sky.CloudCover): 0 .. 1; below 0: the game's own
float CloudTime;               // seconds, as fast as the wind blows
float2 LinkPlace;              // Link's feet on the picture, in the game's pixels

// ---- the engine's maps, at the size of the game's picture

// R the flames' glow, G the light of a dark room, B the shadows under the characters, A what is there: 1 the HUD or a text, 0.39 a
// character, less the scenery
Texture2D LightMapTexture;
sampler2D LightMapSampler = sampler_state { Texture = <LightMapTexture>; };
// What drew each pixel of the picture: read it with LayerAt, which gives one of these (a layer blended with another: the one on top)
#define LAYER_BG1 0            // the console's first background: in the world, what goes over Link (treetops, a room's upper floor)
#define LAYER_BG2 1            // the second: the ground, a room's floor and walls
#define LAYER_HUD 2            // the third: the HUD, the texts
#define LAYER_SPRITE 4         // Link, the creatures, the things; 6 for those of the palettes 0 to 3
#define LAYER_BACKDROP 5       // nothing: the color behind it all
#define LAYER_MODS 7           // a mod's picture
#define LAYER_FIRE 8           // a sprite that is one of the game's flames (a fire bar, an explosion, the lamp's flame...)
Texture2D LayerTexture;
sampler2D LayerSampler = sampler_state { Texture = <LayerTexture>; };
float3 LayerPlace;
// The water. R 1 where Link swims, 0.6 where he walks, 0 no water; G 0 at the shore .. 1 a few pixels in; B how far the shore is, 1 at
// 48 pixels or more. Read R with WaterAt, never smoothed. G and B go on behind a character, a text or the HUD, where R is 0.
Texture2D WaterInfoTexture;
sampler2D WaterInfoSampler = sampler_state { Texture = <WaterInfoTexture>; };
// The water's own color around each pixel, the game's little waves smoothed away; A 1 deep around .. near 0 shallow, 0 none near
Texture2D WaterTintTexture;
sampler2D WaterTintSampler = sampler_state { Texture = <WaterTintTexture>; };
// The same, the deep water's color and the shallows' apart; A 0 where there is none near
Texture2D WaterDeepTexture;
sampler2D WaterDeepSampler = sampler_state { Texture = <WaterDeepTexture>; };
Texture2D WaterShallowTexture;
sampler2D WaterShallowSampler = sampler_state { Texture = <WaterShallowTexture>; };
// The characters mirrored under their feet; A how strongly
Texture2D WaterReflectionTexture;
sampler2D WaterReflectionSampler = sampler_state { Texture = <WaterReflectionTexture>; };
// The rings Link and the creatures leave in the water: xy where on the picture, z their age 0 .. 1, w their strength (0: none)
#define MAX_RIPPLES 20
float4 Ripples[MAX_RIPPLES];
// A noise that repeats (NoiseAt): R, G a slope (0.5 flat), B its height, A clouds
Texture2D NoiseTexture;
sampler2D NoiseSampler = sampler_state { Texture = <NoiseTexture>; };

// ---- for a shader of the HD world map (ShaderStep.Map): read with MapPlaceAt and MapMarkAt

float MapSky;                  // how much of the map's sky shows: 0 .. 1 as the camera rises over it. A weather is multiplied by it
float MapRise;                 // the camera on its way up: 0 on the place Link is in .. 1 the map
float MapParchment;            // 1 on the Parchment, 0 on the Real world
float3 MapCamera;              // the player's view: its zoom (1 the game's own view), its shift
float3 MapPlane;               // (how the map lies: for the two functions)
float4 MapPlaneOrigin, MapStart;
float2 MapPlaneDepth;
float MapSide, MapMarkCount;
#define MAX_MAP_MARKS 24
float4 MapMarks[MAX_MAP_MARKS], MapMarkShifts[MAX_MAP_MARKS];

// ---- for a shader that draws a map (ModContext.AddShaderMap)

Texture2D PreviousTexture;     // what it drew the time before
sampler2D PreviousSampler = sampler_state { Texture = <PreviousTexture>; };
float2 PreviousOrigin;         // WorldOrigin then
float Frames;                  // game frames since then: 0 for a picture between two frames, and the first time

// ---- the technique

float4x4 MatrixTransform;

struct PixelInput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 Uv : TEXCOORD0;     // 0 .. 1, from the picture's top left
};

PixelInput PictureVS(float4 position : POSITION0, float4 color : COLOR0, float2 uv : TEXCOORD0)
{
    PixelInput o;
    o.Position = mul(position, MatrixTransform);
    o.Color = color;
    o.Uv = uv;
    return o;
}

#define TECHNIQUE(name, pixelShader) \
    technique name { pass P0 { VertexShader = compile VS_SHADERMODEL PictureVS(); PixelShader = compile PS_SHADERMODEL pixelShader(); } }

// ---- reading and giving colors

// The picture so far at uv, at full brightness whatever the game's fade. The game's pixels stay squares.
float3 PictureAt(float2 uv)
{
    float2 texel = uv * TextureSize;
    float2 scale = max(floor(OutputSize / TextureSize), 1.0);
    float2 range = 0.5 - 0.5 / scale;
    float2 from = frac(texel) - 0.5;
    float2 at = (floor(texel) + (from - clamp(from, -range, range)) * scale + 0.5) / TextureSize;
    return tex2Dlod(PictureSampler, float4(Filtered > 0.5 ? uv : at, 0.0, 0.0)).rgb / max(Fade, 1.0 / 15.0);
}

// The water's R at uv: the game's pixel there, not smoothed with those around.
float WaterAt(float2 uv) { return tex2Dlod(WaterInfoSampler, float4((floor(uv * SourceSize) + 0.5) / SourceSize, 0.0, 0.0)).r; }

// What drew the game's pixel at uv: one of LAYER_..., 15 for none (compare with abs(a - b) < 0.5).
float LayerAt(float2 uv)
{
    float2 at = floor(uv * SourceSize) + float2(LayerPlace.x, 0.0) + 0.5;
    return floor(tex2Dlod(LayerSampler, float4(at / max(LayerPlace.yz, 1.0), 0.0, 0.0)).r * 255.0 + 0.5);
}

// The world's place at uv, in the game's pixels: what is drawn by it stays on the ground as the view moves.
// Where the pixel at uv was before the camera came nearer: for a shader after the HUD or at the screen (ShaderStep.Hud After,
// ShaderStep.Screen), whose picture is the zoomed one, to read the maps and WorldAt. The steps before draw the whole picture: use uv there.
float2 BeforeZoom(float2 uv) { return ZoomView.xy + uv * ZoomView.zw; }

float2 WorldAt(float2 uv) { return uv * SourceSize + WorldOrigin; }

// The HD world map (ShaderStep.Map). MapFlatAt: the map lying flat, at uv; its view then, in parts of the world.
float2 MapFlatAt(float2 uv)
{
    float aspect = SourceSize.x / SourceSize.y, up = 0.5 - uv.y;
    up = up * 1.6 / (1.6 * 0.949235 - up * 0.314567);   // (leaning back by 0.32, seen from 1.6 picture heights)
    float depth = (1.6 + up * 0.314567) / 1.6;
    return 0.5 + MapCamera.yz + float2((uv.x - 0.5) * aspect * depth / aspect, -up) / MapCamera.x;
}
float2 MapOwnPlace(float2 uv)
{
    float2 s = MapFlatAt(uv) * SourceSize - 0.125;
    float a = MapPlaneDepth.x > 0.0 ? 1.0 / lerp(MapPlaneDepth.x, MapPlaneDepth.y, s.y / 223.0) : MapPlane.x;
    float2 h = s + float2(-MapSide - 0.5, 0.5) + MapPlaneOrigin.xy;
    return (float2(a * h.x + MapPlane.y * h.y, MapPlane.z * h.x + a * h.y) + MapPlaneOrigin.zw - 128.0) / 256.0;
}

// The world's place under the map's pixel at uv, in the game's pixels: 0 .. 4096 across and down, past them the sea. True also while the
// camera rises from the place Link is in and comes back down.
float2 MapPlaceAt(float2 uv)
{
    float2 own = MapOwnPlace(uv);
    float2 middle = MapOwnPlace(float2(0.5, 0.5));
    float high = max(length(MapOwnPlace(float2(0.5, 0.55)) - MapOwnPlace(float2(0.5, 0.45))) * 10.0, MapStart.w * 1.001);
    float low = max(MapStart.w, 1e-5);
    float scale = exp(lerp(log(low), log(high), MapRise));
    float2 eye = lerp(MapStart.xy + MapStart.zw * 0.5, middle, (scale - low) / (high - low));
    float2 rising = eye + lerp((uv - 0.5) * MapStart.zw / low, (own - middle) / high, smoothstep(0.0, 1.0, MapRise)) * scale;
    return (MapRise >= 0.9999 ? own : rising) * 4096.0;
}

// How much one of the game's marks (Link's head, a crystal) is at uv, soft at its box's edges: 0 .. 1. They are in the picture already:
// a weather is drawn thinner there, for them to be seen.
float MapMarkAt(float2 uv)
{
    float2 at = MapFlatAt(uv);
    float mark = 0.0;
    for (int i = 0; i < MAX_MAP_MARKS; i++)
    {
        if (i < MapMarkCount)
        {
            float2 from = MapMarks[i].xy, to = MapMarks[i].zw, middle = (from + to) * 0.5;
            float2 g = middle + (at - middle - MapMarkShifts[i].xy) * MapCamera.x;
            float2 outside = max(from - g, g - to) * SourceSize;
            mark = max(mark, 1.0 - saturate(max(outside.x, outside.y) / 5.0));
        }
    }
    return mark * smoothstep(0.85, 1.0, MapRise);
}

// The noise at p (one tile from 0 to 1).
float4 NoiseAt(float2 p) { return tex2Dlod(NoiseSampler, float4((frac(p) * 256.0 + 1.0) / 258.0, 0.0, 0.0)); }

// The color a shader of the world gives: with the game's fade and flash. The HUD, the texts and the black round the spotlight
// stay as they are. For the steps up to Hud's Before.
float4 Result(float3 color, float2 uv)
{
    float3 before = PictureAt(uv);
    float kept = tex2Dlod(LightMapSampler, float4((floor(uv * SourceSize) + 0.5) / SourceSize, 0.0, 0.0)).a > 0.5
              || Spotlight > 0.5 && dot(before, float3(1.0, 1.0, 1.0)) < 0.012 ? 1.0 : 0.0;
    return float4(lerp(saturate(color), before, max(kept, White)) * Fade, 1.0);
}

// The same over everything, the HUD too: for the steps from Hud's After. There the fade is part of the picture: read it with
// WholePictureAt.
float3 WholePictureAt(float2 uv) { return PictureAt(uv) * max(Fade, 1.0 / 15.0); }
float4 WholeResult(float3 color) { return float4(saturate(color), 1.0); }

#endif
