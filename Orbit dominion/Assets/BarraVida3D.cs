using UnityEngine;

public class BarraVida3D : MonoBehaviour
{
    private Transform barraVerde;
    private Transform fundoVermelho;
    private float alturaOffset = 2.0f;
    private float larguraBarra = 1.6f;
    private float percentualManual = -1f;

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

        if (baseCtrl != null) { alturaOffset = 3.2f; larguraBarra = 2.8f; }
        else if (liderJog != null || liderIni != null) { alturaOffset = 2.4f; larguraBarra = 2.0f; }
        else { alturaOffset = 1.5f; larguraBarra = 1.3f; }

        CriarMalhaBarra();
    }

    private void CriarMalhaBarra()
    {
        if (transform.childCount > 0) return;

        GameObject fundo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(fundo.GetComponent<Collider>());
        fundo.transform.SetParent(transform);
        fundo.transform.localPosition = Vector3.zero;
        fundo.transform.localScale = new Vector3(larguraBarra, 0.22f, 0.22f);
        fundo.GetComponent<MeshRenderer>().material.color = new Color(0.08f, 0.08f, 0.10f);
        fundoVermelho = fundo.transform;

        GameObject frente = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(frente.GetComponent<Collider>());
        frente.transform.SetParent(transform);
        frente.transform.localPosition = new Vector3(0f, 0.02f, -0.02f);
        frente.transform.localScale = new Vector3(larguraBarra, 0.24f, 0.24f);
        frente.GetComponent<MeshRenderer>().material.color = Color.green;
        barraVerde = frente.transform;
    }

    public void CriarBarra() => CriarMalhaBarra();

    public void CriarBarra(Color corFrente)
    {
        CriarMalhaBarra();
        if (barraVerde != null) barraVerde.GetComponent<MeshRenderer>().material.color = corFrente;
    }

    public void CriarBarra(Color corFrente, float largura)
    {
        larguraBarra = largura;
        CriarMalhaBarra();
        if (barraVerde != null) barraVerde.GetComponent<MeshRenderer>().material.color = corFrente;
    }

    public void CriarBarra(float altura, float largura)
    {
        alturaOffset = altura;
        larguraBarra = largura;
        CriarMalhaBarra();
    }

    public void AtualizarBarra() => AtualizarVisual(ObterPercentualVida());

    public void AtualizarBarra(float percentual)
    {
        percentualManual = Mathf.Clamp01(percentual);
        AtualizarVisual(percentualManual);
    }

    public void AtualizarBarra(float vidaAtual, float vidaMaxima)
    {
        percentualManual = (vidaMaxima > 0f) ? Mathf.Clamp01(vidaAtual / vidaMaxima) : 1f;
        AtualizarVisual(percentualManual);
    }

    private void DefinirVisibilidade(bool visivel)
    {
        if (fundoVermelho != null && fundoVermelho.gameObject.activeSelf != visivel)
            fundoVermelho.gameObject.SetActive(visivel);
        if (barraVerde != null && barraVerde.gameObject.activeSelf != visivel)
            barraVerde.gameObject.SetActive(visivel);
    }

    private void AtualizarVisual(float pct)
    {
        if (barraVerde != null)
        {
            barraVerde.localScale = new Vector3(larguraBarra * pct, 0.24f, 0.24f);
            barraVerde.localPosition = new Vector3(-(larguraBarra * (1f - pct)) * 0.5f, 0.02f, -0.02f);

            MeshRenderer mr = barraVerde.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Color cor = pct > 0.5f
                    ? Color.Lerp(new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.95f, 0.35f), (pct - 0.5f) * 2f)
                    : Color.Lerp(new Color(0.95f, 0.20f, 0.15f), new Color(1f, 0.85f, 0.15f), pct * 2f);
                mr.material.color = cor;
            }
        }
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
        }

        if (percentualManual >= 0f)
            AtualizarVisual(percentualManual);
        else
            AtualizarVisual(ObterPercentualVida());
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