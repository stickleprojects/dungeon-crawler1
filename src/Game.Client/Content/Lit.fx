// Milestone 3 light pass. Reads the colour, normal and height targets plus a tile-height texture, and
// lights each pixel: ambient + point lights with wall shadows (tile-height march) and character
// ellipsoid shadows, steps the brightness for the posterised look, then soft-clips the result (hue-preserving).
#if OPENGL
	#define SV_POSITION POSITION
	#define VS_SHADERMODEL vs_3_0
	#define PS_SHADERMODEL ps_3_0
#else
	#define VS_SHADERMODEL vs_4_0_level_9_1
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

#define LIGHTS 8
#define CHARS 6
#define MAXSTEPS 24
#define COSA 0.8660254
#define SINA 0.5
#define INVSQRT2 0.70710678

float Ppu;               // pixels per world unit
float2 Res;              // lit target size in pixels
float2 Origin;           // screen pixel of scene (0,0,0)
float2 MapSize;          // tiles
float3 LightPos[LIGHTS]; // scene space
float3 LightCol[LIGHTS];
float LightCount;
float3 CharPos[CHARS];   // ellipsoid centres, scene space
float CharCount;
float3 CharRadius;
float Steps;             // shadow march steps, 1..MAXSTEPS
float3 Ambient;
float Atten;             // light falloff k
float Levels;            // brightness steps
float Saturation;        // albedo saturation, 1 = as drawn
float CharSaturation, CharContrast; // characters: more colour and contrast than the environment
#define Knee 0.8
float Debug;             // 0 lit, 1 colour only, 2 height-rebuilt position

sampler2D ColourTex : register(s0);
sampler2D NormalTex : register(s1);
sampler2D HeightTex : register(s2); // stored height / 4
sampler2D TileTex   : register(s3); // wall height / 4 per tile

struct VSIn  { float4 Pos : POSITION0; float4 Col : COLOR0; float2 UV : TEXCOORD0; };
struct VSOut { float4 Pos : SV_POSITION; float4 Col : COLOR0; float2 UV : TEXCOORD0; };

VSOut VS(VSIn i) { VSOut o; o.Pos = i.Pos; o.Col = i.Col; o.UV = i.UV; return o; }

float4 LightPS(VSOut i) : COLOR0
{
	float4 albedo = tex2D(ColourTex, i.UV);
	float4 nt = tex2D(NormalTex, i.UV);
	float3 n = normalize(nt.xyz * 2 - 1);
	bool isChar = nt.a < 0.75; // the normal pass marks characters with alpha 0.5
	float h = tex2D(HeightTex, i.UV).r * 4;
	float2 px = i.UV * Res;
	float sx = (px.x - Origin.x) / Ppu;
	float v = (Origin.y - px.y) / Ppu;
	float sz = (h * COSA - v) / SINA;
	float3 p = float3(sx, h, sz);
	if (Debug > 1.5) return float4(frac(p.x * 0.5), frac(p.y), frac(p.z * 0.5), 1);
	if (Debug > 0.5) return float4(albedo.rgb, 1);

	float3 light = Ambient;
	float3 pOff = p + n * 0.12;
	for (int k = 0; k < LIGHTS; k++)
	{
		if (k >= (int)LightCount) break;
		float3 toL = LightPos[k] - p;
		float dist2 = dot(toL, toL);
		float dist = sqrt(dist2);
		float3 dir = toL / max(dist, 0.001);
		float lambert = max(0, dot(n, dir));
		if (isChar) lambert = saturate(dot(n, dir) * 0.65 + 0.28); // wrap lighting: sprites facing the camera still take some warm light from lights behind them, with a clear lit and dark side
		float3 contrib = LightCol[k] * lambert / (1 + Atten * dist2);
		if (dot(contrib, float3(1, 1, 1)) < 0.01) continue;

		float shadow = 1;
		float3 toLo = LightPos[k] - pOff;
		[loop]
		for (int s = 0; s < MAXSTEPS; s++)
		{
			if (s >= (int)Steps) break;
			float t = (s + 1.0) / (Steps + 1.0);
			float3 q = pOff + toLo * t;
			float wx = (q.x + q.z) * INVSQRT2;
			float wz = (q.z - q.x) * INVSQRT2;
			float2 tuv = float2(wx / MapSize.x, wz / MapSize.y);
			float wall = tex2Dlod(TileTex, float4(tuv, 0, 0)).r * 4;
			if (any(tuv < 0) || any(tuv > 1)) wall = 99; // outside the map counts as a high wall
			if (wall > q.y + 0.03) { shadow = 0; break; }
		}
		if (shadow > 0)
		{
			[loop]
			for (int c = 0; c < CHARS; c++)
			{
				if (c >= (int)CharCount) break;
				float3 ol = (LightPos[k] - CharPos[c]) / CharRadius;
				if (dot(ol, ol) < 6.0) continue; // a light inside this caster (a fireball hitting it) is not blocked by it
				float3 o = (p - CharPos[c]) / CharRadius;
				if (dot(o, o) < 1.5) continue; // inside or touching this caster: it does not shadow itself
				float3 d = dir / CharRadius;
				float a = dot(d, d);
				float b = dot(o, d);
				float disc = b * b - a * (dot(o, o) - 1);
				if (disc > 0)
				{
					float t = (-b - sqrt(disc)) / a;
					if (t > 0 && t < dist) { shadow = 0; break; }
				}
			}
		}
		light += contrib * shadow;
	}
	// A soft contact shadow under each character ties it to the floor.
	if (!isChar && h < 0.3)
	{
		[loop]
		for (int c2 = 0; c2 < CHARS; c2++)
		{
			if (c2 >= (int)CharCount) break;
			float2 dd = (p.xz - CharPos[c2].xz) / float2(CharRadius.x * 1.5, CharRadius.z * 1.1);
			float r2 = dot(dd, dd);
			float strength = saturate(1 - (CharPos[c2].y - CharRadius.y) * 0.8); // a floating character casts a fainter contact shadow
			light *= lerp(1.0, lerp(0.45, 1.0, smoothstep(0.3, 1.0, r2)), strength);
		}
	}
	light = floor(light * Levels + 0.5) / Levels;
	float luma = dot(albedo.rgb, float3(0.3, 0.59, 0.11));
	float sat = isChar ? CharSaturation : Saturation;
	float3 col = lerp(float3(luma, luma, luma), albedo.rgb, sat);
	if (isChar) col = saturate((col - 0.4) * CharContrast + 0.4);
	float3 c = col * light;
	// Hue-preserving soft shoulder: below Knee nothing changes; above it the brightest channel rolls off towards 1
	// and the other channels scale with it, so strongly lit areas stay orange instead of clipping to pale yellow.
	float m = max(c.r, max(c.g, c.b));
	if (m > Knee)
	{
		float room = 1 - Knee;
		float m2 = Knee + room * (1 - exp(-(m - Knee) / room));
		c *= m2 / m;
	}
	return float4(c, 1);
}

technique Light { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL LightPS(); } }
