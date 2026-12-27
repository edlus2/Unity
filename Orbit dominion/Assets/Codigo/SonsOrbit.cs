using System.Collections.Generic;
using UnityEngine;

// Opções do jogador (persistidas em PlayerPrefs, chaves novas "Orbit_Opcao_*").
// Não mexe em nenhuma chave antiga do PerfilManager: o progresso continua intacto.
public static class OpcoesOrbit
{
    public static float volumeMusica = 0.55f;   // 0..1
    public static float volumeEfeitos = 0.85f;  // 0..1
    public static int qualidadeGrafica = 1;      // 0 = Baixa, 1 = Média, 2 = Alta
    public static bool reduzirTremida = false;
    public static bool reduzirClaroes = false;
    public static bool textoMaior = false;
    public static bool altoContraste = false;

    private static bool carregado = false;

    public static void GarantirCarregado()
    {
        if (carregado) return;
        carregado = true;
        volumeMusica = VolumeSaneado(
            PlayerPrefs.GetFloat("Orbit_Opcao_VolMusica", 0.55f), 0.55f);
        volumeEfeitos = VolumeSaneado(
            PlayerPrefs.GetFloat("Orbit_Opcao_VolEfeitos", 0.85f), 0.85f);
        // Padrão de qualidade: Média no PC; no console (Xbox/UWP) nasce
        // na Baixa, que é bem mais leve para o Xbox One (textura do chão
        // menor, sem nuvens, menos partículas, sombra menor). Só vale
        // enquanto o jogador nunca mexeu na opção — se ele escolher
        // Média/Alta nas Opções, a escolha fica salva e manda. Nenhuma
        // opção nova de menu: é a mesma Qualidade gráfica de sempre.
        int qualidadePadrao = EhConsole() ? 0 : 1;
        qualidadeGrafica = Mathf.Clamp(
            PlayerPrefs.GetInt("Orbit_Opcao_Qualidade", qualidadePadrao), 0, 2);
        reduzirTremida = PlayerPrefs.GetInt("Orbit_Opcao_ReduzirTremida", 0) == 1;
        reduzirClaroes = PlayerPrefs.GetInt("Orbit_Opcao_ReduzirClaroes", 0) == 1;
        textoMaior = PlayerPrefs.GetInt("Orbit_Opcao_TextoMaior", 0) == 1;
        altoContraste = PlayerPrefs.GetInt("Orbit_Opcao_AltoContraste", 0) == 1;
        AplicarQualidade();
    }

    // Volume NaN/Infinito de save corrompido: Clamp01 não segura
    // NaN e ele voltava ao disco a cada Salvar. Fora do finito,
    // vale o padrão; finito é só limitado a 0..1.
    private static float VolumeSaneado(float valor, float padrao)
    {
        if (float.IsNaN(valor) || float.IsInfinity(valor))
            return padrao;
        return Mathf.Clamp01(valor);
    }

    public static void Salvar()
    {
        // Nunca gravar por cima das preferências salvas com os
        // valores padrão de nascimento: se Salvar() for chamado
        // antes de qualquer leitura, carrega primeiro (quem já
        // carregou e mexeu nos campos não é afetado, a leitura
        // só acontece uma vez).
        GarantirCarregado();
        // Grava só valor saneado, mesmo se o campo público foi
        // mexido por fora da tela de Opções.
        volumeMusica = VolumeSaneado(volumeMusica, 0.55f);
        volumeEfeitos = VolumeSaneado(volumeEfeitos, 0.85f);
        qualidadeGrafica = Mathf.Clamp(qualidadeGrafica, 0, 2);
        PlayerPrefs.SetFloat("Orbit_Opcao_VolMusica", volumeMusica);
        PlayerPrefs.SetFloat("Orbit_Opcao_VolEfeitos", volumeEfeitos);
        PlayerPrefs.SetInt("Orbit_Opcao_Qualidade", qualidadeGrafica);
        PlayerPrefs.SetInt("Orbit_Opcao_ReduzirTremida", reduzirTremida ? 1 : 0);
        PlayerPrefs.SetInt("Orbit_Opcao_ReduzirClaroes", reduzirClaroes ? 1 : 0);
        PlayerPrefs.SetInt("Orbit_Opcao_TextoMaior", textoMaior ? 1 : 0);
        PlayerPrefs.SetInt("Orbit_Opcao_AltoContraste", altoContraste ? 1 : 0);
        PlayerPrefs.Save();
        AplicarQualidade();
        PosProcessamentoOrbit.Aplicar();
        SonsOrbit.AtualizarVolumes();
    }

    // Console de verdade (Xbox One/Series via UWP ou GameCore, PS,
    // Switch): nesses aparelhos o padrão nasce mais leve (ver acima).
    private static bool EhConsole()
    {
        switch (Application.platform)
        {
            case RuntimePlatform.WSAPlayerX86:
            case RuntimePlatform.WSAPlayerX64:
            case RuntimePlatform.WSAPlayerARM:
            case RuntimePlatform.XboxOne:
            case RuntimePlatform.GameCoreXboxOne:
            case RuntimePlatform.GameCoreXboxSeries:
            case RuntimePlatform.PS4:
            case RuntimePlatform.PS5:
            case RuntimePlatform.Switch:
                return true;
            default:
                return false;
        }
    }

    // Nível do QualitySettings já aplicado nesta sessão (-1 =
    // nenhum). Salvar() chama AplicarQualidade() a cada ajuste de
    // volume/toggle; sem este cache, cada passo de volume pagava
    // SetQualityLevel com applyExpensiveChanges (recarrega textura
    // e trava um instante) mesmo sem a qualidade ter mudado.
    private static int nivelQualidadeAplicado = -1;

    private static void AplicarQualidade()
    {
        // Mapeia Baixa/Média/Alta para os níveis que existirem no projeto, sem estourar.
        int totalNiveis = QualitySettings.names != null ? QualitySettings.names.Length : 1;
        if (totalNiveis > 0)
        {
            int nivel = Mathf.Clamp(
                Mathf.RoundToInt(qualidadeGrafica / 2f * (totalNiveis - 1)),
                0, totalNiveis - 1);
            if (nivel != nivelQualidadeAplicado)
            {
                nivelQualidadeAplicado = nivel;
                QualitySettings.SetQualityLevel(nivel, true);
            }
        }
        // Qualidade por codigo (sem opcao nova): anisotropica forcada
        // e LOD mais longe em Media/Alta; Baixa fica como estava
        // (Xbox nasce Baixa, sem custo novo). Escala de render no URP:
        // Baixa 0.8 no console / 1 no PC, Media 1.1, Alta 1.25;
        // sombras suaves em Media/Alta.
        switch (Mathf.Clamp(qualidadeGrafica, 0, 2))
        {
            case 0:
                QualitySettings.anisotropicFiltering =
                    AnisotropicFiltering.ForceEnable;
                QualitySettings.lodBias = 1.15f;
                break;
            case 2:
                QualitySettings.anisotropicFiltering =
                    AnisotropicFiltering.ForceEnable;
                QualitySettings.lodBias = 3.0f;
                QualitySettings.globalTextureMipmapLimit = 0;
                break;
            default:
                QualitySettings.anisotropicFiltering =
                    AnisotropicFiltering.ForceEnable;
                QualitySettings.lodBias = 2.2f;
                QualitySettings.globalTextureMipmapLimit = 0;
                break;
        }
        AplicarQualidadeUrp();
    }

    // No URP quem manda na sombra/MSAA/escala de render é o asset do
    // pipeline, não o QualitySettings (os ajustes de sombra do
    // MapaTerrenoOrbit são só um pedido que o URP pode ignorar). Sem
    // isto, trocar Baixa/Média/Alta nas Opções quase não mudava o custo
    // de sombra no Xbox. Aqui a mesma opção passa a valer de verdade:
    // Baixa = sombra 1024 até 70 m, 1 cascata, sem MSAA; Média = 2048
    // até 145 m, MSAA 2x; Alta = 4096 até 195 m, MSAA 4x (os mesmos
    // números que o ConfigurarSombras já pedia). Na Baixa do console a
    // escala de render cai para 0.8 (o maior ganho de FPS no Xbox One,
    // com leve perda de nitidez); no PC a Baixa segue em 1. O HDR não
    // é mexido.
    // Só ajusta o asset em memória nesta sessão; nada é gravado no
    // projeto. Se um dia o pipeline deixar de ser URP, não faz nada.
    private static void AplicarQualidadeUrp()
    {
        var pipeline = UnityEngine.Rendering.GraphicsSettings
            .currentRenderPipeline
            as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (pipeline == null) return;

        switch (Mathf.Clamp(qualidadeGrafica, 0, 2))
        {
            case 0: // Baixa
                pipeline.mainLightShadowmapResolution = 1024;
                pipeline.shadowDistance = 70f;
                pipeline.shadowCascadeCount = 1;
                pipeline.msaaSampleCount = 1;
                pipeline.renderScale = EhConsole() ? 0.8f : 1f;
                // Sem isto, voltar de Alta/Média para Baixa mantinha
                // o mapa de sombra das luzes extras em 2048/1024.
                pipeline.additionalLightsShadowmapResolution = 512;
                break;
            case 2: // Alta
                pipeline.mainLightShadowmapResolution = 4096;
                pipeline.shadowDistance = 230f;
                pipeline.shadowCascadeCount = 4;
                pipeline.msaaSampleCount = 8;
                pipeline.renderScale = 1.5f;
                // Profundidade/cor opaca desligadas e bias
                // de sombra no padrao (ver abaixo).
                pipeline.supportsCameraDepthTexture = false; // sem shader de agua por profundidade (vazou p/ o mapa todo, 26/12)
                pipeline.supportsCameraOpaqueTexture = false;
                pipeline.shadowDepthBias = 1f; // padrao URP: bias baixo = acne em faixas no campo (26/12 19:11)
                pipeline.shadowNormalBias = 1f;
                pipeline.additionalLightsShadowmapResolution = 2048;
                break;
            default: // Média
                pipeline.mainLightShadowmapResolution = 2048;
                pipeline.shadowDistance = 175f;
                pipeline.shadowCascadeCount = 3;
                pipeline.msaaSampleCount = 4;
                pipeline.renderScale = 1.2f;
                pipeline.supportsCameraDepthTexture = false; // sem shader de agua por profundidade (vazou p/ o mapa todo, 26/12)
                pipeline.supportsCameraOpaqueTexture = false;
                pipeline.shadowDepthBias = 1f; // padrao URP: bias baixo = acne em faixas no campo (26/12 19:11)
                pipeline.shadowNormalBias = 1f;
                pipeline.additionalLightsShadowmapResolution = 1024;
                break;
        }
    }

