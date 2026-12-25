using System.Collections.Generic;
using UnityEngine;

// Barra de vida 3D sobre líderes, tropas, guardas e bases.
// Visual: moldura escura nítida com filete na cor da facção no topo,
// trilho, frente em gradiente verde→amarelo→vermelho com faixa de
// brilho, faixa amarela do dano recente (segura um instante e depois
// desce atrasada, com pontinha brilhante marcando onde a vida estava),
// marquinhas de 25% e losango da facção ao lado. Ao levar dano a barra
// dá um pulso (cresce e clareia) e com vida abaixo de 30% pulsa suave
// em vermelho. Respeita "alto contraste" e "reduzir clarões".
// Performance: renderers em cache e cores quantizadas — o material só
// é trocado quando a cor quantizada muda (nada de encher o cache de
// materiais do ModeloOrbit com uma cor nova por frame).
// Qualidade Baixa (padrão no Xbox): barra enxuta — marquinhas,
// brilho e pontinha do dano ficam ocultos (6 draws em vez de 11 por
// barra); moldura, filete, trilho, dano recente, frente e losango
// mantêm tamanho e cores, então a leitura da vida não muda.
public class BarraVida3D : MonoBehaviour
{
    private Transform moldura;
    private Transform fileteFaccao;
    private Transform trilho;
    private Transform frente;
    private Transform brilho;
    private Transform danoRecente;
    private Transform pontaDano;
    private Transform iconeFaccao;
    private readonly List<Transform> marquinhas = new List<Transform>();
    private readonly List<GameObject> todasAsPartes = new List<GameObject>();
    // Peças só decorativas (brilho, pontinha do dano e as 3
    // marquinhas): ocultas na qualidade Baixa para cortar draws.
    private readonly List<GameObject> partesDecorativas = new List<GameObject>();

    // Renderers e últimas cores aplicadas (evita GetComponent e troca
    // de material a cada frame).
    private MeshRenderer mrMoldura;
    private MeshRenderer mrFilete;
    private MeshRenderer mrFrente;
    private MeshRenderer mrDano;
    private MeshRenderer mrPonta;
    private MeshRenderer mrIcone;
    private Color corMolduraAplicada = new Color(0f, 0f, 0f, -1f);
    private Color corFrenteAplicada = new Color(0f, 0f, 0f, -1f);
    private Color corDanoAplicada = new Color(0f, 0f, 0f, -1f);
    private Color chaveFileteAplicada = new Color(0f, 0f, 0f, -1f);
    private Color chavePontaAplicada = new Color(0f, 0f, 0f, -1f);
    private Color chaveIconeAplicada = new Color(0f, 0f, 0f, -1f);

    private float alturaOffset = 2.0f;
    private float larguraBarra = 1.6f;
    private float percentualManual = -1f;
    private bool malhaCriada = false;
    private float percentualExibido = 1f;
    private float percentualDanoRecente = 1f;
    private bool percentualInicializado = false;

    // Estado do dano recente / pulso.
    private float ultimoPercentualAlvo = -1f;
    private float tempoSeguraDano = 0f;   // faixa amarela espera antes de descer
    private float pulsoDano = 0f;         // 1 no impacto, decai até 0
    private int ultimoFrameVisual = -1;   // AtualizarBarra + LateUpdate no mesmo frame
    // Último estado "assentado" já aplicado (sem pulso/dano recente):
    // enquanto nada muda, o LateUpdate não reaplica escalas/cores das
    // 11 peças da barra a cada quadro.
    private bool assentadoAplicado = false;
    private float assentadoPct = -1f;
    private Color assentadoCorFaccao = Color.clear;
    private bool assentadoContraste = false;
    private float assentadoLargura = -1f;

    private LiderController liderJog;
    private InimigoIA liderIni;
    private TropaController tropa;
    private BaseController baseCtrl;
    private GuardaNeutro guarda;

