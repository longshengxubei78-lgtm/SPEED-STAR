using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates HDRP/Lit materials for the stage's building materials (M_*) from the T_* texture sets and
/// remaps them onto AsphaltStyle_CityCircuit.fbx.
/// Put this file in an "Editor" folder, put the textures in Assets/Stage/Textures/Buildings,
/// then run  Tools > Stage > Setup HDRP Building Materials.
/// It also creates HDRP/Lit materials for the stage's road / sidewalk / terrain / barrier materials from
/// Assets/Stage/Textures/Stage (set IncludeStageMaterials = false to skip). The water material (M_Water) is never touched.
/// </summary>
public static class StageBuildingMaterialSetup
{
    struct Def
    {
        public string name; public bool tex; public bool em;
        public Color color; public float metallic; public float smooth; public float emission;
        public Def(string name, bool tex, bool em, Color color, float metallic, float smooth, float emission)
        { this.name = name; this.tex = tex; this.em = em; this.color = color; this.metallic = metallic; this.smooth = smooth; this.emission = emission; }
    }

    static readonly Def[] Defs =
    {
        new Def("Curtain_A", true, true, new Color(1f, 1f, 1f), 0.1f, 0.9f, 25.0f),
        new Def("Curtain_B", true, true, new Color(1f, 1f, 1f), 0.1f, 0.9f, 25.0f),
        new Def("Punched_Concrete", true, true, new Color(1f, 1f, 1f), 0.0f, 0.4f, 25.0f),
        new Def("Punched_Beige", true, true, new Color(1f, 1f, 1f), 0.0f, 0.35f, 25.0f),
        new Def("Punched_Brick", true, true, new Color(1f, 1f, 1f), 0.0f, 0.3f, 25.0f),
        new Def("Ribbon_Window", true, true, new Color(1f, 1f, 1f), 0.0f, 0.5f, 25.0f),
        new Def("Glass_Blue", true, true, new Color(1f, 1f, 1f), 0.1f, 0.92f, 25.0f),
        new Def("Glass_Dark", true, true, new Color(1f, 1f, 1f), 0.1f, 0.93f, 25.0f),
        new Def("Glass_Window", true, true, new Color(1f, 1f, 1f), 0.05f, 0.9f, 25.0f),
        new Def("Glass_Balcony", true, false, new Color(1f, 1f, 1f), 0.0f, 0.95f, 0.0f),
        new Def("Wall_Concrete_White", true, false, new Color(1f, 1f, 1f), 0.0f, 0.3f, 0.0f),
        new Def("Wall_Concrete_Gray", true, false, new Color(1f, 1f, 1f), 0.0f, 0.28f, 0.0f),
        new Def("Wall_Stone", true, false, new Color(1f, 1f, 1f), 0.0f, 0.4f, 0.0f),
        new Def("Wall_Brick", true, false, new Color(1f, 1f, 1f), 0.0f, 0.3f, 0.0f),
        new Def("Wall_Terracotta", true, false, new Color(1f, 1f, 1f), 0.0f, 0.25f, 0.0f),
        new Def("Wall_Metal", true, false, new Color(1f, 1f, 1f), 0.85f, 0.55f, 0.0f),
        new Def("Wall_Corrugated", true, false, new Color(1f, 1f, 1f), 0.6f, 0.45f, 0.0f),
        new Def("Frame_Aluminium", false, false, new Color(0.1f, 0.11f, 0.13f), 0.9f, 0.6f, 0.0f),
        new Def("Roof_Equipment", false, false, new Color(0.55f, 0.57f, 0.6f), 0.5f, 0.4f, 0.0f),
        new Def("Storefront", true, true, new Color(1f, 1f, 1f), 0.3f, 0.8f, 80.0f),
        new Def("Billboard", true, true, new Color(1f, 1f, 1f), 0.0f, 0.5f, 120.0f),
        new Def("Neon", true, true, new Color(1f, 1f, 1f), 0.0f, 0.5f, 400.0f),
        new Def("Tree_Foliage", true, false, new Color(1f, 1f, 1f), 0.0f, 0.3f, 0.0f),
        new Def("Tree_Trunk", false, false, new Color(0.25f, 0.17f, 0.1f), 0.0f, 0.2f, 0.0f),
        new Def("Container", true, false, new Color(1f, 1f, 1f), 0.5f, 0.4f, 0.0f),
        new Def("Asphalt_Lot", true, false, new Color(1f, 1f, 1f), 0.0f, 0.25f, 0.0f),
        new Def("Crane_Yellow", false, false, new Color(0.9f, 0.65f, 0.05f), 0.3f, 0.5f, 0.0f),
    };

