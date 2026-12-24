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
            shaderBase = null;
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
            Material m;
            if (CacheMaterialInterface.TryGetValue(nome, out m) && m != null)
                return m;
            Texture2D tex = TexturaInterface(nome);
            if (tex == null) return null;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find(
                "Universal Render Pipeline/Particles/Unlit");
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
            string chave = cor.r.ToString("F3") + "," + cor.g.ToString("F3") + "," +
                           cor.b.ToString("F3") + "," + emissivo.ToString("F2");
            Material m;
            if (CacheMateriais.TryGetValue(chave, out m) && m != null) return m;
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
            CacheMateriais[chave] = m;
            return m;
        }

        public static GameObject Primitivo(PrimitiveType tipo, Transform pai, string nome,
                                           Vector3 pos, Vector3 escala, Color cor,
                                           float emissivo = 0f)
        {
            return Primitivo(tipo, pai, nome, pos, escala, cor, emissivo, Vector3.zero);
        }

        // projetarSombra=false p/ peca plana rente ao chao (estrada,
        // juncao, topo de casa): sombra dela nao se ve e so custa
        // no mapa de sombras (Xbox). Receber sombra continua.
        public static GameObject Primitivo(PrimitiveType tipo, Transform pai, string nome,
                                           Vector3 pos, Vector3 escala, Color cor,
                                           float emissivo, Vector3 rotEuler,
                                           bool projetarSombra = true)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.transform.localRotation = Quaternion.Euler(rotEuler);
            Renderer r = go.GetComponent<Renderer>();
            Material mat = Mat(cor, emissivo);
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (r != null && !projetarSombra)
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            return go;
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
            string chave = "tex:" + chaveTextura + ":" +
                escalaUV.x.ToString("F1") + "x" + escalaUV.y.ToString("F1") + ":" +
                tint.r.ToString("F2") + "," + tint.g.ToString("F2") + "," +
                tint.b.ToString("F2") + ":" + emissivo.ToString("F2") + ":" +
                (chaveEmissivo ?? "-") + ":" + brilho.ToString("F2");
            Material m;
            if (CacheMateriais.TryGetValue(chave, out m) && m != null) return m;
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
            CacheMateriais[chave] = m;
            return m;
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
            Vector2 escalaUV = new Vector2(escala.x / tileMetros,
                                           escala.z / tileMetros);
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
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.transform.localRotation = Quaternion.Euler(rotEuler);
            Renderer r = go.GetComponent<Renderer>();
            Material mat = MatTextura(chaveTextura, escalaUV, tint, emissivo,
                                      chaveEmissivo, brilho);
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (r != null && !projetarSombra)
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            return go;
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

        // Tenta instanciar FBX de Resources; normaliza altura/origem.
        // Retorna null se nao houver modelo (ai entra o provisorio).
        public static GameObject TentarModelo(string caminhoResources, float alturaAlvo, string nome)
        {
            GameObject prefab = Resources.Load<GameObject>(caminhoResources);
            if (prefab == null) return null;

            GameObject raiz = new GameObject(nome);
            GameObject instancia = Object.Instantiate(prefab);
            instancia.name = nome + "_FBX";
            instancia.transform.SetParent(raiz.transform, false);
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = Quaternion.Euler(0f, RotacaoModeloY, 0f);
            instancia.transform.localScale = Vector3.one;

            Renderer[] renderers = instancia.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Object.Destroy(raiz);
                return null;
            }
            Bounds limites = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) limites.Encapsulate(renderers[i].bounds);
            if (limites.size.y > 0.01f)
            {
                float fator = alturaAlvo / limites.size.y;
                instancia.transform.localScale = Vector3.one * fator;
            }
            // Recalcula e apoia no chao, centralizado em X/Z.
            renderers = instancia.GetComponentsInChildren<Renderer>();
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

        // ---------------- Herois (provisorios) ----------------

        // Herois chibi da referencia do Edlu (Lote 2): cabeca grande,
        // cores vivas. Pai: cavaleiro de capa vermelha, espada e escudo
        // com coracao. Mae: arqueira de tranca, arco e cajado de estrela.
        public static GameObject CriarHeroi(int heroi)
        {
            return CriarHeroi(heroi,
                new Color(0.88f, 0.92f, 0.98f), new Color(0.55f, 0.38f, 0.22f),
                heroi == 0 ? new Color(0.85f, 0.18f, 0.20f)
                           : new Color(0.30f, 0.65f, 0.38f),
                new Color(1.00f, 0.85f, 0.25f));
        }

        // Lote 3: cores das pecas equipadas na Bolsa tingem espada,
        // escudo, capa/roupa e cajado do provisorio.
        public static GameObject CriarHeroi(int heroi, Color corArma,
            Color corEscudo, Color corRoupa, Color corCajado)
        {
            string arquivo = heroi == 0 ? "Heroi_Pai" : "Heroi_Mae";
            GameObject modelo = TentarModelo("Modelos3D/Herois/" + arquivo, 2.6f, arquivo);
            if (modelo != null) return modelo;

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
                Primitivo(PrimitiveType.Cube, t, "Cinto", new Vector3(0f, 0.68f, 0f), new Vector3(0.84f, 0.16f, 0.54f), new Color(0.45f, 0.30f, 0.16f));
                Primitivo(PrimitiveType.Cube, t, "Emblema", new Vector3(0f, 1.08f, 0.28f), new Vector3(0.30f, 0.34f, 0.06f), corRoupa, 0.25f);
                Primitivo(PrimitiveType.Cube, t, "Capa", new Vector3(0f, 0.95f, -0.34f), new Vector3(0.86f, 1.25f, 0.10f), corRoupa, 0f, new Vector3(8f, 0f, 0f));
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
                // Espada grande na mao direita, apontando para cima/frente
                Primitivo(PrimitiveType.Cube, t, "Espada", new Vector3(0.74f, 1.28f, 0.30f), new Vector3(0.11f, 1.35f, 0.26f), Color.Lerp(new Color(0.88f, 0.92f, 0.98f), corArma, 0.55f), 0.35f, new Vector3(0f, 0f, -14f));
                Primitivo(PrimitiveType.Cube, t, "Guarda", new Vector3(0.60f, 0.66f, 0.30f), new Vector3(0.34f, 0.09f, 0.26f), new Color(0.92f, 0.75f, 0.30f));
                // Escudo de madeira com coracao prateado
                Primitivo(PrimitiveType.Cylinder, t, "Escudo", new Vector3(-0.78f, 1.00f, 0.22f), new Vector3(0.88f, 0.06f, 0.88f), corEscudo, 0.20f, new Vector3(90f, 0f, 0f));
                Primitivo(PrimitiveType.Sphere, t, "Coracao", new Vector3(-0.78f, 1.06f, 0.32f), new Vector3(0.34f, 0.34f, 0.16f), prata, 0.35f);
                Cone(t, "CoracaoPonta", new Vector3(-0.78f, 0.98f, 0.32f), 0.15f, 0.34f, prata, 10)
                    .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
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
                // Capa verde atras
                Primitivo(PrimitiveType.Cube, t, "Capa", new Vector3(0f, 0.92f, -0.36f), new Vector3(0.80f, 1.20f, 0.10f), Color.Lerp(corRoupa, Color.black, 0.25f), 0f, new Vector3(8f, 0f, 0f));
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
                // Cajado com estrela brilhante
                Primitivo(PrimitiveType.Cylinder, t, "Cajado", new Vector3(0.66f, 1.05f, 0.18f), new Vector3(0.11f, 0.95f, 0.11f), marrom, 0f, new Vector3(0f, 0f, -8f));
                Color estrela = corCajado;
                Primitivo(PrimitiveType.Sphere, t, "Estrela", new Vector3(0.80f, 2.02f, 0.18f), new Vector3(0.34f, 0.34f, 0.34f), estrela, 0.9f);
                Primitivo(PrimitiveType.Cube, t, "EstrelaH", new Vector3(0.80f, 2.02f, 0.18f), new Vector3(0.62f, 0.14f, 0.14f), estrela, 0.9f);
                Primitivo(PrimitiveType.Cube, t, "EstrelaV", new Vector3(0.80f, 2.02f, 0.18f), new Vector3(0.14f, 0.62f, 0.14f), estrela, 0.9f);
                // Arco nas costas (arqueira)
                Primitivo(PrimitiveType.Cylinder, t, "ArcoE", new Vector3(-0.30f, 1.25f, -0.34f), new Vector3(0.08f, 0.65f, 0.08f), Color.Lerp(marrom, corArma, 0.5f), 0.2f, new Vector3(0f, 0f, 24f));
                Primitivo(PrimitiveType.Cylinder, t, "ArcoD", new Vector3(-0.02f, 1.25f, -0.34f), new Vector3(0.08f, 0.65f, 0.08f), Color.Lerp(marrom, corArma, 0.5f), 0.2f, new Vector3(0f, 0f, -24f));
            }
            return raiz;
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

        public static GameObject CriarMonstro(MonstroDef def, bool chefeOuElite)
        {
            string pasta = chefeOuElite ? "Modelos3D/Chefes/" : "Modelos3D/Monstros/";
            float altura = (chefeOuElite ? 4.4f : 2.5f) * def.escala;
            GameObject modelo = TentarModelo(pasta + def.modelo, altura, def.modelo);
            if (modelo != null) return modelo;

            var raiz = new GameObject(def.modelo + "_Provisorio");
            Transform t = raiz.transform;
            float s = chefeOuElite ? 2.1f : 1.3f;
            Color cor = def.cor;
            Color det = def.detalhe;

            switch (def.forma)
            {
                case 1: // quadrupede
                    Primitivo(PrimitiveType.Capsule, t, "Corpo", new Vector3(0f, 0.75f, 0f) * s, new Vector3(0.75f, 0.85f, 0.75f) * s, cor, 0f, new Vector3(90f, 0f, 0f));
                    Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 0.95f, 0.85f) * s, new Vector3(0.55f, 0.50f, 0.60f) * s, cor);
                    Primitivo(PrimitiveType.Cube, t, "Focinho", new Vector3(0f, 0.82f, 1.22f) * s, new Vector3(0.32f, 0.26f, 0.35f) * s, det);
                    Cone(t, "OrelhaE", new Vector3(-0.20f, 1.18f, 0.75f) * s, 0.11f * s, 0.32f * s, det, 8);
                    Cone(t, "OrelhaD", new Vector3(0.20f, 1.18f, 0.75f) * s, 0.11f * s, 0.32f * s, det, 8);
                    for (int i = 0; i < 4; i++)
                    {
                        float px = (i % 2 == 0 ? -0.28f : 0.28f) * s;
                        float pz = (i < 2 ? 0.45f : -0.45f) * s;
                        Primitivo(PrimitiveType.Cylinder, t, "Pata" + i, new Vector3(px, 0.32f * s, pz), new Vector3(0.20f, 0.65f, 0.20f) * s, cor);
                    }
                    Primitivo(PrimitiveType.Cylinder, t, "Cauda", new Vector3(0f, 0.85f, -0.85f) * s, new Vector3(0.12f, 0.70f, 0.12f) * s, det, 0f, new Vector3(55f, 0f, 0f));
                    Olhos(t, new Vector3(0f, 1.02f, 1.13f) * s, 0.16f * s, det);
                    break;
                case 2: // voador
                    Primitivo(PrimitiveType.Sphere, t, "Corpo", new Vector3(0f, 1.05f, 0f) * s, new Vector3(0.65f, 0.75f, 0.85f) * s, cor);
                    Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 1.45f, 0.42f) * s, new Vector3(0.45f, 0.45f, 0.45f) * s, cor);
                    Cone(t, "Bico", new Vector3(0f, 1.38f, 0.72f) * s, 0.12f * s, 0.35f * s, det, 8).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Primitivo(PrimitiveType.Cube, t, "AsaE", new Vector3(-0.85f, 1.30f, -0.05f) * s, new Vector3(1.25f, 0.06f, 0.65f) * s, det, 0f, new Vector3(0f, 0f, 22f));
                    Primitivo(PrimitiveType.Cube, t, "AsaD", new Vector3(0.85f, 1.30f, -0.05f) * s, new Vector3(1.25f, 0.06f, 0.65f) * s, det, 0f, new Vector3(0f, 0f, -22f));
                    Primitivo(PrimitiveType.Cube, t, "Cauda", new Vector3(0f, 0.95f, -0.65f) * s, new Vector3(0.45f, 0.06f, 0.55f) * s, det, 0f, new Vector3(-18f, 0f, 0f));
                    Olhos(t, new Vector3(0f, 1.52f, 0.63f) * s, 0.14f * s, det);
                    break;
                case 3: // serpente
                    for (int i = 0; i < 6; i++)
                    {
                        float pz = (-0.95f + i * 0.34f) * s;
                        float px = Mathf.Sin(i * 1.1f) * 0.28f * s;
                        float raio = (0.30f + i * 0.045f) * s;
                        Primitivo(PrimitiveType.Sphere, t, "Segmento" + i,
                                  new Vector3(px, raio * 0.75f, pz),
                                  new Vector3(raio * 2f, raio * 1.6f, raio * 2f),
                                  i % 2 == 0 ? cor : det);
                    }
                    Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 0.85f, 1.05f) * s, new Vector3(0.58f, 0.50f, 0.68f) * s, cor);
                    Primitivo(PrimitiveType.Cube, t, "Lingua", new Vector3(0f, 0.78f, 1.48f) * s, new Vector3(0.08f, 0.04f, 0.30f) * s, new Color(0.90f, 0.25f, 0.30f));
                    Olhos(t, new Vector3(0f, 0.95f, 1.36f) * s, 0.17f * s, det);
                    break;
                case 4: // golem
                    Primitivo(PrimitiveType.Cylinder, t, "PernaE", new Vector3(-0.30f, 0.35f, 0f) * s, new Vector3(0.38f, 0.7f, 0.38f) * s, cor);
                    Primitivo(PrimitiveType.Cylinder, t, "PernaD", new Vector3(0.30f, 0.35f, 0f) * s, new Vector3(0.38f, 0.7f, 0.38f) * s, cor);
                    Primitivo(PrimitiveType.Cube, t, "Tronco", new Vector3(0f, 1.15f, 0f) * s, new Vector3(1.15f, 1.0f, 0.75f) * s, cor);
                    Primitivo(PrimitiveType.Sphere, t, "OmbroE", new Vector3(-0.72f, 1.55f, 0f) * s, new Vector3(0.55f, 0.55f, 0.55f) * s, det);
                    Primitivo(PrimitiveType.Sphere, t, "OmbroD", new Vector3(0.72f, 1.55f, 0f) * s, new Vector3(0.55f, 0.55f, 0.55f) * s, det);
                    Primitivo(PrimitiveType.Cylinder, t, "BracoE", new Vector3(-0.80f, 0.95f, 0f) * s, new Vector3(0.34f, 1.15f, 0.34f) * s, cor, 0f, new Vector3(0f, 0f, 8f));
                    Primitivo(PrimitiveType.Cylinder, t, "BracoD", new Vector3(0.80f, 0.95f, 0f) * s, new Vector3(0.34f, 1.15f, 0.34f) * s, cor, 0f, new Vector3(0f, 0f, -8f));
                    Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 1.85f, 0f) * s, new Vector3(0.50f, 0.48f, 0.50f) * s, cor);
                    Primitivo(PrimitiveType.Sphere, t, "Nucleo", new Vector3(0f, 1.20f, 0.40f) * s, new Vector3(0.34f, 0.34f, 0.18f) * s, det, 1.0f);
                    Olhos(t, new Vector3(0f, 1.90f, 0.24f) * s, 0.13f * s, det);
                    break;
                case 5: // aquatico
                    Primitivo(PrimitiveType.Sphere, t, "Corpo", new Vector3(0f, 0.80f, 0f) * s, new Vector3(0.95f, 0.80f, 1.45f) * s, cor);
                    Cone(t, "Cauda", new Vector3(0f, 0.75f, -1.05f) * s, 0.42f * s, 0.85f * s, det, 10).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    Primitivo(PrimitiveType.Cube, t, "NadadeiraE", new Vector3(-0.62f, 0.70f, 0.15f) * s, new Vector3(0.65f, 0.06f, 0.40f) * s, det, 0f, new Vector3(0f, 0f, 25f));
                    Primitivo(PrimitiveType.Cube, t, "NadadeiraD", new Vector3(0.62f, 0.70f, 0.15f) * s, new Vector3(0.65f, 0.06f, 0.40f) * s, det, 0f, new Vector3(0f, 0f, -25f));
                    Cone(t, "Dorsal", new Vector3(0f, 1.18f, -0.15f) * s, 0.22f * s, 0.50f * s, det, 8);
                    Primitivo(PrimitiveType.Cube, t, "Boca", new Vector3(0f, 0.68f, 0.72f) * s, new Vector3(0.55f, 0.16f, 0.10f) * s, det);
                    Olhos(t, new Vector3(0f, 0.98f, 0.68f) * s, 0.24f * s, det);
                    break;
                default: // 0 humanoide
                    Primitivo(PrimitiveType.Cylinder, t, "PernaE", new Vector3(-0.18f, 0.38f, 0f) * s, new Vector3(0.24f, 0.75f, 0.24f) * s, cor);
                    Primitivo(PrimitiveType.Cylinder, t, "PernaD", new Vector3(0.18f, 0.38f, 0f) * s, new Vector3(0.24f, 0.75f, 0.24f) * s, cor);
                    Primitivo(PrimitiveType.Capsule, t, "Tronco", new Vector3(0f, 1.12f, 0f) * s, new Vector3(0.68f, 0.60f, 0.48f) * s, cor);
                    Primitivo(PrimitiveType.Cube, t, "Peitoral", new Vector3(0f, 1.22f, 0.24f) * s, new Vector3(0.52f, 0.55f, 0.10f) * s, det);
                    Primitivo(PrimitiveType.Cylinder, t, "BracoE", new Vector3(-0.47f, 1.10f, 0f) * s, new Vector3(0.20f, 0.75f, 0.20f) * s, cor, 0f, new Vector3(0f, 0f, 14f));
                    Primitivo(PrimitiveType.Cylinder, t, "BracoD", new Vector3(0.47f, 1.10f, 0f) * s, new Vector3(0.20f, 0.75f, 0.20f) * s, cor, 0f, new Vector3(0f, 0f, -14f));
                    Primitivo(PrimitiveType.Sphere, t, "Cabeca", new Vector3(0f, 1.74f, 0f) * s, new Vector3(0.48f, 0.52f, 0.48f) * s, cor);
                    Cone(t, "ChifreE", new Vector3(-0.20f, 1.95f, 0f) * s, 0.09f * s, 0.34f * s, det, 8).transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                    Cone(t, "ChifreD", new Vector3(0.20f, 1.95f, 0f) * s, 0.09f * s, 0.34f * s, det, 8).transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                    Olhos(t, new Vector3(0f, 1.78f, 0.23f) * s, 0.13f * s, det);
                    break;
            }
            AdicionarAcessorio(t, def, s);
            if (chefeOuElite)
            {
                // Coroa simples para destacar chefes/elites provisorios.
                Primitivo(PrimitiveType.Cylinder, t, "Coroa", new Vector3(0f, 2.22f, 0f) * s,
                          new Vector3(0.55f, 0.16f, 0.55f) * s, new Color(0.95f, 0.80f, 0.25f), 0.35f);
            }
            return raiz;
        }

        // Acessorio visual por monstro (diferencia os 10 de cada regiao
        // mesmo com a mesma forma base).
        static void AdicionarAcessorio(Transform t, MonstroDef def, float s)
        {
            float topo = (def.forma == 4 ? 2.15f : def.forma == 2 ? 1.75f :
                          def.forma == 3 ? 1.25f : def.forma == 5 ? 1.30f :
                          def.forma == 1 ? 1.30f : 2.05f) * s;
            Color det = def.detalhe;
            switch (def.acessorio)
            {
                case 1: // chifres
                    Cone(t, "ChifreAcessE", new Vector3(-0.34f * s, topo, 0f), 0.11f * s, 0.55f * s, det, 8)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    Cone(t, "ChifreAcessD", new Vector3(0.34f * s, topo, 0f), 0.11f * s, 0.55f * s, det, 8)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                    break;
                case 2: // crista
                    for (int i = 0; i < 3; i++)
                        Cone(t, "Crista" + i,
                             new Vector3(0f, topo - i * 0.10f * s, -0.12f * s - i * 0.30f * s),
                             0.15f * s, (0.55f - i * 0.10f) * s, det, 8);
                    break;
                case 3: // cristal nas costas
                    Cone(t, "CristalCostas", new Vector3(0f, topo - 0.55f * s, -0.38f * s),
                         0.21f * s, 0.95f * s, det, 6)
                        .transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                    Cone(t, "CristalCostas2", new Vector3(0.30f * s, topo - 0.70f * s, -0.42f * s),
                         0.14f * s, 0.62f * s, det, 6);
                    break;
                case 4: // chapeu
                    Primitivo(PrimitiveType.Cylinder, t, "ChapeuAba",
                              new Vector3(0f, topo - 0.06f * s, 0f),
                              new Vector3(0.95f, 0.05f, 0.95f) * s, det);
                    Primitivo(PrimitiveType.Cylinder, t, "ChapeuTopo",
                              new Vector3(0f, topo + 0.16f * s, 0f),
                              new Vector3(0.58f, 0.21f, 0.58f) * s, det);
                    break;
                case 5: // orelhas
                    Cone(t, "OrelhaAcessE", new Vector3(-0.36f * s, topo - 0.05f * s, 0f),
                         0.13f * s, 0.52f * s, def.cor, 8);
                    Cone(t, "OrelhaAcessD", new Vector3(0.36f * s, topo - 0.05f * s, 0f),
                         0.13f * s, 0.52f * s, def.cor, 8);
                    break;
                case 6: // tentaculos
                    for (int i = -2; i <= 2; i++)
                    {
                        Primitivo(PrimitiveType.Cylinder, t, "Tentaculo" + (i + 2),
                                  new Vector3(i * 0.34f * s, 0.42f * s, -0.15f * s),
                                  new Vector3(0.20f, 0.48f, 0.20f) * s, def.cor,
                                  0f, new Vector3(18f, 0f, i * 14f));
                        Primitivo(PrimitiveType.Sphere, t, "TentaculoPonta" + (i + 2),
                                  new Vector3(i * 0.46f * s, 0.05f * s, -0.30f * s),
                                  new Vector3(0.24f, 0.24f, 0.24f) * s, det);
                    }
                    break;
                case 7: // cauda longa com ponta
                    Primitivo(PrimitiveType.Cylinder, t, "CaudaLonga",
                              new Vector3(0f, 1.05f * s, -1.05f * s),
                              new Vector3(0.20f, 0.68f, 0.20f) * s, def.cor,
                              0f, new Vector3(58f, 0f, 0f));
                    Cone(t, "CaudaPonta", new Vector3(0f, 1.55f * s, -1.55f * s),
                         0.15f * s, 0.55f * s, det, 8);
                    break;
                case 8: // asas pequenas
                    Primitivo(PrimitiveType.Cube, t, "AsaPequenaE",
                              new Vector3(-0.72f * s, 1.55f * s, -0.30f * s),
                              new Vector3(0.85f, 0.08f, 0.55f) * s, det,
                              0f, new Vector3(0f, 0f, 26f));
                    Primitivo(PrimitiveType.Cube, t, "AsaPequenaD",
                              new Vector3(0.72f * s, 1.55f * s, -0.30f * s),
                              new Vector3(0.85f, 0.08f, 0.55f) * s, det,
                              0f, new Vector3(0f, 0f, -26f));
                    break;
            }
        }

        static void Olhos(Transform pai, Vector3 centro, float distancia, Color cor)
        {
            Primitivo(PrimitiveType.Sphere, pai, "OlhoE",
                      centro + new Vector3(-distancia, 0f, 0f),
                      Vector3.one * 0.11f, cor, 1.2f);
            Primitivo(PrimitiveType.Sphere, pai, "OlhoD",
                      centro + new Vector3(distancia, 0f, 0f),
                      Vector3.one * 0.11f, cor, 1.2f);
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
            Primitivo(PrimitiveType.Cube, t, "Parede", new Vector3(0f, 1.1f, 0f) * escala,
                      new Vector3(2.6f, 2.2f, 2.2f) * escala, parede);
            Cone(t, "Telhado", new Vector3(0f, 2.2f, 0f) * escala, 2.05f * escala, 1.5f * escala, telhado, 4)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Primitivo(PrimitiveType.Cube, t, "Porta", new Vector3(0f, 0.75f, 1.12f) * escala,
                      new Vector3(0.65f, 1.5f, 0.08f) * escala, new Color(0.40f, 0.26f, 0.16f));
            Primitivo(PrimitiveType.Cube, t, "Janela", new Vector3(0.75f, 1.35f, 1.12f) * escala,
                      new Vector3(0.55f, 0.55f, 0.08f) * escala, new Color(1.00f, 0.90f, 0.55f), 0.55f);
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