    // Fator aplicado aos tamanhos de fonte do HUD quando "texto maior" está ligado.
    // Os fatores garantem o carregamento: quem lê o fator antes de
    // qualquer GarantirCarregado() explícito não recebe o padrão
    // de nascimento no lugar da preferência salva.
    public static float FatorTexto
    {
        get { GarantirCarregado(); return textoMaior ? 1.22f : 1f; }
    }

    // Fator da tremida de câmera / clarões (1 = normal).
    public static float FatorTremida
    {
        get { GarantirCarregado(); return reduzirTremida ? 0.25f : 1f; }
    }

    public static float FatorClaroes
    {
        get { GarantirCarregado(); return reduzirClaroes ? 0.30f : 1f; }
    }
}

// Sons 100% sintetizados por código (nenhum arquivo de áudio).
// Uso: SonsOrbit.Tocar(SonsOrbit.Som.Tiro); SonsOrbit.IniciarMusica();
// Tiro de tropa: SonsOrbit.TocarTiroTropa(tipoTropa, volume); (timbre por tipo)
//
// Batalha mais rica (item 3):
// - cada um dos 10 tipos de tropa tem timbre de tiro próprio (tabela abaixo);
// - explosão com camada grave (sub que desce + harmônico audível em
//   alto-falante pequeno) e estalo inicial;
// - alerta de base sob ataque vira sirene de dois tons, bem diferente das
//   melodias de captura/vitória, com trava de repetição longa (o registro
//   do ataque é chamado a cada dano recebido);
// - música ganha camada extra de tensão (baixo ostinato + bateria +
//   arpejo) enquanto a base do jogador está sob ataque, entrando e saindo
//   com fade. O estado vem de GameManager.BaseSobAtaqueAtual (público, já
//   expira sozinho e é limpo a cada partida), então nada vaza entre
//   partidas/modos e não foi preciso tocar em GameManager/HUDXbox.
// Todos os clipes são pré-gerados uma única vez (cache) em IniciarMusica:
// nenhum clipe é gerado por tiro nem no meio da batalha.
public static class SonsOrbit
{
    public enum Som
    {
        Clique, Confirmar, Voltar, Tiro, TiroPesado, Explosao, ExplosaoGrande,
        Alerta, Captura, Contagem, Renascer, Poder, Dano, Compra, Vitoria, Derrota,
        // Acrescentados no fim para não mudar o valor dos sons antigos.
        AlertaPerda, TiroTorre, TiroTorreCentral,
        // Lote sons 22/12: foco de navegação, negado, impacto, cura,
        // tropa pronta, embarque/desembarque e decolar/pousar.
        Foco, Negado, Impacto, Cura, TropaPronta,
        Embarque, Desembarque, Decolar, Pousar,
        // Reciclar unidade (24/12), no fim p/ nao mudar os antigos.
        Reciclar
    }

    private static GameObject objetoAudio;
    private static AudioSource fonteMusica;
    private static AudioSource fonteMusicaIntensa;
    private static readonly List<AudioSource> fontesEfeitos = new List<AudioSource>();
    private static readonly Dictionary<Som, AudioClip> clips = new Dictionary<Som, AudioClip>();
    private static readonly Dictionary<Som, float> ultimoToque = new Dictionary<Som, float>();
    // Um clipe por tipo do catalogo (0..14); 12 (Medico) e 14
    // (Gerador) nao atiram, mas a tabela fica completa p/ o
    // indice nunca cair no timbre de outro tipo.
    private static readonly AudioClip[] clipsTiroTropa = new AudioClip[15];
    private static readonly float[] ultimoTiroTropa =
        { -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f };
    private static AudioClip clipMusica;
    private static AudioClip clipMusicaBatalha;
    private static AudioClip clipMusicaIntensa;
    // Tema tocando agora na fonte principal: false = menu, true = batalha.
    private static bool temaBatalhaAtual = false;
    // Crossfade menu<->batalha: multiplicador 0..1 sobre o volume da
    // música; ao trocar de tema ele desce, o clip troca no silêncio e
    // ele sobe de novo (antes a troca era seca e reiniciava o loop).
    private static float multiplicadorTema = 1f;
    private static bool transicaoTemaAtiva = false;
    private static bool temaPendenteBatalha = false;
    // Ducking: explosão grande/alerta abaixam a música por um instante
    // para o efeito importante aparecer sem precisar gritar no volume.
    private static float multiplicadorDuck = 1f;
    // Prioridade/início de cada fonte de efeito (mesmo índice da lista):
    // no limite de vozes, quem sai é o som menos importante e mais
    // antigo — nunca a sirene cortada por um tiro (antes roubava
    // sempre a fonte [0], fosse ela qual fosse).
    private static readonly int[] prioridadeFonte = new int[12];
    private static readonly float[] inicioFonte = new float[12];
    private static Camera cameraPan;
    // 0 = música normal, 1 = camada de ataque totalmente dentro.
    private static float intensidadeAtaque = 0f;
    private static System.Random rng = new System.Random(12345);

    private static void GarantirObjeto()
    {
        if (objetoAudio != null) return;
        OpcoesOrbit.GarantirCarregado();
        objetoAudio = new GameObject("SonsOrbit (gerado por código)");
        Object.DontDestroyOnLoad(objetoAudio);

        fonteMusica = objetoAudio.AddComponent<AudioSource>();
        fonteMusica.loop = true;
        fonteMusica.playOnAwake = false;
        fonteMusica.pitch = 1f;
        fonteMusica.volume = OpcoesOrbit.volumeMusica * 0.5f;

        // Camada de tensão da música (base sob ataque). Toca o loop do
        // mesmo tamanho da música principal, sincronizada por amostra,
        // e só entra pelo volume (fade) — nunca troca o clip principal.
        fonteMusicaIntensa = objetoAudio.AddComponent<AudioSource>();
        fonteMusicaIntensa.loop = true;
        fonteMusicaIntensa.playOnAwake = false;
        fonteMusicaIntensa.pitch = 1f;
        fonteMusicaIntensa.volume = 0f;

        for (int i = 0; i < 12; i++)
        {
            AudioSource fonte = objetoAudio.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fontesEfeitos.Add(fonte);
        }

        // Quem observa o ataque e faz o fade da camada (ver abaixo).
        objetoAudio.AddComponent<SonsOrbitDriver>();
    }

    public static void AtualizarVolumes()
    {
        AplicarVolumesMusica();
    }

    // Volume das duas camadas sempre a partir da opção do jogador:
    // volumeMusica = 0 (mudo) cala as duas, inclusive a de ataque.
    private static void AplicarVolumesMusica()
    {
        if (fonteMusica != null)
            fonteMusica.volume = OpcoesOrbit.volumeMusica * 0.5f
                * (1f + 0.12f * intensidadeAtaque)
                * multiplicadorTema * multiplicadorDuck;
        if (fonteMusicaIntensa != null)
            fonteMusicaIntensa.volume = OpcoesOrbit.volumeMusica * 0.5f
                * 0.95f * intensidadeAtaque
                * multiplicadorTema * multiplicadorDuck;
    }

    public static void IniciarMusica()
    {
        GarantirObjeto();
        if (clipMusica == null) clipMusica = GerarMusica();
        if (clipMusicaBatalha == null) clipMusicaBatalha = GerarMusicaBatalha();
        if (clipMusicaIntensa == null) clipMusicaIntensa = GerarMusicaIntensa();
        // Pré-gera os clipes de batalha fora do combate (menu/início da
        // partida): o primeiro tiro/explosão/alerta não paga a síntese.
        PreGerarClipsBatalha();

        // Começo limpo a cada menu/partida: se uma partida terminou com a
        // base sob ataque, a camada de tensão não entra na próxima. Se o
        // ataque ainda estiver acontecendo, o driver sobe a camada de novo.
        intensidadeAtaque = 0f;
        if (fonteMusicaIntensa.isPlaying) fonteMusicaIntensa.Stop();

        // Tema conforme o momento: batalha durante a partida, menu fora
        // dela. IniciarMusica é chamada tanto no menu quanto no início da
        // partida, então ela mesma decide; o driver (abaixo) cobre as
        // trocas que não passam por aqui (voltar ao lobby, fim de partida).
        bool batalha = GameManager.Instance != null
            && GameManager.Instance.JogoEstaAtivo();
        // Sem reiniciar seco: se já há tema tocando, o driver faz o
        // crossfade; se não há, TrocarTemaMusica toca na hora.
        TrocarTemaMusica(batalha, false);
        AplicarVolumesMusica();
        if (!fonteMusica.isPlaying)
            fonteMusica.Play();
    }

