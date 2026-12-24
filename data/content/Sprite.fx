// Milestone 3: pixel-shader-only effect for SpriteBatch. One technique per pass (colour, normal, height).
// Hard alpha (clip), plus an optional dither fade used for walls that hide the hero.
#if OPENGL
	#define SV_POSITION POSITION
	#define PS_SHADERMODEL ps_3_0
#else
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

sampler2D TextureSampler : register(s0);

float FadeOn;          // 1 = apply the dither fade to this sprite
float2 SpriteOrigin;   // screen pixel of the sprite's top-left corner
float2 TexSize;        // sprite size in pixels (the whole texture is one sprite)
float2 FadeCentre;     // screen pixel
float FadeRadius;      // pixels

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

float4 ColourPS(PSIn i) : COLOR0
{
	float4 c = tex2D(TextureSampler, i.UV);
	clip(c.a - 0.5);
	Fade(i.UV);
	return float4(c.rgb, 1);
}

float4 NormalPS(PSIn i) : COLOR0
{
	float4 c = tex2D(TextureSampler, i.UV);
	clip(c.a - 0.5);
	Fade(i.UV);
	return float4(c.rgb, i.Col.a); // the tint's alpha marks characters (0.5)
}

// The sprite tint red (scale / 4) turns every sprite's own height scale into height / 4; tint green adds a lift
// (height / 4) for sprites drawn above the ground, such as a floating banshee.
float4 HeightPS(PSIn i) : COLOR0
{
	float4 c = tex2D(TextureSampler, i.UV);
	clip(c.a - 0.5);
	Fade(i.UV);
	float h = c.r * i.Col.r + i.Col.g;
	return float4(h, h, h, 1);
}

technique Colour { pass P0 { PixelShader = compile PS_SHADERMODEL ColourPS(); } }
technique Normal { pass P0 { PixelShader = compile PS_SHADERMODEL NormalPS(); } }
technique Height { pass P0 { PixelShader = compile PS_SHADERMODEL HeightPS(); } }
