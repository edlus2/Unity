using System.Collections.Generic;
using UnityEngine;

// Barra de vida 3D sobre líderes, tropas, guardas e bases.
// Visual: moldura escura com borda, trilho, frente em gradiente
// verde→amarelo→vermelho com faixa de brilho, faixa branca do dano
// recente (desce devagar atrás da vida), marquinhas de 25% e um
// losango na cor da facção ao lado. Respeita "alto contraste".
public class BarraVida3D : MonoBehaviour
{
    private Transform moldura;
    private Transform trilho;
    private Transform frente;
    private Transform brilho;
    private Transform danoRecente;
    private Transform iconeFaccao;
    private readonly List<Transform> marquinhas = new List<Transform>();
    private readonly List<GameObject> todasAsPartes = new List<GameObject>();

    private float alturaOffset = 2.0f;
    private float larguraBarra = 1.6f;
    private float percentualManual = -1f;
    private bool malhaCriada = false;
    private float percentualExibido = 1f;
    private float percentualDanoRecente = 1f;
    private bool percentualInicializado = false;

    private LiderController liderJog;
    private InimigoIA liderIni;
    private TropaController tropa;
    private BaseController baseCtrl;
    private GuardaNeutro guarda;

    void Start()
    {
        liderJog = GetComponentInParent<LiderController>();
        liderIni = GetComponentInParent<InimigoIA>();
        tropa = GetComponentInParent<TropaController>();
        baseCtrl = GetComponentInParent<BaseController>();
        guarda = GetComponentInParent<GuardaNeutro>();

        // Barra clonada de outra unidade (ex.: portal/tropa clonada): as
        // referências apontam para as peças do original. Descarta e refaz.
        if (malhaCriada && (frente == null || !frente.IsChildOf(transform)))
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            todasAsPartes.Clear();
            marquinhas.Clear();
            moldura = trilho = frente = brilho = danoRecente = iconeFaccao = null;
            malhaCriada = false;
            percentualInicializado = false;
        }

        if (!malhaCriada)
        {
            if (baseCtrl != null)
            {
                alturaOffset = baseCtrl.ehBaseCentral ? 6.1f : 4.7f;
                larguraBarra = 2.8f;
            }
            else if (liderJog != null || liderIni != null) { alturaOffset = 1.75f; larguraBarra = 2.0f; }
            else if (tropa != null && tropa.tipoTropa >= 4) { alturaOffset = 2.15f; larguraBarra = 1.55f; }
            else if (guarda != null) { alturaOffset = 1.15f; larguraBarra = 1.2f; }
            else { alturaOffset = 1.05f; larguraBarra = 1.3f; }
        }
        else if (tropa != null && tropa.tipoTropa >= 4 && alturaOffset < 2f)
        {
            alturaOffset = 2.15f;
        }
        else if (guarda != null && alturaOffset > 1.5f)
        {
            alturaOffset = 1.15f;
        }