    // Troca o tema da fonte principal (menu <-> batalha). Os dois loops
    // têm o mesmo tamanho (16 s), então a camada de tensão continua
    // sincronizada por amostra sobre o tema de batalha.
    private static void TrocarTemaMusica(bool batalha, bool reiniciar)
    {
        AudioClip alvo = batalha ? clipMusicaBatalha : clipMusica;
        if (alvo == null) return;
        if (!transicaoTemaAtiva && fonteMusica.clip == alvo
            && temaBatalhaAtual == batalha)
            return;
        if (reiniciar || !fonteMusica.isPlaying)
        {
            transicaoTemaAtiva = false;
            multiplicadorTema = 1f;
            temaBatalhaAtual = batalha;
            fonteMusica.clip = alvo;
            fonteMusica.Play();
            return;
        }
        // Tocando outro tema: pede a transição e o driver (quadro a
        // quadro) desce o volume, troca o clip e sobe de novo.
        temaPendenteBatalha = batalha;
        transicaoTemaAtiva = true;
    }

    // Passo do crossfade/ducking, chamado pelo driver todo quadro.
    private static void AtualizarTransicaoTema()
    {
        float dt = Time.unscaledDeltaTime;
        if (multiplicadorDuck < 1f)
            multiplicadorDuck = Mathf.MoveTowards(
                multiplicadorDuck, 1f, 0.9f * dt);
        if (!transicaoTemaAtiva)
        {
            if (multiplicadorTema < 1f)
                multiplicadorTema = Mathf.MoveTowards(
                    multiplicadorTema, 1f, 2.2f * dt);
            return;
        }
        multiplicadorTema = Mathf.MoveTowards(
            multiplicadorTema, 0f, 3.0f * dt);
        if (multiplicadorTema > 0.001f) return;
        transicaoTemaAtiva = false;
        temaBatalhaAtual = temaPendenteBatalha;
        fonteMusica.clip = temaBatalhaAtual
            ? clipMusicaBatalha : clipMusica;
        fonteMusica.Play();
        // A camada de tensão só faz sentido sobre o tema de batalha;
        // saindo dele ela para e o driver a religa sincronizada se
        // um novo ataque acontecer já no tema certo.
        if (!temaBatalhaAtual && fonteMusicaIntensa.isPlaying)
            fonteMusicaIntensa.Stop();
    }

    private static void PreGerarClipsBatalha()
    {
        for (int tipo = 0; tipo < clipsTiroTropa.Length; tipo++)
            ObterClipTiroTropa(tipo);
        ObterClip(Som.Tiro);
        ObterClip(Som.TiroPesado);
        ObterClip(Som.TiroTorre);
        ObterClip(Som.TiroTorreCentral);
        ObterClip(Som.Explosao);
        ObterClip(Som.ExplosaoGrande);
        ObterClip(Som.Alerta);
        ObterClip(Som.AlertaPerda);
        // UI e eventos novos também pré-gerados: o primeiro clique/
        // negado/embarque não paga a síntese no meio da ação.
        ObterClip(Som.Clique);
        ObterClip(Som.Foco);
        ObterClip(Som.Confirmar);
        ObterClip(Som.Voltar);
        ObterClip(Som.Negado);
        ObterClip(Som.Impacto);
        ObterClip(Som.Cura);
        ObterClip(Som.TropaPronta);
        ObterClip(Som.Embarque);
        ObterClip(Som.Desembarque);
        ObterClip(Som.Decolar);
        ObterClip(Som.Pousar);
        ObterClip(Som.Captura);
        ObterClip(Som.Compra);
        ObterClip(Som.Reciclar);
    }

    // Chamado todo quadro pelo SonsOrbitDriver (objeto DontDestroyOnLoad).
    // Lê o estado público que o HUD já usa: BaseSobAtaqueAtual expira 4 s
    // depois do último dano e é limpo no início de cada partida; somado ao
    // JogoEstaAtivo, a camada desliga sozinha no fim da partida, no menu e
    // ao trocar de modo — sem estado vazado entre partidas.
    public static void AtualizarIntensidadeMusica()
    {
        if (fonteMusica == null || fonteMusicaIntensa == null) return;

        // Tema de batalha só durante a partida; ao voltar ao lobby ou na
        // tela de fim (jogoEmAndamento desligado), volta o tema do menu.
        AtualizarTransicaoTema();
        bool emBatalha = GameManager.Instance != null
            && GameManager.Instance.JogoEstaAtivo();
        bool temaDestino = transicaoTemaAtiva
            ? temaPendenteBatalha : temaBatalhaAtual;
        if (emBatalha != temaDestino)
        {
            if (clipMusica == null) clipMusica = GerarMusica();
            if (clipMusicaBatalha == null)
                clipMusicaBatalha = GerarMusicaBatalha();
            TrocarTemaMusica(emBatalha, false);
        }

        bool sobAtaque = false;
        if (temaBatalhaAtual && !transicaoTemaAtiva
            && GameManager.Instance != null && GameManager.Instance.JogoEstaAtivo())
        {
            BaseController baseEmPerigo = GameManager.Instance.BaseSobAtaqueAtual;
            // Dono conferido aqui: se a casinha foi tomada no meio do
            // alerta, ela já não é do jogador e a tensão cai na hora.
            sobAtaque = baseEmPerigo != null
                && baseEmPerigo.dono == BaseController.Dono.Jogador
                && baseEmPerigo.vidaAtual > 0f;
        }

        // Sobe em ~1,2 s (urgência sem tranco) e desce em ~2,2 s.
        // Tempo sem escala: o fade continua mesmo com o jogo pausado
        // (Time.timeScale = 0 no fim da partida/menu).
        float alvo = sobAtaque ? 1f : 0f;
        float velocidade = sobAtaque ? 0.85f : 0.45f;
        intensidadeAtaque = Mathf.MoveTowards(intensidadeAtaque, alvo,
            velocidade * Time.unscaledDeltaTime);

        if (intensidadeAtaque > 0.001f && !fonteMusicaIntensa.isPlaying)
        {
            if (clipMusicaIntensa == null)
                clipMusicaIntensa = GerarMusicaIntensa();
            fonteMusicaIntensa.clip = clipMusicaIntensa;
            // Mesmo ponto do loop da música principal: baixo/bateria da
            // camada caem na mesma grade de acordes e batidas.
            fonteMusicaIntensa.timeSamples = fonteMusica.isPlaying
                ? fonteMusica.timeSamples : 0;
            fonteMusicaIntensa.Play();
        }

        AplicarVolumesMusica();

        if (intensidadeAtaque <= 0.001f && !sobAtaque
            && fonteMusicaIntensa.isPlaying)
            fonteMusicaIntensa.Stop();
    }

    public static void Tocar(Som som, float volume = 1f)
    {
        TocarInterno(som, volume, 0f);
    }

    // Mesmo som, com panorâmica estéreo pela posição no mundo em
    // relação à câmera (TV/caixa estéreo: explosão à esquerda soa à
    // esquerda). Sem atenuação por distância de propósito: a câmera
    // isométrica fica longe de tudo e o volume já vem calibrado por
    // quem chama. Câmera cacheada; só rebusca se ela sumir (troca de
    // cena) — nada de Find por quadro.
    public static void TocarPosicional(Som som, float volume, Vector3 posicao)
    {
        TocarInterno(som, volume * AtenuacaoDistancia(posicao),
            PanDaPosicao(posicao));
    }

    // Sons batalha v35: queda suave com a distancia da camera --
    // batalha do outro lado do mapa soa ao fundo, sem sumir.
    private static float AtenuacaoDistancia(Vector3 posicao)
    {
        if (cameraPan == null) cameraPan = Camera.main;
        if (cameraPan == null) return 1f;
        Vector3 cam = cameraPan.transform.position;
        float dx = posicao.x - cam.x;
        float dz = posicao.z - cam.z;
        float dist = Mathf.Sqrt(dx * dx + dz * dz);
        return Mathf.Clamp(1.18f - dist / 95f, 0.32f, 1f);
    }

    private static float PanDaPosicao(Vector3 posicao)
    {
        if (cameraPan == null) cameraPan = Camera.main;
        if (cameraPan == null) return 0f;
        Vector3 deslocamento = posicao - cameraPan.transform.position;
        float lateral = Vector3.Dot(deslocamento,
            cameraPan.transform.right);
        return Mathf.Clamp(lateral / 26f, -0.7f, 0.7f);
    }

    // Importância na mixagem (0 = descartável, 4 = nunca cortar).
    private static int PrioridadeDoSom(Som som)
    {
        switch (som)
        {
            case Som.Alerta:
            case Som.AlertaPerda:
            case Som.Captura:
            case Som.Vitoria:
            case Som.Derrota:
                return 4;
            case Som.ExplosaoGrande:
            case Som.Renascer:
            case Som.TropaPronta:
            case Som.Negado:
            case Som.Confirmar:
            case Som.Contagem:
                return 3;
            case Som.Explosao:
            case Som.Poder:
            case Som.Compra:
            case Som.Reciclar:
            case Som.Embarque:
            case Som.Desembarque:
            case Som.Decolar:
            case Som.Pousar:
            case Som.Voltar:
                return 2;
            case Som.Tiro:
            case Som.TiroPesado:
            case Som.TiroTorre:
            case Som.TiroTorreCentral:
            case Som.Dano:
            case Som.Cura:
                return 1;
            default: // Clique, Foco, Impacto
                return 0;
        }
    }

