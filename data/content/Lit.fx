// Milestone 3 light pass. Reads the colour, normal and height targets, and lights each pixel: ambient + point
// lights with wall shadows and character ellipsoid shadows, steps the brightness for the posterised look, then
// soft-clips the result (hue-preserving). A pixel marked as self-lit keeps its own colour instead.
// No loop here uses `break`: the compiler turns it into a test that never fires, so the loop runs on anyway (the
// build fails on one, see tools/ShaderCheck). In the loops that had one, each `continue` also moved the index on
// twice, skipping the next light or character. Skip with `continue`, and compare screenshots after changing any loop.
#if OPENGL
	#define SV_POSITION POSITION
	#define VS_SHADERMODEL vs_3_0
	#define PS_SHADERMODEL ps_3_0
#else
	#define VS_SHADERMODEL vs_4_0_level_9_1
	#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

#define LIGHTS 8
#define CHARS 12
#define LOOKS 5             // character look slots (CharacterLooks.ShaderSlots)
#define MARKFIRST (128.0 / 255) // the normal picture's alpha for look slot 0, and the step down to each next slot (CharacterLooks)
#define MARKSTEP (26.0 / 255)
#define SELFLITMARK (215.0 / 255) // the normal picture's alpha for a pixel that shows its own colour (FramePainter.SelfLitNormalMarkAlpha)
#define MARKSLACK (4.0 / 255)     // how far off that a read may be; far less than the gap to any other mark
#define HEIGHTSCALE 4       // units in a full height texel (SceneMetrics.MaxWallHeightUnits); a mismatch misplaces every height and shadow
#define COSA 0.8660254
#define SINA 0.5
#define INVSQRT2 0.70710678
#define WALLTILES 16        // tiles a light ray is followed through, so the most texture reads per light and pixel. At least 11 units; a wall further along casts no shadow, though a torch still shows faintly on surfaces beyond that (ROADMAP)
#define WALLSTARTOFF 0.12   // units the ray starts out from the surface, so a wall face does not start inside its own wall
#define WALLSTARTFRONT 0.15 // and scene units towards the viewer: a pixel is 1 / 7 deep on the floor, so floor at the foot of a wall can be rebuilt inside the wall's tile, which casts no shadow on it
#define WALLBIAS 0.03       // units a wall must rise above the ray: more than one step of a stored height (4 / 255)
#define MAXKNEE 0.99        // the tone curve divides by 1 - knee, so a knee tuned to 1 or above is held here; above 1 it brightens without limit
#define MINTILEDELTA 0.001  // units; a ray that hardly moves along an axis never crosses a tile edge there, and nothing divides by zero

float Ppu;               // pixels per world unit
float2 Res;              // lit target size in pixels
float2 Origin;           // screen pixel of scene (0,0,0)
float2 MapSize;          // tiles
float3 LightPos[LIGHTS]; // scene space
float3 LightCol[LIGHTS];
float LightCount;
// Every slot of CharPos and CharRadius is evaluated: unused ones need a non-zero radius and no visible effect (CasterSlots).
float3 CharPos[CHARS];   // ellipsoid centres, scene space
float CharCount;
float3 CharRadius[CHARS]; // per-caster ellipsoid radii
float3 Ambient;
float Atten;             // light falloff k
float Levels;            // brightness steps
float TorchCount;        // the first lights are torches
float Flicker;           // torch flicker multiplier, applied after the quantisation (1 = off)
float Saturation;        // albedo saturation, 1 = as drawn
float CharSaturation, CharContrast; // unused since the exporter grades characters (kept for the old call sites)
float Knee;              // tone-map knee (default 0.8)
// Live tuning, one entry per character look slot (defaults reproduce the baseline look exactly)
float4 CGrade[LOOKS];    // gain, gamma, saturation, contrast
float4 CLight[LOOKS];    // wrap scale, wrap offset, minimum self-light, inner-line darken
float4 CRim[LOOKS];      // rim on (0/1), rim gain, rim self-light, tint amount (cool blue-white)
float4 CEdge;            // rim height threshold, inner height threshold, inner normal dot threshold, 0
float Debug;             // 0 lit, 1 colour only, 2 height-rebuilt position

sampler2D ColourTex : register(s0);
sampler2D NormalTex : register(s1);
sampler2D HeightTex : register(s2); // stored height / 4
sampler2D TileTex   : register(s3); // wall height / 4, one texel per map tile

struct VSIn  { float4 Pos : POSITION0; float4 Col : COLOR0; float2 UV : TEXCOORD0; };
struct VSOut { float4 Pos : SV_POSITION; float4 Col : COLOR0; float2 UV : TEXCOORD0; };

