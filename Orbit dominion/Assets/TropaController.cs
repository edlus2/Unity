using UnityEngine;

public class TropaController : MonoBehaviour
{
    public enum OrdemTropa { Avancar, Seguir, Defender }

    [Header("Identificação e Ordem")]
    public BaseController.Dono dono = BaseController.Dono.Jogador;
    public OrdemTropa ordemAtual = OrdemTropa.Avancar;
    public bool sendoCarregada = false;

    [Header("Atributos de Combate")]
    public float vidaMaxima = 100f;
    public float vidaAtual = 100f;
    public float dano = 15f;
    public float velocidade = 4.5f;
    public float alcanceAtaque = 6.5f;
    public float cadenciaAtaque = 1.0f;

    private float cronometroAtaque = 0f;
    private Vector3 posicaoDefesa;
    private bool defesaDefinida = false;
    private bool estavaSendoCarregada = false;

    void Start()
    {
        vidaAtual = vidaMaxima;
        AjustarAlturaNoRelevo();
        posicaoDefesa = transform.position;
        defesaDefinida = true;

        if (dono == BaseController.Dono.Jogador && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            ordemAtual = OrdemTropa.Defender;

        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        // Se acabou de ser solto pela nave, fixa o novo ponto de guarda onde foi colocado!
        if (estavaSendoCarregada && !sendoCarregada)
        {
            AjustarAlturaNoRelevo();
            posicaoDefesa = transform.position;
            defesaDefinida = true;
            if (dono == BaseController.Dono.Jogador && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
                ordemAtual = OrdemTropa.Defender;
        }
        estavaSendoCarregada = sendoCarregada;

        if (sendoCarregada) return;

        AjustarAlturaNoRelevo();

        if (!defesaDefinida)
        {
            posicaoDefesa = transform.position;
            defesaDefinida = true;
        }

        cronometroAtaque += Time.deltaTime;

        // 1. Atira em qualquer inimigo dentro do alcance sem sair do posto se estiver em Defender!
        Transform alvoUnidade = BuscarAlvoNoAlcance();
        if (alvoUnidade != null)
        {
            Vector3 dir = (alvoUnidade.position - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 10f);

            if (cronometroAtaque >= cadenciaAtaque)
            {
                cronometroAtaque = 0f;
                AtirarEm(alvoUnidade.position);
            }
            return;
        }

        // 2. Ordem Defender (Padrão na Sobrevivência): fica parado exatamente onde foi colocado!
        if (ordemAtual == OrdemTropa.Defender)
        {
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(posicaoDefesa.x, posicaoDefesa.z));
            if (d > 0.8f)
                MoverPara(posicaoDefesa);
            return;
        }

        // 3. Ordem Seguir
        if (ordemAtual == OrdemTropa.Seguir && dono == BaseController.Dono.Jogador)
        {
            LiderController lider = FindFirstObjectByType<LiderController>();
            if (lider != null)
            {
                Vector3 destino = new Vector3(lider.transform.position.x, transform.position.y, lider.transform.position.z);
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(destino.x, destino.z));
                if (d > 3.5f)
                    MoverPara(destino);
            }
            return;
        }

        // 4. Ordem Avançar: conquista Postos Avançados primeiro e depois a Base Central
        BaseController baseAlvo = BuscarProximaBaseParaConquistar();
        if (baseAlvo != null)
        {
            float distBase = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(baseAlvo.transform.position.x, baseAlvo.transform.position.z));
            if (distBase > alcanceAtaque * 0.85f)
            {
                MoverPara(baseAlvo.transform.position);
            }
            else
            {
                Vector3 dir = (baseAlvo.transform.position - transform.position);
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 10f);

                if (cronometroAtaque >= cadenciaAtaque)
                {
                    cronometroAtaque = 0f;
                    AtirarEm(baseAlvo.transform.position);
                }
            }
        }
    }

    private void AjustarAlturaNoRelevo()
    {
        // Segue o relevo gerado do mapa (morros/estradas). Sem terreno
        // gerado, AlturaSolo é 0 e a unidade fica no chão plano de antes.
        // (Antes lia o Terrain solto da cena, que não era o chão do mapa.)
        Vector3 p = transform.position;
        p.y = MapaTerrenoOrbit.AlturaSolo(p) + 0.5f;
        transform.position = p;
    }

    private void MoverPara(Vector3 destino)
    {
        Vector3 dir = (new Vector3(destino.x, transform.position.y, destino.z) - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 10f);
            transform.position += dir.normalized * velocidade * Time.deltaTime;
            AjustarAlturaNoRelevo();
        }
    }

    private Transform BuscarAlvoNoAlcance()
    {
        Transform melhor = null;
        float menorDist = alcanceAtaque;

        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.dono == dono || t.sendoCarregada) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                melhor = t.transform;
            }
        }

        if (melhor != null) return melhor;

        foreach (GuardaNeutro g in FindObjectsByType<GuardaNeutro>(FindObjectsSortMode.None))
        {
            if (g == null) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(g.transform.position.x, g.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                melhor = g.transform;
            }
        }

        if (melhor != null) return melhor;

        if (dono == BaseController.Dono.Inimigo)
        {
            LiderController liderJog = FindFirstObjectByType<LiderController>();
            if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
            {
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                if (d <= menorDist) melhor = liderJog.transform;
            }
        }
        else if (dono == BaseController.Dono.Jogador)
        {
            InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
            if (liderIni != null && !liderIni.estaMorto && liderIni.gameObject.activeInHierarchy && !liderIni.estaVoando)
            {
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                if (d <= menorDist) melhor = liderIni.transform;
            }
        }

        return melhor;
    }

    private BaseController BuscarProximaBaseParaConquistar()
    {
        if (GameManager.Instance.todasAsBases == null) return null;

        BaseController melhorPosto = null;
        float menorDistPosto = 9999f;
        BaseController baseCentralInimiga = null;

        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b == null || !b.gameObject.activeInHierarchy || b.dono == dono) continue;

            if (b.ehBaseCentral)
            {
                baseCentralInimiga = b;
            }
            else
            {
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(b.transform.position.x, b.transform.position.z));
                if (d < menorDistPosto)
                {
                    menorDistPosto = d;
                    melhorPosto = b;
                }
            }
        }

        return (melhorPosto != null) ? melhorPosto : baseCentralInimiga;
    }

    private void AtirarEm(Vector3 alvoPos)
    {
        Vector3 origem = transform.position + Vector3.up * 0.4f;
        Vector3 dir = (new Vector3(alvoPos.x, origem.y, alvoPos.z) - origem).normalized;

        GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(esfera.GetComponent<Collider>());
        esfera.transform.position = origem;
        esfera.transform.localScale = Vector3.one * 0.28f;

        Color cor = (dono == BaseController.Dono.Jogador) ? Color.cyan : new Color(1f, 0.35f, 0.2f);
        SonsOrbit.Tocar(SonsOrbit.Som.Tiro, 0.12f);
        Projetil p = esfera.AddComponent<Projetil>();
        p.Lancar(dir, dano, dono, cor);
        p.tiroAereo = false;
    }

    public void ReceberDano(float quantia)
    {
        vidaAtual -= quantia;
        if (vidaAtual <= 0f)
        {
            OndaVisual.CriarOnda(transform.position, Color.yellow, 2.5f, 0.25f);
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.28f);
            Destroy(gameObject);
        }
    }
}