    private static void TocarInterno(Som som, float volume, float pan)
    {
        // Limite de repetição: tiros/explosões em massa não viram chiado.
        // O alerta tem trava longa de propósito: RegistrarBaseSobAtaque é
        // chamado a cada dano na base, e a sirene deve lembrar do ataque
        // a cada ~2,4 s, não apitar a cada projétil que acerta.
        float intervaloMinimo;
        switch (som)
        {
            case Som.Alerta: intervaloMinimo = 2.4f; break;
            case Som.AlertaPerda: intervaloMinimo = 1.0f; break;
            case Som.ExplosaoGrande: intervaloMinimo = 0.25f; break;
            case Som.Explosao: intervaloMinimo = 0.09f; break;
            case Som.Tiro:
            case Som.TiroPesado:
            case Som.TiroTorre:
            case Som.TiroTorreCentral: intervaloMinimo = 0.07f; break;
            case Som.Impacto: intervaloMinimo = 0.055f; break;
            case Som.Cura: intervaloMinimo = 0.9f; break;
            case Som.Foco: intervaloMinimo = 0.05f; break;
            default: intervaloMinimo = 0.12f; break;
        }
        float agora = Time.unscaledTime;
        if (ultimoToque.TryGetValue(som, out float anterior) && agora - anterior < intervaloMinimo)
            return;
        ultimoToque[som] = agora;

        GarantirObjeto();
        AudioClip clip = ObterClip(som);
        if (clip == null) return;

        int prioridade = PrioridadeDoSom(som);
        // Som importante pode tomar a fonte do som menos importante e
        // mais antigo; impacto/clique, nunca (só fonte livre).
        AudioSource livre = ObterFonteLivre(prioridade >= 2, prioridade);
        if (livre == null) return;
        RegistrarFonte(livre, prioridade);
        livre.panStereo = pan;
        if (som == Som.ExplosaoGrande || som == Som.Alerta
            || som == Som.Vitoria || som == Som.Derrota)
            multiplicadorDuck = Mathf.Min(multiplicadorDuck, 0.55f);

        // Variação de pitch só onde ela ajuda (tiro/explosão/dano): sirene,
        // contagem e melodias ficam sempre na mesma altura, reconhecíveis.
        switch (som)
        {
            case Som.Tiro:
            case Som.TiroPesado:
            case Som.TiroTorre:
            case Som.TiroTorreCentral:
            case Som.Dano:
            case Som.Poder:
                livre.pitch = 0.94f + (float)rng.NextDouble() * 0.12f;
                break;
            case Som.Explosao:
            case Som.ExplosaoGrande:
                livre.pitch = 0.92f + (float)rng.NextDouble() * 0.13f;
                break;
            case Som.Impacto:
                livre.pitch = 0.88f + (float)rng.NextDouble() * 0.24f;
                break;
            case Som.Clique:
            case Som.Foco:
                // Variação mínima: navegar rápido não vira o mesmo
                // "tec" robótico, mas continua reconhecível.
                livre.pitch = 0.97f + (float)rng.NextDouble() * 0.06f;
                break;
            default:
                livre.pitch = 1f;
                break;
        }
        livre.PlayOneShot(clip, Mathf.Clamp01(volume) * OpcoesOrbit.volumeEfeitos);
    }

    // Tiro com o timbre do tipo de tropa do catálogo (0..9; tipoVisual do
    // guarda neutro também entra aqui). Clipe em cache por tipo: a síntese
    // acontece uma vez (pré-gerada em IniciarMusica), nunca por tiro.
    public static void TocarTiroTropa(int tipoTropa, float volume,
        Vector3 posicao)
    {
        TocarTiroTropaInterno(tipoTropa,
            volume * AtenuacaoDistancia(posicao),
            PanDaPosicao(posicao));
    }

    public static void TocarTiroTropa(int tipoTropa, float volume = 0.34f)
    {
        TocarTiroTropaInterno(tipoTropa, volume, 0f);
    }

    private static void TocarTiroTropaInterno(int tipoTropa, float volume,
        float pan)
    {
        int tipo = Mathf.Clamp(tipoTropa < 0 ? 0 : tipoTropa, 0,
            Mathf.Min(DuracaoTiroPorTipo.Length, clipsTiroTropa.Length) - 1);

        // Trava por tipo: um esquadrão inteiro do mesmo tipo não empilha
        // o mesmo timbre até virar chiado; tipos diferentes soam juntos.
        float agora = Time.unscaledTime;
        if (agora - ultimoTiroTropa[tipo] < IntervaloTiroPorTipo[tipo])
            return;
        ultimoTiroTropa[tipo] = agora;

        GarantirObjeto();
        AudioClip clip = ObterClipTiroTropa(tipo);
        if (clip == null) return;

        // Sem fonte livre, o tiro simplesmente não soa: nunca corta uma
        // explosão ou a sirene que já estejam tocando.
        AudioSource livre = ObterFonteLivre(false, 1);
        if (livre == null) return;
        RegistrarFonte(livre, 1);
        livre.panStereo = pan;

        float variacao = VariacaoPitchPorTipo[tipo];
        livre.pitch = 1f - variacao
            + (float)rng.NextDouble() * variacao * 2f;
        float ganho = Mathf.Clamp01(volume * GanhoTiroPorTipo[tipo])
            * OpcoesOrbit.volumeEfeitos;
        livre.PlayOneShot(clip, ganho);
    }

    private static void RegistrarFonte(AudioSource fonte, int prioridade)
    {
        int indice = fontesEfeitos.IndexOf(fonte);
        if (indice < 0 || indice >= prioridadeFonte.Length) return;
        prioridadeFonte[indice] = prioridade;
        inicioFonte[indice] = Time.unscaledTime;
    }

    // Limite de vozes: 12 fontes no total. Som comum (prioridade <= 1)
    // só entra se houver fonte livre E sobrar reserva para os
    // importantes; som importante rouba a fonte menos importante e
    // mais antiga (com Stop de verdade — PlayOneShot sozinho só
    // empilharia por cima). No Xbox isso segura o chiado de batalha
    // cheia sem calar alerta/captura/vitória.
    private static AudioSource ObterFonteLivre(bool podeRoubar,
        int prioridade)
    {
        int tocando = 0;
        AudioSource primeiraLivre = null;
        for (int i = 0; i < fontesEfeitos.Count; i++)
        {
            AudioSource fonte = fontesEfeitos[i];
            if (fonte == null) continue;
            if (fonte.isPlaying) tocando++;
            else if (primeiraLivre == null) primeiraLivre = fonte;
        }
        if (primeiraLivre != null)
        {
            // Reserva: mesmo com fonte livre, tiro/impacto (prioridade
            // <= 1) não ocupam as últimas vozes dos sons importantes.
            if (prioridade > 1 || tocando < 9) return primeiraLivre;
            return null;
        }
        if (!podeRoubar) return null;
        int melhor = -1;
        for (int i = 0; i < fontesEfeitos.Count; i++)
        {
            if (fontesEfeitos[i] == null) continue;
            if (prioridadeFonte[i] >= prioridade) continue;
            if (melhor < 0
                || prioridadeFonte[i] < prioridadeFonte[melhor]
                || (prioridadeFonte[i] == prioridadeFonte[melhor]
                    && inicioFonte[i] < inicioFonte[melhor]))
                melhor = i;
        }
        if (melhor < 0) return null;
        fontesEfeitos[melhor].Stop();
        return fontesEfeitos[melhor];
    }

    private static AudioClip ObterClip(Som som)
    {
        if (clips.TryGetValue(som, out AudioClip existente) && existente != null)
            return existente;
        AudioClip novo = GerarClip(som);
        clips[som] = novo;
        return novo;
    }

    private static AudioClip ObterClipTiroTropa(int tipo)
    {
        if (clipsTiroTropa[tipo] != null) return clipsTiroTropa[tipo];
        clipsTiroTropa[tipo] = GerarTiroTropa(tipo);
        return clipsTiroTropa[tipo];
    }

    private const int TaxaAmostragem = 22050;

