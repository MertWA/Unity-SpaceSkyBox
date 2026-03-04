// SpaceSkyboxController.cs
// Sahneye bos bir GameObject ekleyip bu scripti atayin.
// RenderSettings.skybox'a SpaceSkybox materyali atanmis olmali.

using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class SpaceSkyboxController : MonoBehaviour
{
    [Header("Seed")]
    public string seed = "Andromeda";
    public bool autoApplyOnStart = true;

    [Header("Bright Star Colors")]
    public List<Color> brightStarPalette = new List<Color>
    {
        new Color(0.85f, 0.92f, 1.00f),
        new Color(1.00f, 0.96f, 0.82f),
        new Color(1.00f, 0.72f, 0.38f),
        new Color(0.65f, 0.82f, 1.00f),
        new Color(1.00f, 0.42f, 0.32f),
        new Color(0.52f, 1.00f, 0.82f),
        new Color(1.00f, 1.00f, 0.62f),
        new Color(0.92f, 0.55f, 1.00f),
    };

    [Header("Nebula Colors")]
    public List<Color> nebulaPalette = new List<Color>
    {
        new Color(0.42f, 0.00f, 0.92f),
        new Color(0.00f, 0.28f, 0.90f),
        new Color(0.90f, 0.08f, 0.28f),
        new Color(0.00f, 0.75f, 0.55f),
        new Color(0.95f, 0.48f, 0.00f),
        new Color(0.15f, 0.78f, 1.00f),
        new Color(0.78f, 0.00f, 0.48f),
        new Color(0.98f, 0.88f, 0.55f),
    };

    [Header("Background")]
    public Color skyColorBottom  = new Color(0f, 0f, 0.04f);
    public Color skyColorTop     = new Color(0f, 0f, 0.08f);
    public Color horizonColor    = new Color(0.01f, 0f, 0.05f);
    [Range(0.5f, 15f)] public float horizonSharpness = 4f;

    [Header("Stars")]
    [Range(0.2f, 0.95f)]   public float starDensity        = 0.60f;
    [Range(0.5f, 4f)]      public float starBrightness     = 1.8f;
    public Color starColorWarm    = new Color(1f, 0.88f, 0.70f);
    public Color starColorCool    = new Color(0.80f, 0.90f, 1.00f);
    [Range(0f, 1f)]        public float starColorVariation = 0.4f;
    [Range(20, 120)]       public int   starScale           = 60;

    // --- Sabitlenmis degerler (Inspector'da gizli) ---
    [HideInInspector] public float starSizeCore     = 0.0005f;
    [HideInInspector] public float starSizeGlow     = 0.001f;
    [HideInInspector] public float starGlowStrength = 0f;

    [Header("Nebula")]
    public bool  nebulaEnabled  = true;
    public Color nebulaColor1   = new Color(0.42f, 0f, 0.90f);
    public Color nebulaColor2   = new Color(0f, 0.25f, 0.90f);
    public Color nebulaColor3   = new Color(0.90f, 0.10f, 0.30f);
    [Range(0.1f, 2f)]   public float nebulaIntensity = 0.55f;
    [Range(0.5f, 8f)]   public float nebulaScale     = 2.5f;
    [Range(1f, 5f)]     public float nebulaSoftness  = 2.2f;

    [Header("Bright Stars")]
    [Range(0, 12)] public int brightStarCount = 7;
    public Color brightStarColor1 = new Color(0.80f, 0.90f, 1.00f);
    public Color brightStarColor2 = new Color(1.00f, 0.85f, 0.55f);
    public Color brightStarColor3 = new Color(0.65f, 1.00f, 0.85f);
    public Color brightStarColor4 = new Color(1.00f, 0.50f, 0.40f);

    [Header("Bright Star Per-Star Ranges")]
    [Range(0.002f, 0.018f)] public float brightStarSizeMin = 0.004f;
    [Range(0.002f, 0.018f)] public float brightStarSizeMax = 0.013f;
    // Glow sabit: min 0.2 – max 0.5
    const float GLOW_MIN = 0.2f;
    const float GLOW_MAX = 0.5f;

    // Per-star veriler — HideInInspector, custom editor foldout ile gosterilir
    [HideInInspector] public float[] brightStarSizes = new float[12];
    [HideInInspector] public float[] brightStarGlows = new float[12];

    [Header("Milky Way")]
    public bool  milkyWayEnabled   = true;
    public Color milkyWayColor     = new Color(0.35f, 0.45f, 0.75f);
    [Range(0.1f, 2.5f)]  public float milkyWayIntensity = 0.75f;
    [Range(0f, 3.14f)]   public float milkyWayTilt      = 0.52f;
    [Range(1f, 10f)]     public float milkyWayWidth     = 4.5f;

    [Header("Rotation Offset")]
    [Range(0f, 360f)] public float rotationOffset = 0f;

    Material _mat;

    void OnEnable()
    {
        EnforceMinStarValues();
        InitPerStarArraysIfNeeded();
        if (autoApplyOnStart) GenerateFromSeed();
        else ApplyToMaterial();
    }

#if UNITY_EDITOR
    void Update()
    {
        EnforceMinStarValues();
        ApplyToMaterial();
    }
#endif

    void EnforceMinStarValues()
    {
        starSizeCore     = 0.0005f;
        starSizeGlow     = 0.001f;
        starGlowStrength = 0f;
    }

    void InitPerStarArraysIfNeeded()
    {
        if (brightStarSizes == null || brightStarSizes.Length != 12)
            brightStarSizes = new float[12];
        if (brightStarGlows == null || brightStarGlows.Length != 12)
            brightStarGlows = new float[12];
    }

    // Her yildiz icin ayri random size [sizeMin–sizeMax] ve glow [0.2–0.5]
    void GeneratePerStarValues(System.Random r)
    {
        InitPerStarArraysIfNeeded();
        float sMin = Mathf.Min(brightStarSizeMin, brightStarSizeMax);
        float sMax = Mathf.Max(brightStarSizeMin, brightStarSizeMax);
        for (int i = 0; i < 12; i++)
        {
            brightStarSizes[i] = RF(r, sMin, sMax);
            brightStarGlows[i] = RF(r, GLOW_MIN, GLOW_MAX);
        }
    }

    [ContextMenu("Generate From Seed")]
    public void GenerateFromSeed()
    {
        if (string.IsNullOrEmpty(seed)) seed = "Space";
        var r = new System.Random(SeedHash(seed));

        skyColorBottom     = DarkBlue(r, 0.01f, 0.06f);
        skyColorTop        = DarkBlue(r, 0.02f, 0.10f);
        horizonColor       = DarkBlue(r, 0.005f, 0.05f);
        horizonSharpness   = RF(r, 2.5f, 8f);

        starDensity        = RF(r, 0.42f, 0.80f);
        starBrightness     = RF(r, 1.2f, 2.8f);
        starColorVariation = RF(r, 0.25f, 0.65f);
        starScale          = (int)RF(r, 40f, 90f);
        starColorWarm      = Color.HSVToRGB(RF(r,0.06f,0.14f), RF(r,0.3f,0.6f), RF(r,0.9f,1f));
        starColorCool      = Color.HSVToRGB(RF(r,0.55f,0.70f), RF(r,0.3f,0.65f), RF(r,0.85f,1f));

        EnforceMinStarValues();

        nebulaEnabled    = r.NextDouble() > 0.10;
        nebulaColor1     = Pick(r, nebulaPalette);
        nebulaColor2     = Pick(r, nebulaPalette);
        nebulaColor3     = Pick(r, nebulaPalette);
        nebulaIntensity  = RF(r, 0.28f, 0.90f);
        nebulaScale      = RF(r, 1.2f, 5.5f);
        nebulaSoftness   = RF(r, 1.5f, 3.5f);

        brightStarCount  = (int)RF(r, 4f, 11f);
        brightStarColor1 = Pick(r, brightStarPalette);
        brightStarColor2 = Pick(r, brightStarPalette);
        brightStarColor3 = Pick(r, brightStarPalette);
        brightStarColor4 = Pick(r, brightStarPalette);

        // Her yildiz icin ayri size ve glow
        GeneratePerStarValues(r);

        milkyWayEnabled   = r.NextDouble() > 0.12;
        milkyWayColor     = Color.HSVToRGB(RF(r,0.55f,0.80f), RF(r,0.25f,0.60f), RF(r,0.38f,0.72f));
        milkyWayIntensity = RF(r, 0.35f, 1.20f);
        milkyWayTilt      = RF(r, 0.20f, 2.80f);
        milkyWayWidth     = RF(r, 2.5f, 7.5f);

        rotationOffset    = RF(r, 0f, 360f);

        ApplyToMaterial();
#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
        Debug.Log("[SpaceSkybox] Seed: " + seed);
    }

    [ContextMenu("Random Seed")]
    public void RandomizeSeed()
    {
        seed = System.Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
        GenerateFromSeed();
        Debug.Log("[SpaceSkybox] Random seed: " + seed);
    }

    public void ApplyToMaterial()
    {
        if (_mat == null) _mat = RenderSettings.skybox;
        if (_mat == null || !_mat.shader.name.Contains("SpaceSkybox")) return;

        InitPerStarArraysIfNeeded();

        _mat.SetColor("_SkyColor1",          skyColorBottom);
        _mat.SetColor("_SkyColor2",          skyColorTop);
        _mat.SetColor("_HorizonColor",       horizonColor);
        _mat.SetFloat("_HorizonSharpness",   horizonSharpness);
        _mat.SetFloat("_StarDensity",        starDensity);
        _mat.SetFloat("_StarSizeCore",       starSizeCore);
        _mat.SetFloat("_StarSizeGlow",       starSizeGlow);
        _mat.SetFloat("_StarBrightness",     starBrightness);
        _mat.SetFloat("_StarGlowStrength",   starGlowStrength);
        _mat.SetColor("_StarColorWarm",      starColorWarm);
        _mat.SetColor("_StarColorCool",      starColorCool);
        _mat.SetFloat("_StarColorVariation", starColorVariation);
        _mat.SetFloat("_StarScale",          (float)starScale);
        _mat.SetFloat("_NebulaEnabled",      nebulaEnabled ? 1f : 0f);
        _mat.SetColor("_NebulaColor1",       nebulaColor1);
        _mat.SetColor("_NebulaColor2",       nebulaColor2);
        _mat.SetColor("_NebulaColor3",       nebulaColor3);
        _mat.SetFloat("_NebulaIntensity",    nebulaIntensity);
        _mat.SetFloat("_NebulaScale",        nebulaScale);
        _mat.SetFloat("_NebulaSoftness",     nebulaSoftness);
        _mat.SetFloat("_BrightStarCount",    (float)brightStarCount);
        _mat.SetFloatArray("_BrightStarSizes", brightStarSizes);
        _mat.SetFloatArray("_BrightStarGlows", brightStarGlows);
        _mat.SetColor("_BrightStarColor1",   brightStarColor1);
        _mat.SetColor("_BrightStarColor2",   brightStarColor2);
        _mat.SetColor("_BrightStarColor3",   brightStarColor3);
        _mat.SetColor("_BrightStarColor4",   brightStarColor4);
        _mat.SetFloat("_MilkyWayEnabled",    milkyWayEnabled ? 1f : 0f);
        _mat.SetColor("_MilkyWayColor",      milkyWayColor);
        _mat.SetFloat("_MilkyWayIntensity",  milkyWayIntensity);
        _mat.SetFloat("_MilkyWayTilt",       milkyWayTilt);
        _mat.SetFloat("_MilkyWayWidth",      milkyWayWidth);
        _mat.SetFloat("_RotationOffset",     rotationOffset);
    }

    static int SeedHash(string s)
    {
        unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h; }
    }
    static float RF(System.Random r, float mn, float mx) => mn + (float)r.NextDouble() * (mx - mn);
    static Color Pick(System.Random r, List<Color> list) => list.Count > 0 ? list[r.Next(list.Count)] : Color.white;
    static Color DarkBlue(System.Random r, float minV, float maxV)
    {
        float b = RF(r, minV, maxV);
        return new Color(b * RF(r,0.1f,0.4f), b * RF(r,0.2f,0.55f), b);
    }
}

