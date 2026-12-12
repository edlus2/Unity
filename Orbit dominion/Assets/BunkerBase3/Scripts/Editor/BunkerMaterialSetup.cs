#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cria os materiais Bunker_Hull / Bunker_Accent já com todas as texturas configuradas
/// e atribui no modelo selecionado.
///
/// Passo a passo:
///   1. Arraste Models/Bunker_Base3.fbx para a cena.
///   2. Selecione o objeto da base na Hierarchy.
///   3. Menu: Tools > Bunker Base 3 > Criar e atribuir materiais.
/// </summary>
public static class BunkerMaterialSetup
{
    private const string DefaultMaterialFolder = "Assets/BunkerBase3/Materials";

    [MenuItem("Tools/Bunker Base 3/Criar e atribuir materiais (modelo selecionado)", false, 1)]
    public static void SetupMaterials()
    {
        var root = Selection.activeGameObject;
        if (root == null || root.GetComponentInChildren<Renderer>(true) == null)
        {
            EditorUtility.DisplayDialog("Bunker Base 3",
                "Selecione na Hierarchy o objeto do modelo (o FBX arrastado para a cena).", "OK");
            return;
        }

        var baseColorTex = FindTexture("Bunker_Hull_BaseColor");
        var normalTex = FindTexture("Bunker_Hull_Normal");
        var metallicTex = FindTexture("Bunker_Hull_MetallicSmoothness");
        var occlusionTex = FindTexture("Bunker_Hull_Occlusion");

        if (baseColorTex == null)
        {
            EditorUtility.DisplayDialog("Bunker Base 3",
                "Não encontrei Bunker_Hull_BaseColor.png no projeto.\n" +
                "Copie a pasta Assets/BunkerBase3 inteira para dentro de Assets do seu projeto.", "OK");
            return;
        }

        ConfigureTexture(baseColorTex, TextureImporterType.Default, true);
        if (normalTex != null) ConfigureTexture(normalTex, TextureImporterType.NormalMap, false);
        if (metallicTex != null) ConfigureTexture(metallicTex, TextureImporterType.Default, false);
        if (occlusionTex != null) ConfigureTexture(occlusionTex, TextureImporterType.Default, false);

        EnsureFolder(DefaultMaterialFolder);

        bool urp = GraphicsSettings.currentRenderPipeline != null;
        Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Bunker Base 3", "Shader Lit/Standard não encontrado.", "OK");
            return;
        }

        // ---------------------------------------------------------------- casco
        var hull = new Material(shader) { name = "Bunker_Hull" };
        SetTexture(hull, "_BaseMap", baseColorTex);
        SetTexture(hull, "_MainTex", baseColorTex);
        SetTexture(hull, "_BumpMap", normalTex);
        SetTexture(hull, "_MetallicGlossMap", metallicTex);
        SetTexture(hull, "_OcclusionMap", occlusionTex);

        if (normalTex != null) hull.EnableKeyword("_NORMALMAP");
        if (metallicTex != null)
        {
            hull.EnableKeyword("_METALLICGLOSSMAP");
            hull.SetFloat("_Metallic", 1f);
        }
        if (occlusionTex != null) hull.EnableKeyword("_OCCLUSIONMAP");
        hull.SetFloat("_OcclusionStrength", 1f);

        // ---------------------------------------------------- partes de facção
        var accent = new Material(shader) { name = "Bunker_Accent" };
        Color red = FactionColorChanger.ColorInimigo;
        SetColor(accent, "_BaseColor", red);
        SetColor(accent, "_Color", red);
        accent.SetFloat("_Metallic", 0.25f);
        accent.SetFloat("_Smoothness", 0.65f);
        accent.SetFloat("_Glossiness", 0.65f);
        SetColor(accent, "_EmissionColor", red * 1.2f);
        accent.EnableKeyword("_EMISSION");
        accent.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        var hullAsset = SaveMaterial(hull, DefaultMaterialFolder + "/Bunker_Hull.mat");
        var accentAsset = SaveMaterial(accent, DefaultMaterialFolder + "/Bunker_Accent.mat");

        // ----------------------------------------------- atribui nos renderers
        var map = new Dictionary<string, Material>
        {
            { "Bunker_Hull", hullAsset },
            { "Bunker_Accent", accentAsset }
        };

        int assigned = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                foreach (var kv in map)
                {
                    if (mats[i].name.StartsWith(kv.Key))
                    {
                        mats[i] = kv.Value;
                        assigned++;
                        break;
                    }
                }
            }
            r.sharedMaterials = mats;
        }

        EditorUtility.SetDirty(root);
        AssetDatabase.SaveAssets();

        if (root.GetComponent<FactionColorChanger>() == null)
            root.AddComponent<FactionColorChanger>();

        Debug.Log($"[Bunker Base 3] Materiais criados em {DefaultMaterialFolder} e atribuídos ({assigned} slots). " +
                  "FactionColorChanger adicionado ao objeto.");
        EditorUtility.DisplayDialog("Bunker Base 3",
            $"Pronto!\n\nMateriais em {DefaultMaterialFolder}\n{assigned} slot(s) atualizados.\n\n" +
            "Dica: arraste o objeto para a Project para salvar como Prefab.", "OK");
    }

    // --------------------------------------------------------------- helpers

    private static Texture2D FindTexture(string nameWithoutExtension)
    {
        var guids = AssetDatabase.FindAssets(nameWithoutExtension + " t:Texture2D");
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(path) == nameWithoutExtension)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return null;
    }

    private static void ConfigureTexture(Texture2D tex, TextureImporterType type, bool sRGB)
    {
        var path = AssetDatabase.GetAssetPath(tex);
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;

        bool dirty = false;
        if (ti.textureType != type) { ti.textureType = type; dirty = true; }
        if (ti.sRGBTexture != sRGB) { ti.sRGBTexture = sRGB; dirty = true; }
        if (type == TextureImporterType.Default && !ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
        if (dirty) ti.SaveAndReimport();
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        var leaf = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static Material SaveMaterial(Material mat, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.shader = mat.shader;
            existing.CopyPropertiesFromMaterial(mat);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mat);
            return existing;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void SetTexture(Material m, string prop, Texture t)
    {
        if (t != null && m.HasProperty(prop)) m.SetTexture(prop, t);
    }

    private static void SetColor(Material m, string prop, Color c)
    {
        if (m.HasProperty(prop)) m.SetColor(prop, c);
    }
}
#endif
