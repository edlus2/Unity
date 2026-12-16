using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Troca a cor de facção da base Bunker_Base3 em tempo de execução.
///
/// O modelo tem dois materiais:
///   Bunker_Hull   -> casco com as cores fixas (textura original: cinzas, pretos, metais)
///   Bunker_Accent -> todas as partes que eram vermelhas (painéis de energia, aberturas, faixas)
///
/// Este componente altera o Bunker_Accent para a cor escolhida e, opcionalmente,
/// também recolore os detalhes vermelhos pintados na textura do casco, para que
/// a base fique 100% na cor do jogador.
///
/// Como usar:
///   1. Adicione este componente no GameObject raiz da base.
///   2. No Play, chame SetFactionColor(Color) ou SetPreset(...).
///   3. Ex.:  baseDoJogador.SetFactionColor(new Color(0.12f, 0.55f, 1f));
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bunker Base 3/Faction Color Changer")]
public class FactionColorChanger : MonoBehaviour
{
    public enum FactionPreset { Inimigo, Jogador, Neutro, Aliado, Personalizada }

    public static readonly Color ColorInimigo = new Color(0.88f, 0.16f, 0.11f, 1f);
    public static readonly Color ColorJogador = new Color(0.12f, 0.55f, 1.00f, 1f);
    public static readonly Color ColorNeutro = new Color(0.91f, 0.70f, 0.23f, 1f);
    public static readonly Color ColorAliado = new Color(0.20f, 0.85f, 0.55f, 1f);

    [Header("Cor de facção")]
    [Tooltip("Preset rápido aplicado ao iniciar. Use Personalizada para a cor escolhida pelo jogador.")]
    public FactionPreset preset = FactionPreset.Inimigo;

    [Tooltip("Cor usada quando o preset é Personalizada (ou definida pelo jogador em tempo de execução).")]
    public Color factionColor = new Color(0.88f, 0.16f, 0.11f, 1f);

    [Header("Nomes dos materiais")]
    public string hullMaterialName = "Bunker_Hull";
    public string accentMaterialName = "Bunker_Accent";

    [Header("Ajustes visuais")]
    [Range(0f, 4f)]
    [Tooltip("Intensidade do brilho dos painéis de energia (0 = sem brilho).")]
    public float accentEmission = 1.2f;

    [Tooltip("Também recolore as faixas vermelhas pintadas na textura do casco. Desligue para manter o vermelho original do casco.")]
    public bool recolorHullRedPixels = true;

    [Range(0f, 0.2f)]
    [Tooltip("Faixa de matiz considerada 'vermelho' na textura do casco.")]
    public float redHueWidth = 0.075f;

    [Range(0f, 1f)]
    [Tooltip("Saturação mínima para um pixel ser considerado vermelho.")]
    public float redSaturationMin = 0.16f;

    // ---------------------------------------------------------------- internos

    private readonly List<Material> hullMaterials = new List<Material>();
    private readonly List<Material> accentMaterials = new List<Material>();
    private Texture2D hullBaseTexture;
    private Color[] hullOriginalPixels;
    private Color[] hullWorkingPixels;
    private Texture2D hullRecoloredTexture;
    private Color lastRecolorColor = Color.clear;
    private bool cached;

    private void Awake()
    {
        ApplyPreset();
    }

    // ------------------------------------------------------------- API pública

    /// <summary>Aplica um preset de facção.</summary>
    public void SetPreset(FactionPreset newPreset)
    {
        preset = newPreset;
        ApplyPreset();
    }

    /// <summary>Aplica o preset atual (usado no Awake e ao trocar o preset no Inspector).</summary>
    public void ApplyPreset()
    {
        if (preset == FactionPreset.Personalizada) return;

        switch (preset)
        {
            case FactionPreset.Inimigo: factionColor = ColorInimigo; break;
            case FactionPreset.Jogador: factionColor = ColorJogador; break;
            case FactionPreset.Neutro: factionColor = ColorNeutro; break;
            case FactionPreset.Aliado: factionColor = ColorAliado; break;
        }
        ApplyColor();
    }

    /// <summary>
    /// Define a cor de facção escolhida (pelo jogador, por exemplo) e aplica na base.
    /// Custa cerca de 1 s na primeira aplicação de uma cor nova (recolore a textura do casco);
    /// chame ao confirmar a escolha, não a cada frame de um slider.
    /// </summary>
    public void SetFactionColor(Color newColor)
    {
        factionColor = newColor;
        preset = FactionPreset.Personalizada;
        ApplyColor();
    }

    /// <summary>Lê a cor de facção atual.</summary>
    public Color GetFactionColor() => factionColor;