VSOut VS(VSIn i) { VSOut o; o.Pos = i.Pos; o.Col = i.Col; o.UV = i.UV; return o; }

float2 SceneToTiles(float3 scene) { return float2(scene.x + scene.z, scene.z - scene.x) * INVSQRT2; }

// 0 when a wall stands between a surface point and a light, else 1. Visits every tile the ray crosses, in order, so no wall is
// stepped over and shadow edges are straight. The first tile (the surface's own) and the light's tile cast no shadow on this ray:
// a wall face and a light touching a wall are not shadowed by the wall they sit on.
float WallLight(float3 from, float3 to)
{
	float2 start = SceneToTiles(from);
	float2 delta = SceneToTiles(to) - start;
	float2 dir = float2(delta.x < 0 ? -1 : 1, delta.y < 0 ? -1 : 1);
	float2 perTile = 1 / max(abs(delta), MINTILEDELTA); // share of the ray from one tile edge to the next, per axis
	float2 tile = floor(start);
	float2 inTile = start - tile;
	float2 next = float2(delta.x < 0 ? inTile.x : 1 - inTile.x, delta.y < 0 ? inTile.y : 1 - inTile.y) * perTile; // where the ray meets the next edge, per axis
	float lit = 1;
	[loop]
	for (int s = 0; s < WALLTILES; s++)
	{
		float enter = min(next.x, next.y);
		float2 cross = next.x < next.y ? float2(1, 0) : float2(0, 1);
		tile += dir * cross;
		next += perTile * cross;
		float leave = min(next.x, next.y);
		if (leave < 1) // alone on purpose: joined to another test it compiles to `x != -x`, which the Android emulator takes as true for 0
		{
			float wall = tex2Dlod(TileTex, float4((tile + 0.5) / MapSize, 0, 0)).r * HEIGHTSCALE;
			float rayLow = min(lerp(from.y, to.y, enter), lerp(from.y, to.y, leave));
			if (wall > rayLow + WALLBIAS) lit = 0;
		}
	}
	return lit;
}

