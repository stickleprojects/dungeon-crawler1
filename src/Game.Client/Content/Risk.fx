// Milestone 1 risk check (second round): the pieces the real lighting needs.
//  - colour, normal and height targets, each drawn in its own pass (no MRT on Android)
//  - position rebuilt from the height target:  z = (y*cos a - v) / sin a
//  - a shadow march with a runtime-variable step count, a texture fetch inside the loop
//    (tex2Dlod) and an early break, over a tile-height texture
#if OPENGL
	#define SV_POSITION POSITION
	#define VS_SHADERMODEL vs_3_0
	#define PS_SHADERMODEL ps_3_0
#else
	#define VS_SHADERMODEL vs_4_0_level_9_1
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

#define LIGHTS 8
#define MAXSTEPS 24
float3 LightPos[LIGHTS];
float3 LightCol[LIGHTS];
float Steps;        // runtime loop count, 1..MAXSTEPS
float ShowHeight;   // 1 = output the rebuilt height/position for inspection

sampler2D ColourTex : register(s0);
sampler2D NormalTex : register(s1);
sampler2D HeightTex : register(s2); // screen-space height above ground, 0..1 = 0..2 tiles
sampler2D TileTex   : register(s3); // tile wall heights, 0..1 = 0..2 tiles

struct VSIn  { float4 Pos : POSITION0; float4 Col : COLOR0; float2 UV : TEXCOORD0; };
struct VSOut { float4 Pos : SV_POSITION; float4 Col : COLOR0; float2 UV : TEXCOORD0; };

VSOut VS(VSIn i) { VSOut o; o.Pos = i.Pos; o.Col = i.Col; o.UV = i.UV; return o; }

float4 ColourPS(VSOut i) : COLOR0 { return i.Col; }

float4 NormalPS(VSOut i) : COLOR0
{
	float2 d = i.UV * 2 - 1;
	float z = sqrt(saturate(1 - dot(d, d)));
	return float4(float3(d, z) * 0.5 + 0.5, 1);
}

float4 HeightPS(VSOut i) : COLOR0
{
	float h = 0.15 + 0.5 * i.UV.x * (1 - i.UV.y);
	return float4(h, h, h, 1);
}

float4 LightPS(VSOut i) : COLOR0
{
	const float COSA = 0.8660254;
	const float SINA = 0.5;
	float4 albedo = tex2D(ColourTex, i.UV);
	float3 n = tex2D(NormalTex, i.UV).xyz * 2 - 1;
	float y = tex2D(HeightTex, i.UV).r * 2;
	float v = (0.5 - i.UV.y) * 6.75;
	float x = (i.UV.x - 0.5) * 12;
	float z = (y * COSA - v) / SINA;
	float3 p = float3(x, y, z);
	if (ShowHeight > 0.5)
		return float4(frac(p.x * 0.5), frac(p.y), frac(p.z * 0.5), 1);

	float3 light = float3(0.17, 0.19, 0.30);
	for (int k = 0; k < LIGHTS; k++)
	{
		float3 toL = LightPos[k] - p;
		float shadow = 1;
		[loop]
		for (int s = 0; s < MAXSTEPS; s++)
		{
			if (s >= (int)Steps) break;
			float t = (s + 1.0) / (Steps + 1.0);
			float3 q = p + toL * t;
			float2 tuv = float2((q.x + 6) / 12, (q.z + 4) / 8);
			float wall = tex2Dlod(TileTex, float4(tuv, 0, 0)).r * 2;
			if (wall > q.y) { shadow = 0; break; }
		}
		float dist2 = dot(toL, toL);
		light += LightCol[k] * max(0, dot(n, normalize(toL))) / (1 + 0.55 * dist2) * shadow;
	}
	light = floor(light * 6) / 6;
	return float4(albedo.rgb * light, 1);
}

technique Colour { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL ColourPS(); } }
technique Normal { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL NormalPS(); } }
technique Height { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL HeightPS(); } }
technique Light  { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL LightPS(); } }