    private static AudioClip GerarClip(Som som)
    {
        switch (som)
        {
            case Som.Clique: return Tom("clique", 0.07f, 880f, 660f, 0.35f, false);
            case Som.Confirmar: return Sequencia("confirmar", new[] { 660f, 990f }, 0.09f, 0.40f);
            case Som.Voltar: return Sequencia("voltar", new[] { 520f, 380f }, 0.09f, 0.35f);
            case Som.Tiro: return Tom("tiro", 0.12f, 1250f, 420f, 0.32f, true);
            case Som.TiroPesado: return Tom("tiro_pesado", 0.26f, 460f, 95f, 0.60f, true);
            case Som.TiroTorre: return Energia("tiro_torre", 0.20f, 1650f, 240f, 0.42f, 0f);
            case Som.TiroTorreCentral: return Energia("tiro_torre_central", 0.30f, 1150f, 140f, 0.55f, 72f);
            case Som.Explosao: return Ruido("explosao", 0.55f, 0.70f, 850f, 105f, 42f, 0.75f, 0f);
            case Som.ExplosaoGrande: return Ruido("explosao_grande", 1.25f, 0.95f, 480f, 88f, 30f, 1.00f, 0.24f);
            case Som.Alerta: return Sirene("alerta_base", false);
            case Som.AlertaPerda: return Sirene("alerta_perda", true);
            case Som.Captura: return Sequencia("captura", new[] { 523f, 659f, 784f, 1046f }, 0.11f, 0.45f);
            case Som.Contagem: return Tom("contagem", 0.14f, 740f, 740f, 0.45f, false);
            case Som.Renascer: return Sequencia("renascer", new[] { 440f, 660f, 880f }, 0.12f, 0.50f);
            case Som.Poder: return Tom("poder", 0.35f, 300f, 1200f, 0.50f, true);
            case Som.Dano: return Tom("dano", 0.16f, 220f, 110f, 0.50f, true);
            case Som.Compra: return Sequencia("compra", new[] { 1318f, 1760f }, 0.09f, 0.40f);
            case Som.Vitoria: return Sequencia("vitoria", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.16f, 0.55f);
            case Som.Derrota: return Sequencia("derrota", new[] { 392f, 330f, 262f, 196f }, 0.22f, 0.50f);
            // Foco: "tec" curtinho e baixinho da navegação (D-pad/setas),
            // bem mais discreto que o Clique de confirmar com mouse.
            case Som.Foco: return Tom("foco", 0.045f, 1320f, 1180f, 0.16f, false);
            // Negado: zumbido grave de dois tons descendo — inconfundível
            // com Voltar (que é melódico) e com Confirmar.
            case Som.Negado: return Negado();
            // Impacto: baque seco de projétil acertando (curto, sem grave
            // de explosão), para a batalha ter textura sem virar ruído.
            case Som.Impacto: return Tom("impacto", 0.09f, 340f, 130f, 0.30f, true);
            // Cura do Médico: arpejo suave subindo, espaçado pela trava.
            case Som.Cura: return Sequencia("cura", new[] { 659f, 880f, 1108f }, 0.13f, 0.26f);
            // Tropa pronta na base: ding de dois sinos, diferente da Compra.
            case Som.TropaPronta: return Sequencia("tropa_pronta", new[] { 1046f, 1568f }, 0.14f, 0.38f);
            // Embarque sobe (feixe puxando), desembarque desce.
            case Som.Embarque: return Tom("embarque", 0.32f, 420f, 1180f, 0.36f, true);
            case Som.Desembarque: return Tom("desembarque", 0.32f, 980f, 380f, 0.36f, true);
            // Decolar: turbina subindo; pousar: descendo com baque no fim.
            case Som.Decolar: return Tom("decolar", 0.45f, 180f, 720f, 0.42f, true);
            case Som.Pousar: return Tom("pousar", 0.40f, 620f, 140f, 0.42f, true);
            // Reciclar: desmonta descendo e a energia volta subindo
            // no fim (diferente da Compra, que so sobe, e do Voltar,
            // que so desce grave).
            case Som.Reciclar: return Sequencia("reciclar", new[] { 1568f, 1175f, 880f, 1318f }, 0.08f, 0.38f);
            default: return Tom("padrao", 0.1f, 660f, 660f, 0.3f, false);
        }
    }

    // ========================================================================
    // TIRO POR TIPO DE TROPA (catálogo do PerfilManager, ids 0..14)
    //
    // Famílias audíveis: leve balístico (0, 1, 5), pesado com sub-grave
    // (2, 3, 4, 9) e energia/plasma (6, 7, 8) — e dentro de cada família
    // cada tipo tem duração, altura, brilho e gesto próprios:
    //   0 Soldado    estalo curto e seco de rifle
    //   1 Atirador   estalo mais agudo com ping metálico e cauda
    //   2 Tanque     estrondo grave de canhão
    //   3 Artilharia baque fundo e longo de morteiro
    //   4 Colosso    canhão duplo (dois baques seguidos)
    //   5 Corredor   cuspe rápido que sobe de altura (orgânico)
    //   6 Sniper ET  zap de plasma que desce varrendo
    //   7 Walker     pulso de plasma tremulante, em dois tempos
    //   8 Orbital    apito de carga subindo + disparo grave
    //   9 Titã       o canhão maior: mais longo, mais fundo, mais alto
    //  10 Rover      canhão curto de veículo
    //  11 Batedora ET zap de plasma agudo e tremulante, primo do Sniper ET
    //  12 Medico     (nao atira; entrada so p/ tabela completa)
    //  13 Torre Fixa canhao fixo grave, primo do Tanque
    //  14 Gerador    (nao atira; idem 12)
    // ========================================================================

    private static readonly float[] DuracaoTiroPorTipo =
        { 0.11f, 0.18f, 0.30f, 0.46f, 0.34f, 0.09f, 0.24f, 0.26f, 0.52f, 0.48f, 0.22f, 0.20f, 0.20f, 0.34f, 0.20f };
    private static readonly float[] FreqIniTiroPorTipo =
        { 1350f, 1750f, 320f, 190f, 260f, 850f, 2350f, 720f, 420f, 240f, 520f, 2100f, 900f, 300f, 900f };
    private static readonly float[] FreqFimTiroPorTipo =
        { 480f, 620f, 75f, 52f, 80f, 1500f, 320f, 980f, 1750f, 46f, 110f, 380f, 400f, 68f, 400f };
    // Expoente da varredura de altura (maior = desce rápido no começo).
    private static readonly float[] CurvaFreqTiroPorTipo =
        { 1.6f, 1.8f, 1.2f, 1.0f, 1.2f, 0.8f, 1.5f, 1.0f, 2.2f, 1.1f, 1.3f, 1.5f, 1.4f, 1.2f, 1.4f };
    private static readonly float[] Harm2TiroPorTipo =
        { 0.25f, 0.45f, 0.15f, 0.10f, 0.20f, 0.35f, 0.55f, 0.40f, 0.30f, 0.12f, 0.18f, 0.50f, 0.25f, 0.14f, 0.25f };
    private static readonly float[] Harm3TiroPorTipo =
        { 0.10f, 0.30f, 0.05f, 0.00f, 0.08f, 0.15f, 0.35f, 0.20f, 0.15f, 0.04f, 0.06f, 0.18f, 0.08f, 0.05f, 0.08f };
    // Quanto do som é ruído (estalo/estrondo) em vez de tom.
    private static readonly float[] RuidoTiroPorTipo =
        { 0.55f, 0.35f, 0.65f, 0.55f, 0.60f, 0.30f, 0.08f, 0.12f, 0.18f, 0.70f, 0.60f, 0.10f, 0.30f, 0.62f, 0.30f };
    // Brilho do ruído: alto = estalo agudo, baixo = estrondo abafado.
    private static readonly float[] BrilhoRuidoPorTipo =
        { 0.55f, 0.70f, 0.16f, 0.10f, 0.20f, 0.45f, 0.80f, 0.60f, 0.50f, 0.12f, 0.22f, 0.70f, 0.50f, 0.18f, 0.50f };
    // Sub-grave (0 = sem sub): frequência inicial e força por tipo.
    private static readonly float[] SubFreqPorTipo =
        { 0f, 0f, 85f, 62f, 74f, 0f, 0f, 0f, 58f, 48f, 80f, 0f, 0f, 78f, 0f };
    private static readonly float[] SubForcaPorTipo =
        { 0f, 0f, 0.55f, 0.75f, 0.60f, 0f, 0f, 0f, 0.80f, 0.90f, 0.50f, 0f, 0f, 0.58f, 0f };
    private static readonly float[] DecaimentoTiroPorTipo =
        { 2.2f, 2.6f, 1.7f, 1.5f, 1.8f, 2.4f, 2.0f, 1.9f, 1.3f, 1.5f, 1.9f, 1.6f, 2.0f, 1.7f, 2.0f };
    // Tremulação de altura (plasma/orgânico): Hz e profundidade.
    private static readonly float[] VibratoHzPorTipo =
        { 0f, 0f, 0f, 0f, 0f, 28f, 0f, 22f, 9f, 0f, 0f, 24f, 0f, 0f, 0f };
    private static readonly float[] VibratoForcaPorTipo =
        { 0f, 0f, 0f, 0f, 0f, 0.18f, 0f, 0.22f, 0.06f, 0f, 0f, 0.15f, 0f, 0f, 0f };
    // Segundo baque (canhão duplo, pulso duplo, disparo do Orbital).
    private static readonly float[] SegundoAtrasoPorTipo =
        { 0f, 0f, 0f, 0f, 0.075f, 0f, 0f, 0.11f, 0.32f, 0f, 0f, 0f, 0f, 0f, 0f };
    private static readonly float[] SegundoForcaPorTipo =
        { 0f, 0f, 0f, 0f, 0.80f, 0f, 0f, 0.55f, 1.00f, 0f, 0f, 0f, 0f, 0f, 0f };
    private static readonly float[] GanhoTiroPorTipo =
        { 0.85f, 0.90f, 1.15f, 1.25f, 1.15f, 0.75f, 0.95f, 1.00f, 1.30f, 1.35f, 1.05f, 0.95f, 0.90f, 1.18f, 0.90f };
    private static readonly float[] IntervaloTiroPorTipo =
        { 0.06f, 0.09f, 0.11f, 0.14f, 0.12f, 0.05f, 0.11f, 0.09f, 0.16f, 0.14f, 0.10f, 0.08f, 0.10f, 0.12f, 0.10f };
    private static readonly float[] VariacaoPitchPorTipo =
        { 0.06f, 0.04f, 0.03f, 0.025f, 0.03f, 0.07f, 0.03f, 0.04f, 0.02f, 0.02f, 0.03f, 0.04f, 0.03f, 0.025f, 0.03f };