// =====================================================================
//  CUSTOM EDITOR
// =====================================================================
#if UNITY_EDITOR
[CustomEditor(typeof(SpaceSkyboxController))]
public class SpaceSkyboxControllerEditor : Editor
{
    bool showPerStarFoldout = false;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var ctrl = (SpaceSkyboxController)target;

        EditorGUILayout.Space(8);

        // Per-star degerleri gosteren foldout (read-only)
        showPerStarFoldout = EditorGUILayout.Foldout(showPerStarFoldout, "Per-Star Size / Glow (Read-only)");
        if (showPerStarFoldout && ctrl.brightStarSizes != null && ctrl.brightStarGlows != null)
        {
            EditorGUI.indentLevel++;
            int count = Mathf.Min(ctrl.brightStarCount, 12);
            for (int i = 0; i < count; i++)
            {
                float sz = ctrl.brightStarSizes.Length > i ? ctrl.brightStarSizes[i] : 0f;
                float gl = ctrl.brightStarGlows.Length  > i ? ctrl.brightStarGlows[i] : 0f;
                EditorGUILayout.LabelField(
                    $"Star {i:D2}",
                    $"Size: {sz:F4}   Glow: {gl:F3}",
                    EditorStyles.miniLabel);
            }
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);

        GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
        if (GUILayout.Button("🎲  Random Seed", GUILayout.Height(36)))
        {
            Undo.RecordObject(ctrl, "Random Seed");
            ctrl.RandomizeSeed();
            EditorUtility.SetDirty(ctrl);
        }
        GUI.backgroundColor = Color.white;

        GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
        if (GUILayout.Button("🌌  Generate From Seed", GUILayout.Height(28)))
        {
            Undo.RecordObject(ctrl, "Generate From Seed");
            ctrl.GenerateFromSeed();
            EditorUtility.SetDirty(ctrl);
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            "Her bright star kendi random Size [SizeMin–SizeMax] ve Glow [0.20–0.50] degerine sahip.\n" +
            "Star Core / Glow / GlowStrength minimum degere kilitlenmistir.",
            MessageType.Info);
    }
}
#endif
