using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Mapa-mundi unico gerado por codigo, seguindo a imagem de
    // referencia do Edlu: Vilarejo Inicial no centro, Vulcao sudoeste,
    // Deserto noroeste, Ilhas da Tempestade sul, Floresta Ancia
    // sudeste, Reino de Gelo nordeste e Reino das Sombras norte,
    // atras do Portao das 5 Chaves.
    // O grafo de casas vem de Assets/Resources/Mapa/mapa.json
    // (gerado e verificado fora do Unity: 423 casas, vila com 60 e 64-69 por regiao,
    // tudo conectado, rota final so pelo portao).
    // Lote 2: mapa gigante, casas grandes, biomas bem distintos,
    // destaques das casas alcancaveis e a area interna do vilarejo
    // (afastada do mapa-mundi, mostrada/escondida conforme a tela).
    // Lote 7 (pedido dele: "mapa maior e com mais espaco entre os
    // pontos de andar, o mapa nao esta bonito"): as posicoes do
    // mapa.json sao multiplicadas por EscalaMapa na leitura (save
    // guarda id de casa, continua valido), a estrada estreitou e
    // perdeu a caixa de borda, as casas ganharam relevo e os nomes
    // gigantes flutuantes de regiao sairam do mundo.
    // ------------------------------------------------------------------
    public class MapaQuest : MonoBehaviour
    {
        public List<CasaDados> Casas = new List<CasaDados>();
        public GameObject PortaPortao;
        public const float PortaFechadaY = 4.5f;
        public const float PortaAbertaY = -4.2f;

        // Lote 7: fator do mapa-mundi. Vizinho mediano sai de
        // 11,6 m para 19,7 m (minimo 8,6 -> 14,6 m) sem tocar no
        // grafo nem no save (que guarda o id da casa).
        public const float EscalaMapa = 1.7f;

        // Posicao do desenho original (mapa.json/gerador) na escala
        // atual do mundo. Tudo que e ancorado no mapa-mundi passa
        // por aqui; vilarejo interno e arena sao areas separadas e
        // NAO escalam (so foram afastados p/ nao encostar no mapa).
        static Vector3 NoMapa(float x, float z)
        {
            return new Vector3(x * EscalaMapa, 0f, z * EscalaMapa);
        }

        // Centros dos biomas (casam com o gerador do mapa).
        public static readonly Vector3 CentroVulcao = NoMapa(-138f, -100f);
        public static readonly Vector3 CentroDeserto = NoMapa(-138f, 100f);
        public static readonly Vector3 CentroIlhas = NoMapa(0f, -178f);
        public static readonly Vector3 CentroFloresta = NoMapa(138f, -100f);
        public static readonly Vector3 CentroGelo = NoMapa(138f, 100f);
        public static readonly Vector3 CentroSombras = NoMapa(0f, 166f);
        public static readonly Vector3 CentroVilarejoInterno = new Vector3(0f, 0f, 820f);

        public class PontoInteracao
        {
            public string id;
            public string rotulo;
            public Vector3 posicao;
        }

        public readonly List<PontoInteracao> PontosVilarejo = new List<PontoInteracao>();
        // Obstaculos do vilarejo interno: x/z do centro, y = raio.
        public readonly List<Vector3> ObstaculosInterno = new List<Vector3>();

        readonly List<TextMesh> rotulos = new List<TextMesh>();
        readonly List<GameObject> destaques = new List<GameObject>();
        // Lote 6: portoes fisicos de regiao (grade que desce ao abrir),
        // posicao de cada um (cena curta da abertura) e discos das
        // casas por regiao para escurecer regiao ainda trancada.
        readonly Dictionary<int, Transform> gradesPortaoRegiao =
            new Dictionary<int, Transform>();
        readonly Dictionary<int, Vector3> posicoesPortaoRegiao =
            new Dictionary<int, Vector3>();
        readonly Dictionary<int, float> alvoGradePortao =
            new Dictionary<int, float>();
        readonly List<Renderer> discosCasa = new List<Renderer>();
        readonly List<int> regioesDiscoCasa = new List<int>();
        readonly List<TipoCasa> tiposDiscoCasa = new List<TipoCasa>();
        Transform raizMapa;
        Transform raizInterno;
        Transform raizBatalha;
        readonly List<GameObject> rastroTurno = new List<GameObject>();
        public static readonly Vector3 CentroArenaBatalha = new Vector3(0f, 0f, -820f);

        // Lote 4: materiais de agua p/ animar o offset da textura
        // (mar, rio, oasis, lagos, fontes). Compartilhados pelo
        // cache, entao sao poucos; velocidade varia por material.
        readonly List<Material> materiaisAgua = new List<Material>();
        readonly List<float> velocidadesAgua = new List<float>();

        // Ilhas (centro/raio do disco de areia): terreno, decoracao e
        // deteccao de ponte sobre a agua usam a mesma lista.
        static readonly Vector3[] IlhasCentros =
        {
            NoMapa(-36f, -146f), NoMapa(-52f, -190f),
            NoMapa(10f, -164f), NoMapa(46f, -206f),
            NoMapa(-18f, -222f), NoMapa(38f, -142f),
            NoMapa(-60f, -156f)
        };
        static readonly float[] IlhasRaios =
        {
            30f * EscalaMapa, 24f * EscalaMapa, 32f * EscalaMapa,
            25f * EscalaMapa, 21f * EscalaMapa, 22f * EscalaMapa,
            16f * EscalaMapa
        };

        void RegistrarAgua(GameObject go, float velocidade)
        {
            if (go == null) return;
            Renderer r = go.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null) return;
            if (materiaisAgua.Contains(r.sharedMaterial)) return;
            materiaisAgua.Add(r.sharedMaterial);
            velocidadesAgua.Add(velocidade);
        }

        public void DefinirMapaVisivel(bool visivel)
        {
            if (raizMapa != null) raizMapa.gameObject.SetActive(visivel);
        }

        public void DefinirVilarejoInternoVisivel(bool visivel)
        {
            if (raizInterno != null) raizInterno.gameObject.SetActive(visivel);
        }

        // Anel dourado brilhante sobre cada casa alcancavel e a
        // LIGACAO (estrada) da casa atual ate cada destino acesa,
        // para ver de onde ele esta vindo e para onde pode ir.
        // Lote 6, pedido dele: SEM setas nas bifurcacoes/caminho --
        // a estrada larga, o anel do destino e o rastro bastam.
        public void DestacarCasas(List<int> casas, int origem = -1)
        {
            LimparDestaques();
            if (casas == null) return;
            foreach (int id in casas)
            {
                if (!CasaValida(id))
                {
                    Debug.LogWarning("[Quest] destaque de casa invalida " +
                                     "pulado: " + id);
                    continue;
                }
                if (origem >= 0)
                {
                    Vector3 a = PosicaoCasa(origem);
                    Vector3 b = PosicaoCasa(id);
                    float comp = Vector3.Distance(a, b);
                    float ang = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                    var faixa = ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                        "CaminhoDestacado", (a + b) * 0.5f + new Vector3(0f, 0.40f, 0f),
                        new Vector3(1.70f, 0.10f, comp),
                        new Color(1f, 0.85f, 0.30f), 1.15f, new Vector3(0f, ang, 0f));
                    destaques.Add(faixa);
                }
                var grupo = new GameObject("DestaqueCasa" + id);
                grupo.transform.SetParent(raizMapa, false);
                grupo.transform.localPosition = PosicaoCasa(id);
                // Anel dourado largo + halo claro pulsando (sem seta).
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, grupo.transform, "Anel",
                    new Vector3(0f, 0.68f, 0f), new Vector3(5.7f, 0.10f, 5.7f),
                    new Color(1f, 0.85f, 0.25f), 1.1f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, grupo.transform, "HaloDestino",
                    new Vector3(0f, 0.78f, 0f), new Vector3(4.6f, 0.08f, 4.6f),
                    new Color(1f, 0.95f, 0.65f), 1.25f);
                destaques.Add(grupo);
            }
        }

        public void LimparDestaques()
        {
            foreach (GameObject g in destaques)
                if (g != null) Destroy(g);
            destaques.Clear();
        }

        // Rastro brilhante do turno: cada passo andado acende a
        // ligacao percorrida, mostrando de onde ele veio.
        public void MarcarRastro(int deId, int paraId)
        {
            if (!CasaValida(deId) || !CasaValida(paraId))
            {
                Debug.LogWarning("[Quest] rastro pulado (casas " + deId +
                                 " -> " + paraId + ").");
                return;
            }
            Vector3 a = PosicaoCasa(deId);
            Vector3 b = PosicaoCasa(paraId);
            float comp = Vector3.Distance(a, b);
            float ang = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            var faixa = ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                "RastroTurno", (a + b) * 0.5f + new Vector3(0f, 0.38f, 0f),
                new Vector3(1.05f, 0.08f, comp),
                new Color(0.45f, 0.95f, 1f), 0.95f, new Vector3(0f, ang, 0f));
            rastroTurno.Add(faixa);
            var ponto = ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                "RastroPonto", b + new Vector3(0f, 0.60f, 0f),
                new Vector3(1.5f, 0.08f, 1.5f),
                new Color(0.45f, 0.95f, 1f), 0.95f);
            rastroTurno.Add(ponto);
        }

        public void LimparRastro()
        {
            foreach (GameObject g in rastroTurno)
                if (g != null) Destroy(g);
            rastroTurno.Clear();
        }

        // Lote 6 (voltar devolve passos): desfazer o ultimo passo
        // apaga o rastro dele (faixa + ponto marcados em MarcarRastro).
        public void RemoverUltimoRastro()
        {
            for (int i = 0; i < 2 && rastroTurno.Count > 0; i++)
            {
                int ultimo = rastroTurno.Count - 1;
                if (rastroTurno[ultimo] != null) Destroy(rastroTurno[ultimo]);
                rastroTurno.RemoveAt(ultimo);
            }
        }

        // ---------------- Portoes de regiao (Lote 6) ----------------
        // liberadas[regiao] decide grade levantada (trancada) ou
        // afundada (aberta) e o escurecimento das casas da regiao.
        public void DefinirPortoesRegiao(bool[] liberadas)
        {
            if (liberadas == null) return;
            for (int regiao = 1; regiao <= 5; regiao++)
            {
                bool aberta = regiao < liberadas.Length && liberadas[regiao];
                Transform grade;
                if (gradesPortaoRegiao.TryGetValue(regiao, out grade) &&
                    grade != null)
                {
                    float y = aberta ? -5.4f : 0f;
                    alvoGradePortao[regiao] = y;
                    Vector3 p = grade.localPosition;
                    p.y = y;
                    grade.localPosition = p;
                }
            }
            for (int i = 0; i < discosCasa.Count; i++)
            {
                if (discosCasa[i] == null) continue;
                int regiao = regioesDiscoCasa[i];
                bool aberta = regiao <= 0 || regiao >= liberadas.Length ||
                              liberadas[regiao];
                Color cor = CorCasa(tiposDiscoCasa[i]);
                if (!aberta)
                    cor = Color.Lerp(cor, new Color(0.30f, 0.30f, 0.34f),
                                     0.62f);
                Material mat = ModelosQuest.Mat(cor, aberta ? 0.10f : 0f);
                if (mat != null) discosCasa[i].sharedMaterial = mat;
            }
        }

        // Abertura animada de um portao recem-liberado: a grade volta
        // a posicao fechada e desce devagar (LateUpdate), para a cena
        // curta mostrar o portao abrindo de verdade.
        public void AnimarAberturaPortaoRegiao(int regiao)
        {
            Transform grade;
            if (!gradesPortaoRegiao.TryGetValue(regiao, out grade) ||
                grade == null)
                return;
            Vector3 p = grade.localPosition;
            p.y = 0f;
            grade.localPosition = p;
            alvoGradePortao[regiao] = -5.4f;
        }

        public Vector3 PosicaoPortaoRegiao(int regiao)
        {
            Vector3 pos;
            if (posicoesPortaoRegiao.TryGetValue(regiao, out pos))
                return pos;
            return Vector3.zero;
        }

        // Arena de batalha em outro local (Lote 5): chao com a textura
        // do bioma, fundo de montanhas/arvores/marco da regiao e ceu
        // pela cor de fundo da camera. Recriada a cada batalha e
        // destruida ao voltar ao mapa.
        public void CriarArenaBatalha(int regiao)
        {
            DestruirArenaBatalha();
            raizBatalha = new GameObject("ArenaBatalha").transform;
            raizBatalha.SetParent(transform, false);
            raizBatalha.localPosition = CentroArenaBatalha;
            string[] chaves = { "grama_vila", "rocha_vulcao", "areia_deserto",
                "areia_clara", "grama_floresta", "neve_gelo", "sombras" };
            string chave = chaves[Mathf.Clamp(regiao, 0, 6)];
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, raizBatalha,
                "ChaoArena", new Vector3(0f, -0.25f, 6f),
                new Vector3(90f, 0.5f, 60f), chave,
                new Vector2(9f, 6f), Color.white, 0f,
                regiao == 1 ? "lava_emissivo" : regiao == 6 ? "sombras_emissivo" : null,
                0.15f, Vector3.zero);
            // Faixa clara onde os dois lutam (vista de lado)
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizBatalha, "FaixaLuta",
                new Vector3(0f, 0.06f, 0f), new Vector3(34f, 0.12f, 9f),
                new Color(0.94f, 0.86f, 0.68f), 0.12f);
            Color corFundo = Catalogo.CoresRegiao[Mathf.Clamp(regiao, 0, 6)];
            var rng = new System.Random(777 + regiao);
            for (int i = 0; i < 9; i++)
            {
                float x = -40f + i * 10f + (float)rng.NextDouble() * 3f;
                float altura = 9f + (float)rng.NextDouble() * 8f;
                if (regiao == 4 || regiao == 0)
                    ModelosQuest.Arvore(raizBatalha, new Vector3(x, 0f, 16f + (i % 3) * 4f),
                        1.6f + (float)rng.NextDouble(), corFundo, false);
                else
                    ModelosQuest.Cone(raizBatalha, "FundoArena",
                        new Vector3(x, 0f, 18f + (i % 3) * 5f),
                        6f + (float)rng.NextDouble() * 3f, altura,
                        new Color(corFundo.r * 0.75f, corFundo.g * 0.75f, corFundo.b * 0.85f),
                        9, regiao == 1 || regiao == 6 ? 0.35f : 0f);
            }
            // Pilares laterais da arena
            for (int lado = -1; lado <= 1; lado += 2)
            {
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizBatalha, "PilarArena",
                    new Vector3(17f * lado, 3.4f, 3f), new Vector3(1.5f, 6.8f, 1.5f),
                    new Color(0.78f, 0.70f, 0.58f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizBatalha, "ChamaArena",
                    new Vector3(17f * lado, 7.6f, 3f), new Vector3(1.3f, 1.3f, 1.3f),
                    corFundo, 1.1f);
            }
        }

        public void DestruirArenaBatalha()
        {
            if (raizBatalha != null) Destroy(raizBatalha.gameObject);
            raizBatalha = null;
        }

        // Marco trocavel (Lote 5): le o FBX de Decoracoes/ com o nome
        // exato prometido no LEIA-ME do pacote de referencias; sem
        // arquivo, retorna false e o provisiorio por codigo fica.
        bool TentarMarco(string nome, float altura, Vector3 pos, float rotY)
        {
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Decoracoes/" + nome, altura, nome);
            if (modelo == null) return false;
            modelo.transform.SetParent(raizMapa, false);
            modelo.transform.localPosition = pos;
            modelo.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            return true;
        }

        bool avisouCasaInvalida;
        public CasaDados Casa(int id)
        {
            if (Casas == null || Casas.Count == 0)
            {
                if (!avisouCasaInvalida)
                {
                    avisouCasaInvalida = true;
                    Debug.LogWarning("[Quest] mapa sem casas; usando casa " +
                                     "provisoria no vilarejo.");
                }
                return new CasaDados { id = 0, regiao = 0, tipo = "Vilarejo" };
            }
            if (id < 0 || id >= Casas.Count)
            {
                if (!avisouCasaInvalida)
                {
                    avisouCasaInvalida = true;
                    Debug.LogWarning("[Quest] casa invalida " + id +
                                     " (total " + Casas.Count +
                                     "); voltando a casa 0.");
                }
                return Casas[0];
            }
            return Casas[id];
        }

        bool CasaValida(int id)
        {
            return Casas != null && id >= 0 && id < Casas.Count;
        }

        public Vector3 PosicaoCasa(int id)
        {
            return Casa(id).Posicao;
        }

        public void DefinirPortaoAberto(bool aberto)
        {
            if (PortaPortao == null) return;
            Vector3 p = PortaPortao.transform.localPosition;
            p.y = aberto ? PortaAbertaY : PortaFechadaY;
            PortaPortao.transform.localPosition = p;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Quaternion rot = cam.transform.rotation;
            for (int i = 0; i < rotulos.Count; i++)
                if (rotulos[i] != null) rotulos[i].transform.rotation = rot;
            float pulo = Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) * 0.30f;
            for (int i = 0; i < destaques.Count; i++)
            {
                if (destaques[i] == null) continue;
                // So o anel do destino pulsa; a faixa da estrada fica
                // rente ao chao (antes ela tambem subia e descia).
                if (!destaques[i].name.StartsWith("DestaqueCasa")) continue;
                Vector3 p = destaques[i].transform.localPosition;
                p.y = pulo;
                destaques[i].transform.localPosition = p;
            }
            // Grades dos portoes de regiao deslizando p/ o alvo
            foreach (KeyValuePair<int, Transform> par in gradesPortaoRegiao)
            {
                if (par.Value == null) continue;
                float alvo;
                if (!alvoGradePortao.TryGetValue(par.Key, out alvo)) continue;
                Vector3 p = par.Value.localPosition;
                if (Mathf.Abs(p.y - alvo) < 0.01f) continue;
                p.y = Mathf.MoveTowards(p.y, alvo, Time.deltaTime * 3.4f);
                par.Value.localPosition = p;
            }
            // Agua correndo: so offset de textura, custo ~zero.
            for (int i = 0; i < materiaisAgua.Count; i++)
            {
                Material mat = materiaisAgua[i];
                if (mat == null) continue;
                float velocidade = i < velocidadesAgua.Count
                    ? velocidadesAgua[i] : 0.01f;
                float t = Mathf.Repeat(Time.time * velocidade, 1f);
                Vector2 offset = new Vector2(t, t * 0.6f);
                mat.mainTextureOffset = offset;
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTextureOffset("_BaseMap", offset);
            }
        }

        public void Construir()
        {
            raizMapa = new GameObject("Mapa").transform;
            raizMapa.SetParent(transform, false);

            TextAsset texto = Resources.Load<TextAsset>("Mapa/mapa");
            if (texto != null)
            {
                MapaDados dados = JsonUtility.FromJson<MapaDados>(texto.text);
                if (dados != null && dados.casas != null && dados.casas.Count > 0)
                    Casas = dados.casas;
            }
            if (Casas.Count == 0)
            {
                Debug.LogError("[Quest for Her] mapa.json nao encontrado em Resources/Mapa. " +
                               "Confira se a pasta Assets/Resources/Mapa veio junto.");
                Casas.Add(new CasaDados
                {
                    id = 0, regiao = 0, tipo = "Vilarejo", x = 0, z = 0,
                    nivel = 1, rotulo = "Vilarejo Inicial"
                });
            }

            // Lote 7: mapa maior de verdade. Escala aplicada so na
            // posicao lida do json; id/vizinhos/tipo nao mudam, entao
            // save antigo pousa na mesma casa, so mais espacada.
            foreach (CasaDados casa in Casas)
            {
                casa.x *= EscalaMapa;
                casa.z *= EscalaMapa;
            }

            // Vizinhos vindos do json: nunca nulos nem apontando
            // para casa inexistente (caminho/setas/movimento leem).
            foreach (CasaDados casa in Casas)
            {
                if (casa.vizinhos == null)
                    casa.vizinhos = new System.Collections.Generic.List<int>();
                int removidos = casa.vizinhos.RemoveAll(
                    v => v < 0 || v >= Casas.Count);
                if (removidos > 0)
                    Debug.LogWarning("[Quest] casa " + casa.id + " tinha " +
                                     removidos + " vizinho(s) invalido(s) " +
                                     "removido(s).");
            }

            PrepararTrechos();
            CriarLuzECeu();
            CriarTerrenos();
            CriarCaminhosECasas();
            CriarPortoesRegiao();
            CriarVilarejo();
            CriarPontosDeInteresse();
            CriarDecoracoes();
            CriarDetalhesChao();
            // Lote 7: sem nome gigante flutuante de regiao no mundo
            // (a foto do Lote 6 tinha "VILAREJO INICIAL" cobrindo a
            // tela). O nome da regiao vive no HUD/mapa do alto e nas
            // plaquinhas de madeira dos portoes e das casas especiais.
            CriarVilarejoInterno();
            DefinirVilarejoInternoVisivel(false);
        }

        void CriarLuzECeu()
        {
            var luzGo = new GameObject("Sol");
            luzGo.transform.SetParent(transform, false);
            luzGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            Light luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 0.86f;
            luz.color = new Color(1f, 0.94f, 0.82f);
            luz.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = new Color(0.30f, 0.34f, 0.40f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.78f, 0.88f, 0.98f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 360f;
            RenderSettings.fogEndDistance = 1050f;
        }

        // Lote 4: disco de terreno com textura procedural repetindo a
        // cada tileMetros (UV planar do topo do cilindro).
        // CORRECAO ESTRADA SUMIU (foto dele): o cilindro primitivo do
        // Unity tem altura 2 (y de -1 a 1), nao 1 como o cubo. Com
        // escala y = altura, o topo real ficava em 1,5*altura-0,06:
        // o disco interno da vila (altura 0,16) subia a 0,18 e
        // ENTERRAVA a estrada (cubo com topo em 0,16) e a juncao
        // (0,17) -- os 87 trechos do vilarejo sumiam sob a grama.
        // Escala y = altura/2 poe o topo onde o desenho pedia:
        // altura-0,06 (vila interna 0,10, abaixo da estrada).
        GameObject DiscoTextura(Vector3 centro, float raio, float altura,
                                string chaveTextura, Color tint, float tileMetros = 11f,
                                float emissivo = 0f, string chaveEmissivo = null,
                                float brilho = 0.15f)
        {
            return ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                "Terreno", centro + new Vector3(0f, altura * 0.5f - 0.06f, 0f),
                new Vector3(raio * 2f, altura * 0.5f, raio * 2f),
                chaveTextura,
                tileMetros, tint, emissivo, chaveEmissivo, brilho);
        }

        // Terreno eliptico alinhado ao eixo vilarejo->chefe da regiao.
        // Transicao em 3 degraus com a MESMA textura: fora maior e com
        // tint puxando p/ o verde da grama base, dentro na cor cheia.
        // Le como gradiente entre biomas sem material transparente.
        void DiscoBioma(Vector3 centro, string chaveTextura, Color tint,
                        float largura = 128f * EscalaMapa,
                        float comprimento = 184f * EscalaMapa,
                        float emissivo = 0f, string chaveEmissivo = null,
                        float brilho = 0.15f)
        {
            Vector3 dir = centro.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            float rotY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Color verde = new Color(0.55f, 0.78f, 0.52f);
            float[] fatores = { 1.16f, 1.08f, 1f };
            float[] alturas = { 0.12f, 0.14f, 0.16f };
            for (int i = 0; i < 3; i++)
            {
                Color tintDegrau = Color.Lerp(verde, tint, 0.35f + i * 0.325f);
                // Cilindro primitivo tem altura 2: escala y e metade
                // da altura desenhada (ver DiscoTextura).
                Vector3 escala = new Vector3(largura * fatores[i],
                                             alturas[i] * 0.5f,
                                             comprimento * fatores[i]);
                ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                    i == 2 ? "Terreno" : "TerrenoTransicao",
                    centro + new Vector3(0f, alturas[i] * 0.5f - 0.10f, 0f),
                    escala, chaveTextura, 11f, tintDegrau,
                    i == 2 ? emissivo : emissivo * 0.4f, chaveEmissivo, brilho,
                    new Vector3(0f, rotY, 0f));
            }
        }

        // Rio em anel em volta do vilarejo (referencia do Edlu): as 6
        // entradas dos biomas cruzam por ponte de madeira (ver
        // CriarCaminhosECasas). Raio escolhido p/ nao molhar casa
        // nenhuma: casas de entrada ficam em r~109 e r~128-133
        // (desenho original 64 e 75-78, vezes EscalaMapa).
        void CriarRio()
        {
            ModelosQuest.AnelTextura(raizMapa, "RioMargem", Vector3.zero,
                66.6f * EscalaMapa, 72.4f * EscalaMapa, 0.015f,
                "areia_clara", 9f, new Color(0.92f, 0.88f, 0.72f));
            GameObject rio = ModelosQuest.AnelTextura(raizMapa, "Rio",
                Vector3.zero, 67.6f * EscalaMapa, 71.4f * EscalaMapa,
                0.05f, "agua", 13f, new Color(0.85f, 0.97f, 1f), 0.75f);
            RegistrarAgua(rio, 0.016f);
        }

        void CriarTerrenos()
        {
            // Base geral (grama) cobrindo o mapa gigante
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cube, raizMapa, "ChaoBase",
                NoMapa(0f, -20f) + new Vector3(0f, -0.35f, 0f),
                new Vector3(560f * EscalaMapa, 0.5f, 640f * EscalaMapa),
                "grama_vila", 16f, new Color(0.72f, 0.82f, 0.70f));
            // Mar turquesa ao sul (Ilhas) e biomas bem distintos/separados.
            GameObject mar = DiscoTextura(CentroIlhas, 86f * EscalaMapa,
                                          0.06f, "agua", Color.white, 14f,
                                          0f, null, 0.8f);
            RegistrarAgua(mar, 0.010f);
            DiscoBioma(CentroVulcao, "rocha_vulcao", Color.white,
                       128f * EscalaMapa, 184f * EscalaMapa, 0.85f,
                       "lava_emissivo");
            DiscoBioma(CentroDeserto, "areia_deserto", Color.white);
            DiscoBioma(CentroFloresta, "grama_floresta", Color.white);
            DiscoBioma(CentroGelo, "neve_gelo", Color.white,
                       128f * EscalaMapa, 184f * EscalaMapa, 0f, null, 0.5f);
            // Praca de pedra no caminho do Portao + Sombras roxo rachado
            DiscoTextura(NoMapa(0f, 90f), 21f * EscalaMapa, 0.16f,
                         "pedra_caminho", new Color(0.85f, 0.80f, 0.95f), 8f);
            DiscoBioma(CentroSombras, "sombras", Color.white,
                       118f * EscalaMapa, 196f * EscalaMapa, 0.7f,
                       "sombras_emissivo");
            // Vila central: campo verde proprio, anel de transicao
            DiscoTextura(Vector3.zero, 68f * EscalaMapa, 0.10f, "grama_vila",
                         new Color(0.82f, 0.90f, 0.78f));
            DiscoTextura(Vector3.zero, 61f * EscalaMapa, 0.16f, "grama_vila",
                         new Color(0.86f, 0.92f, 0.84f), 9f);
            CriarRio();
            // Ilhas (areia clara + grama) sobre o mar
            for (int i = 0; i < IlhasCentros.Length; i++)
            {
                DiscoTextura(IlhasCentros[i], IlhasRaios[i], 0.22f,
                             "areia_clara", Color.white);
                DiscoTextura(IlhasCentros[i], IlhasRaios[i] * 0.80f, 0.30f,
                             "grama_vila", new Color(0.80f, 0.88f, 0.78f), 9f);
            }
            // Redemoinho ao sul das Ilhas
            for (int i = 0; i < 3; i++)
            {
                GameObject redemoinho = DiscoTextura(
                    NoMapa(2f, -246f) + new Vector3(0f, 0.02f + i * 0.02f, 0f),
                    (8f - i * 2f) * EscalaMapa, 0.08f,
                    "agua", i % 2 == 0 ? new Color(0.85f, 0.96f, 1f)
                                       : new Color(0.55f, 0.80f, 1f),
                    7f, 0.15f, null, 0.8f);
                RegistrarAgua(redemoinho, 0.03f + i * 0.012f);
            }
            var rng = new System.Random(777);
            // Pocao de lava espalhadas no Vulcao (textura emissiva como
            // superficie: brilha de verdade, nao so cor chapada)
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroVulcao, 66f * EscalaMapa, 9f);
                DiscoTextura(p, 5f + (float)rng.NextDouble() * 5.5f, 0.10f,
                             "lava_emissivo", Color.white, 6f, 1.1f,
                             "lava_emissivo", 0.4f);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroDeserto, 58f * EscalaMapa, 11f);
                DiscoTextura(p, 11.5f, 0.18f, "areia_clara",
                             new Color(0.95f, 0.90f, 0.78f));
                GameObject oasis = DiscoTextura(p, 8.6f, 0.24f, "agua",
                    new Color(0.80f, 0.96f, 1f), 8f, 0.1f, null, 0.8f);
                RegistrarAgua(oasis, 0.008f);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroGelo, 58f * EscalaMapa, 11f);
                GameObject lago = DiscoTextura(p, 10f, 0.18f, "agua",
                    new Color(0.75f, 0.90f, 1f), 9f, 0.1f, null, 0.85f);
                RegistrarAgua(lago, 0.006f);
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroFloresta, 62f * EscalaMapa, 9f);
                DiscoTextura(p, 7f, 0.18f, "grama_vila",
                             new Color(0.82f, 0.90f, 0.76f), 8f);
            }
        }

        // Textura + tint do caminho por regiao (u = largura, v = rumo).
        string TexturaCaminho(int regiao)
        {
            switch (regiao)
            {
                case 1: return "pedra_caminho"; // lajes de basalto
                case 3: return "madeira_ponte";
                case 5: return "pedra_caminho";
                case 6: return "pedra_caminho";
                default: return "terra_caminho";
            }
        }

        Color TintCaminho(int regiao)
        {
            switch (regiao)
            {
                case 1: return new Color(0.74f, 0.60f, 0.52f);
                case 2: return new Color(0.86f, 0.80f, 0.68f);
                case 4: return new Color(0.82f, 0.78f, 0.66f);
                case 5: return new Color(0.74f, 0.82f, 0.90f);
                case 6: return new Color(0.64f, 0.56f, 0.86f);
                default: return new Color(0.88f, 0.84f, 0.78f);
            }
        }

        Color CorCasa(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return new Color(0.76f, 0.17f, 0.15f);
                case TipoCasa.Evento: return new Color(0.85f, 0.66f, 0.12f);
                case TipoCasa.Bau: return new Color(0.66f, 0.42f, 0.14f);
                case TipoCasa.Neutra: return new Color(0.16f, 0.44f, 0.84f);
                case TipoCasa.EntradaVilarejo: return new Color(0.22f, 0.70f, 0.34f);
                case TipoCasa.Vilarejo: return new Color(0.80f, 0.78f, 0.70f);
                case TipoCasa.Arena: return new Color(0.84f, 0.44f, 0.10f);
                case TipoCasa.Subchefe: return new Color(0.55f, 0.10f, 0.12f);
                case TipoCasa.Portao: return new Color(0.46f, 0.24f, 0.80f);
                case TipoCasa.ChefeFinal: return new Color(0.15f, 0.10f, 0.30f);
                default: return new Color(0.72f, 0.72f, 0.70f);
            }
        }

        // Nome EXATO da imagem de interface de cada tipo de casa
        // (Resources/Interface/<nome>.png, sem extensao no Load).
        // Casa neutra e a do viajante/loja ambulante; a entrada do
        // vilarejo usa o icone de loja (mercado/ferreiro la dentro).
        public static string NomeIconeInterface(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return "IconeCasaBatalha";
                case TipoCasa.Bau: return "IconeCasaBau";
                case TipoCasa.Neutra: return "IconeCasaNeutra";
                case TipoCasa.Evento: return "IconeCasaEvento";
                case TipoCasa.EntradaVilarejo: return "IconeCasaLoja";
                case TipoCasa.Vilarejo: return "IconeCasaLoja";
                case TipoCasa.Arena: return "IconeCasaArena";
                case TipoCasa.Subchefe: return "IconeCasaChefe";
                case TipoCasa.ChefeFinal: return "IconeCasaChefe";
                case TipoCasa.Portao: return "IconePortaoTrancado";
                default: return "IconeCasaNeutra";
            }
        }

        // Icone plano do kit sobre o centro da casa. Retorna false
        // sem a imagem, para o icone 3D por codigo entrar no lugar.
        bool CriarIconeCasaImagem(CasaDados casa, TipoCasa tipo, float raio)
        {
            Material mat = ModelosQuest.MaterialInterface(
                NomeIconeInterface(tipo));
            if (mat == null) return false;
            GameObject plano = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plano.name = "IconeCasa" + casa.id;
            plano.transform.SetParent(raizMapa, false);
            // Acima do topo do disco colorido (Y=0,72) e do centro
            // (0,73): em 0,72 o icone brigava/escondia no disco.
            plano.transform.localPosition =
                casa.Posicao + new Vector3(0f, 0.86f, 0f);
            float tamanho = raio * 1.65f;
            plano.transform.localScale =
                new Vector3(tamanho / 10f, 1f, tamanho / 10f);
            Renderer r = plano.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            Collider col = plano.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return true;
        }

        string SimboloCasa(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return "X";
                case TipoCasa.Evento: return "?";
                case TipoCasa.Bau: return "$";
                case TipoCasa.Neutra: return "L";
                case TipoCasa.EntradaVilarejo: return "V";
                case TipoCasa.Vilarejo: return "V";
                case TipoCasa.Arena: return "A";
                case TipoCasa.Subchefe: return "C";
                case TipoCasa.Portao: return "P";
                case TipoCasa.ChefeFinal: return "C";
                default: return "";
            }
        }

        // Segmento cruza o anel do rio vindo de dentro? (raios do
        // desenho original vezes EscalaMapa, como em CriarRio)
        bool CruzaRio(Vector3 a, Vector3 b)
        {
            float ra = new Vector2(a.x, a.z).magnitude;
            float rb = new Vector2(b.x, b.z).magnitude;
            return Mathf.Min(ra, rb) < 67f * EscalaMapa &&
                   Mathf.Max(ra, rb) > 72f * EscalaMapa;
        }

        // Ponto sobre a agua do mar das Ilhas (fora dos discos de areia)?
        bool SobreAguaIlhas(Vector3 p)
        {
            if (Vector3.Distance(p, CentroIlhas) > 86f * EscalaMapa)
                return false;
            for (int i = 0; i < IlhasCentros.Length; i++)
                if (Vector3.Distance(p, IlhasCentros[i]) < IlhasRaios[i] * 0.92f)
                    return false;
            return true;
        }

        // Ponte de madeira: tabuas elevadas, estacas na agua e, nas
        // pontes do rio (so 6), corrimao dos dois lados. Teto de
        // objetos pensado p/ Xbox: ilhas ganham so estacas.
        void CriarPonte(Vector3 a, Vector3 b, float comprimento, float angulo,
                        bool comCorrimao)
        {
            Vector3 meio = (a + b) * 0.5f;
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, raizMapa, "Ponte",
                meio + new Vector3(0f, 0.18f, 0f),
                new Vector3(3.6f, 0.20f, comprimento), "madeira_ponte",
                new Vector2(1f, comprimento / 6f), Color.white, 0f, null, 0.2f,
                new Vector3(0f, angulo, 0f), false);
            Vector3 rumo = (b - a).normalized;
            Vector3 lado = new Vector3(rumo.z, 0f, -rumo.x);
            int pares = comCorrimao ? 4 : 2;
            for (int i = 0; i < pares; i++)
            {
                float t = (i + 0.5f) / pares;
                Vector3 baseEstaca = Vector3.Lerp(a, b, t);
                if (!comCorrimao && !SobreAguaIlhas(baseEstaca)) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                        "PonteEstaca",
                        baseEstaca + lado * (1.32f * s) + new Vector3(0f, 0.0f, 0f),
                        new Vector3(0.28f, 1.5f, 0.28f),
                        new Color(0.40f, 0.29f, 0.18f));
                }
            }
            if (!comCorrimao) return;
            for (int s = -1; s <= 1; s += 2)
            {
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "PonteCorrimao",
                    meio + lado * (1.32f * s) + new Vector3(0f, 0.82f, 0f),
                    new Vector3(0.16f, 0.16f, comprimento),
                    new Color(0.48f, 0.35f, 0.21f), 0f, new Vector3(0f, angulo, 0f));
                for (int i = 0; i <= 3; i++)
                {
                    Vector3 poste = Vector3.Lerp(a, b, i / 3f) +
                                    lado * (1.32f * s);
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                        "PontePoste", poste + new Vector3(0f, 0.55f, 0f),
                        new Vector3(0.20f, 0.85f, 0.20f),
                        new Color(0.44f, 0.32f, 0.20f));
                }
            }
        }

        void CriarCaminhosECasas()
        {
            int trechosEstrada = 0;
            int trechosPonte = 0;
            foreach (CasaDados casa in Casas)
            {
                foreach (int vizinho in casa.vizinhos)
                {
                    if (vizinho <= casa.id) continue;
                    Vector3 a = casa.Posicao;
                    Vector3 b = Casa(vizinho).Posicao;
                    Vector3 meio = (a + b) * 0.5f;
                    float comprimento = Vector3.Distance(a, b);
                    float angulo = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                    bool ponteIlhas = casa.regiao == 3 || Casa(vizinho).regiao == 3;
                    bool ponteRio = CruzaRio(a, b);
                    if (ponteIlhas || ponteRio)
                    {
                        CriarPonte(a, b, comprimento, angulo, ponteRio);
                        trechosPonte++;
                        continue;
                    }
                    int regiao = casa.regiao;
                    // Lote 7: estrada de terra/pedra ESTREITA (3,1 m,
                    // era 4,8 m sobre caixa de borda de 5,7 m -- as
                    // duas caixas retas se cruzando nas bifurcacoes
                    // eram o "tabuado" da foto). Sem caixa de borda
                    // nem acostamento: a borda suave vem da propria
                    // textura (laterais escurecidas em TexturasQuest)
                    // e as pontas somem sob o disco de juncao de cada
                    // casa, entao bifurcacao vira praca redonda.
                    // Estrada a prova de sumir: 3,8 m de largura (le
                    // na TV sem voltar a tabua de 4,8+5,7 do lote 6) e
                    // topo em Y=0,28, acima de qualquer disco de terreno
                    // (vila interna 0,10 ja corrigida, bioma 0,06,
                    // praca 0,10, grama das ilhas 0,24) e sem z-fight.
                    float trecho = Mathf.Max(2f, comprimento - 2.4f);
                    ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, raizMapa,
                        "Caminho", meio + new Vector3(0f, 0.18f, 0f),
                        new Vector3(3.8f, 0.20f, trecho),
                        TexturaCaminho(regiao),
                        new Vector2(1f, trecho / 3.4f), TintCaminho(regiao),
                        0f, null, 0.04f, new Vector3(0f, angulo, 0f), false);
                    trechosEstrada++;
                }
            }
            // Prova no Console de que as estradas foram criadas (se
            // sumirem de novo, a foto do Console diz quantas nasceram).
            Debug.Log("[Quest for Her] Estradas: " + trechosEstrada +
                      " trechos, " + trechosPonte +
                      " pontes, largura 3.8, topo Y 0.28");
            foreach (CasaDados casa in Casas)
            {
                TipoCasa tipo = casa.TipoEnum;
                bool especial = tipo == TipoCasa.Arena || tipo == TipoCasa.Subchefe ||
                                tipo == TipoCasa.Portao || tipo == TipoCasa.ChefeFinal ||
                                tipo == TipoCasa.Vilarejo;
                float raio = especial ? 2.55f : 1.95f;
                // Lote 7: casa com RELEVO de verdade (antes eram
                // discos chapados empilhados). De baixo p/ cima:
                // disco de juncao/contato com a textura da estrada
                // (cobre as pontas das estradas na bifurcacao e faz
                // a sombra de contato), base cilindrica de bronze,
                // aro dourado, topo colorido do tipo e centro creme
                // com o icone. Topo em ~0,62 m: o heroi (pe em
                // 0,10 m sobre o pedestal dourado dele) continua
                // visivel por cima, com o anel pulsante em volta.
                string texJuncao = TexturaCaminho(casa.regiao);
                if (texJuncao == "madeira_ponte") texJuncao = "terra_caminho";
                Color tintJuncao = TintCaminho(casa.regiao) * 0.82f;
                tintJuncao.a = 1f;
                ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                    "CasaJuncao" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.14f, 0f),
                    new Vector3((raio + 0.85f) * 2f, 0.12f,
                                (raio + 0.85f) * 2f),
                    texJuncao, 5f, tintJuncao, 0f, null, 0.04f,
                    Vector3.zero, false);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                    "CasaBase" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.26f, 0f),
                    new Vector3(raio * 2.16f, 0.40f, raio * 2.16f),
                    new Color(0.46f, 0.31f, 0.16f), 0.08f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                    "CasaAro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.48f, 0f),
                    new Vector3(raio * 2.02f, 0.16f, raio * 2.02f),
                    new Color(0.80f, 0.58f, 0.20f), 0.35f, Vector3.zero,
                    false);
                GameObject disco = ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    raizMapa, "Casa" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.54f, 0f),
                    new Vector3(raio * 1.82f, 0.18f, raio * 1.82f), CorCasa(tipo),
                    especial ? 0.22f : 0.10f, Vector3.zero, false);
                Renderer discoRenderer = disco.GetComponent<Renderer>();
                if (discoRenderer != null)
                {
                    discosCasa.Add(discoRenderer);
                    regioesDiscoCasa.Add(casa.regiao);
                    tiposDiscoCasa.Add(tipo);
                }
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "CasaCentro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.65f, 0f),
                    new Vector3(raio * 0.60f, 0.08f, raio * 0.60f),
                    new Color(0.80f, 0.69f, 0.50f), 0f, Vector3.zero, false);
                // Icone do tipo: imagem do kit de interface se existir
                // (Resources/Interface/IconeCasa*.png), senao o icone
                // 3D por codigo abaixo.
                bool temIconeImagem = CriarIconeCasaImagem(casa, tipo, raio);
                if (temIconeImagem)
                {
                    // icone plano ja desenhado; sem duplicar com o 3D
                }
                else if (tipo == TipoCasa.Bau)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BauCasa",
                        casa.Posicao + new Vector3(0f, 1.05f, 0f),
                        new Vector3(1.25f, 0.80f, 0.90f), new Color(0.55f, 0.36f, 0.18f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BauTampa",
                        casa.Posicao + new Vector3(0f, 1.52f, 0f),
                        new Vector3(1.35f, 0.28f, 1.00f), new Color(0.92f, 0.72f, 0.25f), 0.35f);
                }
                else if (tipo == TipoCasa.Evento)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "EventoEstrela",
                        casa.Posicao + new Vector3(0f, 1.55f, 0f),
                        new Vector3(0.85f, 0.85f, 0.85f), new Color(1f, 0.85f, 0.25f), 0.9f);
                }
                else if (tipo == TipoCasa.Neutra)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "LojaPoste",
                        casa.Posicao + new Vector3(0f, 1.4f, 0f),
                        new Vector3(0.14f, 2.2f, 0.14f), new Color(0.45f, 0.32f, 0.20f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "LojaBandeira",
                        casa.Posicao + new Vector3(0.55f, 2.25f, 0f),
                        new Vector3(1.1f, 0.62f, 0.08f), new Color(0.25f, 0.55f, 0.95f), 0.3f);
                }
                else if (tipo == TipoCasa.Batalha)
                {
                    // Espadas cruzadas simples sobre a casa vermelha
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "EspadaCasaA",
                        casa.Posicao + new Vector3(0f, 0.85f, 0f),
                        new Vector3(0.14f, 0.10f, 1.55f),
                        new Color(0.88f, 0.92f, 0.98f), 0.35f,
                        new Vector3(0f, 38f, 0f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "EspadaCasaB",
                        casa.Posicao + new Vector3(0f, 0.85f, 0f),
                        new Vector3(0.14f, 0.10f, 1.55f),
                        new Color(0.88f, 0.92f, 0.98f), 0.35f,
                        new Vector3(0f, -38f, 0f));
                }
                else if (tipo == TipoCasa.Arena || tipo == TipoCasa.Subchefe ||
                         tipo == TipoCasa.ChefeFinal)
                {
                    // Coroa/marco dourado nas casas de desafio
                    ModelosQuest.Cone(raizMapa, "MarcoDesafio",
                        casa.Posicao + new Vector3(0f, 0.68f, 0f),
                        0.85f, 1.35f, new Color(0.98f, 0.78f, 0.28f), 10, 0.65f);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "MarcoGema",
                        casa.Posicao + new Vector3(0f, 2.18f, 0f),
                        new Vector3(0.42f, 0.42f, 0.42f),
                        CorCasa(tipo), 0.8f);
                }
                if (!string.IsNullOrEmpty(casa.rotulo) &&
                    tipo != TipoCasa.Vilarejo &&
                    (especial || tipo == TipoCasa.EntradaVilarejo))
                    CriarPlaquinha(casa.rotulo, casa.Posicao, raio);
            }
        }

        // Portoes fisicos na entrada de cada regiao (Lote 6): o grafo
        // so tem UMA travessia vilarejo->regiao por regiao, entao o
        // portao no meio dessa estrada fecha a regiao de verdade
        // (junto com a regra de movimento, que nem oferece a casa).
        // O do Vulcao nasce aberto (sem grade): marca a regiao 1.
        void CriarPortoesRegiao()
        {
            foreach (CasaDados casa in Casas)
            {
                if (casa.regiao != 0) continue;
                foreach (int vizinho in casa.vizinhos)
                {
                    CasaDados destino = Casa(vizinho);
                    if (destino.regiao < 1 || destino.regiao > 5) continue;
                    CriarPortaoRegiao(destino.regiao, casa.Posicao,
                                      destino.Posicao);
                }
            }
        }

        void CriarPortaoRegiao(int regiao, Vector3 ladoVilarejo,
                               Vector3 ladoRegiao)
        {
            Vector3 meio = (ladoVilarejo + ladoRegiao) * 0.5f;
            Vector3 rumo = ladoRegiao - ladoVilarejo;
            rumo.y = 0f;
            if (rumo.sqrMagnitude < 0.01f) rumo = Vector3.forward;
            rumo.Normalize();
            float rotY = Mathf.Atan2(rumo.x, rumo.z) * Mathf.Rad2Deg;
            posicoesPortaoRegiao[regiao] = meio;

            var grupo = new GameObject("PortaoRegiao" + regiao);
            grupo.transform.SetParent(raizMapa, false);
            grupo.transform.localPosition = meio;
            grupo.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = grupo.transform;
            Color corRegiao = Catalogo.CoresRegiao[regiao];
            Color corChave = Catalogo.CoresChave[Mathf.Clamp(regiao - 2, 0, 4)];

            // FBX do Edlu se existir (Decoracoes/Portao_Regiao.fbx);
            // senao o portao bonito por codigo. A grade + cadeado por
            // codigo ficam nos dois casos: e ela que abre/fecha.
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Decoracoes/Portao_Regiao", 9.5f, "Portao_Regiao");
            if (modelo != null)
            {
                modelo.transform.SetParent(t, false);
                modelo.transform.localPosition = new Vector3(0f, 0f, 0.8f);
            }
            else
            {
                Color pedra = Color.Lerp(new Color(0.62f, 0.58f, 0.55f),
                                         corRegiao, 0.25f);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    ModelosQuest.Torre(t, new Vector3(4.4f * lado, 0f, 0f),
                        pedra, corRegiao, 8.6f, 1.55f);
                    // Tocha acesa na cor da regiao
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "TochaPortao",
                        new Vector3(3.4f * lado, 5.6f, -0.9f),
                        new Vector3(0.62f, 0.62f, 0.62f), corRegiao, 1.1f);
                    // Bandeira da regiao pendurada na torre
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "BandeiraPortao",
                        new Vector3(4.4f * lado, 6.4f, -1.05f),
                        new Vector3(1.15f, 2.3f, 0.10f), corRegiao, 0.25f);
                }
                // Arco de pedra + viga de madeira + brasao da regiao
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "ArcoPortaoRegiao",
                    new Vector3(0f, 7.9f, 0f), new Vector3(10.6f, 1.5f, 1.7f),
                    pedra);
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "VigaPortaoRegiao",
                    new Vector3(0f, 6.95f, 0f), new Vector3(9.2f, 0.55f, 1.2f),
                    new Color(0.48f, 0.34f, 0.20f));
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "BrasaoPortao",
                    new Vector3(0f, 7.9f, -0.95f),
                    new Vector3(1.7f, 0.22f, 1.7f), corRegiao, 0.55f)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "GemaPortao",
                    new Vector3(0f, 7.9f, -1.15f),
                    new Vector3(0.55f, 0.55f, 0.55f), corChave, 1.0f);
            }

            if (regiao >= 2)
            {
                // Grade de ferro que afunda ao abrir, com cadeado na
                // cor da chave que falta (a da regiao anterior).
                var grade = new GameObject("GradePortao" + regiao);
                grade.transform.SetParent(t, false);
                grade.transform.localPosition = Vector3.zero;
                Transform g = grade.transform;
                Color ferro = new Color(0.26f, 0.26f, 0.32f);
                for (int i = -3; i <= 3; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, g,
                        "BarraGrade", new Vector3(i * 1.05f, 3.1f, -0.35f),
                        new Vector3(0.20f, 6.2f, 0.20f), ferro, 0.15f);
                for (int i = 0; i < 3; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Cube, g,
                        "TravessaGrade",
                        new Vector3(0f, 1.1f + i * 2.2f, -0.35f),
                        new Vector3(7.4f, 0.34f, 0.22f), ferro, 0.15f);
                // Cadeado: imagem do kit se existir, senao por codigo
                Material matCadeado = ModelosQuest.MaterialInterface(
                    "IconePortaoTrancado");
                if (matCadeado != null)
                {
                    GameObject plano = GameObject.CreatePrimitive(
                        PrimitiveType.Quad);
                    plano.name = "CadeadoPortao";
                    plano.transform.SetParent(g, false);
                    plano.transform.localPosition =
                        new Vector3(0f, 3.4f, -0.75f);
                    plano.transform.localScale =
                        new Vector3(2.6f, 2.6f, 1f);
                    Renderer r = plano.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.sharedMaterial = matCadeado;
                        r.shadowCastingMode =
                            UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    Collider col = plano.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                }
                else
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cube, g,
                        "CadeadoCorpo", new Vector3(0f, 3.15f, -0.72f),
                        new Vector3(1.45f, 1.25f, 0.45f),
                        new Color(0.92f, 0.70f, 0.26f), 0.45f);
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, g,
                        "CadeadoArco", new Vector3(0f, 4.05f, -0.72f),
                        new Vector3(1.05f, 0.28f, 1.05f),
                        new Color(0.55f, 0.58f, 0.64f), 0.30f)
                        .transform.localRotation =
                            Quaternion.Euler(90f, 0f, 0f);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, g,
                        "CadeadoGema", new Vector3(0f, 3.15f, -1.02f),
                        new Vector3(0.52f, 0.52f, 0.52f), corChave, 1.1f);
                }
                gradesPortaoRegiao[regiao] = g;
                alvoGradePortao[regiao] = 0f;
            }

            // Placa com a ordem e o nome da regiao, virada p/ o
            // vilarejo: tabua de madeira no arco, texto pequeno
            // (Lote 7: nada de nome gigante flutuando no mundo).
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "PlacaPortaoRegiao",
                new Vector3(0f, 9.35f, -1.05f), new Vector3(7.6f, 1.35f, 0.30f),
                new Color(0.58f, 0.40f, 0.22f));
            string placa = regiao + " · " +
                Catalogo.NomesRegiao[regiao].ToUpper();
            CriarRotulo(placa, new Vector3(0f, 9.38f, -1.30f), 0.075f,
                        new Color(1f, 0.93f, 0.75f), t);
        }

        // Plaquinha de madeira baixa ao lado da casa especial
        // (entrada de regiao, arena, chefe, portao): poste + tabua
        // + texto pequeno, sem cobrir a tela nem o caminho. Fica a
        // sudeste da casa, fora do leito da estrada.
        void CriarPlaquinha(string texto, Vector3 posCasa, float raioCasa)
        {
            Vector3 pos = posCasa + new Vector3(raioCasa + 1.9f, 0f, -1.6f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                "PlaquinhaPoste", pos + new Vector3(0f, 0.85f, 0f),
                new Vector3(0.22f, 1.7f, 0.22f),
                new Color(0.48f, 0.34f, 0.20f));
            float largura = Mathf.Clamp(1.6f + texto.Length * 0.34f,
                                        3.2f, 7.2f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                "PlaquinhaTabua", pos + new Vector3(0f, 1.85f, 0f),
                new Vector3(largura, 0.95f, 0.22f),
                new Color(0.58f, 0.40f, 0.22f));
            CriarRotulo(texto, pos + new Vector3(0f, 1.88f, -0.20f),
                        0.052f, new Color(1f, 0.95f, 0.80f));
        }

        void CriarRotulo(string texto, Vector3 pos, float tamanho, Color cor,
                         Transform pai = null)
        {
            if (string.IsNullOrEmpty(texto)) return;
            var go = new GameObject("Rotulo_" + texto);
            go.transform.SetParent(pai != null ? pai : raizMapa, false);
            go.transform.localPosition = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = texto;
            tm.fontSize = 64;
            tm.characterSize = tamanho;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = cor;
            rotulos.Add(tm);
        }

        void CriarVilarejo()
        {
            Color[] telhados =
            {
                new Color(0.85f, 0.28f, 0.20f), new Color(0.35f, 0.50f, 0.85f),
                new Color(0.88f, 0.60f, 0.22f), new Color(0.42f, 0.68f, 0.35f)
            };
            // Casa grande do heroi atras do ponto inicial + placa do
            // vilarejo (plaquinha de madeira, nao nome flutuante).
            // Posicoes na escala nova: casas da vila vao ate r~88 e
            // o rio fica em r~115-121.
            if (!TentarMarco("Marco_CasaHeroi", 10f, new Vector3(0f, 0f, 20f), 180f))
                ModelosQuest.Casa(raizMapa, new Vector3(0f, 0f, 20f), 180f,
                    new Color(0.97f, 0.90f, 0.76f), new Color(0.85f, 0.28f, 0.20f), 2.5f);
            // Sem plaquinha "Vilarejo Inicial" no mundo: na foto ela
            // aparecia minuscula sob o painel do HUD, duplicando o
            // nome que ja esta no topo da tela.

            // Casinhas de telhado colorido em volta, fora das
            // estradas e das casas (anel entre a vila e o rio,
            // posicao testada contra caminho/casa, deterministico).
            var rngVila = new System.Random(13579);
            int casinhas = 0;
            for (int tentativa = 0; tentativa < 90 && casinhas < 12; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioAnel = 96f + (float)rngVila.NextDouble() * 10f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioAnel, 0f,
                                          Mathf.Sin(rad) * raioAnel);
                if (!LongeDosCaminhos(pos, 8f) || !LongeDasCasas(pos, 9f))
                    continue;
                float rotY = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                ModelosQuest.Casa(raizMapa, pos, rotY,
                    new Color(0.96f, 0.90f, 0.76f),
                    telhados[casinhas % telhados.Length],
                    1.55f + (float)rngVila.NextDouble() * 0.45f);
                casinhas++;
            }
            // Fonte deslocada do centro (o heroi nasce no centro)
            Vector3 fonte = new Vector3(22f, 0f, 22f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FonteBase",
                fonte + new Vector3(0f, 0.45f, 0f), new Vector3(4.8f, 0.9f, 4.8f),
                new Color(0.78f, 0.80f, 0.84f));
            RegistrarAgua(ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder,
                raizMapa, "FonteAgua", fonte + new Vector3(0f, 0.95f, 0f),
                new Vector3(4.2f, 0.12f, 4.2f), "agua", 3.5f,
                new Color(0.85f, 0.96f, 1f), 0.2f, null, 0.8f), 0.02f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FontePilar",
                fonte + new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 1.9f, 0.45f),
                new Color(0.78f, 0.80f, 0.84f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FonteTopo",
                fonte + new Vector3(0f, 2.7f, 0f), new Vector3(0.75f, 0.75f, 0.75f),
                new Color(0.55f, 0.87f, 1f), 0.6f);
            // Barracas de mercado no anel, longe da estrada
            int barracas = 0;
            for (int tentativa = 0; tentativa < 60 && barracas < 5; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 100f, 0f,
                                          Mathf.Sin(rad) * 100f);
                if (!LongeDosCaminhos(pos, 7f) || !LongeDasCasas(pos, 8f))
                    continue;
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "Barraca",
                    pos + new Vector3(0f, 0.95f, 0f), new Vector3(3.6f, 1.9f, 2.4f),
                    new Color(0.72f, 0.54f, 0.35f));
                ModelosQuest.Cone(raizMapa, "Toldo", pos + new Vector3(0f, 1.9f, 0f),
                    2.8f, 1.5f, telhados[barracas % telhados.Length], 4);
                barracas++;
            }
            // Lampioes ao redor da praca central, fora das estradas
            int lampioes = 0;
            for (int tentativa = 0; tentativa < 60 && lampioes < 8; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioLamp = 27f + (float)rngVila.NextDouble() * 14f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioLamp, 0f,
                                          Mathf.Sin(rad) * raioLamp);
                if (!LongeDosCaminhos(pos, 4.5f) || !LongeDasCasas(pos, 5f))
                    continue;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "LampiaoPoste",
                    pos + new Vector3(0f, 1.6f, 0f), new Vector3(0.18f, 3.2f, 0.18f),
                    new Color(0.30f, 0.28f, 0.32f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Lampiao",
                    pos + new Vector3(0f, 3.4f, 0f), new Vector3(0.62f, 0.62f, 0.62f),
                    new Color(1f, 0.88f, 0.55f), 1.0f);
                lampioes++;
            }
            // Cercas de madeira nos quintais do anel (preenche o
            // vazio novo sem bloquear caminho: longe da estrada)
            int cercas = 0;
            for (int tentativa = 0; tentativa < 80 && cercas < 12; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioCerca = 78f + (float)rngVila.NextDouble() * 26f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioCerca, 0f,
                                          Mathf.Sin(rad) * raioCerca);
                if (!LongeDosCaminhos(pos, 6f) || !LongeDasCasas(pos, 7f))
                    continue;
                CriarCerca(pos, (float)rngVila.NextDouble() * 360f);
                cercas++;
            }
            // Modelo trocavel opcional do vilarejo (centro decorativo)
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Vilarejo_Centro", 8f, "Vilarejo_Centro");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = new Vector3(-88f, 0f, 38f);
            }
        }

        // Cerca curta: 3 postes + 2 travessas (5 primitivos).
        void CriarCerca(Vector3 pos, float rotY)
        {
            var raiz = new GameObject("Cerca");
            raiz.transform.SetParent(raizMapa, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            Color madeira = new Color(0.52f, 0.38f, 0.22f);
            for (int i = -1; i <= 1; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CercaPoste",
                    new Vector3(i * 1.9f, 0.62f, 0f),
                    new Vector3(0.20f, 1.25f, 0.20f), madeira);
            for (int i = 0; i < 2; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CercaTravessa",
                    new Vector3(0f, 0.45f + i * 0.45f, 0f),
                    new Vector3(4.1f, 0.16f, 0.12f), madeira);
        }

        bool LongeDasCasas(Vector3 p, float distancia)
        {
            foreach (CasaDados casa in Casas)
            {
                float dx = casa.x - p.x;
                float dz = casa.z - p.z;
                if (dx * dx + dz * dz < distancia * distancia) return false;
            }
            return true;
        }

        CasaDados AcharCasa(TipoCasa tipo, int regiao)
        {
            foreach (CasaDados c in Casas)
                if (c.TipoEnum == tipo && c.regiao == regiao) return c;
            return null;
        }

        // Posicao do marco (castelo etc.) atras da casa, longe do vilarejo.
        Vector3 AtrasDaCasa(CasaDados casa, float distancia, out float rotY)
        {
            Vector3 dir = casa.Posicao.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            rotY = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
            return casa.Posicao + dir * distancia;
        }

        void CriarPontosDeInteresse()
        {
            float rotY;
            CasaDados chefe;

            // Marcos dos chefes: FBX de Decoracoes/ se existir, senao
            // o provisiorio por codigo (Lote 5).
            chefe = AcharCasa(TipoCasa.Subchefe, 1);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 21f, out rotY);
                if (!TentarMarco("Marco_CasteloLava", 16f, pos, rotY))
                    ModelosQuest.Castelo(raizMapa, pos, rotY,
                        new Color(0.32f, 0.25f, 0.25f), new Color(0.88f, 0.30f, 0.12f), 1.65f);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 2);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 22f, out rotY);
                if (!TentarMarco("Marco_TemploEsfinge", 14f, pos, rotY))
                    CriarTemploEsfinge(pos, rotY);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 3);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 21f, out rotY);
                if (!TentarMarco("Marco_FarolFortaleza", 17f, pos, rotY))
                    ModelosQuest.Castelo(raizMapa, pos, rotY,
                        new Color(0.58f, 0.62f, 0.66f), new Color(0.18f, 0.42f, 0.75f), 1.6f);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 4);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 20f, out rotY);
                if (!TentarMarco("Marco_ArvoreSagrada", 18f, pos, rotY))
                {
                    ModelosQuest.Arvore(raizMapa, pos, 5.8f, new Color(0.22f, 0.68f, 0.30f), false);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OrbeArvore",
                        pos + new Vector3(0f, 11f, 0f), new Vector3(1.7f, 1.7f, 1.7f),
                        new Color(0.55f, 1f, 0.60f), 1.0f);
                }
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 5);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 21f, out rotY);
                if (!TentarMarco("Marco_PalacioGelo", 17f, pos, rotY))
                {
                    ModelosQuest.Castelo(raizMapa, pos, rotY,
                        new Color(0.90f, 0.95f, 1f), new Color(0.42f, 0.70f, 0.98f), 1.7f);
                    ModelosQuest.Cone(raizMapa, "EspiraoGelo", pos + new Vector3(0f, 13f, 0f),
                        2.4f, 10f, new Color(0.75f, 0.92f, 1f), 8, 0.45f);
                }
            }

            // Arenas: marco proprio por bioma
            CriarArenaColiseu(AcharCasa(TipoCasa.Arena, 1));
            CriarRuinas(AcharCasa(TipoCasa.Arena, 2), new Color(0.85f, 0.72f, 0.48f));
            CriarFarol(AcharCasa(TipoCasa.Arena, 3));
            CriarRuinas(AcharCasa(TipoCasa.Arena, 4), new Color(0.62f, 0.66f, 0.60f));
            CriarAnfiteatroGelo(AcharCasa(TipoCasa.Arena, 5));

            CriarPortao();
            // Fortaleza final atras do trono
            CasaDados final = AcharCasa(TipoCasa.ChefeFinal, 6);
            if (final != null)
            {
                ModelosQuest.Castelo(raizMapa, final.Posicao + new Vector3(0f, 0f, 27f), 180f,
                    new Color(0.17f, 0.13f, 0.30f), new Color(0.48f, 0.20f, 0.78f), 2.6f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OlhoFortaleza",
                    final.Posicao + new Vector3(0f, 20f, 18f), new Vector3(2.4f, 2.4f, 2.4f),
                    new Color(0.75f, 0.35f, 1f), 1.1f);
            }
            CriarMontanhas();
        }

        void CriarTemploEsfinge(Vector3 pos, float rotY)
        {
            var raiz = new GameObject("TemploEsfinge");
            raiz.transform.SetParent(raizMapa, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            Color pedra = new Color(0.88f, 0.74f, 0.50f);
            ModelosQuest.Cone(t, "PiramideTemplo", new Vector3(0f, 0f, -4f), 10.5f, 11f, pedra, 4)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            for (int i = -2; i <= 2; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Coluna",
                    new Vector3(i * 2.2f, 2.2f, 3.5f), new Vector3(0.8f, 4.4f, 0.8f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Frontao", new Vector3(0f, 4.8f, 3.5f),
                new Vector3(11.5f, 0.9f, 1.6f), pedra);
            // Esfinge simples na frente
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "EsfingeCorpo", new Vector3(0f, 1.1f, 7f),
                new Vector3(2.2f, 2.2f, 5.5f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "EsfingeCabeca", new Vector3(0f, 3.1f, 9.2f),
                new Vector3(1.7f, 1.9f, 1.7f), pedra);
            ModelosQuest.Cone(t, "EsfingeCocar", new Vector3(0f, 3.9f, 9.0f), 1.25f, 1.6f,
                new Color(0.25f, 0.45f, 0.85f), 4);
        }

        void CriarArenaColiseu(CasaDados arena)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 17f, out rotArena);
            for (int i = 0; i < 14; i++)
            {
                float rad = i * Mathf.PI * 2f / 14f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 9.5f, 0f, Mathf.Sin(rad) * 9.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ColiseuParede",
                    pos + new Vector3(0f, 2.2f, 0f), new Vector3(3.4f, 4.4f, 1.0f),
                    new Color(0.72f, 0.58f, 0.44f), 0f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        void CriarRuinas(CasaDados arena, Color pedra)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 17f, out rotArena);
            var rng = new System.Random(arena.id * 31 + 7);
            for (int i = 0; i < 7; i++)
            {
                float rad = i * Mathf.PI * 2f / 7f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 9.2f, 0f, Mathf.Sin(rad) * 9.2f);
                float altura = 2.4f + (float)rng.NextDouble() * 3.8f;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "ColunaRuina",
                    pos + new Vector3(0f, altura * 0.5f, 0f), new Vector3(0.9f, altura, 0.9f), pedra);
            }
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoRuina",
                centro + new Vector3(0f, 6.6f, -7.5f), new Vector3(9.5f, 1.1f, 1.4f), pedra);
        }

        void CriarFarol(CasaDados arena)
        {
            if (arena == null) return;
            Vector3 pos = arena.Posicao + new Vector3(-10f, 0f, -6f);
            for (int i = 0; i < 4; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FarolFaixa",
                    pos + new Vector3(0f, 1.6f + i * 3.2f, 0f),
                    new Vector3(3.5f - i * 0.35f, 3.2f, 3.5f - i * 0.35f),
                    i % 2 == 0 ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.85f, 0.25f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FarolLuz",
                pos + new Vector3(0f, 14f, 0f), new Vector3(1.6f, 1.6f, 1.6f),
                new Color(1f, 0.92f, 0.55f), 1.2f);
            ModelosQuest.Cone(raizMapa, "FarolTelhado", pos + new Vector3(0f, 14.8f, 0f),
                1.9f, 2.4f, new Color(0.30f, 0.32f, 0.40f), 10);
        }

        void CriarAnfiteatroGelo(CasaDados arena)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 17f, out rotArena);
            for (int i = 0; i < 12; i++)
            {
                float rad = i * Mathf.PI * 2f / 12f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 9.5f, 0f, Mathf.Sin(rad) * 9.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BlocoGelo",
                    pos + new Vector3(0f, 1.7f, 0f), new Vector3(3.7f, 3.4f, 1.3f),
                    new Color(0.80f, 0.92f, 1f), 0.20f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        void CriarPortao()
        {
            CasaDados portao = AcharCasa(TipoCasa.Portao, 6);
            if (portao == null) return;
            Vector3 centro = portao.Posicao;
            Color pedra = new Color(0.34f, 0.31f, 0.44f);
            // Muralha para os dois lados
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "MuralhaE",
                centro + new Vector3(-27f, 3.8f, 0f), new Vector3(38f, 7.6f, 2.2f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "MuralhaD",
                centro + new Vector3(27f, 3.8f, 0f), new Vector3(38f, 7.6f, 2.2f), pedra);
            ModelosQuest.Torre(raizMapa, centro + new Vector3(-7.2f, 0f, 0f),
                pedra, new Color(0.50f, 0.22f, 0.80f), 12.5f, 2.5f);
            ModelosQuest.Torre(raizMapa, centro + new Vector3(7.2f, 0f, 0f),
                pedra, new Color(0.50f, 0.22f, 0.80f), 12.5f, 2.5f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoPortao",
                centro + new Vector3(0f, 9.8f, 0f), new Vector3(17.5f, 2.0f, 2.6f), pedra);
            // Porta que desce ao abrir (referencia guardada p/ animacao)
            PortaPortao = ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "PortaDas5Chaves",
                centro + new Vector3(0f, PortaFechadaY, 0f), new Vector3(9.4f, 9f, 1.0f),
                new Color(0.24f, 0.17f, 0.38f));
            for (int i = 0; i < 5; i++)
            {
                ModelosQuest.Primitivo(PrimitiveType.Sphere, PortaPortao.transform, "Fechadura" + i,
                    new Vector3(-0.36f + i * 0.18f, 0.05f, -0.62f),
                    new Vector3(0.10f, 0.10f, 0.10f), Catalogo.CoresChave[i], 1.0f);
            }
            // Modelo trocavel do portao no lugar certo, atras da porta
            // que desce (a animacao e as fechaduras continuam valendo).
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Portao_CincoChaves", 13f, "Portao_CincoChaves");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = centro + new Vector3(0f, 0f, 5f);
            }
        }

        void CriarMontanhas()
        {
            // Vulcao grande a oeste da regiao de lava
            ModelosQuest.ConeTextura(raizMapa, "VulcaoGrande", NoMapa(-212f, -132f),
                30f, 38f, "rocha_vulcao", new Vector2(8f, 3f), Color.white, 14,
                0.85f, "lava_emissivo");
            DiscoTextura(NoMapa(-212f, -132f) + new Vector3(0f, 37f, 0f), 7.5f, 0.7f,
                         "lava_emissivo", Color.white, 5f, 1.2f, "lava_emissivo", 0.4f);
            ModelosQuest.ConeTextura(raizMapa, "VulcaoMenor", NoMapa(-92f, -168f),
                18f, 23f, "rocha_vulcao", new Vector2(6f, 2.5f), Color.white, 12,
                0.85f, "lava_emissivo");
            DiscoTextura(NoMapa(-92f, -168f) + new Vector3(0f, 22.2f, 0f), 4.6f, 0.6f,
                         "lava_emissivo", Color.white, 4f, 1.2f, "lava_emissivo", 0.4f);
            // Montanhas das Sombras (norte) e do Gelo (nordeste)
            var rng = new System.Random(4242);
            for (int i = 0; i < 10; i++)
            {
                float x = (-72f + i * 16f + (float)rng.NextDouble() * 5f) * EscalaMapa;
                float altura = 28f + (float)rng.NextDouble() * 19f;
                ModelosQuest.ConeTextura(raizMapa, "MontanhaSombra",
                    new Vector3(x, 0f, 238f * EscalaMapa),
                    17f + (float)rng.NextDouble() * 8f, altura, "sombras",
                    new Vector2(6f, 3f), Color.white, 9, 0.6f, "sombras_emissivo");
            }
            for (int i = 0; i < 6; i++)
            {
                float x = (104f + i * 18f) * EscalaMapa;
                float altura = 22f + (float)rng.NextDouble() * 15f;
                ModelosQuest.ConeTextura(raizMapa, "MontanhaGelo",
                    new Vector3(x, 0f, 188f * EscalaMapa),
                    15f + (float)rng.NextDouble() * 7f, altura, "neve_gelo",
                    new Vector2(6f, 3f), Color.white, 9);
            }
            // Dunas do Deserto
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroDeserto, 64f * EscalaMapa, 12f);
                ModelosQuest.PrimitivoTextura(PrimitiveType.Sphere, raizMapa, "Duna",
                    p + new Vector3(0f, -1.2f, 0f),
                    new Vector3(20f + (float)rng.NextDouble() * 14f, 5.5f, 13f),
                    "areia_deserto", 9f, new Color(1f, 0.97f, 0.90f));
            }
        }

        // Ponto sorteado (seed fixa = mesmo mapa todo Play) longe
        // das casas E das estradas: decoracao nunca nasce no leito
        // do caminho nem em cima de uma casa.
        Vector3 PontoNoBioma(System.Random rng, Vector3 centro, float raio, float longeDasCasas)
        {
            for (int tentativa = 0; tentativa < 60; tentativa++)
            {
                double ang = rng.NextDouble() * Mathf.PI * 2.0;
                double dist = Mathf.Sqrt((float)rng.NextDouble()) * raio;
                Vector3 p = centro + new Vector3((float)(System.Math.Cos(ang) * dist), 0f,
                                                 (float)(System.Math.Sin(ang) * dist));
                if (!LongeDasCasas(p, longeDasCasas)) continue;
                if (!LongeDosCaminhos(p, 4.8f)) continue;
                return p;
            }
            return centro + new Vector3(raio, 0f, 0f);
        }

        // Lote 7: area 2,89x maior pede mais decoracao p/ nao
        // virar deserto verde; contagens ~1,5x as do Lote 6 com
        // teto pensado p/ Xbox (primitivos com material em cache
        // e instancing; plano nao projeta sombra).
        void CriarDecoracoes()
        {
            var rng = new System.Random(20261224);
            // Vulcao: pedras escuras, arvores mortas, cristais de lava
            for (int i = 0; i < 52; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroVulcao, 66f * EscalaMapa, 7.5f);
                int sorte = rng.Next(3);
                if (sorte == 0) ModelosQuest.Pedra(raizMapa, p, 0.8f + (float)rng.NextDouble(), new Color(0.28f, 0.24f, 0.24f));
                else if (sorte == 1) ModelosQuest.Arvore(raizMapa, p, 1.15f, new Color(0.25f, 0.20f, 0.18f), true);
                else ModelosQuest.Cone(raizMapa, "CristalLava", p, 0.55f, 2f, new Color(1f, 0.50f, 0.12f), 6, 0.8f);
            }
            // Deserto: cactos, palmeiras, pedras de areia, piramides pequenas
            for (int i = 0; i < 52; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroDeserto, 66f * EscalaMapa, 7.5f);
                int sorte = rng.Next(4);
                if (sorte == 0) CriarCacto(p);
                else if (sorte == 1) CriarPalmeira(p);
                else if (sorte == 2) ModelosQuest.Pedra(raizMapa, p, 0.7f + (float)rng.NextDouble(), new Color(0.82f, 0.68f, 0.45f));
                else ModelosQuest.Cone(raizMapa, "PiramidePequena", p, 3f, 3.2f, new Color(0.88f, 0.74f, 0.50f), 4)
                        .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            // Ilhas: palmeiras e pedras nas ilhas, barcos no mar
            for (int i = 0; i < 40; i++)
            {
                int ilha = rng.Next(IlhasCentros.Length - 1);
                Vector3 p = PontoNoBioma(rng, IlhasCentros[ilha],
                                         IlhasRaios[ilha] * 0.72f, 7.2f);
                if (rng.Next(2) == 0) CriarPalmeira(p);
                else ModelosQuest.Pedra(raizMapa, p, 0.6f + (float)rng.NextDouble() * 0.7f, new Color(0.60f, 0.62f, 0.65f));
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = NoMapa(-44f + i * 28f, -238f + (i % 2) * 40f);
                CriarBarco(p, rng.Next(360));
            }
            // Floresta: arvores, cogumelos, flores
            for (int i = 0; i < 72; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroFloresta, 66f * EscalaMapa, 7.2f);
                int sorte = rng.Next(4);
                if (sorte <= 1)
                    ModelosQuest.Arvore(raizMapa, p, 1.4f + (float)rng.NextDouble() * 0.95f,
                        new Color(0.20f + (float)rng.NextDouble() * 0.15f, 0.55f, 0.28f), rng.Next(3) == 0);
                else if (sorte == 2) CriarCogumelo(p);
                else ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Flor",
                        p + new Vector3(0f, 0.35f, 0f), new Vector3(0.5f, 0.5f, 0.5f),
                        new Color(0.95f, 0.55f + (float)rng.NextDouble() * 0.3f, 0.75f), 0.3f);
            }
            // Gelo: pinheiros nevados, cristais, pedras de neve
            for (int i = 0; i < 54; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroGelo, 66f * EscalaMapa, 7.5f);
                int sorte = rng.Next(3);
                if (sorte == 0) ModelosQuest.Arvore(raizMapa, p, 1.35f + (float)rng.NextDouble() * 0.85f, new Color(0.55f, 0.78f, 0.72f), true);
                else if (sorte == 1) ModelosQuest.Cone(raizMapa, "CristalGelo", p, 0.65f, 2.7f, new Color(0.70f, 0.92f, 1f), 6, 0.45f);
                else ModelosQuest.Pedra(raizMapa, p, 0.8f + (float)rng.NextDouble(), new Color(0.92f, 0.96f, 1f));
            }
            // Sombras: arvores mortas, cristais roxos, pedras escuras
            for (int i = 0; i < 52; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroSombras, 52f * EscalaMapa, 7.5f);
                int sorte = rng.Next(3);
                if (sorte == 0) ModelosQuest.Arvore(raizMapa, p, 1.25f, new Color(0.20f, 0.16f, 0.30f), true);
                else if (sorte == 1) ModelosQuest.Cone(raizMapa, "CristalSombra", p, 0.6f, 2.5f, new Color(0.65f, 0.35f, 1f), 6, 0.8f);
                else ModelosQuest.Pedra(raizMapa, p, 0.8f + (float)rng.NextDouble(), new Color(0.30f, 0.28f, 0.40f));
            }
            // Vilarejo por dentro do rio: arvores nos quintais
            for (int i = 0; i < 30; i++)
            {
                Vector3 p = PontoNoBioma(rng, Vector3.zero,
                                         64f * EscalaMapa, 7.5f);
                if (p.magnitude > 66f * EscalaMapa) continue;
                ModelosQuest.Arvore(raizMapa, p,
                    1.25f + (float)rng.NextDouble() * 0.6f,
                    new Color(0.35f, 0.70f, 0.35f), rng.Next(2) == 0);
            }
            // Arredores do vilarejo, fora do rio: arvores
            for (int i = 0; i < 22; i++)
            {
                Vector3 p = PontoNoBioma(rng, Vector3.zero, 82f * EscalaMapa, 7.5f);
                if (p.magnitude < 73f * EscalaMapa) continue; // nao plantar no rio
                ModelosQuest.Arvore(raizMapa, p, 1.3f, new Color(0.35f, 0.70f, 0.35f), rng.Next(2) == 0);
            }
            // Cabanas de lenhador na Floresta e tendas no Deserto:
            // casinha decorativa longe de estrada/casa.
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroFloresta,
                                         58f * EscalaMapa, 10f);
                ModelosQuest.Casa(raizMapa, p, rng.Next(360),
                    new Color(0.80f, 0.66f, 0.48f),
                    new Color(0.42f, 0.55f, 0.30f), 1.35f);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = PontoNoBioma(rng, CentroDeserto,
                                         58f * EscalaMapa, 10f);
                ModelosQuest.Cone(raizMapa, "TendaDeserto", p, 2.6f, 2.8f,
                    new Color(0.92f, 0.80f, 0.58f), 8);
            }
        }

        // ---------------- Lote 4: detalhes no chao ----------------
        // Flores, tufos, pedrinhas e cristais miudos por bioma, com
        // teto total (~330 objetos de 1 primitivo cada no Lote 7)
        // p/ Xbox e longe das casas e dos caminhos p/ nao poluir a
        // rota. Os trechos de estrada sao preparados logo na
        // Construir: terreno, vilarejo e decoracao tambem usam
        // LongeDosCaminhos p/ nao nascer em cima da estrada.
        readonly List<Vector3> trechosA = new List<Vector3>();
        readonly List<Vector3> trechosB = new List<Vector3>();

        void PrepararTrechos()
        {
            trechosA.Clear();
            trechosB.Clear();
            foreach (CasaDados casa in Casas)
                foreach (int vizinho in casa.vizinhos)
                    if (vizinho > casa.id)
                    {
                        trechosA.Add(casa.Posicao);
                        trechosB.Add(Casa(vizinho).Posicao);
                    }
        }

        bool LongeDosCaminhos(Vector3 p, float distancia)
        {
            for (int i = 0; i < trechosA.Count; i++)
            {
                Vector3 a = trechosA[i];
                Vector3 ab = trechosB[i] - a;
                float t = ab.sqrMagnitude < 0.001f ? 0f
                    : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector3 perto = a + ab * t;
                float dx = p.x - perto.x;
                float dz = p.z - perto.z;
                if (dx * dx + dz * dz < distancia * distancia) return false;
            }
            return true;
        }

        Vector3 PontoDetalhe(System.Random rng, Vector3 centro, float raio)
        {
            for (int tentativa = 0; tentativa < 24; tentativa++)
            {
                Vector3 p = PontoNoBioma(rng, centro, raio, 4.6f);
                if (LongeDosCaminhos(p, 3.4f)) return p;
            }
            return Vector3.zero; // sem lugar bom: quem chama pula
        }

        void CriarDetalhesChao()
        {
            var rng = new System.Random(20261225);
            Color[] flores =
            {
                new Color(0.98f, 0.55f, 0.70f), new Color(1f, 0.85f, 0.30f),
                Color.white, new Color(0.75f, 0.55f, 1f)
            };
            // Vilarejo + margens do rio: flores e tufos
            for (int i = 0; i < 72; i++)
            {
                Vector3 p = PontoDetalhe(rng, Vector3.zero, 60f * EscalaMapa);
                if (p == Vector3.zero) continue;
                if (rng.Next(2) == 0)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FlorChao",
                        p + new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.42f, 0.42f),
                        flores[rng.Next(flores.Length)], 0.35f);
                else
                    ModelosQuest.Cone(raizMapa, "TufoGrama", p, 0.38f, 0.65f,
                        new Color(0.35f, 0.72f, 0.28f), 7);
            }
            // Floresta: cogumelos miudos, flores e tufos escuros
            for (int i = 0; i < 64; i++)
            {
                Vector3 p = PontoDetalhe(rng, CentroFloresta, 64f * EscalaMapa);
                if (p == Vector3.zero) continue;
                int sorte = rng.Next(3);
                if (sorte == 0)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FlorChao",
                        p + new Vector3(0f, 0.30f, 0f), new Vector3(0.40f, 0.40f, 0.40f),
                        flores[rng.Next(flores.Length)], 0.35f);
                else if (sorte == 1)
                    ModelosQuest.Cone(raizMapa, "TufoGrama", p, 0.42f, 0.75f,
                        new Color(0.16f, 0.46f, 0.20f), 7);
                else
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "CogumeloMiudo",
                        p + new Vector3(0f, 0.28f, 0f), new Vector3(0.55f, 0.45f, 0.55f),
                        new Color(0.85f, 0.35f, 0.28f), 0.2f);
            }
            // Deserto: pedrinhas e ossos claros
            for (int i = 0; i < 38; i++)
            {
                Vector3 p = PontoDetalhe(rng, CentroDeserto, 64f * EscalaMapa);
                if (p == Vector3.zero) continue;
                ModelosQuest.Pedra(raizMapa, p, 0.35f + (float)rng.NextDouble() * 0.4f,
                    rng.Next(2) == 0 ? new Color(0.80f, 0.66f, 0.45f)
                                     : new Color(0.94f, 0.90f, 0.80f));
            }
            // Vulcao: pedras escuras e cristais de lava miudos
            for (int i = 0; i < 38; i++)
            {
                Vector3 p = PontoDetalhe(rng, CentroVulcao, 64f * EscalaMapa);
                if (p == Vector3.zero) continue;
                if (rng.Next(2) == 0)
                    ModelosQuest.Pedra(raizMapa, p, 0.4f + (float)rng.NextDouble() * 0.4f,
                        new Color(0.25f, 0.21f, 0.21f));
                else
                    ModelosQuest.Cone(raizMapa, "CristalLavaMiudo", p, 0.30f, 0.9f,
                        new Color(1f, 0.52f, 0.14f), 6, 0.9f);
            }
            // Gelo: pedras de neve e cristais miudos
            for (int i = 0; i < 44; i++)
            {
                Vector3 p = PontoDetalhe(rng, CentroGelo, 64f * EscalaMapa);
                if (p == Vector3.zero) continue;
                if (rng.Next(2) == 0)
                    ModelosQuest.Pedra(raizMapa, p, 0.4f + (float)rng.NextDouble() * 0.4f,
                        new Color(0.93f, 0.96f, 1f));
                else
                    ModelosQuest.Cone(raizMapa, "CristalGeloMiudo", p, 0.32f, 1.1f,
                        new Color(0.72f, 0.92f, 1f), 6, 0.5f);
            }
            // Sombras: cristais roxos miudos e pedras escuras
            for (int i = 0; i < 38; i++)
            {
                Vector3 p = PontoDetalhe(rng, CentroSombras, 50f * EscalaMapa);
                if (p == Vector3.zero) continue;
                if (rng.Next(2) == 0)
                    ModelosQuest.Cone(raizMapa, "CristalSombraMiudo", p, 0.32f, 1.0f,
                        new Color(0.68f, 0.38f, 1f), 6, 0.9f);
                else
                    ModelosQuest.Pedra(raizMapa, p, 0.4f + (float)rng.NextDouble() * 0.4f,
                        new Color(0.30f, 0.27f, 0.42f));
            }
            // Ilhas: conchas e pedrinhas na areia
            for (int i = 0; i < 30; i++)
            {
                int ilha = rng.Next(IlhasCentros.Length);
                Vector3 p = PontoDetalhe(rng, IlhasCentros[ilha],
                                         IlhasRaios[ilha] * 0.85f);
                if (p == Vector3.zero) continue;
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Concha",
                    p + new Vector3(0f, 0.30f, 0f), new Vector3(0.45f, 0.28f, 0.45f),
                    rng.Next(2) == 0 ? new Color(1f, 0.82f, 0.82f) : Color.white, 0.15f);
            }
        }

        void CriarCacto(Vector3 pos)
        {
            Color verde = new Color(0.30f, 0.62f, 0.35f);
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "Cacto",
                pos + new Vector3(0f, 1.1f, 0f), new Vector3(0.55f, 1.1f, 0.55f), verde);
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "CactoBraco",
                pos + new Vector3(0.55f, 1.35f, 0f), new Vector3(0.32f, 0.55f, 0.32f), verde);
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "CactoBraco2",
                pos + new Vector3(-0.55f, 1.1f, 0f), new Vector3(0.32f, 0.45f, 0.32f), verde);
        }

        void CriarPalmeira(Vector3 pos)
        {
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "PalmeiraTronco",
                pos + new Vector3(0.35f, 1.7f, 0f), new Vector3(0.30f, 3.4f, 0.30f),
                new Color(0.55f, 0.42f, 0.28f), 0f, new Vector3(0f, 0f, -12f));
            for (int i = 0; i < 5; i++)
            {
                float rad = i * Mathf.PI * 2f / 5f;
                Vector3 folha = pos + new Vector3(0.7f + Mathf.Cos(rad) * 1.15f, 3.55f, Mathf.Sin(rad) * 1.15f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "PalmeiraFolha",
                    folha, new Vector3(2.0f, 0.28f, 0.65f), new Color(0.30f, 0.72f, 0.35f),
                    0f, new Vector3(0f, -rad * Mathf.Rad2Deg, 0f));
            }
        }

        void CriarCogumelo(Vector3 pos)
        {
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "CogumeloCaule",
                pos + new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 1.1f, 0.55f),
                new Color(0.94f, 0.90f, 0.80f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "CogumeloChapeu",
                pos + new Vector3(0f, 1.25f, 0f), new Vector3(1.7f, 0.85f, 1.7f),
                new Color(0.85f, 0.28f, 0.22f));
        }

        void CriarBarco(Vector3 pos, float rotY)
        {
            var raiz = new GameObject("Barco");
            raiz.transform.SetParent(raizMapa, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Casco", new Vector3(0f, 0.45f, 0f),
                new Vector3(1.5f, 0.9f, 4.2f), new Color(0.48f, 0.34f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Mastro", new Vector3(0f, 2.4f, 0f),
                new Vector3(0.14f, 4f, 0.14f), new Color(0.40f, 0.30f, 0.20f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Vela", new Vector3(0f, 2.7f, 0.12f),
                new Vector3(2.2f, 2.6f, 0.08f), new Color(0.96f, 0.94f, 0.88f));
        }

        // ---------------- Vilarejo por dentro (Lote 2) ----------------
        // Area 3D afastada do mapa-mundi: o heroi anda livre, entra nos
        // servicos e conversa em casa. Escondida fora dessa tela.
        void CriarVilarejoInterno()
        {
            raizInterno = new GameObject("VilarejoInterno").transform;
            raizInterno.SetParent(transform, false);
            raizInterno.localPosition = CentroVilarejoInterno;
            Transform t = raizInterno;

            // Chao, praca e caminhos em cruz
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, t, "ChaoInterno",
                new Vector3(0f, 0.02f, 0f), new Vector3(72f, 0.10f, 72f),
                "grama_vila", 9f, new Color(0.86f, 0.92f, 0.84f));
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, t, "Praca",
                new Vector3(0f, 0.10f, 0f), new Vector3(17f, 0.10f, 17f),
                "calcamento", 8f, new Color(0.88f, 0.84f, 0.78f));
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, t, "CaminhoNS",
                new Vector3(0f, 0.09f, 0f), new Vector3(4.4f, 0.08f, 58f),
                "terra_caminho", new Vector2(1f, 58f / 4.6f),
                new Color(0.88f, 0.84f, 0.78f), 0f, null, 0.04f);
            // Girado 90 graus p/ o u da textura atravessar a largura
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, t, "CaminhoLO",
                new Vector3(0f, 0.09f, 0f), new Vector3(4.4f, 0.08f, 58f),
                "terra_caminho", new Vector2(1f, 58f / 4.6f),
                new Color(0.88f, 0.84f, 0.78f), 0f, null, 0.04f,
                new Vector3(0f, 90f, 0f));

            // Predios dos servicos + casa do heroi
            PredioInterno(t, "mercado", "Mercado", new Vector3(-17f, 0f, 12f), 18f,
                          new Color(0.88f, 0.55f, 0.22f));
            PredioInterno(t, "ferreiro", "Ferreiro", new Vector3(17f, 0f, 12f), -18f,
                          new Color(0.45f, 0.48f, 0.58f));
            PredioInterno(t, "hospedaria", "Hospedaria", new Vector3(-17f, 0f, -13f), 162f,
                          new Color(0.35f, 0.55f, 0.88f));
            PredioInterno(t, "taverna", "Taverna", new Vector3(17f, 0f, -13f), -162f,
                          new Color(0.42f, 0.68f, 0.35f));
            PredioInterno(t, "banco", "Banco", new Vector3(-27f, 0f, -1f), 90f,
                          new Color(0.92f, 0.75f, 0.28f));
            PredioInterno(t, "casa", "Sua Casa", new Vector3(0f, 0f, 22f), 180f,
                          new Color(0.85f, 0.28f, 0.20f), 3.0f);
            // Coracao sobre a casa do heroi
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "CoracaoCasa",
                new Vector3(0f, 11.6f, 22f), new Vector3(1.5f, 1.5f, 0.8f),
                new Color(0.92f, 0.25f, 0.35f), 0.7f);
            ModelosQuest.Cone(t, "CoracaoCasaPonta", new Vector3(0f, 11.2f, 22f),
                0.65f, 1.5f, new Color(0.92f, 0.25f, 0.35f), 10, 0.7f)
                .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);

            // Fonte da praca
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "FonteBase",
                new Vector3(0f, 0.5f, 0f), new Vector3(5.2f, 1.0f, 5.2f),
                new Color(0.78f, 0.80f, 0.84f));
            RegistrarAgua(ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder,
                t, "FonteAgua", new Vector3(0f, 1.05f, 0f),
                new Vector3(4.6f, 0.14f, 4.6f), "agua", 4f,
                new Color(0.85f, 0.96f, 1f), 0.2f, null, 0.8f), 0.02f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "FontePilar",
                new Vector3(0f, 1.7f, 0f), new Vector3(0.5f, 2.2f, 0.5f),
                new Color(0.78f, 0.80f, 0.84f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "FonteTopo",
                new Vector3(0f, 3.1f, 0f), new Vector3(0.9f, 0.9f, 0.9f),
                new Color(0.55f, 0.87f, 1f), 0.7f);
            ObstaculosInterno.Add(new Vector3(0f, 3.2f, 0f));

            // Arco de saida ao sul
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "SaidaPosteE",
                new Vector3(-3.4f, 2.6f, -26f), new Vector3(0.7f, 5.2f, 0.7f),
                new Color(0.52f, 0.38f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "SaidaPosteD",
                new Vector3(3.4f, 2.6f, -26f), new Vector3(0.7f, 5.2f, 0.7f),
                new Color(0.52f, 0.38f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "SaidaPlaca",
                new Vector3(0f, 5.6f, -26f), new Vector3(8.6f, 1.5f, 0.4f),
                new Color(0.58f, 0.40f, 0.22f));
            CriarRotulo("Sair do Vilarejo", new Vector3(0f, 5.65f, -25.6f), 0.12f,
                        new Color(1f, 0.95f, 0.80f), t);
            PontosVilarejo.Add(new PontoInteracao
            {
                id = "sair", rotulo = "Sair do Vilarejo",
                posicao = CentroVilarejoInterno + new Vector3(0f, 0f, -24f)
            });

            // Arvores, lampioes, cercas e flores (acolhedor, com teto)
            var rng = new System.Random(98765);
            for (int i = 0; i < 16; i++)
            {
                float rad = i * Mathf.PI * 2f / 16f + 0.19f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 31f, 0f, Mathf.Sin(rad) * 31f);
                ModelosQuest.Arvore(t, pos, 1.25f + (float)rng.NextDouble() * 0.5f,
                    new Color(0.32f, 0.72f, 0.34f), i % 3 == 0);
                ObstaculosInterno.Add(new Vector3(pos.x, 1.1f, pos.z));
            }
            for (int i = 0; i < 8; i++)
            {
                float rad = (22f + i * 45f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 10.5f, 0f, Mathf.Sin(rad) * 10.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "LampiaoPoste",
                    pos + new Vector3(0f, 1.7f, 0f), new Vector3(0.20f, 3.4f, 0.20f),
                    new Color(0.30f, 0.28f, 0.32f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Lampiao",
                    pos + new Vector3(0f, 3.6f, 0f), new Vector3(0.66f, 0.66f, 0.66f),
                    new Color(1f, 0.88f, 0.55f), 1.1f);
            }
            for (int i = 0; i < 22; i++)
            {
                Vector3 pos = new Vector3((float)(rng.NextDouble() * 56.0 - 28.0), 0f,
                                          (float)(rng.NextDouble() * 56.0 - 28.0));
                if (pos.magnitude < 10f) continue;
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "FlorInterno",
                    pos + new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.62f, 0.62f),
                    new Color(0.95f, 0.55f + (float)rng.NextDouble() * 0.35f, 0.78f), 0.35f);
            }
            // Barracas do mercado
            for (int i = 0; i < 3; i++)
            {
                Vector3 pos = new Vector3(-11f + i * 5.5f, 0f, 7.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "BarracaInterno",
                    pos + new Vector3(0f, 0.85f, 0f), new Vector3(3.0f, 1.7f, 2.0f),
                    new Color(0.72f, 0.54f, 0.35f));
                ModelosQuest.Cone(t, "ToldoInterno", pos + new Vector3(0f, 1.7f, 0f),
                    2.4f, 1.3f, new Color(0.88f, 0.45f, 0.25f), 4);
            }
        }

        void PredioInterno(Transform t, string id, string nome, Vector3 pos,
                           float rotY, Color telhado, float escala = 2.6f)
        {
            ModelosQuest.Casa(t, pos, rotY, new Color(0.97f, 0.91f, 0.77f),
                              telhado, escala);
            CriarRotulo(nome, pos + new Vector3(0f, 4.1f * escala, 0f), 0.14f,
                        Color.white, t);
            Vector3 frente = pos.normalized;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            Vector3 ponto = pos - frente * 6.2f;
            PontosVilarejo.Add(new PontoInteracao
            {
                id = id,
                rotulo = id == "casa" ? "Entrar em casa e conversar" : nome,
                posicao = CentroVilarejoInterno + ponto
            });
            ObstaculosInterno.Add(new Vector3(pos.x, 4.9f, pos.z));
        }

    }
}
