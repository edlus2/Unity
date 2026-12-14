using UnityEngine;

public class Projetil : MonoBehaviour
{
    public BaseController.Dono dono = BaseController.Dono.Jogador;
    public float dano = 15f;
    public float velocidade = 24f;
    public Vector3 direcao = Vector3.forward;
    public float tempoVida = 3f;
    public bool tiroAereo = false; // true = voando (só acerta naves no ar) | false = solo (acerta chão e bases)

    private Color corProjetil = Color.cyan;
    private bool corDefinida = false;
    private Transform brilhoProjetil;
    private float escalaBrilhoBase = 2.1f;
    private float fasePulso = 0f;

    void Start()
    {
        Destroy(gameObject, tempoVida);
        if (!corDefinida)
        {
            corProjetil = dono == BaseController.Dono.Jogador ? Color.cyan
                        : dono == BaseController.Dono.Inimigo ? new Color(1f, 0.35f, 0.2f)
                        : new Color(1f, 0.8f, 0.15f);
        }
        AplicarVisualBrilho();
    }

    // Núcleo emissivo + halo transparente pulsante ao redor do tiro.
    private void AplicarVisualBrilho()
    {
        MeshRenderer mr = GetComponentInChildren<MeshRenderer>();
        if (mr != null && mr.transform == transform)
        {
            mr.material = ModeloOrbit.MaterialEmissivo(corProjetil, 1.7f);
        }
        else if (mr != null)
        {
            // Prefab com modelo próprio: mantém a malha, só tinge suave.
            ModeloOrbit.Tingir(gameObject, corProjetil, 0.45f);
        }

        if (transform.Find("Brilho_Projetil") == null)
        {
            GameObject brilho = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            brilho.name = "Brilho_Projetil";
            Destroy(brilho.GetComponent<Collider>());
            brilho.transform.SetParent(transform, false);
            brilho.transform.localPosition = Vector3.zero;
            // Halo com ~0,78 m no mundo, qualquer que seja a escala do tiro.
            float escalaRaiz = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
            escalaBrilhoBase = 0.78f / escalaRaiz;
            brilho.transform.localScale = Vector3.one * escalaBrilhoBase;
            MeshRenderer mrBrilho = brilho.GetComponent<MeshRenderer>();
            mrBrilho.sharedMaterial = ModeloOrbit.MaterialTransparente(
                new Color(corProjetil.r, corProjetil.g, corProjetil.b, 0.28f));
            mrBrilho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mrBrilho.receiveShadows = false;
            brilhoProjetil = brilho.transform;
        }
    }

    // Acerto: faíscas + flashzinho no ponto do impacto, depois some.
    private void Impacto()
    {
        EfeitosOrbit.Faiscas(transform.position, corProjetil, 10);
        EfeitosOrbit.FlashImpacto(transform.position, corProjetil, 0.85f);
        Destroy(gameObject);
    }

    public void Lancar(Vector3 dir, float danoProj, BaseController.Dono donoProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
    }

    public void Lancar(Vector3 dir, BaseController.Dono donoProj, float danoProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
    }

    public void Lancar(Vector3 dir, float danoProj, BaseController.Dono donoProj, Color corProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        AplicarCor(corProj);
    }

    public void Lancar(Vector3 dir, BaseController.Dono donoProj, float danoProj, Color corProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        AplicarCor(corProj);
    }

    public void Lancar(Vector3 dir, float velProj, float danoProj, BaseController.Dono donoProj)
    {
        direcao = dir.normalized;
        velocidade = velProj;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
    }

    private void AplicarCor(Color cor)
    {
        corProjetil = cor;
        corDefinida = true;
        MeshRenderer mr = GetComponentInChildren<MeshRenderer>();
        if (mr != null && mr.transform == transform)
            mr.material = ModeloOrbit.MaterialEmissivo(cor, 1.7f);
        else if (mr != null)
            mr.material.color = cor;
    }

    void Update()
    {
        if (brilhoProjetil != null)
        {
            fasePulso += Time.deltaTime * 22f;
            float pulso = escalaBrilhoBase * (1f + 0.20f * Mathf.Sin(fasePulso));
            brilhoProjetil.localScale = Vector3.one * pulso;
        }

        transform.position += direcao.normalized * velocidade * Time.deltaTime;

        // Tiro de chão acompanha o relevo (não enterra no morro nem flutua).
        if (!tiroAereo)
        {
            Vector3 p = transform.position;
            p.y = Mathf.Lerp(p.y, MapaTerrenoOrbit.AlturaSolo(p) + 0.8f, Time.deltaTime * 14f);
            transform.position = p;
        }

        VerificarImpactoPorProximidade();
    }