    private static AudioClip GerarTiroTropa(int tipo)
    {
        float duracao = DuracaoTiroPorTipo[tipo];
        int amostras = Mathf.Max(1, (int)(TaxaAmostragem * duracao));
        float[] dados = new float[amostras];
        double fase = 0;
        double faseSub = 0;
        double faseSegundo = 0;
        float ruidoAnterior = 0f;
        float ruidoSegundo = 0f;
        float normalizaTom = 1f / (1f + Harm2TiroPorTipo[tipo]
            + Harm3TiroPorTipo[tipo]);

        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            float t = i / (float)amostras;

            float freq = Mathf.Lerp(FreqIniTiroPorTipo[tipo],
                FreqFimTiroPorTipo[tipo],
                Mathf.Pow(t, CurvaFreqTiroPorTipo[tipo]));
            if (tipo == 5)
            {
                // Corredor: a altura sobe e volta (cuspe orgânico).
                freq += Mathf.Sin(Mathf.PI * t) * 520f;
            }
            if (tipo == 8 && t > 0.62f)
            {
                // Orbital: depois da carga, a altura despenca no disparo.
                float u = (t - 0.62f) / 0.38f;
                freq = Mathf.Lerp(1750f, 180f, Mathf.Pow(u, 0.6f));
            }
            if (VibratoHzPorTipo[tipo] > 0f)
            {
                freq *= 1f + VibratoForcaPorTipo[tipo]
                    * Mathf.Sin(2f * Mathf.PI * VibratoHzPorTipo[tipo] * tempo);
            }
            fase += 2.0 * System.Math.PI * freq / TaxaAmostragem;
            float tom = (Mathf.Sin((float)fase)
                + Harm2TiroPorTipo[tipo] * Mathf.Sin((float)fase * 2f)
                + Harm3TiroPorTipo[tipo] * Mathf.Sin((float)fase * 3f))
                * normalizaTom;

            float ruidoBruto = (float)(rng.NextDouble() * 2.0 - 1.0);
            ruidoAnterior = Mathf.Lerp(ruidoAnterior, ruidoBruto,
                BrilhoRuidoPorTipo[tipo] * (1f - t * 0.5f));

            float sub = 0f;
            if (SubFreqPorTipo[tipo] > 0f)
            {
                float freqSub = SubFreqPorTipo[tipo] * Mathf.Lerp(1f, 0.6f, t);
                faseSub += 2.0 * System.Math.PI * freqSub / TaxaAmostragem;
                // Harmônico do sub: o grave continua audível em
                // alto-falante pequeno, que não reproduz 40-60 Hz.
                sub = (Mathf.Sin((float)faseSub)
                    + 0.35f * Mathf.Sin((float)faseSub * 2f))
                    * SubForcaPorTipo[tipo];
            }

            float envelope;
            if (tipo == 8 && t <= 0.62f)
            {
                // Carga do Orbital: apito crescendo, ainda contido.
                envelope = 0.12f + 0.38f * (t / 0.62f);
            }
            else
            {
                float ataque = Mathf.Clamp01(tempo / 0.004f);
                envelope = ataque
                    * Mathf.Pow(1f - t, DecaimentoTiroPorTipo[tipo]);
            }

            float valor = (tom * (1f - RuidoTiroPorTipo[tipo] * 0.6f)
                + ruidoAnterior * RuidoTiroPorTipo[tipo]
                + sub * 0.7f) * envelope;

            // Segundo baque: ruído + tom grave curtos no atraso do tipo.
            float atraso = SegundoAtrasoPorTipo[tipo];
            if (atraso > 0f && tempo >= atraso)
            {
                float tempoSegundo = tempo - atraso;
                float freqSegundo = FreqIniTiroPorTipo[tipo] * 0.6f
                    * Mathf.Lerp(1f, 0.55f,
                        Mathf.Clamp01(tempoSegundo / 0.18f));
                faseSegundo += 2.0 * System.Math.PI * freqSegundo
                    / TaxaAmostragem;
                ruidoSegundo = Mathf.Lerp(ruidoSegundo, ruidoBruto,
                    BrilhoRuidoPorTipo[tipo]);
                float envelopeSegundo = Mathf.Exp(-tempoSegundo * 16f)
                    * SegundoForcaPorTipo[tipo];
                valor += (Mathf.Sin((float)faseSegundo) * 0.7f
                    + ruidoSegundo * 0.6f) * envelopeSegundo * 0.55f;
            }

            dados[i] = Suavizar(valor * 0.62f);
        }

