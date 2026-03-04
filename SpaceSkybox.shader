Shader "Skybox/SpaceSkybox"
{
    Properties
    {
        _SkyColor1          ("Sky Bottom Color",      Color)          = (0.0, 0.0, 0.04, 1)
        _SkyColor2          ("Sky Top Color",         Color)          = (0.0, 0.0, 0.08, 1)
        _HorizonColor       ("Horizon Color",         Color)          = (0.01, 0.0, 0.05, 1)
        _HorizonSharpness   ("Horizon Sharpness",     Range(0.5, 15)) = 4.0

        _StarDensity        ("Star Density",          Range(0.2, 0.95)) = 0.6
        _StarSizeCore       ("Star Core Size",        Range(0.0005, 0.004)) = 0.0005
        _StarSizeGlow       ("Star Glow Radius",      Range(0.001, 0.012)) = 0.001
        _StarBrightness     ("Star Brightness",       Range(0.5, 4.0)) = 1.8
        _StarGlowStrength   ("Star Glow Strength",    Range(0.0, 1.0)) = 0.0
        _StarColorWarm      ("Star Color Warm",       Color)          = (1.0, 0.88, 0.70, 1)
        _StarColorCool      ("Star Color Cool",       Color)          = (0.80, 0.90, 1.00, 1)
        _StarColorVariation ("Star Color Variation",  Range(0.0, 1.0)) = 0.4
        _StarScale          ("Star Grid Scale",       Range(20, 120))  = 60

        _NebulaEnabled      ("Nebula (0=off 1=on)",   Float)          = 1.0
        _NebulaColor1       ("Nebula Color 1",        Color)          = (0.4, 0.0, 0.9, 1)
        _NebulaColor2       ("Nebula Color 2",        Color)          = (0.0, 0.25, 0.9, 1)
        _NebulaColor3       ("Nebula Color 3",        Color)          = (0.9, 0.1, 0.3, 1)
        _NebulaIntensity    ("Nebula Intensity",      Range(0.1, 2.0)) = 0.55
        _NebulaScale        ("Nebula Scale",          Range(0.5, 8.0)) = 2.5
        _NebulaSoftness     ("Nebula Softness",       Range(1.0, 5.0)) = 2.2

        _BrightStarCount    ("Bright Star Count",     Range(0, 12))   = 7
        // Per-star size ve glow artik array olarak C# tarafindan SetFloatArray ile beslenir
        _BrightStarColor1   ("Bright Star Color A",   Color)          = (0.80, 0.90, 1.00, 1)
        _BrightStarColor2   ("Bright Star Color B",   Color)          = (1.00, 0.85, 0.55, 1)
        _BrightStarColor3   ("Bright Star Color C",   Color)          = (0.65, 1.00, 0.85, 1)
        _BrightStarColor4   ("Bright Star Color D",   Color)          = (1.00, 0.50, 0.40, 1)

        _MilkyWayEnabled    ("Milky Way (0=off 1=on)", Float)         = 1.0
        _MilkyWayColor      ("Milky Way Color",       Color)          = (0.35, 0.45, 0.75, 1)
        _MilkyWayIntensity  ("Milky Way Intensity",   Range(0.1, 2.5)) = 0.75
        _MilkyWayTilt       ("Milky Way Tilt",        Range(0.0, 3.14)) = 0.52
        _MilkyWayWidth      ("Milky Way Width",       Range(1.0, 10.0)) = 4.5

        _RotationOffset     ("Rotation Offset (deg)", Range(0, 360))  = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   3.0
            #include "UnityCG.cginc"

            fixed4 _SkyColor1, _SkyColor2, _HorizonColor;
            float  _HorizonSharpness;

            float  _StarDensity, _StarSizeCore, _StarSizeGlow;
            float  _StarBrightness, _StarGlowStrength, _StarColorVariation, _StarScale;
            fixed4 _StarColorWarm, _StarColorCool;

            float  _NebulaEnabled;
            fixed4 _NebulaColor1, _NebulaColor2, _NebulaColor3;
            float  _NebulaIntensity, _NebulaScale, _NebulaSoftness;

            float  _BrightStarCount;
            // Per-star arrays (12 element, C# SetFloatArray ile beslenir)
            float  _BrightStarSizes[12];
            float  _BrightStarGlows[12];
            fixed4 _BrightStarColor1, _BrightStarColor2, _BrightStarColor3, _BrightStarColor4;

            float  _MilkyWayEnabled;
            fixed4 _MilkyWayColor;
            float  _MilkyWayIntensity, _MilkyWayTilt, _MilkyWayWidth;

            float  _RotationOffset;

            struct appdata { float4 vertex : POSITION; };
            struct v2f     { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            // --- Hash ---
            float hash31(float3 p)
            {
                p  = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }
            float3 hash33(float3 p)
            {
                return float3(
                    hash31(p),
                    hash31(p + float3(17.3, 5.7, 2.1)),
                    hash31(p + float3(3.9, 11.1, 7.5))
                );
            }

            // --- Noise ---
            float noise3(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(hash31(i),             hash31(i+float3(1,0,0)), f.x),
                         lerp(hash31(i+float3(0,1,0)), hash31(i+float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash31(i+float3(0,0,1)), hash31(i+float3(1,0,1)), f.x),
                         lerp(hash31(i+float3(0,1,1)), hash31(i+float3(1,1,1)), f.x), f.y),
                    f.z);
            }
            float fbm3(float3 p)
            {
                float3 s = float3(1.7, 9.2, 2.3); float v = 0.0;
                v += 0.500 * noise3(p); p = p * 2.1 + s;
                v += 0.250 * noise3(p); p = p * 2.1 + s;
                v += 0.125 * noise3(p);
                return v;
            }
            float fbm4(float3 p)
            {
                float3 s = float3(1.7, 9.2, 2.3); float v = 0.0;
                v += 0.5000 * noise3(p); p = p * 2.1 + s;
                v += 0.2500 * noise3(p); p = p * 2.1 + s;
                v += 0.1250 * noise3(p); p = p * 2.1 + s;
                v += 0.0625 * noise3(p);
                return v;
            }

            // --- Rotation ---
            float3 rotateY(float3 v, float a)
            {
                float s = sin(a), c = cos(a);
                return float3(c*v.x + s*v.z, v.y, -s*v.x + c*v.z);
            }
            float3 rotateX(float3 v, float a)
            {
                float s = sin(a), c = cos(a);
                return float3(v.x, c*v.y - s*v.z, s*v.y + c*v.z);
            }

            // --- 3D cell stars ---
            fixed3 drawStars(float3 dir)
            {
                float3 scaled = dir * _StarScale;
                float3 cell   = floor(scaled);
                float  thr    = 1.0 - _StarDensity;
                fixed3 result = fixed3(0, 0, 0);

                for (int dz = -1; dz <= 1; dz++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    float3 nc  = cell + float3(dx, dy, dz);
                    float3 rnd = hash33(nc);
                    if (rnd.z < thr) continue;

                    float3 sp = normalize(nc + rnd * 0.95 + 0.025);
                    float  d  = distance(dir, sp);

                    float core = smoothstep(_StarSizeCore, 0.0, d);
                    float halo = exp(-d / (_StarSizeGlow + 0.0001)) * _StarGlowStrength;
                    float val  = core + halo * (1.0 - core);
                    if (val < 0.002) continue;

                    fixed3 col = lerp(
                        fixed3(1, 1, 1),
                        lerp(_StarColorWarm.rgb, _StarColorCool.rgb, rnd.y),
                        _StarColorVariation
                    );
                    result += col * val * _StarBrightness * (0.6 + rnd.x * 0.4);
                }
                return result;
            }

            // --- Bright star color ---
            fixed3 brightColor(float t)
            {
                float g = frac(t * 4.0);
                if      (t < 0.25) return lerp(_BrightStarColor1.rgb, _BrightStarColor2.rgb, g);
                else if (t < 0.50) return lerp(_BrightStarColor2.rgb, _BrightStarColor3.rgb, g);
                else if (t < 0.75) return lerp(_BrightStarColor3.rgb, _BrightStarColor4.rgb, g);
                else               return lerp(_BrightStarColor4.rgb, _BrightStarColor1.rgb, g);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                dir = rotateY(dir, _RotationOffset * 0.017453);

                // Background
                float upF    = saturate(dir.y);
                float horizF = pow(1.0 - abs(dir.y), _HorizonSharpness);
                fixed3 col   = lerp(lerp(_SkyColor1.rgb, _SkyColor2.rgb, upF), _HorizonColor.rgb, horizF * 0.5);

                // Milky Way
                if (_MilkyWayEnabled > 0.5)
                {
                    float3 md   = rotateX(dir, _MilkyWayTilt);
                    float  band = exp(-md.y * md.y * _MilkyWayWidth * 7.0);
                    float  dens = pow(saturate(fbm4(md * 2.8) * (fbm3(md * 5.5 + float3(3.1,1.2,0.9)) * 1.4 + 0.6)), 1.6);
                    float  temp = fbm3(md * 3.5 + float3(5,3,1));
                    col += lerp(_MilkyWayColor.rgb, _MilkyWayColor.rgb * fixed3(1.6,1.3,0.85), temp) * dens * band * _MilkyWayIntensity;
                    col += pow(noise3(md * 55.0), 7.0) * band * _MilkyWayColor.rgb * _MilkyWayIntensity * 0.5;
                }

                // Nebula
                if (_NebulaEnabled > 0.5)
                {
                    float n1 = fbm4(dir * _NebulaScale);
                    float n2 = fbm3(dir * _NebulaScale * 1.6 + float3(5.2,1.3,2.8));
                    float m1 = pow(saturate(n1 * n2 * 2.6), _NebulaSoftness);
                    float t1 = fbm3(dir * _NebulaScale * 0.45 + float3(1,2,3));
                    fixed3 nc = (t1 < 0.5)
                        ? lerp(_NebulaColor1.rgb, _NebulaColor2.rgb, t1 * 2.0)
                        : lerp(_NebulaColor2.rgb, _NebulaColor3.rgb, (t1 - 0.5) * 2.0);
                    col += nc * m1 * _NebulaIntensity;
                }

                // Small stars
                col += drawStars(dir);

                // Bright stars — her biri kendi size ve glow degerini kullaniyor
                int bc = (int)floor(clamp(_BrightStarCount, 0.0, 12.0));

                #define BS(IDX) { \
                    float h1 = hash21(float2(IDX*1.317+100.0, IDX*2.159+50.0)); \
                    float h2 = hash21(float2(IDX*2.512+200.0, IDX*1.273+75.0)); \
                    float h3 = hash21(float2(IDX*3.141+300.0, IDX*0.891+25.0)); \
                    float3 bp = float3(sin(acos(1.0-2.0*h2))*cos(h1*6.28318), cos(acos(1.0-2.0*h2)), sin(acos(1.0-2.0*h2))*sin(h1*6.28318)); \
                    float  bd = distance(dir, bp); \
                    float  bSize = _BrightStarSizes[IDX]; \
                    float  bGlow = _BrightStarGlows[IDX]; \
                    float  c2 = smoothstep(bSize, 0.0, bd); \
                    float  g2 = exp(-bd * 55.0) * bGlow * 0.38; \
                    float  h2b = exp(-bd * 18.0) * bGlow * 0.10; \
                    if (IDX < bc) col += brightColor(h3) * (c2 + g2 + h2b); \
                }
                BS(0) BS(1) BS(2) BS(3) BS(4) BS(5)
                BS(6) BS(7) BS(8) BS(9) BS(10) BS(11)
                #undef BS

                // Tone map
                col = col / (col + 0.75) * 1.75;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