    struct StageDef
    {
        public string name; public string tex; public Color color; public float metallic; public float smooth; public Color emissive; public float emissionNits;
        public StageDef(string name, string tex, Color color, float metallic, float smooth, Color emissive, float emissionNits)
        { this.name = name; this.tex = tex; this.color = color; this.metallic = metallic; this.smooth = smooth; this.emissive = emissive; this.emissionNits = emissionNits; }
    }

    // Road / terrain / props materials of the stage (Base Color only). M_Water is intentionally NOT included.
    static readonly StageDef[] StageDefs =
    {
        new StageDef("Road_Concrete", "road.png", Color.white, 0f, 0.25f, Color.black, 0f),
        new StageDef("Sidewalk", "sidewalk.png", Color.white, 0f, 0.20f, Color.black, 0f),
        new StageDef("Concrete", "concrete.png", Color.white, 0f, 0.15f, Color.black, 0f),
        new StageDef("ConcreteDark", "concrete_dark.png", Color.white, 0f, 0.15f, Color.black, 0f),
        new StageDef("Barrier_RedWhite", "barrier.png", Color.white, 0f, 0.30f, Color.black, 0f),
        new StageDef("Ground_City", "ground.png", Color.white, 0f, 0.15f, Color.black, 0f),
        new StageDef("Mountain", "mountain.png", Color.white, 0f, 0.10f, Color.black, 0f),
        new StageDef("StartLine", "startline.png", Color.white, 0f, 0.30f, Color.black, 0f),
        new StageDef("Roof", null, new Color(0.22f, 0.22f, 0.24f), 0f, 0.10f, Color.black, 0f),
        new StageDef("Gantry", null, new Color(0.10f, 0.10f, 0.12f), 0.5f, 0.40f, Color.black, 0f),
        new StageDef("Accent_Orange", null, new Color(0.95f, 0.35f, 0.04f), 0f, 0.50f, Color.black, 0f),
        new StageDef("Props", null, new Color(0.12f, 0.12f, 0.14f), 0.3f, 0.40f, Color.black, 0f),
        new StageDef("Guardrail_Steel", null, new Color(0.66f, 0.69f, 0.72f), 0.9f, 0.60f, Color.black, 0f),
        new StageDef("Light_Emissive", null, new Color(1f, 1f, 0.9f), 0f, 0.50f, new Color(1f, 0.95f, 0.8f), 2000f),
    };

    const bool IncludeStageMaterials = true;
    const string StageTexFolder = "Assets/Stage/Textures/Stage";
    const string TexFolder = "Assets/Stage/Textures/Buildings";
    const string MatFolder = "Assets/Stage/Materials/Buildings";
    const string FbxName = "AsphaltStyle_CityCircuit";

    [MenuItem("Tools/Stage/Setup HDRP Building Materials")]
    public static void Run()
    {
        var lit = Shader.Find("HDRP/Lit");
        if (lit == null) { Debug.LogError("HDRP/Lit shader not found. Is the HDRP package installed and the project using HDRP?"); return; }
        if (!AssetDatabase.IsValidFolder(TexFolder)) { Debug.LogError("Texture folder not found: " + TexFolder); return; }

        ConfigureTextures();
        EnsureFolder(MatFolder);

        var made = new System.Collections.Generic.Dictionary<string, Material>();
        foreach (var d in Defs) made[d.name] = Make(d, lit);
        if (IncludeStageMaterials)
            foreach (var d in StageDefs) made[d.name] = MakeStage(d, lit);
        AssetDatabase.SaveAssets();

        var guids = AssetDatabase.FindAssets(FbxName + " t:Model");
        if (guids.Length == 0) { Debug.LogWarning("FBX '" + FbxName + "' not found. Materials were created in " + MatFolder + " but not remapped."); return; }
        var fbxPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;
        foreach (var kv in made)
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_" + kv.Key), kv.Value);
        importer.SaveAndReimport();
        Debug.Log("Stage building materials: created " + made.Count + " HDRP/Lit materials and remapped them on " + fbxPath);
    }

