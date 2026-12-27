// Milestone 3: pixel-shader-only effect for SpriteBatch. One technique per pass (colour, normal, height).
// Hard alpha (clip), plus an optional dither fade used for walls that hide the hero, a fade of a whole wall that hides something else
// (marked in the tint, so that it needs no batch of its own), and a finer one for fading corpses.
#if OPENGL
	#define SV_POSITION POSITION
	#define PS_SHADERMODEL ps_3_0
#else
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

sampler2D TextureSampler : register(s0);

float FadeOn;          // 1 = apply the dither fade to this sprite
float2 SpriteOrigin;   // screen pixel of the sprite's top-left corner
float2 TexSize;        // texture size in pixels (a wall's texture is one sprite; a character's is its whole sheet)
float2 FadeCentre;     // screen pixel
float FadeRadius;      // pixels
float WallTexWidth;    // texture width of the walls faded all over, in texels
float Dissolve;        // share of the sprite's pixels left out, 0 (none) to 1 (all)

struct PSIn { float4 Pos : SV_POSITION; float4 Col : COLOR0; float2 UV : TEXCOORD0; };

void Fade(float2 uv)
{
	if (FadeOn < 0.5) return;
	float2 pix = SpriteOrigin + floor(uv * TexSize);
	float d = length(pix + 0.5 - FadeCentre);
	if (d > FadeRadius) return;
	float2 m = fmod(pix, 2.0);
	// outer ring: checkerboard (50% gone); inner part: 75% gone
	float gone = (d < FadeRadius * 0.55) ? ((m.x > 0.5 && m.y > 0.5) ? 0 : 1) : ((abs(m.x - m.y) < 0.5) ? 1 : 0);
	clip(0.5 - gone);
}

// Floor drawn under a wall faded all over takes no light, only the ambient: it lies inside the wall's tile, which casts no shadow on
// it, so a light on the far side would show through the wall. A normal that faces down does that (WallFadeTint.UnderWall, blue 1).
float UnderWall(float tintBlue)
{
	float code = floor(tintBlue * 255.0 + 0.5);
	return step(0.5, code) * step(code, 3.5);
}

// A wall faded all over keeps one screen pixel in four, the same ones whichever wall, so that faded walls in a row do not add up.
// Tint blue is (4 x texture height + parity of the sprite's corner), as WallFadeTint writes it; 0 to 3 and 255 leave the sprite whole.
// Written as arithmetic, with no branch (see ROADMAP, "Unused shader slots").
void WallFade(float2 uv, float tintBlue)
{
	float code = floor(tintBlue * 255.0 + 0.5);
	float faded = step(3.5, code) * step(code, 254.5);
	float height = floor(code / 4.0);
	float parity = code - 4.0 * height;
	float2 local = floor(uv * float2(WallTexWidth, max(height, 1.0)));
	float2 m = fmod(local + float2(fmod(parity, 2.0), floor(parity / 2.0)), 2.0);
	clip(m.x * m.y + (1.0 - faded) - 0.5);
}

// Ordered 4x4 dither on the texture's pixels: each of its 16 thresholds drops one more pixel in sixteen as Dissolve rises.
float Bayer2(float2 p) { return fmod(2.0 * p.x + 3.0 * p.y, 4.0); }

void Dissolved(float2 uv)
{
	float2 pix = floor(uv * TexSize);
	float threshold = (4.0 * Bayer2(fmod(pix, 2.0)) + Bayer2(floor(fmod(pix, 4.0) * 0.5)) + 0.5) / 16.0;
	// With Dissolve 0 every threshold is above it, so nothing is dropped whatever TexSize holds.
	clip(threshold - Dissolve);
}

float4 ColourPS(PSIn i) : COLOR0
{
	float4 c = tex2D(TextureSampler, i.UV);
	clip(c.a - 0.5);
	Fade(i.UV);
	WallFade(i.UV, i.Col.b);
	Dissolved(i.UV);
	return float4(c.rgb, 1);
}

float4 NormalPS(PSIn i) : COLOR0
{
	float4 c = tex2D(TextureSampler, i.UV);
	clip(c.a - 0.5);
	Fade(i.UV);
	WallFade(i.UV, i.Col.b);
	Dissolved(i.UV);
	float3 normal = lerp(c.rgb, float3(0.5, 0.0, 0.5), UnderWall(i.Col.b));
	return float4(normal, i.Col.a); // the tint's alpha marks characters (0.5)
}

// The sprite tint red (scale / 4) turns every sprite's own height scale into height / 4; tint green adds a lift
// (height / 4) for sprites drawn above the ground, such as a floating banshee.
float4 HeightPS(PSIn i) : COLOR0
{
	float4 c = tex2D(TextureSampler, i.UV);
	clip(c.a - 0.5);
	Fade(i.UV);
	WallFade(i.UV, i.Col.b);
	Dissolved(i.UV);
	float h = c.r * i.Col.r + i.Col.g;
	return float4(h, h, h, 1);
}

technique Colour { pass P0 { PixelShader = compile PS_SHADERMODEL ColourPS(); } }
technique Normal { pass P0 { PixelShader = compile PS_SHADERMODEL NormalPS(); } }
technique Height { pass P0 { PixelShader = compile PS_SHADERMODEL HeightPS(); } }
