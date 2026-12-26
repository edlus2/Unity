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
// qualidade gráfica: Baixa = pós-processamento desligado na câmera
// (renderPostProcessing false, bloom e cor inativos — custo zero no
// Xbox); Média = bloom leve + cor; Alta = bloom um pouco mais
// presente + cor. Trocar para Média/Alta religa tudo. "Reduzir
// clarões" amortece o bloom pela metade.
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
    private static Tonemapping tom;
    private static Vignette vinheta;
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
            // Baixa: cor inativa (o pós inteiro está desligado na
            // câmera); Média/Alta religam com os valores de sempre.
            cor.active = OpcoesOrbit.qualidadeGrafica > 0;
            cor.saturation.value = 18f;
            cor.contrast.value = 12f;
            cor.postExposure.value = 0.10f;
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
        bloom.threshold.value = 0.92f;   // só brilho forte floresce
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.35f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.55f;

        cor = perfil.Add<ColorAdjustments>(true);
        cor.saturation.overrideState = true;
        cor.contrast.overrideState = true;
        cor.postExposure.overrideState = true;

        // Acabamento nivel referencia (26/12): ACES da o
        // contraste filmico das fotos de referencia sem
        // estourar o ceu/agua; vinheta leve fecha as bordas
        // e concentra o olho no campo. Media/Alta apenas
        // (Baixa segue sem pos, custo zero no Xbox) -- o
        // liga/desliga e o renderPostProcessing da camera.
        tom = perfil.Add<Tonemapping>(true);
        tom.mode.overrideState = true;
        tom.mode.value = TonemappingMode.ACES;
        vinheta = perfil.Add<Vignette>(true);
        vinheta.intensity.overrideState = true;
        vinheta.intensity.value = 0.18f;
        vinheta.smoothness.overrideState = true;
        vinheta.smoothness.value = 0.55f;
    }

    private static void GarantirCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        cameraConfigurada = cam;

        // Baixa desliga o pós na câmera (sem passe de pós, custo
        // zero); Média/Alta religam. Sem o atalho de "mesma câmera",
        // senão trocar a qualidade nas Opções não religaria nada.
        // Aplicar() só chega aqui quando a assinatura muda, então
        // não há custo por quadro.
        UniversalAdditionalCameraData dados =
            cam.GetUniversalAdditionalCameraData();
        if (dados != null)
            dados.renderPostProcessing =
                OpcoesOrbit.qualidadeGrafica > 0;
    }
}
