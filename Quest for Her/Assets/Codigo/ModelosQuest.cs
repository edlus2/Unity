using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Modelos 3D: tenta carregar o FBX do Edlu de
    // Assets/Resources/Modelos3D/... e, se nao existir, monta um modelo
    // provisorio com primitivas. Trocar pelo modelo definitivo e so
    // colocar o FBX com o nome exato na pasta certa (ver LEIA-ME de
    // Modelos3D) - nenhum codigo precisa mudar.
    // Convencao: modelo olhando para +Z, pe no chao (Y=0). O codigo
    // normaliza altura e origem de forma defensiva.
    // ------------------------------------------------------------------
    public static class ModelosQuest
    {
        // Se algum FBX entrar de costas no teste, ajustar aqui (graus em Y).
        public const float RotacaoModeloY = 0f;

        static readonly Dictionary<string, Material> CacheMateriais = new Dictionary<string, Material>();
        static readonly Dictionary<int, Mesh> CacheCones = new Dictionary<int, Mesh>();
        // Lote 6: imagens de interface de Resources/Interface/ (kit de
        // PNGs que o Edlu extrai nas pastas, como no Orbit). Cache
        // limpo a cada Play junto com o resto: sem isto, textura da
        // sessao anterior destruida volta magenta e PNG recem-extraido
        // nao aparece ate reiniciar o Editor.
        static readonly Dictionary<string, Texture2D> CacheInterface =
            new Dictionary<string, Texture2D>();
        static readonly HashSet<string> InterfaceAusente = new HashSet<string>();
        static readonly Dictionary<string, Material> CacheMaterialInterface =
            new Dictionary<string, Material>();
        static Shader shaderBase;
        static Shader shaderTransparente;
        // Lote 11 (desempenho/Xbox): malha embutida de cada primitiva
        // guardada uma vez so. Antes cada Primitivo usava
        // CreatePrimitive, que nasce com Collider p/ logo em seguida
        // ser destruido (nenhum codigo usa Physics/Raycast/Collider
        // nos primitivos). Agora o objeto nasce so com MeshFilter +
        // MeshRenderer compartilhando a MESMA malha embutida: visual
        // identico, sem criar/destruir componente a toa.
        static readonly Dictionary<PrimitiveType, Mesh> CacheMalhasPrimitivas =
            new Dictionary<PrimitiveType, Mesh>();
        // Lote 11: prefab FBX (e a ausencia dele) em cache. Sem FBX
        // extraido, cada batalha/previa repetia Resources.Load que
        // falhava; com o cache, a busca acontece 1x por caminho por
        // Play. LimparCaches limpa, entao FBX recem-extraido aparece
        // no proximo Play (mesma regra da interface).
        static readonly Dictionary<string, GameObject> CachePrefabs =
            new Dictionary<string, GameObject>();
        static readonly HashSet<string> PrefabsAusentes =
            new HashSet<string>();
        // Lote 16/17 (modelos de pacotes): o Edlu apagou o pacote
        // inteiro do repositorio e so entram os modelos escolhidos
        // dos pacotes que ele mandou, extraidos do
        // QuestForHer_ModelosPacotes.zip em
        // Resources/Modelos3D/Pacotes/ (TinyFantasy, CartoonNature,
        // VilaFantasia, VilaDeserto, Pinheiros, Pandazole e
        // Recompensas, cada um com material/textura junto). O
        // codigo carrega em runtime no PC dele e quem chama usa o
        // provisorio se voltar null. Cache por nome do prefab (sem
        // depender da subpasta), indice do LoadAll feito 1x por
        // Play, materiais refeitos pelo codigo (nunca o material
        // original, risco rosa/branco) e logs 1x por prefab. Tudo
        // limpo em LimparCaches, como os demais.
        const string PastaPacote = "Modelos3D/Pacotes";
        static readonly Dictionary<string, GameObject> CachePacote =
            new Dictionary<string, GameObject>(
                System.StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, Material>
            CacheMateriaisPacote = new Dictionary<string, Material>();
        static readonly HashSet<string> PacoteLogAchado =
            new HashSet<string>();
        static readonly HashSet<string> PacoteLogFaltando =
            new HashSet<string>();
        static readonly HashSet<string> PacoteLogAviso =
            new HashSet<string>();
        static readonly HashSet<string> PacoteLogMaterial =
            new HashSet<string>();
        static bool pacoteIndexado;
        static int pacoteInstancias;
        // Contadores do Lote 11 p/ o log de contagem no Console
        // (RegistrarContagemDesempenho). Zerados em LimparCaches,
        // que o bootstrap chama antes de construir o mapa.
        static int materiaisCriados;
        static int materiaisReutilizados;
        static int primitivosCriados;
        static int objetosConeCriados;
        static int malhasConeCriadas;
        static int aneisCriados;
        static int prefabsCarregados;
        static int prefabsReutilizados;
        static int prefabsAusentesEvitados;

        public static int MateriaisCriados { get { return materiaisCriados; } }
        public static int MateriaisReutilizados
        { get { return materiaisReutilizados; } }
        public static int PrimitivosCriados { get { return primitivosCriados; } }
        public static int MateriaisEmCache { get { return CacheMateriais.Count; } }

        // Resumo de uma linha p/ Console (coordenador chama apos
        // mapa.Construir() e/ou ao abrir a pausa). Nao cria nada.
        public static string ResumoDesempenho()
        {
            return "[Quest for Her] Desempenho: materiais " +
                materiaisCriados + " criados / " +
                materiaisReutilizados + " reutilizados (cache " +
                CacheMateriais.Count + " + interface " +
                CacheMaterialInterface.Count + "), primitivos " +
                primitivosCriados + ", cones " + objetosConeCriados +
                " (malhas " + malhasConeCriadas + "), aneis " +
                aneisCriados + ", malhas primitivas em cache " +
                CacheMalhasPrimitivas.Count + ", prefabs " +
                prefabsCarregados + " carregados / " +
                prefabsReutilizados + " reutilizados / " +
                prefabsAusentesEvitados + " ausentes sem nova busca, " +
                "pacote " + CachePacote.Count + " prefab(s) em cache" +
                " / " + pacoteInstancias + " instancia(s) / " +
                CacheMateriaisPacote.Count + " material(is), " +
                TexturasQuest.ResumoDesempenho() + ".";
        }

        public static void RegistrarContagemDesempenho()
        {
            Debug.Log(ResumoDesempenho());
        }

        // CORRECAO DO MAPA ROXO (foto do Edlu): ao sair do Play e entrar
        // de novo no Editor sem recarregar o dominio, estes caches
        // estaticos sobrevivem, mas os materiais/malhas criados na
        // sessao anterior foram destruidos. Devolver material destruido
        // renderiza magenta (roxo) em tudo. Por isso o bootstrap limpa
        // os caches a cada Play e Mat/Cone tambem detectam objeto
        // destruido (== null do Unity) e recriam na hora.
        public static void LimparCaches()
        {
            CacheMateriais.Clear();
            CacheCones.Clear();
            CacheInterface.Clear();
            InterfaceAusente.Clear();
            CacheMaterialInterface.Clear();
            CacheMalhasPrimitivas.Clear();
            CachePrefabs.Clear();
            PrefabsAusentes.Clear();
            CachePacote.Clear();
            CacheMateriaisPacote.Clear();
            PacoteLogAchado.Clear();
            PacoteLogFaltando.Clear();
            PacoteLogAviso.Clear();
            PacoteLogMaterial.Clear();
            pacoteIndexado = false;
            LogMonstroFree.Clear();
            // Auditoria 30/12: este log 1x tambem e por Play,
            // como os demais; sem limpar, a prova da textura
            // ligada (e o aviso de textura faltando) so saia
            // no primeiro Play do Editor.
            LogModeloTextura.Clear();
            pacoteInstancias = 0;
            shaderBase = null;
            shaderTransparente = null;
            materiaisCriados = 0;
            materiaisReutilizados = 0;
            primitivosCriados = 0;
            objetosConeCriados = 0;
            malhasConeCriadas = 0;
            aneisCriados = 0;
            prefabsCarregados = 0;
            prefabsReutilizados = 0;
            prefabsAusentesEvitados = 0;
            // Lote 4: texturas procedurais seguem a mesma regra, senao
            // material novo aponta p/ textura destruida da sessao
            // anterior. O bootstrap ja chama LimparCaches a cada Play.
            TexturasQuest.LimparCaches();
        }

        // Imagem de interface pelo nome EXATO do arquivo, sem ".png"
        // (Resources.Load nao quer extensao): "PainelMadeira" le
        // Assets/Resources/Interface/PainelMadeira.png. Sem o arquivo,
        // retorna null e quem desenha usa o fallback por codigo.
        public static Texture2D TexturaInterface(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            if (InterfaceAusente.Contains(nome)) return null;
            Texture2D tex;
            if (CacheInterface.TryGetValue(nome, out tex) && tex != null)
                return tex;
            tex = Resources.Load<Texture2D>("Interface/" + nome);
            if (tex == null)
            {
                InterfaceAusente.Add(nome);
                return null;
            }
            CacheInterface[nome] = tex;
            return tex;
        }

        // Material transparente com a imagem de interface, para os
        // icones planos sobre as casas e o cadeado no portao 3D.
        // Sem imagem ou sem shader transparente, null (fallback).
        public static Material MaterialInterface(string nome)
        {
            // O cache do Dictionary rejeita chave nula. Sem um nome de
            // recurso nao ha material a procurar; devolve null para que
            // o chamador use o fallback por codigo, como TexturaInterface.
            if (string.IsNullOrEmpty(nome)) return null;
            Material m;
            if (CacheMaterialInterface.TryGetValue(nome, out m) && m != null)
            {
                materiaisReutilizados++;
                return m;
            }
            Texture2D tex = TexturaInterface(nome);
            if (tex == null) return null;
            if (shaderTransparente == null)
            {
                shaderTransparente = Shader.Find("Sprites/Default");
                if (shaderTransparente == null)
                    shaderTransparente = Shader.Find("Unlit/Transparent");
                if (shaderTransparente == null)
                    shaderTransparente = Shader.Find(
                        "Universal Render Pipeline/Particles/Unlit");
            }
            Shader shader = shaderTransparente;
            if (shader == null)
            {
                Debug.LogWarning("[Quest] sem shader transparente para " +
                                 "o icone " + nome + "; usando o desenho " +
                                 "por codigo.");
                return null;
            }
            m = new Material(shader);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.color = Color.white;
            materiaisCriados++;
            CacheMaterialInterface[nome] = m;
            return m;
        }

        static Shader ShaderBase()
        {
            if (shaderBase != null) return shaderBase;
            // URP se o projeto tiver, senao o pipeline embutido. Nunca
            // criar material com shader nulo/incompativel (magenta).
            string[] candidatos =
            {
                "Universal Render Pipeline/Lit",
                "Standard",
                "Legacy Shaders/Diffuse",
                "Diffuse",
                "Unlit/Color",
                "Sprites/Default"
            };
            foreach (string nome in candidatos)
            {
                shaderBase = Shader.Find(nome);
                if (shaderBase != null) return shaderBase;
            }
            Debug.LogError("[Quest for Her] Nenhum shader compativel encontrado.");
            return null;
        }

        public static Material Mat(Color cor, float emissivo = 0f)
        {
            // Lote 11: chave com 2 casas (antes 3). Cores que diferem
            // menos de 0,005 por canal (~1/255) reusam o material:
            // diferenca invisivel, menos materiais no Xbox.
            string chave = cor.r.ToString("F2") + "," + cor.g.ToString("F2") + "," +
                           cor.b.ToString("F2") + "," + emissivo.ToString("F2");
            Material m;
            if (CacheMateriais.TryGetValue(chave, out m) && m != null)
            {
                materiaisReutilizados++;
                return m;
            }
            Shader shader = ShaderBase();
            if (shader == null) return null;
            m = new Material(shader);
            m.enableInstancing = true; // muitos primitivos iguais (Xbox)
            cor.a = 1f; // opaco sempre: alpha zerado nao some com peca
            m.color = cor;
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (emissivo > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", cor * emissivo);
            }
            materiaisCriados++;
            CacheMateriais[chave] = m;
            return m;
        }

        public static GameObject Primitivo(PrimitiveType tipo, Transform pai, string nome,
                                           Vector3 pos, Vector3 escala, Color cor,
                                           float emissivo = 0f)
        {
            return Primitivo(tipo, pai, nome, pos, escala, cor, emissivo, Vector3.zero);
        }

        // Malha embutida da primitiva, buscada 1x por tipo por Play.
        // O molde do CreatePrimitive nasce desativado e e destruido
        // na hora; a malha e asset embutido do Unity e sobrevive.
        static Mesh MalhaPrimitiva(PrimitiveType tipo)
        {
            Mesh mesh;
            if (CacheMalhasPrimitivas.TryGetValue(tipo, out mesh) &&
                mesh != null)
                return mesh;
            GameObject molde = GameObject.CreatePrimitive(tipo);
            molde.SetActive(false);
            MeshFilter filtro = molde.GetComponent<MeshFilter>();
            mesh = filtro != null ? filtro.sharedMesh : null;
            Object.Destroy(molde);
            if (mesh != null) CacheMalhasPrimitivas[tipo] = mesh;
            return mesh;
        }

        // Objeto primitivo sem Collider: mesma malha, mesmo material
        // compartilhado e mesmas sombras do CreatePrimitive antigo.
        // Se a malha embutida faltar (nao deve), cai no caminho
        // antigo em vez de nascer invisivel.
        static GameObject CriarPrimitivoBase(PrimitiveType tipo,
            Transform pai, string nome, Vector3 pos, Vector3 escala,
            Vector3 rotEuler, Material mat, bool projetarSombra)
        {
            primitivosCriados++;
            Mesh mesh = MalhaPrimitiva(tipo);
            GameObject go;
            MeshRenderer mr;
            if (mesh != null)
            {
                go = new GameObject(nome);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                mr = go.AddComponent<MeshRenderer>();
            }
            else
            {
                go = GameObject.CreatePrimitive(tipo);
                go.name = nome;
                mr = go.GetComponent<MeshRenderer>();
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.transform.localRotation = Quaternion.Euler(rotEuler);
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            if (mr != null && !projetarSombra)
                mr.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // projetarSombra=false p/ peca plana rente ao chao (estrada,
        // juncao, topo de casa): sombra dela nao se ve e so custa
        // no mapa de sombras (Xbox). Receber sombra continua.
        public static GameObject Primitivo(PrimitiveType tipo, Transform pai, string nome,
                                           Vector3 pos, Vector3 escala, Color cor,
                                           float emissivo, Vector3 rotEuler,
                                           bool projetarSombra = true)
        {
            return CriarPrimitivoBase(tipo, pai, nome, pos, escala,
                rotEuler, Mat(cor, emissivo), projetarSombra);
        }

        // ---------------- Lote 4: materiais com textura ----------------
        // Mesmo shader robusto do Mat (cadeia de fallback), textura
        // procedural do TexturasQuest e tint multiplicando. Escala de
        // UV entra na chave do cache arredondada: materiais sao
        // compartilhados, nunca um por objeto. _BaseMap (URP) e
        // _MainTex (embutido) recebem textura e escala os dois, senao
        // o tiling some num dos pipelines.
        public static Material MatTextura(string chaveTextura, Vector2 escalaUV,
                                          Color tint, float emissivo = 0f,
                                          string chaveEmissivo = null,
                                          float brilho = 0.04f)
        {
            // Lote 11: escala de UV quantizada antes da chave E da
            // aplicacao. A escala nasce continua (tamanho/tile), entao
            // cada estrada/terreno de tamanho novo criava material
            // novo; quantizar funde os vizinhos com erro de densidade
            // <= ~3% (invisivel em terra/grama/pedra).
            escalaUV = new Vector2(QuantizarUV(escalaUV.x),
                                   QuantizarUV(escalaUV.y));
            string chave = "tex:" + chaveTextura + ":" +
                escalaUV.x.ToString("F2") + "x" + escalaUV.y.ToString("F2") + ":" +
                tint.r.ToString("F2") + "," + tint.g.ToString("F2") + "," +
                tint.b.ToString("F2") + ":" + emissivo.ToString("F2") + ":" +
                (chaveEmissivo ?? "-") + ":" + brilho.ToString("F2");
            Material m;
            if (CacheMateriais.TryGetValue(chave, out m) && m != null)
            {
                materiaisReutilizados++;
                return m;
            }
            Shader shader = ShaderBase();
            if (shader == null) return null;
            m = new Material(shader);
            m.enableInstancing = true;
            tint.a = 1f; // opaco sempre (estrada/chao nao somem)
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            Texture2D tex = TexturasQuest.Obter(chaveTextura);
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", escalaUV);
            }
            if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", escalaUV);
            }
            m.mainTexture = tex;
            m.mainTextureScale = escalaUV;
            m.color = tint;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brilho);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brilho);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (emissivo > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                if (chaveEmissivo != null && m.HasProperty("_EmissionMap"))
                {
                    Texture2D texEmissivo = TexturasQuest.Obter(chaveEmissivo);
                    m.SetTexture("_EmissionMap", texEmissivo);
                    m.SetTextureScale("_EmissionMap", escalaUV);
                    // Mapa ja vem colorido (veio de lava/roxo): branco
                    // multiplicando mantem a cor do veio.
                    m.SetColor("_EmissionColor", Color.white * emissivo);
                }
                else
                {
                    m.SetColor("_EmissionColor", tint * emissivo);
                }
            }
            materiaisCriados++;
            CacheMateriais[chave] = m;
            return m;
        }

        static float QuantizarUV(float valor)
        {
            // Auditoria 30/12: escala pequena (< 0,05) quantizava
            // p/ 0 e a textura virava um texel so (cor chapada);
            // NaN/Infinity (tile zero) vazava p/ a chave e p/ o
            // material. Zero pedido continua zero; o resto tem
            // piso de um passo e valor invalido volta p/ 1.
            if (float.IsNaN(valor) || float.IsInfinity(valor))
                return 1f;
            if (valor == 0f) return 0f;
            float absoluto = Mathf.Abs(valor);
            float passo = absoluto >= 10f ? 0.5f
                        : absoluto >= 4f ? 0.25f : 0.1f;
            float quantizado = Mathf.Round(valor / passo) * passo;
            if (quantizado == 0f)
                quantizado = valor > 0f ? passo : -passo;
            return quantizado;
        }

        // Primitivo com textura repetindo a cada tileMetros no topo
        // (cilindro/cubo tem UV planar 0..1 na face de cima, entao a
        // escala sai do tamanho real: densidade igual em disco
        // grande ou pequeno). Lateral fina so estica a borda.
        public static GameObject PrimitivoTextura(PrimitiveType tipo, Transform pai,
            string nome, Vector3 pos, Vector3 escala, string chaveTextura,
            float tileMetros, Color tint, float emissivo = 0f,
            string chaveEmissivo = null, float brilho = 0.04f)
        {
            return PrimitivoTextura(tipo, pai, nome, pos, escala, chaveTextura,
                tileMetros, tint, emissivo, chaveEmissivo, brilho, Vector3.zero);
        }

        public static GameObject PrimitivoTextura(PrimitiveType tipo, Transform pai,
            string nome, Vector3 pos, Vector3 escala, string chaveTextura,
            float tileMetros, Color tint, float emissivo, string chaveEmissivo,
            float brilho, Vector3 rotEuler, bool projetarSombra = true)
        {
            // Auditoria 30/12: tile zero/negativo gerava escala
            // de UV infinita/negativa (textura some ou inverte).
            float tile = tileMetros > 0.01f ? tileMetros : 1f;
            Vector2 escalaUV = new Vector2(escala.x / tile,
                                           escala.z / tile);
            return PrimitivoTexturaUV(tipo, pai, nome, pos, escala, chaveTextura,
                escalaUV, tint, emissivo, chaveEmissivo, brilho, rotEuler,
                projetarSombra);
        }

        // Versao com escala de UV explicita (caminho: u = largura
        // inteira uma vez, v repete ao longo do comprimento).
        public static GameObject PrimitivoTexturaUV(PrimitiveType tipo, Transform pai,
            string nome, Vector3 pos, Vector3 escala, string chaveTextura,
            Vector2 escalaUV, Color tint, float emissivo = 0f,
            string chaveEmissivo = null, float brilho = 0.04f,
            Vector3 rotEuler = default(Vector3), bool projetarSombra = true)
        {
            return CriarPrimitivoBase(tipo, pai, nome, pos, escala,
                rotEuler, MatTextura(chaveTextura, escalaUV, tint,
                    emissivo, chaveEmissivo, brilho), projetarSombra);
        }

        // Cone com textura (montanhas/vulcao): UV do cone ja existe
        // (u em volta, v da base a ponta), so aplicar o material.
        public static GameObject ConeTextura(Transform pai, string nome, Vector3 pos,
            float raio, float altura, string chaveTextura, Vector2 escalaUV,
            Color tint, int segmentos = 12, float emissivo = 0f,
            string chaveEmissivo = null)
        {
            Mesh mesh;
            if (!CacheCones.TryGetValue(segmentos, out mesh) || mesh == null)
            {
                mesh = CriarMalhaCone(segmentos);
                malhasConeCriadas++;
                CacheCones[segmentos] = mesh;
            }
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(raio * 2f, altura, raio * 2f);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = MatTextura(chaveTextura, escalaUV, tint, emissivo,
                                      chaveEmissivo);
            if (mat != null) mr.sharedMaterial = mat;
            objetosConeCriados++;
            return go;
        }

        // Anel plano (rio em volta do vilarejo, margem) com UV planar
        // pelo mundo: uv = xz/tile, normal p/ cima, material com
        // escala (1,1). Posicoes locais = mundo (pai na origem).
        public static GameObject AnelTextura(Transform pai, string nome,
            Vector3 centro, float raioInterno, float raioExterno, float y,
            string chaveTextura, float tileMetros, Color tint,
            float brilho = 0.04f)
        {
            const int segmentos = 128; // rio maior no Lote 7
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            for (int i = 0; i < segmentos; i++)
            {
                float ang = i * Mathf.PI * 2f / segmentos;
                float cos = Mathf.Cos(ang);
                float sin = Mathf.Sin(ang);
                Vector3 interno = centro + new Vector3(cos * raioInterno, y,
                                                       sin * raioInterno);
                Vector3 externo = centro + new Vector3(cos * raioExterno, y,
                                                       sin * raioExterno);
                vertices.Add(interno);
                vertices.Add(externo);
                uvs.Add(new Vector2(interno.x / tileMetros, interno.z / tileMetros));
                uvs.Add(new Vector2(externo.x / tileMetros, externo.z / tileMetros));
            }
            for (int i = 0; i < segmentos; i++)
            {
                int a = i * 2;
                int b = ((i + 1) % segmentos) * 2;
                // Ordem que deixa a normal p/ cima (+Y).
                triangulos.Add(a); triangulos.Add(b); triangulos.Add(a + 1);
                triangulos.Add(b); triangulos.Add(b + 1); triangulos.Add(a + 1);
            }
            var mesh = new Mesh();
            mesh.name = "Anel" + nome;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangulos, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = MatTextura(chaveTextura, Vector2.one, tint, 0f, null,
                                      brilho);
            if (mat != null) mr.sharedMaterial = mat;
            aneisCriados++;
            return go;
        }

        // Cone/piramide por malha (o Unity nao tem primitiva de cone).
        public static GameObject Cone(Transform pai, string nome, Vector3 pos,
                                      float raio, float altura, Color cor,
                                      int segmentos = 12, float emissivo = 0f)
        {
            Mesh mesh;
            if (!CacheCones.TryGetValue(segmentos, out mesh) || mesh == null)
            {
                mesh = CriarMalhaCone(segmentos);
                malhasConeCriadas++;
                CacheCones[segmentos] = mesh;
            }
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(raio * 2f, altura, raio * 2f);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material matCone = Mat(cor, emissivo);
            if (matCone != null) mr.sharedMaterial = matCone;
            objetosConeCriados++;
            return go;
        }

        static Mesh CriarMalhaCone(int segmentos)
        {
            // Cone unitario: base no Y=0 (raio 0.5), ponta no Y=1.
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            vertices.Add(new Vector3(0f, 1f, 0f)); uvs.Add(new Vector2(0.5f, 1f)); // 0 ponta
            vertices.Add(new Vector3(0f, 0f, 0f)); uvs.Add(new Vector2(0.5f, 0f)); // 1 centro base
            for (int i = 0; i < segmentos; i++)
            {
                float ang = i * Mathf.PI * 2f / segmentos;
                vertices.Add(new Vector3(Mathf.Cos(ang) * 0.5f, 0f, Mathf.Sin(ang) * 0.5f));
                uvs.Add(new Vector2((float)i / segmentos, 0f));
            }
            for (int i = 0; i < segmentos; i++)
            {
                int a = 2 + i;
                int b = 2 + (i + 1) % segmentos;
                triangulos.Add(0); triangulos.Add(b); triangulos.Add(a); // lateral
                triangulos.Add(1); triangulos.Add(a); triangulos.Add(b); // base
            }
            var mesh = new Mesh();
            mesh.name = "Cone" + segmentos;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangulos, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Prefab de Resources com cache positivo e negativo (Lote
        // 11). Prefab destruido entre Plays compara == null e e
        // recarregado; LimparCaches tambem limpa os dois caches.
        static GameObject ObterPrefab(string caminhoResources)
        {
            if (string.IsNullOrEmpty(caminhoResources)) return null;
            if (PrefabsAusentes.Contains(caminhoResources))
            {
                prefabsAusentesEvitados++;
                return null;
            }
            GameObject prefab;
            if (CachePrefabs.TryGetValue(caminhoResources, out prefab) &&
                prefab != null)
            {
                prefabsReutilizados++;
                return prefab;
            }
            prefab = Resources.Load<GameObject>(caminhoResources);
            if (prefab == null)
            {
                PrefabsAusentes.Add(caminhoResources);
                return null;
            }
            prefabsCarregados++;
            CachePrefabs[caminhoResources] = prefab;
            return prefab;
        }

        // Remove o que nao e modelo de jogo de um FBX importado:
        // Camera/Light/AudioListener da cena de origem (Blender/
        // Tripo). Camera importada ligada toma a tela inteira
        // (foto do Pai FBX 2026-12-24: fundo cinza, heroi
        // gigante, mundo e disco da roleta sumidos). Destroy
        // imediato nao existe p/ componente em Play sem
        // DestroyImmediate; desativar ja tira da renderizacao e
        // o Destroy limpa no fim do frame.
        static void LimparImportado(GameObject instancia, string nome)
        {
            Camera[] cameras =
                instancia.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cameras.Length; i++)
            {
                cameras[i].enabled = false;
                Object.Destroy(cameras[i]);
            }
            Light[] luzes =
                instancia.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < luzes.Length; i++)
            {
                luzes[i].enabled = false;
                Object.Destroy(luzes[i]);
            }
            AudioListener[] ouvidos =
                instancia.GetComponentsInChildren<AudioListener>(true);
            for (int i = 0; i < ouvidos.Length; i++)
            {
                ouvidos[i].enabled = false;
                Object.Destroy(ouvidos[i]);
            }
            if (cameras.Length + luzes.Length + ouvidos.Length > 0)
                Debug.Log("[Quest] modelo " + nome + ": removidos " +
                          cameras.Length + " camera(s), " +
                          luzes.Length + " luz(es), " +
                          ouvidos.Length + " audio listener(s) " +
                          "importados do FBX");
            // Pecas de exposicao que vem dentro de FBX
            // importado: texto do titulo (Text.001...) e
            // plano de chao gigante (10x10 m, altura zero).
            // Sem esconder, o texto entra na tela e os
            // bounds normalizam pela peca errada (texto
            // pode ser maior que o modelo). Desativar
            // antes de qualquer bounds.
            Renderer[] pecas = RenderersMalha(instancia);
            int escondidas = 0;
            for (int i = 0; i < pecas.Length; i++)
            {
                Vector3 tam = pecas[i].bounds.size;
                bool texto = pecas[i].gameObject.name.StartsWith("Text");
                bool plano = tam.x > 8f && tam.z > 8f && tam.y < 0.1f;
                if (texto || plano)
                {
                    pecas[i].enabled = false;
                    escondidas++;
                }
            }
            if (escondidas > 0)
                Debug.Log("[Quest] modelo " + nome + ": " +
                          escondidas + " peca(s) de exposicao " +
                          "(texto/plano) escondidas");

            // Aviso de textura faltando: material sem textura
            // nenhuma entra cinza liso (arquivo do Edlu sem o
            // Image_0 ao lado). Nao quebra o resto; so avisa.
            Renderer[] malhas = RenderersMalha(instancia);
            bool temTextura = false;
            for (int i = 0; i < malhas.Length && !temTextura; i++)
            {
                Material[] mats = malhas[i].sharedMaterials;
                for (int j = 0; j < mats.Length; j++)
                    if (mats[j] != null && mats[j].mainTexture != null)
                    {
                        temTextura = true;
                        break;
                    }
            }
            if (malhas.Length > 0 && !temTextura)
                Debug.LogWarning("[Quest] modelo " + nome +
                    " sem textura: entra cinza. Colocar o arquivo " +
                    "de textura (ex.: Image_0) na mesma pasta do FBX.");
        }

        // So renderers de malha de verdade p/ bounds: particula/
        // linha/sprite importados nao entram na normalizacao.
        static Renderer[] RenderersMalha(GameObject instancia)
        {
            Renderer[] todos =
                instancia.GetComponentsInChildren<Renderer>();
            var malhas = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < todos.Length; i++)
                // enabled: peca de exposicao escondida no
                // LimparImportado nao entra nos bounds.
                if (todos[i].enabled &&
                    (todos[i] is MeshRenderer ||
                     todos[i] is SkinnedMeshRenderer))
                    malhas.Add(todos[i]);
            return malhas.ToArray();
        }

        // Tenta instanciar FBX de Resources; normaliza altura/origem.
        // Retorna null se nao houver modelo (ai entra o provisorio).
        // Textura externa padrao da equipe (Cue gera, Toqi sobe):
        // se existir "<modelo>_Color" ao lado do FBX, ela e ligada
        // direto no material, igual ao Goblin de Fogo - sem isso
        // Pai/Mae/Filha/chefes/monstros novos nasceriam cinza,
        // porque o importador nao liga a textura externa sozinho.
        // Sem o arquivo _Color, nada muda (sem aviso: e opcional).
        public static GameObject TentarModelo(string caminhoResources, float alturaAlvo, string nome)
        {
            return TentarModelo(caminhoResources, alturaAlvo, nome,
                                0f, caminhoResources + "_Color", true);
        }

        // Variante p/ FBX com frente fora do padrao +Z e textura
        // externa que o importador nao liga sozinho (caminho
        // absoluto do Tripo/Blender dentro do FBX): rotacaoYExtra
        // corrige a frente antes dos bounds e texturaResources
        // (sem extensao) e ligada direto no material, senao o
        // modelo nasce cinza. Goblin de Fogo Tripo (2026-12-30):
        // frente +X, correcao -90 leva a frente p/ +Z e a
        // batalha (raiz -90) mostra ele de frente pro heroi.
        static readonly HashSet<string> LogModeloTextura =
            new HashSet<string>();

        public static GameObject TentarModelo(string caminhoResources,
            float alturaAlvo, string nome, float rotacaoYExtra,
            string texturaResources)
        {
            return TentarModelo(caminhoResources, alturaAlvo, nome,
                                rotacaoYExtra, texturaResources, false);
        }

        static GameObject TentarModelo(string caminhoResources,
            float alturaAlvo, string nome, float rotacaoYExtra,
            string texturaResources, bool texturaOpcional)
        {
            GameObject prefab = ObterPrefab(caminhoResources);
            if (prefab == null) return null;

            GameObject raiz = new GameObject(nome);
            GameObject instancia = Object.Instantiate(prefab);
            instancia.name = nome + "_FBX";
            if (!string.IsNullOrEmpty(texturaResources))
            {
                Texture2D tex = Resources.Load<Texture2D>(
                    texturaResources);
                if (tex != null)
                {
                    Renderer[] malhasTex = RenderersMalha(instancia);
                    for (int i = 0; i < malhasTex.Length; i++)
                    {
                        Material[] mats = malhasTex[i].sharedMaterials;
                        for (int j = 0; j < mats.Length; j++)
                        {
                            if (mats[j] == null) continue;
                            // Auditoria 30/12: a copia nascia nova
                            // a cada instancia (cada batalha contra
                            // o Goblin vazava um material, que nao
                            // morre com o GameObject). Agora a copia
                            // e compartilhada por modelo+slot no
                            // mesmo cache dos pacotes (limpo a cada
                            // Play); ninguem muta o material da
                            // instancia (o flash de impacto troca o
                            // sharedMaterial e devolve o original).
                            string chaveCopia = "modelo-tex:" +
                                caminhoResources + "|" +
                                texturaResources + "|" + i + "|" + j;
                            Material copia;
                            if (CacheMateriaisPacote.TryGetValue(
                                    chaveCopia, out copia) &&
                                copia != null &&
                                copia.mainTexture == tex)
                            {
                                materiaisReutilizados++;
                                mats[j] = copia;
                                continue;
                            }
                            copia = new Material(mats[j]);
                            copia.mainTexture = tex;
                            if (copia.HasProperty("_BaseColor"))
                                copia.SetColor("_BaseColor",
                                               Color.white);
                            if (copia.HasProperty("_Color"))
                                copia.SetColor("_Color", Color.white);
                            if (copia.HasProperty("_Smoothness"))
                                copia.SetFloat("_Smoothness", 0.25f);
                            if (copia.HasProperty("_Metallic"))
                                copia.SetFloat("_Metallic", 0f);
                            materiaisCriados++;
                            CacheMateriaisPacote[chaveCopia] = copia;
                            mats[j] = copia;
                        }
                        malhasTex[i].sharedMaterials = mats;
                    }
                    if (LogModeloTextura.Add(nome))
                        Debug.Log("[Quest] " + nome + ": " +
                                  "textura Color ligada (" +
                                  texturaResources + "), frente " +
                                  "corrigida " + rotacaoYExtra +
                                  " graus.");
                }
                else if (!texturaOpcional &&
                         LogModeloTextura.Add(nome + ":sem-textura"))
                    Debug.LogWarning("[Quest] " + nome + ": textura " +
                        texturaResources + " nao achada; modelo " +
                        "pode nascer cinza.");
            }
            // Correcao Pai FBX (foto 2026-12-24 17:42): FBX
            // exportado do Blender/Tripo pode trazer Camera e
            // Light da cena de origem LIGADAS. A camera importada
            // renderiza por cima da principal com o fundo cinza
            // dela: mundo some, heroi aparece gigante de perto e
            // o disco da roleta (filho da camera principal) some.
            // Modelo de jogo nunca traz camera/luz proprias:
            // remove antes de qualquer bounds/uso.
            LimparImportado(instancia, nome);
            instancia.transform.SetParent(raiz.transform, false);
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = Quaternion.Euler(
                0f, RotacaoModeloY + rotacaoYExtra, 0f);
            instancia.transform.localScale = Vector3.one;

            Renderer[] renderers = RenderersMalha(instancia);
            if (renderers.Length == 0)
            {
                Object.Destroy(raiz);
                return null;
            }
            Bounds limites = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) limites.Encapsulate(renderers[i].bounds);
            // Auditoria 30/12: alturaAlvo <= 0 escalava o modelo
            // p/ zero ou invertia ele (escala negativa), igual ao
            // que o TentarPacote ja evitava. Sem altura valida,
            // mantem a escala original do FBX e avisa 1x.
            if (alturaAlvo > 0.01f && limites.size.y > 0.01f)
            {
                float fator = alturaAlvo / limites.size.y;
                instancia.transform.localScale = Vector3.one * fator;
            }
            else if (alturaAlvo <= 0.01f &&
                     LogModeloTextura.Add(nome + ":sem-altura"))
                Debug.LogWarning("[Quest] modelo " + nome +
                    " com alturaAlvo invalida (" + alturaAlvo +
                    "); mantida a escala original do FBX.");
            // Recalcula e apoia no chao, centralizado em X/Z.
            renderers = RenderersMalha(instancia);
            if (renderers.Length == 0)
            {
                Debug.LogWarning("[Quest] modelo sem renderer pulado: " + nome);
                Object.Destroy(raiz);
                return null;
            }
            limites = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) limites.Encapsulate(renderers[i].bounds);
            instancia.transform.localPosition = new Vector3(
                -limites.center.x, -limites.min.y, -limites.center.z);
            return raiz;
        }

        // ---------------- Pacotes de modelos (Lote 16/17) --------
        // API publica combinada com a outra frente:
        //   TentarPacote(nome, pai, posicao, alturaAlvo, rotacaoY,
        //                tint) -> instancia normalizada ou null
        //   PacoteTem(nome) -> so consulta, nao instancia
        // nomePrefab e so o nome (ex.: "Tree02", "Rock01",
        // "Bridge06"), sem pasta e sem extensao. posicao e local
        // ao pai: o centro X/Z dos bounds vai nela e a base
        // (bounds.min.y) apoia em posicao.y. alturaAlvo > 0 escala
        // uniforme ate essa altura de bounds; alturaAlvo <= 0
        // mantem a escala original do prefab (peca plana tipo
        // Ocean/Road/Shore deve usar <= 0, senao a altura fina
        // estica a peca inteira). tint null = sem tint; com tint,
        // multiplica a cor base do material original. Null limpo
        // se o prefab nao existir: fallback e de quem chama.

        public static bool PacoteTem(string nomePrefab)
        {
            return ObterPrefabPacote(nomePrefab) != null;
        }

        public static GameObject TentarPacote(string nomePrefab,
            Transform pai, Vector3 posicao, float alturaAlvo,
            float rotacaoY, Color? tint)
        {
            string nome = NormalizarNomePacote(nomePrefab);
            GameObject prefab = ObterPrefabPacote(nome);
            if (prefab == null) return null;

            GameObject raiz = new GameObject(nome);
            raiz.transform.SetParent(pai, false);
            raiz.transform.localPosition = posicao;
            raiz.transform.localRotation =
                Quaternion.Euler(0f, rotacaoY, 0f);
            raiz.transform.localScale = Vector3.one;

            GameObject instancia = Object.Instantiate(prefab);
            instancia.name = nome + "_Pacote";
            // Prefab salvo desativado nao renderiza nem entra nos
            // bounds (RenderersMalha so ve objeto ativo).
            instancia.SetActive(true);
            LimparImportado(instancia, nome);
            RemoverColisoresPacote(instancia);
            PosarPersonagemPacote(instancia, nome);
            instancia.transform.SetParent(raiz.transform, false);
            // Posicao do prefab e descartada (bounds recentram);
            // rotacao e escala proprias do prefab sao preservadas
            // (FBX/prefab pode nascer virado ou em outra unidade).
            instancia.transform.localPosition = Vector3.zero;

            if (!TrocarMateriaisPacote(instancia, nome, tint))
            {
                Object.Destroy(raiz);
                return null;
            }

            Bounds limites;
            if (!BoundsPacote(instancia, out limites))
            {
                AvisoPacoteUmaVez("sem-malha:" + nome,
                    "[Quest] pacote " + nome + " sem renderer de " +
                    "malha; instancia descartada, fallback de quem " +
                    "chamou.");
                Object.Destroy(raiz);
                return null;
            }
            if (alturaAlvo > 0f)
            {
                if (limites.size.y > 0.001f)
                {
                    float fator = alturaAlvo / limites.size.y;
                    Vector3 escala = instancia.transform.localScale;
                    instancia.transform.localScale = new Vector3(
                        escala.x * fator, escala.y * fator,
                        escala.z * fator);
                }
                else
                {
                    AvisoPacoteUmaVez("plano:" + nome,
                        "[Quest] pacote " + nome + " e plano (altura " +
                        "de bounds quase zero); mantida a escala " +
                        "original em vez de esticar pela alturaAlvo.");
                }
            }
            if (!BoundsPacote(instancia, out limites))
            {
                AvisoPacoteUmaVez("sem-malha:" + nome,
                    "[Quest] pacote " + nome + " sem renderer de " +
                    "malha; instancia descartada, fallback de quem " +
                    "chamou.");
                Object.Destroy(raiz);
                return null;
            }
            // Desloca em espaco da raiz: centro X/Z na origem da
            // raiz (que esta em posicao, ja girada) e base no y 0
            // local. InverseTransformPoint cobre a rotacao Y e um
            // pai deslocado/girado em Y; pai com escala nao unitaria
            // ou rotacao fora de Y deixa a alturaAlvo aproximada.
            Vector3 centroLocal =
                raiz.transform.InverseTransformPoint(limites.center);
            Vector3 baseLocal = raiz.transform.InverseTransformPoint(
                new Vector3(limites.center.x, limites.min.y,
                            limites.center.z));
            instancia.transform.localPosition += new Vector3(
                -centroLocal.x, -baseLocal.y, -centroLocal.z);
            pacoteInstancias++;
            return raiz;
        }

        static string NormalizarNomePacote(string nomePrefab)
        {
            if (string.IsNullOrEmpty(nomePrefab)) return "";
            string nome = nomePrefab.Trim();
            if (nome.EndsWith(".prefab",
                    System.StringComparison.OrdinalIgnoreCase))
                nome = nome.Substring(0, nome.Length - 7);
            int barra = nome.LastIndexOf('/');
            if (barra >= 0 && barra < nome.Length - 1)
                nome = nome.Substring(barra + 1);
            return nome.Trim();
        }

        // Busca sem depender da subpasta exata: 1) cache por nome;
        // 2) caminhos candidatos sob a pasta do pacote (categoria
        // provavel pelo prefixo primeiro, depois as demais); 3) se
        // nada achar, Resources.LoadAll da pasta do pacote 1 unica
        // vez por Play, indexando por nome (cobre subpasta nao
        // prevista, ex.: pasta extra dentro do pacote). Log 1x por
        // prefab achado ou faltando.
        static GameObject ObterPrefabPacote(string nomePrefab)
        {
            string nome = NormalizarNomePacote(nomePrefab);
            if (nome.Length == 0) return null;

            GameObject prefab;
            if (CachePacote.TryGetValue(nome, out prefab))
            {
                if (prefab != null) return prefab;
                // Destruido entre Plays sem LimparCaches: invalida
                // o indice p/ o LoadAll poder rodar de novo.
                CachePacote.Remove(nome);
                pacoteIndexado = false;
            }

            string[] raizes = RaizesPacote(nome);
            for (int i = 0; i < raizes.Length; i++)
            {
                prefab = TentarCaminhoPacote(nome,
                    PastaPacote + "/" + raizes[i] + "/" + nome);
                if (prefab != null) return prefab;
            }
            prefab = TentarCaminhoPacote(nome, PastaPacote + "/" + nome);
            if (prefab != null) return prefab;

            IndexarPacoteUmaVez();
            if (CachePacote.TryGetValue(nome, out prefab) &&
                prefab != null)
            {
                LogPacoteAchado(nome, "indice LoadAll da pasta");
                return prefab;
            }
            if (PacoteLogFaltando.Add(nome))
                Debug.LogWarning("[Quest] pacote prefab nao " +
                    "encontrado: " + nome + " (procurado em " +
                    PastaPacote + "); fallback provisorio de quem " +
                    "chamou.");
            return null;
        }

        static GameObject TentarCaminhoPacote(string nome,
            string caminho)
        {
            // ObterPrefab ja tem cache positivo/negativo por caminho
            // e detecta prefab destruido entre Plays.
            GameObject prefab = ObterPrefab(caminho);
            if (prefab == null) return null;
            CachePacote[nome] = prefab;
            LogPacoteAchado(nome, caminho);
            return prefab;
        }

        static void LogPacoteAchado(string nome, string onde)
        {
            if (PacoteLogAchado.Add(nome))
                Debug.Log("[Quest] pacote prefab achado: " + nome +
                          " em " + onde);
        }

        static void AvisoPacoteUmaVez(string chave, string mensagem)
        {
            if (PacoteLogAviso.Add(chave))
                Debug.LogWarning(mensagem);
        }

        // Subpastas conhecidas dos pacotes escolhidos (Lote 17),
        // provavel primeiro pelo nome p/ acertar em poucas
        // tentativas; o indice LoadAll cobre qualquer outra.
        static string[] RaizesPacote(string nome)
        {
            string provavel = null;
            // Modelos FREE (25/12): prefab renomeado Free_* em
            // Pacotes/Free/Prefabs (zip QuestForHer_ModelosFree).
            if (nome.StartsWith("Free_"))
                provavel = "Free/Prefabs";
            else
            // Lote 18: familias novas, prefab ja com prefixo em
            // Pacotes/<Familia>/Prefabs (estrutura combinada do
            // ZIP novo). Vem antes das regras antigas porque
            // "Oceano_" tambem comeca com "Ocean" do TinyFantasy
            // e "Gelo_" mistura duas familias (GeeZyy x cabana).
            if (nome.StartsWith("Oceano_"))
                provavel = "Oceano/Prefabs";
            else if (nome == "Gelo_hut" || nome == "Gelo_igloo" ||
                     nome == "Gelo_lamp")
                provavel = "GeloGeeZyy/Prefabs";
            else if (nome.StartsWith("Gelo_"))
                provavel = "GeloCabana/Prefabs";
            else if (nome.StartsWith("Sombras_"))
                provavel = "Sombras/Prefabs";
            else if (nome.StartsWith("Vila_"))
                provavel = "VilaMedieval/Prefabs";
            else if (nome.StartsWith("Mercado_"))
                provavel = "Mercado/Prefabs";
            else if (nome.StartsWith("Oasis_"))
                provavel = "Oasis/Prefabs";
            else if (nome.StartsWith("Deserto_"))
                provavel = "DesertoGeeZyy/Prefabs";
            else if (nome.StartsWith("Floresta_"))
                provavel = "FlorestaGeeZyy/Prefabs";
            else if (nome.StartsWith("Gate") ||
                     nome.StartsWith("Portal") ||
                nome.StartsWith("TreeStump") ||
                nome.StartsWith("GroundPadding") ||
                nome.StartsWith("LM") || nome.StartsWith("Ocean") ||
                nome.StartsWith("Shore") ||
                nome.StartsWith("RockMountain") ||
                nome.StartsWith("River") ||
                nome.StartsWith("Waterfall") ||
                nome.StartsWith("Cobble") || nome.StartsWith("Rock") ||
                nome == "Tree02" || nome == "Flower01" ||
                nome == "Grass01")
                provavel = "TinyFantasy/Prefab";
            else if (nome.StartsWith("House_") || nome == "Boat" ||
                     nome == "Lantern" || nome == "Bench" ||
                     nome == "Crate" || nome == "Fence")
                provavel = "VilaFantasia/Prefabs";
            else if (nome.StartsWith("House") ||
                     nome.StartsWith("Jar") ||
                     nome == "TriplePalms")
                provavel = "VilaDeserto/Prefabs";
            else if (nome.StartsWith("pine_") ||
                     nome.StartsWith("bush_") ||
                     nome.StartsWith("rock_snowy") ||
                     nome.StartsWith("stump_"))
                provavel = "Pinheiros/Prefabs";
            else if (nome.StartsWith("Jem_") ||
                     nome.StartsWith("Coral_") ||
                     nome.StartsWith("Bones_"))
                provavel = "Pandazole/Natureza/Prefabs";
            else if (nome == "Campfire" ||
                     nome.StartsWith("Tent_"))
                provavel = "Pandazole/Sobrevivencia/Prefabs";
            else if (nome.StartsWith("SM_Rewards_"))
                provavel = "Recompensas/Prefabs";
            else if (nome.StartsWith("KayKit_"))
                provavel = "KayKit/Modelos";
            else
                provavel = "CartoonNature/Modelos";

            string[] todas =
            {
                "CartoonNature/Modelos", "TinyFantasy/Prefab",
                "TinyFantasy/Prefab/BuildingUtilityDeco",
                "TinyFantasy/Prefab/GroundPadding",
                "TinyFantasy/Prefab/LandMass",
                "TinyFantasy/Prefab/Mountains",
                "TinyFantasy/Prefab/RiverRoadLakeFall",
                "TinyFantasy/Prefab/Rock",
                "TinyFantasy/Prefab/TreePlants",
                "VilaFantasia/Prefabs", "VilaDeserto/Prefabs",
                "Pinheiros/Prefabs", "Pandazole/Natureza/Prefabs",
                "Pandazole/Sobrevivencia/Prefabs",
                "Recompensas/Prefabs",
                // Lote 18 (Prefabs provavel, Modelos de reserva)
                "Oceano/Prefabs", "Oceano/Modelos",
                "GeloCabana/Prefabs", "GeloCabana/Modelos",
                "GeloGeeZyy/Prefabs", "GeloGeeZyy/Modelos",
                "Sombras/Prefabs", "Sombras/Modelos",
                "VilaMedieval/Prefabs", "VilaMedieval/Modelos",
                "Mercado/Prefabs", "Mercado/Modelos",
                "Oasis/Prefabs", "Oasis/Modelos",
                "DesertoGeeZyy/Prefabs", "DesertoGeeZyy/Modelos",
                "FlorestaGeeZyy/Prefabs", "FlorestaGeeZyy/Modelos",
                "Free/Prefabs", "Free/Modelos", "KayKit/Modelos"
            };
            var ordenadas = new List<string>();
            if (provavel != null) ordenadas.Add(provavel);
            for (int i = 0; i < todas.Length; i++)
                if (todas[i] != provavel) ordenadas.Add(todas[i]);
            return ordenadas.ToArray();
        }

        // LoadAll 1x por Play (flag limpa em LimparCaches e quando
        // um prefab indexado aparece destruido). Indexa por nome
        // do GameObject; nome repetido em duas subpastas fica com
        // o primeiro e avisa 1x. Pasta ausente/vazia: indice vazio
        // e nenhum LoadAll repetido neste Play.
        static void IndexarPacoteUmaVez()
        {
            if (pacoteIndexado)
            {
                // Indice de sessao anterior com objeto destruido:
                // refaz em vez de responder faltando p/ sempre.
                bool algumDestruido = false;
                foreach (GameObject guardado in CachePacote.Values)
                    if (guardado == null) algumDestruido = true;
                if (!algumDestruido) return;
                CachePacote.Clear();
                pacoteIndexado = false;
            }
            pacoteIndexado = true;
            GameObject[] todos =
                Resources.LoadAll<GameObject>(PastaPacote);
            int indexados = 0;
            for (int i = 0; i < todos.Length; i++)
            {
                if (todos[i] == null) continue;
                string nome = todos[i].name;
                if (CachePacote.ContainsKey(nome))
                {
                    AvisoPacoteUmaVez("duplicado:" + nome,
                        "[Quest] pacote com nome repetido: " + nome +
                        "; mantido o primeiro do indice LoadAll.");
                    continue;
                }
                CachePacote[nome] = todos[i];
                indexados++;
            }
            if (indexados == 0)
                Debug.LogWarning("[Quest] pacote nao indexado: " +
                    "nenhum prefab em Resources/" + PastaPacote +
                    " (pacote ausente ou fora de Resources); " +
                    "fallback provisorio.");
            else
                Debug.Log("[Quest] pacote indexado via LoadAll: " +
                          indexados + " prefab(s) em " + PastaPacote);
        }

        // Personagem de pacote pode nascer em pose de
        // bind (T-pose) quando o prefab nao traz
        // Animator controller. Sem controller, desliga
        // o Animator e abaixa os bracos girando o osso
        // do ombro ate o cotovelo apontar p/ baixo e
        // um pouco p/ fora -- pose de descanso legivel
        // no mapa, na Bolsa e na batalha. Com
        // controller, a animacao do pacote manda e nada
        // e mexido. Vale p/ qualquer pacote.
        static void PosarPersonagemPacote(GameObject instancia,
                                          string nome)
        {
            Animator[] animadores =
                instancia.GetComponentsInChildren<Animator>(true);
            bool semController = false;
            for (int i = 0; i < animadores.Length; i++)
            {
                if (animadores[i].runtimeAnimatorController == null)
                {
                    animadores[i].enabled = false;
                    semController = true;
                }
            }
            if (!semController) return;
            string[][] bracos =
            {
                new[] { "upperarm_l", "UpperArm_L", "Shoulder_L",
                        "bind_l_shoulder01", "UpperArm_Left",
                        "upperarm.l",
                        "lowerarm_l", "LowerArm_L", "Elbow_L",
                        "bind_l_forearm01", "LowerArm_Left",
                        "lowerarm.l" },
                new[] { "upperarm_r", "UpperArm_R", "Shoulder_R",
                        "bind_r_shoulder01", "UpperArm_Right",
                        "upperarm.r",
                        "lowerarm_r", "LowerArm_R", "Elbow_R",
                        "bind_r_forearm01", "LowerArm_Right",
                        "lowerarm.r" }
            };
            int posados = 0;
            for (int lado = 0; lado < 2; lado++)
            {
                Transform ombro = null;
                Transform cotovelo = null;
                for (int i = 0; i < 6 && ombro == null; i++)
                    ombro = BuscarFilho(instancia.transform,
                                        bracos[lado][i]);
                for (int i = 6; i < 12 && cotovelo == null; i++)
                    cotovelo = BuscarFilho(instancia.transform,
                                           bracos[lado][i]);
                if (ombro == null || cotovelo == null) continue;
                Vector3 direcaoAtual =
                    cotovelo.position - ombro.position;
                if (direcaoAtual.sqrMagnitude < 0.0001f) continue;
                float paraFora = lado == 0 ? -0.22f : 0.22f;
                Vector3 direcaoAlvo = instancia.transform
                    .TransformDirection(
                        new Vector3(paraFora, -1f, 0.08f))
                    .normalized;
                Quaternion giro = Quaternion.FromToRotation(
                    direcaoAtual.normalized, direcaoAlvo);
                ombro.rotation = giro * ombro.rotation;
                posados++;
            }
            if (posados > 0 && PacoteLogMaterial.Add("pose:" + nome))
                Debug.Log("[Quest] pacote " + nome + " sem " +
                    "Animator controller: bracos abaixados por " +
                    "codigo (pose de descanso, sem T-pose).");
        }

        // Collider importado nao serve ao jogo (nenhum codigo usa
        // Physics nos modelos) e pode travar empurrando o heroi;
        // Rigidbody sem collider cairia, AudioSource tocaria
        // sozinho. Desativa antes do Destroy (que e fim de frame).
        static void RemoverColisoresPacote(GameObject instancia)
        {
            Collider[] colisores =
                instancia.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colisores.Length; i++)
            {
                colisores[i].enabled = false;
                Object.Destroy(colisores[i]);
            }
            Rigidbody[] corpos =
                instancia.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < corpos.Length; i++)
                Object.Destroy(corpos[i]);
            AudioSource[] sons =
                instancia.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < sons.Length; i++)
            {
                sons[i].enabled = false;
                Object.Destroy(sons[i]);
            }
        }

        // Bounds de malha considerando LOD0: renderer que so
        // existe em LOD1+ fica fora (bounds dele pode vir menor,
        // maior ou zerado e entortar escala/centro); renderer fora
        // de qualquer LODGroup entra sempre. LODGroup e mantido na
        // instancia. Sem renderer util, false.
        static bool BoundsPacote(GameObject instancia,
            out Bounds limites)
        {
            limites = new Bounds();
            Renderer[] renderers = RenderersMalha(instancia);
            if (renderers.Length == 0) return false;

            var lod0 = new List<Renderer>();
            var emLod = new List<Renderer>();
            LODGroup[] grupos =
                instancia.GetComponentsInChildren<LODGroup>(true);
            for (int g = 0; g < grupos.Length; g++)
            {
                LOD[] lods = grupos[g].GetLODs();
                for (int l = 0; l < lods.Length; l++)
                {
                    Renderer[] doNivel = lods[l].renderers;
                    if (doNivel == null) continue;
                    for (int r = 0; r < doNivel.Length; r++)
                    {
                        if (doNivel[r] == null) continue;
                        if (!emLod.Contains(doNivel[r]))
                            emLod.Add(doNivel[r]);
                        if (l == 0 && !lod0.Contains(doNivel[r]))
                            lod0.Add(doNivel[r]);
                    }
                }
            }

            bool achou = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                bool util = lod0.Contains(renderers[i]) ||
                            !emLod.Contains(renderers[i]);
                if (!util) continue;
                if (!achou)
                {
                    limites = renderers[i].bounds;
                    achou = true;
                }
                else
                    limites.Encapsulate(renderers[i].bounds);
            }
            if (!achou)
            {
                // So LOD1+ ativo na malha: usa todos em vez de
                // descartar a peca.
                limites = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    limites.Encapsulate(renderers[i].bounds);
                achou = true;
            }
            return achou;
        }

        // Troca o material de cada slot de todos os renderers
        // de malha por material do codigo (cadeia robusta do
        // ShaderBase): o DefaultPBR original e URP Lit e, se o
        // pipeline do projeto nao for URP, entra rosa. Preserva
        // textura do atlas, cor base, escala/offset de UV, normal
        // map, smoothness/metallic, emissao e o modo transparente
        // ou recorte alfa (alpha clip) quando detectavel.
        // false = sem shader compativel (instancia descartada).
        static bool TrocarMateriaisPacote(GameObject instancia,
            string nome, Color? tint)
        {
            Renderer[] renderers = RenderersMalha(instancia);
            if (renderers.Length == 0)
            {
                AvisoPacoteUmaVez("sem-malha:" + nome,
                    "[Quest] pacote " + nome + " sem renderer de " +
                    "malha; instancia descartada, fallback de quem " +
                    "chamou.");
                return false;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] originais = renderers[i].sharedMaterials;
                if (originais.Length == 0)
                {
                    Material unico = MaterialPacote(null, tint, nome);
                    if (unico == null) return false;
                    renderers[i].sharedMaterial = unico;
                    continue;
                }
                Material[] novos = new Material[originais.Length];
                for (int j = 0; j < originais.Length; j++)
                {
                    novos[j] = MaterialPacote(originais[j], tint, nome);
                    if (novos[j] == null)
                    {
                        AvisoPacoteUmaVez("sem-shader:" + nome,
                            "[Quest] pacote " + nome + " sem shader " +
                            "compativel p/ refazer o material; " +
                            "instancia descartada.");
                        return false;
                    }
                }
                renderers[i].sharedMaterials = novos;
            }
            return renderers.Length > 0;
        }

        // Propriedade existe E e de cor/vetor (ShaderGraph pode
        // ter _BaseColor como textura; GetColor ali nao vale).
        static bool PropriedadeCor(Material mat, string nome)
        {
            if (mat == null || mat.shader == null ||
                !mat.HasProperty(nome)) return false;
            int indice = mat.shader.FindPropertyIndex(nome);
            if (indice < 0) return false;
            UnityEngine.Rendering.ShaderPropertyType tipo =
                mat.shader.GetPropertyType(indice);
            return tipo ==
                UnityEngine.Rendering.ShaderPropertyType.Color ||
                tipo ==
                UnityEngine.Rendering.ShaderPropertyType.Vector;
        }

        // Cor salva no material mesmo com o shader ausente
        // (VilaMedieval e URP num projeto sem URP, o material
        // nasce com shader de erro e HasProperty nao enxerga
        // _BaseColor, mas o valor continua salvo no .mat).
        // GetPropertyNames lista o que esta salvo, entao o
        // GetColor so e chamado p/ nome confirmado.
        static bool CorSalvaPacote(Material mat, string nome,
                                   out Color cor)
        {
            cor = Color.white;
            if (mat == null) return false;
            if (PropriedadeCor(mat, nome))
            {
                cor = mat.GetColor(nome);
                return true;
            }
            // MaterialPropertyType nao tem Color: cor salva
            // no .mat aparece na lista de Vector.
            MaterialPropertyType[] tipos =
            {
                MaterialPropertyType.Vector
            };
            for (int t = 0; t < tipos.Length; t++)
            {
                string[] salvas = mat.GetPropertyNames(tipos[t]);
                for (int i = 0; i < salvas.Length; i++)
                {
                    if (salvas[i] != nome) continue;
                    cor = mat.GetColor(nome);
                    return true;
                }
            }
            return false;
        }

        static bool PropriedadeTextura(Material mat, string nome)
        {
            if (mat == null || mat.shader == null ||
                !mat.HasProperty(nome)) return false;
            int indice = mat.shader.FindPropertyIndex(nome);
            return indice >= 0 && mat.shader.GetPropertyType(indice) ==
                UnityEngine.Rendering.ShaderPropertyType.Texture;
        }

        // Textura difusa do material original, qualquer que seja
        // o nome da propriedade: candidatos conhecidos primeiro
        // (inclui _BaseColor-textura dos ShaderGraph do pacote),
        // depois qualquer propriedade de textura que nao seja
        // mapa auxiliar (metallic/normal/emissao/mascara...).
        static Texture TexturaDifusaPacote(Material original,
            out string fonte, out Vector2 escalaUV,
            out Vector2 offsetUV)
        {
            fonte = "nenhuma";
            escalaUV = Vector2.one;
            offsetUV = Vector2.zero;
            string[] candidatos =
            {
                "_BaseMap", "_MainTex", "_BaseColor", "_Diffuse",
                "_Albedo", "_Albedo_Map", "_AlbedoMap",
                "_ColorMap", "_Tex", "_Texture"
            };
            for (int i = 0; i < candidatos.Length; i++)
            {
                if (!PropriedadeTextura(original, candidatos[i]))
                    continue;
                Texture tex = original.GetTexture(candidatos[i]);
                if (tex == null) continue;
                fonte = candidatos[i];
                escalaUV = original.GetTextureScale(candidatos[i]);
                offsetUV = original.GetTextureOffset(candidatos[i]);
                return tex;
            }
            if (original.shader != null)
            {
                int total = original.shader.GetPropertyCount();
                for (int i = 0; i < total; i++)
                {
                    if (original.shader.GetPropertyType(i) !=
                        UnityEngine.Rendering.ShaderPropertyType
                            .Texture) continue;
                    string nome = original.shader.GetPropertyName(i);
                    string minusculo = nome.ToLowerInvariant();
                    if (minusculo.Contains("metallic") ||
                        minusculo.Contains("smoothness") ||
                        minusculo.Contains("normal") ||
                        minusculo.Contains("bump") ||
                        minusculo.Contains("emission") ||
                        minusculo.Contains("occlusion") ||
                        minusculo.Contains("mask") ||
                        minusculo.Contains("spec") ||
                        minusculo.Contains("height") ||
                        minusculo.Contains("detail") ||
                        nome == "_MS") continue;
                    Texture tex = original.GetTexture(nome);
                    if (tex == null) continue;
                    fonte = nome + " (generica)";
                    escalaUV = original.GetTextureScale(nome);
                    offsetUV = original.GetTextureOffset(nome);
                    return tex;
                }
            }
            if (original.mainTexture != null)
            {
                fonte = "mainTexture";
                return original.mainTexture;
            }
            return null;
        }

        // Atlas da familia de modelo (Lote 17, corrigido apos a
        // foto de 24/12 com tudo branco): e a PRIMEIRA fonte de
        // textura, nao a ultima. Motivo provado nos arquivos:
        // os materiais dos pacotes sao URP Lit/ShaderGraph e o
        // projeto nao tem URP no manifest; com o shader ausente
        // a leitura de propriedade do material original nao e
        // confiavel. O atlas de cada familia e conhecido e o
        // caminho dele no ZIP foi conferido arquivo a arquivo.
        // Agua/portal ficam de fora (cor propria, transparente).
        // Agua pelo nome (cor/transparencia no codigo): o
        // "Ocean" do TinyFantasy e exato p/ nao pegar a familia
        // nova "Oceano_" (navio nao e agua), e a agua do oasis
        // entra junto.
        static bool EhAguaPacote(string nomePrefab)
        {
            string nome = nomePrefab ?? "";
            return nome.StartsWith("Waterfall") ||
                   nome.StartsWith("River") ||
                   nome == "Ocean" ||
                   nome.StartsWith("Ocean0") ||
                   nome == "Oasis_Water";
        }

        // Familia nova do Lote 18 (prefixo no nome do prefab).
        static bool FamiliaNovaPacote(string nomePrefab)
        {
            string nome = nomePrefab ?? "";
            return nome.StartsWith("Oceano_") ||
                   nome.StartsWith("Gelo_") ||
                   nome.StartsWith("Sombras_") ||
                   nome.StartsWith("Vila_") ||
                   nome.StartsWith("Mercado_") ||
                   nome.StartsWith("Oasis_") ||
                   nome.StartsWith("Deserto_") ||
                   nome.StartsWith("Floresta_");
        }

        static string AtlasReservaPacote(string nomePrefab)
        {
            return AtlasReservaPacote(nomePrefab, null);
        }

        static string AtlasReservaPacote(string nomePrefab,
                                         string nomeMaterial)
        {
            string nome = nomePrefab ?? "";
            // Modelos FREE (25/12): atlas cadastrado por familia,
            // primeira fonte como nos lotes 17/18 (material do
            // pacote e URP/ShaderGraph num projeto Built-in).
            // Slot Props do kit medieval usa a paleta gradiente
            // dele, nao o atlas das paredes.
            if (nome.StartsWith("KayKit_"))
                return PastaPacote +
                    "/KayKit/Texturas/skeleton_texture";
            if (nome.StartsWith("Free_"))
            {
                if (nomeMaterial != null &&
                    nomeMaterial.Contains("Props"))
                    return PastaPacote +
                        "/Free/Texturas/Gradient_Palette";
                if (nome == "Free_Pai" || nome == "Free_Mae")
                    return PastaPacote + "/Free/Texturas/Heroi_Albedo";
                if (nome == "Free_Slime" || nome == "Free_Tartaruga")
                    return PastaPacote +
                        "/Free/Texturas/Monstro_Albedo";
                if (nome == "Free_Mumia")
                    return PastaPacote + "/Free/Texturas/Mumia_Albedo";
                if (nome == "Free_DragaoSombras")
                    return PastaPacote +
                        "/Free/Texturas/Dragao_Roxo";
                if (nome == "Free_DragaoBrasas")
                    return PastaPacote +
                        "/Free/Texturas/Dragao_Vermelho";
                if (nome.StartsWith("Free_Arma") ||
                    nome.StartsWith("Free_Escudo") ||
                    nome.StartsWith("Free_Prop") ||
                    nome == "Free_Arco")
                    return PastaPacote +
                        "/Free/Texturas/Armory_Atlas";
                if (nome.StartsWith("Free_Vila"))
                    return PastaPacote +
                        "/Free/Texturas/Atlas_BaseColor";
                return PastaPacote + "/Free/Texturas/Animal_Atlas";
            }
            // Lote 18, familias novas primeiro. Estrutura
            // combinada do ZIP: Pacotes/<Familia>/ com Prefabs,
            // Modelos, Materiais e Texturas. Se a pasta vier
            // "Textures", CarregarAtlasPacote tenta a troca.
            // Familia de paleta unica: atlas primeiro, como no
            // lote 17. Familia sem textura ou mista (cor chapada
            // por slot + uma textura): null aqui, p/ valer a
            // cor/textura do material original de cada slot, e
            // o atlas dela vira reserva secundaria (so entra em
            // slot branco sem textura, nunca por cima de cor).
            if (nome.StartsWith("Oceano_"))
                return PastaPacote +
                    "/Oceano/Texturas/ocean_assets_texture";
            if (nome == "Gelo_hut" || nome == "Gelo_igloo" ||
                nome == "Gelo_lamp")
                return null; // GeeZyy misto: mountains.001 + cor
            if (nome.StartsWith("Gelo_"))
                return PastaPacote +
                    "/GeloCabana/Texturas/winter_pack_texture";
            if (nome == "Sombras_buried_grave1")
                return PastaPacote + "/Sombras/Texturas/Ground";
            if (nome.StartsWith("Sombras_"))
                return null; // cor e vertex color, sem atlas
            if (nome.StartsWith("Vila_"))
                return null; // cor chapada nos materiais
            if (nome.StartsWith("Mercado_"))
                return PastaPacote +
                    "/Mercado/Texturas/market-stalls-colors";
            if (nome.StartsWith("Oasis_"))
                return PastaPacote + "/Oasis/Texturas/oasis-colors";
            if (nome.StartsWith("Deserto_"))
                return null; // GeeZyy: cor chapada
            if (nome.StartsWith("Floresta_"))
                return null; // GeeZyy misto: treecut + cor
            if (EhAguaPacote(nome))
                return null;
            if (nome == "Tree02" || nome == "Flower01" ||
                nome == "Grass01" || nome.StartsWith("Gate") ||
                nome.StartsWith("Portal") ||
                nome.StartsWith("Rock") ||
                nome.StartsWith("Cobble") ||
                nome.StartsWith("LM") ||
                nome.StartsWith("TreeStump") ||
                nome.StartsWith("GroundPadding"))
                return PastaPacote + "/TinyFantasy/Texture/Base Map";
            if (nome.StartsWith("pine_") ||
                nome.StartsWith("bush_") ||
                nome.StartsWith("rock_snowy") ||
                nome.StartsWith("stump_"))
                return PastaPacote + "/Pinheiros/Textures/texture";
            if (nome.StartsWith("House_") || nome == "Boat" ||
                nome == "Lantern" || nome == "Bench" ||
                nome == "Crate" || nome == "Fence")
                return PastaPacote +
                    "/VilaFantasia/Textures/Gradient";
            if (nome.StartsWith("House") ||
                nome.StartsWith("Jar") || nome == "TriplePalms")
                return PastaPacote +
                    "/VilaDeserto/Textures/desert-village-colors";
            if (nome.StartsWith("Jem_") ||
                nome.StartsWith("Coral_") ||
                nome.StartsWith("Bones_"))
                return PastaPacote +
                    "/Pandazole/Natureza/Textures/PandaMat";
            if (nome == "Campfire" || nome.StartsWith("Tent_"))
                return PastaPacote +
                    "/Pandazole/Sobrevivencia/Textures/PandaMat";
            if (nome.StartsWith("SM_Rewards_"))
                return PastaPacote +
                    "/Recompensas/Texture/Texture_BaseColor_v02";
            return PastaPacote + "/CartoonNature/Palette_Nature";
        }

        // Atlas de reserva secundaria das familias mistas do
        // Lote 18: so entra quando o slot nao tem textura do
        // material original E a cor dele e branca (slot sem
        // cor propria). Slot com cor chapada nunca recebe
        // atlas por cima (hut marrom nao vira montanha).
        static string AtlasSecundarioPacote(string nomePrefab)
        {
            string nome = nomePrefab ?? "";
            if (nome == "Gelo_hut" || nome == "Gelo_igloo" ||
                nome == "Gelo_lamp")
                return PastaPacote +
                    "/GeloGeeZyy/Texturas/mountains.001";
            if (nome.StartsWith("Floresta_"))
                return PastaPacote +
                    "/FlorestaGeeZyy/Texturas/treecut";
            return null;
        }

        // Carrega o atlas tentando tambem a pasta trocada
        // (Texturas x Textures): a estrutura combinada do ZIP
        // do lote 18 e Texturas, mas o caminho do Oceano foi
        // passado como Textures, qualquer um dos dois vale e
        // o log diz qual carregou.
        static Texture2D CarregarAtlasPacote(string caminho,
                                             out string usado)
        {
            usado = caminho;
            if (caminho == null) return null;
            Texture2D tex = Resources.Load<Texture2D>(caminho);
            if (tex != null) return tex;
            string trocado = null;
            if (caminho.Contains("/Texturas/"))
                trocado = caminho.Replace("/Texturas/",
                                          "/Textures/");
            else if (caminho.Contains("/Textures/"))
                trocado = caminho.Replace("/Textures/",
                                          "/Texturas/");
            if (trocado != null)
            {
                tex = Resources.Load<Texture2D>(trocado);
                if (tex != null) usado = trocado;
            }
            return tex;
        }

        // Cor chapada de verdade no material original (slot
        // pintado de marrom, creme, cinza...), diferente do
        // branco multiplicador de paleta/atlas. Creme da Vila
        // (0,93/0,91/0,83) conta, branco exato nao.
        static bool CorSignificativaPacote(Color cor)
        {
            return Mathf.Abs(1f - cor.r) > 0.03f ||
                   Mathf.Abs(1f - cor.g) > 0.03f ||
                   Mathf.Abs(1f - cor.b) > 0.03f;
        }

        // Cor de reserva por modelo: se nem atlas nem textura
        // do material existirem, a peca nasce com esta cor em
        // vez de branca, e o Console avisa em amarelo nomeando
        // o modelo. Nunca branco silencioso.
        static Color TintReservaPacote(string nomePrefab)
        {
            string nome = nomePrefab ?? "";
            if (nome.StartsWith("KayKit_"))
                return new Color(0.90f, 0.86f, 0.76f); // osso
            // Modelos FREE: cor nomeada se o atlas falhar.
            if (nome.StartsWith("Free_"))
            {
                if (nome.Contains("DragaoSombras"))
                    return new Color(0.38f, 0.24f, 0.58f);
                if (nome.Contains("DragaoBrasas"))
                    return new Color(0.72f, 0.24f, 0.16f);
                if (nome.Contains("Mumia"))
                    return new Color(0.86f, 0.78f, 0.60f);
                if (nome.Contains("Slime"))
                    return new Color(0.45f, 0.80f, 0.45f);
                if (nome.Contains("Tartaruga"))
                    return new Color(0.35f, 0.62f, 0.55f);
                if (nome.Contains("Pinguim"))
                    return new Color(0.30f, 0.36f, 0.50f);
                if (nome.Contains("Tigre"))
                    return new Color(0.90f, 0.55f, 0.25f);
                if (nome.Contains("Vila"))
                    return new Color(0.82f, 0.68f, 0.50f);
                if (nome.Contains("Arma") || nome.Contains("Escudo") ||
                    nome.Contains("Prop") || nome.Contains("Arco"))
                    return new Color(0.72f, 0.74f, 0.80f);
                return new Color(0.78f, 0.62f, 0.45f);
            }
            // Lote 18: cor nomeada de cada modelo novo (so
            // entra se atlas, textura e cor chapada falharem).
            if (nome.StartsWith("Oceano_"))
            {
                if (nome.Contains("Buoy"))
                    return new Color(0.85f, 0.25f, 0.18f);
                if (nome.Contains("Anemone"))
                    return new Color(0.72f, 0.42f, 0.85f);
                if (nome.Contains("Coral"))
                    return new Color(0.96f, 0.50f, 0.42f);
                if (nome.Contains("LongPlant"))
                    return new Color(0.22f, 0.58f, 0.34f);
                return new Color(0.50f, 0.36f, 0.24f); // navios
            }
            if (nome.StartsWith("Gelo_"))
            {
                if (nome.Contains("snowman") ||
                    nome.Contains("now_mound") ||
                    nome == "Gelo_igloo")
                    return new Color(0.90f, 0.94f, 1f);
                if (nome.Contains("Rock"))
                    return new Color(0.62f, 0.68f, 0.76f);
                if (nome.Contains("lamp"))
                    return new Color(0.98f, 0.78f, 0.38f);
                if (nome.Contains("birch"))
                    return new Color(0.78f, 0.74f, 0.70f);
                if (nome.Contains("Dead_Bush"))
                    return new Color(0.46f, 0.38f, 0.30f);
                return new Color(0.52f, 0.38f, 0.26f); // madeira
            }
            if (nome.StartsWith("Sombras_"))
            {
                if (nome.Contains("bone") ||
                    nome.Contains("sjull"))
                    return new Color(0.88f, 0.84f, 0.74f);
                if (nome.Contains("coffin"))
                    return new Color(0.38f, 0.26f, 0.18f);
                if (nome.Contains("fence"))
                    return new Color(0.26f, 0.26f, 0.32f);
                return new Color(0.52f, 0.50f, 0.60f); // pedra
            }
            if (nome.StartsWith("Vila_"))
            {
                if (nome.Contains("Well"))
                    return new Color(0.60f, 0.62f, 0.66f);
                if (nome.Contains("Hay"))
                    return new Color(0.88f, 0.72f, 0.34f);
                if (nome.Contains("Bucket"))
                    return new Color(0.42f, 0.52f, 0.68f);
                return new Color(0.56f, 0.42f, 0.28f); // madeira
            }
            if (nome.StartsWith("Mercado_"))
            {
                if (nome.Contains("Stall"))
                    return new Color(0.78f, 0.42f, 0.30f);
                if (nome.Contains("Jar"))
                    return new Color(0.72f, 0.44f, 0.28f);
                if (nome.Contains("Basket") ||
                    nome.Contains("Bag"))
                    return new Color(0.82f, 0.68f, 0.44f);
                return new Color(0.54f, 0.40f, 0.26f); // madeira
            }
            if (nome.StartsWith("Oasis_"))
            {
                if (nome.Contains("Palm"))
                    return new Color(0.30f, 0.62f, 0.30f);
                if (nome.Contains("Water"))
                    return new Color(0.25f, 0.60f, 0.85f, 0.55f);
                return new Color(0.84f, 0.70f, 0.48f); // ruinas
            }
            if (nome.StartsWith("Deserto_"))
            {
                if (nome.Contains("green_plant"))
                    return new Color(0.32f, 0.62f, 0.30f);
                return new Color(0.86f, 0.72f, 0.48f); // areia
            }
            if (nome.StartsWith("Floresta_"))
                return new Color(0.50f, 0.36f, 0.24f); // tronco
            if (nome.Contains("Sakura"))
                return new Color(0.95f, 0.62f, 0.72f);
            if (nome.Contains("Mushroom_FlyAgaric") ||
                nome.Contains("Flower_Red") ||
                nome.Contains("Tulip"))
                return new Color(0.82f, 0.25f, 0.20f);
            if (nome.Contains("Flower_Pink"))
                return new Color(0.94f, 0.55f, 0.72f);
            if (nome.Contains("Flower_Blue"))
                return new Color(0.35f, 0.50f, 0.92f);
            if (nome.Contains("Cactus") || nome.Contains("Oak") ||
                nome.Contains("Spruce") || nome.Contains("Palm") ||
                nome.Contains("Bush") || nome.Contains("Grass") ||
                nome == "Tree02" || nome == "Flower01" ||
                nome == "Grass01" || nome.StartsWith("pine_"))
                return new Color(0.30f, 0.62f, 0.28f);
            if (nome.Contains("Acacia") || nome.Contains("Log") ||
                nome.Contains("TreeStump") ||
                nome.Contains("Mushroom_Brown") || nome == "Boat")
                return new Color(0.52f, 0.36f, 0.22f);
            if (nome.StartsWith("Rock") ||
                nome.StartsWith("Cobble") ||
                nome.StartsWith("Gate") ||
                nome.StartsWith("GroundPadding"))
                return new Color(0.55f, 0.55f, 0.58f);
            if (nome.StartsWith("LM") || nome.StartsWith("Shore"))
                return new Color(0.45f, 0.62f, 0.38f);
            if (nome.StartsWith("House"))
                return new Color(0.85f, 0.68f, 0.48f);
            if (nome.StartsWith("Jem_"))
                return new Color(0.35f, 0.85f, 0.90f);
            if (nome.StartsWith("Bones_"))
                return new Color(0.88f, 0.84f, 0.74f);
            if (nome == "Campfire")
                return new Color(0.90f, 0.48f, 0.20f);
            if (nome.StartsWith("Tent_"))
                return new Color(0.78f, 0.70f, 0.52f);
            if (nome.StartsWith("SM_Rewards_"))
                return new Color(0.92f, 0.72f, 0.25f);
            if (nome.StartsWith("Portal"))
                return new Color(0.45f, 0.80f, 0.55f);
            return new Color(0.62f, 0.58f, 0.52f);
        }

        // Sombras (Lote 18): material do codigo com o shader
        // de vertex color do pacote (Custom/VertexColorsStandard,
        // surface shader Built-in que le COLOR do vertice, o
        // projeto nao tem URP, entao ele funciona como veio).
        // Se esse shader nao estiver no projeto, tenta clonar
        // o material original se o shader dele resolver, se
        // nenhum resolver, devolve null e quem chamou descarta
        // a instancia (fica o provisorio) -- nunca branco nem
        // rosa silencioso. O _Color desse shader nao entra no
        // surf (Albedo = vertex color), entao tint nao tinge:
        // quem coloca passa tint null.
        static Material MaterialVertexColorPacote(
            Material original, Color? tint, string nomePrefab)
        {
            // Auditoria 30/12: a chave era fixa e ignorava o
            // tint -- o primeiro tint (ou a falta dele) valia
            // p/ todas as pecas vertex color do Play. Hoje os
            // chamadores passam tint null, entao nada muda na
            // tela; a chave agora separa por cor pedida.
            Color corTint = tint.HasValue ? tint.Value : Color.white;
            string chave = "vertex-color:sombras:" +
                corTint.r.ToString("F3") + "," +
                corTint.g.ToString("F3") + "," +
                corTint.b.ToString("F3") + "," +
                corTint.a.ToString("F3");
            Material emCache;
            if (CacheMateriaisPacote.TryGetValue(chave,
                                                 out emCache) &&
                emCache != null)
            {
                materiaisReutilizados++;
                return emCache;
            }
            Shader shader = Shader.Find(
                "Custom/VertexColorsStandard");
            string via = "shader Custom/VertexColorsStandard";
            Material m = null;
            if (shader != null)
            {
                m = new Material(shader);
            }
            else if (original != null && original.shader != null &&
                     original.shader.name !=
                         "Hidden/InternalErrorShader" &&
                     Shader.Find(original.shader.name) != null)
            {
                m = new Material(original);
                via = "clone do material original " +
                      original.name + " (shader " +
                      original.shader.name + ")";
            }
            if (m == null)
            {
                AvisoPacoteUmaVez("vertex-sem-shader:" + nomePrefab,
                    "[Quest] pacote " + nomePrefab +
                    " e vertex color mas o shader " +
                    "Custom/VertexColorsStandard nao foi " +
                    "encontrado (shader do pacote fora do ZIP?); " +
                    "instancia descartada, fica o provisorio " +
                    "em vez de lapide branca.");
                return null;
            }
            m.enableInstancing = true;
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_Color"))
                m.SetColor("_Color",
                           tint.HasValue ? tint.Value : Color.white);
            if (m.HasProperty("_Glossiness"))
                m.SetFloat("_Glossiness", 0.12f);
            if (m.HasProperty("_Metallic"))
                m.SetFloat("_Metallic", 0f);
            if (PacoteLogMaterial.Add(nomePrefab + ":vertex"))
                Debug.Log("[Quest] pacote " + nomePrefab +
                    " material " +
                    (original != null ? original.name : "?") +
                    " VERTEX COLOR via " + via +
                    " (cor vem do vertice, sem atlas).");
            materiaisCriados++;
            CacheMateriaisPacote[chave] = m;
            return m;
        }

        // Material do codigo a partir do original, com cache por
        // textura + cor final (base x tint) + modo + UV + extras.
        // Cache limpo entre Plays e material destruido recriado.
        static Material MaterialPacote(Material original, Color? tint,
            string nomePrefab)
        {
            Texture textura = null;
            Vector2 escalaUV = Vector2.one;
            Vector2 offsetUV = Vector2.zero;
            Color corBase = Color.white;
            float smoothness = 0.08f;
            float metallic = 0f;
            Texture normalMap = null;
            float bumpScale = 1f;
            Color emissao = Color.black;
            Texture emissaoMap = null;
            string fonteTextura = "nenhuma";
            bool transparente = false;
            bool recorte = false;
            float cutoff = 0.5f;

            // Lote 18 (Sombras): a cor e VERTEX COLOR, com
            // material Vertexcolor e shader proprio Built-in
            // (Custom/VertexColorsStandard, surface shader que
            // le COLOR do vertice). Converter p/ o material do
            // codigo (Standard) apagaria a cor e a lapide
            // nasceria branca/cinza chapada, entao este caminho
            // e separado e nunca cai no conversor comum. A
            // excecao e o buried_grave1, que usa Ground.png.
            if ((nomePrefab ?? "").StartsWith("Sombras_") &&
                nomePrefab != "Sombras_buried_grave1")
                return MaterialVertexColorPacote(original, tint,
                                                 nomePrefab);

            if (original != null)
            {
                // Cor primeiro (Lote 18): familia nova tem slot
                // de cor chapada (Vila, GeeZyy, chao da barraca
                // do Mercado) e a decisao atlas x cor depende
                // dela. Cor so de propriedade de COR: _BaseColor
                // nos ShaderGraph e textura, GetColor nele nao
                // vale.
                Color corSalva;
                if (CorSalvaPacote(original, "_BaseColor",
                                   out corSalva))
                    corBase = corSalva;
                else if (CorSalvaPacote(original, "_Color",
                                        out corSalva))
                    corBase = corSalva;
                // Correcao arvore branca (24/12): nos materiais
                // ShaderGraph do pacote (Tree01/Grass01, shader
                // Grass) o atlas NAO esta em _BaseMap/_MainTex: a
                // propriedade de textura se chama _BaseColor.
                // Procurar so os nomes URP/Standard achava null e
                // a copa nascia branca. Busca generica por tipo de
                // propriedade do shader cobre esse e os proximos.
                // Atlas da familia primeiro (caminho conferido
                // no ZIP); textura do material original so se o
                // atlas nao carregar. O caminho antigo da paleta
                // do Cartoon (dentro de Scenes/...fbm) tambem e
                // tentado, p/ quem nao reextrair o ZIP novo.
                // Lote 18: slot novo com cor chapada e sem
                // textura propria NAO recebe atlas (a cor dele
                // e a pintura), slot branco de paleta recebe.
                string atlas = AtlasReservaPacote(nomePrefab,
                    original != null ? original.name : null);
                Texture texturaOriginal = null;
                string fonteOriginal = "nenhuma";
                Vector2 escalaOriginal = Vector2.one;
                Vector2 offsetOriginal = Vector2.zero;
                // Textura do original sempre lida: e a reserva
                // se o atlas nao carregar (regra do lote 17) e
                // decide o slot chapado nas familias novas.
                texturaOriginal = TexturaDifusaPacote(
                    original, out fonteOriginal,
                    out escalaOriginal, out offsetOriginal);
                bool slotChapado = FamiliaNovaPacote(nomePrefab) &&
                    texturaOriginal == null &&
                    CorSignificativaPacote(corBase);
                if (atlas != null && !slotChapado)
                {
                    string usado;
                    textura = CarregarAtlasPacote(atlas, out usado);
                    if (textura != null)
                        fonteTextura = "atlas da familia " + usado;
                    else if (atlas.EndsWith("Palette_Nature"))
                    {
                        string antigo = PastaPacote +
                            "/CartoonNature/Scenes/Main_Scene/" +
                            "Materials_And_Textures.fbm/" +
                            "Palette_Nature";
                        textura =
                            Resources.Load<Texture2D>(antigo);
                        if (textura != null)
                            fonteTextura =
                                "atlas da familia " + antigo;
                    }
                }
                if (textura == null && texturaOriginal != null)
                {
                    textura = texturaOriginal;
                    fonteTextura = fonteOriginal;
                    escalaUV = escalaOriginal;
                    offsetUV = offsetOriginal;
                }
                if (textura == null && slotChapado)
                    fonteTextura =
                        "cor chapada do material original";
                // Familia mista (hut/igloo/lamp, Floresta): slot
                // branco sem textura ganha o atlas secundario
                // antes de qualquer tint de reserva.
                if (textura == null &&
                    !CorSignificativaPacote(corBase))
                {
                    string secundario =
                        AtlasSecundarioPacote(nomePrefab);
                    if (secundario != null)
                    {
                        string usadoSec;
                        textura = CarregarAtlasPacote(secundario,
                                                      out usadoSec);
                        if (textura != null)
                            fonteTextura =
                                "atlas secundario " + usadoSec;
                    }
                }
                // Agua do pacote: cor vem de _DeepWaterColor, sem
                // textura difusa; sem isto o rio/oceano nascia
                // branco opaco.
                if (PropriedadeCor(original, "_DeepWaterColor"))
                {
                    corBase = original.GetColor("_DeepWaterColor");
                    transparente = true;
                }
                // Portal: _Color HDR (ex.: verde 3.7) e brilho;
                // base fica na cor normalizada e o excesso vira
                // emissao, em vez de estourar o difuso.
                if (corBase.r > 1f || corBase.g > 1f ||
                    corBase.b > 1f)
                {
                    emissao = corBase;
                    float maior = Mathf.Max(corBase.r,
                        Mathf.Max(corBase.g, corBase.b));
                    corBase = new Color(corBase.r / maior,
                        corBase.g / maior, corBase.b / maior,
                        corBase.a);
                }
                if (original.HasProperty("_Smoothness"))
                    smoothness = original.GetFloat("_Smoothness");
                else if (original.HasProperty("_Glossiness"))
                    smoothness = original.GetFloat("_Glossiness");
                if (original.HasProperty("_Metallic"))
                    metallic = original.GetFloat("_Metallic");
                if (original.HasProperty("_BumpMap"))
                    normalMap = original.GetTexture("_BumpMap");
                if (normalMap != null &&
                    original.HasProperty("_BumpScale"))
                    bumpScale = original.GetFloat("_BumpScale");
                if (PropriedadeCor(original, "_EmissionColor") &&
                    emissao == Color.black)
                    emissao = original.GetColor("_EmissionColor");
                if (original.HasProperty("_EmissionMap"))
                    emissaoMap = original.GetTexture("_EmissionMap");
                // DefaultPBR tem _EmissionColor 12x branco COM
                // mapa (mapa e quase preto, so pontos acendem).
                // Copiar a cor sem o mapa acendia a peca inteira
                // de branco (pedra/portao/montanha da foto). Sem
                // mapa, emissao fica no teto de 1 por canal.
                if (emissaoMap == null)
                {
                    // Sem mapa, emissao do material original e
                    // ignorada: Rewards_M traz _EmissionColor
                    // branco (1,1,1) com a keyword desligada e
                    // o bau acenderia branco; DefaultPBR traz
                    // 12x branco. So o portal HDR (cor base
                    // estourada, tratada acima) mantem brilho.
                    bool portalHdr =
                        (nomePrefab ?? "").StartsWith("Portal") ||
                        (nomePrefab ?? "").StartsWith("Gate03");
                    if (!portalHdr) emissao = Color.black;
                    else emissao = new Color(
                        Mathf.Min(emissao.r, 1f),
                        Mathf.Min(emissao.g, 1f),
                        Mathf.Min(emissao.b, 1f), emissao.a);
                }
                else
                    emissao = new Color(
                        Mathf.Min(emissao.r, 1.5f),
                        Mathf.Min(emissao.g, 1.5f),
                        Mathf.Min(emissao.b, 1.5f), emissao.a);
                if (original.HasProperty("_Cutoff"))
                    cutoff = original.GetFloat("_Cutoff");

                // Transparente/agua detectavel: _Surface 1 (URP),
                // _Mode 2/3 (Standard), fila transparente, shader
                // com Transparent/Water no nome ou alpha da cor.
                string nomeShader = original.shader != null
                    ? original.shader.name : "";
                transparente = transparente ||
                    (original.HasProperty("_Surface") &&
                     original.GetFloat("_Surface") > 0.5f) ||
                    (original.HasProperty("_Mode") &&
                     original.GetFloat("_Mode") > 1.5f) ||
                    original.renderQueue >=
                        (int)UnityEngine.Rendering.RenderQueue
                            .Transparent ||
                    nomeShader.Contains("Transparent") ||
                    nomeShader.Contains("Water") ||
                    corBase.a < 0.999f;
                // Recorte alfa (folha/flor/grama): _AlphaClip (URP),
                // _Mode 1 (Standard Cutout), keyword ou fila
                // AlphaTest. Sem isto a folha vira retangulo.
                recorte = !transparente &&
                    ((original.HasProperty("_AlphaClip") &&
                      original.GetFloat("_AlphaClip") > 0.5f) ||
                     (original.HasProperty("_Mode") &&
                      Mathf.Abs(original.GetFloat("_Mode") - 1f) <
                          0.5f) ||
                     original.IsKeywordEnabled("_ALPHATEST_ON") ||
                     original.renderQueue ==
                         (int)UnityEngine.Rendering.RenderQueue
                             .AlphaTest);
            }

            // Agua pelo nome: material ShaderGraph sem URP nao
            // entrega cor/transparencia; sem isto rio/oceano/
            // cachoeira nascem branco opaco. EhAguaPacote nao
            // pega a familia Oceano_ (navio nao e agua) e pega
            // Oasis_Water. Com textura (paleta do oasis), a
            // cor branca multiplicadora fica, o azul de
            // reserva so entra sem textura.
            if (EhAguaPacote(nomePrefab))
            {
                transparente = true;
                recorte = false;
                if (textura == null &&
                    corBase.r > 0.95f && corBase.g > 0.95f &&
                    corBase.b > 0.95f)
                    corBase = new Color(0.25f, 0.55f, 0.85f,
                                        0.75f);
                else if (corBase.a > 0.95f)
                    corBase.a = 0.75f;
            }
            // Low-poly fosco: DefaultPBR vem com smoothness 1
            // (espelho) e o topo da pedra estoura branco no
            // sol. Teto baixo e metallic zero p/ todo pacote.
            smoothness = Mathf.Min(smoothness, 0.35f);
            metallic = 0f;
            if (textura == null &&
                !CorSignificativaPacote(corBase))
            {
                // Ultima rede: cor de reserva do modelo em vez
                // de branco, com aviso amarelo nomeando ele.
                // Vale tambem p/ transparente (agua do oasis
                // sem textura nasceria branco translucido).
                // Slot com cor chapada de verdade (Vila/GeeZyy)
                // nao entra aqui: a cor dele e a pintura e fica.
                float alphaAntes = corBase.a;
                corBase = TintReservaPacote(nomePrefab);
                if (transparente)
                    corBase.a = alphaAntes < 0.95f
                        ? Mathf.Max(alphaAntes, 0.45f) : 0.75f;
                fonteTextura = "SEM TEXTURA, tint de reserva";
                AvisoPacoteUmaVez("sem-textura:" + nomePrefab,
                    "[Quest] pacote " + nomePrefab +
                    " SEM textura (atlas e material falharam); " +
                    "usado tint de reserva " + corBase + ".");
            }
            else if (textura == null && fonteTextura == "nenhuma")
                fonteTextura =
                    "cor chapada do material original";
            Color cor = corBase;
            if (tint.HasValue) cor = cor * tint.Value;
            // Opaco/recorte forca alpha 1 (regra do Mat); no
            // transparente o alpha preservado e o da cor base,
            // multiplicado pelo alpha do tint se houver tint.
            if (!transparente) cor.a = 1f;
            cor.a = Mathf.Clamp01(cor.a);
            bool temEmissao = emissao.r > 0.01f ||
                              emissao.g > 0.01f ||
                              emissao.b > 0.01f;

            string chave = "pacote:" +
                (textura != null ? textura.GetEntityId().GetHashCode().ToString()
                                 : "sem-tex") + ":" +
                cor.r.ToString("F3") + "," + cor.g.ToString("F3") +
                "," + cor.b.ToString("F3") + "," +
                cor.a.ToString("F3") + ":" +
                (transparente ? "transp" : recorte ? "recorte"
                                                   : "opaco") + ":" +
                cutoff.ToString("F2") + ":" +
                escalaUV.x.ToString("F3") + "x" +
                escalaUV.y.ToString("F3") + "+" +
                offsetUV.x.ToString("F3") + "+" +
                offsetUV.y.ToString("F3") + ":" +
                smoothness.ToString("F2") + ":" +
                metallic.ToString("F2") + ":" +
                (normalMap != null
                    ? normalMap.GetEntityId().GetHashCode().ToString()
                    : "sem-normal") + ":" +
                bumpScale.ToString("F2") + ":" +
                (emissaoMap != null
                    ? emissaoMap.GetEntityId().GetHashCode().ToString()
                    : "sem-emissao-map") + ":" +
                (temEmissao
                    ? emissao.r.ToString("F2") + "," +
                      emissao.g.ToString("F2") + "," +
                      emissao.b.ToString("F2")
                    : "sem-emissao");
            if (original != null &&
                PacoteLogMaterial.Add(nomePrefab + ":" +
                                      original.name))
                Debug.Log("[Quest] pacote " + nomePrefab +
                    " material " + original.name + " shader " +
                    (original.shader != null
                        ? original.shader.name : "?") +
                    " textura " +
                    (textura != null ? textura.name : "NENHUMA") +
                    " via " + fonteTextura + " cor " + cor +
                    " emissao " + emissao +
                    (emissaoMap != null
                        ? " com mapa " + emissaoMap.name
                        : " sem mapa") + ".");
            Material m;
            if (CacheMateriaisPacote.TryGetValue(chave, out m) &&
                m != null &&
                (textura == null || m.mainTexture == textura))
            {
                materiaisReutilizados++;
                return m;
            }

            Shader shader = ShaderBase();
            if (shader == null) return null;
            m = new Material(shader);
            m.enableInstancing = true;
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", textura);
                m.SetTextureScale("_BaseMap", escalaUV);
                m.SetTextureOffset("_BaseMap", offsetUV);
            }
            if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", textura);
                m.SetTextureScale("_MainTex", escalaUV);
                m.SetTextureOffset("_MainTex", offsetUV);
            }
            m.mainTexture = textura;
            m.mainTextureScale = escalaUV;
            m.mainTextureOffset = offsetUV;
            m.color = cor;
            if (m.HasProperty("_BaseColor"))
                m.SetColor("_BaseColor", cor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
            if (m.HasProperty("_Glossiness"))
                m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness"))
                m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic"))
                m.SetFloat("_Metallic", metallic);
            if (normalMap != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normalMap);
                if (m.HasProperty("_BumpScale"))
                    m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (temEmissao && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissao);
                if (emissaoMap != null &&
                    m.HasProperty("_EmissionMap"))
                {
                    m.SetTexture("_EmissionMap", emissaoMap);
                    m.SetTextureScale("_EmissionMap", escalaUV);
                    m.SetTextureOffset("_EmissionMap", offsetUV);
                }
            }
            if (transparente)
            {
                // URP Lit e Standard aceitam virar transparente;
                // shader legado sem essas propriedades fica opaco
                // (alpha perdido, mas sem rosa e sem sumir).
                if (m.HasProperty("_Surface"))
                {
                    m.SetFloat("_Surface", 1f);
                    if (m.HasProperty("_Blend"))
                        m.SetFloat("_Blend", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                if (m.HasProperty("_Mode"))
                    m.SetFloat("_Mode", 3f);
                if (m.HasProperty("_SrcBlend"))
                    m.SetInt("_SrcBlend",
                        (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend"))
                    m.SetInt("_DstBlend",
                        (int)UnityEngine.Rendering.BlendMode
                            .OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite"))
                    m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue =
                    (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else if (recorte)
            {
                if (m.HasProperty("_Surface"))
                    m.SetFloat("_Surface", 0f);
                if (m.HasProperty("_AlphaClip"))
                    m.SetFloat("_AlphaClip", 1f);
                if (m.HasProperty("_Mode"))
                    m.SetFloat("_Mode", 1f);
                if (m.HasProperty("_Cutoff"))
                    m.SetFloat("_Cutoff", cutoff);
                if (m.HasProperty("_ZWrite"))
                    m.SetFloat("_ZWrite", 1f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue =
                    (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else
            {
                if (m.HasProperty("_Surface"))
                    m.SetFloat("_Surface", 0f);
                if (m.HasProperty("_AlphaClip"))
                    m.SetFloat("_AlphaClip", 0f);
                if (m.HasProperty("_Mode"))
                    m.SetFloat("_Mode", 0f);
                m.renderQueue =
                    (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }
            materiaisCriados++;
            CacheMateriaisPacote[chave] = m;
            return m;
        }

        // ---------------- Herois (provisorios) ----------------

        // Herois chibi da referencia do Edlu (Lote 2): cabeca grande,
        // cores vivas. Lote 10: o corpo nasce SEM arma colada - as
        // pecas equipadas encaixam nos sockets (mao direita,
        // esquerda, corpo), do FBX proprio da peca ou do
        // provisorio por codigo. O boneco 3D que o Edlu gerar deve
        // vir so o personagem, sem espada/escudo na mao.
        public static GameObject CriarHeroi(int heroi)
        {
            // Pecas iniciais da Bolsa (conjuge/historia).
            return CriarHeroi(heroi, 0, 10, 20);
        }

        // Heroi com as pecas equipadas (ids do catalogo). E o mesmo
        // caminho do mapa, da batalha e da previa da Bolsa: a mesma
        // espada aparece nos tres lugares.
        public static GameObject CriarHeroi(int heroi, int equipArma,
            int equipEscudo, int equipRoupa)
        {
            string arquivo = heroi == 0 ? "Heroi_Pai" : "Heroi_Mae";
            // Pai (revisado 2026-12-31) e Mae (revisada
            // 2027-01-02, Drive pasta muse) do Cue: FBX Tripo
            // com rig Mixamo. Foto do Play dele (02/01): com
            // correcao -90 o Pai lutava de costas (capa pra
            // camera, rosto pro lado contrario do inimigo) --
            // a frente desses FBX e -X, nao +X como o Goblin.
            // Correcao +90 leva a frente p/ +Z: batalha (raiz
            // +90) mostra o perfil olhando pro inimigo, mapa
            // anda na direcao do LookRotation e a Bolsa (camera
            // em +Z) mostra o rosto. Textura <arquivo>_Color.jpg
            // ao lado do FBX, ligada direto. Sem o FBX na pasta,
            // cai no provisorio FREE abaixo.
            GameObject modelo = TentarModelo(
                "Modelos3D/Herois/" + arquivo, 2.6f,
                arquivo, 90f,
                "Modelos3D/Herois/" + arquivo + "_Color");
            if (modelo != null)
            {
                AplicarEquipamento(modelo, equipArma, equipEscudo,
                                   equipRoupa);
                return modelo;
            }
            // Provisorio bonito dos pacotes FREE (Tiny Hero Duo
            // Polyart): so sem o FBX proprio do Edlu, que continua
            // mandando. A espada/escudo que vem no prefab sai de
            // cena: quem aparece na mao e a peca da Bolsa, no
            // socket weapon_r/weapon_l do rig.
            GameObject heroiFree = TentarPacote(
                heroi == 0 ? "Free_Pai" : "Free_Mae", null,
                Vector3.zero, 2.6f, 0f, null);
            if (heroiFree != null)
            {
                EsconderArmasDoPrefabFree(heroiFree.transform);
                AplicarEquipamento(heroiFree, equipArma,
                                   equipEscudo, equipRoupa);
                return heroiFree;
            }
            Color corRoupa = Catalogo.EquipPorId(equipRoupa).cor;

            var raiz = new GameObject(arquivo + "_Provisorio");
            Transform t = raiz.transform;
            Color pele = new Color(1.00f, 0.85f, 0.70f);
            Color olho = new Color(0.15f, 0.12f, 0.10f);
            if (heroi == 0)
            {
                Color prata = new Color(0.82f, 0.86f, 0.92f);
                Color azul = new Color(0.25f, 0.45f, 0.85f);
                Color vermelho = new Color(0.85f, 0.18f, 0.20f);
                Color castanho = new Color(0.10f, 0.09f, 0.11f); // cabelo preto curto
                Primitivo(PrimitiveType.Cube, t, "PernaE", new Vector3(-0.20f, 0.32f, 0f), new Vector3(0.30f, 0.64f, 0.34f), azul);
                Primitivo(PrimitiveType.Cube, t, "PernaD", new Vector3(0.20f, 0.32f, 0f), new Vector3(0.30f, 0.64f, 0.34f), azul);
                Primitivo(PrimitiveType.Cube, t, "BotaE", new Vector3(-0.20f, 0.07f, 0.06f), new Vector3(0.34f, 0.14f, 0.52f), new Color(0.30f, 0.20f, 0.14f));
                Primitivo(PrimitiveType.Cube, t, "BotaD", new Vector3(0.20f, 0.07f, 0.06f), new Vector3(0.34f, 0.14f, 0.52f), new Color(0.30f, 0.20f, 0.14f));
                Primitivo(PrimitiveType.Cube, t, "Tronco", new Vector3(0f, 1.02f, 0f), new Vector3(0.82f, 0.78f, 0.52f), prata);
                // Insignia pequena de guardiao: reforca o vermelho do pai
                // sem alterar o contorno do corpo, armadura ou sockets.
                Primitivo(PrimitiveType.Cube, t, "InsigniaGuardiao",
                    new Vector3(0f, 1.08f, 0.30f),
                    new Vector3(0.20f, 0.20f, 0.07f), vermelho,
                    0f, new Vector3(0f, 0f, 45f));
                Primitivo(PrimitiveType.Cube, t, "Cinto", new Vector3(0f, 0.68f, 0f), new Vector3(0.84f, 0.16f, 0.54f), new Color(0.45f, 0.30f, 0.16f));
                // Capa/peitoral vem da peca de roupa (socket corpo).
                Primitivo(PrimitiveType.Sphere, t, "OmbroE", new Vector3(-0.52f, 1.34f, 0f), new Vector3(0.42f, 0.42f, 0.42f), prata);
                Primitivo(PrimitiveType.Sphere, t, "OmbroD", new Vector3(0.52f, 1.34f, 0f), new Vector3(0.42f, 0.42f, 0.42f), prata);
                Primitivo(PrimitiveType.Cylinder, t, "BracoE", new Vector3(-0.58f, 0.98f, 0.05f), new Vector3(0.26f, 0.31f, 0.26f), prata);
                Primitivo(PrimitiveType.Cylinder, t, "BracoD", new Vector3(0.58f, 0.98f, 0.05f), new Vector3(0.26f, 0.31f, 0.26f), prata);
                Primitivo(PrimitiveType.Sphere, t, "MaoE", new Vector3(-0.58f, 0.64f, 0.08f), new Vector3(0.26f, 0.26f, 0.26f), pele);
                Primitivo(PrimitiveType.Sphere, t, "MaoD", new Vector3(0.58f, 0.64f, 0.08f), new Vector3(0.26f, 0.26f, 0.26f), pele);
                Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 1.86f, 0f), new Vector3(0.86f, 0.86f, 0.86f), pele);
                Primitivo(PrimitiveType.Sphere, t, "Cabelo", new Vector3(0f, 2.02f, -0.10f), new Vector3(0.92f, 0.65f, 0.92f), castanho);
                Primitivo(PrimitiveType.Sphere, t, "OlhoE", new Vector3(-0.16f, 1.88f, 0.40f), new Vector3(0.11f, 0.11f, 0.11f), olho);
                Primitivo(PrimitiveType.Sphere, t, "OlhoD", new Vector3(0.16f, 1.88f, 0.40f), new Vector3(0.11f, 0.11f, 0.11f), olho);
                // Lenco vermelho no pescoco
                Primitivo(PrimitiveType.Cylinder, t, "Lenco", new Vector3(0f, 1.48f, 0.06f), new Vector3(0.58f, 0.11f, 0.58f), vermelho);
                Primitivo(PrimitiveType.Cube, t, "LencoPonta", new Vector3(0.16f, 1.24f, 0.30f), new Vector3(0.24f, 0.42f, 0.08f), vermelho, 0f, new Vector3(0f, 0f, 10f));
                // Lote 10: sem espada/escudo colados no corpo - as
                // pecas equipadas entram pelos sockets abaixo.
            }
            else
            {
                pele = new Color(0.72f, 0.50f, 0.36f); // pele morena
                Color verde = new Color(0.30f, 0.65f, 0.38f);
                Color verdeEscuro = new Color(0.20f, 0.48f, 0.28f);
                Color ruivo = new Color(0.38f, 0.24f, 0.14f); // cabelo castanho cacheado
                Color marrom = new Color(0.45f, 0.30f, 0.16f);
                Cone(t, "Vestido", new Vector3(0f, 0f, 0f), 0.48f, 1.25f, corRoupa, 14);
                Primitivo(PrimitiveType.Cylinder, t, "Tronco", new Vector3(0f, 1.10f, 0f), new Vector3(0.62f, 0.17f, 0.62f), verdeEscuro);
                Primitivo(PrimitiveType.Cube, t, "Cinto", new Vector3(0f, 0.92f, 0f), new Vector3(0.66f, 0.14f, 0.66f), marrom);
                Primitivo(PrimitiveType.Cube, t, "BotaE", new Vector3(-0.20f, 0.08f, 0.10f), new Vector3(0.26f, 0.16f, 0.44f), marrom);
                Primitivo(PrimitiveType.Cube, t, "BotaD", new Vector3(0.20f, 0.08f, 0.10f), new Vector3(0.26f, 0.16f, 0.44f), marrom);
                Primitivo(PrimitiveType.Cylinder, t, "BracoE", new Vector3(-0.48f, 1.02f, 0.05f), new Vector3(0.24f, 0.30f, 0.24f), verde);
                Primitivo(PrimitiveType.Cylinder, t, "BracoD", new Vector3(0.48f, 1.02f, 0.05f), new Vector3(0.24f, 0.30f, 0.24f), verde);
                Primitivo(PrimitiveType.Sphere, t, "MaoE", new Vector3(-0.48f, 0.68f, 0.08f), new Vector3(0.24f, 0.24f, 0.24f), pele);
                Primitivo(PrimitiveType.Sphere, t, "MaoD", new Vector3(0.48f, 0.68f, 0.08f), new Vector3(0.24f, 0.24f, 0.24f), pele);
                Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 1.86f, 0f), new Vector3(0.84f, 0.84f, 0.84f), pele);
                Primitivo(PrimitiveType.Sphere, t, "Cabelo", new Vector3(0f, 2.02f, -0.14f), new Vector3(1.06f, 0.92f, 1.02f), ruivo);
                // Cachos volumosos em volta da cabeca + folhinha verde
                for (int i = 0; i < 7; i++)
                {
                    float ang = i * Mathf.PI * 2f / 7f;
                    Primitivo(PrimitiveType.Sphere, t, "Cacho" + i,
                        new Vector3(Mathf.Cos(ang) * 0.44f, 1.92f + Mathf.Sin(ang * 2f) * 0.10f,
                                    -0.14f + Mathf.Sin(ang) * 0.42f),
                        new Vector3(0.42f, 0.42f, 0.42f), ruivo);
                }
                Primitivo(PrimitiveType.Sphere, t, "Folhinha", new Vector3(0.38f, 2.34f, 0.18f), new Vector3(0.30f, 0.12f, 0.20f), new Color(0.35f, 0.80f, 0.35f), 0.3f, new Vector3(0f, 0f, -28f));
                // Capa/peitoral vem da peca de roupa (socket corpo).
                // Tranca ruiva do lado
                for (int i = 0; i < 4; i++)
                {
                    float d = 0.30f - i * 0.03f;
                    Primitivo(PrimitiveType.Sphere, t, "Tranca" + i,
                              new Vector3(0.42f + (i % 2) * 0.08f, 1.72f - i * 0.26f, -0.18f),
                              new Vector3(d, d, d), ruivo);
                }
                Primitivo(PrimitiveType.Sphere, t, "LacoTranca", new Vector3(0.50f, 0.66f, -0.18f), new Vector3(0.16f, 0.16f, 0.16f), new Color(0.35f, 0.70f, 0.85f));
                Primitivo(PrimitiveType.Sphere, t, "OlhoE", new Vector3(-0.16f, 1.88f, 0.39f), new Vector3(0.11f, 0.11f, 0.11f), olho);
                Primitivo(PrimitiveType.Sphere, t, "OlhoD", new Vector3(0.16f, 1.88f, 0.39f), new Vector3(0.11f, 0.11f, 0.11f), olho);
                // Lote 10/14: sem arma/arco colados - a espada
                // equipada entra na mao direita pelo socket.
            }
            // Sockets nas maos desenhadas (Lote 10): a empunhadura
            // da peca nasce na mao, lamina para cima e um pouco
            // para a frente; corpo no tronco.
            float maoX = heroi == 0 ? 0.58f : 0.48f;
            float maoY = heroi == 0 ? 0.64f : 0.68f;
            CriarSocketProvisorio(t, SocketMaoDireita,
                new Vector3(maoX, maoY, 0.14f), new Vector3(-10f, 0f, -14f));
            CriarSocketProvisorio(t, SocketMaoEsquerda,
                new Vector3(-maoX, maoY, 0.14f), new Vector3(0f, -16f, 6f));
            CriarSocketProvisorio(t, SocketCorpo,
                new Vector3(0f, 1.02f, 0f), Vector3.zero);
            AplicarEquipamento(raiz, equipArma, equipEscudo,
                               equipRoupa);
            return raiz;
        }

        // ---------------- Equipamento na mao (Lote 10) ----------------
        // Direcao do Edlu: ele gera o boneco 3D SO do personagem e
        // os modelos das armas/pecas SEPARADOS; o jogo encaixa cada
        // peca num socket, entao equipar na Bolsa troca a peca na
        // mao no mapa, na batalha (mesmo heroiObj) e na previa da
        // Bolsa (mesmo CriarHeroiEquipado). Sockets (Lote 14, so
        // arma/escudo/roupa, sem cajado nem peca nas costas):
        //   SocketMaoDireita  - arma (nos dois herois)
        //   SocketMaoEsquerda - escudo
        //   SocketCorpo       - roupa (capa/manto/armadura por cima)
        // No FBX do heroi, se existir um objeto/osso com um desses
        // nomes (ou nome de mao comum de rig), a peca encaixa nele;
        // senao o codigo cria o socket na posicao estimada da mao.
        // Cada peca: FBX proprio em
        // Resources/Modelos3D/Equipamentos/<slot>/<modelo>.fbx
        // (nome exato no Catalogo/LEIA-ME) ou provisorio por codigo
        // com forma/cor proprias do tier.

        // Espada/escudo embutidos no prefab do heroi FREE
        // (OHS03/OHS06/Shield05/Shield08 Polyart): escondidos p/
        // nao duplicar com a peca equipada da Bolsa.
        static void EsconderArmasDoPrefabFree(Transform t)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform filho = t.GetChild(i);
                if (filho.name.StartsWith("OHS") ||
                    filho.name.StartsWith("Shield"))
                    filho.gameObject.SetActive(false);
                else
                    EsconderArmasDoPrefabFree(filho);
            }
        }

        public const string SocketMaoDireita = "SocketMaoDireita";
        public const string SocketMaoEsquerda = "SocketMaoEsquerda";
        public const string SocketCorpo = "SocketCorpo";

        // Heroi ja equipado a partir do save (mapa, batalha, previa).
        public static GameObject CriarHeroiEquipado(int heroi, SaveJogo save)
        {
            if (save == null) return CriarHeroi(heroi, 0, 10, 20);
            return CriarHeroi(heroi, save.equipArma, save.equipEscudo,
                              save.equipRoupa);
        }

        // Troca as pecas de um heroi ja criado, sem recriar o corpo
        // (previa da Bolsa ao selecionar outra peca). Remove so os
        // filhos "Peca_*" dos sockets; corpo/osso nao sao tocados.
        public static void AtualizarEquipamento(GameObject heroiObj,
            int equipArma, int equipEscudo, int equipRoupa)
        {
            if (heroiObj == null) return;
            string[] sockets = { SocketMaoDireita, SocketMaoEsquerda,
                                 SocketCorpo };
            foreach (string nome in sockets)
            {
                Transform socket = EncontrarSocket(heroiObj, nome);
                if (socket == null) continue;
                for (int i = socket.childCount - 1; i >= 0; i--)
                {
                    Transform filho = socket.GetChild(i);
                    if (filho.name.StartsWith("Peca_"))
                        // Imediato: a previa renderiza no mesmo
                        // frame e nao pode mostrar a peca velha.
                        Object.DestroyImmediate(filho.gameObject);
                }
            }
            AplicarEquipamento(heroiObj, equipArma, equipEscudo,
                               equipRoupa);
        }

        // Encaixa as 3 pecas equipadas nos sockets do heroi.
        public static void AplicarEquipamento(GameObject heroiObj,
            int equipArma, int equipEscudo, int equipRoupa)
        {
            if (heroiObj == null) return;
            AnexarPeca(heroiObj, equipArma, SocketMaoDireita,
                       Vector3.zero, Vector3.zero);
            AnexarPeca(heroiObj, equipEscudo, SocketMaoEsquerda,
                       new Vector3(-0.10f, 0.34f, 0.20f), Vector3.zero);
            AnexarPeca(heroiObj, equipRoupa, SocketCorpo,
                       Vector3.zero, Vector3.zero);
        }

        static void AnexarPeca(GameObject heroiObj, int equipId,
                               string nomeSocket, Vector3 posLocal,
                               Vector3 rotLocal)
        {
            Transform socket = GarantirSocket(heroiObj, nomeSocket);
            GameObject peca = CriarPecaEquipamento(equipId);
            peca.transform.SetParent(socket, false);
            peca.transform.localPosition = posLocal;
            peca.transform.localRotation = Quaternion.Euler(rotLocal);
            // Osso de rig pode vir em escala 0,01 (FBX em cm): sem
            // compensar, a peca sumiria dentro da mao. Compensa a
            // escala herdada para a peca manter o tamanho desenhado
            // (a escala da raiz do heroi continua valendo por cima).
            Vector3 herdada = socket.lossyScale;
            peca.transform.localScale = new Vector3(
                herdada.x > 0.0001f ? 1f / herdada.x : 1f,
                herdada.y > 0.0001f ? 1f / herdada.y : 1f,
                herdada.z > 0.0001f ? 1f / herdada.z : 1f);
        }

        // Acha o socket (ou osso de mao do rig) na hierarquia.
        // Retorna null se nao houver - quem chama cria o estimado.
        public static Transform EncontrarSocket(GameObject raiz, string nome)
        {
            if (raiz == null) return null;
            string[] aliases;
            if (nome == SocketMaoDireita)
                aliases = new[] { SocketMaoDireita, "weapon_r",
                    "MaoDireita", "RightHand", "hand_r", "Hand_R",
                    "mixamorig:RightHand", "Bip001 R Hand",
                    "Right Hand" };
            else if (nome == SocketMaoEsquerda)
                aliases = new[] { SocketMaoEsquerda, "weapon_l",
                    "MaoEsquerda", "LeftHand", "hand_l", "Hand_L",
                    "mixamorig:LeftHand", "Bip001 L Hand",
                    "Left Hand" };
            else
                aliases = new[] { SocketCorpo, "Corpo", "Spine1",
                    "mixamorig:Spine1", "Bip001 Spine1" };
            foreach (string alias in aliases)
            {
                Transform achado = BuscarFilho(raiz.transform, alias);
                if (achado != null) return achado;
            }
            return null;
        }

        static Transform BuscarFilho(Transform pai, string nome)
        {
            if (pai.name == nome) return pai;
            for (int i = 0; i < pai.childCount; i++)
            {
                Transform achado = BuscarFilho(pai.GetChild(i), nome);
                if (achado != null) return achado;
            }
            return null;
        }

        // Posicao de mundo do socket (batalha: carga da magia e
        // arco do golpe saem da arma). false = sem socket.
        public static bool PosicaoSocket(GameObject raiz, string nome,
                                         out Vector3 posicao)
        {
            Transform socket = EncontrarSocket(raiz, nome);
            posicao = socket != null ? socket.position : Vector3.zero;
            return socket != null;
        }

        // Socket existente ou criado na posicao estimada. No heroi
        // provisorio as maos ficam em y~0,65; no FBX normalizado
        // (altura 2,6) a mao estimada fica em y~1,25. Quem cria o
        // corpo provisorio ja deixa os sockets prontos (CriarHeroi);
        // aqui so entra o FBX sem socket/osso reconhecido.
        static Transform GarantirSocket(GameObject raiz, string nome)
        {
            Transform existente = EncontrarSocket(raiz, nome);
            if (existente != null) return existente;
            var socket = new GameObject(nome);
            socket.transform.SetParent(raiz.transform, false);
            if (nome == SocketMaoDireita)
            {
                socket.transform.localPosition =
                    new Vector3(0.68f, 1.25f, 0.18f);
                socket.transform.localRotation =
                    Quaternion.Euler(-10f, 0f, -14f);
            }
            else if (nome == SocketMaoEsquerda)
            {
                socket.transform.localPosition =
                    new Vector3(-0.68f, 1.25f, 0.18f);
                socket.transform.localRotation =
                    Quaternion.Euler(0f, -16f, 6f);
            }
            else
            {
                socket.transform.localPosition =
                    new Vector3(0f, 1.45f, 0f);
            }
            return socket.transform;
        }

        // Socket do corpo provisorio, na mao desenhada.
        static void CriarSocketProvisorio(Transform t, string nome,
                                          Vector3 pos, Vector3 rotEuler)
        {
            var socket = new GameObject(nome);
            socket.transform.SetParent(t, false);
            socket.transform.localPosition = pos;
            socket.transform.localRotation = Quaternion.Euler(rotEuler);
        }

        // Altura desenhada de cada peca (unidades do heroi
        // provisorio, ~2,3 de altura): cresce com o tier para a
        // peca forte ler maior de longe.
        static float AlturaPeca(EquipDef e)
        {
            switch (e.slot)
            {
                case 1: return 0.98f + e.tier * 0.030f;  // escudo
                case 2: return 1.55f;                    // roupa
                default: return 1.45f + e.tier * 0.045f; // arma
            }
        }

        // Fracao da altura onde fica a empunhadura/centro: o codigo
        // apoia esse ponto no socket. Arma: cabo embaixo (16%);
        // escudo/roupa: centro.
        static float FracaoEmpunhadura(EquipDef e)
        {
            if (e.slot == 0) return 0.16f;
            return 0.50f;
        }

        // Peca pronta p/ encaixar: FBX do Edlu se existir (altura
        // normalizada, empunhadura na origem, frente +Z, lamina
        // para cima +Y), senao o provisorio por codigo.
        public static GameObject CriarPecaEquipamento(int equipId)
        {
            EquipDef e = Catalogo.EquipPorId(equipId);
            GameObject modelo = TentarModeloEquipamento(e);
            if (modelo != null) return modelo;
            // Peca dos pacotes FREE (Fantasy Armory) por tier:
            // arma/escudo do catalogo, elmo como visual da roupa.
            // Sem o zip extraido, cai no provisorio por codigo.
            GameObject pecaFree = CriarPecaFree(e);
            if (pecaFree != null) return pecaFree;
            var raiz = new GameObject("Peca_" + e.modelo + "_Provisorio");
            Transform t = raiz.transform;
            switch (e.slot)
            {
                case 1: ConstruirEscudoProvisorio(t, e); break;
                case 2: ConstruirRoupaProvisoria(t, e); break;
                default: ConstruirArmaProvisoria(t, e); break;
            }
            return raiz;
        }

        static GameObject CriarPecaFree(EquipDef e)
        {
            string nome;
            float altura = AlturaPeca(e);
            float deslocaY = -altura * FracaoEmpunhadura(e);
            Color? tint = null;
            if (e.slot == 0) nome = "Free_Arma" + e.tier;
            else if (e.slot == 1) nome = "Free_Escudo" + e.tier;
            else
            {
                nome = "Free_PropElmo";
                altura = 0.62f;
                deslocaY = 0.78f; // socket do corpo -> cabeca
                tint = Color.Lerp(Color.white, e.cor, 0.35f);
            }
            GameObject interno = TentarPacote(nome, null,
                Vector3.zero, altura, 0f, tint);
            if (interno == null) return null;
            var raiz = new GameObject("Peca_" + e.modelo + "_Free");
            interno.transform.SetParent(raiz.transform, false);
            interno.transform.localPosition =
                new Vector3(0f, deslocaY, 0f);
            return raiz;
        }

        static GameObject TentarModeloEquipamento(EquipDef e)
        {
            GameObject prefab = ObterPrefab(
                Catalogo.CaminhoModeloEquip(e.id));
            if (prefab == null) return null;
            var raiz = new GameObject("Peca_" + e.modelo);
            GameObject instancia = Object.Instantiate(prefab);
            instancia.name = e.modelo + "_FBX";
            LimparImportado(instancia, e.modelo);
            instancia.transform.SetParent(raiz.transform, false);
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation =
                Quaternion.Euler(0f, RotacaoModeloY, 0f);
            instancia.transform.localScale = Vector3.one;
            Renderer[] renderers = RenderersMalha(instancia);
            if (renderers.Length == 0)
            {
                Object.Destroy(raiz);
                return null;
            }
            Bounds limites = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                limites.Encapsulate(renderers[i].bounds);
            if (limites.size.y > 0.01f)
                instancia.transform.localScale =
                    Vector3.one * (AlturaPeca(e) / limites.size.y);
            renderers = RenderersMalha(instancia);
            limites = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                limites.Encapsulate(renderers[i].bounds);
            // Empunhadura na origem do socket, centro em X/Z.
            instancia.transform.localPosition = new Vector3(
                -limites.center.x,
                -(limites.min.y + limites.size.y * FracaoEmpunhadura(e)),
                -limites.center.z);
            return raiz;
        }

        // Atalho de primitiva da peca (origem = empunhadura/centro).
        static GameObject PP(Transform t, string nome, PrimitiveType tipo,
            float x, float y, float z, float sx, float sy, float sz,
            Color cor, float emissivo = 0f)
        {
            return Primitivo(tipo, t, nome, new Vector3(x, y, z),
                             new Vector3(sx, sy, sz), cor, emissivo);
        }

        static GameObject PPR(Transform t, string nome, PrimitiveType tipo,
            float x, float y, float z, float sx, float sy, float sz,
            Color cor, Vector3 rot, float emissivo = 0f)
        {
            return Primitivo(tipo, t, nome, new Vector3(x, y, z),
                             new Vector3(sx, sy, sz), cor, emissivo, rot);
        }

        static GameObject PCone(Transform t, string nome, float x, float y,
            float z, float raio, float altura, Color cor,
            float emissivo = 0f, int segmentos = 10)
        {
            return Cone(t, nome, new Vector3(x, y, z), raio, altura, cor,
                        segmentos, emissivo);
        }

        // Espada provisoria: lamina, guarda e pomo mudam por tier
        // (madeira -> aco -> elemental -> runica -> real -> amanhecer).
        static void ConstruirArmaProvisoria(Transform t, EquipDef e)
        {
            Color cor = e.cor;
            Color detalhe = e.corDetalhe;
            Color lamina = e.tier == 0
                ? cor
                : Color.Lerp(new Color(0.88f, 0.92f, 0.98f), cor,
                             e.tier == 1 ? 0.25f : 0.62f);
            float brilho = e.tier >= 2 ? 0.45f : 0.08f;
            float comprimento = AlturaPeca(e) * 0.84f;
            float largura = 0.13f + e.tier * 0.008f;
            // Cabo + pomo (empunhadura na origem)
            PP(t, "Cabo", PrimitiveType.Cylinder, 0f, 0f, 0f,
               0.11f, 0.15f, 0.11f, new Color(0.36f, 0.24f, 0.14f));
            PP(t, "Pomo", PrimitiveType.Sphere, 0f, -0.20f, 0f,
               0.17f, 0.17f, 0.17f, detalhe, e.tier >= 2 ? 0.6f : 0.15f);
            // Guarda
            float guardaW = 0.42f + e.tier * 0.02f;
            PP(t, "Guarda", PrimitiveType.Cube, 0f, 0.17f, 0f,
               guardaW, 0.09f, 0.20f,
               e.tier <= 1 ? new Color(0.55f, 0.40f, 0.22f)
                           : new Color(0.92f, 0.72f, 0.30f), 0.2f);
            PP(t, "GemaGuarda", PrimitiveType.Sphere, 0f, 0.17f, 0.11f,
               0.13f, 0.13f, 0.08f, cor, 0.8f);
            if (e.tier == 3)
            {
                // Cimitarra: lamina curva em dois trechos
                PPR(t, "Lamina", PrimitiveType.Cube, 0.05f,
                    0.22f + comprimento * 0.30f, 0f,
                    largura, comprimento * 0.62f, 0.07f, lamina,
                    new Vector3(0f, 0f, -9f), brilho);
                PPR(t, "LaminaPonta", PrimitiveType.Cube, 0.20f,
                    0.22f + comprimento * 0.78f, 0f,
                    largura * 0.8f, comprimento * 0.42f, 0.06f, lamina,
                    new Vector3(0f, 0f, -26f), brilho);
            }
            else
            {
                PP(t, "Lamina", PrimitiveType.Cube, 0f,
                   0.22f + comprimento * 0.44f, 0f,
                   largura, comprimento * 0.88f, 0.07f, lamina, brilho);
                GameObject ponta = PCone(t, "Ponta", 0f,
                    0.22f + comprimento * 0.88f, 0f,
                    largura * 0.55f, comprimento * 0.16f, lamina, brilho, 8);
                ponta.transform.localScale = new Vector3(
                    ponta.transform.localScale.x,
                    ponta.transform.localScale.y,
                    ponta.transform.localScale.z * 0.35f);
                // Sulco central brilhante nas laminas elementais
                if (e.tier >= 2)
                    PP(t, "Sulco", PrimitiveType.Cube, 0f,
                       0.30f + comprimento * 0.42f, 0.045f,
                       0.035f, comprimento * 0.78f, 0.02f, detalhe, 1.0f);
            }
            // Assinatura de cada tier
            if (e.tier == 2) // vulcao: brasas na guarda
            {
                for (int lado = -1; lado <= 1; lado += 2)
                    PCone(t, "Brasa" + lado, 0.20f * lado, 0.20f, 0f,
                          0.07f, 0.26f, cor, 1.0f, 7);
            }
            else if (e.tier == 4) // coral: ramos dos lados da lamina
            {
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    PPR(t, "Coral" + lado, PrimitiveType.Cylinder,
                        0.16f * lado, 0.55f, 0f, 0.07f, 0.30f, 0.07f,
                        cor, new Vector3(0f, 0f, -38f * lado), 0.5f);
                    PP(t, "CoralPonta" + lado, PrimitiveType.Sphere,
                       0.30f * lado, 0.78f, 0f, 0.13f, 0.13f, 0.13f,
                       detalhe, 0.7f);
                }
            }
            else if (e.tier == 5) // floresta: folhas na guarda
            {
                for (int lado = -1; lado <= 1; lado += 2)
                    PPR(t, "Folha" + lado, PrimitiveType.Sphere,
                        0.26f * lado, 0.26f, 0f, 0.30f, 0.12f, 0.16f,
                        cor, new Vector3(0f, 0f, 30f * lado), 0.35f);
            }
            else if (e.tier == 6) // glacial: lascas de cristal
            {
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    GameObject lasca = PCone(t, "Lasca" + lado,
                        0.15f * lado, 0.45f, 0f, 0.08f, 0.55f, cor,
                        0.8f, 6);
                    lasca.transform.localRotation =
                        Quaternion.Euler(0f, 0f, -24f * lado);
                }
            }
            else if (e.tier == 7) // runica: runas acesas na lamina
            {
                for (int i = 0; i < 3; i++)
                    PPR(t, "Runa" + i, PrimitiveType.Cube, 0f,
                        0.55f + i * 0.34f, 0.05f, 0.09f, 0.09f, 0.02f,
                        detalhe, new Vector3(0f, 0f, 45f), 1.2f);
            }
            else if (e.tier == 8) // real: coroa na guarda
            {
                for (int i = -1; i <= 1; i++)
                    PCone(t, "CoroaPonta" + i, i * 0.18f, 0.21f, 0f,
                          0.06f, 0.22f - Mathf.Abs(i) * 0.05f,
                          new Color(0.95f, 0.80f, 0.28f), 0.5f, 6);
            }
            else if (e.tier == 9) // amanhecer: raios de sol na guarda
            {
                for (int i = 0; i < 5; i++)
                {
                    float ang = -70f + i * 35f;
                    PPR(t, "Raio" + i, PrimitiveType.Cube,
                        Mathf.Sin(ang * Mathf.Deg2Rad) * 0.30f,
                        0.17f + Mathf.Cos(ang * Mathf.Deg2Rad) * 0.30f,
                        -0.03f, 0.06f, 0.30f, 0.05f, detalhe,
                        new Vector3(0f, 0f, -ang), 1.0f);
                }
            }
        }

        // Escudo provisorio: centro na origem, frente +Z. Forma e
        // emblema mudam por tier (coracao, escaravelho, concha...).
        static void ConstruirEscudoProvisorio(Transform t, EquipDef e)
        {
            Color cor = e.cor;
            Color detalhe = e.corDetalhe;
            float raio = AlturaPeca(e) * 0.5f;
            bool redondo = e.tier % 2 == 0;
            if (redondo)
            {
                PPR(t, "Aro", PrimitiveType.Cylinder, 0f, 0f, -0.02f,
                    raio * 2.12f, 0.07f, raio * 2.12f,
                    new Color(0.92f, 0.72f, 0.30f),
                    new Vector3(90f, 0f, 0f), 0.25f);
                PPR(t, "Corpo", PrimitiveType.Cylinder, 0f, 0f, 0.02f,
                    raio * 1.92f, 0.09f, raio * 1.92f, cor,
                    new Vector3(90f, 0f, 0f), e.tier >= 2 ? 0.3f : 0.05f);
            }
            else
            {
                // Escudo de torre: topo reto, ponta embaixo
                PP(t, "Aro", PrimitiveType.Cube, 0f, 0.08f, -0.02f,
                   raio * 1.95f, raio * 1.55f, 0.07f,
                   new Color(0.92f, 0.72f, 0.30f), 0.25f);
                PP(t, "Corpo", PrimitiveType.Cube, 0f, 0.08f, 0.02f,
                   raio * 1.75f, raio * 1.38f, 0.09f, cor,
                   e.tier >= 2 ? 0.3f : 0.05f);
                GameObject ponta = PCone(t, "Ponta", 0f, -raio * 0.62f,
                    0.02f, raio * 0.88f, raio * 0.75f, cor, 0.15f, 4);
                ponta.transform.localRotation =
                    Quaternion.Euler(180f, 45f, 0f);
                ponta.transform.localScale = new Vector3(
                    ponta.transform.localScale.x,
                    ponta.transform.localScale.y,
                    ponta.transform.localScale.z * 0.12f);
            }
            // Rebites no aro
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI / 3f + 0.26f;
                PP(t, "Rebite" + i, PrimitiveType.Sphere,
                   Mathf.Cos(ang) * raio * 0.92f,
                   Mathf.Sin(ang) * raio * 0.92f, 0.07f,
                   0.09f, 0.09f, 0.06f, detalhe, 0.4f);
            }
            // Emblema central de cada tier
            if (e.tier == 0) // coracao prateado
            {
                PP(t, "CoracaoE", PrimitiveType.Sphere, -0.11f, 0.10f,
                   0.10f, 0.26f, 0.26f, 0.12f, detalhe, 0.4f);
                PP(t, "CoracaoD", PrimitiveType.Sphere, 0.11f, 0.10f,
                   0.10f, 0.26f, 0.26f, 0.12f, detalhe, 0.4f);
                GameObject ponta = PCone(t, "CoracaoPonta", 0f, 0.10f,
                    0.10f, 0.17f, 0.34f, detalhe, 0.4f, 10);
                ponta.transform.localRotation =
                    Quaternion.Euler(180f, 0f, 0f);
            }
            else if (e.tier == 3) // escaravelho dourado
            {
                PP(t, "Escaravelho", PrimitiveType.Sphere, 0f, 0f, 0.11f,
                   0.34f, 0.42f, 0.16f, detalhe, 0.6f);
                for (int lado = -1; lado <= 1; lado += 2)
                    PPR(t, "AsaEscaravelho" + lado, PrimitiveType.Sphere,
                        0.30f * lado, 0.10f, 0.08f, 0.42f, 0.16f, 0.08f,
                        cor, new Vector3(0f, 0f, 28f * lado), 0.5f);
            }
            else if (e.tier == 4) // concha em espiral
            {
                for (int i = 0; i < 3; i++)
                {
                    float r = 0.34f - i * 0.10f;
                    PP(t, "Concha" + i, PrimitiveType.Sphere,
                       i * 0.05f, i * 0.04f, 0.08f + i * 0.03f,
                       r, r, 0.10f,
                       Color.Lerp(cor, detalhe, i * 0.4f), 0.5f);
                }
            }
            else if (e.tier == 5) // folha viva
            {
                PPR(t, "Folha", PrimitiveType.Sphere, 0f, 0.02f, 0.11f,
                   0.30f, 0.58f, 0.12f, detalhe,
                   new Vector3(0f, 0f, -18f), 0.5f);
                PPR(t, "Talos", PrimitiveType.Cylinder, 0f, -0.05f, 0.13f,
                   0.05f, 0.30f, 0.05f, cor,
                   new Vector3(0f, 0f, -18f), 0.4f);
            }
            else if (e.tier == 6) // floco de neve
            {
                for (int i = 0; i < 3; i++)
                    PPR(t, "Floco" + i, PrimitiveType.Cube, 0f, 0f, 0.11f,
                        0.08f, 0.62f, 0.06f, Color.white,
                        new Vector3(0f, 0f, i * 60f), 0.9f);
            }
            else if (e.tier == 7) // runa em losango
            {
                PPR(t, "Runa", PrimitiveType.Cube, 0f, 0f, 0.11f,
                    0.34f, 0.34f, 0.08f, detalhe,
                    new Vector3(0f, 0f, 45f), 1.1f);
                PP(t, "RunaCentro", PrimitiveType.Sphere, 0f, 0f, 0.15f,
                   0.16f, 0.16f, 0.10f, cor, 1.0f);
            }
            else if (e.tier == 8) // coroa real
            {
                PP(t, "CoroaBase", PrimitiveType.Cube, 0f, -0.08f, 0.11f,
                   0.52f, 0.16f, 0.10f,
                   new Color(0.95f, 0.80f, 0.28f), 0.5f);
                for (int i = -1; i <= 1; i++)
                    PCone(t, "CoroaPonta" + i, i * 0.19f, 0.0f, 0.11f,
                          0.09f, 0.30f - Mathf.Abs(i) * 0.07f,
                          new Color(0.95f, 0.80f, 0.28f), 0.5f, 6);
                PP(t, "GemaCoroa", PrimitiveType.Sphere, 0f, -0.08f,
                   0.17f, 0.15f, 0.15f, 0.08f, detalhe, 0.9f);
            }
            else if (e.tier == 9) // sol do amanhecer
            {
                PP(t, "Sol", PrimitiveType.Sphere, 0f, 0f, 0.11f,
                   0.38f, 0.38f, 0.14f, detalhe, 1.0f);
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 45f;
                    PPR(t, "RaioSol" + i, PrimitiveType.Cube,
                        Mathf.Cos(ang * Mathf.Deg2Rad) * 0.34f,
                        Mathf.Sin(ang * Mathf.Deg2Rad) * 0.34f, 0.08f,
                        0.07f, 0.26f, 0.05f, detalhe,
                        new Vector3(0f, 0f, ang - 90f), 0.9f);
                }
            }
            else // 1 reforco, 2 basalto: umbigo central
            {
                PP(t, "Umbigo", PrimitiveType.Sphere, 0f, 0f, 0.11f,
                   0.34f, 0.34f, 0.18f, detalhe, 0.5f);
                if (e.tier == 2)
                    for (int i = 0; i < 3; i++)
                        PPR(t, "Rachadura" + i, PrimitiveType.Cube,
                            (i - 1) * 0.22f, (i % 2) * 0.20f - 0.10f,
                            0.08f, 0.05f, 0.42f, 0.03f, cor,
                            new Vector3(0f, 0f, 30f - i * 28f), 1.0f);
            }
        }

        // Roupa provisoria: capa/manto atras, peitoral e ombreiras
        // na cor da peca (o corpo do heroi continua o mesmo; a
        // roupa e a camada por cima). Origem no centro do tronco.
        static void ConstruirRoupaProvisoria(Transform t, EquipDef e)
        {
            Color cor = e.cor;
            Color detalhe = e.corDetalhe;
            float capaH = 1.05f + e.tier * 0.045f;
            PPR(t, "Capa", PrimitiveType.Cube, 0f, -0.18f, -0.40f,
                0.95f, capaH, 0.09f,
                Color.Lerp(cor, Color.black, 0.18f),
                new Vector3(7f, 0f, 0f), e.tier >= 7 ? 0.25f : 0f);
            PP(t, "BarraCapa", PrimitiveType.Cube, 0f,
               -0.18f - capaH * 0.48f, -0.47f,
               0.95f, 0.10f, 0.10f, detalhe, 0.35f);
            // Peitoral sobre o tronco
            PP(t, "Peitoral", PrimitiveType.Cube, 0f, 0.10f, 0.30f,
               0.72f, 0.62f, 0.10f,
               Color.Lerp(cor, Color.white, 0.12f),
               e.tier >= 2 ? 0.25f : 0f);
            PP(t, "FiletePeitoral", PrimitiveType.Cube, 0f, 0.38f, 0.36f,
               0.72f, 0.07f, 0.04f, detalhe, 0.4f);
            PP(t, "GemaPeito", PrimitiveType.Sphere, 0f, 0.12f, 0.38f,
               0.20f, 0.24f, 0.10f, detalhe, 0.9f);
            // Ombreiras e gola crescem com o tier
            float ombro = 0.34f + e.tier * 0.022f;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                PP(t, "Ombreira" + lado, PrimitiveType.Sphere,
                   0.52f * lado, 0.42f, 0f, ombro, ombro * 0.8f, ombro,
                   Color.Lerp(cor, detalhe, 0.35f), 0.3f);
                if (e.tier >= 7)
                    PCone(t, "EspinhoOmbro" + lado, 0.56f * lado, 0.55f,
                          0f, 0.09f, 0.34f, detalhe, 0.6f, 7);
            }
            PP(t, "Gola", PrimitiveType.Cylinder, 0f, 0.50f, 0.02f,
               0.58f, 0.10f, 0.58f, detalhe, 0.3f);
            if (e.tier == 9) // manto do amanhecer: halo de raios
                for (int i = 0; i < 5; i++)
                {
                    float ang = -60f + i * 30f;
                    PPR(t, "RaioManto" + i, PrimitiveType.Cube,
                        Mathf.Sin(ang * Mathf.Deg2Rad) * 0.55f,
                        0.55f + Mathf.Cos(ang * Mathf.Deg2Rad) * 0.30f,
                        -0.30f, 0.07f, 0.42f, 0.05f, detalhe,
                        new Vector3(0f, 0f, -ang), 0.9f);
                }
        }

        // A filha (bebe de ursinho da referencia): resgate e intro.
        public static GameObject CriarFilha()
        {
            GameObject modelo = TentarModelo("Modelos3D/Herois/Filha", 1.4f, "Filha");
            if (modelo != null) return modelo;

            var raiz = new GameObject("Filha_Provisorio");
            Transform t = raiz.transform;
            Color pele = new Color(1.00f, 0.87f, 0.72f);
            Color rosa = new Color(0.42f, 0.78f, 0.42f); // vestido verde
            Color castanho = new Color(0.50f, 0.32f, 0.18f);
            Cone(t, "Vestido", new Vector3(0f, 0f, 0f), 0.36f, 0.85f, rosa, 14);
            Primitivo(PrimitiveType.Cube, t, "SapatoE", new Vector3(-0.15f, 0.06f, 0.08f), new Vector3(0.20f, 0.12f, 0.34f), new Color(0.85f, 0.35f, 0.45f));
            Primitivo(PrimitiveType.Cube, t, "SapatoD", new Vector3(0.15f, 0.06f, 0.08f), new Vector3(0.20f, 0.12f, 0.34f), new Color(0.85f, 0.35f, 0.45f));
            Primitivo(PrimitiveType.Cylinder, t, "BracoE", new Vector3(-0.34f, 0.72f, 0.10f), new Vector3(0.18f, 0.21f, 0.18f), rosa);
            Primitivo(PrimitiveType.Cylinder, t, "BracoD", new Vector3(0.34f, 0.72f, 0.10f), new Vector3(0.18f, 0.21f, 0.18f), rosa);
            Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 1.22f, 0f), new Vector3(0.68f, 0.68f, 0.68f), pele);
            Primitivo(PrimitiveType.Sphere, t, "Cabelo", new Vector3(0f, 1.34f, -0.08f), new Vector3(0.70f, 0.50f, 0.70f), castanho);
            Primitivo(PrimitiveType.Sphere, t, "MariaChiquinhaE", new Vector3(-0.40f, 1.34f, 0f), new Vector3(0.28f, 0.28f, 0.28f), castanho);
            Primitivo(PrimitiveType.Sphere, t, "MariaChiquinhaD", new Vector3(0.40f, 1.34f, 0f), new Vector3(0.28f, 0.28f, 0.28f), castanho);
            // Laco verde no cabelo + lenco vermelho
            Primitivo(PrimitiveType.Sphere, t, "LacoE", new Vector3(-0.14f, 1.58f, 0.16f), new Vector3(0.26f, 0.16f, 0.12f), new Color(0.35f, 0.82f, 0.40f), 0f, new Vector3(0f, 0f, 24f));
            Primitivo(PrimitiveType.Sphere, t, "LacoD", new Vector3(0.14f, 1.58f, 0.16f), new Vector3(0.26f, 0.16f, 0.12f), new Color(0.35f, 0.82f, 0.40f), 0f, new Vector3(0f, 0f, -24f));
            Primitivo(PrimitiveType.Cylinder, t, "Lenco", new Vector3(0f, 0.94f, 0.05f), new Vector3(0.44f, 0.08f, 0.44f), new Color(0.88f, 0.25f, 0.28f));
            Primitivo(PrimitiveType.Sphere, t, "OlhoE", new Vector3(-0.13f, 1.24f, 0.31f), new Vector3(0.09f, 0.09f, 0.09f), new Color(0.15f, 0.12f, 0.10f));
            Primitivo(PrimitiveType.Sphere, t, "OlhoD", new Vector3(0.13f, 1.24f, 0.31f), new Vector3(0.09f, 0.09f, 0.09f), new Color(0.15f, 0.12f, 0.10f));
            // Ursinho segurado na frente
            Color urso = new Color(0.72f, 0.52f, 0.34f);
            Primitivo(PrimitiveType.Sphere, t, "UrsoCorpo", new Vector3(0f, 0.62f, 0.42f), new Vector3(0.42f, 0.42f, 0.42f), urso);
            Primitivo(PrimitiveType.Sphere, t, "UrsoCabeca", new Vector3(0f, 0.98f, 0.42f), new Vector3(0.34f, 0.34f, 0.34f), urso);
            Primitivo(PrimitiveType.Sphere, t, "UrsoOrelhaE", new Vector3(-0.16f, 1.14f, 0.42f), new Vector3(0.15f, 0.15f, 0.15f), urso);
            Primitivo(PrimitiveType.Sphere, t, "UrsoOrelhaD", new Vector3(0.16f, 1.14f, 0.42f), new Vector3(0.15f, 0.15f, 0.15f), urso);
            Primitivo(PrimitiveType.Sphere, t, "UrsoFocinho", new Vector3(0f, 0.92f, 0.57f), new Vector3(0.16f, 0.16f, 0.16f), new Color(0.92f, 0.80f, 0.62f));
            return raiz;
        }

        // ---------------- Monstros (provisorios) ----------------
        // Lote 8: cada tipo tem silhueta propria reconhecivel de lado
        // (slime achatado, morcego de asa grande, cacto de bracos para
        // cima, pinguim de barriga branca...), montada com primitivas
        // e materiais do cache (Mat). Teto: nenhum provisorio passa de
        // ~30 objetos (conferido no fim de CriarMonstro). O FBX futuro
        // continua mandando: TentarModelo primeiro, provisorio so se
        // nao houver arquivo com o nome exato.

        public static GameObject CriarMonstro(MonstroDef def, bool chefeOuElite)
        {
            string pasta = chefeOuElite ? "Modelos3D/Chefes/" : "Modelos3D/Monstros/";
            float altura = (chefeOuElite ? 4.4f : 2.5f) * def.escala;
            // Goblin de Fogo Tripo do Edlu (aprovado 2026-12-30,
            // zip QuestForHer_GoblinDeFogo.zip): frente +X e
            // textura Color externa; sem o zip, provisorio.
            // Stats nao mudam.
            GameObject modelo =
                def.modelo == "Monstro_Vulcao_GoblinDeFogo"
                ? TentarModelo(pasta + def.modelo, altura, def.nome,
                               -90f, pasta + def.modelo + "_Color")
                : TentarModelo(pasta + def.modelo, altura, def.modelo);
            if (modelo != null) return modelo;
            // Modelo dos pacotes FREE mapeado p/ este inimigo
            // (slime tingido por bioma, mumia, dragao chefe,
            // animais): sem o zip, provisorio por codigo abaixo.
            GameObject monstroFree = CriarMonstroFree(def, altura,
                                                      chefeOuElite);
            if (monstroFree != null) return monstroFree;

            var raiz = new GameObject(def.modelo + "_Provisorio");
            Transform t = raiz.transform;
            float s = chefeOuElite ? 2.1f : 1.3f;
            float topo = ConstruirMonstro(t, def, s);
            if (chefeOuElite)
            {
                // Anel de poder no chao + coroa no topo real do corpo.
                P(t, "AnelPoder", PrimitiveType.Cylinder, 0f, 0.05f, 0f,
                  2.5f, 0.08f, 2.5f, def.detalhe, s, 0.9f);
                P(t, "Coroa", PrimitiveType.Cylinder, 0f, topo + 0.10f, 0f,
                  0.62f, 0.18f, 0.62f, new Color(0.95f, 0.80f, 0.25f), s, 0.4f);
                for (int i = 0; i < 4; i++)
                {
                    float ang = i * Mathf.PI * 0.5f + 0.4f;
                    CN(t, "CoroaPonta" + i, Mathf.Cos(ang) * 0.26f, topo + 0.16f,
                       Mathf.Sin(ang) * 0.26f, 0.09f, 0.30f,
                       new Color(0.95f, 0.80f, 0.25f), s, 6, 0.4f);
                }
            }
            if (t.childCount > 34)
                Debug.LogWarning("[Quest] monstro provisorio com objetos " +
                                 "demais (" + t.childCount + "): " + def.modelo);
            return raiz;
        }

        static readonly HashSet<string> LogMonstroFree =
            new HashSet<string>();

        // Mapa inimigo -> prefab FREE + tint. Esqueletos:
        // KayKit Skeletons FREE (CC0) que o Edlu baixou e subiu
        // no Drive em 2026-12-29 (zip
        // QuestForHer_EsqueletosKayKit.zip, extrair dentro de
        // "Quest for Her"); sem o zip, provisorio por codigo.
        // Arma/escudo KayKit no slot da mao (handslot.r/l do
        // rig). Instancia solto na altura alvo e prende
        // preservando a escala de mundo; posicao/rotacao locais
        // zeradas = origem do acessorio no slot (cabo na mao).
        // Sem slot ou sem zip, segue sem acessorio.
        static void PrenderAcessorioKayKit(GameObject go,
            string acessorio, string slot, float alturaAcessorio,
            Color? tint)
        {
            Transform mao = BuscarFilho(go.transform, slot);
            if (mao == null) return;
            GameObject peca = TentarPacote(acessorio, null,
                Vector3.zero, alturaAcessorio, 0f, tint);
            if (peca == null) return;
            peca.transform.SetParent(mao, true);
            peca.transform.localPosition = Vector3.zero;
            peca.transform.localRotation = Quaternion.identity;
        }

        static GameObject CriarMonstroFree(MonstroDef def,
            float altura, bool chefeOuElite)
        {
            string m = def.modelo ?? "";
            string nome = null;
            Color? tint = null;
            float fatorAltura = 1f;
            string acessorio = null;      // mao direita
            string acessorioEsq = null;   // mao esquerda
            bool chamas = false;
            if (m.Contains("EsqueletoFlamejante"))
            {
                nome = "KayKit_Skeleton_Minion";
                tint = new Color(1.18f, 0.72f, 0.52f);
                chamas = true;
            }
            else if (m.Contains("EsqueletoForjadora"))
            {
                nome = "KayKit_Skeleton_Warrior";
                tint = new Color(1.12f, 0.78f, 0.60f);
                acessorio = "KayKit_Skeleton_Axe";
            }
            else if (m.Contains("PirataEsqueleto"))
            {
                nome = "KayKit_Skeleton_Rogue";
                tint = new Color(0.78f, 0.86f, 1.05f);
                acessorio = "KayKit_Skeleton_Blade";
            }
            else if (m.Contains("EsqueletoCapita"))
            {
                nome = "KayKit_Skeleton_Rogue";
                tint = new Color(0.70f, 0.95f, 1.05f);
                acessorio = "KayKit_Skeleton_Blade";
                acessorioEsq = "KayKit_Skeleton_Shield_Small_A";
            }
            else if (m.Contains("CultistaSombrio"))
            {
                nome = "KayKit_Skeleton_Mage";
                tint = new Color(0.78f, 0.62f, 1.12f);
                acessorio = "KayKit_Skeleton_Staff";
            }
            else if (m.Contains("CavaleiroSombrio"))
            {
                nome = "KayKit_Skeleton_Warrior";
                tint = new Color(0.62f, 0.55f, 0.95f);
                acessorio = "KayKit_Skeleton_Blade";
                acessorioEsq = "KayKit_Skeleton_Shield_Small_A";
            }
            else
            if (m.Contains("Slime") || m.Contains("ElementalDeAgua"))
            {
                nome = "Free_Slime";
                tint = Color.Lerp(Color.white, def.cor, 0.72f);
            }
            else if (m.Contains("Mumia"))
            {
                nome = "Free_Mumia";
                tint = new Color(1f, 0.98f, 0.92f);
            }
            else if (m == "Chefe_Deserto")
            {
                nome = "Free_Mumia";
                tint = new Color(1.25f, 1.02f, 0.55f); // Farao dourado
                fatorAltura = 1.12f;
            }
            else if (m == "Arena_Ilhas_Elite")
            {
                nome = "Free_Tartaruga";
                tint = Color.Lerp(Color.white, def.cor, 0.45f);
            }
            else if (m.Contains("Pinguim"))
                nome = "Free_Pinguim";
            else if (m.Contains("Lobo") || m.Contains("Javali"))
            {
                nome = "Free_Tigre";
                tint = Color.Lerp(Color.white, def.cor, 0.80f);
            }
            else if (m.Contains("CaoDeLava"))
            {
                nome = "Free_Cachorro";
                tint = new Color(0.62f, 0.40f, 0.34f);
            }
            else if (m == "Chefe_Vulcao")
            {
                nome = "Free_DragaoBrasas";
                fatorAltura = 1.18f;
            }
            else if (m == "Chefe_Final")
            {
                nome = "Free_DragaoSombras";
                fatorAltura = 1.25f;
            }
            if (nome == null) return null;
            GameObject go = TentarPacote(nome, null, Vector3.zero,
                altura * fatorAltura, 0f, tint);
            if (go == null) return null;
            go.name = def.modelo + "_Free";
            if (LogMonstroFree.Add(m))
                Debug.Log("[Quest] modelos " +
                          (nome.StartsWith("KayKit_")
                              ? "KayKit" : "FREE") + ": " +
                          def.nome + " usando " + nome + ".");
            if (acessorio != null)
                PrenderAcessorioKayKit(go, acessorio,
                    "handslot.r", altura * 0.58f, tint);
            if (acessorioEsq != null)
                PrenderAcessorioKayKit(go, acessorioEsq,
                    "handslot.l", altura * 0.40f, tint);
            if (chamas)
                for (int i = -1; i <= 1; i++)
                    Cone(go.transform, "ChamaKayKit" + (i + 1),
                        new Vector3(i * altura * 0.11f,
                                    altura * 1.00f, 0f),
                        altura * 0.075f,
                        altura * (0.30f - Mathf.Abs(i) * 0.07f),
                        def.detalhe, 7, 1.1f);
            if (chefeOuElite)
                Primitivo(PrimitiveType.Cylinder, go.transform,
                    "AnelPoderFree", new Vector3(0f, 0.05f, 0f),
                    new Vector3(altura * 0.62f, 0.08f,
                                altura * 0.62f),
                    def.detalhe, 0.9f);
            return go;
        }

        // Atalhos de primitiva em unidades do monstro (s = escala).
        static GameObject P(Transform t, string nome, PrimitiveType tipo,
            float x, float y, float z, float sx, float sy, float sz,
            Color cor, float s, float emissivo = 0f)
        {
            return Primitivo(tipo, t, nome, new Vector3(x, y, z) * s,
                             new Vector3(sx, sy, sz) * s, cor, emissivo);
        }

        static GameObject PR(Transform t, string nome, PrimitiveType tipo,
            float x, float y, float z, float sx, float sy, float sz,
            Color cor, float s, Vector3 rot, float emissivo = 0f)
        {
            return Primitivo(tipo, t, nome, new Vector3(x, y, z) * s,
                             new Vector3(sx, sy, sz) * s, cor, emissivo, rot);
        }

        static GameObject CN(Transform t, string nome, float x, float y, float z,
            float raio, float altura, Color cor, float s, int segmentos = 10,
            float emissivo = 0f)
        {
            return Cone(t, nome, new Vector3(x, y, z) * s, raio * s,
                        altura * s, cor, segmentos, emissivo);
        }

        // Olhos grandes com brilho (leem de longe, vista de lado).
        static void OlhosMonstro(Transform t, float x, float y, float z,
            float distancia, Color cor, float s, float tamanho = 0.15f)
        {
            for (int lado = -1; lado <= 1; lado += 2)
            {
                P(t, lado < 0 ? "OlhoE" : "OlhoD", PrimitiveType.Sphere,
                  x + distancia * lado, y, z, tamanho, tamanho * 1.25f,
                  tamanho * 0.7f, cor, s, 1.3f);
                P(t, lado < 0 ? "PupilaE" : "PupilaD", PrimitiveType.Sphere,
                  x + distancia * lado, y, z + tamanho * 0.32f,
                  tamanho * 0.45f, tamanho * 0.6f, tamanho * 0.3f,
                  new Color(0.08f, 0.06f, 0.08f), s);
            }
        }

        static float ConstruirMonstro(Transform t, MonstroDef def, float s)
        {
            string m = def.modelo;
            // Chefes/elites: nome do FBX nao diz o tipo; mapa explicito.
            if (m == "Chefe_Vulcao") return MonstroGolem(t, def, s, true);
            if (m == "Chefe_Deserto" || m == "Chefe_Gelo" || m == "Chefe_Final")
                return MonstroCavaleiro(t, def, s);
            if (m == "Chefe_Ilhas") return MonstroPolvo(t, def, s, true);
            if (m == "Chefe_Floresta") return MonstroGolem(t, def, s, true);
            if (m == "Arena_Ilhas_Elite") return MonstroPeixe(t, def, s);
            if (m == "Arena_Gelo_Elite") return MonstroGolem(t, def, s, false);
            if (m.StartsWith("Arena_")) return MonstroCavaleiro(t, def, s);

            if (m.Contains("Slime")) return MonstroSlime(t, def, s);
            if (m.Contains("Morcego")) return MonstroMorcego(t, def, s);
            if (m.Contains("Golem") || m.Contains("Treant") ||
                m.Contains("Yeti") || m.Contains("Urso"))
                return MonstroGolem(t, def, s, false);
            if (m.Contains("Esqueleto")) return MonstroEsqueleto(t, def, s);
            if (m.Contains("Cacto")) return MonstroCacto(t, def, s);
            if (m.Contains("Pinguim")) return MonstroPinguim(t, def, s);
            if (m.Contains("Cogumelo")) return MonstroCogumelo(t, def, s);
            if (m.Contains("Boneco")) return MonstroBonecoNeve(t, def, s);
            if (m.Contains("Mumia")) return MonstroMumia(t, def, s);
            if (m.Contains("Genio")) return MonstroGenio(t, def, s);
            if (m.Contains("Elemental")) return MonstroElemental(t, def, s);
            if (m.Contains("Cavaleiro")) return MonstroCavaleiro(t, def, s);
            if (m.Contains("Goblin") || m.Contains("Diabrete") ||
                m.Contains("Duende") || m.Contains("Cultista"))
                return MonstroPequeno(t, def, s);
            if (m.Contains("Fantasma") || m.Contains("Espectro"))
                return MonstroFantasma(t, def, s);
            if (m.Contains("Fenix") || m.Contains("Gaivota") ||
                m.Contains("Coruja") || m.Contains("Fada") ||
                m.Contains("Gargula"))
                return MonstroAve(t, def, s);
            if (m.Contains("Aranha")) return MonstroAranha(t, def, s);
            if (m.Contains("Caranguejo")) return MonstroCaranguejo(t, def, s);
            if (m.Contains("Besouro") || m.Contains("Escaravelho"))
                return MonstroInseto(t, def, s);
            if (m.Contains("Salamandra")) return MonstroSalamandra(t, def, s);
            if (m.Contains("Planta")) return MonstroPlanta(t, def, s);
            if (m.Contains("Verme")) return MonstroVerme(t, def, s);
            if (m.Contains("Serpente")) return MonstroSerpente(t, def, s);
            if (m.Contains("AguaViva")) return MonstroAguaViva(t, def, s);
            if (m.Contains("Polvo")) return MonstroPolvo(t, def, s, false);
            if (m.Contains("Sereia")) return MonstroSereia(t, def, s);
            if (m.Contains("CavaloMarinho")) return MonstroCavaloMarinho(t, def, s);
            if (m.Contains("Foca")) return MonstroFoca(t, def, s);
            if (m.Contains("Tubarao") || m.Contains("Peixe"))
                return MonstroPeixe(t, def, s);
            if (def.forma == 1) return MonstroQuadrupede(t, def, s);
            if (def.forma == 2) return MonstroAve(t, def, s);
            if (def.forma == 3) return MonstroSerpente(t, def, s);
            if (def.forma == 4) return MonstroGolem(t, def, s, false);
            if (def.forma == 5) return MonstroPeixe(t, def, s);
            return MonstroPequeno(t, def, s);
        }

        static float MonstroSlime(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            // Gota achatada com nucleo brilhante dentro e pingos ao pe.
            P(t, "Corpo", PrimitiveType.Sphere, 0f, 0.62f, 0f,
              1.75f, 1.30f, 1.60f, cor, s, 0.25f);
            P(t, "Topo", PrimitiveType.Sphere, 0f, 1.22f, -0.05f,
              1.05f, 0.75f, 0.95f, Color.Lerp(cor, Color.white, 0.22f), s, 0.3f);
            P(t, "Nucleo", PrimitiveType.Sphere, 0f, 0.62f, 0.55f,
              0.55f, 0.55f, 0.40f, det, s, 1.1f);
            P(t, "Brilho", PrimitiveType.Sphere, -0.42f, 1.18f, 0.62f,
              0.34f, 0.22f, 0.16f, Color.white, s, 0.8f);
            for (int i = -1; i <= 1; i++)
                P(t, "Pingo" + (i + 1), PrimitiveType.Sphere, i * 0.72f, 0.14f,
                  0.45f - Mathf.Abs(i) * 0.25f, 0.42f, 0.28f, 0.42f, cor, s, 0.2f);
            OlhosMonstro(t, 0f, 0.92f, 0.78f, 0.34f, Color.white, s, 0.19f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 0.55f, 0.82f,
              0.34f, 0.16f, 0.10f, Color.Lerp(cor, Color.black, 0.45f), s);
            if (def.acessorio == 3)
                CN(t, "CristalTopo", 0f, 1.48f, -0.10f, 0.20f, 0.62f, det, s, 6, 0.7f);
            else if (def.acessorio == 2)
                CN(t, "ChamaTopo", 0f, 1.45f, -0.05f, 0.24f, 0.70f, det, s, 8, 1.0f);
            else if (def.acessorio == 1)
            {
                CN(t, "ChifreE", -0.45f, 1.35f, 0f, 0.12f, 0.45f, det, s, 8)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
                CN(t, "ChifreD", 0.45f, 1.35f, 0f, 0.12f, 0.45f, det, s, 8)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
            }
            return 1.75f;
        }

        static float MonstroMorcego(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            Color asa = Color.Lerp(cor, det, 0.45f);
            P(t, "Corpo", PrimitiveType.Sphere, 0f, 1.25f, 0f,
              0.85f, 1.00f, 0.80f, cor, s);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 1.12f, 0.30f,
              0.55f, 0.70f, 0.35f, Color.Lerp(cor, Color.white, 0.35f), s);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 1.85f, 0.12f,
              0.68f, 0.62f, 0.62f, cor, s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                CN(t, "Orelha" + nome, 0.26f * lado, 2.10f, 0.05f,
                   0.15f, 0.55f, cor, s, 8)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -14f * lado);
                CN(t, "OrelhaDentro" + nome, 0.26f * lado, 2.12f, 0.14f,
                   0.08f, 0.38f, det, s, 8, 0.4f)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -14f * lado);
                // Asa grande em dois paineis com ponta para tras.
                PR(t, "Asa" + nome, PrimitiveType.Cube, 1.05f * lado, 1.62f, -0.10f,
                   1.55f, 0.07f, 0.95f, asa, s, new Vector3(0f, 12f * lado, 24f * lado));
                PR(t, "AsaPonta" + nome, PrimitiveType.Cube, 1.72f * lado, 1.30f, -0.38f,
                   0.95f, 0.06f, 0.70f, asa, s, new Vector3(0f, 20f * lado, -18f * lado));
                P(t, "Pe" + nome, PrimitiveType.Sphere, 0.24f * lado, 0.68f, 0.10f,
                  0.24f, 0.18f, 0.34f, det, s);
                CN(t, "Presa" + nome, 0.14f * lado, 1.52f, 0.42f,
                   0.05f, 0.22f, Color.white, s, 6)
                    .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }
            OlhosMonstro(t, 0f, 1.92f, 0.42f, 0.18f, det, s, 0.14f);
            P(t, "Nariz", PrimitiveType.Sphere, 0f, 1.74f, 0.46f,
              0.18f, 0.12f, 0.10f, det, s, 0.5f);
            return 2.45f;
        }

        static float MonstroAve(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            bool fantasma = def.modelo.Contains("Gargula");
            P(t, "Corpo", PrimitiveType.Sphere, 0f, 1.05f, 0f,
              0.95f, 1.15f, 1.05f, cor, s, fantasma ? 0f : 0.18f);
            P(t, "Peito", PrimitiveType.Sphere, 0f, 0.95f, 0.38f,
              0.62f, 0.80f, 0.40f, Color.Lerp(cor, Color.white, 0.45f), s);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 1.78f, 0.28f,
              0.66f, 0.62f, 0.62f, cor, s);
            CN(t, "Bico", 0f, 1.68f, 0.62f, 0.16f, 0.48f, det, s, 8, 0.3f)
                .transform.localRotation = Quaternion.Euler(96f, 0f, 0f);
            for (int i = -1; i <= 1; i++)
                CN(t, "Crista" + (i + 1), i * 0.17f, 2.05f, 0.10f - Mathf.Abs(i) * 0.08f,
                   0.11f, 0.55f - Mathf.Abs(i) * 0.12f, det, s, 7, 0.7f)
                    .transform.localRotation = Quaternion.Euler(-18f, 0f, -16f * i);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Asa" + nome, PrimitiveType.Cube, 0.88f * lado, 1.30f, -0.12f,
                   1.25f, 0.08f, 0.80f, Color.Lerp(cor, det, 0.35f), s,
                   new Vector3(0f, 10f * lado, 30f * lado));
                PR(t, "AsaBaixo" + nome, PrimitiveType.Cube, 0.78f * lado, 0.88f, -0.28f,
                   0.95f, 0.07f, 0.62f, det, s, new Vector3(0f, 14f * lado, -12f * lado));
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.26f * lado, 0.16f, 0.18f,
                  0.30f, 0.12f, 0.48f, det, s);
                P(t, "Perna" + nome, PrimitiveType.Cylinder, 0.26f * lado, 0.38f, 0.05f,
                  0.16f, 0.42f, 0.16f, det, s);
            }
            for (int i = -1; i <= 1; i++)
                PR(t, "Cauda" + (i + 1), PrimitiveType.Cube, i * 0.30f, 0.72f, -0.85f,
                   0.26f, 0.07f, 0.95f, det, s, new Vector3(28f, 16f * i, 0f), 0.45f);
            OlhosMonstro(t, 0f, 1.86f, 0.56f, 0.19f, Color.white, s, 0.14f);
            if (def.acessorio == 4)
            {
                P(t, "ChapeuAba", PrimitiveType.Cylinder, 0f, 2.12f, 0.22f,
                  0.85f, 0.06f, 0.85f, det, s);
                P(t, "ChapeuTopo", PrimitiveType.Cylinder, 0f, 2.30f, 0.22f,
                  0.52f, 0.30f, 0.52f, det, s);
            }
            return 2.35f;
        }

        static float MonstroGolem(Transform t, MonstroDef def, float s, bool chefe)
        {
            Color cor = def.cor, det = def.detalhe;
            bool arvore = def.modelo.Contains("Treant") ||
                          def.modelo == "Chefe_Floresta";
            Color escuro = Color.Lerp(cor, Color.black, 0.28f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                P(t, "Perna" + nome, PrimitiveType.Cylinder, 0.42f * lado, 0.42f, 0f,
                  0.55f, 0.85f, 0.55f, escuro, s);
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.42f * lado, 0.10f, 0.16f,
                  0.62f, 0.22f, 0.85f, cor, s);
                P(t, "Ombro" + nome, PrimitiveType.Sphere, 0.92f * lado, 1.78f, 0f,
                  0.72f, 0.68f, 0.72f, cor, s);
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 1.02f * lado, 1.05f, 0.05f,
                   0.48f, 1.05f, 0.48f, escuro, s, new Vector3(0f, 0f, 10f * lado));
                P(t, "Punho" + nome, PrimitiveType.Sphere, 1.12f * lado, 0.42f, 0.10f,
                  0.62f, 0.58f, 0.62f, cor, s);
                CN(t, "EspinhoOmbro" + nome, 0.92f * lado, 2.05f, -0.10f,
                   0.20f, 0.62f, arvore ? det : escuro, s, 7, arvore ? 0f : 0.35f)
                    .transform.localRotation = Quaternion.Euler(-14f, 0f, -16f * lado);
            }
            P(t, "Tronco", PrimitiveType.Cube, 0f, 1.38f, 0f,
              1.45f, 1.25f, 0.95f, cor, s);
            P(t, "PlacaPeito", PrimitiveType.Cube, 0f, 1.52f, 0.50f,
              1.05f, 0.80f, 0.14f, escuro, s);
            CN(t, "Nucleo", 0f, 1.45f, 0.58f, 0.30f, 0.72f, det, s, 6, 1.2f)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(t, "Cabeca", PrimitiveType.Cube, 0f, 2.28f, 0.05f,
              0.68f, 0.58f, 0.62f, cor, s);
            P(t, "Mandibula", PrimitiveType.Cube, 0f, 2.02f, 0.18f,
              0.56f, 0.20f, 0.50f, escuro, s);
            OlhosMonstro(t, 0f, 2.36f, 0.38f, 0.17f, det, s, 0.13f);
            if (arvore)
            {
                for (int i = 0; i < 3; i++)
                    P(t, "Copa" + i, PrimitiveType.Sphere,
                      (i - 1) * 0.55f, 2.78f + (i == 1 ? 0.28f : 0f), -0.15f,
                      0.95f, 0.80f, 0.90f, det, s);
                return 3.25f;
            }
            CN(t, "CristalCostas", 0f, 1.95f, -0.55f, 0.28f, 1.05f, det, s, 6, 0.8f)
                .transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            CN(t, "CristalCostas2", 0.48f, 1.80f, -0.55f, 0.19f, 0.75f, det, s, 6, 0.8f)
                .transform.localRotation = Quaternion.Euler(-18f, 0f, -14f);
            return chefe ? 2.85f : 2.70f;
        }

        static float MonstroEsqueleto(Transform t, MonstroDef def, float s)
        {
            Color osso = new Color(0.94f, 0.90f, 0.80f);
            Color det = def.detalhe;
            bool fogo = def.modelo.Contains("Flamejante");
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Perna" + nome, PrimitiveType.Cylinder, 0.24f * lado, 0.45f, 0f,
                   0.17f, 0.90f, 0.17f, osso, s, new Vector3(0f, 0f, 5f * lado));
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.28f * lado, 0.06f, 0.14f,
                  0.26f, 0.12f, 0.46f, osso, s);
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.62f * lado, 1.28f, 0.08f,
                   0.15f, 0.85f, 0.15f, osso, s, new Vector3(-14f, 0f, 20f * lado));
                P(t, "Mao" + nome, PrimitiveType.Sphere, 0.82f * lado, 0.88f, 0.22f,
                  0.24f, 0.24f, 0.24f, osso, s);
                P(t, "Ombro" + nome, PrimitiveType.Sphere, 0.48f * lado, 1.66f, 0f,
                  0.30f, 0.28f, 0.30f, osso, s);
            }
            P(t, "Coluna", PrimitiveType.Cylinder, 0f, 1.30f, -0.05f,
              0.18f, 0.85f, 0.18f, osso, s);
            for (int i = 0; i < 3; i++)
                PR(t, "Costela" + i, PrimitiveType.Cylinder, 0f, 1.62f - i * 0.26f, 0.08f,
                   0.14f, 0.52f - i * 0.05f, 0.14f, osso, s, new Vector3(0f, 0f, 90f));
            P(t, "Quadril", PrimitiveType.Cube, 0f, 0.92f, 0f,
              0.62f, 0.24f, 0.34f, osso, s);
            P(t, "Cranio", PrimitiveType.Sphere, 0f, 2.12f, 0.05f,
              0.72f, 0.78f, 0.70f, osso, s);
            P(t, "Mandibula", PrimitiveType.Cube, 0f, 1.80f, 0.20f,
              0.44f, 0.20f, 0.40f, osso, s);
            for (int lado = -1; lado <= 1; lado += 2)
                P(t, lado < 0 ? "OrbitaE" : "OrbitaD", PrimitiveType.Sphere,
                  0.17f * lado, 2.16f, 0.36f, 0.20f, 0.24f, 0.10f,
                  new Color(0.10f, 0.08f, 0.10f), s);
            OlhosMonstro(t, 0f, 2.16f, 0.40f, 0.17f, det, s, 0.09f);
            CN(t, "Nariz", 0f, 1.98f, 0.40f, 0.07f, 0.18f,
               new Color(0.10f, 0.08f, 0.10f), s, 6)
                .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            if (fogo)
                for (int i = -1; i <= 1; i++)
                    CN(t, "Chama" + (i + 1), i * 0.26f, 2.42f, -0.05f,
                       0.16f, 0.62f - Mathf.Abs(i) * 0.14f, det, s, 7, 1.1f)
                        .transform.localRotation = Quaternion.Euler(-12f, 0f, -14f * i);
            else
            {
                P(t, "ChapeuAba", PrimitiveType.Cylinder, 0f, 2.46f, 0.02f,
                  1.05f, 0.07f, 1.05f, det, s);
                P(t, "ChapeuTopo", PrimitiveType.Cylinder, 0f, 2.62f, 0.02f,
                  0.62f, 0.30f, 0.62f, det, s);
                P(t, "CaveiraChapeu", PrimitiveType.Sphere, 0f, 2.62f, 0.34f,
                  0.24f, 0.24f, 0.12f, osso, s);
            }
            // Espada enferrujada na mao direita.
            PR(t, "Espada", PrimitiveType.Cube, 0.95f, 1.25f, 0.28f,
               0.09f, 0.95f, 0.20f, new Color(0.75f, 0.78f, 0.82f), s,
               new Vector3(0f, 0f, -24f), 0.25f);
            return 2.85f;
        }

        static float MonstroCacto(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Corpo", PrimitiveType.Capsule, 0f, 1.15f, 0f,
              0.95f, 1.05f, 0.90f, cor, s);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 1.00f, 0.34f,
              0.62f, 0.95f, 0.38f, Color.Lerp(cor, Color.white, 0.30f), s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                // Braco de cacto: sai para o lado e sobe.
                PR(t, "BracoBaixo" + nome, PrimitiveType.Cylinder, 0.68f * lado, 1.28f, 0f,
                   0.34f, 0.55f, 0.34f, cor, s, new Vector3(0f, 0f, 90f));
                P(t, "BracoAlto" + nome, PrimitiveType.Capsule, 0.95f * lado, 1.68f, 0f,
                  0.38f, 0.55f, 0.38f, cor, s);
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.30f * lado, 0.08f, 0.16f,
                  0.42f, 0.16f, 0.58f, Color.Lerp(cor, Color.black, 0.30f), s);
            }
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 1.05f;
                CN(t, "Espinho" + i, Mathf.Cos(ang) * 0.48f,
                   0.75f + (i % 3) * 0.55f, Mathf.Sin(ang) * 0.45f,
                   0.05f, 0.24f, Color.white, s, 5)
                    .transform.localRotation = Quaternion.Euler(
                        Mathf.Sin(ang) * 70f, 0f, -Mathf.Cos(ang) * 70f);
            }
            OlhosMonstro(t, 0f, 1.62f, 0.46f, 0.20f, Color.white, s, 0.15f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 1.34f, 0.50f,
              0.30f, 0.14f, 0.10f, Color.Lerp(cor, Color.black, 0.45f), s);
            // Flor no topo.
            for (int i = 0; i < 5; i++)
            {
                float ang = i * Mathf.PI * 2f / 5f;
                P(t, "Petala" + i, PrimitiveType.Sphere, Mathf.Cos(ang) * 0.24f,
                  2.28f, Mathf.Sin(ang) * 0.24f, 0.30f, 0.14f, 0.30f, det, s, 0.35f);
            }
            P(t, "FlorCentro", PrimitiveType.Sphere, 0f, 2.34f, 0f,
              0.26f, 0.20f, 0.26f, new Color(0.98f, 0.85f, 0.30f), s, 0.6f);
            return 2.50f;
        }

        static float MonstroPinguim(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            Color bico = new Color(0.95f, 0.55f, 0.15f);
            P(t, "Corpo", PrimitiveType.Sphere, 0f, 1.05f, 0f,
              1.15f, 1.55f, 1.00f, cor, s);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 0.95f, 0.34f,
              0.82f, 1.25f, 0.50f, det, s);
            P(t, "Rosto", PrimitiveType.Sphere, 0f, 1.78f, 0.28f,
              0.72f, 0.62f, 0.45f, det, s);
            CN(t, "Bico", 0f, 1.66f, 0.62f, 0.17f, 0.45f, bico, s, 8, 0.25f)
                .transform.localRotation = Quaternion.Euler(96f, 0f, 0f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Nadadeira" + nome, PrimitiveType.Cube, 0.72f * lado, 1.05f, 0.05f,
                   0.28f, 0.95f, 0.55f, cor, s, new Vector3(0f, 0f, 18f * lado));
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.34f * lado, 0.08f, 0.30f,
                  0.44f, 0.14f, 0.62f, bico, s);
                P(t, "Bochecha" + nome, PrimitiveType.Sphere, 0.34f * lado, 1.62f, 0.48f,
                  0.20f, 0.14f, 0.10f, new Color(0.95f, 0.60f, 0.65f), s, 0.3f);
            }
            OlhosMonstro(t, 0f, 1.86f, 0.52f, 0.20f,
                         new Color(0.12f, 0.14f, 0.22f), s, 0.13f);
            // Elmo de guerreiro com penacho.
            P(t, "Elmo", PrimitiveType.Sphere, 0f, 2.02f, -0.02f,
              0.82f, 0.55f, 0.82f, new Color(0.78f, 0.82f, 0.90f), s, 0.3f);
            PR(t, "Penacho", PrimitiveType.Cube, 0f, 2.38f, -0.05f,
               0.14f, 0.42f, 0.70f, new Color(0.88f, 0.25f, 0.28f), s,
               new Vector3(-12f, 0f, 0f));
            PR(t, "Lanca", PrimitiveType.Cylinder, 0.92f, 1.25f, 0.25f,
               0.09f, 1.15f, 0.09f, new Color(0.50f, 0.36f, 0.20f), s,
               new Vector3(0f, 0f, -10f));
            CN(t, "LancaPonta", 1.12f, 2.42f, 0.25f, 0.14f, 0.42f,
               new Color(0.85f, 0.92f, 1.00f), s, 8, 0.7f)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            return 2.55f;
        }

        static float MonstroCogumelo(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Caule", PrimitiveType.Cylinder, 0f, 0.85f, 0f,
              0.85f, 0.85f, 0.80f, cor, s);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 0.78f, 0.30f,
              0.58f, 0.75f, 0.36f, Color.Lerp(cor, Color.white, 0.35f), s);
            P(t, "Chapeu", PrimitiveType.Sphere, 0f, 1.85f, 0f,
              1.85f, 0.95f, 1.75f, det, s, 0.15f);
            P(t, "ChapeuBaixo", PrimitiveType.Cylinder, 0f, 1.58f, 0f,
              1.55f, 0.14f, 1.45f, Color.Lerp(det, Color.white, 0.45f), s);
            float[,] pintas = { { -0.55f, 2.18f, 0.35f }, { 0.45f, 2.26f, 0.28f },
                                { 0.05f, 2.34f, -0.30f }, { -0.25f, 2.05f, 0.68f },
                                { 0.72f, 1.98f, -0.25f } };
            for (int i = 0; i < 5; i++)
                P(t, "Pinta" + i, PrimitiveType.Sphere, pintas[i, 0], pintas[i, 1],
                  pintas[i, 2], 0.34f, 0.16f, 0.34f, Color.white, s, 0.3f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.58f * lado, 0.95f, 0.10f,
                   0.22f, 0.62f, 0.22f, cor, s, new Vector3(0f, 0f, 28f * lado));
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.30f * lado, 0.08f, 0.18f,
                  0.40f, 0.16f, 0.55f, Color.Lerp(det, Color.black, 0.25f), s);
            }
            OlhosMonstro(t, 0f, 1.18f, 0.44f, 0.20f,
                         new Color(0.20f, 0.14f, 0.10f), s, 0.14f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 0.92f, 0.48f,
              0.28f, 0.13f, 0.10f, new Color(0.35f, 0.22f, 0.16f), s);
            // Esporos brilhando em volta (veneno).
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 1.7f;
                P(t, "Esporo" + i, PrimitiveType.Sphere, Mathf.Cos(ang) * 1.05f,
                  1.35f + (i % 2) * 0.45f, Mathf.Sin(ang) * 0.85f,
                  0.17f, 0.17f, 0.17f, new Color(0.65f, 0.95f, 0.45f), s, 1.2f);
            }
            return 2.45f;
        }

        static float MonstroBonecoNeve(Transform t, MonstroDef def, float s)
        {
            Color neve = def.cor, det = def.detalhe;
            P(t, "Base", PrimitiveType.Sphere, 0f, 0.55f, 0f,
              1.45f, 1.10f, 1.35f, neve, s, 0.12f);
            P(t, "Meio", PrimitiveType.Sphere, 0f, 1.38f, 0f,
              1.05f, 0.95f, 0.95f, neve, s, 0.12f);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.08f, 0f,
              0.78f, 0.75f, 0.75f, neve, s, 0.12f);
            CN(t, "Cenoura", 0f, 2.02f, 0.42f, 0.11f, 0.55f, det, s, 8, 0.3f)
                .transform.localRotation = Quaternion.Euler(96f, 0f, 0f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "BracoGalho" + nome, PrimitiveType.Cylinder, 0.78f * lado, 1.55f, 0f,
                   0.11f, 0.75f, 0.11f, new Color(0.42f, 0.30f, 0.18f), s,
                   new Vector3(0f, 0f, 52f * lado));
                PR(t, "DedoGalho" + nome, PrimitiveType.Cylinder, 1.12f * lado, 1.88f, 0f,
                   0.07f, 0.42f, 0.07f, new Color(0.42f, 0.30f, 0.18f), s,
                   new Vector3(0f, 0f, 18f * lado));
            }
            for (int i = 0; i < 3; i++)
                P(t, "Botao" + i, PrimitiveType.Sphere, 0f, 1.58f - i * 0.34f, 0.48f,
                  0.15f, 0.15f, 0.10f, new Color(0.15f, 0.15f, 0.20f), s);
            OlhosMonstro(t, 0f, 2.20f, 0.36f, 0.17f,
                         new Color(0.12f, 0.14f, 0.22f), s, 0.11f);
            P(t, "Cachecol", PrimitiveType.Cylinder, 0f, 1.78f, 0f,
              0.72f, 0.20f, 0.72f, new Color(0.88f, 0.25f, 0.28f), s);
            PR(t, "CachecolPonta", PrimitiveType.Cube, 0.32f, 1.42f, 0.42f,
               0.30f, 0.62f, 0.10f, new Color(0.88f, 0.25f, 0.28f), s,
               new Vector3(0f, 0f, 10f));
            P(t, "ChapeuAba", PrimitiveType.Cylinder, 0f, 2.44f, 0f,
              0.95f, 0.07f, 0.95f, new Color(0.20f, 0.22f, 0.34f), s);
            P(t, "ChapeuTopo", PrimitiveType.Cylinder, 0f, 2.66f, 0f,
              0.60f, 0.42f, 0.60f, new Color(0.20f, 0.22f, 0.34f), s);
            return 2.90f;
        }

        static float MonstroMumia(Transform t, MonstroDef def, float s)
        {
            Color faixa = def.cor, det = def.detalhe;
            Color faixaEscura = Color.Lerp(faixa, det, 0.45f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                P(t, "Perna" + nome, PrimitiveType.Cylinder, 0.24f * lado, 0.45f, 0f,
                   0.34f, 0.90f, 0.34f, faixa, s);
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.24f * lado, 0.07f, 0.18f,
                  0.36f, 0.14f, 0.58f, faixaEscura, s);
                // Bracos esticados para a frente, jeito de mumia.
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.42f * lado, 1.52f, 0.42f,
                   0.26f, 0.80f, 0.26f, faixa, s, new Vector3(88f, 0f, 0f));
                P(t, "Mao" + nome, PrimitiveType.Sphere, 0.42f * lado, 1.48f, 0.88f,
                  0.28f, 0.26f, 0.28f, faixaEscura, s);
            }
            P(t, "Tronco", PrimitiveType.Capsule, 0f, 1.35f, 0f,
              0.88f, 0.72f, 0.68f, faixa, s);
            for (int i = 0; i < 4; i++)
                PR(t, "Faixa" + i, PrimitiveType.Cube, 0f, 1.72f - i * 0.30f, 0.30f,
                   0.86f, 0.15f, 0.16f, i % 2 == 0 ? faixaEscura : faixa, s,
                   new Vector3(0f, 0f, i % 2 == 0 ? 9f : -9f));
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.18f, 0.05f,
              0.66f, 0.70f, 0.64f, faixa, s);
            PR(t, "FaixaCabeca", PrimitiveType.Cube, 0f, 2.34f, 0.28f,
               0.68f, 0.18f, 0.20f, faixaEscura, s, new Vector3(0f, 0f, 14f));
            PR(t, "FaixaSolta", PrimitiveType.Cube, -0.48f, 1.85f, -0.15f,
               0.18f, 0.75f, 0.06f, faixaEscura, s, new Vector3(10f, 0f, 16f));
            // Um olho so aparecendo entre as faixas.
            P(t, "OlhoUnico", PrimitiveType.Sphere, 0.12f, 2.16f, 0.36f,
              0.16f, 0.20f, 0.10f, new Color(0.95f, 0.80f, 0.25f), s, 1.2f);
            P(t, "PupilaUnica", PrimitiveType.Sphere, 0.12f, 2.16f, 0.42f,
              0.07f, 0.10f, 0.05f, new Color(0.08f, 0.06f, 0.08f), s);
            P(t, "Boca", PrimitiveType.Cube, 0f, 1.92f, 0.34f,
              0.30f, 0.09f, 0.08f, Color.Lerp(faixa, Color.black, 0.5f), s);
            return 2.55f;
        }

        static float MonstroGenio(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            // Sem pernas: cauda de fumaca em espiral saindo da lampada.
            for (int i = 0; i < 4; i++)
                P(t, "Fumaca" + i, PrimitiveType.Sphere,
                  Mathf.Sin(i * 1.4f) * 0.22f, 0.28f + i * 0.30f, -0.05f,
                  0.72f - i * 0.10f, 0.42f, 0.66f - i * 0.08f,
                  Color.Lerp(cor, Color.white, 0.25f + i * 0.12f), s, 0.35f);
            P(t, "Lampada", PrimitiveType.Sphere, 0f, 0.22f, 0.55f,
              0.85f, 0.42f, 0.55f, det, s, 0.7f);
            CN(t, "LampadaBico", 0f, 0.30f, 1.00f, 0.14f, 0.55f, det, s, 8, 0.7f)
                .transform.localRotation = Quaternion.Euler(96f, 0f, 0f);
            P(t, "Tronco", PrimitiveType.Capsule, 0f, 1.72f, 0f,
              0.95f, 0.62f, 0.72f, cor, s, 0.2f);
            P(t, "Peito", PrimitiveType.Sphere, 0f, 1.82f, 0.30f,
              0.66f, 0.70f, 0.36f, Color.Lerp(cor, Color.white, 0.30f), s);
            P(t, "Colete", PrimitiveType.Cube, 0f, 1.66f, 0.34f,
              0.80f, 0.55f, 0.14f, det, s, 0.35f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                P(t, "Ombro" + nome, PrimitiveType.Sphere, 0.58f * lado, 1.98f, 0f,
                  0.42f, 0.40f, 0.42f, cor, s);
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.78f * lado, 1.55f, 0.15f,
                   0.30f, 0.80f, 0.30f, cor, s, new Vector3(-18f, 0f, 24f * lado));
                P(t, "Pulseira" + nome, PrimitiveType.Cylinder, 0.94f * lado, 1.22f, 0.28f,
                  0.38f, 0.16f, 0.38f, det, s, 0.6f);
            }
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.42f, 0.08f,
              0.66f, 0.68f, 0.64f, cor, s);
            P(t, "Barba", PrimitiveType.Sphere, 0f, 2.18f, 0.30f,
              0.48f, 0.42f, 0.30f, Color.Lerp(cor, Color.black, 0.35f), s);
            P(t, "Turbante", PrimitiveType.Sphere, 0f, 2.72f, 0f,
              0.78f, 0.52f, 0.78f, det, s, 0.35f);
            P(t, "Gema", PrimitiveType.Sphere, 0f, 2.72f, 0.40f,
              0.24f, 0.28f, 0.14f, new Color(0.90f, 0.25f, 0.45f), s, 1.0f);
            OlhosMonstro(t, 0f, 2.48f, 0.40f, 0.17f, Color.white, s, 0.13f);
            return 3.00f;
        }

        static float MonstroElemental(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            // Corpo flutuante de pedacos orbitando um nucleo.
            P(t, "Nucleo", PrimitiveType.Sphere, 0f, 1.45f, 0.15f,
              0.62f, 0.62f, 0.55f, det, s, 1.3f);
            P(t, "Tronco", PrimitiveType.Sphere, 0f, 1.55f, -0.18f,
              1.15f, 1.25f, 0.95f, cor, s, 0.45f);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.38f, 0.05f,
              0.66f, 0.62f, 0.62f, cor, s, 0.45f);
            CN(t, "CristalCabeca", 0f, 2.62f, -0.05f, 0.18f, 0.62f, det, s, 6, 1.0f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                P(t, "Ombro" + nome, PrimitiveType.Sphere, 0.78f * lado, 1.95f, 0f,
                  0.52f, 0.50f, 0.52f, cor, s, 0.4f);
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.95f * lado, 1.35f, 0.12f,
                   0.34f, 0.85f, 0.34f, cor, s, new Vector3(-12f, 0f, 16f * lado), 0.4f);
                P(t, "Mao" + nome, PrimitiveType.Sphere, 1.08f * lado, 0.88f, 0.22f,
                  0.44f, 0.44f, 0.44f, det, s, 0.9f);
            }
            for (int i = 0; i < 5; i++)
            {
                float ang = i * Mathf.PI * 2f / 5f;
                P(t, "Pedaco" + i, PrimitiveType.Sphere, Mathf.Cos(ang) * 0.85f,
                  0.62f + (i % 2) * 0.30f, Mathf.Sin(ang) * 0.70f,
                  0.36f, 0.36f, 0.36f, i % 2 == 0 ? cor : det, s, 0.8f);
            }
            CN(t, "CaudaEnergia", 0f, 0.05f, -0.10f, 0.42f, 0.85f, cor, s, 9, 0.7f)
                .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            OlhosMonstro(t, 0f, 2.44f, 0.36f, 0.17f, det, s, 0.13f);
            return 3.05f;
        }

        static float MonstroCavaleiro(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            Color metal = Color.Lerp(cor, new Color(0.80f, 0.84f, 0.92f), 0.45f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                P(t, "Perna" + nome, PrimitiveType.Cylinder, 0.26f * lado, 0.48f, 0f,
                   0.36f, 0.95f, 0.38f, cor, s);
                P(t, "Bota" + nome, PrimitiveType.Cube, 0.26f * lado, 0.09f, 0.16f,
                  0.40f, 0.18f, 0.62f, Color.Lerp(cor, Color.black, 0.35f), s);
                P(t, "Ombreira" + nome, PrimitiveType.Sphere, 0.66f * lado, 1.82f, 0f,
                   0.52f, 0.46f, 0.52f, metal, s, 0.25f);
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.72f * lado, 1.30f, 0.08f,
                   0.30f, 0.85f, 0.30f, cor, s, new Vector3(-10f, 0f, 14f * lado));
            }
            P(t, "Tronco", PrimitiveType.Cube, 0f, 1.48f, 0f,
              1.05f, 1.05f, 0.72f, cor, s);
            P(t, "Peitoral", PrimitiveType.Cube, 0f, 1.58f, 0.38f,
              0.85f, 0.80f, 0.14f, metal, s, 0.3f);
            P(t, "Emblema", PrimitiveType.Sphere, 0f, 1.62f, 0.48f,
              0.34f, 0.40f, 0.14f, det, s, 1.0f);
            PR(t, "Capa", PrimitiveType.Cube, 0f, 1.15f, -0.48f,
               1.05f, 1.85f, 0.10f, Color.Lerp(det, Color.black, 0.30f), s,
               new Vector3(9f, 0f, 0f));
            P(t, "Elmo", PrimitiveType.Sphere, 0f, 2.30f, 0.02f,
              0.72f, 0.78f, 0.72f, metal, s, 0.3f);
            P(t, "Visor", PrimitiveType.Cube, 0f, 2.28f, 0.34f,
              0.56f, 0.16f, 0.12f, new Color(0.08f, 0.08f, 0.14f), s);
            OlhosMonstro(t, 0f, 2.28f, 0.42f, 0.15f, det, s, 0.10f);
            for (int i = -1; i <= 1; i++)
                CN(t, "ChifreElmo" + (i + 1), i * 0.34f, 2.62f, -0.05f,
                   0.11f, 0.58f - Mathf.Abs(i) * 0.16f, det, s, 7, 0.7f)
                    .transform.localRotation = Quaternion.Euler(-14f, 0f, -20f * i);
            // Espada erguida e escudo na frente.
            PR(t, "Espada", PrimitiveType.Cube, 0.98f, 1.85f, 0.30f,
               0.11f, 1.35f, 0.26f, new Color(0.88f, 0.92f, 0.98f), s,
               new Vector3(0f, 0f, -16f), 0.6f);
            P(t, "GuardaEspada", PrimitiveType.Cube, 0.80f, 1.22f, 0.30f,
              0.42f, 0.10f, 0.30f, det, s, 0.5f);
            PR(t, "Escudo", PrimitiveType.Cylinder, -0.88f, 1.25f, 0.38f,
               0.95f, 0.10f, 0.95f, metal, s, new Vector3(90f, 0f, 0f), 0.25f);
            P(t, "EscudoCentro", PrimitiveType.Sphere, -0.88f, 1.25f, 0.50f,
              0.34f, 0.34f, 0.16f, det, s, 0.9f);
            return 3.05f;
        }

        static float MonstroPequeno(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            bool cultista = def.modelo.Contains("Cultista");
            bool diabrete = def.modelo.Contains("Diabrete");
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                P(t, "Perna" + nome, PrimitiveType.Cylinder, 0.22f * lado, 0.36f, 0f,
                   0.30f, 0.72f, 0.30f, Color.Lerp(cor, Color.black, 0.25f), s);
                P(t, "Pe" + nome, PrimitiveType.Cube, 0.22f * lado, 0.07f, 0.16f,
                  0.34f, 0.14f, 0.52f, Color.Lerp(cor, Color.black, 0.40f), s);
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.58f * lado, 1.05f, 0.10f,
                   0.24f, 0.72f, 0.24f, cor, s, new Vector3(-16f, 0f, 22f * lado));
                P(t, "Mao" + nome, PrimitiveType.Sphere, 0.76f * lado, 0.72f, 0.24f,
                  0.26f, 0.26f, 0.26f, cor, s);
                // Orelha comprida de goblin/duende.
                CN(t, "Orelha" + nome, 0.52f * lado, 1.92f, -0.02f,
                   0.13f, 0.72f, cor, s, 7)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -72f * lado);
            }
            if (cultista)
                CN(t, "Manto", 0f, 0.05f, -0.08f, 0.72f, 1.85f, cor, s, 12);
            else
            {
                P(t, "Tronco", PrimitiveType.Capsule, 0f, 1.12f, 0f,
                  0.82f, 0.58f, 0.62f, cor, s);
                P(t, "Colete", PrimitiveType.Cube, 0f, 1.16f, 0.30f,
                  0.68f, 0.62f, 0.14f, det, s, 0.25f);
                P(t, "Cinto", PrimitiveType.Cylinder, 0f, 0.80f, 0f,
                  0.72f, 0.16f, 0.62f, Color.Lerp(det, Color.black, 0.30f), s);
            }
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 1.88f, 0.08f,
              0.80f, 0.76f, 0.74f, cultista ? Color.Lerp(cor, Color.black, 0.45f) : cor, s);
            if (cultista)
            {
                CN(t, "Capuz", 0f, 1.95f, -0.10f, 0.55f, 0.95f, cor, s, 11)
                    .transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                P(t, "Simbolo", PrimitiveType.Sphere, 0f, 1.30f, 0.48f,
                  0.30f, 0.36f, 0.12f, det, s, 1.1f);
            }
            if (diabrete)
            {
                for (int lado = -1; lado <= 1; lado += 2)
                    CN(t, lado < 0 ? "ChifreE" : "ChifreD", 0.30f * lado, 2.22f, 0f,
                       0.11f, 0.52f, det, s, 7, 0.6f)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, -24f * lado);
                PR(t, "Cauda", PrimitiveType.Cylinder, 0f, 0.75f, -0.55f,
                   0.13f, 0.75f, 0.13f, cor, s, new Vector3(58f, 0f, 0f));
                CN(t, "CaudaPonta", 0f, 1.12f, -0.95f, 0.16f, 0.40f, det, s, 7, 0.7f);
                for (int lado = -1; lado <= 1; lado += 2)
                    PR(t, lado < 0 ? "AsaE" : "AsaD", PrimitiveType.Cube,
                       0.72f * lado, 1.55f, -0.32f, 0.85f, 0.06f, 0.55f, det, s,
                       new Vector3(0f, 14f * lado, 28f * lado), 0.4f);
            }
            OlhosMonstro(t, 0f, 1.94f, 0.44f, 0.20f,
                         cultista || diabrete ? det : Color.white, s, 0.15f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 1.68f, 0.46f,
              0.34f, 0.15f, 0.10f, Color.Lerp(cor, Color.black, 0.50f), s);
            CN(t, "Presa", 0.14f, 1.56f, 0.48f, 0.05f, 0.20f, Color.white, s, 5);
            PR(t, "Adaga", PrimitiveType.Cube, 0.88f, 0.95f, 0.34f,
               0.08f, 0.62f, 0.16f, new Color(0.85f, 0.88f, 0.92f), s,
               new Vector3(0f, 0f, -28f), 0.4f);
            return 2.55f;
        }

        static float MonstroFantasma(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 1.95f, 0.05f,
              0.95f, 0.95f, 0.90f, cor, s, 0.55f);
            CN(t, "Manto", 0f, 0.35f, -0.05f, 0.78f, 1.75f, cor, s, 13, 0.45f);
            for (int i = -2; i <= 2; i++)
                P(t, "BarraManto" + (i + 2), PrimitiveType.Sphere, i * 0.34f,
                  0.38f + (i % 2 == 0 ? 0.10f : 0f), 0.28f - Mathf.Abs(i) * 0.10f,
                  0.38f, 0.42f, 0.38f, Color.Lerp(cor, det, 0.30f), s, 0.5f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.72f * lado, 1.45f, 0.18f,
                   0.26f, 0.80f, 0.26f, cor, s, new Vector3(-24f, 0f, 38f * lado), 0.45f);
                P(t, "Mao" + nome, PrimitiveType.Sphere, 1.02f * lado, 1.18f, 0.38f,
                  0.32f, 0.32f, 0.32f, det, s, 0.8f);
            }
            OlhosMonstro(t, 0f, 2.05f, 0.48f, 0.22f, det, s, 0.16f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 1.68f, 0.50f,
              0.30f, 0.38f, 0.12f, Color.Lerp(cor, Color.black, 0.55f), s);
            P(t, "Aura", PrimitiveType.Cylinder, 0f, 0.10f, 0f,
              1.70f, 0.08f, 1.70f, det, s, 0.9f);
            return 2.50f;
        }

        static float MonstroQuadrupede(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            bool javali = def.modelo.Contains("Javali");
            float corpoY = javali ? 0.92f : 1.02f;
            PR(t, "Corpo", PrimitiveType.Capsule, 0f, corpoY, -0.10f,
               0.95f, 0.85f, 0.95f, cor, s, new Vector3(90f, 0f, 0f));
            P(t, "Peito", PrimitiveType.Sphere, 0f, corpoY, 0.55f,
              0.85f, 0.90f, 0.70f, Color.Lerp(cor, Color.white, 0.22f), s);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, corpoY + 0.38f, 1.05f,
              0.68f, 0.62f, 0.72f, cor, s);
            P(t, "Focinho", PrimitiveType.Cube, 0f, corpoY + 0.22f, 1.48f,
              0.44f, 0.34f, 0.48f, Color.Lerp(cor, det, 0.35f), s);
            P(t, "Nariz", PrimitiveType.Sphere, 0f, corpoY + 0.32f, 1.72f,
              0.24f, 0.18f, 0.14f, new Color(0.16f, 0.12f, 0.14f), s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                CN(t, "Orelha" + nome, 0.28f * lado, corpoY + 0.68f, 0.88f,
                   0.15f, 0.45f, cor, s, 7)
                    .transform.localRotation = Quaternion.Euler(-10f, 0f, -16f * lado);
                if (javali)
                    CN(t, "Presa" + nome, 0.26f * lado, corpoY + 0.02f, 1.55f,
                       0.07f, 0.42f, det, s, 6)
                        .transform.localRotation = Quaternion.Euler(-24f, 0f, -18f * lado);
                for (int frente = 0; frente < 2; frente++)
                {
                    P(t, "Pata" + nome + frente, PrimitiveType.Cylinder,
                      0.36f * lado, 0.42f, frente == 0 ? 0.52f : -0.68f,
                      0.30f, 0.85f, 0.30f, Color.Lerp(cor, Color.black, 0.20f), s);
                    P(t, "Pe" + nome + frente, PrimitiveType.Cube,
                      0.36f * lado, 0.07f, (frente == 0 ? 0.62f : -0.58f),
                      0.36f, 0.14f, 0.50f, Color.Lerp(cor, Color.black, 0.35f), s);
                }
            }
            PR(t, "Cauda", PrimitiveType.Cylinder, 0f, corpoY + 0.28f, -1.12f,
               0.20f, 0.75f, 0.20f, cor, s, new Vector3(52f, 0f, 0f));
            P(t, "CaudaPonta", PrimitiveType.Sphere, 0f, corpoY + 0.72f, -1.48f,
              0.34f, 0.34f, 0.34f, det, s, 0.4f);
            // Crista de pelo/espinhos nas costas.
            for (int i = 0; i < 3; i++)
                CN(t, "Crista" + i, 0f, corpoY + 0.52f, 0.35f - i * 0.55f,
                   0.16f, 0.48f - i * 0.07f, det, s, 7, 0.35f)
                    .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            OlhosMonstro(t, 0f, corpoY + 0.50f, 1.38f, 0.22f, det, s, 0.12f);
            return corpoY + 1.15f;
        }

        static float MonstroInseto(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Casco", PrimitiveType.Sphere, 0f, 0.92f, -0.15f,
              1.45f, 1.05f, 1.85f, cor, s, 0.22f);
            P(t, "CascoLinha", PrimitiveType.Cube, 0f, 1.42f, -0.20f,
              0.14f, 0.18f, 1.55f, det, s, 0.6f);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 0.82f, 0.95f,
              0.78f, 0.68f, 0.72f, Color.Lerp(cor, Color.black, 0.18f), s);
            CN(t, "Chifre", 0f, 1.05f, 1.35f, 0.16f, 0.95f, det, s, 8, 0.55f)
                .transform.localRotation = Quaternion.Euler(58f, 0f, 0f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Antena" + nome, PrimitiveType.Cylinder, 0.34f * lado, 1.42f, 1.10f,
                   0.07f, 0.62f, 0.07f, det, s, new Vector3(28f, 0f, -30f * lado));
                P(t, "AntenaPonta" + nome, PrimitiveType.Sphere, 0.52f * lado, 1.72f, 1.28f,
                  0.17f, 0.17f, 0.17f, det, s, 0.9f);
                PR(t, "Asa" + nome, PrimitiveType.Cube, 0.78f * lado, 1.28f, -0.55f,
                   0.85f, 0.06f, 1.15f, Color.Lerp(cor, Color.white, 0.45f), s,
                   new Vector3(-8f, 16f * lado, 22f * lado), 0.35f);
                for (int i = 0; i < 3; i++)
                    PR(t, "Perna" + nome + i, PrimitiveType.Cylinder,
                       0.82f * lado, 0.45f, 0.62f - i * 0.62f,
                       0.15f, 0.85f, 0.15f, Color.Lerp(cor, Color.black, 0.30f), s,
                       new Vector3((i - 1) * 22f, 0f, 48f * lado));
            }
            OlhosMonstro(t, 0f, 0.95f, 1.28f, 0.24f, det, s, 0.14f);
            P(t, "Mandibula", PrimitiveType.Cube, 0f, 0.58f, 1.30f,
              0.55f, 0.18f, 0.28f, det, s, 0.4f);
            return 1.95f;
        }

        static float MonstroAranha(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Abdomen", PrimitiveType.Sphere, 0f, 1.12f, -0.72f,
              1.35f, 1.20f, 1.45f, cor, s, 0.2f);
            P(t, "MarcaAbdomen", PrimitiveType.Sphere, 0f, 1.55f, -0.85f,
              0.55f, 0.35f, 0.70f, det, s, 0.9f);
            P(t, "Torax", PrimitiveType.Sphere, 0f, 0.98f, 0.42f,
              0.92f, 0.82f, 0.95f, Color.Lerp(cor, Color.black, 0.20f), s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                for (int i = 0; i < 4; i++)
                {
                    float z = 0.78f - i * 0.48f;
                    PR(t, "PernaAlta" + nome + i, PrimitiveType.Cylinder,
                       0.95f * lado, 1.18f, z, 0.14f, 0.95f, 0.14f, cor, s,
                       new Vector3((i - 1.5f) * 18f, 0f, 58f * lado));
                    PR(t, "PernaBaixa" + nome + i, PrimitiveType.Cylinder,
                       1.48f * lado, 0.55f, z + (i - 1.5f) * 0.18f,
                       0.11f, 1.05f, 0.11f, Color.Lerp(cor, Color.black, 0.25f), s,
                       new Vector3((i - 1.5f) * 14f, 0f, -18f * lado));
                }
                CN(t, "Presa" + nome, 0.22f * lado, 0.72f, 0.92f,
                   0.09f, 0.42f, det, s, 6, 0.6f)
                    .transform.localRotation = Quaternion.Euler(155f, 0f, -12f * lado);
            }
            OlhosMonstro(t, 0f, 1.12f, 0.88f, 0.20f, det, s, 0.13f);
            OlhosMonstro(t, 0f, 1.34f, 0.82f, 0.30f, det, s, 0.09f);
            return 1.95f;
        }

        static float MonstroCaranguejo(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Casco", PrimitiveType.Sphere, 0f, 0.85f, -0.10f,
              1.95f, 1.00f, 1.45f, cor, s, 0.18f);
            P(t, "CascoTopo", PrimitiveType.Sphere, 0f, 1.22f, -0.18f,
              1.35f, 0.62f, 1.05f, Color.Lerp(cor, Color.white, 0.20f), s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "BracoGarra" + nome, PrimitiveType.Cylinder, 1.05f * lado, 0.85f, 0.55f,
                   0.30f, 0.80f, 0.30f, cor, s, new Vector3(55f, 0f, 38f * lado));
                P(t, "Garra" + nome, PrimitiveType.Sphere, 1.38f * lado, 1.12f, 1.02f,
                  0.72f, 0.82f, 0.72f, cor, s, 0.2f);
                CN(t, "GarraPontaA" + nome, 1.38f * lado, 1.48f, 1.28f,
                   0.20f, 0.62f, det, s, 8, 0.35f)
                    .transform.localRotation = Quaternion.Euler(38f, 0f, -18f * lado);
                CN(t, "GarraPontaB" + nome, 1.62f * lado, 1.38f, 1.18f,
                   0.16f, 0.52f, det, s, 8, 0.35f)
                    .transform.localRotation = Quaternion.Euler(38f, 0f, 24f * lado);
                for (int i = 0; i < 3; i++)
                    PR(t, "Perna" + nome + i, PrimitiveType.Cylinder,
                       1.05f * lado, 0.42f, 0.28f - i * 0.52f,
                       0.16f, 0.95f, 0.16f, Color.Lerp(cor, Color.black, 0.22f), s,
                       new Vector3((i - 1) * 20f, 0f, 52f * lado));
                P(t, "OlhoHaste" + nome, PrimitiveType.Cylinder, 0.30f * lado, 1.52f, 0.55f,
                  0.11f, 0.48f, 0.11f, cor, s);
            }
            OlhosMonstro(t, 0f, 1.82f, 0.60f, 0.30f, Color.white, s, 0.15f);
            P(t, "Boca", PrimitiveType.Cube, 0f, 0.72f, 0.68f,
              0.62f, 0.16f, 0.16f, det, s, 0.4f);
            return 2.05f;
        }

        static float MonstroSalamandra(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            PR(t, "Corpo", PrimitiveType.Capsule, 0f, 0.68f, -0.05f,
               0.92f, 0.95f, 0.92f, cor, s, new Vector3(90f, 0f, 0f), 0.2f);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 0.82f, 1.00f,
              0.78f, 0.62f, 0.82f, cor, s, 0.2f);
            P(t, "Focinho", PrimitiveType.Sphere, 0f, 0.68f, 1.42f,
              0.58f, 0.40f, 0.50f, Color.Lerp(cor, det, 0.35f), s);
            CN(t, "Cauda", 0f, 0.55f, -1.05f, 0.34f, 1.55f, cor, s, 9, 0.25f)
                .transform.localRotation = Quaternion.Euler(-96f, 0f, 0f);
            CN(t, "CaudaChama", 0f, 0.72f, -1.95f, 0.24f, 0.72f, det, s, 8, 1.1f)
                .transform.localRotation = Quaternion.Euler(-72f, 0f, 0f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                for (int frente = 0; frente < 2; frente++)
                {
                    PR(t, "Pata" + nome + frente, PrimitiveType.Cylinder,
                       0.62f * lado, 0.38f, frente == 0 ? 0.62f : -0.72f,
                       0.28f, 0.72f, 0.28f, cor, s,
                       new Vector3(0f, 0f, 34f * lado));
                    P(t, "Pe" + nome + frente, PrimitiveType.Sphere,
                      0.86f * lado, 0.12f, frente == 0 ? 0.72f : -0.82f,
                      0.40f, 0.20f, 0.48f, det, s, 0.4f);
                }
                P(t, "Mancha" + nome, PrimitiveType.Sphere, 0.42f * lado, 1.02f, -0.15f,
                  0.34f, 0.22f, 0.50f, det, s, 0.8f);
            }
            for (int i = 0; i < 4; i++)
                CN(t, "Crista" + i, 0f, 1.12f - i * 0.08f, 0.55f - i * 0.48f,
                   0.15f, 0.52f - i * 0.06f, det, s, 7, 0.9f)
                    .transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            OlhosMonstro(t, 0f, 0.98f, 1.34f, 0.24f, Color.white, s, 0.13f);
            return 1.70f;
        }

        static float MonstroSerpente(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            // Rosca no chao e pescoco erguido com capuz.
            for (int i = 0; i < 7; i++)
            {
                float ang = i * Mathf.PI * 2f / 7f;
                P(t, "Rosca" + i, PrimitiveType.Sphere, Mathf.Cos(ang) * 0.72f,
                  0.30f, Mathf.Sin(ang) * 0.62f - 0.15f,
                  0.62f, 0.52f, 0.62f, i % 2 == 0 ? cor : Color.Lerp(cor, det, 0.35f), s);
            }
            for (int i = 0; i < 4; i++)
                P(t, "Pescoco" + i, PrimitiveType.Sphere, Mathf.Sin(i * 0.9f) * 0.14f,
                  0.62f + i * 0.42f, 0.28f + i * 0.10f,
                  0.62f - i * 0.05f, 0.55f, 0.58f - i * 0.04f,
                  i % 2 == 0 ? cor : Color.Lerp(cor, Color.white, 0.18f), s);
            P(t, "Capuz", PrimitiveType.Sphere, 0f, 2.05f, 0.28f,
              1.15f, 1.15f, 0.42f, Color.Lerp(cor, det, 0.30f), s, 0.3f);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.18f, 0.62f,
              0.62f, 0.54f, 0.78f, cor, s);
            P(t, "Mandibula", PrimitiveType.Cube, 0f, 1.92f, 0.82f,
              0.48f, 0.16f, 0.62f, Color.Lerp(cor, Color.white, 0.30f), s);
            for (int lado = -1; lado <= 1; lado += 2)
                CN(t, lado < 0 ? "PresaE" : "PresaD", 0.18f * lado, 1.86f, 1.02f,
                   0.06f, 0.34f, Color.white, s, 6)
                    .transform.localRotation = Quaternion.Euler(168f, 0f, 0f);
            PR(t, "Lingua", PrimitiveType.Cube, 0f, 1.98f, 1.28f,
               0.10f, 0.04f, 0.48f, new Color(0.90f, 0.25f, 0.35f), s,
               new Vector3(8f, 0f, 0f), 0.5f);
            CN(t, "Cauda", 0.85f, 0.28f, -0.75f, 0.20f, 1.05f, cor, s, 8)
                .transform.localRotation = Quaternion.Euler(-82f, 0f, -38f);
            P(t, "Chocalho", PrimitiveType.Sphere, 1.28f, 0.62f, -1.18f,
              0.34f, 0.42f, 0.34f, det, s, 0.5f);
            OlhosMonstro(t, 0f, 2.30f, 0.96f, 0.19f, det, s, 0.12f);
            return 2.75f;
        }

        static float MonstroVerme(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            for (int i = 0; i < 6; i++)
            {
                float raio = 0.62f + Mathf.Sin(i * 0.65f) * 0.16f;
                P(t, "Segmento" + i, PrimitiveType.Sphere,
                  Mathf.Sin(i * 0.8f) * 0.18f, raio * 0.82f, -1.15f + i * 0.46f,
                  raio * 1.55f, raio * 1.45f, raio * 1.35f,
                  i % 2 == 0 ? cor : Color.Lerp(cor, det, 0.40f), s);
            }
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 0.95f, 1.55f,
              1.05f, 1.00f, 0.85f, cor, s);
            // Boca redonda cheia de dentes.
            PR(t, "Boca", PrimitiveType.Cylinder, 0f, 0.92f, 1.98f,
               0.78f, 0.16f, 0.78f, Color.Lerp(cor, Color.black, 0.55f), s,
               new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI * 2f / 8f;
                CN(t, "Dente" + i, Mathf.Cos(ang) * 0.34f, 0.92f + Mathf.Sin(ang) * 0.34f,
                   2.08f, 0.07f, 0.30f, Color.white, s, 5)
                    .transform.localRotation = Quaternion.Euler(96f, 0f, 0f);
            }
            for (int i = 0; i < 4; i++)
                CN(t, "Espinho" + i, 0f, 1.32f - i * 0.10f, 0.75f - i * 0.58f,
                   0.13f, 0.48f, det, s, 7, 0.4f)
                    .transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            OlhosMonstro(t, 0f, 1.48f, 1.82f, 0.30f, det, s, 0.11f);
            return 1.85f;
        }

        static float MonstroPlanta(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "VasoTerra", PrimitiveType.Cylinder, 0f, 0.28f, 0f,
              1.35f, 0.55f, 1.35f, new Color(0.45f, 0.32f, 0.20f), s);
            for (int i = 0; i < 5; i++)
            {
                float ang = i * Mathf.PI * 2f / 5f;
                PR(t, "FolhaBase" + i, PrimitiveType.Cube, Mathf.Cos(ang) * 0.78f,
                   0.62f, Mathf.Sin(ang) * 0.78f, 0.55f, 0.08f, 0.95f, cor, s,
                   new Vector3(Mathf.Sin(ang) * 32f, -ang * 57.3f,
                               -Mathf.Cos(ang) * 32f));
            }
            PR(t, "Caule", PrimitiveType.Cylinder, 0f, 1.15f, 0.05f,
               0.34f, 1.15f, 0.34f, Color.Lerp(cor, Color.black, 0.18f), s,
               new Vector3(-8f, 0f, 0f));
            // Cabeca-boca em duas metades abertas.
            PR(t, "BocaCima", PrimitiveType.Sphere, 0f, 2.05f, 0.42f,
               1.05f, 0.62f, 1.15f, cor, s, new Vector3(-26f, 0f, 0f));
            PR(t, "BocaBaixo", PrimitiveType.Sphere, 0f, 1.62f, 0.48f,
               0.95f, 0.48f, 1.05f, Color.Lerp(cor, Color.black, 0.15f), s,
               new Vector3(20f, 0f, 0f));
            P(t, "BocaDentro", PrimitiveType.Sphere, 0f, 1.86f, 0.72f,
              0.78f, 0.52f, 0.72f, det, s, 0.45f);
            for (int i = -2; i <= 2; i++)
            {
                CN(t, "DenteCima" + (i + 2), i * 0.24f, 1.92f, 1.02f,
                   0.06f, 0.34f, Color.white, s, 5)
                    .transform.localRotation = Quaternion.Euler(172f, 0f, 0f);
                CN(t, "DenteBaixo" + (i + 2), i * 0.22f, 1.72f, 1.00f,
                   0.06f, 0.30f, Color.white, s, 5)
                    .transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            }
            for (int lado = -1; lado <= 1; lado += 2)
                PR(t, lado < 0 ? "FolhaBracoE" : "FolhaBracoD", PrimitiveType.Cube,
                   0.78f * lado, 1.25f, 0.15f, 0.85f, 0.08f, 0.55f, cor, s,
                   new Vector3(0f, 12f * lado, 30f * lado));
            OlhosMonstro(t, 0f, 2.28f, 0.78f, 0.26f, Color.white, s, 0.12f);
            return 2.55f;
        }

        static float MonstroPeixe(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            bool tubarao = def.modelo.Contains("Tubarao");
            P(t, "Corpo", PrimitiveType.Sphere, 0f, 1.05f, 0f,
              0.95f, 1.00f, 2.05f, cor, s, 0.15f);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 0.82f, 0.25f,
              0.72f, 0.68f, 1.55f, det, s);
            CN(t, "Focinho", 0f, 1.08f, 1.05f, 0.42f, 0.95f, cor, s, 10, 0.15f)
                .transform.localRotation = Quaternion.Euler(92f, 0f, 0f);
            if (!tubarao)
                CN(t, "Espada", 0f, 1.18f, 1.85f, 0.10f, 1.25f, det, s, 8, 0.7f)
                    .transform.localRotation = Quaternion.Euler(92f, 0f, 0f);
            P(t, "Boca", PrimitiveType.Cube, 0f, 0.82f, 1.28f,
              0.58f, 0.20f, 0.30f, Color.Lerp(cor, Color.black, 0.50f), s);
            for (int i = -2; i <= 2; i++)
                CN(t, "Dente" + (i + 2), i * 0.16f, 0.68f, 1.38f,
                   0.05f, 0.24f, Color.white, s, 5)
                    .transform.localRotation = Quaternion.Euler(176f, 0f, 0f);
            // Cauda em leque e nadadeiras.
            PR(t, "CaudaCima", PrimitiveType.Cube, 0f, 1.42f, -1.30f,
               0.10f, 0.95f, 0.70f, det, s, new Vector3(32f, 0f, 0f), 0.35f);
            PR(t, "CaudaBaixo", PrimitiveType.Cube, 0f, 0.72f, -1.30f,
               0.10f, 0.85f, 0.65f, det, s, new Vector3(-32f, 0f, 0f), 0.35f);
            CN(t, "Dorsal", 0f, 1.52f, -0.25f, 0.34f, 0.78f, det, s, 8, 0.4f)
                .transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            for (int lado = -1; lado <= 1; lado += 2)
                PR(t, lado < 0 ? "NadadeiraE" : "NadadeiraD", PrimitiveType.Cube,
                   0.72f * lado, 0.82f, 0.35f, 0.85f, 0.08f, 0.55f, det, s,
                   new Vector3(0f, 14f * lado, -28f * lado), 0.35f);
            if (tubarao)
            {
                // Cabeca de martelo: barra larga com olho nas pontas.
                PR(t, "Martelo", PrimitiveType.Cylinder, 0f, 1.28f, 1.05f,
                   0.34f, 0.85f, 0.34f, cor, s, new Vector3(0f, 0f, 90f));
                OlhosMonstro(t, 0f, 1.34f, 1.22f, 0.78f, Color.white, s, 0.13f);
            }
            else
                OlhosMonstro(t, 0f, 1.28f, 1.02f, 0.34f, Color.white, s, 0.14f);
            P(t, "Bolha", PrimitiveType.Sphere, 0.55f, 1.85f, 0.95f,
              0.26f, 0.26f, 0.26f, Color.Lerp(det, Color.white, 0.55f), s, 0.7f);
            P(t, "Bolha2", PrimitiveType.Sphere, 0.78f, 2.18f, 0.80f,
              0.18f, 0.18f, 0.18f, Color.Lerp(det, Color.white, 0.55f), s, 0.7f);
            return 2.15f;
        }

        static float MonstroAguaViva(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Cupula", PrimitiveType.Sphere, 0f, 1.85f, 0f,
              1.55f, 1.25f, 1.45f, cor, s, 0.65f);
            P(t, "CupulaDentro", PrimitiveType.Sphere, 0f, 1.72f, 0.28f,
              1.05f, 0.85f, 0.85f, Color.Lerp(cor, Color.white, 0.40f), s, 0.8f);
            P(t, "Saia", PrimitiveType.Cylinder, 0f, 1.38f, 0f,
              1.35f, 0.28f, 1.25f, Color.Lerp(cor, det, 0.35f), s, 0.7f);
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 0.30f;
                PR(t, "Tentaculo" + (i + 3), PrimitiveType.Cylinder, x, 0.78f,
                   Mathf.Abs(i) * -0.08f, 0.15f, 0.62f, 0.15f, cor, s,
                   new Vector3(6f * (i % 2), 0f, i * 7f), 0.65f);
                P(t, "TentaculoPonta" + (i + 3), PrimitiveType.Sphere,
                  x + i * 0.05f, 0.18f + (i % 2 == 0 ? 0.10f : 0f), 0f,
                  0.20f, 0.26f, 0.20f, det, s, 1.1f);
            }
            // Faiscas eletricas em volta da cupula.
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 1.65f;
                CN(t, "Faisca" + i, Mathf.Cos(ang) * 0.95f, 2.05f + (i % 2) * 0.35f,
                   Mathf.Sin(ang) * 0.80f, 0.09f, 0.48f, det, s, 5, 1.3f)
                    .transform.localRotation = Quaternion.Euler(
                        Mathf.Sin(ang) * 55f, 0f, -Mathf.Cos(ang) * 55f);
            }
            OlhosMonstro(t, 0f, 1.95f, 0.68f, 0.28f, Color.white, s, 0.15f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 1.66f, 0.72f,
              0.28f, 0.14f, 0.10f, Color.Lerp(cor, Color.black, 0.40f), s);
            return 2.55f;
        }

        static float MonstroPolvo(Transform t, MonstroDef def, float s, bool kraken)
        {
            Color cor = def.cor, det = def.detalhe;
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 1.72f, 0f,
              1.35f, 1.45f, 1.25f, cor, s, 0.18f);
            P(t, "Rosto", PrimitiveType.Sphere, 0f, 1.52f, 0.42f,
              0.92f, 0.95f, 0.62f, Color.Lerp(cor, Color.white, 0.35f), s);
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 0.34f;
                PR(t, "Tentaculo" + (i + 3), PrimitiveType.Cylinder, x, 0.62f,
                   0.18f - Mathf.Abs(i) * 0.10f, 0.30f, 0.62f, 0.30f, cor, s,
                   new Vector3(10f, 0f, i * 13f));
                P(t, "TentaculoPonta" + (i + 3), PrimitiveType.Sphere,
                  x + i * 0.13f, 0.14f, 0.38f - Mathf.Abs(i) * 0.08f,
                  0.34f, 0.24f, 0.38f, Color.Lerp(cor, det, 0.30f), s);
            }
            // Dois tentaculos erguidos nas laterais (ameacadores).
            for (int lado = -1; lado <= 1; lado += 2)
            {
                PR(t, lado < 0 ? "TentaculoAltoE" : "TentaculoAltoD",
                   PrimitiveType.Cylinder, 1.05f * lado, 1.05f, -0.15f,
                   0.32f, 0.85f, 0.32f, cor, s, new Vector3(0f, 0f, 34f * lado));
            }
            OlhosMonstro(t, 0f, 1.82f, 0.66f, 0.30f, Color.white, s, 0.17f);
            P(t, "Boca", PrimitiveType.Sphere, 0f, 1.38f, 0.78f,
              0.34f, 0.18f, 0.12f, Color.Lerp(cor, Color.black, 0.45f), s);
            P(t, "BochechaE", PrimitiveType.Sphere, -0.52f, 1.52f, 0.62f,
              0.24f, 0.16f, 0.12f, new Color(0.95f, 0.60f, 0.68f), s, 0.35f);
            P(t, "BochechaD", PrimitiveType.Sphere, 0.52f, 1.52f, 0.62f,
              0.24f, 0.16f, 0.12f, new Color(0.95f, 0.60f, 0.68f), s, 0.35f);
            if (kraken)
            {
                P(t, "ChapeuCapitao", PrimitiveType.Cylinder, 0f, 2.48f, 0f,
                  1.05f, 0.14f, 1.05f, det, s);
                P(t, "ChapeuTopo", PrimitiveType.Cylinder, 0f, 2.68f, 0f,
                  0.72f, 0.38f, 0.72f, det, s);
                P(t, "CaveiraChapeu", PrimitiveType.Sphere, 0f, 2.68f, 0.40f,
                  0.30f, 0.30f, 0.14f, Color.white, s, 0.4f);
                return 2.95f;
            }
            P(t, "Laco", PrimitiveType.Sphere, 0.42f, 2.42f, 0.25f,
              0.42f, 0.24f, 0.24f, det, s, 0.5f);
            return 2.60f;
        }

        static float MonstroSereia(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            Color pele = new Color(1.00f, 0.85f, 0.70f);
            // Cauda de peixe curvada apoiada no chao.
            for (int i = 0; i < 4; i++)
                P(t, "Cauda" + i, PrimitiveType.Sphere, Mathf.Sin(i * 0.85f) * 0.34f,
                  0.32f + i * 0.30f, -0.55f + i * 0.22f,
                  0.78f - i * 0.07f, 0.62f, 0.72f - i * 0.05f,
                  i % 2 == 0 ? cor : Color.Lerp(cor, det, 0.35f), s, 0.3f);
            PR(t, "NadadeiraCaudaE", PrimitiveType.Cube, -0.42f, 0.28f, -0.95f,
               0.75f, 0.08f, 0.55f, det, s, new Vector3(18f, 24f, 26f), 0.5f);
            PR(t, "NadadeiraCaudaD", PrimitiveType.Cube, 0.42f, 0.28f, -0.95f,
               0.75f, 0.08f, 0.55f, det, s, new Vector3(18f, -24f, -26f), 0.5f);
            P(t, "Tronco", PrimitiveType.Capsule, 0f, 1.72f, 0.18f,
              0.72f, 0.52f, 0.56f, pele, s);
            P(t, "TopoConcha", PrimitiveType.Sphere, 0f, 1.86f, 0.42f,
              0.62f, 0.42f, 0.30f, det, s, 0.5f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Braco" + nome, PrimitiveType.Cylinder, 0.52f * lado, 1.62f, 0.28f,
                   0.22f, 0.68f, 0.22f, pele, s, new Vector3(-20f, 0f, 26f * lado));
                P(t, "Mao" + nome, PrimitiveType.Sphere, 0.72f * lado, 1.32f, 0.46f,
                  0.24f, 0.24f, 0.24f, pele, s);
            }
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.42f, 0.22f,
              0.64f, 0.66f, 0.62f, pele, s);
            P(t, "Cabelo", PrimitiveType.Sphere, 0f, 2.56f, 0.02f,
              0.78f, 0.72f, 0.72f, det, s, 0.3f);
            PR(t, "CabeloLongo", PrimitiveType.Cube, 0f, 1.95f, -0.28f,
               0.72f, 1.15f, 0.16f, det, s, new Vector3(8f, 0f, 0f), 0.25f);
            P(t, "EstrelaCabelo", PrimitiveType.Sphere, 0.36f, 2.72f, 0.34f,
              0.26f, 0.26f, 0.14f, new Color(0.98f, 0.80f, 0.35f), s, 0.9f);
            OlhosMonstro(t, 0f, 2.48f, 0.52f, 0.17f,
                         new Color(0.16f, 0.30f, 0.42f), s, 0.12f);
            // Tridente dourado.
            PR(t, "TridenteCabo", PrimitiveType.Cylinder, 0.92f, 1.55f, 0.42f,
               0.09f, 1.05f, 0.09f, new Color(0.95f, 0.78f, 0.30f), s,
               new Vector3(0f, 0f, -8f), 0.6f);
            for (int i = -1; i <= 1; i++)
                CN(t, "TridentePonta" + (i + 1), 1.08f + i * 0.20f, 2.62f, 0.42f,
                   0.07f, 0.48f, new Color(0.95f, 0.78f, 0.30f), s, 6, 0.8f);
            return 3.05f;
        }

        static float MonstroCavaloMarinho(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            // Corpo em S: barriga para a frente, cauda enrolada atras.
            float[,] pontos = { { 0.30f, 0.55f }, { 0.48f, 1.05f }, { 0.30f, 1.55f },
                                { 0.42f, 2.00f } };
            for (int i = 0; i < 4; i++)
                P(t, "Corpo" + i, PrimitiveType.Sphere, 0f, pontos[i, 1], pontos[i, 0] - 0.35f,
                  0.78f - i * 0.06f, 0.72f, 0.78f - i * 0.06f,
                  i % 2 == 0 ? cor : Color.Lerp(cor, det, 0.30f), s, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 1.35f;
                P(t, "CaudaEnrolada" + i, PrimitiveType.Sphere,
                  Mathf.Cos(ang) * 0.34f, 0.30f + Mathf.Sin(ang) * 0.22f,
                  -0.72f - i * 0.10f, 0.42f - i * 0.05f, 0.40f - i * 0.04f,
                  0.42f - i * 0.05f, cor, s, 0.3f);
            }
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 2.32f, 0.28f,
              0.60f, 0.58f, 0.66f, cor, s, 0.3f);
            PR(t, "Focinho", PrimitiveType.Cylinder, 0f, 2.24f, 0.78f,
               0.26f, 0.42f, 0.26f, Color.Lerp(cor, det, 0.35f), s,
               new Vector3(90f, 0f, 0f));
            P(t, "Boca", PrimitiveType.Sphere, 0f, 2.24f, 1.22f,
              0.30f, 0.30f, 0.14f, det, s, 0.7f);
            CN(t, "Corneta", 0f, 2.62f, 0.10f, 0.18f, 0.52f, det, s, 7, 0.9f);
            for (int i = 0; i < 4; i++)
                CN(t, "EspinhoCostas" + i, 0f, 2.02f - i * 0.48f, -0.48f - (i % 2) * 0.12f,
                   0.13f, 0.48f, det, s, 7, 0.8f)
                    .transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            for (int lado = -1; lado <= 1; lado += 2)
                PR(t, lado < 0 ? "NadadeiraE" : "NadadeiraD", PrimitiveType.Cube,
                   0.58f * lado, 1.72f, -0.18f, 0.65f, 0.07f, 0.50f, det, s,
                   new Vector3(0f, 16f * lado, 34f * lado), 0.7f);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 1.28f, 0.42f,
              0.58f, 0.95f, 0.42f, Color.Lerp(cor, Color.white, 0.45f), s);
            OlhosMonstro(t, 0f, 2.42f, 0.58f, 0.20f, Color.white, s, 0.13f);
            P(t, "Raio", PrimitiveType.Sphere, 0.62f, 2.55f, 0.35f,
              0.22f, 0.30f, 0.14f, det, s, 1.3f);
            return 2.95f;
        }

        static float MonstroFoca(Transform t, MonstroDef def, float s)
        {
            Color cor = def.cor, det = def.detalhe;
            PR(t, "Corpo", PrimitiveType.Capsule, 0f, 0.78f, -0.15f,
               1.05f, 0.85f, 1.05f, cor, s, new Vector3(90f, 0f, 0f), 0.12f);
            P(t, "Barriga", PrimitiveType.Sphere, 0f, 0.62f, 0.28f,
              0.78f, 0.72f, 1.15f, Color.Lerp(cor, Color.white, 0.55f), s);
            P(t, "Cabeca", PrimitiveType.Sphere, 0f, 1.32f, 0.85f,
              0.78f, 0.72f, 0.72f, cor, s, 0.12f);
            P(t, "Focinho", PrimitiveType.Sphere, 0f, 1.18f, 1.28f,
              0.52f, 0.40f, 0.40f, Color.Lerp(cor, Color.white, 0.45f), s);
            P(t, "Nariz", PrimitiveType.Sphere, 0f, 1.32f, 1.52f,
              0.22f, 0.16f, 0.14f, new Color(0.25f, 0.20f, 0.28f), s);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                string nome = lado < 0 ? "E" : "D";
                PR(t, "Nadadeira" + nome, PrimitiveType.Cube, 0.72f * lado, 0.55f, 0.45f,
                   0.70f, 0.10f, 0.48f, Color.Lerp(cor, det, 0.35f), s,
                   new Vector3(0f, 14f * lado, -24f * lado));
                PR(t, "Cauda" + nome, PrimitiveType.Cube, 0.36f * lado, 0.42f, -1.28f,
                   0.55f, 0.09f, 0.70f, Color.Lerp(cor, det, 0.35f), s,
                   new Vector3(16f, 22f * lado, 0f));
                P(t, "Bochecha" + nome, PrimitiveType.Sphere, 0.36f * lado, 1.18f, 1.22f,
                  0.22f, 0.16f, 0.12f, new Color(0.95f, 0.65f, 0.70f), s, 0.35f);
            }
            OlhosMonstro(t, 0f, 1.48f, 1.22f, 0.22f,
                         new Color(0.14f, 0.18f, 0.30f), s, 0.14f);
            // Bola magica equilibrada no nariz.
            P(t, "BolaMagica", PrimitiveType.Sphere, 0f, 1.92f, 1.42f,
              0.52f, 0.52f, 0.52f, det, s, 1.0f);
            P(t, "BolaFaixa", PrimitiveType.Cylinder, 0f, 1.92f, 1.42f,
               0.54f, 0.12f, 0.54f, Color.white, s, 0.6f);
            return 2.25f;
        }

        // ---------------- Pecas de cenario ----------------

        public static void Casa(Transform pai, Vector3 pos, float rotY, Color parede,
                                Color telhado, float escala)
        {
            var raiz = new GameObject("Casa");
            raiz.transform.SetParent(pai, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            // Provisiorio refeito 25/12 no estilo das casinhas
            // de modelo: base de pedra, vigas de madeira nos
            // cantos e na frente, duas janelas com moldura,
            // chamine de pedra. Nunca caixa lisa.
            Color madeira = new Color(0.40f, 0.26f, 0.16f);
            Color pedra = new Color(0.55f, 0.52f, 0.48f);
            Primitivo(PrimitiveType.Cube, t, "BasePedra",
                      new Vector3(0f, 0.18f, 0f) * escala,
                      new Vector3(2.85f, 0.36f, 2.45f) * escala, pedra);
            Primitivo(PrimitiveType.Cube, t, "Parede", new Vector3(0f, 1.28f, 0f) * escala,
                      new Vector3(2.6f, 2.2f, 2.2f) * escala, parede);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Primitivo(PrimitiveType.Cube, t, "VigaCanto",
                          new Vector3(1.28f * sx, 1.28f, 1.08f * sz) * escala,
                          new Vector3(0.18f, 2.24f, 0.18f) * escala, madeira);
            Primitivo(PrimitiveType.Cube, t, "VigaFrente",
                      new Vector3(0f, 2.30f, 1.10f) * escala,
                      new Vector3(2.66f, 0.20f, 0.14f) * escala, madeira);
            Cone(t, "Telhado", new Vector3(0f, 2.38f, 0f) * escala, 2.15f * escala, 1.5f * escala, telhado, 4)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Primitivo(PrimitiveType.Cube, t, "Chamine",
                      new Vector3(0.85f, 3.45f, -0.45f) * escala,
                      new Vector3(0.42f, 1.05f, 0.42f) * escala, pedra);
            Primitivo(PrimitiveType.Cube, t, "PortaMoldura",
                      new Vector3(0f, 1.02f, 1.10f) * escala,
                      new Vector3(0.84f, 1.72f, 0.10f) * escala, madeira);
            Primitivo(PrimitiveType.Cube, t, "Porta", new Vector3(0f, 0.98f, 1.14f) * escala,
                      new Vector3(0.65f, 1.58f, 0.08f) * escala,
                      new Color(0.52f, 0.34f, 0.20f));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Primitivo(PrimitiveType.Cube, t, "JanelaMoldura",
                          new Vector3(0.82f * lado, 1.55f, 1.10f) * escala,
                          new Vector3(0.68f, 0.68f, 0.10f) * escala, madeira);
                Primitivo(PrimitiveType.Cube, t, "Janela",
                          new Vector3(0.82f * lado, 1.55f, 1.14f) * escala,
                          new Vector3(0.52f, 0.52f, 0.08f) * escala,
                          new Color(1.00f, 0.90f, 0.55f), 0.55f);
            }
        }

        public static void Torre(Transform pai, Vector3 pos, Color parede, Color telhado,
                                 float altura, float raio)
        {
            Primitivo(PrimitiveType.Cylinder, pai, "Torre", pos + new Vector3(0f, altura * 0.5f, 0f),
                      new Vector3(raio * 2f, altura, raio * 2f), parede);
            Cone(pai, "TelhadoTorre", pos + new Vector3(0f, altura, 0f), raio * 1.35f, altura * 0.42f, telhado, 12);
            Primitivo(PrimitiveType.Cube, pai, "JanelaTorre", pos + new Vector3(0f, altura * 0.72f, raio * 0.98f),
                      new Vector3(raio * 0.45f, altura * 0.16f, 0.08f), new Color(1.00f, 0.90f, 0.55f), 0.6f);
        }

        public static void Castelo(Transform pai, Vector3 pos, float rotY, Color parede,
                                   Color telhado, float escala)
        {
            var raiz = new GameObject("Castelo");
            raiz.transform.SetParent(pai, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            Primitivo(PrimitiveType.Cube, t, "Muralha", new Vector3(0f, 1.6f, 0f) * escala,
                      new Vector3(7.5f, 3.2f, 5.5f) * escala, parede);
            Primitivo(PrimitiveType.Cube, t, "PortaoCastelo", new Vector3(0f, 1.15f, 2.78f) * escala,
                      new Vector3(1.7f, 2.3f, 0.12f) * escala, new Color(0.25f, 0.18f, 0.14f));
            Torre(t, new Vector3(-3.6f, 0f, 2.4f) * escala, parede, telhado, 5.2f * escala, 1.05f * escala);
            Torre(t, new Vector3(3.6f, 0f, 2.4f) * escala, parede, telhado, 5.2f * escala, 1.05f * escala);
            Torre(t, new Vector3(-3.6f, 0f, -2.4f) * escala, parede, telhado, 4.4f * escala, 0.95f * escala);
            Torre(t, new Vector3(3.6f, 0f, -2.4f) * escala, parede, telhado, 4.4f * escala, 0.95f * escala);
            Torre(t, new Vector3(0f, 0f, -0.6f) * escala, parede, telhado, 7.2f * escala, 1.45f * escala);
        }

        public static void Arvore(Transform pai, Vector3 pos, float escala, Color folha,
                                  bool pinheiro)
        {
            Color tronco = new Color(0.42f, 0.30f, 0.20f);
            Primitivo(PrimitiveType.Cylinder, pai, "Tronco", pos + new Vector3(0f, 0.8f, 0f) * escala,
                      new Vector3(0.32f, 1.6f, 0.32f) * escala, tronco);
            if (pinheiro)
            {
                Cone(pai, "Copa1", pos + new Vector3(0f, 1.3f, 0f) * escala, 1.15f * escala, 2.0f * escala, folha, 10);
                Cone(pai, "Copa2", pos + new Vector3(0f, 2.5f, 0f) * escala, 0.85f * escala, 1.7f * escala, folha, 10);
                Cone(pai, "Copa3", pos + new Vector3(0f, 3.6f, 0f) * escala, 0.55f * escala, 1.4f * escala, folha, 10);
            }
            else
            {
                Primitivo(PrimitiveType.Sphere, pai, "Copa", pos + new Vector3(0f, 2.5f, 0f) * escala,
                          new Vector3(2.3f, 2.0f, 2.3f) * escala, folha);
                Primitivo(PrimitiveType.Sphere, pai, "Copa2", pos + new Vector3(0.7f, 3.1f, 0.3f) * escala,
                          new Vector3(1.5f, 1.3f, 1.5f) * escala, folha);
            }
        }

        public static void Pedra(Transform pai, Vector3 pos, float escala, Color cor)
        {
            // Giro deterministico pela posicao (nada de Random do
            // Unity: o mapa tem que nascer igual a cada Play).
            float giro = Mathf.Repeat(pos.x * 37.7f + pos.z * 91.3f, 360f);
            Primitivo(PrimitiveType.Sphere, pai, "Pedra", pos + new Vector3(0f, escala * 0.35f, 0f),
                      new Vector3(escala * 1.4f, escala * 0.9f, escala * 1.1f), cor,
                      0f, new Vector3(0f, giro, 0f));
        }
    }
}
