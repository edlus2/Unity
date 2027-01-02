using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Batalha por turnos: atacar, magia, defender, item e fugir.
    // (Sistema provisorio - o Edlu ainda vai definir os detalhes.)
    public partial class JogoQuestForHer
    {
        Inimigo inimigo;
        GameObject inimigoObj;
        readonly List<string> logBatalha = new List<string>();
        bool batalhaOcupada;
        int tipoBatalha;      // 0 comum, 1 arena, 2 subchefe, 3 chefe final,
                              // 4 chefe local de vilarejo (Lote 13)
        int regiaoBatalha;
        int arenaEtapa;       // 0..2 horda, 3 elite
        CasaDados casaBatalha;
        bool mostrandoItensBatalha;
        int turnoBatalha;
        GameObject anelBatalha;
        // Lote 5: batalha em outro local (arena separada, vista de
        // lado), transicao com fade, banner de chefe e dano subindo.
        float transicaoAlpha;
        string bannerChefe = "";
        float bannerTimer;
        readonly List<string> danoTextos = new List<string>();
        readonly List<Vector3> danoPosicoes = new List<Vector3>();
        readonly List<float> danoTempos = new List<float>();
        readonly List<Color> danoCores = new List<Color>();

        void MostrarDanoFlutuante(Vector3 posMundo, string texto, Color cor)
        {
            danoTextos.Add(texto);
            danoPosicoes.Add(posMundo + new Vector3(0f, 4.2f, 0f));
            danoTempos.Add(Time.time);
            danoCores.Add(cor);
        }

        // Lote 8: fundo proprio da arena (ceu/silhuetas do bioma,
        // complementar ao chao do MapaQuest), escudo da defesa, idle
        // dos dois lutadores e barras de HP animadas.
        GameObject fundoArenaObj;
        GameObject escudoDefesaObj;
        bool idleBatalhaRodando;
        // Variantes de fundo carregadas de Resources/FundosBatalha.
        // O primeiro nome de cada bioma tambem e o fallback que MapaQuest
        // carrega ao montar a arena; esta selecao troca apenas a textura.
        static readonly string[][] VariantesFundoBatalha =
        {
            new[] { "Vila", "Vila_02", "Vila_03", "Vila_04", "Vila_05" },
            new[] { "Vulcao", "Vulcao_02", "Vulcao_03", "Vulcao_04", "Vulcao_05" },
            new[] { "Deserto", "Deserto_02", "Deserto_03", "Deserto_04", "Deserto_05" },
            new[] { "Ilhas", "Ilhas_02", "Ilhas_03", "Ilhas_04", "Ilhas_05" },
            new[] { "Floresta", "Floresta_02", "Floresta_03", "Floresta_04", "Floresta_05" },
            new[] { "Gelo", "Gelo_02", "Gelo_03", "Gelo_04", "Gelo_05" },
            new[] { "Sombras", "Sombras_02", "Sombras_03", "Sombras_04", "Sombras_05" }
        };
        const string FundoArenaGuardiaoFloresta = "FundosBatalha/Floresta_Guardiao";
        static readonly string[] FundosArenaChefes =
        {
            "FundosBatalha/Arena_Chefe_SenhorDasBrasas",
            "FundosBatalha/Arena_Chefe_FaraoDasDunas",
            "FundosBatalha/Arena_Chefe_KrakenCapitao",
            FundoArenaGuardiaoFloresta,
            "FundosBatalha/Arena_Chefe_CavaleiroGlacial",
            "FundosBatalha/Arena_Chefe_SoberanoDasSombras"
        };
        static readonly string[] NomesChefesRegiao =
        {
            "Senhor das Brasas", "Faraó das Dunas", "Kraken Capitão",
            "Guardião Silvestre", "Cavaleiro Glacial", "Soberano das Sombras"
        };
        float hpHeroiExibido = -1f;
        float hpInimigoExibido = -1f;
        int frameBarras = -1;

        // Explosao curta de particulas (teto de 12 esferas pequenas,
        // materiais do cache; some encolhendo, sem alpha).
        IEnumerator ExplosaoParticulas(Vector3 pos, Color cor, int qtd, float forca)
        {
            qtd = Mathf.Clamp(qtd, 1, 12);
            var pecas = new List<GameObject>();
            var velocidades = new List<Vector3>();
            for (int i = 0; i < qtd; i++)
            {
                float ang = i * Mathf.PI * 2f / qtd + Random.Range(-0.3f, 0.3f);
                GameObject peca = ModelosQuest.Primitivo(PrimitiveType.Sphere,
                    transform, "ParticulaBatalha", pos,
                    Vector3.one * Random.Range(0.28f, 0.48f), cor, 1.1f);
                pecas.Add(peca);
                velocidades.Add(new Vector3(Mathf.Cos(ang) * forca,
                    Random.Range(2.2f, 4.2f), Mathf.Sin(ang) * forca * 0.45f));
            }
            float tempo = 0f;
            while (tempo < 0.55f)
            {
                tempo += Time.deltaTime;
                for (int i = 0; i < pecas.Count; i++)
                {
                    if (pecas[i] == null) continue;
                    Vector3 v = velocidades[i];
                    v.y -= 9f * Time.deltaTime;
                    velocidades[i] = v;
                    pecas[i].transform.position += v * Time.deltaTime;
                    float escala = Mathf.Max(0.01f,
                        pecas[i].transform.localScale.x - Time.deltaTime * 0.75f);
                    pecas[i].transform.localScale = Vector3.one * escala;
                }
                yield return null;
            }
            foreach (GameObject peca in pecas)
                if (peca != null) Destroy(peca);
        }

        // Brilhos subindo (cura, item, veneno ao contrario pela cor).
        IEnumerator ParticulasSubindo(Vector3 pos, Color cor, int qtd)
        {
            qtd = Mathf.Clamp(qtd, 1, 10);
            var pecas = new List<GameObject>();
            for (int i = 0; i < qtd; i++)
            {
                pecas.Add(ModelosQuest.Primitivo(PrimitiveType.Sphere, transform,
                    "BrilhoBatalha",
                    pos + new Vector3(Random.Range(-1.3f, 1.3f),
                                      Random.Range(0.2f, 1.4f),
                                      Random.Range(-0.5f, 0.5f)),
                    Vector3.one * Random.Range(0.24f, 0.42f), cor, 1.2f));
            }
            float tempo = 0f;
            while (tempo < 0.65f)
            {
                tempo += Time.deltaTime;
                foreach (GameObject peca in pecas)
                {
                    if (peca == null) continue;
                    peca.transform.position += Vector3.up * 3.2f * Time.deltaTime;
                    float escala = Mathf.Max(0.01f,
                        peca.transform.localScale.x - Time.deltaTime * 0.45f);
                    peca.transform.localScale = Vector3.one * escala;
                }
                yield return null;
            }
            foreach (GameObject peca in pecas)
                if (peca != null) Destroy(peca);
        }

        // Flash de impacto: troca os materiais por um brilhante e
        // devolve os originais (funciona no provisorio e no FBX).
        IEnumerator FlashObjeto(GameObject obj, Color cor, float duracao)
        {
            if (obj == null) yield break;
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            var originais = new List<Material>();
            foreach (Renderer r in renderers) originais.Add(r.sharedMaterial);
            Material flash = ModelosQuest.Mat(cor, 1.0f);
            if (flash != null)
                foreach (Renderer r in renderers)
                    if (r != null) r.sharedMaterial = flash;
            yield return new WaitForSeconds(duracao);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].sharedMaterial = originais[i];
        }

        // Arco de golpe em tres laminas rapidas girando.
        IEnumerator MostrarArco(Vector3 pos, Color cor, float escala)
        {
            for (int i = 0; i < 3; i++)
            {
                GameObject arco = ModelosQuest.Primitivo(PrimitiveType.Cube,
                    transform, "ArcoGolpe", pos,
                    new Vector3(0.20f, 4.4f * escala, 0.20f), cor, 1.2f,
                    new Vector3(0f, 0f, 62f - i * 38f));
                yield return new WaitForSeconds(0.07f);
                if (arco != null) Destroy(arco);
            }
        }

        // Tremida com decaimento + empurrao, voltando ao lugar.
        IEnumerator TremidaObjeto(Transform alvo, Vector3 posBase,
                                  float amplitude, float empurraoX, float duracao)
        {
            float tempo = 0f;
            while (tempo < duracao && alvo != null)
            {
                tempo += Time.deltaTime;
                float frac = Mathf.Clamp01(tempo / duracao);
                float amp = amplitude * (1f - frac);
                alvo.position = posBase + new Vector3(
                    empurraoX * Mathf.Sin(frac * Mathf.PI) +
                        Random.Range(-amp, amp),
                    Random.Range(-amp, amp) * 0.5f,
                    Random.Range(-amp, amp));
                yield return null;
            }
            if (alvo != null) alvo.position = posBase;
        }

        // Idle: heroi respira, monstro balanca/pula conforme o tipo
        // (voador flutua mais, slime/aquatico quica). So mexe quando
        // ninguem esta no meio de um golpe (batalhaOcupada).
        IEnumerator IdleBatalhaRotina()
        {
            idleBatalhaRodando = true;
            while (tela == Tela.Batalha && inimigoObj != null)
            {
                if (!batalhaOcupada && inimigo != null)
                {
                    float t = Time.time;
                    float amp = inimigo.def.forma == 2 ? 0.42f :
                                inimigo.def.forma == 5 ? 0.30f : 0.14f;
                    float vel = inimigo.def.forma == 5 ? 5.2f : 3.4f;
                    Vector3 pos = PosInimigoArena;
                    pos.y += Mathf.Abs(Mathf.Sin(t * vel)) * amp;
                    inimigoObj.transform.position = pos;
                    float respira = 1.70f + Mathf.Sin(t * vel) * 0.045f;
                    inimigoObj.transform.localScale = new Vector3(
                        1.70f / (respira / 1.70f), respira, 1.70f);
                    Vector3 posHeroi = PosHeroiArena;
                    posHeroi.y += Mathf.Abs(Mathf.Sin(t * 3.0f)) * 0.10f;
                    if (heroiT != null) heroiT.position = posHeroi;
                }
                yield return null;
            }
            idleBatalhaRodando = false;
        }

        // Entrada do monstro: nasce pequeno, passa do tamanho e assenta.
        IEnumerator EntradaInimigoRotina(GameObject obj)
        {
            float tempo = 0f;
            while (tempo < 0.42f && obj != null)
            {
                tempo += Time.deltaTime;
                float frac = Mathf.Clamp01(tempo / 0.42f);
                float escala = 1.70f * (0.15f + 1.05f * Mathf.Sin(frac * Mathf.PI * 0.62f));
                obj.transform.localScale = Vector3.one * escala;
                yield return null;
            }
            if (obj != null && !batalhaOcupada)
                obj.transform.localScale = Vector3.one * 1.70f;
        }

        // Fundo da arena por bioma (Lote 8): faixas de ceu, sol/lua,
        // nuvens e silhuetas da regiao atras dos lutadores (z alto;
        // a camera da batalha olha para +Z). Complementa o chao e os
        // cones do MapaQuest.CriarArenaBatalha. Teto ~34 objetos.
        void CriarFundoArenaBatalha(int regiao)
        {
            DestruirFundoArenaBatalha();
            fundoArenaObj = new GameObject("FundoArenaBatalha");
            fundoArenaObj.transform.SetParent(transform, false);
            fundoArenaObj.transform.position = MapaQuest.CentroArenaBatalha;
            Transform t = fundoArenaObj.transform;
            Color[] ceuTopo = { new Color(0.35f, 0.62f, 0.95f),
                new Color(0.42f, 0.20f, 0.22f), new Color(0.55f, 0.78f, 0.98f),
                new Color(0.30f, 0.55f, 0.90f), new Color(0.45f, 0.78f, 0.92f),
                new Color(0.62f, 0.80f, 0.98f), new Color(0.13f, 0.10f, 0.28f) };
            Color[] ceuBaixo = { new Color(0.82f, 0.92f, 0.98f),
                new Color(0.98f, 0.55f, 0.28f), new Color(0.98f, 0.88f, 0.65f),
                new Color(0.80f, 0.92f, 0.98f), new Color(0.85f, 0.96f, 0.88f),
                new Color(0.92f, 0.96f, 1.00f), new Color(0.38f, 0.24f, 0.55f) };
            int r = Mathf.Clamp(regiao, 0, 6);
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CeuTopo",
                new Vector3(0f, 28f, 46f), new Vector3(150f, 36f, 1f),
                ceuTopo[r], 0.55f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CeuBaixo",
                new Vector3(0f, 7f, 45f), new Vector3(150f, 16f, 1f),
                ceuBaixo[r], 0.55f);
            // Sol (ou lua roxa nas Sombras) como disco deitado p/ camera.
            bool noite = r == 6;
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "SolLua",
                new Vector3(noite ? 16f : -17f, 21f, 43f),
                new Vector3(7f, 0.6f, 7f),
                noite ? new Color(0.88f, 0.80f, 1.00f)
                      : new Color(1.00f, 0.88f, 0.45f),
                1.15f, new Vector3(90f, 0f, 0f));
            if (noite)
                for (int i = 0; i < 8; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Estrela" + i,
                        new Vector3(-30f + i * 8.5f, 24f + (i % 3) * 4f, 43f),
                        Vector3.one * 0.55f, Color.white, 1.3f);
            else
                for (int i = 0; i < 4; i++)
                {
                    float x = -28f + i * 18f;
                    Color nuvem = Color.Lerp(Color.white, ceuBaixo[r], 0.35f);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Nuvem" + i,
                        new Vector3(x, 23f + (i % 2) * 4f, 42f),
                        new Vector3(9f, 2.4f, 2f), nuvem, 0.5f);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "NuvemTopo" + i,
                        new Vector3(x + 2.5f, 24.6f + (i % 2) * 4f, 42f),
                        new Vector3(5.5f, 2.2f, 2f), nuvem, 0.5f);
                }
            Color silhueta = Color.Lerp(Catalogo.CoresRegiao[r], Color.black,
                                        noite ? 0.45f : 0.30f);
            Color silhuetaClara = Color.Lerp(Catalogo.CoresRegiao[r],
                                             Color.white, 0.18f);
            if (r == 1) // Vulcao: cone grande com lava escorrendo
            {
                ModelosQuest.Cone(t, "VulcaoFundo", new Vector3(-4f, 0f, 34f),
                    17f, 24f, silhueta, 11, 0.15f);
                ModelosQuest.Cone(t, "LavaTopo", new Vector3(-4f, 21.5f, 34f),
                    4.2f, 3.2f, new Color(0.98f, 0.45f, 0.10f), 10, 1.2f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "RioLava",
                    new Vector3(-1f, 10f, 27.5f), new Vector3(2.2f, 17f, 0.8f),
                    new Color(0.98f, 0.50f, 0.12f), 1.1f, new Vector3(0f, 0f, 13f));
                ModelosQuest.Cone(t, "MonteLado", new Vector3(24f, 0f, 36f),
                    11f, 14f, silhuetaClara, 9);
                ModelosQuest.Cone(t, "MonteLado2", new Vector3(-27f, 0f, 37f),
                    9f, 11f, silhuetaClara, 9);
            }
            else if (r == 2) // Deserto: dunas, piramide e cactos
            {
                for (int i = 0; i < 3; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Duna" + i,
                        new Vector3(-26f + i * 25f, -2.5f, 36f),
                        new Vector3(34f, 11f, 10f), silhuetaClara, 0.12f);
                ModelosQuest.Cone(t, "Piramide", new Vector3(13f, 0f, 38f),
                    13f, 17f, silhueta, 4).transform.localRotation =
                    Quaternion.Euler(0f, 45f, 0f);
                for (int i = 0; i < 3; i++)
                {
                    float x = -20f + i * 17f;
                    Color cacto = new Color(0.30f, 0.58f, 0.32f);
                    ModelosQuest.Primitivo(PrimitiveType.Capsule, t, "CactoFundo" + i,
                        new Vector3(x, 3.4f, 27f), new Vector3(1.5f, 3.2f, 1.5f), cacto);
                    ModelosQuest.Primitivo(PrimitiveType.Capsule, t, "CactoBraco" + i,
                        new Vector3(x + 1.5f, 4.4f, 27f), new Vector3(0.9f, 1.6f, 0.9f), cacto);
                }
            }
            else if (r == 3) // Ilhas: mar, ilha com palmeiras e farol
            {
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "MarFundo",
                    new Vector3(0f, 2.2f, 38f), new Vector3(150f, 5f, 1f),
                    new Color(0.16f, 0.50f, 0.85f), 0.45f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "IlhaFundo",
                    new Vector3(-14f, 1.5f, 35f), new Vector3(30f, 7f, 9f),
                    new Color(0.92f, 0.82f, 0.58f), 0.15f);
                for (int i = 0; i < 3; i++)
                {
                    float x = -21f + i * 7f;
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Palmeira" + i,
                        new Vector3(x, 7f, 34f), new Vector3(0.8f, 6f, 0.8f),
                        new Color(0.48f, 0.36f, 0.22f), 0f, new Vector3(0f, 0f, 9f));
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "PalmeiraCopa" + i,
                        new Vector3(x + 1.2f, 10.6f, 34f), new Vector3(6.5f, 2.2f, 4f),
                        new Color(0.28f, 0.68f, 0.34f), 0.15f);
                }
                ModelosQuest.Torre(t, new Vector3(19f, 0f, 36f),
                    new Color(0.94f, 0.92f, 0.88f), new Color(0.88f, 0.30f, 0.26f),
                    15f, 2.6f);
            }
            else if (r == 4 || r == 0) // Floresta/vilarejo: arvores e casas
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = -33f + i * 11f;
                    ModelosQuest.Arvore(t, new Vector3(x, 0f, 31f + (i % 2) * 5f),
                        2.6f + (i % 3) * 0.7f,
                        Color.Lerp(silhuetaClara, new Color(0.22f, 0.58f, 0.28f), 0.6f),
                        i % 2 == 0);
                }
                if (r == 0)
                {
                    ModelosQuest.Casa(t, new Vector3(-16f, 0f, 27f), 0f,
                        new Color(0.94f, 0.88f, 0.76f), new Color(0.55f, 0.32f, 0.20f), 2.2f);
                    ModelosQuest.Casa(t, new Vector3(17f, 0f, 28f), 0f,
                        new Color(0.92f, 0.86f, 0.72f), new Color(0.45f, 0.26f, 0.16f), 1.9f);
                }
            }
            else if (r == 5) // Gelo: montanhas nevadas e pinheiros
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = -25f + i * 25f;
                    float alt = 17f + (i % 2) * 6f;
                    ModelosQuest.Cone(t, "MontanhaGelo" + i, new Vector3(x, 0f, 37f),
                        14f, alt, silhuetaClara, 9, 0.18f);
                    ModelosQuest.Cone(t, "NeveTopo" + i, new Vector3(x, alt * 0.72f, 37f),
                        4.6f, alt * 0.30f, Color.white, 9, 0.45f);
                }
                for (int i = 0; i < 5; i++)
                    ModelosQuest.Arvore(t, new Vector3(-28f + i * 14f, 0f, 28f),
                        1.9f, new Color(0.30f, 0.55f, 0.55f), true);
            }
            else // Sombras: castelo escuro e torres com janela roxa
            {
                ModelosQuest.Castelo(t, new Vector3(0f, 0f, 38f), 0f,
                    silhueta, Color.Lerp(silhueta, new Color(0.45f, 0.25f, 0.75f), 0.5f),
                    2.6f);
                for (int i = 0; i < 4; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "JanelaRoxa" + i,
                        new Vector3(-9f + i * 6f, 7f + (i % 2) * 5f, 30.5f),
                        new Vector3(1.4f, 2.2f, 0.5f),
                        new Color(0.72f, 0.38f, 1.00f), 1.2f);
                for (int lado = -1; lado <= 1; lado += 2)
                    ModelosQuest.Cone(t, lado < 0 ? "MonteSombraE" : "MonteSombraD",
                        new Vector3(28f * lado, 0f, 37f), 10f, 15f, silhueta, 8, 0.2f);
            }
        }

        void DestruirFundoArenaBatalha()
        {
            if (fundoArenaObj != null) Destroy(fundoArenaObj);
            fundoArenaObj = null;
            if (escudoDefesaObj != null) Destroy(escudoDefesaObj);
            escudoDefesaObj = null;
        }

        static Vector3 PosHeroiArena
        {
            get { return MapaQuest.CentroArenaBatalha + new Vector3(-6.4f, 0f, 0f); }
        }

        static Vector3 PosInimigoArena
        {
            get { return MapaQuest.CentroArenaBatalha + new Vector3(6.4f, 0f, 0f); }
        }

        void AdicionarLog(string texto)
        {
            logBatalha.Add(texto);
            while (logBatalha.Count > 30) logBatalha.RemoveAt(0);
        }

        void PrepararBatalha(CasaDados casa, int tipo, Inimigo novoInimigo, string intro)
        {
            // Segunda confirmacao durante o fade de entrada nao
            // pode disparar outra transicao por cima desta.
            if (batalhaOcupada) return;
            save.Normalizar(); // listas do save sempre no tamanho certo
            RemoverViajanteVisual();
            casaBatalha = casa;
            tipoBatalha = Mathf.Clamp(tipo, 0, 4);
            regiaoBatalha = Mathf.Clamp(casa.regiao, 0, 6);
            turnoBatalha = 0;
            hpHeroiExibido = -1f;
            hpInimigoExibido = -1f;
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            logBatalha.Clear();
            StartCoroutine(TransicaoParaBatalha(novoInimigo, intro));
        }

        // Troca somente a textura do painel ja criado por MapaQuest: assim
        // o tamanho/camera, shader, ausencia de collider e ciclo de vida do
        // material continuam sob o mesmo dono. Se a variante faltar, mantem
        // a imagem-base do bioma sem alterar a arena.
        void AplicarVarianteFundoArena(int regiao, Inimigo novoInimigo)
        {
            Transform painel = mapa.transform.Find("ArenaBatalha/ImagemFundoBatalha");
            if (painel == null) return;
            Renderer renderizador = painel.GetComponent<Renderer>();
            if (renderizador == null || renderizador.sharedMaterial == null) return;

            Texture2D textura = null;
            if (novoInimigo != null && novoInimigo.def != null &&
                (tipoBatalha == 2 || tipoBatalha == 3))
            {
                string nomeChefe = novoInimigo.def.nome;
                for (int i = 0; i < NomesChefesRegiao.Length; i++)
                {
                    if (nomeChefe != NomesChefesRegiao[i]) continue;
                    textura = Resources.Load<Texture2D>(FundosArenaChefes[i]);
                    break;
                }
            }

            if (textura == null && regiao >= 0 && regiao < VariantesFundoBatalha.Length)
            {
                string[] variantes = VariantesFundoBatalha[regiao];
                if (variantes != null && variantes.Length > 0)
                {
                    int sementeVisual = casaBatalha != null ? casaBatalha.id : regiao;
                    int inicio = Mathf.Abs(sementeVisual % variantes.Length);
                    for (int i = 0; i < variantes.Length; i++)
                    {
                        string nome = variantes[(inicio + i) % variantes.Length];
                        textura = Resources.Load<Texture2D>("FundosBatalha/" + nome);
                        if (textura != null) break;
                    }
                }
            }

            if (textura == null) return;
            Material material = renderizador.sharedMaterial;
            material.mainTexture = textura;
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", textura);
        }

        // Caiu em casa de batalha: fade e vai para outro local, a
        // arena separada com o chao/fundo do bioma (pedido dele).
        IEnumerator TransicaoParaBatalha(Inimigo novoInimigo, string intro)
        {
            sons.Tocar("golpe");
            float tempo = 0f;
            while (tempo < 0.38f)
            {
                tempo += Time.deltaTime;
                transicaoAlpha = Mathf.Clamp01(tempo / 0.38f);
                yield return null;
            }
            transicaoAlpha = 1f;
            bool fundoImagem = mapa.CriarArenaBatalha(regiaoBatalha);
            if (fundoImagem)
            {
                AplicarVarianteFundoArena(regiaoBatalha, novoInimigo);
                DestruirFundoArenaBatalha();
            }
            else CriarFundoArenaBatalha(regiaoBatalha);
            mapa.DefinirMapaVisivel(false);
            mapa.DefinirVilarejoInternoVisivel(false);
            heroiT.position = PosHeroiArena;
            heroiT.rotation = Quaternion.Euler(0f, 90f, 0f);
            heroiT.localScale = Vector3.one * 1.55f;
            DefinirInimigo(novoInimigo);
            tela = Tela.Batalha;
            if (!idleBatalhaRodando) StartCoroutine(IdleBatalhaRotina());
            cameraSnap = true;
            AdicionarLog(intro);
            if (tipoBatalha >= 2)
            {
                bannerChefe = novoInimigo.nome;
                bannerTimer = Time.time + 2.6f;
                sons.Tocar("portao");
            }
            tempo = 0f;
            while (tempo < 0.38f)
            {
                tempo += Time.deltaTime;
                transicaoAlpha = 1f - Mathf.Clamp01(tempo / 0.38f);
                yield return null;
            }
            transicaoAlpha = 0f;
            if (tipoBatalha >= 2)
            {
                // Conversa com o chefe antes da luta; comandos so
                // liberam quando o dialogo termina.
                MostrarDialogoHistoria(novoInimigo.nome,
                    FalasDoChefe(tipoBatalha, regiaoBatalha),
                    delegate { batalhaOcupada = false; });
            }
            else
            {
                batalhaOcupada = false;
            }
        }

        void DefinirInimigo(Inimigo novoInimigo)
        {
            inimigo = novoInimigo;
            if (inimigoObj != null) Destroy(inimigoObj);
            inimigoObj = ModelosQuest.CriarMonstro(inimigo.def,
                                                  inimigo.ehChefe || inimigo.ehElite);
            inimigoObj.transform.SetParent(transform, false);
            inimigoObj.transform.localScale = Vector3.one * 1.70f;
            inimigoObj.transform.position = PosInimigoArena;
            inimigoObj.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            hpInimigoExibido = -1f;
            StartCoroutine(EntradaInimigoRotina(inimigoObj));
        }

        void IniciarBatalhaComum(CasaDados casa)
        {
            int regiao = Mathf.Clamp(casa.regiao, 1, 6);
            MonstroDef def = Regras.SortearMonstro(regiao, casa.nivel);
            Inimigo novo = Regras.CriarInimigo(def, regiao, casa.nivel,
                false, false, EventoAtivo(3)); // Noite dos Monstros
            PrepararBatalha(casa, 0, novo,
                "Um " + def.nome + " apareceu no caminho!" +
                (EventoAtivo(3)
                    ? " (Noite dos Monstros: mais forte, +50% de ouro/XP!)"
                    : ""));
        }

        void IniciarBatalhaArena(CasaDados casa)
        {
            arenaEtapa = 0;
            Inimigo novo = CriarInimigoArena(casa, 0);
            PrepararBatalha(casa, 1, novo,
                "A arena ruge! Horda 1 de 4: " + novo.nome + ". Sem fugir!");
        }

        Inimigo CriarInimigoArena(CasaDados casa, int etapa)
        {
            int regiao = Mathf.Clamp(casa.regiao, 1, 5);
            if (etapa >= 3)
            {
                MonstroDef elite = Catalogo.ElitesArena[regiao - 1];
                return Regras.CriarInimigo(elite, regiao, casa.nivel, false, true);
            }
            MonstroDef def = Regras.SortearMonstro(regiao, casa.nivel + etapa);
            // Horda da arena tambem entra na Noite dos Monstros; o
            // elite (etapa 3) nao.
            return Regras.CriarInimigo(def, casa.regiao, casa.nivel + etapa,
                false, false, EventoAtivo(3));
        }

        void IniciarBatalhaSubchefe(CasaDados casa)
        {
            int regiao = Mathf.Clamp(casa.regiao, 1, 5);
            MonstroDef def = Catalogo.Subchefes[regiao - 1];
            Inimigo novo = Regras.CriarInimigo(def, regiao, casa.nivel, true, false);
            PrepararBatalha(casa, 2, novo,
                def.nome + " guarda a " + Catalogo.NomesChave[regiao - 1] +
                "! Não há como fugir.");
        }

        // Lote 13: chefe local do vilarejo. Sem fuga (tipo != 0),
        // banner/dialogo de chefe (tipo >= 2 na transicao) e
        // tamanho de elite no modelo (ehElite). Stats do catalogo
        // ja sao do mini-chefe: CriarInimigo com elite nao escala
        // pela profundidade da casa.
        void IniciarBatalhaVilarejo(CasaDados casa)
        {
            VilarejoDef vilarejo = Catalogo.VilarejoDaCasa(casa);
            if (vilarejo == null)
            {
                IniciarBatalhaComum(casa);
                return;
            }
            int regiao = Mathf.Clamp(casa.regiao, 1, 5);
            Inimigo novo = Regras.CriarInimigo(vilarejo.chefe, regiao,
                casa.nivel, false, true);
            PrepararBatalha(casa, 4, novo,
                vilarejo.chefe.nome + " domina " + vilarejo.nome +
                "! Liberte o vilarejo (" +
                save.VilarejosLiberadosNaRegiao(regiao) +
                "/5 liberados). Não há como fugir.");
        }

        void IniciarBatalhaChefeFinal(CasaDados casa)
        {
            Inimigo novo = Regras.CriarInimigo(Catalogo.ChefeFinal, 6, casa.nivel, true, false);
            PrepararBatalha(casa, 3, novo,
                "\"Você veio buscar sua filha, " + NomeHeroi() +
                "? Então passe por mim!\" - Soberano das Sombras");
        }

        // ---------------- Acoes do jogador ----------------

        void AcaoAtacar(bool magia)
        {
            if (batalhaOcupada || inimigo == null ||
                mensagemAberta || promptAberto) return;
            if (magia && save.mp < Regras.CustoMagia)
            {
                sons.Tocar("negado");
                AdicionarLog("MP insuficiente para magia (custa " + Regras.CustoMagia + ").");
                return;
            }
            if (magia) save.mp -= Regras.CustoMagia;
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            StartCoroutine(ExecutarAtaqueHeroi(magia));
        }

        void AcaoDefender()
        {
            if (batalhaOcupada || inimigo == null ||
                mensagemAberta || promptAberto) return;
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            AdicionarLog(NomeHeroi() + " se defende com " +
                         Catalogo.EquipPorId(save.equipEscudo).nome +
                         " e recupera um pouco de MP.");
            save.mp = Mathf.Min(Regras.MpMax(save), save.mp + 4);
            StartCoroutine(DefesaRotina());
        }

        void AcaoItemBatalha(int indice)
        {
            if (batalhaOcupada || inimigo == null ||
                mensagemAberta || promptAberto) return;
            if (indice == 4)
            {
                sons.Tocar("negado");
                AdicionarLog("O Pergaminho de Viagem não funciona em batalha.");
                return;
            }
            if (indice < 0 || indice >= Catalogo.Itens.Length)
            {
                Debug.LogWarning("[Quest] item de batalha invalido pulado: " + indice);
                return;
            }
            int antes = save.QtdItem(indice);
            string resultado = UsarItem(indice);
            if (save.QtdItem(indice) >= antes)
            {
                sons.Tocar("negado");
                AdicionarLog(resultado);
                return;
            }
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            AdicionarLog(resultado);
            StartCoroutine(ItemBatalhaRotina(indice));
        }

        // Defesa com escudo de luz na frente do heroi durante o
        // turno do inimigo (o golpe bate nele e ele treme).
        IEnumerator DefesaRotina()
        {
            sons.Tocar("magia");
            // Escudo de luz na cor do escudo equipado na Bolsa
            // (a mesma peca que esta na mao esquerda do heroi).
            Color corEscudo = Color.Lerp(
                new Color(0.45f, 0.80f, 1.00f),
                Catalogo.EquipPorId(save.equipEscudo).cor, 0.55f);
            escudoDefesaObj = ModelosQuest.Primitivo(PrimitiveType.Sphere,
                transform, "EscudoDefesa",
                heroiT.position + new Vector3(1.9f, 2.1f, 0f),
                new Vector3(0.55f, 4.6f, 3.4f), corEscudo, 1.0f);
            float tempo = 0f;
            while (tempo < 0.35f && escudoDefesaObj != null)
            {
                tempo += Time.deltaTime;
                float pulso = 1f + Mathf.Sin(tempo * 22f) * 0.07f;
                escudoDefesaObj.transform.localScale =
                    new Vector3(0.55f, 4.6f * pulso, 3.4f * pulso);
                yield return null;
            }
            yield return StartCoroutine(TurnoInimigo(true));
            if (escudoDefesaObj != null) Destroy(escudoDefesaObj);
            escudoDefesaObj = null;
        }

        // Item com brilhos na cor do efeito antes do turno inimigo.
        IEnumerator ItemBatalhaRotina(int indice)
        {
            Color cor = indice == 1 ? new Color(0.40f, 0.65f, 1.00f) :
                        indice == 2 ? new Color(0.75f, 0.55f, 1.00f) :
                        indice == 3 ? new Color(1.00f, 0.85f, 0.35f) :
                                      new Color(0.45f, 0.95f, 0.50f);
            sons.Tocar("cura");
            MostrarDanoFlutuante(heroiT.position,
                Catalogo.Itens[indice].nome, cor);
            yield return StartCoroutine(ParticulasSubindo(heroiT.position, cor, 9));
            yield return StartCoroutine(TurnoInimigo(false));
        }

        void AcaoFugir()
        {
            if (batalhaOcupada || inimigo == null ||
                mensagemAberta || promptAberto) return;
            if (tipoBatalha != 0)
            {
                sons.Tocar("negado");
                AdicionarLog("Não dá para fugir desta batalha!");
                return;
            }
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            StartCoroutine(ExecutarFuga());
        }

        IEnumerator ExecutarFuga()
        {
            yield return new WaitForSeconds(0.35f);
            bool conseguiu = save.TemHabilidade(1) || EventoAtivo(2) || Random.value < 0.70f; // Passo Leve ou Vento a Favor
            if (conseguiu)
            {
                sons.Tocar("passo");
                // Corre pulando para fora da arena, para a esquerda.
                Vector3 de = heroiT.position;
                float tempo = 0f;
                while (tempo < 0.55f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.55f);
                    Vector3 pos = Vector3.Lerp(de, de + new Vector3(-16f, 0f, 0f), frac);
                    pos.y = de.y + Mathf.Abs(Mathf.Sin(frac * Mathf.PI * 3f)) * 0.55f;
                    heroiT.position = pos;
                    yield return null;
                }
                EncerrarBatalhaParaMapa();
                Toast("Você fugiu da batalha.");
            }
            else
            {
                AdicionarLog("Não conseguiu fugir!");
                sons.Tocar("negado");
                yield return StartCoroutine(TremidaObjeto(heroiT,
                    PosHeroiArena, 0.16f, -0.7f, 0.32f));
                yield return StartCoroutine(TurnoInimigo(false));
            }
        }

        IEnumerator ExecutarAtaqueHeroi(bool magia)
        {
            Vector3 posOriginal = PosHeroiArena;
            heroiT.position = posOriginal;
            Color corMagia = regiaoBatalha >= 1 && regiaoBatalha <= 5
                ? Catalogo.CoresChave[regiaoBatalha - 1]
                : new Color(0.65f, 0.45f, 1f);
            if (!magia && inimigoObj != null)
            {
                // Avanca pulando ate o monstro e golpeia com arco triplo.
                Vector3 avancar = PosInimigoArena + new Vector3(-3.4f, 0f, 0f);
                float tempo = 0f;
                while (tempo < 0.30f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.30f);
                    Vector3 pos = Vector3.Lerp(posOriginal, avancar, frac);
                    pos.y += Mathf.Sin(frac * Mathf.PI) * 0.85f;
                    heroiT.position = pos;
                    yield return null;
                }
                sons.Tocar("golpe");
                // Arco do golpe na cor da arma da mao (Lote 10)
                Color corArco = Color.Lerp(
                    new Color(1f, 0.95f, 0.75f),
                    Catalogo.EquipPorId(save.equipArma).cor, 0.55f);
                yield return StartCoroutine(MostrarArco(
                    PosInimigoArena + new Vector3(-1.1f, 2.5f, 0f),
                    corArco, 1f));
            }
            else if (magia && inimigoObj != null)
            {
                // Carrega a magia (esfera crescendo + brilhos), dispara
                // com rastro e explode na cor do elemento da regiao.
                // Lote 14 (sem cajado): a carga nasce no socket da
                // arma equipada (mao direita dos dois herois) e
                // mistura a cor da lamina com a do elemento.
                corMagia = Color.Lerp(corMagia,
                    Catalogo.EquipPorId(save.equipArma).cor, 0.45f);
                Vector3 posArma;
                Vector3 origemCarga =
                    ModelosQuest.PosicaoSocket(heroiObj,
                                               ModelosQuest.SocketMaoDireita,
                                               out posArma)
                        ? posArma + new Vector3(0.6f, 1.5f, 0f)
                        : posOriginal + new Vector3(1.7f, 2.7f, 0f);
                GameObject carga = ModelosQuest.Primitivo(PrimitiveType.Sphere,
                    transform, "CargaMagia", origemCarga,
                    Vector3.one * 0.35f, corMagia, 1.3f);
                float tempo = 0f;
                while (tempo < 0.32f)
                {
                    tempo += Time.deltaTime;
                    float escala = 0.35f + tempo / 0.32f * 0.95f;
                    carga.transform.localScale = Vector3.one * escala;
                    carga.transform.position = origemCarga +
                        new Vector3(0f, Mathf.Sin(tempo * 26f) * 0.12f, 0f);
                    yield return null;
                }
                Vector3 de = carga.transform.position;
                Vector3 para = PosInimigoArena + new Vector3(0f, 2.5f, 0f);
                tempo = 0f;
                float proximoRastro = 0f;
                while (tempo < 0.34f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.34f);
                    Vector3 pos = Vector3.Lerp(de, para, frac);
                    pos.y += Mathf.Sin(frac * Mathf.PI) * 1.5f;
                    carga.transform.position = pos;
                    if (tempo >= proximoRastro)
                    {
                        proximoRastro = tempo + 0.045f;
                        StartCoroutine(ExplosaoParticulas(pos, corMagia, 2, 0.7f));
                    }
                    yield return null;
                }
                carga.transform.localScale = Vector3.one * 2.9f;
                sons.Tocar("magia");
                yield return new WaitForSeconds(0.13f);
                Destroy(carga);
            }
            else
            {
                yield return new WaitForSeconds(0.25f);
            }

            int dano = Regras.DanoDoHeroi(save, inimigo, magia);
            bool critico = Random.value < 0.12f;
            if (critico) dano = Mathf.RoundToInt(dano * 1.6f);
            inimigo.hp -= dano;
            bool fraqueza = (inimigo.def.fraqueza == 1) == magia;
            if (!magia) sons.Tocar("golpe");
            AdicionarLog(NomeHeroi() + (magia
                             ? " lançou magia com " +
                               Catalogo.EquipPorId(save.equipArma).nome
                             : " atacou com " +
                               Catalogo.EquipPorId(save.equipArma).nome) +
                         (critico ? " - CRITICO!" : "") + ": " + dano +
                         " de dano em " + inimigo.nome +
                         (fraqueza ? " (fraqueza!)" : "") + ".");
            MostrarDanoFlutuante(PosInimigoArena,
                (critico ? "CRITICO " : "") + "-" + dano,
                critico ? new Color(1f, 0.85f, 0.25f) : Color.white);
            if (fraqueza)
                MostrarDanoFlutuante(PosInimigoArena + new Vector3(0f, -1.1f, 0f),
                    "FRAQUEZA!", new Color(1f, 0.65f, 0.30f));

            if (inimigoObj != null)
            {
                StartCoroutine(FlashObjeto(inimigoObj,
                    magia ? corMagia : Color.white, 0.16f));
                StartCoroutine(ExplosaoParticulas(
                    PosInimigoArena + new Vector3(0f, 2.5f, 0f),
                    magia ? corMagia : new Color(1f, 0.90f, 0.60f),
                    critico ? 12 : 8, critico ? 4.2f : 3.0f));
                yield return StartCoroutine(TremidaObjeto(inimigoObj.transform,
                    PosInimigoArena, critico ? 0.30f : 0.18f,
                    critico ? 1.15f : 0.65f, 0.34f));
            }
            // Volta pulando para o lugar.
            if (!magia)
            {
                Vector3 deVolta = heroiT.position;
                float tempo = 0f;
                while (tempo < 0.28f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.28f);
                    Vector3 pos = Vector3.Lerp(deVolta, posOriginal, frac);
                    pos.y = posOriginal.y + Mathf.Sin(frac * Mathf.PI) * 0.70f;
                    heroiT.position = pos;
                    yield return null;
                }
            }
            heroiT.position = posOriginal;

            if (inimigo.hp <= 0)
            {
                yield return StartCoroutine(VitoriaBatalhaRotina());
            }
            else
            {
                yield return StartCoroutine(TurnoInimigo(false));
            }
        }

        IEnumerator TurnoInimigo(bool defendendo)
        {
            yield return new WaitForSeconds(0.55f);
            if (inimigo == null) { batalhaOcupada = false; yield break; }
            turnoBatalha++;

            if (save.TemHabilidade(4) && Random.value < 0.20f)
            {
                AdicionarLog(inimigo.nome + " congelou com o Coração Gelado e perdeu o turno!");
                sons.Tocar("magia");
                if (inimigoObj != null)
                {
                    GameObject gelo = ModelosQuest.Primitivo(PrimitiveType.Cube,
                        transform, "BlocoGelo",
                        PosInimigoArena + new Vector3(0f, 2.3f, 0f),
                        new Vector3(4.4f, 4.8f, 4.4f),
                        new Color(0.72f, 0.90f, 1.00f), 0.85f,
                        new Vector3(0f, 18f, 0f));
                    MostrarDanoFlutuante(PosInimigoArena, "CONGELADO!",
                        new Color(0.65f, 0.90f, 1.00f));
                    yield return StartCoroutine(ExplosaoParticulas(
                        PosInimigoArena + new Vector3(0f, 3.2f, 0f),
                        new Color(0.75f, 0.92f, 1.00f), 9, 2.6f));
                    yield return new WaitForSeconds(0.35f);
                    if (gelo != null) Destroy(gelo);
                }
            }
            else if (inimigo.hp < inimigo.hpMax * 0.30f && Random.value < 0.22f &&
                     !inimigo.ehChefe)
            {
                int cura = Mathf.RoundToInt(inimigo.hpMax * 0.15f);
                inimigo.hp = Mathf.Min(inimigo.hpMax, inimigo.hp + cura);
                sons.Tocar("cura");
                AdicionarLog(inimigo.nome + " se curou em " + cura + " de HP!");
                MostrarDanoFlutuante(PosInimigoArena, "+" + cura,
                    new Color(0.45f, 0.95f, 0.50f));
                yield return StartCoroutine(ParticulasSubindo(
                    PosInimigoArena, new Color(0.45f, 0.95f, 0.50f), 9));
            }
            else
            {
                bool especial = turnoBatalha % 3 == 0;
                if (inimigoObj != null)
                {
                    // Prepara: recua e abaixa (especial carrega brilho),
                    // depois avanca em arco ate o heroi e golpeia.
                    Vector3 posMonstro = PosInimigoArena;
                    inimigoObj.transform.position = posMonstro;
                    float tPrepara = 0f;
                    GameObject carga = null;
                    if (especial)
                    {
                        carga = ModelosQuest.Primitivo(PrimitiveType.Sphere,
                            transform, "CargaEspecial",
                            posMonstro + new Vector3(-1.8f, 2.8f, 0f),
                            Vector3.one * 0.4f, inimigo.def.detalhe, 1.3f);
                        MostrarDanoFlutuante(posMonstro, "ESPECIAL!",
                            inimigo.def.detalhe);
                    }
                    while (tPrepara < 0.34f)
                    {
                        tPrepara += Time.deltaTime;
                        float frac = Mathf.Clamp01(tPrepara / 0.34f);
                        inimigoObj.transform.position = posMonstro +
                            new Vector3(frac * 1.1f, -frac * 0.22f, 0f);
                        if (carga != null)
                            carga.transform.localScale =
                                Vector3.one * (0.4f + frac * 1.15f);
                        yield return null;
                    }
                    if (especial && carga != null)
                    {
                        // Especial vira projetil na cor do monstro.
                        Vector3 de = carga.transform.position;
                        Vector3 para = PosHeroiArena + new Vector3(0f, 2.4f, 0f);
                        float tVoo = 0f;
                        while (tVoo < 0.36f)
                        {
                            tVoo += Time.deltaTime;
                            float frac = Mathf.Clamp01(tVoo / 0.36f);
                            Vector3 pos = Vector3.Lerp(de, para, frac);
                            pos.y += Mathf.Sin(frac * Mathf.PI) * 1.3f;
                            carga.transform.position = pos;
                            yield return null;
                        }
                        carga.transform.localScale = Vector3.one * 3.1f;
                        yield return new WaitForSeconds(0.12f);
                        Destroy(carga);
                    }
                    else
                    {
                        Vector3 perto = PosHeroiArena + new Vector3(3.4f, 0f, 0f);
                        Vector3 deAvanco = inimigoObj.transform.position;
                        float tAvanco = 0f;
                        while (tAvanco < 0.30f)
                        {
                            tAvanco += Time.deltaTime;
                            float frac = Mathf.Clamp01(tAvanco / 0.30f);
                            Vector3 pos = Vector3.Lerp(deAvanco, perto, frac);
                            pos.y += Mathf.Sin(frac * Mathf.PI) * 0.80f;
                            inimigoObj.transform.position = pos;
                            yield return null;
                        }
                        sons.Tocar("golpe");
                        yield return StartCoroutine(MostrarArco(
                            PosHeroiArena + new Vector3(1.1f, 2.5f, 0f),
                            new Color(1f, 0.55f, 0.45f), 1f));
                    }
                }
                int dano = Regras.DanoDoInimigo(save, inimigo, especial, defendendo);
                bool criticoInimigo = Random.value < 0.08f;
                if (criticoInimigo) dano = Mathf.RoundToInt(dano * 1.5f);
                save.hp -= dano;
                sons.Tocar("dano");
                AdicionarLog(inimigo.nome + (especial ? " usou um golpe especial" : " atacou") +
                             (criticoInimigo ? " - CRITICO!" : "") + ": " + dano +
                             " de dano em você" +
                             (defendendo ? " (defesa reduziu)" : "") + ".");
                MostrarDanoFlutuante(PosHeroiArena,
                    (criticoInimigo ? "CRITICO " : "") + "-" + dano,
                    new Color(1f, 0.45f, 0.40f));
                if (defendendo && escudoDefesaObj != null)
                {
                    StartCoroutine(ExplosaoParticulas(
                        PosHeroiArena + new Vector3(2.1f, 2.4f, 0f),
                        new Color(0.55f, 0.85f, 1.00f), 8, 2.4f));
                    MostrarDanoFlutuante(PosHeroiArena + new Vector3(0f, -1.1f, 0f),
                        "DEFESA!", new Color(0.55f, 0.85f, 1.00f));
                }
                if (inimigo.def.chanceVeneno > 0f && !save.envenenado &&
                    Random.value < inimigo.def.chanceVeneno)
                {
                    save.envenenado = true;
                    AdicionarLog("Você foi envenenado! Use um antídoto.");
                    MostrarDanoFlutuante(PosHeroiArena + new Vector3(0f, -1.1f, 0f),
                        "ENVENENADO!", new Color(0.65f, 0.95f, 0.40f));
                }
                // Heroi pisca, treme e e empurrado; monstro volta.
                if (heroiT != null)
                    StartCoroutine(FlashObjeto(heroiT.gameObject,
                        new Color(1f, 0.55f, 0.50f), 0.15f));
                StartCoroutine(ExplosaoParticulas(
                    PosHeroiArena + new Vector3(0.6f, 2.5f, 0f),
                    new Color(1f, 0.60f, 0.50f), criticoInimigo ? 11 : 7, 2.8f));
                yield return StartCoroutine(TremidaObjeto(heroiT, PosHeroiArena,
                    criticoInimigo ? 0.26f : 0.16f,
                    criticoInimigo ? -1.0f : -0.6f, 0.32f));
                if (inimigoObj != null &&
                    inimigoObj.transform.position.x < PosInimigoArena.x - 0.5f)
                {
                    Vector3 deVolta = inimigoObj.transform.position;
                    float tVolta = 0f;
                    while (tVolta < 0.28f)
                    {
                        tVolta += Time.deltaTime;
                        float frac = Mathf.Clamp01(tVolta / 0.28f);
                        Vector3 pos = Vector3.Lerp(deVolta, PosInimigoArena, frac);
                        pos.y = PosInimigoArena.y +
                                Mathf.Sin(frac * Mathf.PI) * 0.65f;
                        inimigoObj.transform.position = pos;
                        yield return null;
                    }
                    inimigoObj.transform.position = PosInimigoArena;
                }
            }

            if (save.hp > 0 && save.envenenado)
            {
                // Balanceamento 2026-12-29: tick do veneno
                // 4% -> 2,5% do HP maximo (era o que mais matava:
                // 75-93% de sair envenenado dos chefes com veneno).
                int danoVeneno = Mathf.Max(2, Mathf.RoundToInt(Regras.HpMax(save) * 0.025f));
                save.hp -= danoVeneno;
                AdicionarLog("O veneno causa " + danoVeneno + " de dano.");
                MostrarDanoFlutuante(PosHeroiArena, "-" + danoVeneno + " VENENO",
                    new Color(0.65f, 0.95f, 0.40f));
                yield return StartCoroutine(ParticulasSubindo(PosHeroiArena,
                    new Color(0.60f, 0.95f, 0.40f), 7));
            }

            if (save.hp <= 0)
            {
                yield return StartCoroutine(DerrotaBatalhaRotina());
                yield break;
            }
            batalhaOcupada = false;
        }

        // ---------------- Fim da batalha ----------------

        IEnumerator VitoriaBatalhaRotina()
        {
            sons.Tocar("vitoria");
            if (inimigoObj != null)
            {
                StartCoroutine(FlashObjeto(inimigoObj, Color.white, 0.20f));
                Quaternion de = inimigoObj.transform.rotation;
                Quaternion para = de * Quaternion.Euler(-84f, 0f, 0f);
                Vector3 posBase = PosInimigoArena;
                float tempo = 0f;
                while (tempo < 0.60f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.60f);
                    // Cai acelerando e quica uma vez no chao.
                    float queda = frac * frac;
                    inimigoObj.transform.rotation =
                        Quaternion.Slerp(de, para, queda);
                    Vector3 pos = posBase;
                    pos.y += Mathf.Sin(frac * Mathf.PI) * 0.55f +
                             (frac > 0.78f ? Mathf.Sin((frac - 0.78f) / 0.22f *
                                                       Mathf.PI) * 0.35f : 0f);
                    inimigoObj.transform.position = pos;
                    yield return null;
                }
                StartCoroutine(ExplosaoParticulas(
                    posBase + new Vector3(0f, 1.6f, 0f), inimigo.def.cor, 12, 3.6f));
                StartCoroutine(ExplosaoParticulas(
                    posBase + new Vector3(0f, 2.4f, 0f), inimigo.def.detalhe, 8, 2.6f));
                // Encolhe ate sumir (proxima horda nasce do zero).
                tempo = 0f;
                Vector3 escalaDe = inimigoObj.transform.localScale;
                while (tempo < 0.38f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.38f);
                    inimigoObj.transform.localScale = escalaDe * (1f - frac);
                    yield return null;
                }
                yield return new WaitForSeconds(0.18f);
            }

            save.vitorias++;
            if (save.derrotadosPorRegiao != null &&
                regiaoBatalha >= 0 &&
                regiaoBatalha < save.derrotadosPorRegiao.Count)
                save.derrotadosPorRegiao[regiaoBatalha]++;
            else
                Debug.LogWarning("[Quest] contador de derrotados pulado " +
                                 "(regiao " + regiaoBatalha + ").");
            save.ouro += inimigo.ouro;
            int xpGanho = EventoAtivo(5) // Estrelas Cadentes: +25% XP
                ? Mathf.RoundToInt(inimigo.xp * 1.25f) : inimigo.xp;
            string recompensa = "+" + inimigo.ouro + " de ouro, +" + xpGanho +
                " de XP" + (EventoAtivo(5) ? " (Estrelas Cadentes!)" : "") + ".";
            recompensa += GanharXp(xpGanho);
            recompensa += RegistrarProgressoMissao(0, regiaoBatalha);
            recompensa += RegistrarProgressoMissao(6, regiaoBatalha, inimigo.ouro);
            // Drop de equipamento (Lote 3): comum as vezes, chefe e
            // elite sempre, com tier conforme a regiao.
            if (tipoBatalha == 3)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, 6, 3));
            else if (tipoBatalha == 2)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 2));
            else if (tipoBatalha == 1 && arenaEtapa >= 3)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 1));
            else if (tipoBatalha == 4 && Random.value < 0.35f)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 0));
            else if (tipoBatalha == 0 && Random.value < 0.18f)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 0));
            if (save.TemHabilidade(2)) // Bencao das Mares
            {
                int cura = Mathf.RoundToInt(Regras.HpMax(save) * 0.05f);
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + cura);
                recompensa += "\nBênção das Marés: +" + cura + " de HP.";
            }

            // Arena: proxima horda ou elite
            if (tipoBatalha == 1 && arenaEtapa < 3)
            {
                arenaEtapa++;
                int cura = Mathf.RoundToInt(Regras.HpMax(save) * 0.20f);
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + cura);
                save.mp = Mathf.Min(Regras.MpMax(save),
                    save.mp + Mathf.RoundToInt(Regras.MpMax(save) * 0.20f));
                AdicionarLog(inimigo.nome + " caiu! " + recompensa);
                AdicionarLog("Você recupera o fôlego (+" + cura + " de HP). " +
                             (arenaEtapa < 3
                                 ? "Horda " + (arenaEtapa + 1) + " de 4 vem aí!"
                                 : "Agora o ELITE da arena!"));
                DefinirInimigo(CriarInimigoArena(casaBatalha, arenaEtapa));
                AdicionarLog("Entra em cena: " + inimigo.nome + "!");
                sons.Tocar("golpe");
                // Horda intermediaria tambem conta p/ conquistas
                // (vitorias/derrotados ja somaram): sem verificar
                // aqui, a recompensa so entrava no fim da arena.
                VerificarConquistas();
                yield return new WaitForSeconds(0.45f);
                batalhaOcupada = false;
                Salvar();
                yield break;
            }

            string titulo = "Vitória!";
            string texto = inimigo.nome + " foi derrotado!\n" + recompensa;
            System.Action depois = delegate
            {
                EncerrarBatalhaParaMapa();
            };

            if (tipoBatalha == 4 && regiaoBatalha >= 1 && regiaoBatalha <= 5)
            {
                // Lote 13: vilarejo liberado de verdade (uma vez
                // so; repetir a casa nao refaz batalha/recompensa).
                save.Normalizar();
                VilarejoDef vilarejo = Catalogo.VilarejoDaCasa(casaBatalha);
                titulo = "Vilarejo liberado!";
                if (vilarejo != null && casaBatalha != null &&
                    casaBatalha.vilarejo >= 0 && casaBatalha.vilarejo <= 4)
                {
                    save.vilarejosLiberados[
                        (regiaoBatalha - 1) * 5 + casaBatalha.vilarejo] = true;
                    int item = Mathf.Clamp(vilarejo.itemRecompensa, 0,
                                           Catalogo.Itens.Length - 1);
                    save.itens[item]++;
                    int curaHp = Mathf.RoundToInt(
                        Regras.HpMax(save) * 0.25f);
                    int curaMp = Mathf.RoundToInt(
                        Regras.MpMax(save) * 0.25f);
                    save.hp = Mathf.Min(Regras.HpMax(save),
                                        save.hp + curaHp);
                    save.mp = Mathf.Min(Regras.MpMax(save),
                                        save.mp + curaMp);
                    sons.Tocar("chave");
                    int liberados =
                        save.VilarejosLiberadosNaRegiao(regiaoBatalha);
                    texto = vilarejo.nome + " esta livre! Os moradores " +
                        "agradecem: +" + Catalogo.Itens[item].nome +
                        ", descanso com +" + curaHp + " de HP e +" +
                        curaMp + " de MP.\n" + recompensa +
                        "\n\nVilarejos liberados " + liberados +
                        "/5 em " + Catalogo.NomesRegiao[regiaoBatalha] +
                        ".";
                    if (liberados >= 5)
                        texto += "\n\nTodos os vilarejos livres! " +
                            Catalogo.Subchefes[regiaoBatalha - 1].nome +
                            " ja pode ser desafiado pela " +
                            Catalogo.NomesChave[regiaoBatalha - 1] + ".";
                    else
                        texto += "\nFaltam " + (5 - liberados) +
                            " vilarejo(s) para liberar o chefe.";
                    texto += "\n" + TextoObjetivo();
                }
            }
            else if (tipoBatalha == 1 && regiaoBatalha >= 1 && regiaoBatalha <= 5)
            {
                recompensa += RegistrarProgressoMissao(1, regiaoBatalha);
                texto = inimigo.nome + " foi derrotado! Você venceu a arena!\n" + recompensa;
                if (!save.arenas[regiaoBatalha - 1])
                {
                    save.arenas[regiaoBatalha - 1] = true;
                    save.habilidades[regiaoBatalha - 1] = true;
                    sons.Tocar("chave");
                    texto += "\n\nRECOMPENSA ÚNICA: " +
                             Catalogo.NomesRecompensaArena[regiaoBatalha - 1] + "\n" +
                             Catalogo.DescricoesRecompensaArena[regiaoBatalha - 1];
                }
                else
                {
                    texto += "\n(A recompensa única desta arena você já tinha.)";
                }
            }
            else if (tipoBatalha == 2 && regiaoBatalha >= 1 && regiaoBatalha <= 5)
            {
                save.Normalizar();
                // Lote 6: quais regioes esta chave libera (na ordem;
                // save fora de ordem pode liberar mais de uma).
                var liberadasAntes = new bool[7];
                for (int r = 0; r <= 6; r++)
                    liberadasAntes[r] = save.RegiaoLiberada(r);
                bool chaveNova = !save.TemChave(regiaoBatalha - 1);
                save.chaves[regiaoBatalha - 1] = true;
                MostrarChaveConquistada(regiaoBatalha);
                texto += RegistrarProgressoMissao(2, regiaoBatalha);
                titulo = Catalogo.NomesChave[regiaoBatalha - 1] + " conquistada!";
                texto += "\n\nVocê agora tem " + save.TotalChaves + " de 5 chaves.\n" +
                         TextoObjetivo();
                int primeiraLiberada = -1;
                if (chaveNova)
                {
                    for (int r = 2; r <= 5; r++)
                    {
                        if (!liberadasAntes[r] && save.RegiaoLiberada(r))
                        {
                            texto += "\nO portão de " +
                                     Catalogo.NomesRegiao[r] +
                                     " se abre: região liberada!";
                            if (primeiraLiberada < 0) primeiraLiberada = r;
                        }
                    }
                }
                AtualizarPortoesRegiao();
                if (primeiraLiberada >= 2)
                {
                    int regiaoCena = primeiraLiberada;
                    depois = delegate
                    {
                        EncerrarBatalhaParaMapa();
                        StartCoroutine(CenaPortaoRegiao(regiaoCena));
                    };
                }
            }
            else if (tipoBatalha == 3)
            {
                save.chefeFinalDerrotado = true;
                sons.Tocar("chave");
                titulo = "O Soberano das Sombras caiu!";
                texto += "\n\nAtrás do trono, uma porta se abre... e lá está ela, " +
                         "correndo para os seus braços.";
                depois = delegate
                {
                    EncerrarBatalhaParaMapa();
                    MostrarFamiliaReunida();
                    tela = Tela.Vitoria;
                };
            }

            Salvar();
            VerificarConquistas();
            MostrarMensagem(titulo, texto, depois);
            // batalhaOcupada continua true ate o OK fechar a
            // mensagem (EncerrarBatalhaParaMapa libera): liberar
            // aqui deixava atacar de novo por baixo do overlay e
            // pagar a recompensa outra vez.
        }

        IEnumerator DerrotaBatalhaRotina()
        {
            sons.Tocar("derrota");
            if (heroiT != null)
            {
                Quaternion de = heroiT.rotation;
                Quaternion para = de * Quaternion.Euler(-84f, 0f, 0f);
                float tempo = 0f;
                while (tempo < 0.65f)
                {
                    tempo += Time.deltaTime;
                    float frac = Mathf.Clamp01(tempo / 0.65f);
                    heroiT.rotation = Quaternion.Slerp(de, para, frac * frac);
                    yield return null;
                }
                yield return new WaitForSeconds(0.45f);
                heroiT.rotation = Quaternion.Euler(0f, 90f, 0f);
            }
            DerrotaBatalha();
        }

        void DerrotaBatalha()
        {
            int perda = Mathf.RoundToInt(save.ouro * 0.30f);
            save.ouro -= perda;
            save.derrotas++;
            VerificarConquistas();
            save.hp = Mathf.RoundToInt(Regras.HpMax(save) * 0.5f);
            save.mp = Regras.MpMax(save);
            save.envenenado = false;
            save.casaAtual = 0;
            casaAnterior = -1;
            string texto = (tipoBatalha == 1
                    ? "Você caiu na arena e foi carregado de volta ao vilarejo."
                    : "Você desmaiou e acordou na hospedaria do Vilarejo Inicial.") +
                "\n\nPerdeu " + perda + " de ouro carregado (o do banco está a salvo: " +
                save.banco + ").\nHP restaurado pela metade. " + TextoObjetivo();
            Salvar();
            MostrarMensagem("Derrota...", texto, delegate
            {
                EncerrarBatalhaParaMapa();
                PosicionarHeroiNaCasa(0);
            });
            // Idem vitoria: so libera no EncerrarBatalhaParaMapa,
            // senao da para lutar por baixo da mensagem de derrota.
        }

        void EncerrarBatalhaParaMapa()
        {
            LimparAtoresHistoria();
            if (inimigoObj != null) Destroy(inimigoObj);
            if (anelBatalha != null) Destroy(anelBatalha);
            anelBatalha = null;
            inimigoObj = null;
            inimigo = null;
            mostrandoItensBatalha = false;
            batalhaOcupada = false;
            bannerChefe = "";
            danoTextos.Clear(); danoPosicoes.Clear();
            danoTempos.Clear(); danoCores.Clear();
            DestruirFundoArenaBatalha();
            mapa.DestruirArenaBatalha();
            mapa.DefinirMapaVisivel(true);
            mapa.DefinirVilarejoInternoVisivel(false);
            if (heroiT != null) heroiT.localScale = Vector3.one * 1.28f;
            PosicionarHeroiNaCasa(save.casaAtual);
            tela = Tela.Mapa;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            cameraSnap = true;
            Salvar();
        }

        // ---------------- Interface da batalha ----------------
        // Layout dele (02/01, referencia): TUDO embaixo numa
        // barra unica de madeira escura -- retrato do heroi +
        // HP verde/Magia azul/XP a esquerda, narracao em cima
        // no centro e 5 botoes QUADRADOS lado a lado com icone
        // grande e nome embaixo (ATACAR espadas, MAGIA cajado
        // roxo, DEFENDER escudo dourado no centro, ITEM bolsa,
        // FUGIR bota com asa), inimigo + HP vermelho/XP/Ouro e
        // icone circular a direita. Icones desenhados por
        // codigo (sem imagem nova; Toqi refina depois). A
        // imagem de fundo e puxada p/ cima (MapaQuest/camera) e
        // os personagens ficam de pe no chao dela, acima da
        // barra; a parte de baixo da imagem some atras da barra.

        // Linha grossa entre dois pontos (icone por codigo):
        // retangulo fino girado em volta do centro do trecho.
        void LinhaIcone(Vector2 a, Vector2 b, float espessura, Color cor)
        {
            Vector2 meio = (a + b) / 2f;
            float comp = Vector2.Distance(a, b);
            float angulo = Mathf.Atan2(b.y - a.y, b.x - a.x) *
                           Mathf.Rad2Deg;
            Matrix4x4 matriz = GUI.matrix;
            GUIUtility.RotateAroundPivot(angulo, meio);
            GUI.DrawTexture(new Rect(meio.x - comp / 2f,
                                     meio.y - espessura / 2f,
                                     comp, espessura), TexCor(cor));
            GUI.matrix = matriz;
        }

        // Icones grandes dos botoes da batalha, desenhados por
        // codigo no espirito da referencia (sem imagem nova):
        // 0 espadas cruzadas, 1 cajado roxo, 2 escudo dourado,
        // 3 bolsa, 4 bota com asa.
        void IconeBatalha(Rect r, int tipo)
        {
            float u = r.width;
            Vector2 P(float x, float y)
            {
                return new Vector2(r.x + x * u, r.y + y * u);
            }
            Color prata = new Color(0.85f, 0.88f, 0.94f);
            Color ouro = new Color(0.95f, 0.72f, 0.28f);
            Color couro = new Color(0.48f, 0.30f, 0.16f);
            if (tipo == 0)
            {
                LinhaIcone(P(0.22f, 0.78f), P(0.78f, 0.16f), u * 0.09f, prata);
                LinhaIcone(P(0.78f, 0.78f), P(0.22f, 0.16f), u * 0.09f, prata);
                LinhaIcone(P(0.16f, 0.62f), P(0.38f, 0.84f), u * 0.07f, ouro);
                LinhaIcone(P(0.84f, 0.62f), P(0.62f, 0.84f), u * 0.07f, ouro);
                Circulo(new Rect(P(0.13f, 0.80f).x, P(0.13f, 0.80f).y,
                                 u * 0.13f, u * 0.13f), ouro);
                Circulo(new Rect(P(0.74f, 0.80f).x, P(0.74f, 0.80f).y,
                                 u * 0.13f, u * 0.13f), ouro);
            }
            else if (tipo == 1)
            {
                LinhaIcone(P(0.30f, 0.88f), P(0.66f, 0.28f), u * 0.08f, couro);
                Circulo(new Rect(r.x + u * 0.52f, r.y + u * 0.04f,
                                 u * 0.38f, u * 0.38f),
                        new Color(0.45f, 0.30f, 0.95f, 0.45f));
                Circulo(new Rect(r.x + u * 0.58f, r.y + u * 0.10f,
                                 u * 0.26f, u * 0.26f),
                        new Color(0.55f, 0.45f, 1f));
                Circulo(new Rect(r.x + u * 0.65f, r.y + u * 0.15f,
                                 u * 0.12f, u * 0.12f),
                        new Color(0.85f, 0.90f, 1f));
                Circulo(new Rect(r.x + u * 0.24f, r.y + u * 0.18f,
                                 u * 0.09f, u * 0.09f),
                        new Color(0.80f, 0.85f, 1f));
                Circulo(new Rect(r.x + u * 0.82f, r.y + u * 0.48f,
                                 u * 0.08f, u * 0.08f),
                        new Color(0.80f, 0.85f, 1f));
            }
            else if (tipo == 2)
            {
                GUI.DrawTexture(new Rect(r.x + u * 0.20f, r.y + u * 0.08f,
                                         u * 0.60f, u * 0.44f),
                                TexCor(ouro));
                Circulo(new Rect(r.x + u * 0.20f, r.y + u * 0.30f,
                                 u * 0.60f, u * 0.62f), ouro);
                GUI.DrawTexture(new Rect(r.x + u * 0.30f, r.y + u * 0.17f,
                                         u * 0.40f, u * 0.32f),
                                TexCor(new Color(0.72f, 0.50f, 0.16f)));
                Circulo(new Rect(r.x + u * 0.30f, r.y + u * 0.34f,
                                 u * 0.40f, u * 0.44f),
                        new Color(0.72f, 0.50f, 0.16f));
                Circulo(new Rect(r.x + u * 0.42f, r.y + u * 0.34f,
                                 u * 0.16f, u * 0.16f),
                        new Color(1f, 0.86f, 0.45f));
            }
            else if (tipo == 3)
            {
                Circulo(new Rect(r.x + u * 0.18f, r.y + u * 0.30f,
                                 u * 0.56f, u * 0.60f), couro);
                GUI.DrawTexture(new Rect(r.x + u * 0.24f, r.y + u * 0.24f,
                                         u * 0.44f, u * 0.24f),
                                TexCor(new Color(0.62f, 0.40f, 0.20f)));
                Circulo(new Rect(r.x + u * 0.40f, r.y + u * 0.40f,
                                 u * 0.13f, u * 0.13f), ouro);
                // Pocaozinha ao lado da bolsa
                Circulo(new Rect(r.x + u * 0.66f, r.y + u * 0.58f,
                                 u * 0.26f, u * 0.26f),
                        new Color(0.90f, 0.45f, 0.20f));
                GUI.DrawTexture(new Rect(r.x + u * 0.74f, r.y + u * 0.44f,
                                         u * 0.10f, u * 0.16f),
                                TexCor(new Color(0.80f, 0.84f, 0.90f)));
            }
            else
            {
                // Asa branca
                LinhaIcone(P(0.58f, 0.34f), P(0.90f, 0.10f), u * 0.10f,
                           new Color(0.95f, 0.95f, 0.97f));
                LinhaIcone(P(0.58f, 0.46f), P(0.88f, 0.30f), u * 0.09f,
                           new Color(0.88f, 0.88f, 0.92f));
                LinhaIcone(P(0.56f, 0.56f), P(0.80f, 0.48f), u * 0.08f,
                           new Color(0.80f, 0.80f, 0.86f));
                // Bota marrom
                GUI.DrawTexture(new Rect(r.x + u * 0.30f, r.y + u * 0.24f,
                                         u * 0.30f, u * 0.46f),
                                TexCor(couro));
                GUI.DrawTexture(new Rect(r.x + u * 0.30f, r.y + u * 0.62f,
                                         u * 0.52f, u * 0.20f),
                                TexCor(couro));
                GUI.DrawTexture(new Rect(r.x + u * 0.26f, r.y + u * 0.18f,
                                         u * 0.38f, u * 0.13f),
                                TexCor(new Color(0.62f, 0.40f, 0.20f)));
                GUI.DrawTexture(new Rect(r.x + u * 0.28f, r.y + u * 0.80f,
                                         u * 0.56f, u * 0.07f),
                                TexCor(new Color(0.30f, 0.18f, 0.10f)));
            }
        }

        // Botao quadrado da batalha (referencia dele): fundo
        // madeira/moldura dourada do kit, icone grande em cima,
        // nome embaixo, foco claro do controle/mouse.
        bool BotaoBatalha(Rect rect, string texto, int icone)
        {
            bool focado;
            RegistrarBotao(rect, out focado);
            bool habilitado = GUI.enabled;
            FundoBotaoKit(rect, icone == 2, habilitado, focado);
            if (icone == 1)
                GUI.DrawTexture(new Rect(rect.x + 8f * escalaUI,
                        rect.y + 8f * escalaUI,
                        rect.width - 16f * escalaUI,
                        rect.height - 16f * escalaUI),
                    TexCor(new Color(0.30f, 0.18f, 0.65f, 0.45f)));
            float ladoIcone = rect.width * 0.62f;
            IconeBatalha(new Rect(rect.center.x - ladoIcone / 2f,
                                  rect.y + rect.height * 0.06f,
                                  ladoIcone, ladoIcone), icone);
            Color textoAnterior = estiloBotaoTexto.normal.textColor;
            if (!habilitado)
                estiloBotaoTexto.normal.textColor =
                    new Color(0.78f, 0.78f, 0.80f);
            RotuloUmaLinha(new Rect(rect.x + 4f * escalaUI,
                    rect.yMax - rect.height * 0.30f,
                    rect.width - 8f * escalaUI,
                    rect.height * 0.28f),
                texto, estiloBotaoTexto);
            estiloBotaoTexto.normal.textColor = textoAnterior;
            bool clicou = GUI.Button(rect, GUIContent.none,
                                     GUIStyle.none);
            if (ConfirmacaoDoFoco(focado)) clicou = true;
            if (clicou) sons.Tocar("confirmar");
            return clicou;
        }

        void DesenharBatalha()
        {
            if (inimigo == null) return;
            if (frameBarras != Time.frameCount)
            {
                frameBarras = Time.frameCount;
                float passo = 1f - Mathf.Exp(-Time.deltaTime * 5.5f);
                if (hpHeroiExibido < 0f) hpHeroiExibido = save.hp;
                if (hpInimigoExibido < 0f) hpInimigoExibido = inimigo.hp;
                hpHeroiExibido = Mathf.Lerp(hpHeroiExibido,
                    Mathf.Max(0, save.hp), passo);
                hpInimigoExibido = Mathf.Lerp(hpInimigoExibido,
                    Mathf.Max(0, inimigo.hp), passo);
            }
            float e = escalaUI;
            float margem = 14f * e;
            // Barra de BAIXO: retratos + botoes, teto p/ tela baixa
            float faixaH = Mathf.Min(232f * e, Screen.height * 0.34f);
            float faixaY = Screen.height - margem - faixaH;
            float painelW = Mathf.Min(440f * e, Screen.width * 0.315f);
            float centroW = Screen.width - painelW * 2f - margem * 4f;
            if (centroW < 300f * e)
            {
                painelW = Mathf.Max(210f * e,
                    (Screen.width - 300f * e - margem * 4f) / 2f);
                centroW = Screen.width - painelW * 2f - margem * 4f;
            }

            // Barra unica juntando tudo (fundo madeira escura)
            Rect barraBatalha = new Rect(margem, faixaY,
                Screen.width - margem * 2f, faixaH);
            PainelMadeira(barraBatalha);
            GUI.DrawTexture(new Rect(barraBatalha.x + 6f * e,
                    barraBatalha.y + 6f * e,
                    barraBatalha.width - 12f * e,
                    barraBatalha.height - 12f * e),
                TexCor(new Color(0.07f, 0.045f, 0.03f, 0.38f)));

            // Heroi a esquerda da barra: retrato + HP/Magia
            Rect painelHeroi = new Rect(margem, faixaY, painelW, faixaH);
            float retrato = Mathf.Min(96f * e, faixaH - 24f * e);
            DesenharRetrato(new Rect(painelHeroi.x + 12f * e,
                faixaY + (faixaH - retrato) / 2f, retrato, retrato));
            float hx = painelHeroi.x + retrato + 26f * e;
            float hw = painelW - retrato - 42f * e;
            GUI.Label(new Rect(hx, painelHeroi.y + 12f * e, hw, 30f * e),
                      NomeHeroi() + "  Nv. " + save.nivel, estiloTexto);
            Barra(new Rect(hx, painelHeroi.y + 50f * e, hw, 26f * e),
                  Mathf.Clamp01(hpHeroiExibido / Regras.HpMax(save)),
                  new Color(0.35f, 0.82f, 0.38f),
                  "HP " + Mathf.Max(0, save.hp) + "/" + Regras.HpMax(save));
            Barra(new Rect(hx, painelHeroi.y + 84f * e, hw, 26f * e),
                  (float)save.mp / Regras.MpMax(save),
                  new Color(0.30f, 0.55f, 0.95f),
                  "Magia " + save.mp + "/" + Regras.MpMax(save) +
                  (save.envenenado ? "  ENVENENADO" : ""));
            GUI.Label(new Rect(hx, painelHeroi.y + 118f * e, hw, 26f * e),
                      "XP " + save.xp, estiloPequeno);

            // Inimigo a direita da barra: nome/HP + selo
            Rect painelInimigo = new Rect(Screen.width - painelW - margem,
                                          faixaY, painelW, faixaH);
            string selo = tipoBatalha == 3 ? "CHEFE FINAL"
                : tipoBatalha == 4 ? "CHEFE DO VILAREJO - " +
                      Catalogo.NomesRegiao[regiaoBatalha] + " (" +
                      save.VilarejosLiberadosNaRegiao(regiaoBatalha) +
                      "/5 liberados)"
                : tipoBatalha == 2 ? "SUBCHEFE - " + Catalogo.NomesChave[regiaoBatalha - 1]
                : tipoBatalha == 1 ? (arenaEtapa >= 3 ? "ELITE DA ARENA"
                                        : "ARENA - horda " + (arenaEtapa + 1) + "/4")
                : Catalogo.NomesRegiao[regiaoBatalha];
            float ix = painelInimigo.x + 16f * e;
            float iw = painelW - retrato - 42f * e;
            GUI.Label(new Rect(ix, painelInimigo.y + 12f * e, iw, 30f * e),
                      inimigo.nome, estiloTexto);
            GUI.Label(new Rect(ix, painelInimigo.y + 46f * e, iw, 26f * e),
                      selo, estiloPequeno);
            Barra(new Rect(ix, painelInimigo.y + 80f * e, iw, 26f * e),
                  Mathf.Clamp01(hpInimigoExibido / inimigo.hpMax),
                  new Color(0.88f, 0.30f, 0.25f),
                  "HP " + Mathf.Max(0, inimigo.hp) + "/" + inimigo.hpMax);
            GUI.Label(new Rect(ix, painelInimigo.y + 114f * e, iw, 26f * e),
                      "XP " + inimigo.xp + "  Ouro " + inimigo.ouro,
                      estiloPequeno);
            // Selo do inimigo: circulo na cor da regiao com a
            // inicial (sem imagem nova; retrato dele e da outra IA)
            Rect seloRect = new Rect(painelInimigo.xMax - retrato - 12f * e,
                faixaY + (faixaH - retrato) / 2f, retrato, retrato);
            Circulo(seloRect, new Color(0.92f, 0.72f, 0.30f));
            float mSelo = retrato * 0.07f;
            Circulo(new Rect(seloRect.x + mSelo, seloRect.y + mSelo,
                             retrato - mSelo * 2f, retrato - mSelo * 2f),
                    Catalogo.CoresRegiao[Mathf.Clamp(regiaoBatalha, 0, 6)]);
            // Chama desenhada por codigo dentro do circulo
            float chama = retrato * 0.52f;
            Circulo(new Rect(seloRect.center.x - chama / 2f,
                             seloRect.center.y - chama * 0.28f,
                             chama, chama),
                    new Color(0.95f, 0.45f, 0.12f));
            Circulo(new Rect(seloRect.center.x - chama * 0.30f,
                             seloRect.y + retrato * 0.16f,
                             chama * 0.60f, chama * 0.72f),
                    new Color(0.98f, 0.62f, 0.16f));
            Circulo(new Rect(seloRect.center.x - chama * 0.20f,
                             seloRect.center.y - chama * 0.02f,
                             chama * 0.40f, chama * 0.44f),
                    new Color(1f, 0.85f, 0.35f));

            // Banner dramatico do chefe
            if (!string.IsNullOrEmpty(bannerChefe) && Time.time < bannerTimer)
            {
                float bw2 = Mathf.Min(900f * e, Screen.width * 0.9f);
                Rect banner = new Rect((Screen.width - bw2) / 2f,
                                       Screen.height * 0.30f, bw2, 110f * e);
                Painel(banner, true);
                GUI.Label(banner, bannerChefe.ToUpper(), estiloTitulo);
            }

            // Dano flutuante subindo
            int totalDanos = Mathf.Min(danoTextos.Count,
                Mathf.Min(danoPosicoes.Count,
                    Mathf.Min(danoTempos.Count, danoCores.Count)));
            for (int i = totalDanos - 1; i >= 0; i--)
            {
                float idade = Time.time - danoTempos[i];
                if (idade > 1.15f)
                {
                    danoTextos.RemoveAt(i); danoPosicoes.RemoveAt(i);
                    danoTempos.RemoveAt(i); danoCores.RemoveAt(i);
                    continue;
                }
                Vector3 telaPos = cam.WorldToScreenPoint(
                    danoPosicoes[i] + Vector3.up * idade * 2.2f);
                if (telaPos.z < 0f) continue;
                Color corAntiga = GUI.color;
                Color cor = danoCores[i];
                cor.a = 1f - idade / 1.15f;
                GUI.color = cor;
                GUI.Label(new Rect(telaPos.x - 110f * e,
                                   Screen.height - telaPos.y - 20f * e,
                                   220f * e, 40f * e),
                          danoTextos[i],
                          danoTextos[i].StartsWith("CRITICO")
                              ? estiloTitulo : estiloSubtitulo);
                GUI.color = corAntiga;
            }

            // Centro da barra: narracao em cima, 4 botoes lado a
            // lado no meio e DEFENDER quadradinho com escudo no
            // canto inferior do centro. Divisorias douradas separam
            // heroi/centro/inimigo dentro da barra unica.
            float centroX = painelHeroi.xMax + margem;
            GUI.DrawTexture(new Rect(centroX - margem / 2f,
                    faixaY + 14f * e, 2f * e, faixaH - 28f * e),
                TexCor(new Color(0.85f, 0.66f, 0.28f, 0.55f)));
            GUI.DrawTexture(new Rect(painelInimigo.x - margem / 2f,
                    faixaY + 14f * e, 2f * e, faixaH - 28f * e),
                TexCor(new Color(0.85f, 0.66f, 0.28f, 0.55f)));
            float logH = 44f * e;
            Rect painelLog = new Rect(centroX, faixaY + 8f * e,
                                      centroW, logH);
            int inicio = Mathf.Max(0, logBatalha.Count - 2);
            string textoLog = "";
            for (int i = inicio; i < logBatalha.Count; i++)
                textoLog += logBatalha[i] + "\n";
            GUI.Label(new Rect(painelLog.x + 14f * e,
                               painelLog.y + 2f * e,
                               centroW - 28f * e, logH - 4f * e),
                      textoLog, estiloPequeno);

            Rect painelAcoes = new Rect(centroX, faixaY, centroW, faixaH);
            GUI.enabled = !batalhaOcupada && !mensagemAberta && !promptAberto;
            if (mostrandoItensBatalha)
            {
                float y = painelAcoes.y + 10f * e;
                float linhaH = Mathf.Min(30f * e,
                    (faixaH - 20f * e) / (Catalogo.Itens.Length + 1));
                for (int i = 0; i < Catalogo.Itens.Length; i++)
                {
                    GUI.enabled = !batalhaOcupada && !mensagemAberta &&
                                  !promptAberto && save.QtdItem(i) > 0 && i != 4;
                    if (Botao(new Rect(painelAcoes.x + 12f * e, y,
                                       centroW - 24f * e, linhaH - 4f * e),
                              Catalogo.Itens[i].nome + "  x" + save.QtdItem(i) +
                              (i == 4 ? " (não usa em batalha)" : "")))
                    {
                        AcaoItemBatalha(i);
                    }
                    y += linhaH;
                }
                GUI.enabled = !batalhaOcupada && !mensagemAberta && !promptAberto;
                if (Botao(new Rect(painelAcoes.x + 12f * e, y,
                                   centroW - 24f * e, linhaH - 4f * e), "VOLTAR"))
                    mostrandoItensBatalha = false;
            }
            else
            {
                // 5 botoes quadrados com icone (referencia dele)
                float vao = 12f * e;
                float lado = Mathf.Min(
                    (centroW - 24f * e - vao * 4f) / 5f,
                    faixaH - 62f * e);
                float x0 = painelAcoes.center.x -
                           (lado * 5f + vao * 4f) / 2f;
                float y0 = faixaY + faixaH - 14f * e - lado;
                GUI.enabled = !batalhaOcupada && !mensagemAberta && !promptAberto;
                if (BotaoBatalha(new Rect(x0, y0, lado, lado),
                                 "ATACAR", 0))
                    AcaoAtacar(false);
                GUI.enabled = !batalhaOcupada && !mensagemAberta &&
                              !promptAberto && save.mp >= Regras.CustoMagia;
                if (BotaoBatalha(new Rect(x0 + (lado + vao), y0, lado, lado),
                                 "MAGIA (" + Regras.CustoMagia + " MP)", 1))
                    AcaoAtacar(true);
                GUI.enabled = !batalhaOcupada && !mensagemAberta && !promptAberto;
                if (BotaoBatalha(new Rect(x0 + (lado + vao) * 2f, y0, lado, lado),
                                 "DEFENDER", 2))
                    AcaoDefender();
                if (BotaoBatalha(new Rect(x0 + (lado + vao) * 3f, y0, lado, lado),
                                 "ITEM", 3))
                    mostrandoItensBatalha = true;
                GUI.enabled = !batalhaOcupada && !mensagemAberta &&
                              !promptAberto && tipoBatalha == 0;
                if (BotaoBatalha(new Rect(x0 + (lado + vao) * 4f, y0, lado, lado),
                                 tipoBatalha == 0 ? "FUGIR" : "SEM FUGA", 4))
                    AcaoFugir();
                GUI.enabled = true;
            }
            GUI.enabled = true;
        }
    }
}