    void Start()
    {
        tropa = GetComponentInParent<TropaController>();
        guarda = GetComponentInParent<GuardaNeutro>();
        baseCtrl = GetComponentInParent<BaseController>();
        liderJog = GetComponentInParent<LiderController>();
        liderIni = GetComponentInParent<InimigoIA>();
        // Tropa carregada vira filha do lider: se o Start da barra roda
        // nesse momento, o GetComponentInParent acha o lider e a barra
        // mostrava a vida DELE (tropa "nascendo" com a vida do
        // personagem). A dona da barra e a unidade mais perto dela:
        // havendo tropa/guarda/base, o lider nao e o dono.
        if (tropa != null || guarda != null || baseCtrl != null)
        {
            liderJog = null;
            liderIni = null;
        }

        // Barra clonada de outra unidade (ex.: portal/tropa clonada): as
        // referências apontam para as peças do original. Descarta e refaz.
        if (malhaCriada && (frente == null || !frente.IsChildOf(transform)))
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            todasAsPartes.Clear();
            partesDecorativas.Clear();
            marquinhas.Clear();
            moldura = fileteFaccao = trilho = frente = brilho = null;
            danoRecente = pontaDano = iconeFaccao = null;
            mrMoldura = mrFilete = mrFrente = mrDano = mrPonta = mrIcone = null;
            corMolduraAplicada.a = corFrenteAplicada.a = corDanoAplicada.a = -1f;
            chaveFileteAplicada.a = chavePontaAplicada.a = chaveIconeAplicada.a = -1f;
            malhaCriada = false;
            percentualInicializado = false;
            ultimoPercentualAlvo = -1f;
            tempoSeguraDano = 0f;
            pulsoDano = 0f;
        }

        if (!malhaCriada)
        {
            if (baseCtrl != null)
            {
                alturaOffset = baseCtrl.ehBaseCentral ? 6.1f : 4.7f;
                larguraBarra = 2.8f;
            }
            else if (liderJog != null || liderIni != null) { alturaOffset = 1.75f; larguraBarra = 2.0f; }
            else if (tropa != null && tropa.tipoTropa == TropaController.IdTropaTorreFixa) { alturaOffset = 2.15f; larguraBarra = 1.55f; }
            else if (tropa != null && tropa.tipoTropa == TropaController.IdTropaGerador) { alturaOffset = 1.85f; larguraBarra = 1.55f; }
            else if (tropa != null && tropa.tipoTropa == TropaController.IdTropaMedico) { alturaOffset = 1.60f; larguraBarra = 1.50f; }
            else if (tropa != null && tropa.tipoTropa >= 4) { alturaOffset = 2.15f; larguraBarra = 1.55f; }
            else if (guarda != null && guarda.ehTorreNeutra) { alturaOffset = 2.75f; larguraBarra = 1.5f; }
            else if (guarda != null) { alturaOffset = 1.15f; larguraBarra = 1.2f; }
            else { alturaOffset = 1.05f; larguraBarra = 1.3f; }
        }
        else if (tropa != null && tropa.tipoTropa >= 4 &&
                 tropa.tipoTropa != TropaController.IdTropaMedico && alturaOffset < 2f)
        {
            alturaOffset = 2.15f;
        }
        else if (guarda != null && !guarda.ehTorreNeutra &&
                 alturaOffset > 1.5f)
        {
            alturaOffset = 1.15f;
        }

