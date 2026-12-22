// Milestone 1 risk check: colour and normal targets (separate passes), then a light loop that samples them.
#if OPENGL
	#define SV_POSITION POSITION
	#define VS_SHADERMODEL vs_3_0
	#define PS_SHADERMODEL ps_3_0
#else
	#define VS_SHADERMODEL vs_4_0_level_9_1
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

#define LIGHTS 8
float3 LightPos[LIGHTS];
float3 LightCol[LIGHTS];
float2 TargetSize;

struct VSIn  { float4 Pos : POSITION0; float4 Col : COLOR0; float2 UV : TEXCOORD0; };
struct VSOut { float4 Pos : SV_POSITION; float4 Col : COLOR0; float2 UV : TEXCOORD0; };
sampler2D ColourTex : register(s0);
sampler2D NormalTex : register(s1);

VSOut VS(VSIn i) { VSOut o; o.Pos = i.Pos; o.Col = i.Col; o.UV = i.UV; return o; }

// Android's GLES shaders (via MonoGame) cannot write two render targets in one draw, so colour
// and normals are drawn in separate passes.
float4 ColourPS(VSOut i) : COLOR0 { return i.Col; }

float4 NormalPS(VSOut i) : COLOR0
{
	float2 d = i.UV * 2 - 1; // a fake dome normal, packed to 0..1
	float z = sqrt(saturate(1 - dot(d, d)));
	return float4(float3(d, z) * 0.5 + 0.5, 1);
}

float4 LightPS(VSOut i) : COLOR0
{
	float4 albedo = tex2D(ColourTex, i.UV);
	float3 n = tex2D(NormalTex, i.UV).xyz * 2 - 1;
	float3 p = float3(i.UV * 6, 0);
	float3 light = float3(0.17, 0.19, 0.30);
	for (int k = 0; k < LIGHTS; k++)
	{
		float3 v = LightPos[k] - p;
		float dist2 = dot(v, v);
		light += LightCol[k] * max(0, dot(n, normalize(v))) / (1 + 0.55 * dist2);
	}
	light = floor(light * 6) / 6; // stepped brightness
	return float4(albedo.rgb * light, 1);
}

technique Colour { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL ColourPS(); } }
technique Normal { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL NormalPS(); } }
technique Light    { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL LightPS(); } }
