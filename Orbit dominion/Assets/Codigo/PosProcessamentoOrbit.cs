using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ============================================================================
// PosProcessamentoOrbit — bloom leve + color grading por código (URP).
//
// Um Volume global criado em tempo de execução (nenhum asset novo no
// projeto): bloom discreto só nos brilhos fortes (motores, cristais,
// explosões) e saturação/contraste levemente acima do neutro, para o
// mapa ganhar o acabamento sci-fi dos menus. Respeita a opção de
// qualidade gráfica: Baixa = sem bloom (custo zero no Xbox) e cor
// quase neutra; Média = bloom leve; Alta = bloom um pouco mais
// presente. "Reduzir clarões" amortece o bloom pela metade.
//
// APIs atuais do URP 17 / Unity 6 (Volume/VolumeProfile/Bloom/
// ColorAdjustments e GetUniversalAdditionalCameraData). Nada obsoleto.
// A interface IMGUI é desenhada depois do pós-processamento, então
// menus/HUD não são afetados — só o mundo 3D.
// ============================================================================
public static class PosProcessamentoOrbit
{
    private static GameObject objetoVolume;
    private static Bloom bloom;
    private static ColorAdjustments cor;
    private static Camera cameraConfigurada;
    private static int assinaturaAplicada = int.MinValue;

    // Chamado a cada quadro pelo HUD e ao salvar opções. Com a
    // assinatura em cache, quadro normal não faz nada: antes era
    // Camera.main (busca por tag) + escrita nos parâmetros do
    // Volume a cada quadro, sem nada ter mudado.
    public static void Aplicar()
    {
        OpcoesOrbit.GarantirCarregado();
        int assinatura = OpcoesOrbit.qualidadeGrafica * 2 +
            (OpcoesOrbit.reduzirClaroes ? 1 : 0);
        if (assinatura == assinaturaAplicada &&
            objetoVolume != null && cameraConfigurada != null)
            return;
        assinaturaAplicada = assinatura;
        GarantirVolume();
        GarantirCamera();

        if (bloom != null)
        {
            float intensidade = 0f;
            if (OpcoesOrbit.qualidadeGrafica == 1) intensidade = 0.35f;
            else if (OpcoesOrbit.qualidadeGrafica >= 2) intensidade = 0.55f;
            if (OpcoesOrbit.reduzirClaroes) intensidade *= 0.5f;
            bloom.active = intensidade > 0.01f;
            bloom.intensity.value = intensidade;
        }

        if (cor != null)
        {
            bool baixa = OpcoesOrbit.qualidadeGrafica <= 0;
            cor.saturation.value = baixa ? 4f : 10f;
            cor.contrast.value = baixa ? 3f : 7f;
            cor.postExposure.value = 0.05f;
        }
    }

    private static void GarantirVolume()
    {
        if (objetoVolume != null) return;

        objetoVolume = new GameObject("PosProcessamento_Orbit");
        Object.DontDestroyOnLoad(objetoVolume);

        Volume volume = objetoVolume.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.weight = 1f;

        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        perfil.name = "PerfilPosProcessamentoOrbit";
        volume.profile = perfil;

        bloom = perfil.Add<Bloom>(true);
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 1.05f;   // só brilho forte floresce
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.35f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.55f;

        cor = perfil.Add<ColorAdjustments>(true);
        cor.saturation.overrideState = true;
        cor.contrast.overrideState = true;
        cor.postExposure.overrideState = true;
    }

    private static void GarantirCamera()
    {
        Camera cam = Camera.main;
        if (cam == null || cam == cameraConfigurada) return;
        cameraConfigurada = cam;

        UniversalAdditionalCameraData dados =
            cam.GetUniversalAdditionalCameraData();
        if (dados != null)
            dados.renderPostProcessing = true;
    }
}