float4 LightPS(VSOut i) : COLOR0
{
	float4 albedo = tex2D(ColourTex, i.UV);
	float4 nt = tex2D(NormalTex, i.UV);
	float3 n = normalize(nt.xyz * 2 - 1);
	bool isChar = nt.a < 0.75; // the normal pass marks characters with alpha 0.5 and below; how far below says which look
	// This pixel's look, summed with weights of 0 or 1: no index worked out at run time and no comparison to mis-compile.
	float slot = clamp(floor((MARKFIRST - nt.a) / MARKSTEP + 0.5), 0, LOOKS - 1);
	float4 grade = 0, wrap = 0, edge = 0;
	[unroll]
	for (int l = 0; l < LOOKS; l++)
	{
		float mine = saturate(1 - abs(slot - l));
		grade += CGrade[l] * mine;
		wrap += CLight[l] * mine;
		edge += CRim[l] * mine;
	}
	float h = tex2D(HeightTex, i.UV).r * HEIGHTSCALE;
	float2 px = i.UV * Res;
	float sx = (px.x - Origin.x) / Ppu;
	float v = (Origin.y - px.y) / Ppu;
	float sz = (h * COSA - v) / SINA;
	float3 p = float3(sx, h, sz);
	if (Debug > 1.5) return float4(frac(p.x * 0.5), frac(p.y), frac(p.z * 0.5), 1);
	if (Debug > 0.5) return float4(albedo.rgb, 1);

	float3 light = Ambient;
	float3 tl = float3(0, 0, 0); // torch part of the light
	float3 wallRayStart = p + n * WALLSTARTOFF + float3(0, 0, WALLSTARTFRONT);
	for (int k = 0; k < LIGHTS; k++)
	{
		if (k >= (int)LightCount) continue;
		float3 toL = LightPos[k] - p;
		float dist2 = dot(toL, toL);
		float dist = sqrt(dist2);
		float3 dir = toL / max(dist, 0.001);
		float lambert = max(0, dot(n, dir));
		if (isChar) lambert = saturate(dot(n, dir) * wrap.x + wrap.y); // wrap lighting: sprites facing the camera still take some warm light from lights behind them, with a clear lit and dark side
		float3 contrib = LightCol[k] * lambert / (1 + Atten * dist2);
		if (dot(contrib, float3(1, 1, 1)) < 0.01) continue;

		float shadow = WallLight(wallRayStart, LightPos[k]);
		if (shadow > 0)
		{
			[loop]
			for (int c = 0; c < CHARS; c++)
			{
				if (c >= (int)CharCount) continue;
				float3 cr = CharRadius[c];
				float3 ol = (LightPos[k] - CharPos[c]) / cr;
				if (dot(ol, ol) < 6.0) continue; // a light inside this caster (a fireball hitting it) is not blocked by it
				float3 o = (p - CharPos[c]) / cr;
				if (dot(o, o) < 1.5) continue; // inside or touching this caster: it does not shadow itself
				float3 d = dir / cr;
				float a = dot(d, d);
				float b = dot(o, d);
				float disc = b * b - a * (dot(o, o) - 1);
				if (disc > 0)
				{
					float t = (-b - sqrt(disc)) / a;
					if (t > 0 && t < dist) shadow = 0;
				}
			}
		}
		light += contrib * shadow;
		if (k < (int)TorchCount) tl += contrib * shadow;
	}
	// A soft contact shadow under each character ties it to the floor.
	if (!isChar && h < 0.3)
	{
		[loop]
		for (int c2 = 0; c2 < CHARS; c2++)
		{
			if (c2 >= (int)CharCount) continue;
			float2 dd = (p.xz - CharPos[c2].xz) / float2(CharRadius[c2].x * 1.5, CharRadius[c2].z * 1.1);
			float r2 = dot(dd, dd);
			float strength = saturate(1 - (CharPos[c2].y - CharRadius[c2].y) * 0.8); // a floating character casts a fainter contact shadow
			light *= lerp(1.0, lerp(0.45, 1.0, smoothstep(0.3, 1.0, r2)), strength);
		}
	}
	if (isChar) light = max(light, wrap.zzz); // minimum self-light (0 = off)
	float lumTot = max(dot(light, float3(1, 1, 1)), 0.0001);
	float tShare = round(saturate(dot(tl, float3(1, 1, 1)) / lumTot) * 3) / 3; // torch share in thirds: no band edge moves with the flicker
	light = floor(light * Levels + 0.5) / Levels;
	light *= 1 + (Flicker - 1) * tShare;
	float luma = dot(albedo.rgb, float3(0.3, 0.59, 0.11));
	float sat = isChar ? grade.z : Saturation;
	float3 col = lerp(float3(luma, luma, luma), albedo.rgb, sat);
	float rim = 0, inner = 0;
	if (isChar)
	{
		col = col * lerp(float3(1, 1, 1), float3(0.82, 0.93, 1.1), edge.w); // optional cool tint (0 = off)
		col = saturate((col - 0.4) * grade.w + 0.4);
		col = col * grade.x;
		if (grade.y != 1) col = pow(saturate(col), grade.y);
		// neighbours (4): a non-character or much lower neighbour makes a rim pixel; a character neighbour at a different height or normal makes an inner line
		float2 du[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
		for (int q = 0; q < 4; q++)
		{
			float2 uv = i.UV + du[q] / Res;
			float4 nn = tex2Dlod(NormalTex, float4(uv, 0, 0));
			float hn = tex2Dlod(HeightTex, float4(uv, 0, 0)).r * HEIGHTSCALE;
			if (nn.a >= 0.75 || hn < h - CEdge.x) rim = 1;
			else
			{
				float3 n2 = normalize(nn.xyz * 2 - 1);
				if (abs(hn - h) > CEdge.y || dot(n, n2) < CEdge.z) inner = 1;
			}
		}
		rim *= edge.x;
		if (rim > 0.5) inner = 0;
		col *= lerp(1, edge.y, rim);
		col *= 1 - wrap.w * inner;
	}
	float3 c = col * light;
	if (rim > 0.5) c += col * edge.z; // light-independent minimum at rim pixels, tinted by the albedo
	// Hue-preserving soft shoulder: below Knee nothing changes; above it the brightest channel rolls off towards 1
	// and the other channels scale with it, so strongly lit areas stay orange instead of clipping to pale yellow.
	float m = max(c.r, max(c.g, c.b));
	float knee = min(Knee, MAXKNEE);
	if (m > knee)
	{
		float room = 1 - knee;
		float m2 = knee + room * (1 - exp(-(m - knee) / room));
		c *= m2 / m;
	}
	// A self-lit pixel takes no light, shadow or band: it glows with its own colour and uses no light slot.
	c = lerp(c, albedo.rgb, step(abs(nt.a - SELFLITMARK), MARKSLACK));
	return float4(c, 1);
}

technique Light { pass P0 { VertexShader = compile VS_SHADERMODEL VS(); PixelShader = compile PS_SHADERMODEL LightPS(); } }