    /// <summary>Reaplica a cor atual (útil depois de trocar materiais em runtime).</summary>
    public void Refresh()
    {
        cached = false;
        hullMaterials.Clear();
        accentMaterials.Clear();
        ApplyColor();
    }

    // ---------------------------------------------------------------- interno

    private void Cache()
    {
        if (cached) return;
        cached = true;

        var renderers = GetComponentsInChildren<Renderer>(true);
        var seen = new HashSet<Material>();

        foreach (var r in renderers)
        {
            // .materials cria instâncias, assim não alteramos o asset compartilhado
            foreach (var m in (Application.isPlaying ? r.materials : r.sharedMaterials))
            {
                if (m == null || !seen.Add(m)) continue;

                if (!string.IsNullOrEmpty(accentMaterialName) && m.name.StartsWith(accentMaterialName))
                    accentMaterials.Add(m);
                else if (!string.IsNullOrEmpty(hullMaterialName) && m.name.StartsWith(hullMaterialName))
                    hullMaterials.Add(m);
            }
        }

        if (accentMaterials.Count == 0 && hullMaterials.Count == 0)
            Debug.LogWarning("[FactionColorChanger] Nenhum material Bunker_Hull / Bunker_Accent encontrado. " +
                             "Confira se o modelo importado está como filho deste GameObject.", this);

        // textura do casco (para recolher os detalhes vermelhos pintados)
        foreach (var m in hullMaterials)
        {
            var t = GetMainTexture(m);
            if (t is Texture2D tex)
            {
                hullBaseTexture = tex;
                break;
            }
        }
    }

    private void ApplyColor()
    {
        Cache();

        // 1) painéis de energia / partes de facção: cor chapada + emissão
        foreach (var m in accentMaterials)
        {
            SetColorOnMaterial(m, factionColor);

            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", factionColor * accentEmission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }

        // 2) casco: opcionalmente troca o vermelho pintado na textura
        if (recolorHullRedPixels)
            RecolorHull(factionColor);
    }

    private void RecolorHull(Color target)
    {
        if (hullBaseTexture == null)
        {
            Debug.LogWarning("[FactionColorChanger] Textura do casco não encontrada ou não é Texture2D; " +
                             "a troca de cor ficará só nos painéis de energia.", this);
            return;
        }

        if (!hullBaseTexture.isReadable)
        {
            Debug.LogWarning("[FactionColorChanger] Marque 'Read/Write Enabled' na textura " +
                             hullBaseTexture.name + " para recolher também as faixas do casco.", this);
            return;
        }

        if (lastRecolorColor == target && hullRecoloredTexture != null)
            return;

        if (hullOriginalPixels == null)
            hullOriginalPixels = hullBaseTexture.GetPixels();

        if (hullWorkingPixels == null || hullWorkingPixels.Length != hullOriginalPixels.Length)
            hullWorkingPixels = new Color[hullOriginalPixels.Length];

        Color.RGBToHSV(target, out float targetHue, out float targetSat, out _);

        var pixels = hullWorkingPixels;
        System.Array.Copy(hullOriginalPixels, pixels, hullOriginalPixels.Length);
        for (int i = 0; i < pixels.Length; i++)
        {
            Color.RGBToHSV(pixels[i], out float h, out float s, out float v);

            bool isRed = (h < redHueWidth || h > 1f - redHueWidth) && s > redSaturationMin && v > 0.10f;
            if (!isRed) continue;

            float newSat = Mathf.Max(targetSat, Mathf.Min(1f, s * 0.95f));
            pixels[i] = Color.HSVToRGB(targetHue, newSat, v);
        }

        if (hullRecoloredTexture == null ||
            hullRecoloredTexture.width != hullBaseTexture.width ||
            hullRecoloredTexture.height != hullBaseTexture.height)
        {
            hullRecoloredTexture = new Texture2D(hullBaseTexture.width, hullBaseTexture.height,
                                                 TextureFormat.RGBA32, false);
            hullRecoloredTexture.name = hullBaseTexture.name + "_Faction";
        }

        hullRecoloredTexture.SetPixels(pixels);
        hullRecoloredTexture.Apply(false, false);

        foreach (var m in hullMaterials)
            SetMainTexture(m, hullRecoloredTexture);

        lastRecolorColor = target;
    }

    private static Texture GetMainTexture(Material m)
    {
        if (m.HasProperty("_BaseMap")) return m.GetTexture("_BaseMap");
        if (m.HasProperty("_MainTex")) return m.GetTexture("_MainTex");
        return null;
    }

    private static void SetMainTexture(Material m, Texture t)
    {
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
    }

    private static void SetColorOnMaterial(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying) return;
        ApplyPreset();
    }
#endif
}
