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
    // ------------------------------------------------------------------
    public static class TexturasQuest
    {
        static readonly Dictionary<string, Texture2D> Cache =
            new Dictionary<string, Texture2D>();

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
            };

        public static Texture2D Obter(string chave)
        {
            if (string.IsNullOrEmpty(chave)) chave = "grama_vila";
            Texture2D tex;
            // tex destruida (troca de cena/Play) compara == null no
            // Unity: recria/recarrega na hora, sem magenta.
            if (Cache.TryGetValue(chave, out tex) && tex != null)
            {
                texturasReutilizadas++;
                return tex;
            }
            tex = CarregarDoKit(chave);
            if (tex != null) texturasDoKit++;
            else
            {
                tex = Gerar(chave);
                texturasGeradas++;
            }
            Cache[chave] = tex;
            return tex;
        }

        static Texture2D CarregarDoKit(string chave)
        {
            string arquivo;
            if (!ArquivoDaChave.TryGetValue(chave, out arquivo)) return null;
            Texture2D tex = Resources.Load<Texture2D>("Texturas/" + arquivo);
            if (tex == null) return null; // kit nao extraido: fallback
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = anisotropia; // qualidade (Lote 11)
            Debug.Log("[Quest for Her] Textura do kit: " + arquivo);
            return tex;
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

        // Pontinhos (flores, pedrinhas, brilhos) desenhados com wrap:
        // o que sai por uma borda entra pela outra, sem cortar o tile.
        private static double SorteioTextura(ref uint estado)
        {
            estado = unchecked(estado * 1664525u + 1013904223u);
            return (estado >> 8) / 16777216.0;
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
        }

        static Texture2D Montar(string nome, int tamanho, Color[] px)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, true);
            tex.name = "Quest_" + nome;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = anisotropia; // qualidade (Lote 11)
            var px32 = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) px32[i] = px[i];
            tex.SetPixels32(px32);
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
                float t = Fbm(u, v, 4, 11, 4) * 0.75f + Fbm(u, v, 32, 12, 3) * 0.25f;
                Color cor = Rampa(t, new Color(0.09f, 0.33f, 0.11f),
                                  new Color(0.20f, 0.52f, 0.19f),
                                  new Color(0.38f, 0.68f, 0.26f));
                if (Fbm(u, v, 2, 13, 3) > 0.58f)
                    cor = Misturar(cor, new Color(0.55f, 0.68f, 0.30f), 0.40f);
                if (Fbm(u, v, 5, 14, 3) > 0.72f) // terra aparecendo
                    cor = Misturar(cor, new Color(0.62f, 0.50f, 0.32f), 0.45f);
                float mancha = Fbm(u, v, 2, 15, 3);
                if (mancha > 0.62f) // clareira ensolarada
                    cor = Misturar(cor, new Color(0.58f, 0.78f, 0.34f), 0.35f);
                else if (mancha < 0.38f) // sombra fresca
                    cor = Misturar(cor, new Color(0.12f, 0.34f, 0.16f), 0.30f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 340, 2.2f,
                   new[] { Color.white, new Color(1f, 0.85f, 0.30f),
                           new Color(1f, 0.55f, 0.70f) }, 21, 1f);
            Pontos(px, n, 1600, 1.6f,
                   new[] { new Color(0.12f, 0.36f, 0.12f),
                           new Color(0.55f, 0.85f, 0.35f) }, 22, 0.7f);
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
                float t = Fbm(u, v, 4, 31, 4) * 0.7f + Fbm(u, v, 32, 32, 3) * 0.3f;
                Color cor = Rampa(t, new Color(0.04f, 0.19f, 0.09f),
                                  new Color(0.11f, 0.38f, 0.17f),
                                  new Color(0.24f, 0.57f, 0.24f));
                if (Fbm(u, v, 3, 33, 3) > 0.70f) // terra/musgo entre as arvores
                    cor = Misturar(cor, new Color(0.36f, 0.26f, 0.15f), 0.42f);
                float musgo = Fbm(u, v, 6, 35, 3);
                if (musgo > 0.66f) // musgo aceso na sombra
                    cor = Misturar(cor, new Color(0.32f, 0.62f, 0.30f), 0.38f);
                else if (musgo < 0.34f) // serapilheira escura
                    cor = Misturar(cor, new Color(0.16f, 0.12f, 0.08f), 0.35f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 700, 2.0f,
                   new[] { new Color(0.55f, 0.35f, 0.15f),
                           new Color(0.75f, 0.50f, 0.20f),
                           new Color(0.20f, 0.50f, 0.30f) }, 34, 0.8f);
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
                // Ondulacao de duna: seno com frequencia inteira (fecha
                // no tile) deformado pelo ruido.
                float ond = 0.5f + 0.5f * Mathf.Sin(
                    2f * Mathf.PI * ((clara ? 2f : 3f) * u + (clara ? 6f : 7f) * v) +
                    Fbm(u, v, 3, semente + 1, 3) * 7f);
                float t = Fbm(u, v, 4, semente, 4) * 0.65f + ond * 0.35f;
                Color corAreia = clara
                    ? Rampa(t, new Color(0.76f, 0.62f, 0.40f),
                            new Color(0.90f, 0.78f, 0.54f),
                            new Color(0.98f, 0.89f, 0.68f))
                    : Rampa(t, new Color(0.68f, 0.46f, 0.24f),
                            new Color(0.85f, 0.64f, 0.38f),
                            new Color(0.96f, 0.80f, 0.52f));
                if (ond > 0.90f) // crista da duna pegando sol
                    corAreia = Misturar(corAreia, Color.white, 0.28f);
                else if (ond < 0.14f) // vale entre dunas
                    corAreia = Misturar(corAreia,
                        new Color(0.62f, 0.46f, 0.28f), 0.30f);
                px[y * n + x] = corAreia;
            }
            if (clara)
            {
                Pontos(px, n, 160, 1.8f,
                       new[] { Color.white, new Color(1f, 0.75f, 0.75f) }, 53, 1f);
            }
            else
            {
                Pontos(px, n, 700, 1.3f,
                       new[] { new Color(0.65f, 0.48f, 0.30f),
                               new Color(1f, 0.92f, 0.72f) }, 43, 0.6f);
                Pontos(px, n, 60, 3.0f,
                       new[] { new Color(0.60f, 0.50f, 0.40f) }, 44, 0.9f);
            }
            return Montar(clara ? "areia_clara" : "areia_deserto", n, px);
        }

        // Rocha escura com veios de lava; a versao emissiva e preta com
        // so os veios acesos (mesma semente = veios no mesmo lugar).
        static Texture2D Vulcao(bool emissivo)
        {
            int n = emissivo ? 256 : 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float veio = Veio(u, v, 6, 64, 4);
                float lava = Mathf.Clamp01((veio - 0.90f) / 0.10f);
                float nucleo = Mathf.Clamp01((veio - 0.965f) / 0.035f);
                Color cor;
                if (emissivo)
                {
                    cor = new Color(1f, 0.45f, 0.08f) * lava +
                          new Color(1f, 0.85f, 0.30f) * nucleo;
                }
                else
                {
                    float t = Fbm(u, v, 5, 61, 4) * 0.7f + Fbm(u, v, 32, 62, 3) * 0.3f;
                    cor = Rampa(t, new Color(0.08f, 0.07f, 0.07f),
                                new Color(0.20f, 0.16f, 0.15f),
                                new Color(0.38f, 0.30f, 0.26f));
                    if (Fbm(u, v, 2, 63, 3) > 0.68f) // cinza vulcanica
                        cor = Misturar(cor, new Color(0.45f, 0.43f, 0.42f), 0.5f);
                    float rachadura = Mathf.Clamp01(
                        (Veio(u, v, 9, 65, 3) - 0.93f) / 0.07f);
                    cor = Misturar(cor, new Color(0.05f, 0.04f, 0.04f),
                                   rachadura * 0.65f);
                    cor = Misturar(cor, new Color(0.95f, 0.35f, 0.05f), lava);
                    cor = Misturar(cor, new Color(1f, 0.80f, 0.25f), nucleo);
                }
                px[y * n + x] = cor;
            }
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
                Color cor = Rampa(Fbm(u, v, 4, 71, 4),
                                  new Color(0.60f, 0.77f, 0.95f),
                                  new Color(0.82f, 0.91f, 0.99f), Color.white);
                if (Fbm(u, v, 2, 72, 3) > 0.62f) // placas de gelo azulado
                    cor = Misturar(cor, new Color(0.42f, 0.68f, 0.96f), 0.48f);
                float linha = Mathf.Clamp01((Veio(u, v, 7, 73, 3) - 0.94f) / 0.06f);
                cor = Misturar(cor, new Color(0.55f, 0.80f, 1f), linha * 0.7f);
                if (Fbm(u, v, 3, 75, 3) < 0.36f) // sombra azul da neve
                    cor = Misturar(cor, new Color(0.62f, 0.78f, 0.98f), 0.32f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 800, 1.2f, new[] { Color.white }, 74, 1f); // brilho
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
                Color cor = Rampa(Fbm(u, v, 5, 81, 4),
                                  new Color(0.02f, 0.32f, 0.64f),
                                  new Color(0.06f, 0.55f, 0.84f),
                                  new Color(0.18f, 0.76f, 0.90f));
                float caustica = Mathf.Clamp01((Veio(u, v, 9, 82, 3) - 0.82f) / 0.18f);
                cor = Misturar(cor, new Color(0.75f, 0.97f, 1f), caustica * 0.42f);
                float espuma = Mathf.Clamp01((Veio(u, v, 14, 84, 2) - 0.90f) / 0.10f);
                cor = Misturar(cor, Color.white, espuma * 0.35f);
                px[y * n + x] = cor;
            }
            Pontos(px, n, 240, 1.6f, new[] { Color.white }, 83, 0.8f); // espuma
            return Montar("agua", n, px);
        }

        // Chao roxo rachado com brilho violeta nas rachaduras.
        static Texture2D Sombras(bool emissivo)
        {
            int n = emissivo ? 256 : 512;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float veio = Veio(u, v, 6, 93, 4);
                float rachadura = Mathf.Clamp01((veio - 0.915f) / 0.085f);
                float nucleo = Mathf.Clamp01((veio - 0.97f) / 0.03f);
                Color cor;
                if (emissivo)
                {
                    cor = new Color(0.65f, 0.32f, 1f) * rachadura +
                          new Color(0.90f, 0.70f, 1f) * nucleo;
                }
                else
                {
                    float t = Fbm(u, v, 5, 91, 4) * 0.7f + Fbm(u, v, 32, 92, 3) * 0.3f;
                    cor = Rampa(t, new Color(0.11f, 0.08f, 0.24f),
                                new Color(0.24f, 0.18f, 0.42f),
                                new Color(0.40f, 0.31f, 0.62f));
                    if (Fbm(u, v, 2, 94, 3) < 0.36f) // mancha profunda
                        cor = Misturar(cor, new Color(0.08f, 0.06f, 0.16f), 0.45f);
                    float veioFino = Mathf.Clamp01(
                        (Veio(u, v, 11, 95, 3) - 0.94f) / 0.06f);
                    cor = Misturar(cor, new Color(0.50f, 0.28f, 0.90f),
                                   veioFino * 0.55f);
                    cor = Misturar(cor, new Color(0.62f, 0.30f, 1f), rachadura);
                    cor = Misturar(cor, new Color(0.90f, 0.70f, 1f), nucleo);
                }
                px[y * n + x] = cor;
            }
            return Montar(emissivo ? "sombras_emissivo" : "sombras", n, px);
        }

        // Caminho: u atravessa a largura (borda escura nas laterais,
        // centro gasto), v corre ao longo e repete sem emenda.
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
                float t = Fbm(u, v, 6, semente, 4) * 0.65f +
                          Fbm(u, v, 24, semente + 1, 3) * 0.35f;
                Color cor = pedra
                    ? Rampa(t, new Color(0.28f, 0.30f, 0.36f),
                            new Color(0.45f, 0.48f, 0.54f),
                            new Color(0.64f, 0.67f, 0.72f))
                    : Rampa(t, new Color(0.25f, 0.16f, 0.09f),
                            new Color(0.44f, 0.31f, 0.18f),
                            new Color(0.63f, 0.48f, 0.31f));
                if (pedra)
                {
                    int cy = Mathf.FloorToInt(v * 5f);
                    float desloc = (cy % 2) * 0.5f;
                    int cx = Mathf.FloorToInt((u + desloc / 4f) * 4f);
                    float tomLaje = Hash(((cx % 4) + 4) % 4, cy, 113);
                    cor = Misturar(cor,
                        tomLaje > 0.5f ? new Color(0.72f, 0.74f, 0.80f)
                                       : new Color(0.38f, 0.40f, 0.48f),
                        0.30f);
                    float fx = Mathf.Abs(((u + desloc / 4f) * 4f) % 1f - 0.5f);
                    float fy = Mathf.Abs((v * 5f) % 1f - 0.5f);
                    float rejunte = Mathf.Clamp01(
                        (Mathf.Max(fx, fy) - 0.43f) / 0.07f);
                    cor = Misturar(cor, new Color(0.22f, 0.22f, 0.20f),
                                   rejunte * 0.75f);
                }
                float centroGasto = Mathf.Clamp01(
                    (0.30f - Mathf.Abs(u - 0.5f)) / 0.30f);
                cor = Misturar(cor, pedra ? new Color(0.74f, 0.76f, 0.82f)
                                          : new Color(0.76f, 0.62f, 0.44f),
                               centroGasto * (pedra ? 0.22f : 0.12f));
                float borda = Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.36f) / 0.14f);
                cor = Misturar(cor, pedra ? new Color(0.24f, 0.26f, 0.32f)
                                          : new Color(0.30f, 0.22f, 0.14f),
                               borda * 0.78f);
                if (!pedra)
                {
                    float sulco = Mathf.Exp(
                        -Mathf.Pow(Mathf.Abs(u - 0.5f) - 0.20f, 2f) / 0.0012f);
                    cor *= 1f - sulco * 0.38f; // trilhas de roda visiveis
                }
                px[y * n + x] = cor;
            }
            Pontos(px, n, pedra ? 130 : 220, 2.0f,
                   pedra ? new[] { new Color(0.35f, 0.38f, 0.45f),
                                   new Color(0.95f, 0.97f, 1f) }
                         : new[] { new Color(0.55f, 0.50f, 0.45f),
                                   new Color(0.90f, 0.82f, 0.65f) },
                   semente + 2, 0.85f);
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
                                  new Color(0.42f, 0.30f, 0.18f),
                                  new Color(0.60f, 0.44f, 0.27f),
                                  new Color(0.76f, 0.58f, 0.38f));
                float tabua = (v * 6f) % 1f;
                int indiceTabua = Mathf.FloorToInt(v * 6f);
                cor *= indiceTabua % 2 == 0 ? 1.06f : 0.92f;
                float junta = Mathf.Clamp01(
                    (0.06f - Mathf.Min(tabua, 1f - tabua)) / 0.06f);
                cor *= 1f - junta * 0.60f;
                float veio = 0.5f + 0.5f * Mathf.Sin(
                    2f * Mathf.PI * 24f * u + Fbm(u, v, 4, 122, 3) * 9f);
                cor *= 0.92f + veio * 0.13f;
                float viga = Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.40f) / 0.10f);
                cor = Misturar(cor, new Color(0.34f, 0.24f, 0.14f), viga * 0.5f);
                px[y * n + x] = cor;
            }
            return Montar("madeira_ponte", n, px);
        }

        // Calcamento da praca: pedras em fileiras desencontradas com
        // rejunte escuro (grade divide o tile, entao repete fechado).
        static Texture2D Calcamento()
        {
            const int n = 256;
            const int celulas = 8;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                int cy = Mathf.FloorToInt(v * celulas);
                float desloc = (cy % 2) * 0.5f;
                int cx = Mathf.FloorToInt((u + desloc / celulas) * celulas);
                float tom = Hash(((cx % celulas) + celulas) % celulas, cy, 131);
                float t = tom * 0.7f + Fbm(u, v, 16, 132, 3) * 0.3f;
                Color cor = Rampa(t, new Color(0.52f, 0.46f, 0.38f),
                                  new Color(0.70f, 0.63f, 0.52f),
                                  new Color(0.88f, 0.81f, 0.68f));
                float fx = Mathf.Abs(((u + desloc / celulas) * celulas) % 1f - 0.5f);
                float fy = Mathf.Abs((v * celulas) % 1f - 0.5f);
                float rejunte = Mathf.Clamp01((Mathf.Max(fx, fy) - 0.44f) / 0.06f);
                cor = Misturar(cor, new Color(0.34f, 0.30f, 0.24f), rejunte * 0.65f);
                px[y * n + x] = cor;
            }
            return Montar("calcamento", n, px);
        }
    }
}