        AudioClip clip = AudioClip.Create("tiro_tropa_" + tipo, amostras, 1,
            TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Zap de energia das torres de base (posto x base central): varredura
    // descendente com harmônicos fortes; a central é mais longa e tem sub.
    private static AudioClip Energia(string nome, float duracao,
        float freqIni, float freqFim, float volume, float freqSub)
    {
        int amostras = Mathf.Max(1, (int)(TaxaAmostragem * duracao));
        float[] dados = new float[amostras];
        double fase = 0;
        double faseSub = 0;
        float ruidoAnterior = 0f;
        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            float t = i / (float)amostras;
            float freq = Mathf.Lerp(freqIni, freqFim, Mathf.Pow(t, 1.4f));
            fase += 2.0 * System.Math.PI * freq / TaxaAmostragem;
            float tom = Mathf.Sin((float)fase) * 0.62f
                + Mathf.Sin((float)fase * 2f) * 0.26f
                + Mathf.Sin((float)fase * 3f) * 0.12f;
            float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
            ruidoAnterior = Mathf.Lerp(ruidoAnterior, ruido, 0.65f);
            float sub = 0f;
            if (freqSub > 0f)
            {
                faseSub += 2.0 * System.Math.PI
                    * (freqSub * Mathf.Lerp(1f, 0.65f, t)) / TaxaAmostragem;
                sub = Mathf.Sin((float)faseSub) * 0.45f;
            }
            float envelope = Mathf.Clamp01(tempo / 0.004f)
                * Mathf.Pow(1f - t, 1.8f);
            dados[i] = Suavizar((tom + ruidoAnterior * 0.18f + sub)
                * envelope * volume);
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1,
            TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Sirene de alerta: dois tons alternados com timbre áspero, gesto que
    // nenhum outro som do jogo faz (captura/vitória são melodias que sobem,
    // compra/contagem são notas únicas). Perda da casinha: três tons
    // descendo, mais graves — "perdeu" em vez de "estão atacando".
    private static AudioClip Sirene(string nome, bool perda)
    {
        float[] tons = perda
            ? new[] { 660f, 520f, 392f }
            : new[] { 740f, 554f, 740f, 554f, 740f, 554f };
        float duracaoPulso = perda ? 0.18f : 0.14f;
        int amostrasPulso = Mathf.Max(1, (int)(TaxaAmostragem * duracaoPulso));
        int amostras = amostrasPulso * tons.Length;
        float[] dados = new float[amostras];
        for (int n = 0; n < tons.Length; n++)
        {
            double fase = 0;
            for (int i = 0; i < amostrasPulso; i++)
            {
                float t = i / (float)amostrasPulso;
                fase += 2.0 * System.Math.PI * tons[n] / TaxaAmostragem;
                float tom = Mathf.Sin((float)fase) * 0.68f
                    + Mathf.Sin((float)fase * 2f) * 0.24f
                    + Mathf.Sin((float)fase * 3f) * 0.08f;
                // Pulso com respiro entre um tom e outro.
                float envelope = Mathf.Pow(
                    Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)), 0.7f);
                dados[n * amostrasPulso + i] = tom * envelope * 0.52f;
            }
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1,
            TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    private static AudioClip Negado()
    {
        float[] tons = { 196f, 155f };
        float duracaoPulso = 0.13f;
        int amostrasPulso = Mathf.Max(1,
            (int)(TaxaAmostragem * duracaoPulso));
        float[] dados = new float[amostrasPulso * tons.Length];
        for (int n = 0; n < tons.Length; n++)
        {
            double fase = 0;
            for (int i = 0; i < amostrasPulso; i++)
            {
                float t = i / (float)amostrasPulso;
                fase += 2.0 * System.Math.PI * tons[n] / TaxaAmostragem;
                // Harmônicos ímpares: timbre áspero de "erro", sem melodia.
                float valor = Mathf.Sin((float)fase) * 0.70f
                    + Mathf.Sin((float)fase * 3f) * 0.22f
                    + Mathf.Sin((float)fase * 5f) * 0.08f;
                float envelope = Mathf.Sin(
                    Mathf.PI * Mathf.Clamp01(t));
                dados[n * amostrasPulso + i] = valor * envelope * 0.42f;
            }
        }
        AudioClip clip = AudioClip.Create("negado", dados.Length, 1,
            TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    private static AudioClip Tom(string nome, float duracao, float freqIni, float freqFim, float volume, bool comRuido)
    {
        int amostras = Mathf.Max(1, (int)(TaxaAmostragem * duracao));
        float[] dados = new float[amostras];
        double fase = 0;
        float ruidoAnterior = 0f;
        for (int i = 0; i < amostras; i++)
        {
            float t = i / (float)amostras;
            float freq = Mathf.Lerp(freqIni, freqFim, t);
            fase += 2.0 * System.Math.PI * freq / TaxaAmostragem;
            float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
            float valor = Mathf.Sin((float)fase) * 0.8f + Mathf.Sin((float)fase * 2f) * 0.2f;
            if (comRuido)
            {
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                ruidoAnterior = Mathf.Lerp(ruidoAnterior, ruido, 0.35f);
                valor = valor * 0.55f + ruidoAnterior * 0.45f;
            }
            dados[i] = valor * envelope * volume;
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    private static AudioClip Sequencia(string nome, float[] notas, float duracaoNota, float volume)
    {
        int amostrasNota = Mathf.Max(1, (int)(TaxaAmostragem * duracaoNota));
        int amostras = amostrasNota * notas.Length;
        float[] dados = new float[amostras];
        for (int n = 0; n < notas.Length; n++)
        {
            double fase = 0;
            for (int i = 0; i < amostrasNota; i++)
            {
                float t = i / (float)amostrasNota;
                fase += 2.0 * System.Math.PI * notas[n] / TaxaAmostragem;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                float valor = Mathf.Sin((float)fase) * 0.75f + Mathf.Sin((float)fase * 2f) * 0.25f;
                dados[n * amostrasNota + i] = valor * envelope * volume;
            }
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Explosão em camadas: estalo inicial agudo, corpo de ruído, rumble
    // abafado de cauda longa e sub-grave que desce (com harmônico, para o
    // grave aparecer também em alto-falante de notebook). A grande ganha
    // um segundo estrondo atrasado, como eco do primeiro.
    private static AudioClip Ruido(string nome, float duracao, float volume,
        float corteHz, float graveIni, float graveFim, float forcaGrave,
        float atrasoSegundoEstrondo)
    {
        int amostras = Mathf.Max(1, (int)(TaxaAmostragem * duracao));
        float[] dados = new float[amostras];
        float filtro = 0f;
        float filtroRumble = 0f;
        float filtroSegundo = 0f;
        float alfa = Mathf.Clamp01(corteHz / TaxaAmostragem * 2f);
        double faseGrave = 0;
        double faseSegundo = 0;
        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            float t = i / (float)amostras;
            float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);

            filtro = Mathf.Lerp(filtro, ruido, alfa * (1f - t * 0.7f));
            filtroRumble = Mathf.Lerp(filtroRumble, ruido, 0.035f);

            float estalo = tempo < 0.035f
                ? ruido * 0.65f * (1f - tempo / 0.035f) : 0f;
            float corpo = filtro * 0.85f * Mathf.Pow(1f - t, 1.7f);
            float rumble = filtroRumble * 0.9f * Mathf.Pow(1f - t, 1.1f);

            faseGrave += 2.0 * System.Math.PI
                * Mathf.Lerp(graveIni, graveFim, t) / TaxaAmostragem;
            float grave = (Mathf.Sin((float)faseGrave)
                + 0.35f * Mathf.Sin((float)faseGrave * 2f))
                * forcaGrave * Mathf.Pow(1f - t, 1.25f)
                * Mathf.Clamp01(tempo / 0.006f);

            float segundo = 0f;
            if (atrasoSegundoEstrondo > 0f && tempo >= atrasoSegundoEstrondo)
            {
                float tempoSegundo = tempo - atrasoSegundoEstrondo;
                filtroSegundo = Mathf.Lerp(filtroSegundo, ruido, 0.05f);
                faseSegundo += 2.0 * System.Math.PI
                    * Mathf.Lerp(64f, 34f,
                        Mathf.Clamp01(tempoSegundo / 0.7f)) / TaxaAmostragem;
                float envelopeSegundo = Mathf.Exp(-tempoSegundo * 4.5f);
                segundo = (filtroSegundo * 0.7f
                    + Mathf.Sin((float)faseSegundo) * 0.65f)
                    * envelopeSegundo * 0.55f;
            }

            dados[i] = Suavizar((estalo + corpo + rumble + grave + segundo)
                * volume);
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1,
            TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Saturação suave: segura os picos das camadas somadas sem o corte
    // seco (chiado) de um clamp simples.
    private static float Suavizar(float valor)
    {
        return (float)System.Math.Tanh(valor);
    }

    // Progressão compartilhada pelas duas camadas da música (Am-F-C-G).
    private static readonly float[][] AcordesMusica =
    {
        new[] { 110.00f, 220.00f, 261.63f, 329.63f },
        new[] { 87.31f, 174.61f, 220.00f, 261.63f },
        new[] { 130.81f, 261.63f, 329.63f, 392.00f },
        new[] { 98.00f, 196.00f, 246.94f, 293.66f }
    };

    // Música simples em loop: acordes suaves + baixo + melodia espaçada (16 segundos).
    private static AudioClip GerarMusica()
    {
        float duracao = 16f;
        int amostras = (int)(TaxaAmostragem * duracao);
        float[] dados = new float[amostras];

        float[][] acordes = AcordesMusica;
        float[] melodia = { 440f, 0f, 523.25f, 0f, 659.25f, 0f, 523.25f, 0f,
                            349.23f, 0f, 440f, 0f, 523.25f, 0f, 440f, 0f,
                            392f, 0f, 523.25f, 0f, 659.25f, 0f, 783.99f, 0f,
                            587.33f, 0f, 493.88f, 0f, 392f, 0f, 0f, 0f };

        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            int compasso = Mathf.Min(3, (int)(tempo / 4f));
            float tempoCompasso = tempo - compasso * 4f;
            float[] acorde = acordes[compasso];

            float valor = 0f;
            // Baixo pulsante (fundamental)
            float pulsoBaixo = 0.55f + 0.45f * Mathf.Sin(tempo * Mathf.PI * 2f);
            valor += Mathf.Sin(2f * Mathf.PI * acorde[0] * tempo) * 0.20f * pulsoBaixo;
            // Acorde suave com ataque/liberacao por compasso
            float envelopeAcorde = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tempoCompasso / 4f));
            for (int n = 1; n < acorde.Length; n++)
                valor += Mathf.Sin(2f * Mathf.PI * acorde[n] * tempo) * 0.055f * envelopeAcorde;
            // Melodia (notas de 0,5 s)
            int passo = Mathf.Min(melodia.Length - 1, (int)(tempo / 0.5f));
            float freqMelodia = melodia[passo];
            if (freqMelodia > 0f)
            {
                float tNota = tempo - passo * 0.5f;
                float envelopeNota = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tNota / 0.5f));
                valor += Mathf.Sin(2f * Mathf.PI * freqMelodia * tempo) * 0.10f * envelopeNota;
                valor += Mathf.Sin(4f * Mathf.PI * freqMelodia * tempo) * 0.03f * envelopeNota;
            }
            // Bumbo/chimbal sintetizados bem discretos
            float tempoBatida = tempo % 0.5f;
            if (tempoBatida < 0.09f)
                valor += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 55f, tempoBatida / 0.09f) * tempoBatida)
                         * 0.16f * (1f - tempoBatida / 0.09f);
            float tempoChimbal = (tempo + 0.25f) % 0.5f;
            if (tempoChimbal < 0.04f)
                valor += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.035f * (1f - tempoChimbal / 0.04f);

            // Fade nas pontas para o loop não estalar
            float fade = Mathf.Clamp01(Mathf.Min(tempo, duracao - tempo) / 0.25f);
            dados[i] = Mathf.Clamp(valor, -0.9f, 0.9f) * fade;
        }

        AudioClip clip = AudioClip.Create("musica_orbit", amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Progressão do tema de batalha (Dm-Bb-F-A): mais tensa que a do
    // menu (Am-F-C-G) e com o acorde de A maior puxando de volta ao Dm,
    // que é o que dá a sensação de urgência sem parar.
    private static readonly float[][] AcordesBatalha =
    {
        new[] { 73.42f, 146.83f, 174.61f, 220.00f },
        new[] { 58.27f, 116.54f, 146.83f, 174.61f },
        new[] { 87.31f, 174.61f, 220.00f, 261.63f },
        new[] { 55.00f, 110.00f, 138.59f, 164.81f }
    };

    // Tema de batalha: diferente do menu de propósito — baixo ostinato
    // em colcheias, bateria marcada o tempo todo, arpejo menor e um
    // motivo curto e repetido (riff) em vez da melodia espaçada do menu.
    // Mesmo loop de 16 s e mesma grade (compasso de 4 s, batida de 0,5 s)
    // para a camada de tensão encaixar sincronizada por cima.
    private static AudioClip GerarMusicaBatalha()
    {
        float duracao = 16f;
        int amostras = (int)(TaxaAmostragem * duracao);
        float[] dados = new float[amostras];

        // Riff por compasso (notas de 0,25 s; 0 = silêncio): gesto curto
        // que se repete e sobe no último compasso, antes de voltar.
        float[][] riff =
        {
            new[] { 293.66f, 0f, 293.66f, 349.23f, 0f, 293.66f, 440f, 0f,
                    293.66f, 0f, 293.66f, 349.23f, 523.25f, 0f, 440f, 0f },
            new[] { 233.08f, 0f, 233.08f, 293.66f, 0f, 233.08f, 349.23f, 0f,
                    233.08f, 0f, 233.08f, 293.66f, 466.16f, 0f, 349.23f, 0f },
            new[] { 349.23f, 0f, 349.23f, 440f, 0f, 349.23f, 523.25f, 0f,
                    349.23f, 0f, 440f, 0f, 698.46f, 0f, 523.25f, 0f },
            new[] { 220f, 0f, 220f, 277.18f, 0f, 220f, 329.63f, 0f,
                    220f, 277.18f, 329.63f, 440f, 554.37f, 0f, 659.25f, 0f }
        };
        // Baixo por colcheia: fundamental martelada com oitava/quinta.
        float[] padraoBaixo = { 1f, 1f, 1f, 2f, 1f, 1f, 1.5f, 2f,
                                1f, 1f, 1f, 2f, 1f, 1.5f, 2f, 2f };

        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            int compasso = Mathf.Min(3, (int)(tempo / 4f));
            float[] acorde = AcordesBatalha[compasso];
            float valor = 0f;

            int passoColcheia = (int)(tempo / 0.25f);
            float tColcheia = tempo - passoColcheia * 0.25f;

            // Baixo ostinato seco (o motor do tema).
            float freqBaixo = acorde[0] * 2f
                * padraoBaixo[passoColcheia % padraoBaixo.Length];
            float envelopeBaixo = Mathf.Exp(-tColcheia * 10f);
            valor += (Mathf.Sin(2f * Mathf.PI * freqBaixo * tempo) * 0.85f
                + Mathf.Sin(4f * Mathf.PI * freqBaixo * tempo) * 0.15f)
                * 0.22f * envelopeBaixo;
            // Fundamental grave sustentada por baixo.
            valor += Mathf.Sin(2f * Mathf.PI * acorde[0] * tempo) * 0.10f;

            // Acorde tenso bem ao fundo (sem o brilho do menu).
            float tempoCompasso = tempo - compasso * 4f;
            float envelopeAcorde = Mathf.Sin(
                Mathf.PI * Mathf.Clamp01(tempoCompasso / 4f));
            for (int n = 1; n < acorde.Length; n++)
                valor += Mathf.Sin(2f * Mathf.PI * acorde[n] * tempo)
                    * 0.030f * envelopeAcorde;

            // Riff principal, com timbre mais áspero que a melodia do menu.
            float freqRiff = riff[compasso][passoColcheia % 16];
            if (freqRiff > 0f)
            {
                float envelopeRiff = Mathf.Exp(-tColcheia * 7f);
                valor += (Mathf.Sin(2f * Mathf.PI * freqRiff * tempo) * 0.72f
                    + Mathf.Sin(4f * Mathf.PI * freqRiff * tempo) * 0.28f)
                    * 0.11f * envelopeRiff;
            }

            // Bateria marcada: bumbo em toda batida, caixa nos
            // contratempos e chimbal nas colcheias.
            float tempoBatida = tempo % 0.5f;
            if (tempoBatida < 0.12f)
            {
                valor += Mathf.Sin(2f * Mathf.PI
                        * Mathf.Lerp(140f, 52f, tempoBatida / 0.12f)
                        * tempoBatida)
                    * 0.26f * (1f - tempoBatida / 0.12f);
            }
            int passoBatida = (int)(tempo / 0.5f);
            if (passoBatida % 4 == 2 && tempoBatida < 0.11f)
            {
                float ruidoCaixa = (float)(rng.NextDouble() * 2.0 - 1.0);
                valor += ruidoCaixa * 0.11f * (1f - tempoBatida / 0.11f);
                valor += Mathf.Sin(2f * Mathf.PI * 195f * tempoBatida)
                    * 0.05f * (1f - tempoBatida / 0.11f);
            }
            if (tColcheia < 0.04f)
            {
                float forcaChimbal = passoColcheia % 2 == 0 ? 0.030f : 0.050f;
                valor += (float)(rng.NextDouble() * 2.0 - 1.0)
                    * forcaChimbal * (1f - tColcheia / 0.04f);
            }

            float fade = Mathf.Clamp01(
                Mathf.Min(tempo, duracao - tempo) / 0.25f);
            dados[i] = Suavizar(valor) * 0.92f * fade;
        }

        AudioClip clip = AudioClip.Create("musica_orbit_batalha", amostras,
            1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Camada de tensão (base do jogador sob ataque): mesmo loop de 16 s,
    // mesma progressão e mesma grade de batidas do tema de batalha, só
    // com o que falta para dar urgência — baixo ostinato em colcheias,
    // bateria marcada (bumbo/caixa/chimbal) e arpejo rápido do acorde.
    // Entra e sai pelo volume (fade no driver), sincronizada por amostra.
    private static AudioClip GerarMusicaIntensa()
    {
        float duracao = 16f;
        int amostras = (int)(TaxaAmostragem * duracao);
        float[] dados = new float[amostras];

        // Padrão do baixo por colcheia dentro do compasso (0,25 s cada):
        // fundamental, fundamental, oitava, fundamental, quinta...
        float[] padraoBaixo = { 1f, 1f, 2f, 1f, 1.5f, 1f, 2f, 1.5f,
                                1f, 1f, 2f, 1f, 1.5f, 1f, 2f, 2f };

        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            int compasso = Mathf.Min(3, (int)(tempo / 4f));
            float[] acorde = AcordesBatalha[compasso];
            float valor = 0f;

            // Baixo ostinato: nota curta e seca a cada colcheia.
            int passoColcheia = (int)(tempo / 0.25f);
            float tColcheia = tempo - passoColcheia * 0.25f;
            float freqBaixo = acorde[0] * 2f
                * padraoBaixo[passoColcheia % padraoBaixo.Length];
            float envelopeBaixo = Mathf.Exp(-tColcheia * 11f);
            valor += (Mathf.Sin(2f * Mathf.PI * freqBaixo * tempo) * 0.85f
                + Mathf.Sin(4f * Mathf.PI * freqBaixo * tempo) * 0.15f)
                * 0.20f * envelopeBaixo;
            // Fundamental grave sustentada por baixo do ostinato.
            valor += Mathf.Sin(2f * Mathf.PI * acorde[0] * tempo) * 0.10f;

            // Arpejo rápido do acorde (uma nota por colcheia, subindo).
            float freqArpejo = acorde[1 + (passoColcheia % 3)] * 2f;
            float envelopeArpejo = Mathf.Exp(-tColcheia * 9f);
            valor += (Mathf.Sin(2f * Mathf.PI * freqArpejo * tempo) * 0.8f
                + Mathf.Sin(4f * Mathf.PI * freqArpejo * tempo) * 0.2f)
                * 0.055f * envelopeArpejo;

            // Bateria: bumbo em toda batida (0,5 s), caixa nos contratempos
            // do compasso e chimbal nas colcheias fora da batida.
            float tempoBatida = tempo % 0.5f;
            if (tempoBatida < 0.12f)
            {
                valor += Mathf.Sin(2f * Mathf.PI
                        * Mathf.Lerp(135f, 50f, tempoBatida / 0.12f)
                        * tempoBatida)
                    * 0.30f * (1f - tempoBatida / 0.12f);
            }
            int passoBatida = (int)(tempo / 0.5f);
            if (passoBatida % 4 == 2 && tempoBatida < 0.11f)
            {
                float ruidoCaixa = (float)(rng.NextDouble() * 2.0 - 1.0);
                valor += ruidoCaixa * 0.13f * (1f - tempoBatida / 0.11f);
                valor += Mathf.Sin(2f * Mathf.PI * 190f * tempoBatida)
                    * 0.06f * (1f - tempoBatida / 0.11f);
            }
            float tempoChimbal = (tempo + 0.25f) % 0.5f;
            if (tempoChimbal < 0.05f)
            {
                valor += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.055f
                    * (1f - tempoChimbal / 0.05f);
            }

            // Mesmo fade de pontas da música principal (loops alinhados).
            float fade = Mathf.Clamp01(Mathf.Min(tempo, duracao - tempo) / 0.25f);
            dados[i] = Suavizar(valor) * 0.9f * fade;
        }

        AudioClip clip = AudioClip.Create("musica_orbit_tensao", amostras, 1,
            TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }
}

// Observador da música: mora no objeto de áudio (DontDestroyOnLoad) e só
// repassa o quadro para o SonsOrbit cuidar do fade da camada de ataque.
public class SonsOrbitDriver : MonoBehaviour
{
    // Contador de FPS discreto, SÓ no log do Console (nenhuma UI
    // nova): a cada 5 s de batalha, uma linha com FPS médio, pior
    // quadro da janela, qualidade gráfica e tropas em campo. É a
    // régua para conferir a fluidez no Xbox sem achismo — no PC,
    // aparece no Console do Unity durante o Play.
    private float janelaFps = 0f;
    private int quadrosFps = 0;
    private float piorQuadroMs = 0f;

    void Update()
    {
        SonsOrbit.AtualizarIntensidadeMusica();

        bool emBatalha = GameManager.Instance != null &&
            GameManager.Instance.JogoEstaAtivo();
        if (!emBatalha)
        {
            janelaFps = 0f;
            quadrosFps = 0;
            piorQuadroMs = 0f;
            return;
        }
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        janelaFps += dt;
        quadrosFps++;
        float ms = dt * 1000f;
        if (ms > piorQuadroMs) piorQuadroMs = ms;
        if (janelaFps >= 5f)
        {
            float fpsMedio = quadrosFps / janelaFps;
            Debug.Log("[Orbit FPS] media " +
                fpsMedio.ToString("0.0") +
                " | pior quadro " + piorQuadroMs.ToString("0") +
                " ms | qualidade " + OpcoesOrbit.qualidadeGrafica +
                " (0 Baixa/1 Media/2 Alta) | tropas " +
                RegistroOrbit.Tropas.Count);
            janelaFps = 0f;
            quadrosFps = 0;
            piorQuadroMs = 0f;
        }
    }
}
