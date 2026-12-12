using UnityEngine;

public class Projetil : MonoBehaviour
{
    public BaseController.Dono dono = BaseController.Dono.Jogador;
    public float dano = 15f;
    public float velocidade = 24f;
    public Vector3 direcao = Vector3.forward;
    public float tempoVida = 3f;
    public bool tiroAereo = false; // true = voando (só acerta naves no ar) | false = solo (acerta chão e bases)

    void Start()
    {
        Destroy(gameObject, tempoVida);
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
        MeshRenderer mr = GetComponentInChildren<MeshRenderer>();
        if (mr != null) mr.material.color = cor;
    }

    void Update()
    {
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
                InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
                if (liderIni != null && liderIni.gameObject.activeInHierarchy)
                {
                    bool iniVoando = liderIni.estaVoando && !liderIni.estaMorto;
                    if (iniVoando)
                    {
                        float dist = Vector2.Distance(posProj2D, new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                        if (dist <= 1.6f)
                        {
                            liderIni.SendMessage("ReceberDano", dano, SendMessageOptions.DontRequireReceiver);
                            Destroy(gameObject);
                            return;
                        }
                    }
                }
            }
            else if (dono == BaseController.Dono.Inimigo)
            {
                LiderController liderJog = FindFirstObjectByType<LiderController>();
                if (liderJog != null && !liderJog.estaMorto && liderJog.estaVoando)
                {
                    float dist = Vector2.Distance(posProj2D, new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                    if (dist <= 1.6f)
                    {
                        liderJog.ReceberDano(dano);
                        Destroy(gameObject);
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

        // Tropas adversárias no chão
        foreach (TropaController tropa in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (tropa == null || tropa.dono == dono || tropa.sendoCarregada) continue;
            float dist = Vector2.Distance(posProj2D, new Vector2(tropa.transform.position.x, tropa.transform.position.z));
            if (dist <= 1.1f)
            {
                tropa.ReceberDano(dano);
                Destroy(gameObject);
                return;
            }
        }

        // Guardas Neutros nas bases neutras
        if (dono != BaseController.Dono.Neutro)
        {
            foreach (GuardaNeutro guarda in FindObjectsByType<GuardaNeutro>(FindObjectsSortMode.None))
            {
                if (guarda == null) continue;
                float dist = Vector2.Distance(posProj2D, new Vector2(guarda.transform.position.x, guarda.transform.position.z));
                if (dist <= 1.25f)
                {
                    guarda.SendMessage("ReceberDano", dano, SendMessageOptions.DontRequireReceiver);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        // Líderes (apenas se estiverem pousados no solo!)
        if (dono == BaseController.Dono.Jogador)
        {
            InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
            if (liderIni != null && liderIni.gameObject.activeInHierarchy)
            {
                bool iniNoChao = !liderIni.estaVoando && !liderIni.estaMorto;
                if (iniNoChao)
                {
                    float dist = Vector2.Distance(posProj2D, new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                    if (dist <= 1.6f)
                    {
                        liderIni.SendMessage("ReceberDano", dano, SendMessageOptions.DontRequireReceiver);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
        }
        else
        {
            LiderController liderJog = FindFirstObjectByType<LiderController>();
            if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
            {
                float dist = Vector2.Distance(posProj2D, new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                if (dist <= 1.6f)
                {
                    liderJog.ReceberDano(dano);
                    Destroy(gameObject);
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
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}