        CriarMalhaBarra();
    }

    private Transform CriarParteBarra(string nome, Color cor, bool transparente = false)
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
        // Trilho escuro onde a vida anda.
        trilho = CriarParteBarra("BarraVida_Trilho", new Color(0.22f, 0.07f, 0.07f));
        // Faixa branca do dano recente (atrás da frente, desce devagar).
        danoRecente = CriarParteBarra("BarraVida_DanoRecente",
            new Color(1f, 1f, 1f, 0.85f), true);
        // Frente colorida (gradiente conforme a vida).
        frente = CriarParteBarra("BarraVida_Frente", Color.green);
        // Faixa de brilho na metade de cima da frente.
        brilho = CriarParteBarra("BarraVida_Brilho",
            new Color(1f, 1f, 1f, 0.35f), true);
        // Marquinhas de 25 / 50 / 75%.
        for (int i = 0; i < 3; i++)
            marquinhas.Add(CriarParteBarra("BarraVida_Marca",
                new Color(0.05f, 0.06f, 0.09f, 0.65f), true));
        // Losango da facção ao lado esquerdo.
        iconeFaccao = CriarParteBarra("BarraVida_IconeFaccao", Color.white);
        iconeFaccao.localRotation = Quaternion.Euler(0f, 0f, 45f);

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

    private void DefinirVisibilidade(bool visivel)
    {
        foreach (GameObject parte in todasAsPartes)
        {
            if (parte != null && parte.activeSelf != visivel)
                parte.SetActive(visivel);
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

    private void AtualizarVisual(float pctAlvo, bool imediato)
    {
        if (!malhaCriada) return;
        OpcoesOrbit.GarantirCarregado();

        if (!percentualInicializado || imediato)
        {
            percentualExibido = pctAlvo;
            percentualDanoRecente = pctAlvo;
            percentualInicializado = true;
        }
        else
        {
            // Frente acompanha rápido; a faixa branca desce devagar atrás.
            percentualExibido = Mathf.MoveTowards(
                percentualExibido, pctAlvo, Time.deltaTime * 2.2f);
            if (percentualDanoRecente > percentualExibido)
            {
                percentualDanoRecente = Mathf.MoveTowards(
                    percentualDanoRecente, percentualExibido, Time.deltaTime * 0.45f);
            }
            else
            {
                percentualDanoRecente = percentualExibido;
            }
        }

        float pct = Mathf.Clamp01(percentualExibido);
        float pctDano = Mathf.Clamp01(Mathf.Max(percentualDanoRecente, pct));
        float larg = larguraBarra;
        float alturaBarra = OpcoesOrbit.altoContraste ? 0.30f : 0.24f;
        float borda = OpcoesOrbit.altoContraste ? 0.075f : 0.045f;

        moldura.localScale = new Vector3(larg + borda * 2f, alturaBarra + borda * 2f, 0.16f);
        moldura.localPosition = new Vector3(0f, 0f, 0.03f);

        trilho.localScale = new Vector3(larg, alturaBarra, 0.18f);
        trilho.localPosition = Vector3.zero;

        danoRecente.localScale = new Vector3(larg * pctDano, alturaBarra * 0.92f, 0.19f);
        danoRecente.localPosition = new Vector3(-(larg * (1f - pctDano)) * 0.5f, 0f, -0.005f);

        frente.localScale = new Vector3(Mathf.Max(0.001f, larg * pct), alturaBarra * 0.92f, 0.20f);
        frente.localPosition = new Vector3(-(larg * (1f - pct)) * 0.5f, 0f, -0.01f);

        brilho.localScale = new Vector3(Mathf.Max(0.001f, larg * pct), alturaBarra * 0.38f, 0.21f);
        brilho.localPosition = new Vector3(
            -(larg * (1f - pct)) * 0.5f, alturaBarra * 0.26f, -0.015f);

        Color corFrente = pct > 0.5f
            ? Color.Lerp(new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.95f, 0.35f), (pct - 0.5f) * 2f)
            : Color.Lerp(new Color(0.95f, 0.20f, 0.15f), new Color(1f, 0.85f, 0.15f), pct * 2f);
        if (OpcoesOrbit.altoContraste)
            corFrente = pct > 0.30f ? new Color(0.20f, 1f, 0.30f) : new Color(1f, 0.15f, 0.10f);
        MeshRenderer mrFrente = frente.GetComponent<MeshRenderer>();
        if (mrFrente != null)
            mrFrente.sharedMaterial = ModeloOrbit.MaterialCor(corFrente);

        for (int i = 0; i < marquinhas.Count; i++)
        {
            float fracao = (i + 1) * 0.25f;
            marquinhas[i].localScale = new Vector3(0.035f, alturaBarra * 0.92f, 0.22f);
            marquinhas[i].localPosition = new Vector3(
                -larg * 0.5f + larg * fracao, 0f, -0.02f);
        }

        float tamanhoIcone = alturaBarra * 1.15f;
        iconeFaccao.localScale = new Vector3(tamanhoIcone, tamanhoIcone, 0.18f);
        iconeFaccao.localPosition = new Vector3(-(larg * 0.5f + tamanhoIcone * 0.95f), 0f, 0f);
        MeshRenderer mrIcone = iconeFaccao.GetComponent<MeshRenderer>();
        if (mrIcone != null)
            mrIcone.sharedMaterial = ModeloOrbit.MaterialEmissivo(CorFaccaoAtual(), 0.9f);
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

    private float ObterPercentualVida()
    {
        if (liderJog != null && liderJog.vidaMaxima > 0f)
            return Mathf.Clamp01(liderJog.vidaAtual / liderJog.vidaMaxima);
        if (liderIni != null && liderIni.vidaMaxima > 0f)
            return Mathf.Clamp01(liderIni.vidaAtual / liderIni.vidaMaxima);
        if (tropa != null && tropa.vidaMaxima > 0f)
            return Mathf.Clamp01(tropa.vidaAtual / tropa.vidaMaxima);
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