    static void ConfigureTextures()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            var file = Path.GetFileNameWithoutExtension(path);
            bool changed = false;
            if (file.EndsWith("_Normal"))
            {
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
            }
            else if (file.EndsWith("_Mask"))
            {
                if (ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
                if (ti.alphaIsTransparency) { ti.alphaIsTransparency = false; changed = true; }
            }
            if (changed) ti.SaveAndReimport();
        }
    }

    static Texture2D Tex(string name, string kind)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexFolder + "/T_" + name + "_" + kind + ".png");
    }

    static Material Make(Def d, Shader lit)
    {
        var path = MatFolder + "/M_" + d.name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = lit;
        mat.SetColor("_BaseColor", d.tex ? Color.white : d.color);
        mat.SetFloat("_Metallic", d.metallic);
        mat.SetFloat("_Smoothness", d.smooth);
        if (d.tex)
        {
            mat.SetTexture("_BaseColorMap", Tex(d.name, "BaseColor"));
            var n = Tex(d.name, "Normal");
            if (n != null) { mat.SetTexture("_NormalMap", n); mat.SetFloat("_NormalScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
            var m = Tex(d.name, "Mask");
            if (m != null)
            {
                mat.SetTexture("_MaskMap", m); mat.EnableKeyword("_MASKMAP");
                mat.SetFloat("_MetallicRemapMin", 0f); mat.SetFloat("_MetallicRemapMax", 1f);
                mat.SetFloat("_SmoothnessRemapMin", 0f); mat.SetFloat("_SmoothnessRemapMax", 1f);
                mat.SetFloat("_AORemapMin", 0f); mat.SetFloat("_AORemapMax", 1f);
            }
        }
        if (d.em)
        {
            var e = Tex(d.name, "Emission");
            if (e != null)
            {
                mat.SetTexture("_EmissiveColorMap", e);
                mat.SetFloat("_UseEmissiveIntensity", 1f);
                mat.SetFloat("_EmissiveIntensityUnit", 0f);          // nits
                mat.SetFloat("_EmissiveIntensity", d.emission);
                mat.SetColor("_EmissiveColorLDR", Color.white);
                mat.SetColor("_EmissiveColor", Color.white * d.emission);
                mat.EnableKeyword("_EMISSIVE_COLOR_MAP");
            }
        }
        Validate(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material MakeStage(StageDef d, Shader lit)
    {
        var path = MatFolder + "/M_" + d.name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = lit;
        Texture2D t = d.tex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(StageTexFolder + "/" + d.tex) : null;
        if (d.tex != null && t == null) Debug.LogWarning("Stage texture not found: " + StageTexFolder + "/" + d.tex);
        mat.SetColor("_BaseColor", t != null ? Color.white : d.color);
        if (t != null) mat.SetTexture("_BaseColorMap", t);
        mat.SetFloat("_Metallic", d.metallic);
        mat.SetFloat("_Smoothness", d.smooth);
        if (d.emissionNits > 0f)
        {
            mat.SetFloat("_UseEmissiveIntensity", 1f);
            mat.SetFloat("_EmissiveIntensityUnit", 0f);
            mat.SetFloat("_EmissiveIntensity", d.emissionNits);
            mat.SetColor("_EmissiveColorLDR", d.emissive);
            mat.SetColor("_EmissiveColor", d.emissive * d.emissionNits);
        }
        Validate(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Lets HDRP recompute keywords / pass states (done through reflection so this file compiles without an HDRP assembly reference).
    static void Validate(Material m)
    {
        var t = System.Type.GetType("UnityEditor.Rendering.HighDefinition.HDMaterial, Unity.RenderPipelines.HighDefinition.Editor");
        if (t == null) return;
        var mi = t.GetMethod("ValidateMaterial", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Material) }, null);
        if (mi != null) mi.Invoke(null, new object[] { m });
    }

    static void EnsureFolder(string folder)
    {
        var parts = folder.Split('/');
        var cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
