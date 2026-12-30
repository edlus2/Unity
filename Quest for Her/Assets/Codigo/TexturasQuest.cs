using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Lote 7: primeiro tenta a textura PINTADA do kit
    // (Resources/Texturas/<Arquivo>.png, zip QuestForHer_Texturas.zip
    // extraido dentro de "Quest for Her"); sem o kit, cai na geracao
    // por codigo abaixo (melhorada: mais variacao, manchas e detalhe,
    // nada de verde liso). Licao do Orbit: imagem original direto no
    // material tileada, nunca recriar pixels via Blit/ReadPixels.
    // As chaves de Obter() sao as mesmas do Lote 4; o mapa abaixo so
    // traduz chave -> nome do arquivo, quem chama nao muda.
    // Lote 4: texturas de chao geradas por codigo (sem binario externo).
    // Cada textura e ruido de valor periodico (a rede de pontos faz
    // wrap no periodo), entao repete em Repeat sem emenda visivel.
    // Cache estatico com a mesma protecao anti-magenta dos materiais:
    // LimparCaches a cada Play (chamado por ModelosQuest.LimparCaches,
    // que o bootstrap ja chama) e deteccao de textura destruida
    // (== null do Unity) recriando na hora.
    // Tamanhos prudentes p/ Xbox: 512 nos terrenos, 256 em caminho/
    // ponte/praca/emissivos. Nada de Blit/ReadPixels: pixels nascem
    // em Color[] e vao direto p/ Texture2D sRGB com mipmaps.
    // Lote 8: fallback com mais contraste por bioma (mancha,
    // crista de duna, rachadura, espuma, centro gasto e borda
    // escura no caminho) p/ o mapa ler bem mesmo sem o kit
    // extraido -- com o kit, quem manda e o PNG pintado.
    // Lote 10: fallback espelha a paleta nova do kit (chao mais
    // saturado/escuro nas sombras, estrada de terra marrom cheia
    // com sulco forte e centro sem lavar, agua/gelo/areia com
    // mais contraste) p/ nao regredir sem o zip extraido.
    // Lote 13 (foto-alvo do Edlu): fallback acompanha o kit --
    // grama do vilarejo amarelada de sol e menos verde-limao,
    // estrada de terra bege arenosa com meio-fio de pedra cinza
    // segmentado nas laterais (sem faixa branca: pedra com
    // junta escura) e sulco de roda fraco; estrada de pedra
    // ganha o mesmo meio-fio mais fundo.
    // Lote 12: fallback acompanha o kit regerado -- manchas
    // grandes de sol/sombra, placas (celulas periodicas) em
    // basalto/gelo/sombras/pedra/calcamento com lava/roxo so em
    // parte das juntas, detalhe agrupado (flor/pedrinha em
    // grupinho, nao confete), duna modulada, agua mais funda e
    // sulco de roda ondulado na estrada de terra. Sem o zip ja
    // fica melhor que o Lote 10; com o zip, quem manda e o PNG.
    // Lote 15 (ilhas flutuantes): chave nova camadas_ilha --
    // lateral de terra/rocha em camadas horizontais como a foto
    // de referencia do Edlu, em tons quentes neutros p/ o tint
    // de cada bioma colorir (neve/gelo azulado, areia, basalto
    // escuro com lava, roxo das Sombras). Kit futuro pode
    // pintar Ilha_Camadas.png e ela assume sem mudar codigo.
    // ------------------------------------------------------------------
    public static class TexturasQuest
    {
        static readonly Dictionary<string, Texture2D> Cache =
            new Dictionary<string, Texture2D>();
        // Chaves cuja textura nasceu por codigo (new Texture2D):
        // so essas podem ser destruidas no LimparCaches; textura
        // do kit/Futuro/FREE e asset de Resources e nao se destroi.
        static readonly HashSet<string> ChavesGeradas =
            new HashSet<string>();

        // Lote 11: contadores p/ o log de desempenho e anisotropia
        // ajustavel pela qualidade grafica (Baixa 2 / Media 4 /
        // Alta 8). A anisotropia NAO volta p/ 8 no LimparCaches:
        // e preferencia, nao objeto; assim a textura do proximo
        // Play ja nasce no nivel escolhido e DefinirAnisotropia
        // tambem corrige as que ja estao em cache.
        static int texturasDoKit;
        static int texturasGeradas;
        static int texturasReutilizadas;
        static int anisotropia = 8;

        public static int TexturasEmCache { get { return Cache.Count; } }
        public static int Anisotropia { get { return anisotropia; } }

        public static void DefinirAnisotropia(int nivel)
        {
            anisotropia = Mathf.Clamp(nivel, 1, 8);
            foreach (Texture2D tex in Cache.Values)
                if (tex != null) tex.anisoLevel = anisotropia;
        }

        public static string ResumoDesempenho()
        {
            return "texturas " + (texturasDoKit + texturasGeradas) +
                " criadas (" + texturasDoKit + " do kit, " +
                texturasGeradas + " geradas) / " +
                texturasReutilizadas + " reutilizadas (cache " +
                Cache.Count + ", aniso " + anisotropia + ")";
        }

        public static void LimparCaches()
        {
            // Libera as geradas (senao cada recarga de cena orfa
            // ~14 MiB e gera outra copia por cima); as do kit
            // ficam, sao assets.
            foreach (string chave in ChavesGeradas)
            {
                Texture2D tex;
                if (Cache.TryGetValue(chave, out tex) && tex != null)
                    Object.Destroy(tex);
            }
            ChavesGeradas.Clear();
            Cache.Clear();
            texturasDoKit = 0;
            texturasGeradas = 0;
            texturasReutilizadas = 0;
        }

        // Chave atual -> arquivo do kit (sem extensao, como o Load pede).
        static readonly Dictionary<string, string> ArquivoDaChave =
            new Dictionary<string, string>
            {
                { "grama_vila", "Chao_Vilarejo" },
                { "grama_floresta", "Chao_Floresta" },
                { "areia_deserto", "Chao_Deserto" },
                { "areia_clara", "Chao_Ilhas" },
                { "rocha_vulcao", "Chao_Vulcao" },
                { "lava_emissivo", "Lava_Emissivo" },
                { "neve_gelo", "Chao_Gelo" },
                { "agua", "Agua_Rio" },
                { "sombras", "Chao_Sombras" },
                { "sombras_emissivo", "Sombras_Emissivo" },
                { "terra_caminho", "Estrada_Terra" },
                { "pedra_caminho", "Estrada_Pedra" },
                { "madeira_ponte", "Madeira_Ponte" },
                { "calcamento", "Calcamento_Praca" },
                { "camadas_ilha", "Ilha_Camadas" },
            };

        public static Texture2D Obter(string chave)
        {
            if (string.IsNullOrEmpty(chave)) chave = "grama_vila";
            // Chave desconhecida cai na grama compartilhada, em
            // vez de gerar/cachear uma textura nova por erro de
            // digitacao.
            if (!ArquivoDaChave.ContainsKey(chave))
            {
                Debug.LogError("[Quest for Her] Textura " +
                    "desconhecida: " + chave + " (usando grama_vila)");
                chave = "grama_vila";
            }
            Texture2D tex;
            // tex destruida (troca de cena/Play) compara == null no
            // Unity: recria/recarrega na hora, sem magenta.
            if (Cache.TryGetValue(chave, out tex) && tex != null)
            {
                texturasReutilizadas++;
                return tex;
            }
            tex = CarregarDoKit(chave);
            if (tex != null)
            {
                texturasDoKit++;
                ChavesGeradas.Remove(chave);
            }
            else
            {
                tex = Gerar(chave);
                texturasGeradas++;
                ChavesGeradas.Add(chave);
            }
            Cache[chave] = tex;
            return tex;
        }

        // Correcao 25/12 (foto do Edlu): o chao Blink passava
        // NA FRENTE do kit pintado e estragava o vilarejo --
        // Grass_Mud e lama marrom com tufo verde (chao
        // manchado laranja/preto) e Rocks_1_Sand_3 e pedra
        // laranja (estrada feia). Varredura nos outros
        // biomas: Sand_1 laranja saturado, Snow_4 azulado,
        // Dry_Lava cinza, Rock_Ground marrom no lugar do
        // roxo das Sombras, Ice_3 azul em toda lateral de
        // ilha. Quem manda volta a ser o kit pintado
        // (grama verde, estrada bege com meio-fio de pedra);
        // sem o kit, o procedural abaixo espelha o kit.
        // Do Blink so fica o emissivo da lava, que nao
        // compete com nada.
        static readonly Dictionary<string, string> ArquivoFreeDaChave =
            new Dictionary<string, string>
            {
                { "lava_emissivo", "Rock_Ground_Emissive" },
            };

        static Texture2D CarregarDoKit(string chave)
        {
            string arquivo;
            if (!ArquivoDaChave.TryGetValue(chave, out arquivo))
                arquivo = null;
            // Encaixe p/ pacote futuro (lista assets-3 que o
            // Edlu ainda vai baixar): textura nova com o MESMO
            // nome do kit em Resources/Texturas/Futuro/ assume
            // sozinha, sem mexer no codigo; sem ela, vale o
            // visual corrigido de agora (kit/procedural).
            if (arquivo != null)
            {
                Texture2D texFuturo = Resources.Load<Texture2D>(
                    "Texturas/Futuro/" + arquivo);
                if (texFuturo != null)
                {
                    texFuturo.wrapMode = TextureWrapMode.Repeat;
                    texFuturo.filterMode = FilterMode.Trilinear;
                    texFuturo.anisoLevel = anisotropia;
                    Debug.Log("[Quest for Her] Textura futura: " +
                              arquivo + " (" + chave + ")");
                    return texFuturo;
                }
                Texture2D tex = Resources.Load<Texture2D>(
                    "Texturas/" + arquivo);
                if (tex != null)
                {
                    tex.wrapMode = TextureWrapMode.Repeat;
                    tex.filterMode = FilterMode.Trilinear;
                    tex.anisoLevel = anisotropia;
                    Debug.Log("[Quest for Her] Textura do kit: " +
                              arquivo);
                    return tex;
                }
            }
            string arquivoFree;
            if (ArquivoFreeDaChave.TryGetValue(chave, out arquivoFree))
            {
                Texture2D texFree = Resources.Load<Texture2D>(
                    "Texturas/Free/" + arquivoFree);
                if (texFree != null)
                {
                    texFree.wrapMode = TextureWrapMode.Repeat;
                    texFree.filterMode = FilterMode.Trilinear;
                    texFree.anisoLevel = anisotropia;
                    Debug.Log("[Quest for Her] Textura FREE: " +
                              arquivoFree + " (" + chave + ")");
                    return texFree;
                }
            }
            return null; // sem kit: procedural abaixo
        }

        // ---------------- base matematica (tileavel) ----------------

        static float Hash(int x, int y, int semente)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u +
                         (uint)semente * 974711u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777215f;
            }
        }

        // Ruido de valor com periodo inteiro: o ponto (periodo) e o
        // mesmo que (0), logo a textura fecha nas bordas.
        static float Ruido(float u, float v, int periodo, int semente)
        {
            float x = u * periodo;
            float y = v * periodo;
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float sx = xf * xf * (3f - 2f * xf);
            float sy = yf * yf * (3f - 2f * yf);
            int x0 = ((xi % periodo) + periodo) % periodo;
            int x1 = (x0 + 1) % periodo;
            int y0 = ((yi % periodo) + periodo) % periodo;
            int y1 = (y0 + 1) % periodo;
            float a = Hash(x0, y0, semente);
            float b = Hash(x1, y0, semente);
            float c = Hash(x0, y1, semente);
            float d = Hash(x1, y1, semente);
            return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
        }

        static float Fbm(float u, float v, int periodoBase, int semente, int oitavas)
        {
            float soma = 0f;
            float amp = 0.5f;
            float total = 0f;
            for (int i = 0; i < oitavas; i++)
            {
                soma += amp * Ruido(u, v, periodoBase << i, semente + i * 101);
                total += amp;
                amp *= 0.5f;
            }
            return soma / total;
        }

        // Veio/rachadura: crista do ruido (perto de 1 na linha do veio).
        static float Veio(float u, float v, int periodo, int semente, int oitavas)
        {
            return 1f - Mathf.Abs(2f * Fbm(u, v, periodo, semente, oitavas) - 1f);
        }

        static Color Rampa(float t, Color a, Color b, Color c)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? Color.Lerp(a, b, t * 2f)
                            : Color.Lerp(b, c, (t - 0.5f) * 2f);
        }

        static Color Misturar(Color baseCor, Color outra, float peso)
        {
            return Color.Lerp(baseCor, outra, Mathf.Clamp01(peso));
        }

        // Detalhe GRANDE do Lote 12: mancha larga de sol/sombra
        // (periodo 2 e 5) por cima da variacao media/fina, p/ o
        // tile nao repetir obvio nem ler liso de longe.
        static Color ManchasGrandes(Color cor, float u, float v, int semente,
                                    Color clara, Color escura, float forca)
        {
            float m = Fbm(u, v, 2, semente, 3);
            cor = Misturar(cor, clara,
                           Mathf.Clamp((m - 0.56f) * 2.6f, 0f, forca));
            cor = Misturar(cor, escura,
                           Mathf.Clamp((0.44f - m) * 2.6f, 0f, forca));
            float m2 = Fbm(u, v, 5, semente + 7, 3);
            cor = Misturar(cor, clara,
                           Mathf.Clamp((m2 - 0.62f) * 2.2f, 0f, forca * 0.55f));
            cor = Misturar(cor, escura,
                           Mathf.Clamp((0.38f - m2) * 2.2f, 0f, forca * 0.55f));
            return cor;
        }

        // Placas periodicas (Voronoi com wrap): d1/d2 = distancia
        // as duas placas mais perto (d2-d1 perto de 0 na junta),
        // tom = sorteio estavel da placa. Fecha no tile igual ao
        // ruido: a celula vizinha fora da borda e a do outro lado.
        static void Celula(float u, float v, int celulas, int semente,
                           out float d1, out float d2, out float tom)
        {
            float x = u * celulas;
            float y = v * celulas;
            int cx = Mathf.FloorToInt(x);
            int cy = Mathf.FloorToInt(y);
            d1 = 9f; d2 = 9f; tom = 0f;
            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int nx = cx + ox;
                int ny = cy + oy;
                int wx = ((nx % celulas) + celulas) % celulas;
                int wy = ((ny % celulas) + celulas) % celulas;
                float px = nx + 0.075f + 0.85f * Hash(wx, wy, semente);
                float py = ny + 0.075f + 0.85f * Hash(wx, wy, semente + 31);
                float dx = x - px;
                float dy = y - py;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < d1)
                {
                    d2 = d1; d1 = d;
                    tom = Hash(wx, wy, semente + 57);
                }
                else if (d < d2) d2 = d;
            }
        }

        // Pontinhos (flores, pedrinhas, brilhos) desenhados com wrap:
        // o que sai por uma borda entra pela outra, sem cortar o tile.
        private static double SorteioTextura(ref uint estado)
        {
            estado = unchecked(estado * 1664525u + 1013904223u);
            return (estado >> 8) / 16777216.0;
        }

        static void Circulo(Color[] px, int tamanho, float cx, float cy,
                            float r, Color cor, float alpha)
        {
            for (int ox = -tamanho; ox <= tamanho; ox += tamanho)
            for (int oy = -tamanho; oy <= tamanho; oy += tamanho)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx + ox - r - 1f));
                int x1 = Mathf.Min(tamanho - 1, Mathf.CeilToInt(cx + ox + r + 1f));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy + oy - r - 1f));
                int y1 = Mathf.Min(tamanho - 1, Mathf.CeilToInt(cy + oy + r + 1f));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x - (cx + ox);
                    float dy = y - (cy + oy);
                    if (dx * dx + dy * dy <= r * r)
                    {
                        int idx = y * tamanho + x;
                        px[idx] = Misturar(px[idx], cor, alpha);
                    }
                }
            }
        }

        static void Pontos(Color[] px, int tamanho, int quantidade, float raio,
                           Color[] cores, int semente, float alpha)
        {
            uint estado = unchecked((uint)semente * 2654435761u + 1u);
            if (estado == 0u) estado = 1u;
            for (int i = 0; i < quantidade; i++)
            {
                float cx = (float)SorteioTextura(ref estado) * tamanho;
                float cy = (float)SorteioTextura(ref estado) * tamanho;
                float r = raio * (0.6f +
                    (float)SorteioTextura(ref estado) * 0.8f);
                Color cor = cores[(int)(SorteioTextura(ref estado) *
                                        cores.Length) % cores.Length];
                Circulo(px, tamanho, cx, cy, r, cor, alpha);
            }
        }

        // Lote 12: detalhe em grupinhos (canteiro de flores, monte
        // de pedrinhas) em vez de espalhado por igual. faixaX
        // limita onde o grupo nasce (centro/borda da estrada).
        static void PontosAgrupados(Color[] px, int tamanho, int grupos,
                                    int porGrupo, float raioGrupo, float raio,
                                    Color[] cores, int semente, float alpha,
                                    float faixaMin = 0f, float faixaMax = 1f)
        {
            uint estado = unchecked((uint)semente * 2654435761u + 1u);
            if (estado == 0u) estado = 1u;
            for (int g = 0; g < grupos; g++)
            {
                float gx = (faixaMin + (float)SorteioTextura(ref estado) *
                            (faixaMax - faixaMin)) * tamanho;
                float gy = (float)SorteioTextura(ref estado) * tamanho;
                int qtd = porGrupo / 2 +
                    (int)(SorteioTextura(ref estado) * (porGrupo / 2 + 1));
                for (int i = 0; i < qtd; i++)
                {
                    float desvioX = ((float)SorteioTextura(ref estado) +
                                     (float)SorteioTextura(ref estado) - 1f) *
                                    raioGrupo;
                    float desvioY = ((float)SorteioTextura(ref estado) +
                                     (float)SorteioTextura(ref estado) - 1f) *
                                    raioGrupo;
                    float r = raio * (0.6f +
                        (float)SorteioTextura(ref estado) * 0.8f);
                    Color cor = cores[(int)(SorteioTextura(ref estado) *
                                            cores.Length) % cores.Length];
                    Circulo(px, tamanho, gx + desvioX, gy + desvioY,
                            r, cor, alpha);
                }
            }
        }

        static Texture2D Montar(string nome, int tamanho, Color[] px)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, true);
            tex.name = "Quest_" + nome;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = anisotropia; // qualidade (Lote 11)
            // SetPixels direto: sem o array Color32 intermediario
            // (1 MiB a menos de alocacao numa 512x512).
            tex.SetPixels(px);
            tex.Apply(true, true); // mipmaps e libera a copia da CPU
            return tex;
        }

        // ---------------- receitas por bioma/uso ----------------

        static Texture2D Gerar(string chave)
        {
            switch (chave)
            {
                case "grama_vila": return GramaVila();
                case "grama_floresta": return GramaFloresta();
                case "areia_deserto": return Areia(false);
                case "areia_clara": return Areia(true);
                case "rocha_vulcao": return Vulcao(false);
                case "lava_emissivo": return Vulcao(true);
                case "neve_gelo": return NeveGelo();
                case "agua": return Agua();
                case "sombras": return Sombras(false);
                case "sombras_emissivo": return Sombras(true);
                case "terra_caminho": return Caminho(false);
                case "pedra_caminho": return Caminho(true);
                case "madeira_ponte": return MadeiraPonte();
                case "calcamento": return Calcamento();
                case "camadas_ilha": return CamadasIlha();
                default:
                    Debug.LogError("[Quest for Her] Textura desconhecida: " + chave);
                    return GramaVila();
            }
        }

        static Texture2D GramaVila()
        {
            const int n = 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float t = Fbm(u, v, 4, 11, 4) * 0.60f +
                          Fbm(u, v, 16, 12, 3) * 0.25f +
                          Fbm(u, v, 48, 17, 2) * 0.15f;
                Color cor = Rampa(t, new Color(0.09f, 0.27f, 0.08f),
                                  new Color(0.18f, 0.44f, 0.13f),
                                  new Color(0.32f, 0.58f, 0.19f));
                cor = ManchasGrandes(cor, u, v, 13,
                                     new Color(0.54f, 0.70f, 0.28f),
                                     new Color(0.08f, 0.29f, 0.11f), 0.36f);
                if (Fbm(u, v, 5, 14, 3) > 0.74f) // terra rara
                    cor = Misturar(cor, new Color(0.55f, 0.46f, 0.28f), 0.42f);
                px[y * n + x] = cor;
            }
            PontosAgrupados(px, n, 13, 5, 18f, 2.0f,
                   new[] { new Color(1f, 0.97f, 0.94f),
                           new Color(1f, 0.84f, 0.36f),
                           new Color(1f, 0.66f, 0.77f),
                           new Color(0.78f, 0.69f, 1f) }, 21, 1f);
            Pontos(px, n, 900, 1.5f,
                   new[] { new Color(0.17f, 0.42f, 0.16f),
                           new Color(0.52f, 0.72f, 0.32f) }, 22, 0.55f);
            return Montar("grama_vila", n, px);
        }

        static Texture2D GramaFloresta()
        {
            const int n = 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float t = Fbm(u, v, 4, 31, 4) * 0.60f +
                          Fbm(u, v, 16, 32, 3) * 0.25f +
                          Fbm(u, v, 48, 39, 2) * 0.15f;
                Color cor = Rampa(t, new Color(0.03f, 0.16f, 0.08f),
                                  new Color(0.10f, 0.36f, 0.16f),
                                  new Color(0.22f, 0.55f, 0.24f));
                cor = ManchasGrandes(cor, u, v, 33,
                                     new Color(0.36f, 0.62f, 0.30f),
                                     new Color(0.04f, 0.20f, 0.10f), 0.36f);
                if (Fbm(u, v, 4, 34, 3) > 0.64f) // serapilheira
                    cor = Misturar(cor, new Color(0.40f, 0.30f, 0.17f), 0.40f);
                if (Fbm(u, v, 6, 35, 3) > 0.64f) // musgo aceso
                    cor = Misturar(cor, new Color(0.28f, 0.54f, 0.34f), 0.45f);
                px[y * n + x] = cor;
            }
            PontosAgrupados(px, n, 14, 10, 26f, 2.2f,
                   new[] { new Color(0.62f, 0.42f, 0.21f),
                           new Color(0.78f, 0.58f, 0.28f),
                           new Color(0.36f, 0.50f, 0.23f) }, 34, 0.85f);
            PontosAgrupados(px, n, 8, 7, 22f, 2.6f,
                   new[] { new Color(0.38f, 0.39f, 0.35f),
                           new Color(0.49f, 0.49f, 0.43f) }, 36, 0.9f);
            return Montar("grama_floresta", n, px);
        }

        static Texture2D Areia(bool clara)
        {
            const int n = 512;
            var px = new Color[n * n];
            int semente = clara ? 51 : 41;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                // Duna modulada (Lote 12): a listra aparece e some
                // conforme a mancha grande, em vez da onda regular
                // que repetia. Seno de frequencia inteira fecha
                // no tile; ripple fino por cima.
                float modul = Mathf.Clamp(
                    (Fbm(u, v, 2, semente + 6, 3) - 0.31f) * 2.2f, 0.15f, 1f);
                float ond = 0.5f + 0.5f * Mathf.Sin(
                    2f * Mathf.PI * ((clara ? 2f : 3f) * u + (clara ? 6f : 7f) * v) +
                    Fbm(u, v, 3, semente + 1, 3) * 8f);
                ond = 0.5f + (ond - 0.5f) * modul;
                float t = Fbm(u, v, 4, semente, 4) * 0.52f + ond * 0.48f;
                Color corAreia = clara
                    ? Rampa(t, new Color(0.70f, 0.55f, 0.35f),
                            new Color(0.87f, 0.73f, 0.50f),
                            new Color(0.97f, 0.87f, 0.66f))
                    : Rampa(t, new Color(0.62f, 0.42f, 0.22f),
                            new Color(0.84f, 0.63f, 0.37f),
                            new Color(0.95f, 0.79f, 0.53f));
                corAreia = ManchasGrandes(corAreia, u, v, semente + 7,
                    clara ? new Color(0.99f, 0.91f, 0.74f)
                          : new Color(0.99f, 0.88f, 0.64f),
                    clara ? new Color(0.72f, 0.56f, 0.38f)
                          : new Color(0.66f, 0.46f, 0.26f), 0.25f);
                if (ond > 0.87f) // crista pegando sol, sem estourar
                    corAreia = Misturar(corAreia,
                        new Color(1f, 0.93f, 0.74f), 0.38f);
                else if (ond < 0.18f) // vale entre dunas
                    corAreia = Misturar(corAreia,
                        new Color(0.54f, 0.38f, 0.22f), 0.40f);
                float ripple = 0.5f + 0.5f * Mathf.Sin(
                    2f * Mathf.PI * ((clara ? 12f : 14f) * u +
                                     (clara ? 30f : 34f) * v) +
                    Fbm(u, v, 6, semente + 2, 3) * 10f);
                corAreia *= 0.95f + ripple * 0.09f * modul;
                px[y * n + x] = corAreia;
            }
            if (clara)
            {
                PontosAgrupados(px, n, 10, 8, 22f, 2.0f,
                       new[] { new Color(1f, 0.93f, 0.86f),
                               new Color(1f, 0.78f, 0.75f),
                               new Color(0.89f, 0.84f, 0.75f) }, 53, 1f);
                Pontos(px, n, 900, 1.2f,
                       new[] { new Color(1f, 0.98f, 0.93f),
                               new Color(0.81f, 0.67f, 0.48f) }, 54, 0.55f);
            }
            else
            {
                Pontos(px, n, 1100, 1.2f,
                       new[] { new Color(0.66f, 0.49f, 0.28f),
                               new Color(1f, 0.94f, 0.80f) }, 43, 0.55f);
                PontosAgrupados(px, n, 12, 9, 24f, 3.0f,
                       new[] { new Color(0.62f, 0.49f, 0.38f),
                               new Color(0.54f, 0.43f, 0.34f),
                               new Color(0.78f, 0.64f, 0.48f) }, 44, 0.95f);
            }
            return Montar(clara ? "areia_clara" : "areia_deserto", n, px);
        }

        // Basalto em placas (Lote 12); lava so nas juntas que a
        // mancha grande escolhe. Emissiva preta com as mesmas
        // juntas acesas (mesma conta = mesmo lugar).
        static Texture2D Vulcao(bool emissivo)
        {
            int n = emissivo ? 256 : 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float d1, d2, tomPlaca;
                Celula(u, v, 6, 64, out d1, out d2, out tomPlaca);
                float junta = Mathf.Clamp01((0.10f - (d2 - d1)) / 0.10f);
                float ondeLava = Mathf.Clamp(
                    (Fbm(u, v, 3, 68, 3) - 0.52f) * 3.4f, 0f, 1f);
                float lava = junta * ondeLava;
                float nucleo = Mathf.Clamp01(
                    (0.035f - (d2 - d1)) / 0.035f) * ondeLava;
                Color cor;
                if (emissivo)
                {
                    float juntaLarga = Mathf.Clamp01(
                        (0.15f - (d2 - d1)) / 0.15f) * ondeLava;
                    cor = new Color(1f, 0.42f, 0.06f) *
                              Mathf.Clamp01(juntaLarga * 1.6f) +
                          new Color(1f, 0.82f, 0.30f) * nucleo;
                }
                else
                {
                    float t = tomPlaca * 0.55f + Fbm(u, v, 20, 62, 3) * 0.45f;
                    cor = Rampa(t, new Color(0.10f, 0.09f, 0.09f),
                                new Color(0.28f, 0.23f, 0.21f),
                                new Color(0.48f, 0.39f, 0.34f));
                    cor = ManchasGrandes(cor, u, v, 63,
                                         new Color(0.52f, 0.47f, 0.44f),
                                         new Color(0.12f, 0.10f, 0.10f), 0.30f);
                    if (Fbm(u, v, 3, 65, 3) > 0.64f) // cinza vulcanica
                        cor = Misturar(cor, new Color(0.55f, 0.52f, 0.50f), 0.42f);
                    cor = Misturar(cor, new Color(0.06f, 0.05f, 0.05f),
                                   junta * 0.55f);
                    cor = Misturar(cor, new Color(0.82f, 0.30f, 0.05f),
                                   Mathf.Clamp01(lava * 1.5f));
                    cor = Misturar(cor, new Color(0.98f, 0.60f, 0.10f), nucleo);
                }
                px[y * n + x] = cor;
            }
            if (!emissivo)
                PontosAgrupados(px, n, 12, 9, 24f, 3.0f,
                    new[] { new Color(0.26f, 0.22f, 0.21f),
                            new Color(0.42f, 0.35f, 0.31f) }, 66, 0.95f);
            return Montar(emissivo ? "lava_emissivo" : "rocha_vulcao", n, px);
        }

        static Texture2D NeveGelo()
        {
            const int n = 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float d1, d2, tomPlaca;
                Celula(u, v, 5, 74, out d1, out d2, out tomPlaca);
                float t = tomPlaca * 0.45f + Fbm(u, v, 4, 71, 4) * 0.40f +
                          Fbm(u, v, 24, 72, 3) * 0.15f;
                Color cor = Rampa(t, new Color(0.52f, 0.70f, 0.92f),
                                  new Color(0.78f, 0.89f, 0.98f),
                                  new Color(0.94f, 0.97f, 1f));
                cor = ManchasGrandes(cor, u, v, 73,
                                     new Color(0.95f, 0.98f, 1f),
                                     new Color(0.58f, 0.76f, 0.96f), 0.26f);
                if (Fbm(u, v, 3, 75, 3) > 0.60f) // placa azulada
                    cor = Misturar(cor, new Color(0.40f, 0.64f, 0.94f), 0.42f);
                // Rachadura na junta, coberta de neve em parte.
                float junta = Mathf.Clamp01((0.055f - (d2 - d1)) / 0.055f) *
                    Mathf.Clamp((Fbm(u, v, 3, 79, 3) - 0.34f) * 2.6f,
                                0.15f, 1f);
                cor = Misturar(cor, new Color(0.34f, 0.60f, 0.92f),
                               junta * 0.62f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 650, 1.2f, new[] { Color.white }, 76, 0.9f);
            PontosAgrupados(px, n, 8, 7, 20f, 3.2f,
                   new[] { new Color(0.85f, 0.93f, 1f),
                           new Color(0.75f, 0.86f, 0.98f) }, 78, 0.95f);
            return Montar("neve_gelo", n, px);
        }

        static Texture2D Agua()
        {
            const int n = 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float t = Fbm(u, v, 5, 81, 4) * 0.60f +
                          Fbm(u, v, 20, 82, 3) * 0.40f;
                Color cor = Rampa(t, new Color(0.02f, 0.28f, 0.52f),
                                  new Color(0.06f, 0.54f, 0.78f),
                                  new Color(0.22f, 0.77f, 0.86f));
                cor = ManchasGrandes(cor, u, v, 85,
                                     new Color(0.30f, 0.82f, 0.88f),
                                     new Color(0.02f, 0.30f, 0.58f), 0.28f);
                float caustica = Mathf.Clamp01((Veio(u, v, 9, 83, 3) - 0.80f) / 0.20f);
                cor = Misturar(cor, new Color(0.72f, 0.94f, 0.98f),
                               caustica * 0.22f);
                float espuma = Mathf.Clamp01((Veio(u, v, 14, 84, 2) - 0.92f) / 0.08f);
                cor = Misturar(cor, Color.white, espuma * 0.28f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 380, 1.5f, new[] { Color.white }, 87, 0.65f); // espuma
            return Montar("agua", n, px);
        }

        // Placas roxas profundas (Lote 12) com brilho violeta so
        // em parte das juntas; emissiva com a mesma conta.
        static Texture2D Sombras(bool emissivo)
        {
            int n = emissivo ? 256 : 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float d1, d2, tomPlaca;
                Celula(u, v, 6, 93, out d1, out d2, out tomPlaca);
                float junta = Mathf.Clamp01((0.09f - (d2 - d1)) / 0.09f);
                float ondeBrilho = Mathf.Clamp(
                    (Fbm(u, v, 3, 97, 3) - 0.46f) * 3.4f, 0f, 1f);
                float brilho = junta * ondeBrilho;
                float nucleo = Mathf.Clamp01(
                    (0.030f - (d2 - d1)) / 0.030f) * ondeBrilho;
                Color cor;
                if (emissivo)
                {
                    float juntaLarga = Mathf.Clamp01(
                        (0.14f - (d2 - d1)) / 0.14f) * ondeBrilho;
                    cor = new Color(0.62f, 0.32f, 1f) *
                              Mathf.Clamp01(juntaLarga * 1.7f) +
                          new Color(0.85f, 0.66f, 1f) * nucleo;
                }
                else
                {
                    float t = tomPlaca * 0.50f + Fbm(u, v, 20, 92, 3) * 0.50f;
                    cor = Rampa(t, new Color(0.10f, 0.07f, 0.22f),
                                new Color(0.25f, 0.19f, 0.45f),
                                new Color(0.43f, 0.34f, 0.64f));
                    cor = ManchasGrandes(cor, u, v, 94,
                                         new Color(0.52f, 0.44f, 0.74f),
                                         new Color(0.10f, 0.07f, 0.20f), 0.30f);
                    cor = Misturar(cor, new Color(0.08f, 0.06f, 0.16f),
                                   junta * 0.50f);
                    cor = Misturar(cor, new Color(0.55f, 0.28f, 0.92f),
                                   Mathf.Clamp01(brilho * 1.4f));
                    cor = Misturar(cor, new Color(0.82f, 0.62f, 1f), nucleo);
                }
                px[y * n + x] = cor;
            }
            if (!emissivo)
                PontosAgrupados(px, n, 12, 9, 24f, 3.0f,
                    new[] { new Color(0.29f, 0.22f, 0.49f),
                            new Color(0.45f, 0.35f, 0.67f) }, 95, 0.95f);
            return Montar(emissivo ? "sombras_emissivo" : "sombras", n, px);
        }

        // Caminho: u atravessa a largura (meio-fio de pedra nas
        // laterais, centro gasto), v corre ao longo e repete sem
        // emenda. Lote 13: terra bege arenosa, sulco de roda
        // fraco (o forte lia madeira na foto) e meio-fio cinza
        // segmentado com junta escura; pedra em placas com o
        // mesmo meio-fio mais fundo. Sem faixa branca nos dois.
        static Texture2D Caminho(bool pedra)
        {
            const int n = 256;
            var px = new Color[n * n];
            int semente = pedra ? 111 : 101;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                Color cor;
                if (pedra)
                {
                    float d1, d2, tomPlaca;
                    Celula(u, v, 6, 111, out d1, out d2, out tomPlaca);
                    float t = tomPlaca * 0.60f + Fbm(u, v, 24, 112, 3) * 0.40f;
                    cor = Rampa(t, new Color(0.30f, 0.29f, 0.30f),
                                new Color(0.52f, 0.51f, 0.50f),
                                new Color(0.72f, 0.69f, 0.64f));
                    float quente = Fbm(u, v, 3, 114, 3);
                    cor = Misturar(cor, new Color(0.58f, 0.52f, 0.42f),
                                   Mathf.Clamp((quente - 0.55f) * 2.6f,
                                               0f, 0.38f));
                    cor = Misturar(cor, new Color(0.42f, 0.48f, 0.58f),
                                   Mathf.Clamp((0.45f - quente) * 2.6f,
                                               0f, 0.34f));
                    float junta = Mathf.Clamp01((0.09f - (d2 - d1)) / 0.09f);
                    cor = Misturar(cor, new Color(0.20f, 0.18f, 0.15f),
                                   junta * 0.72f);
                }
                else
                {
                    float t = Fbm(u, v, 6, semente, 4) * 0.55f +
                              Fbm(u, v, 24, semente + 1, 3) * 0.45f;
                    cor = Rampa(t, new Color(0.36f, 0.27f, 0.18f),
                                new Color(0.52f, 0.41f, 0.27f),
                                new Color(0.70f, 0.58f, 0.41f));
                    float manchaV = Fbm(u, v, 3, 107, 3);
                    cor = Misturar(cor, new Color(0.78f, 0.66f, 0.48f),
                                   Mathf.Clamp((manchaV - 0.58f) * 2.6f,
                                               0f, 0.32f));
                    cor = Misturar(cor, new Color(0.42f, 0.32f, 0.21f),
                                   Mathf.Clamp((0.42f - manchaV) * 2.6f,
                                               0f, 0.32f));
                }
                float centroGasto = Mathf.Exp(
                    -Mathf.Pow(u - 0.5f, 2f) / 0.018f);
                cor = Misturar(cor, pedra ? new Color(0.78f, 0.76f, 0.72f)
                                          : new Color(0.82f, 0.70f, 0.51f),
                               centroGasto * (pedra ? 0.10f : 0.16f));
                if (!pedra)
                {
                    // Terra mais compactada no miolo, com estrias muito
                    // suaves no sentido do caminho. O seno tem periodo
                    // inteiro em v e o ruido e tileavel: a textura fecha
                    // sem emenda e nao desenha uma faixa/seta de destino.
                    float grao = 0.5f + 0.5f * Mathf.Sin(
                        2f * Mathf.PI * (18f * u + 48f * v +
                                         Fbm(u, v, 5, 119, 2) * 2f));
                    float trilhaCompactada = Mathf.Exp(
                        -Mathf.Pow(u - 0.5f, 2f) / 0.040f);
                    cor = Misturar(cor, new Color(0.72f, 0.57f, 0.39f),
                        trilhaCompactada * (0.025f + grao * 0.045f));
                }
                // Sombra rente ao meio-fio (define sem faixa branca).
                float lateral = Mathf.Abs(u - 0.5f);
                float larguraBorda = pedra ? 0.11f : 0.125f;
                float sombraBorda = Mathf.Clamp01(
                    (lateral - (0.5f - larguraBorda - 0.030f)) / 0.030f) *
                    Mathf.Clamp01((0.5f - larguraBorda - lateral) / 0.012f);
                cor = Misturar(cor, new Color(0.40f, 0.32f, 0.22f),
                               sombraBorda * 0.45f);
                if (!pedra)
                {
                    // Sulcos ondulados com crista clara ao lado.
                    float onda = 0.024f * Mathf.Sin(2f * Mathf.PI * 2f * v + 1.3f) +
                                 0.013f * Mathf.Sin(2f * Mathf.PI * 5f * v);
                    for (int sinal = -1; sinal <= 1; sinal += 2)
                    {
                        float centroSulco = 0.5f + sinal * 0.19f + onda * sinal;
                        float dist = Mathf.Abs(u - centroSulco);
                        float sulco = Mathf.Exp(-dist * dist / 0.0016f);
                        cor *= 1f - sulco * 0.12f;
                        float crista = Mathf.Exp(
                            -Mathf.Pow(dist - 0.055f, 2f) / 0.0009f);
                        cor = Misturar(cor, new Color(0.84f, 0.72f, 0.53f),
                                       crista * 0.14f);
                    }
                }
                // Meio-fio de pedra (Lote 13): 8 pedras por tile
                // em v (junta na emenda fecha), tom por pedra,
                // junta escura e luz na borda interna. Cinza
                // neutro, nunca branco: e pedra, nao acostamento.
                if (lateral > 0.5f - larguraBorda)
                {
                    int lado = u < 0.5f ? 0 : 1;
                    float segF = v * 8f + (lado == 0 ? 0f : 0.37f);
                    int seg = Mathf.FloorToInt(segF) % 8;
                    float frac = segF - Mathf.Floor(segF);
                    float tom = 0.86f + Hash(seg, lado,
                                             pedra ? 117 : 107) * 0.26f;
                    Color pedraCor = (pedra
                        ? new Color(0.50f, 0.50f, 0.50f)
                        : new Color(0.58f, 0.57f, 0.53f)) * tom;
                    float junta = Mathf.Clamp01(
                        (0.045f - Mathf.Min(frac, 1f - frac)) / 0.045f);
                    pedraCor = Misturar(pedraCor,
                        new Color(0.23f, 0.20f, 0.17f), junta * 0.75f);
                    float luzInterna = Mathf.Exp(
                        -Mathf.Pow(lateral -
                                   (0.5f - larguraBorda + 0.012f), 2f) /
                        0.00008f);
                    pedraCor = Misturar(pedraCor,
                        new Color(0.78f, 0.77f, 0.73f),
                        luzInterna * 0.35f);
                    cor = pedraCor;
                }
                px[y * n + x] = cor;
            }
            Pontos(px, n, pedra ? 260 : 420, 1.4f,
                   pedra ? new[] { new Color(0.35f, 0.33f, 0.30f),
                                   new Color(0.77f, 0.75f, 0.69f) }
                         : new[] { new Color(0.32f, 0.24f, 0.15f),
                                   new Color(0.78f, 0.67f, 0.50f) },
                   semente + 2, 0.60f);
            if (!pedra)
            {
                PontosAgrupados(px, n, 8, 8, 16f, 2.2f,
                    new[] { new Color(0.60f, 0.58f, 0.53f),
                            new Color(0.66f, 0.63f, 0.57f),
                            new Color(0.50f, 0.48f, 0.44f) },
                    104, 0.95f, 0.18f, 0.82f);
            }
            return Montar(pedra ? "pedra_caminho" : "terra_caminho", n, px);
        }

        // Tabuas de ponte: junta escura a cada 1/6 do tile em v,
        // veios da madeira em u e vigas escuras nas laterais.
        static Texture2D MadeiraPonte()
        {
            const int n = 256;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                Color cor = Rampa(Fbm(u, v, 8, 121, 4),
                                  new Color(0.40f, 0.28f, 0.17f),
                                  new Color(0.60f, 0.44f, 0.27f),
                                  new Color(0.78f, 0.60f, 0.39f));
                float tabua = (v * 6f) % 1f;
                int indiceTabua = Mathf.FloorToInt(v * 6f);
                cor *= 0.82f + Hash(indiceTabua, 3, 123) * 0.38f;
                float junta = Mathf.Clamp01(
                    (0.06f - Mathf.Min(tabua, 1f - tabua)) / 0.06f);
                cor *= 1f - junta * 0.62f;
                float luzTopo = Mathf.Clamp01((0.10f - tabua) / 0.10f);
                cor = Misturar(cor, new Color(0.85f, 0.68f, 0.46f),
                               luzTopo * 0.25f);
                float veio = 0.5f + 0.5f * Mathf.Sin(
                    2f * Mathf.PI * 24f * u + Fbm(u, v, 4, 122, 3) * 11f);
                cor *= 0.90f + veio * 0.16f;
                float viga = Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.40f) / 0.10f);
                cor = Misturar(cor, new Color(0.34f, 0.24f, 0.14f), viga * 0.5f);
                px[y * n + x] = cor;
            }
            return Montar("madeira_ponte", n, px);
        }

        // Calcamento da praca: placas irregulares (Lote 12) com
        // tom quente variado e junta escura; celula periodica,
        // entao repete fechado.
        static Texture2D Calcamento()
        {
            const int n = 256;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float d1, d2, tomPlaca;
                Celula(u, v, 8, 131, out d1, out d2, out tomPlaca);
                float t = tomPlaca * 0.60f + Fbm(u, v, 24, 132, 3) * 0.40f;
                Color cor = Rampa(t, new Color(0.36f, 0.32f, 0.27f),
                                  new Color(0.57f, 0.52f, 0.45f),
                                  new Color(0.78f, 0.73f, 0.62f));
                cor = Misturar(cor, new Color(0.72f, 0.60f, 0.44f),
                               Mathf.Clamp((Fbm(u, v, 3, 134, 3) - 0.55f) *
                                           2.6f, 0f, 0.36f));
                float junta = Mathf.Clamp01((0.085f - (d2 - d1)) / 0.085f);
                cor = Misturar(cor, new Color(0.28f, 0.24f, 0.19f),
                               junta * 0.68f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 240, 1.3f,
                   new[] { new Color(0.48f, 0.43f, 0.36f),
                           new Color(0.83f, 0.78f, 0.70f) }, 136, 0.55f);
            return Montar("calcamento", n, px);
        }

        // Lote 15: lateral da ilha flutuante. Camadas horizontais
        // de terra/rocha com fronteira ondulada (ruido periodico
        // em u, entao fecha em volta da ilha sem emenda), sombra
        // sob cada degrau, luz na crista, estrias verticais de
        // escorrimento e escurecimento p/ a ponta (v=0 e o topo
        // da ilha no UV do MapaQuest, v=1 a ponta). Tons quentes
        // claros de proposito: quem da a cor do bioma e o tint
        // do material (gelo azulado, deserto arenoso, vulcao
        // escuro, sombras roxo).
        static Texture2D CamadasIlha()
        {
            const int n = 512;
            var px = new Color[n * n];
            Color[] tons =
            {
                new Color(0.92f, 0.78f, 0.58f),
                new Color(0.85f, 0.62f, 0.40f),
                new Color(0.78f, 0.50f, 0.30f),
                new Color(0.88f, 0.70f, 0.48f),
                new Color(0.72f, 0.46f, 0.30f)
            };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                // 7 camadas com a fronteira ondulando em u
                float ondulacao = (Fbm(u, v, 3, 71, 3) - 0.5f) * 0.9f +
                                  (Fbm(u, v, 9, 72, 2) - 0.5f) * 0.35f;
                float banda = v * 7f + ondulacao;
                int indice = Mathf.FloorToInt(banda);
                float frac = banda - indice;
                int tom = ((indice % tons.Length) + tons.Length) %
                          tons.Length;
                Color cor = tons[tom];
                // Variacao dentro da camada + mancha larga
                float t = Fbm(u, v, 16, 73, 3) * 0.65f +
                          Fbm(u, v, 48, 74, 2) * 0.35f;
                cor = Misturar(cor, cor * 0.78f,
                               Mathf.Clamp((0.5f - t) * 1.4f, 0f, 0.45f));
                cor = Misturar(cor, new Color(0.96f, 0.86f, 0.68f),
                               Mathf.Clamp((t - 0.62f) * 1.6f, 0f, 0.35f));
                // Sombra sob o degrau e crista clara na borda
                if (frac < 0.12f)
                    cor = Misturar(cor, cor * 0.52f,
                                   (0.12f - frac) / 0.12f * 0.75f);
                else if (frac > 0.88f)
                    cor = Misturar(cor, new Color(0.98f, 0.90f, 0.74f),
                                   (frac - 0.88f) / 0.12f * 0.45f);
                // Estrias verticais de escorrimento (so variam em u)
                float estria = Ruido(u, 0.13f, 32, 75);
                cor = Misturar(cor, cor * 0.70f,
                               Mathf.Clamp((estria - 0.62f) * 2.2f,
                                           0f, 0.40f));
                // Escurece p/ a ponta da ilha
                float sombraPonta = 1f - v * 0.28f;
                cor = new Color(cor.r * sombraPonta,
                                cor.g * sombraPonta,
                                cor.b * sombraPonta);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 500, 1.6f,
                   new[] { new Color(0.55f, 0.38f, 0.24f),
                           new Color(0.95f, 0.84f, 0.64f) }, 76, 0.5f);
            return Montar("camadas_ilha", n, px);
        }
    }
}