    private void VerificarImpactoPorProximidade()
    {
        Vector2 posProj2D = new Vector2(transform.position.x, transform.position.z);

        // =========================================================================
        // 1. TIRO AÉREO (DISPARADO VOANDO): Passa por cima de tudo no chão e bases!
        //    Só acerta outra nave/líder que também esteja voando no ar.
        // =========================================================================
        if (tiroAereo)
        {
            if (dono == BaseController.Dono.Jogador)
            {
                InimigoIA liderIni = RegistroOrbit.Inimigo;
                if (liderIni != null && liderIni.gameObject.activeInHierarchy)
                {
                    bool iniVoando = liderIni.estaVoando && !liderIni.estaMorto;
                    if (iniVoando)
                    {
                        float dist = Vector2.Distance(posProj2D, new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                        if (dist <= 1.6f)
                        {
                            liderIni.SendMessage("ReceberDano", dano, SendMessageOptions.DontRequireReceiver);
                            Impacto();
                            return;
                        }
                    }
                }
            }
            else if (dono == BaseController.Dono.Inimigo)
            {
                LiderController liderJog = RegistroOrbit.Lider;
                if (liderJog != null && !liderJog.estaMorto && liderJog.estaVoando)
                {
                    float dist = Vector2.Distance(posProj2D, new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                    if (dist <= 1.6f)
                    {
                        liderJog.ReceberDano(dano);
                        Impacto();
                        return;
                    }
                }
            }
            return; // Ignora tropas, guardas e bases enquanto o tiro estiver no plano aéreo
        }

        // =========================================================================
        // 2. TIRO NO SOLO (DISPARADO NO CHÃO): Acerta tropas, guardas, bases e
        //    líderes que também estejam no solo. Passa por baixo de naves voando!
        // =========================================================================

        // Tropas adversárias no chão (registro pronto, distância ao
        // quadrado: isto roda a cada quadro para cada projétil vivo)
        foreach (TropaController tropa in RegistroOrbit.Tropas)
        {
            if (tropa == null || tropa.dono == dono || tropa.sendoCarregada) continue;
            float dx = tropa.transform.position.x - posProj2D.x;
            float dz = tropa.transform.position.z - posProj2D.y;
            if (dx * dx + dz * dz <= 1.1f * 1.1f)
            {
                tropa.ReceberDano(dano);
                Impacto();
                return;
            }
        }

        // Guardas Neutros nas bases neutras
        if (dono != BaseController.Dono.Neutro)
        {
            foreach (GuardaNeutro guarda in RegistroOrbit.Guardas)
            {
                if (guarda == null) continue;
                float dx = guarda.transform.position.x - posProj2D.x;
                float dz = guarda.transform.position.z - posProj2D.y;
                if (dx * dx + dz * dz <= 1.25f * 1.25f)
                {
                    guarda.SendMessage("ReceberDano", dano, SendMessageOptions.DontRequireReceiver);
                    Impacto();
                    return;
                }
            }
        }

        // Líderes (apenas se estiverem pousados no solo!)
        if (dono == BaseController.Dono.Jogador)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni != null && liderIni.gameObject.activeInHierarchy)
            {
                bool iniNoChao = !liderIni.estaVoando && !liderIni.estaMorto;
                if (iniNoChao)
                {
                    float dist = Vector2.Distance(posProj2D, new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                    if (dist <= 1.6f)
                    {
                        liderIni.SendMessage("ReceberDano", dano, SendMessageOptions.DontRequireReceiver);
                        Impacto();
                        return;
                    }
                }
            }
        }
        else
        {
            LiderController liderJog = RegistroOrbit.Lider;
            if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
            {
                float dist = Vector2.Distance(posProj2D, new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                if (dist <= 1.6f)
                {
                    liderJog.ReceberDano(dano);
                    Impacto();
                    return;
                }
            }
        }

        // Bases adversárias ou neutras (só recebem dano de tiros no solo!)
        if (GameManager.Instance != null && GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in GameManager.Instance.todasAsBases)
            {
                if (b == null || !b.gameObject.activeInHierarchy || b.dono == dono) continue;
                if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && !b.ehBaseCentral) continue;

                float dist = Vector2.Distance(posProj2D, new Vector2(b.transform.position.x, b.transform.position.z));
                if (dist <= 2.3f)
                {
                    b.ReceberDano(dano, dono);
                    Impacto();
                    return;
                }
            }
        }
    }
}