        CriarMalhaBarra();
    }

    private Transform CriarParteBarra(string nome, Color cor,
        bool transparente = false, bool decorativa = false)
    {
        GameObject parte = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parte.name = nome;
        Destroy(parte.GetComponent<Collider>());
        parte.transform.SetParent(transform, false);
        MeshRenderer mr = parte.GetComponent<MeshRenderer>();
        mr.sharedMaterial = transparente
            ? ModeloOrbit.MaterialTransparente(cor)
            : ModeloOrbit.MaterialCor(cor);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        todasAsPartes.Add(parte);
        if (decorativa) partesDecorativas.Add(parte);
        return parte.transform;
    }

    private void CriarMalhaBarra()
    {
        if (malhaCriada) return;
        malhaCriada = true;
        OpcoesOrbit.GarantirCarregado();
        bool contraste = OpcoesOrbit.altoContraste;

        // Moldura (borda) atrás de tudo.
        moldura = CriarParteBarra("BarraVida_Moldura",
            contraste ? new Color(0.98f, 0.95f, 0.80f) : new Color(0.05f, 0.06f, 0.09f));
        // Filete na cor da facção sobre a borda de cima da moldura.
        fileteFaccao = CriarParteBarra("BarraVida_FileteFaccao", Color.white);
        // Trilho escuro onde a vida anda.
        trilho = CriarParteBarra("BarraVida_Trilho", new Color(0.22f, 0.07f, 0.07f));
        // Faixa amarela do dano recente (atrás da frente, desce atrasada).
        danoRecente = CriarParteBarra("BarraVida_DanoRecente",
            new Color(1f, 0.80f, 0.20f, 0.92f), true);
        // Pontinha brilhante na extremidade da faixa de dano.
        pontaDano = CriarParteBarra("BarraVida_PontaDano", Color.white,
            false, true);
        // Frente colorida (gradiente conforme a vida).
        frente = CriarParteBarra("BarraVida_Frente", Color.green);
        // Faixa de brilho na metade de cima da frente.
        brilho = CriarParteBarra("BarraVida_Brilho",
            new Color(1f, 1f, 1f, 0.35f), true, true);
        // Marquinhas de 25 / 50 / 75%.
        for (int i = 0; i < 3; i++)
            marquinhas.Add(CriarParteBarra("BarraVida_Marca",
                new Color(0.05f, 0.06f, 0.09f, 0.65f), true, true));
        // Losango da facção ao lado esquerdo.
        iconeFaccao = CriarParteBarra("BarraVida_IconeFaccao", Color.white);
        iconeFaccao.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // Renderers em cache: nada de GetComponent por frame.
        mrMoldura = moldura.GetComponent<MeshRenderer>();
        mrFilete = fileteFaccao.GetComponent<MeshRenderer>();
        mrFrente = frente.GetComponent<MeshRenderer>();
        mrDano = danoRecente.GetComponent<MeshRenderer>();
        mrPonta = pontaDano.GetComponent<MeshRenderer>();
        mrIcone = iconeFaccao.GetComponent<MeshRenderer>();

        // Nasce já enxuta na Baixa, sem esperar o primeiro LateUpdate.
        if (QualidadeBaixa())
        {
            foreach (GameObject parte in partesDecorativas)
                parte.SetActive(false);
        }

        AtualizarVisual(ObterPercentualVida(), true);
    }

    public void CriarBarra() => CriarMalhaBarra();

    public void CriarBarra(Color corFrente)
    {
        CriarMalhaBarra();
    }

    public void CriarBarra(Color corFrente, float largura)
    {
        larguraBarra = largura;
        CriarMalhaBarra();
    }

    public void CriarBarra(float altura, float largura)
    {
        alturaOffset = altura;
        larguraBarra = largura;
        CriarMalhaBarra();
    }

    public void AtualizarBarra() => AtualizarVisual(ObterPercentualVida(), false);

    public void AtualizarBarra(float percentual)
    {
        percentualManual = Mathf.Clamp01(percentual);
        AtualizarVisual(percentualManual, false);
    }

    public void AtualizarBarra(float vidaAtual, float vidaMaxima)
    {
        percentualManual = (vidaMaxima > 0f) ? Mathf.Clamp01(vidaAtual / vidaMaxima) : 1f;
        AtualizarVisual(percentualManual, false);
    }

    // Qualidade gráfica das Opções: 0 = Baixa (padrão no Xbox),
    // 1 = Média, 2 = Alta — mesma leitura do resto do jogo.
    private static bool QualidadeBaixa()
    {
        OpcoesOrbit.GarantirCarregado();
        return OpcoesOrbit.qualidadeGrafica <= 0;
    }

    private void DefinirVisibilidade(bool visivel)
    {
        // Na Baixa as decorativas ficam ocultas mesmo com a barra
        // visível (menos draws); voltar para Média/Alta nas Opções
        // reativa tudo no próximo LateUpdate, sem recriar a barra.
        // As peças ocultas continuam sendo posicionadas no
        // AtualizarVisual, então voltam no tamanho/lugar certos.
        bool enxuta = visivel && QualidadeBaixa();
        foreach (GameObject parte in todasAsPartes)
        {
            if (parte == null) continue;
            bool mostrar = visivel &&
                !(enxuta && partesDecorativas.Contains(parte));
            if (parte.activeSelf != mostrar)
                parte.SetActive(mostrar);
        }
    }

    private Color CorFaccaoAtual()
    {
        if (liderJog != null) return new Color(0.25f, 0.75f, 1f);
        if (liderIni != null) return new Color(1f, 0.30f, 0.25f);
        if (guarda != null) return new Color(1f, 0.85f, 0.15f);
        if (tropa != null)
        {
            if (tropa.dono == BaseController.Dono.Jogador) return new Color(0.25f, 0.75f, 1f);
            if (tropa.dono == BaseController.Dono.Inimigo) return new Color(1f, 0.30f, 0.25f);
            return new Color(1f, 0.85f, 0.15f);
        }
        if (baseCtrl != null)
        {
            if (baseCtrl.dono == BaseController.Dono.Jogador) return new Color(0.25f, 0.75f, 1f);
            if (baseCtrl.dono == BaseController.Dono.Inimigo) return new Color(1f, 0.30f, 0.25f);
            return new Color(1f, 0.85f, 0.15f);
        }
        return Color.white;
    }

    // Quantiza a cor em degraus: gradiente/pulso contínuos reusam um
    // conjunto pequeno de materiais em cache em vez de criar um por frame.
    private static Color Quantizar(Color cor, float degraus = 24f)
    {
        return new Color(
            Mathf.Round(cor.r * degraus) / degraus,
            Mathf.Round(cor.g * degraus) / degraus,
            Mathf.Round(cor.b * degraus) / degraus,
            Mathf.Round(cor.a * degraus) / degraus);
    }

    private void AplicarCor(MeshRenderer mr, ref Color aplicada, Color cor,
        bool transparente = false)
    {
        if (mr == null) return;
        Color q = Quantizar(cor);
        if (q == aplicada) return;
        aplicada = q;
        mr.sharedMaterial = transparente
            ? ModeloOrbit.MaterialTransparente(q)
            : ModeloOrbit.MaterialCor(q);
    }

    private void AplicarEmissivo(MeshRenderer mr, ref Color chaveAplicada,
        Color cor, float intensidade)
    {
        if (mr == null) return;
        intensidade = Mathf.Round(intensidade * 10f) / 10f;
        Color chave = new Color(cor.r, cor.g, cor.b, intensidade);
        if (chave == chaveAplicada) return;
        chaveAplicada = chave;
        mr.sharedMaterial = ModeloOrbit.MaterialEmissivo(cor, intensidade);
    }

    private void AtualizarVisual(float pctAlvo, bool imediato)
    {
        if (!malhaCriada) return;
        OpcoesOrbit.GarantirCarregado();
        bool contraste = OpcoesOrbit.altoContraste;
        bool reduzir = OpcoesOrbit.reduzirClaroes;

        // Quem chama AtualizarBarra todo frame (guarda) + LateUpdate não
        // pode avançar os temporizadores duas vezes no mesmo frame.
        float dt = (Time.frameCount == ultimoFrameVisual) ? 0f : Time.deltaTime;
        ultimoFrameVisual = Time.frameCount;

        if (!percentualInicializado || imediato)
        {
            percentualExibido = pctAlvo;
            percentualDanoRecente = pctAlvo;
            percentualInicializado = true;
            ultimoPercentualAlvo = pctAlvo;
            tempoSeguraDano = 0f;
            pulsoDano = 0f;
        }
        else
        {
            // Levou dano: pulso proporcional ao golpe e a faixa amarela
            // segura um instante antes de começar a descer atrás.
            if (ultimoPercentualAlvo >= 0f && pctAlvo < ultimoPercentualAlvo - 0.004f)
            {
                float golpe = ultimoPercentualAlvo - pctAlvo;
                pulsoDano = Mathf.Clamp01(Mathf.Max(pulsoDano, 0.45f + golpe * 3f));
                tempoSeguraDano = 0.45f;
            }
            ultimoPercentualAlvo = pctAlvo;

            pulsoDano = Mathf.MoveTowards(pulsoDano, 0f, dt * 2.6f);
            tempoSeguraDano = Mathf.Max(0f, tempoSeguraDano - dt);

            // Frente acompanha rápido; a faixa amarela desce devagar atrás.
            percentualExibido = Mathf.MoveTowards(
                percentualExibido, pctAlvo, dt * 2.2f);
            if (percentualDanoRecente > percentualExibido)
            {
                if (tempoSeguraDano <= 0f)
                {
                    percentualDanoRecente = Mathf.MoveTowards(
                        percentualDanoRecente, percentualExibido, dt * 0.38f);
                }
            }
            else
            {
                // Curou: a faixa acompanha a vida para cima na hora.
                percentualDanoRecente = percentualExibido;
            }
        }

        float pct = Mathf.Clamp01(percentualExibido);
        float pctDano = Mathf.Clamp01(Mathf.Max(percentualDanoRecente, pct));

        // Pulso do impacto (bem menor com "reduzir clarões") e pulso
        // suave de vida baixa (fixo, sem piscar, se reduzir clarões).
        float pulso = reduzir ? pulsoDano * 0.35f : pulsoDano;
        float vidaBaixa = 0f;
        if (pct > 0f && pct < 0.30f)
        {
            vidaBaixa = reduzir
                ? 0.55f
                : 0.50f + 0.50f * Mathf.Sin(Time.time * 6f);
        }

        // Assentada (vida parada, sem pulso nem faixa de dano descendo):
        // se este estado exato já foi aplicado, não há o que redesenhar.
        // A posição/rotação da barra continua acompanhando a unidade no
        // LateUpdate; só as peças internas param de ser reaplicadas.
        bool assentado = !imediato && pulso <= 0.001f && vidaBaixa <= 0.001f &&
            Mathf.Abs(pct - pctAlvo) < 0.0005f &&
            Mathf.Abs(pctDano - pct) < 0.0005f;
        if (assentado)
        {
            Color corFaccaoAgora = CorFaccaoAtual();
            if (assentadoAplicado &&
                Mathf.Abs(assentadoPct - pct) < 0.0005f &&
                assentadoCorFaccao == corFaccaoAgora &&
                assentadoContraste == contraste &&
                Mathf.Abs(assentadoLargura - larguraBarra) < 0.0005f)
                return;
            assentadoAplicado = true;
            assentadoPct = pct;
            assentadoCorFaccao = corFaccaoAgora;
            assentadoContraste = contraste;
            assentadoLargura = larguraBarra;
        }
        else
        {
            assentadoAplicado = false;
        }

        float larg = larguraBarra * (1f + 0.05f * pulso);
        float alturaBarra = (contraste ? 0.30f : 0.24f)
            * (1f + 0.38f * pulso + 0.10f * vidaBaixa);
        float borda = contraste ? 0.080f : 0.055f;

        moldura.localScale = new Vector3(larg + borda * 2f, alturaBarra + borda * 2f, 0.16f);
        moldura.localPosition = new Vector3(0f, 0f, 0.03f);
        Color corMoldura = contraste
            ? new Color(0.98f, 0.95f, 0.80f)
            : new Color(0.05f, 0.06f, 0.09f);
        // Moldura esquenta para vermelho no impacto e na vida baixa.
        float calorMoldura = Mathf.Clamp01(pulso * 0.70f + vidaBaixa * 0.35f);
        if (calorMoldura > 0.01f)
        {
            corMoldura = Color.Lerp(corMoldura,
                contraste ? new Color(1f, 0.55f, 0.20f)
                          : new Color(0.85f, 0.15f, 0.12f),
                calorMoldura);
        }
        AplicarCor(mrMoldura, ref corMolduraAplicada, corMoldura);

        // Filete da facção colado na borda de cima da moldura.
        Color corFaccao = CorFaccaoAtual();
        fileteFaccao.localScale = new Vector3(larg + borda * 2f, 0.050f, 0.22f);
        fileteFaccao.localPosition = new Vector3(
            0f, alturaBarra * 0.5f + borda - 0.020f, -0.02f);
        AplicarEmissivo(mrFilete, ref chaveFileteAplicada, corFaccao,
            0.9f + 0.9f * pulso + 0.5f * vidaBaixa);

        trilho.localScale = new Vector3(larg, alturaBarra, 0.18f);
        trilho.localPosition = Vector3.zero;

        danoRecente.localScale = new Vector3(larg * pctDano, alturaBarra * 0.92f, 0.19f);
        danoRecente.localPosition = new Vector3(-(larg * (1f - pctDano)) * 0.5f, 0f, -0.005f);
        // Amarelo que clareia para branco no instante do golpe.
        AplicarCor(mrDano, ref corDanoAplicada,
            Color.Lerp(new Color(1f, 0.80f, 0.20f, 0.92f),
                       new Color(1f, 1f, 1f, 0.95f), pulso),
            true);

        // Pontinha brilhante onde a vida estava antes do dano.
        bool mostrarPonta = pctDano > pct + 0.012f;
        pontaDano.localScale = mostrarPonta
            ? new Vector3(0.055f, alturaBarra * 1.08f, 0.23f)
            : new Vector3(0.0001f, 0.0001f, 0.0001f);
        pontaDano.localPosition = new Vector3(
            -larg * 0.5f + larg * pctDano, 0f, -0.025f);
        if (mostrarPonta)
        {
            AplicarEmissivo(mrPonta, ref chavePontaAplicada,
                new Color(1f, 0.92f, 0.55f), 1.2f + 0.8f * pulso);
        }

        frente.localScale = new Vector3(Mathf.Max(0.001f, larg * pct), alturaBarra * 0.92f, 0.20f);
        frente.localPosition = new Vector3(-(larg * (1f - pct)) * 0.5f, 0f, -0.01f);

        brilho.localScale = new Vector3(Mathf.Max(0.001f, larg * pct), alturaBarra * 0.38f, 0.21f);
        brilho.localPosition = new Vector3(
            -(larg * (1f - pct)) * 0.5f, alturaBarra * 0.26f, -0.015f);

        Color corFrente = pct > 0.5f
            ? Color.Lerp(new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.95f, 0.35f), (pct - 0.5f) * 2f)
            : Color.Lerp(new Color(0.95f, 0.20f, 0.15f), new Color(1f, 0.85f, 0.15f), pct * 2f);
        if (contraste)
            corFrente = pct > 0.30f ? new Color(0.20f, 1f, 0.30f) : new Color(1f, 0.15f, 0.10f);
        if (vidaBaixa > 0.01f)
            corFrente = Color.Lerp(corFrente, new Color(1f, 0.12f, 0.08f), vidaBaixa * 0.45f);
        if (pulso > 0.01f)
            corFrente = Color.Lerp(corFrente, Color.white, pulso * 0.65f);
        AplicarCor(mrFrente, ref corFrenteAplicada, corFrente);

        for (int i = 0; i < marquinhas.Count; i++)
        {
            float fracao = (i + 1) * 0.25f;
            marquinhas[i].localScale = new Vector3(0.035f, alturaBarra * 0.92f, 0.22f);
            marquinhas[i].localPosition = new Vector3(
                -larg * 0.5f + larg * fracao, 0f, -0.02f);
        }

        float tamanhoIcone = alturaBarra * 1.15f
            * (1f + 0.25f * pulso + 0.12f * vidaBaixa);
        iconeFaccao.localScale = new Vector3(tamanhoIcone, tamanhoIcone, 0.18f);
        iconeFaccao.localPosition = new Vector3(-(larg * 0.5f + tamanhoIcone * 0.95f), 0f, 0f);
        AplicarEmissivo(mrIcone, ref chaveIconeAplicada, corFaccao,
            0.9f + 0.8f * pulso + 0.4f * vidaBaixa);
    }

    void LateUpdate()
    {
        // Oculta todas as barras de vida enquanto estiver na Tela Inicial, Lobby, Bolsa ou Loja!
        bool partidaAtiva = (GameManager.Instance != null && GameManager.Instance.JogoEstaAtivo());
        if (!partidaAtiva)
        {
            DefinirVisibilidade(false);
            return;
        }

        // Oculta a barra nos portais invulneráveis do Modo Sobrevivência
        if (baseCtrl != null && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && !baseCtrl.ehBaseCentral)
        {
            DefinirVisibilidade(false);
            return;
        }

        if ((liderJog != null && liderJog.estaMorto) || (liderIni != null && liderIni.estaMorto))
        {
            DefinirVisibilidade(false);
            return;
        }

        // Longe demais da câmera para estar na tela (margem além
        // da borda visível no zoom máximo, ~81 m): esconde e não
        // atualiza posição/peças neste quadro. Ao voltar, o
        // AtualizarVisual retoma do percentual exibido.
        if (LongeDaCamera())
        {
            DefinirVisibilidade(false);
            return;
        }

        DefinirVisibilidade(true);

        if (transform.parent != null)
        {
            transform.position = transform.parent.position + Vector3.up * alturaOffset;
            transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            // Pai girado/escalado (raiz das bases: 90 graus, 10x10x4) não
            // pode deformar nem agigantar a barra.
            transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
                transform.parent, transform.rotation, 1f);
        }

        if (percentualManual >= 0f)
            AtualizarVisual(percentualManual, false);
        else
            AtualizarVisual(ObterPercentualVida(), false);
    }

    private static Camera cameraCacheBarra;

    private bool LongeDaCamera()
    {
        if (cameraCacheBarra == null)
            cameraCacheBarra = Camera.main;
        if (cameraCacheBarra == null || transform.parent == null)
            return false;
        Vector3 cam = cameraCacheBarra.transform.position;
        Vector3 pos = transform.parent.position;
        float dx = pos.x - cam.x;
        float dz = pos.z - cam.z;
        return dx * dx + dz * dz > 95f * 95f;
    }

    private float ObterPercentualVida()
    {
        if (tropa != null && tropa.vidaMaxima > 0f)
            return Mathf.Clamp01(tropa.vidaAtual / tropa.vidaMaxima);
        if (liderJog != null && liderJog.vidaMaxima > 0f)
            return Mathf.Clamp01(liderJog.vidaAtual / liderJog.vidaMaxima);
        if (liderIni != null && liderIni.vidaMaxima > 0f)
            return Mathf.Clamp01(liderIni.vidaAtual / liderIni.vidaMaxima);
        if (baseCtrl != null && baseCtrl.vidaMaxima > 0f)
            return Mathf.Clamp01(baseCtrl.vidaAtual / baseCtrl.vidaMaxima);
        if (guarda != null && guarda.vidaMaxima > 0f)
            return Mathf.Clamp01(guarda.vidaAtual / guarda.vidaMaxima);
        return 1f;
    }

    public static void GarantirBarraNoObjeto(GameObject alvo)
    {
        if (alvo == null || alvo.GetComponentInChildren<BarraVida3D>(true) != null) return;
        GameObject holder = new GameObject("BarraVida_Auto");
        holder.transform.SetParent(alvo.transform);
        holder.transform.localPosition = Vector3.up * 2f;
        holder.AddComponent<BarraVida3D>();
    }
}
