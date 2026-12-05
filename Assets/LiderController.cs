using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class LiderController : MonoBehaviour
{
    [Header("Movimento e Voo")]
    public float velocidadeVoo = 14f;
    public float velocidadeChao = 8f;
    public float alturaVoo = 5.5f;
    public float alturaChao = 1.0f;
    public bool estaVoando = true;

    [Header("Visual Exclusivo de Nave por Personagem")]
    public GameObject modeloNaveZumbi;       // Arraste o filho Zumbi_Nave aqui no Inspector
    public GameObject modeloCorpoTerrestre; // Opcional: arraste o visual de chão aqui se separar em filho
    private int liderAtualId = 0;

    [Header("Kit Vale Espelhado (nave e mech carregados sozinhos da pasta Resources/ValeEspelhado)")]
    public GameObject modeloNave;           // Nave alienígena — usada voando, para qualquer líder, se modeloNaveZumbi estiver vazio
    public GameObject modeloMech;           // AirMech — usado no chão, se modeloCorpoTerrestre estiver vazio
    public float escalaNave = 0.6f;         // A nave tem ~5 unidades de largura; 0,6 deixa ela no tamanho do líder
    public float escalaMech = 1.0f;
    public string pastaKitNave = "ValeEspelhado";
    private MeshRenderer meshRaiz;

    // O campo antigo continua valendo: se ele estiver preenchido, ele ganha.
    private GameObject NaveAtiva => modeloNaveZumbi != null ? modeloNaveZumbi : modeloNave;
    private GameObject CorpoAtivo => modeloCorpoTerrestre != null ? modeloCorpoTerrestre : modeloMech;

    [Header("Combate e Vida")]
    public float vidaMaxima = 280f;
    public float vidaAtual = 280f;
    public float danoTiro = 22f;
    public float cadenciaTiro = 0.28f;
    private float cronometroTiro = 0f;

    [Header("Poderes do Líder")]
    public int tipoPoder2 = 0;
    public float cooldownPoder1 = 6f;
    public float cooldownPoder2 = 12f;
    private float timerPoder1 = 0f;
    private float timerPoder2 = 0f;
    private float timerTurbo = 0f;

    [Header("Prefabs e Referências")]
    public GameObject prefabProjetil;
    public Transform pontoDeTiro;

    [Header("Transporte de Tropas (Até 5 Unidades com Peso)")]
    public const int MAX_TROPAS_CARREGADAS = 5;
    public List<TropaController> tropasCarregadas = new List<TropaController>();
    public TropaController tropaCarregada => (tropasCarregadas.Count > 0) ? tropasCarregadas[0] : null;

    private int indiceTropaSelecionada = 0;
    private List<TropaController> tropasSelecionadas = new List<TropaController>();

    private Vector3 direcaoMiraAtual = Vector3.right;

    void Start()
    {
        vidaAtual = vidaMaxima;
        transform.position = new Vector3(transform.position.x, estaVoando ? alturaVoo : alturaChao, transform.position.z);
        direcaoMiraAtual = Vector3.right;
        meshRaiz = GetComponent<MeshRenderer>();
        CarregarVisuaisDoKit();
        AtualizarVisibilidadeVisualNave();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    // Liga o kit Vale Espelhado sem precisar arrastar nada no Inspector:
    // se os campos de nave/mech estiverem vazios, instancia a nave alienígena
    // e o AirMech de Assets/Resources/ValeEspelhado/ como filhos do líder.
    // Se o kit não estiver importado, nada muda: o líder continua sendo a esfera.
    private void CarregarVisuaisDoKit()
    {
        if (modeloNave == null && modeloNaveZumbi == null)
            modeloNave = CriarFilhoDoKit("AlienAbductionShip", "Nave_Alienigena", escalaNave);
        if (modeloMech == null && modeloCorpoTerrestre == null)
            modeloMech = CriarFilhoDoKit("AirMech", "Corpo_Mech", escalaMech);
    }

    private GameObject CriarFilhoDoKit(string nomeModelo, string nomeFilho, float escalaDesejada)
    {
        GameObject modelo = Resources.Load<GameObject>(pastaKitNave + "/" + nomeModelo);
        if (modelo == null)
        {
            Debug.LogWarning("[Vale Espelhado] Modelo " + nomeModelo + " não encontrado em Resources/" + pastaKitNave + ".");
            return null;
        }

        GameObject filho = Instantiate(modelo, transform);
        filho.name = nomeFilho;
        filho.transform.localPosition = Vector3.zero;
        filho.transform.localRotation = Quaternion.identity;
        // O Lider_Jogador tem escala (1,5; 0,7; 1,5) na cena, que achataria o
        // modelo filho. Compensa por eixo para o modelo ficar no tamanho certo.
        Vector3 escalaPai = transform.localScale;
        filho.transform.localScale = new Vector3(
            escalaDesejada / (Mathf.Approximately(escalaPai.x, 0f) ? 1f : escalaPai.x),
            escalaDesejada / (Mathf.Approximately(escalaPai.y, 0f) ? 1f : escalaPai.y),
            escalaDesejada / (Mathf.Approximately(escalaPai.z, 0f) ? 1f : escalaPai.z));
        filho.SetActive(false);
        return filho;
    }

    public void AplicarDadosDoPerfil(DadosLider dadosLider, DadosSkin dadosSkin, Material matJogador)
    {
        if (dadosLider != null)
        {
            liderAtualId = dadosLider.id;
            velocidadeVoo = dadosLider.velocidadeVoo;
            velocidadeChao = dadosLider.velocidadeVoo * 0.62f;
            vidaMaxima = dadosLider.vidaMaxima;
            vidaAtual = vidaMaxima;
            danoTiro = dadosLider.danoTiro;
            tipoPoder2 = dadosLider.tipoPoder2;
        }

        // Aplica o material/cor do jogador apenas na malha raiz (sem sobrescrever a textura da Zumbi_Nave)
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null)
        {
            if (matJogador != null) mr.material = matJogador;
            if (dadosSkin != null && dadosSkin.id > 0) mr.material.color = dadosSkin.corSkin;
        }

        AtualizarVisibilidadeVisualNave();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    private void AtualizarVisibilidadeVisualNave()
    {
        // Antes a nave só aparecia para o líder zumbi (id 1). Agora ela aparece
        // para qualquer líder quando estiver voando, e o mech aparece no chão.
        // Sem modelo carregado, a esfera da raiz continua sendo o visual.
        GameObject nave = NaveAtiva;
        GameObject corpo = CorpoAtivo;
        bool mostrarNave = estaVoando && nave != null;
        bool mostrarCorpo = !mostrarNave && corpo != null;

        if (nave != null && nave.activeSelf != mostrarNave)
            nave.SetActive(mostrarNave);
        if (corpo != null && corpo.activeSelf != mostrarCorpo)
            corpo.SetActive(mostrarCorpo);

        if (meshRaiz == null)
            meshRaiz = GetComponent<MeshRenderer>();
        if (meshRaiz != null)
            meshRaiz.enabled = !(mostrarNave || mostrarCorpo);
    }

    void Update()
    {
        AtualizarVisibilidadeVisualNave();

        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        tropasCarregadas.RemoveAll(t => t == null);

        if (cronometroTiro > 0f) cronometroTiro -= Time.deltaTime;
        if (timerPoder1 > 0f) timerPoder1 -= Time.deltaTime;
        if (timerPoder2 > 0f) timerPoder2 -= Time.deltaTime;
        if (timerTurbo > 0f) timerTurbo -= Time.deltaTime;

        ProcessarMovimentoEVoo();
        ProcessarMiraEDisparo();
        ProcessarGestaoDeTropasEBases();
    }

    private void ProcessarMovimentoEVoo()
    {
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
        {
            // Só pousa se não estiver carregando tropas na nave
            if (tropasCarregadas.Count == 0)
            {
                estaVoando = !estaVoando;
                AtualizarVisibilidadeVisualNave();
                OndaVisual.CriarOnda(transform.position, Color.cyan, 3.5f, 0.3f);
            }
        }

        float moveX = 0f;
        float moveZ = 0f;
        if (Input.GetKey(KeyCode.A)) moveX -= 1f;
        if (Input.GetKey(KeyCode.D)) moveX += 1f;
        if (Input.GetKey(KeyCode.W)) moveZ += 1f;
        if (Input.GetKey(KeyCode.S)) moveZ -= 1f;

        if (Mathf.Abs(moveX) < 0.01f && Mathf.Abs(moveZ) < 0.01f)
        {
            moveX = Input.GetAxis("Horizontal");
            moveZ = Input.GetAxis("Vertical");
        }

        Vector3 direcaoMov = new Vector3(moveX, 0f, moveZ);
        if (direcaoMov.magnitude > 1f) direcaoMov.Normalize();

        float velAtual = estaVoando ? velocidadeVoo : velocidadeChao;

        // Reduz a velocidade proporcionalmente ao peso das tropas carregadas (-8% por tropa, até -40% com 5 tropas)
        if (tropasCarregadas.Count > 0)
        {
            float fatorPeso = 1f - (tropasCarregadas.Count * 0.08f);
            velAtual *= Mathf.Max(0.55f, fatorPeso);
        }

        if (timerTurbo > 0f) velAtual *= 1.45f;

        Vector3 novaPos = transform.position + direcaoMov * velAtual * Time.deltaTime;
        float alvoY = estaVoando ? alturaVoo : alturaChao;
        novaPos.y = Mathf.Lerp(transform.position.y, alvoY, Time.deltaTime * 10f);

        // Limites sincronizados com o tamanho do mapa configurado no GameManager
        float limX = (GameManager.Instance != null) ? (GameManager.Instance.tamanhoMundoMapa.x * 0.5f) - 2f : 58f;
        float limZ = (GameManager.Instance != null) ? (GameManager.Instance.tamanhoMundoMapa.y * 0.5f) - 2f : 40f;

        novaPos.x = Mathf.Clamp(novaPos.x, -limX, limX);
        novaPos.z = Mathf.Clamp(novaPos.z, -limZ, limZ);
        transform.position = novaPos;
    }

    private Vector2 LerSegundoAnalogicoExclusivo()
    {
        try
        {
            Type gamepadType = Type.GetType("UnityEngine.InputSystem.Gamepad, Unity.InputSystem");
            if (gamepadType != null)
            {
                PropertyInfo currentProp = gamepadType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
                object gamepadObj = currentProp?.GetValue(null);
                if (gamepadObj != null)
                {
                    PropertyInfo rightStickProp = gamepadType.GetProperty("rightStick");
                    object rightStickObj = rightStickProp?.GetValue(gamepadObj);
                    if (rightStickObj != null)
                    {
                        MethodInfo readValueMethod = rightStickObj.GetType().GetMethod("ReadValue", Type.EmptyTypes);
                        if (readValueMethod != null)
                        {
                            Vector2 val = (Vector2)readValueMethod.Invoke(rightStickObj, null);
                            if (val.magnitude > 0.25f)
                                return val;
                        }
                    }
                }
            }
        }
        catch { }

        return Vector2.zero;
    }

    private Vector3 ObterDirecaoPeloMouse()
    {
        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null) return direcaoMiraAtual;

        Ray raio = cam.ScreenPointToRay(Input.mousePosition);
        Plane planoAlvo = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));

        if (planoAlvo.Raycast(raio, out float distancia))
        {
            Vector3 pontoNoMundo = raio.GetPoint(distancia);
            Vector3 dir = new Vector3(pontoNoMundo.x - transform.position.x, 0f, pontoNoMundo.z - transform.position.z);
            if (dir.sqrMagnitude > 0.01f)
                return dir.normalized;
        }
        return direcaoMiraAtual;
    }

    private void ProcessarMiraEDisparo()
    {
        Vector2 stickDireito = LerSegundoAnalogicoExclusivo();
        bool atirandoComStickDireito = (stickDireito.magnitude > 0.25f);

        bool clicandoMouse = Input.GetMouseButton(0);
        bool apertandoTeclaTiro = Input.GetKey(KeyCode.J) || Input.GetKey(KeyCode.JoystickButton2);

        if (atirandoComStickDireito)
        {
            direcaoMiraAtual = new Vector3(stickDireito.x, 0f, stickDireito.y).normalized;
        }
        else
        {
            direcaoMiraAtual = ObterDirecaoPeloMouse();
        }

        if (direcaoMiraAtual.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(direcaoMiraAtual, Vector3.up);
        }

        bool querAtirar = atirandoComStickDireito || clicandoMouse || apertandoTeclaTiro;

        if (querAtirar && cronometroTiro <= 0f)
        {
            cronometroTiro = cadenciaTiro;
            DispararProjetil(direcaoMiraAtual, danoTiro);
        }

        // Poder 1 (Tecla R ou Botão B do Controle)
        if ((Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton1)) && timerPoder1 <= 0f)
        {
            timerPoder1 = cooldownPoder1;
            UsarPoder1TiroTriplo();
        }

        // Poder 2 (Tecla T ou Botão Y do Controle)
        if ((Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.JoystickButton3)) && timerPoder2 <= 0f)
        {
            timerPoder2 = cooldownPoder2;
            UsarPoder2Especial();
        }
    }

    private void DispararProjetil(Vector3 dir, float danoProj)
    {
        Vector3 dirPlana = new Vector3(dir.x, 0f, dir.z).normalized;
        if (dirPlana.sqrMagnitude < 0.01f) dirPlana = direcaoMiraAtual;

        Vector3 origem;
        if (pontoDeTiro != null)
        {
            // Quando o ponto de tiro estiver preenchido no Inspector, o tiro
            // sai dele (ele já é a boca do canhão, então sem deslocamento extra).
            origem = pontoDeTiro.position;
        }
        else
        {
            float alturaTiro = estaVoando ? alturaVoo : 0.8f;
            origem = new Vector3(transform.position.x, alturaTiro, transform.position.z) + dirPlana * 1.1f;
        }

        if (prefabProjetil != null)
        {
            GameObject proj = Instantiate(prefabProjetil, origem, Quaternion.LookRotation(dirPlana));
            Projetil p = proj.GetComponent<Projetil>();
            if (p != null)
            {
                p.dono = BaseController.Dono.Jogador;
                p.dano = danoProj;
                p.direcao = dirPlana;
                p.tiroAereo = estaVoando;
            }
        }
        else
        {
            GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(esfera.GetComponent<Collider>());
            esfera.transform.position = origem;
            esfera.transform.localScale = Vector3.one * 0.35f;
            MeshRenderer mr = esfera.GetComponent<MeshRenderer>();
            if (mr != null) mr.material.color = estaVoando ? Color.cyan : Color.yellow;

            Projetil p = esfera.AddComponent<Projetil>();
            p.dono = BaseController.Dono.Jogador;
            p.dano = danoProj;
            p.direcao = dirPlana;
            p.tiroAereo = estaVoando;
        }
    }

    private void UsarPoder1TiroTriplo()
    {
        Vector3 dirCentral = direcaoMiraAtual.sqrMagnitude > 0.01f ? direcaoMiraAtual : transform.forward;
        Vector3 dirEsq = Quaternion.Euler(0f, -18f, 0f) * dirCentral;
        Vector3 dirDir = Quaternion.Euler(0f, 18f, 0f) * dirCentral;

        DispararProjetil(dirCentral, danoTiro * 1.3f);
        DispararProjetil(dirEsq, danoTiro * 1.2f);
        DispararProjetil(dirDir, danoTiro * 1.2f);

        OndaVisual.CriarOnda(transform.position, Color.yellow, 4.5f, 0.35f);
    }

    private void UsarPoder2Especial()
    {
        if (tipoPoder2 == 0)
        {
            timerTurbo = 5f;
            vidaAtual = Mathf.Min(vidaMaxima, vidaAtual + vidaMaxima * 0.30f);
            OndaVisual.CriarOnda(transform.position, Color.green, 6.5f, 0.5f);
        }
        else if (tipoPoder2 == 1)
        {
            vidaAtual = Mathf.Min(vidaMaxima, vidaAtual + vidaMaxima * 0.25f);
            OndaVisual.CriarOnda(transform.position, new Color(0.3f, 1f, 0.2f), 9f, 0.6f);

            foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
            {
                if (t == null) continue;
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
                if (d <= 8.5f)
                {
                    if (!estaVoando && t.dono == BaseController.Dono.Inimigo)
                        t.ReceberDano(danoTiro * 2.5f);
                    else if (t.dono == BaseController.Dono.Jogador)
                        t.vidaAtual = Mathf.Min(t.vidaMaxima, t.vidaAtual + 45f);
                }
            }
        }
        else
        {
            vidaAtual = Mathf.Min(vidaMaxima, vidaAtual + vidaMaxima * 0.40f);
            OndaVisual.CriarOnda(transform.position, Color.cyan, 8f, 0.5f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                DispararProjetil(dir, danoTiro * 1.1f);
            }
        }
    }

    private void ProcessarGestaoDeTropasEBases()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.mouseScrollDelta.y < -0.1f)
            indiceTropaSelecionada = (indiceTropaSelecionada + 1) % 5;
        else if (Input.mouseScrollDelta.y > 0.1f)
            indiceTropaSelecionada = (indiceTropaSelecionada + 4) % 5;

        if (Input.GetKeyDown(KeyCode.Alpha4)) { indiceTropaSelecionada = 0; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha5)) { indiceTropaSelecionada = 1; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha6)) { indiceTropaSelecionada = 2; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha7)) { indiceTropaSelecionada = 3; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha8)) { indiceTropaSelecionada = 4; ComprarTropaAtual(); }

        if (Input.GetKeyDown(KeyCode.Z))
            ComprarTropaAtual();

        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton5))
            PegarOuSoltarTropa();

        if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton4))
            SelecionarTropasProximas();

        if (Input.GetKeyDown(KeyCode.Alpha1)) DarOrdemTropas(TropaController.OrdemTropa.Avancar);
        if (Input.GetKeyDown(KeyCode.Alpha2)) DarOrdemTropas(TropaController.OrdemTropa.Seguir);
        if (Input.GetKeyDown(KeyCode.Alpha3)) DarOrdemTropas(TropaController.OrdemTropa.Defender);

        if (Input.GetKeyDown(KeyCode.E))
            EvoluirBaseProxima();
    }

    public void ComprarTropaAtual()
    {
        if (PerfilManager.Instance == null || GameManager.Instance == null) return;

        DadosTropaCatalogo tropaEscolhida = PerfilManager.Instance.ObterTropaNoSlot(indiceTropaSelecionada);
        if (tropaEscolhida == null) return;

        BaseController baseCentralJog = ObterBaseCentralJogador();
        if (baseCentralJog != null)
            baseCentralJog.EncomendarConstrucaoTropa(tropaEscolhida);
    }

    private BaseController ObterBaseCentralJogador()
    {
        if (GameManager.Instance == null || GameManager.Instance.todasAsBases == null) return null;
        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b != null && b.ehBaseCentral && b.dono == BaseController.Dono.Jogador)
                return b;
        }
        return null;
    }

    public void PegarOuSoltarTropa()
    {
        if (!estaVoando) return;

        BaseController baseCentralJog = ObterBaseCentralJogador();
        bool estaPertoDaBaseCentral = false;
        if (baseCentralJog != null)
        {
            float distBase = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(baseCentralJog.transform.position.x, baseCentralJog.transform.position.z));
            estaPertoDaBaseCentral = (distBase <= 7.5f);
        }

        if (estaPertoDaBaseCentral && baseCentralJog.tropasProntasNaBase.Count > 0 && tropasCarregadas.Count < MAX_TROPAS_CARREGADAS)
        {
            TropaController retirada = baseCentralJog.RetirarTropaProntaDaBase();
            if (retirada != null)
            {
                EmbarcarTropaNaNave(retirada);
                return;
            }
        }

        if (tropasCarregadas.Count > 0)
        {
            DesembarcarTodasAsTropas();
            return;
        }

        float menorDist = 5.5f;
        TropaController maisProxima = null;
        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.dono != BaseController.Dono.Jogador || t.sendoCarregada) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d < menorDist)
            {
                menorDist = d;
                maisProxima = t;
            }
        }

        if (maisProxima != null && tropasCarregadas.Count < MAX_TROPAS_CARREGADAS)
        {
            EmbarcarTropaNaNave(maisProxima);
        }
    }

    private void EmbarcarTropaNaNave(TropaController tropa)
    {
        if (tropa == null || tropasCarregadas.Count >= MAX_TROPAS_CARREGADAS) return;

        tropa.sendoCarregada = true;
        tropa.transform.SetParent(transform);
        tropasCarregadas.Add(tropa);
        ReorganizarPosicoesTropasCarregadas();
        OndaVisual.CriarOnda(transform.position, Color.cyan, 2.8f, 0.25f);
    }

    private void ReorganizarPosicoesTropasCarregadas()
    {
        Vector3[] slotsCarga = new Vector3[]
        {
            new Vector3( 0.0f, -1.2f,  0.0f),
            new Vector3(-0.9f, -1.3f, -0.5f),
            new Vector3( 0.9f, -1.3f, -0.5f),
            new Vector3(-0.9f, -1.3f,  0.5f),
            new Vector3( 0.9f, -1.3f,  0.5f)
        };

        for (int i = 0; i < tropasCarregadas.Count; i++)
        {
            if (tropasCarregadas[i] != null)
                tropasCarregadas[i].transform.localPosition = slotsCarga[i % slotsCarga.Length];
        }
    }

    private void DesembarcarTodasAsTropas()
    {
        Vector3[] offsetsPouso = new Vector3[]
        {
            new Vector3( 0.0f, 0f,  0.0f),
            new Vector3(-1.6f, 0f,  1.2f),
            new Vector3( 1.6f, 0f,  1.2f),
            new Vector3(-1.6f, 0f, -1.2f),
            new Vector3( 1.6f, 0f, -1.2f)
        };

        for (int i = 0; i < tropasCarregadas.Count; i++)
        {
            TropaController t = tropasCarregadas[i];
            if (t == null) continue;

            t.transform.SetParent(null);
            Vector3 posPouso = new Vector3(transform.position.x, 0.5f, transform.position.z) + offsetsPouso[i % offsetsPouso.Length];
            t.transform.position = posPouso;
            t.sendoCarregada = false;

            if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
                t.ordemAtual = TropaController.OrdemTropa.Defender;
        }

        OndaVisual.CriarOnda(new Vector3(transform.position.x, 0.4f, transform.position.z), Color.green, 4.5f, 0.35f);
        tropasCarregadas.Clear();
    }

    private void SelecionarTropasProximas()
    {
        tropasSelecionadas.Clear();
        OndaVisual.CriarOnda(new Vector3(transform.position.x, 0.3f, transform.position.z), Color.cyan, 9f, 0.4f);

        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.dono != BaseController.Dono.Jogador) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d <= 9f)
                tropasSelecionadas.Add(t);
        }
    }

    private void DarOrdemTropas(TropaController.OrdemTropa novaOrdem)
    {
        tropasSelecionadas.RemoveAll(t => t == null);
        if (tropasSelecionadas.Count == 0)
            SelecionarTropasProximas();

        foreach (TropaController t in tropasSelecionadas)
        {
            if (t != null) t.ordemAtual = novaOrdem;
        }
    }

    private void EvoluirBaseProxima()
    {
        if (GameManager.Instance == null || GameManager.Instance.todasAsBases == null) return;
        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b == null || b.dono != BaseController.Dono.Jogador) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(b.transform.position.x, b.transform.position.z));
            if (d <= 6.5f)
            {
                b.EvoluirBase();
                return;
            }
        }
    }

    public void ReceberDano(float quantia)
    {
        vidaAtual -= quantia;
        if (vidaAtual <= 0f)
        {
            if (tropasCarregadas.Count > 0)
                DesembarcarTodasAsTropas();

            vidaAtual = vidaMaxima;
            estaVoando = true;
            AtualizarVisibilidadeVisualNave();

            float distBaseSpawn = (GameManager.Instance != null) ? (GameManager.Instance.tamanhoMundoMapa.x * 0.5f) * 0.72f : 43f;
            transform.position = (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
                ? new Vector3(0f, alturaVoo, 0f)
                : new Vector3(-distBaseSpawn, alturaVoo, 0f);
            OndaVisual.CriarOnda(transform.position, Color.red, 8f, 0.5f);
        }
    }

    public string ObterNomeTropaAtual()
    {
        if (PerfilManager.Instance == null) return "1.Soldado";
        DadosTropaCatalogo t = PerfilManager.Instance.ObterTropaNoSlot(indiceTropaSelecionada);
        return (indiceTropaSelecionada + 1) + "." + t.nomeCurto;
    }

    public string ObterCooldownPoder1() => (timerPoder1 <= 0f) ? "PRONTO" : (timerPoder1.ToString("F1") + "s");
    public string ObterCooldownPoder2() => (timerPoder2 <= 0f) ? "PRONTO" : (timerPoder2.ToString("F1") + "s");
}