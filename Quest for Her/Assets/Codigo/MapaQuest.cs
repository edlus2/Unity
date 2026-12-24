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
    // (gerado e verificado fora do Unity: 155 casas, tudo conectado,
    // rota final so pelo portao).
    // ------------------------------------------------------------------
    public class MapaQuest : MonoBehaviour
    {
        public List<CasaDados> Casas = new List<CasaDados>();
        public GameObject PortaPortao;
        public const float PortaFechadaY = 3.0f;
        public const float PortaAbertaY = -2.6f;

        readonly List<TextMesh> rotulos = new List<TextMesh>();
        Transform raizMapa;

        public CasaDados Casa(int id)
        {
            if (id < 0 || id >= Casas.Count) return Casas[0];
            return Casas[id];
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

            CriarLuzECeu();
            CriarTerrenos();
            CriarCaminhosECasas();
            CriarVilarejo();
            CriarPontosDeInteresse();
            CriarDecoracoes();
            CriarRotulosRegiao();
        }

        void CriarLuzECeu()
        {
            var luzGo = new GameObject("Sol");
            luzGo.transform.SetParent(raizMapa, false);
            luzGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            Light luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.15f;
            luz.color = new Color(1f, 0.96f, 0.88f);
            luz.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = new Color(0.55f, 0.60f, 0.68f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.95f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 230f;
        }

        void Disco(Vector3 centro, float raio, Color cor, float altura = 0.12f, float emissivo = 0f)
        {
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "Terreno",
                centro + new Vector3(0f, altura * 0.5f - 0.06f, 0f),
                new Vector3(raio * 2f, altura, raio * 2f), cor, emissivo);
        }

        void CriarTerrenos()
        {
            // Base geral
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ChaoBase",
                new Vector3(0f, -0.35f, 14f), new Vector3(205f, 0.5f, 225f),
                new Color(0.42f, 0.62f, 0.38f));
            // Mar ao sul (Ilhas) e biomas
            // Alturas levemente diferentes evitam piscar onde os discos se cruzam.
            Disco(new Vector3(0f, 0f, -52f), 36f, Catalogo.CoresRegiao[3], 0.06f);
            Disco(new Vector3(-47f, 0f, -36f), 32f, Catalogo.CoresRegiao[1], 0.14f);
            Disco(new Vector3(-47f, 0f, 36f), 32f, Catalogo.CoresRegiao[2], 0.14f);
            Disco(new Vector3(47f, 0f, -36f), 32f, Catalogo.CoresRegiao[4], 0.14f);
            Disco(new Vector3(47f, 0f, 36f), 32f, Catalogo.CoresRegiao[5], 0.14f);
            Disco(new Vector3(0f, 0f, 38f), 19f, new Color(0.48f, 0.52f, 0.45f), 0.15f); // pe da montanha
            Disco(new Vector3(0f, 0f, 76f), 31f, Catalogo.CoresRegiao[6], 0.14f);
            Disco(Vector3.zero, 19.5f, new Color(0.55f, 0.80f, 0.42f), 0.16f);          // vilarejo
            // Ilhas (areia + grama) sobre o mar
            Vector3[] ilhas =
            {
                new Vector3(-16f, 0f, -33f), new Vector3(-25f, 0f, -50f),
                new Vector3(7f, 0f, -47f), new Vector3(24f, 0f, -64f),
                new Vector3(-20f, 0f, -19f), new Vector3(18f, 0f, -40f)
            };
            float[] raios = { 13f, 10f, 14f, 11f, 7.5f, 9f };
            for (int i = 0; i < ilhas.Length; i++)
            {
                Disco(ilhas[i], raios[i], new Color(0.90f, 0.80f, 0.55f), 0.22f);
                Disco(ilhas[i], raios[i] * 0.78f, new Color(0.45f, 0.75f, 0.40f), 0.30f);
            }
            // Redemoinho das Ilhas (aneis achatados)
            for (int i = 0; i < 3; i++)
                Disco(new Vector3(2f, 0.02f + i * 0.02f, -60f), 4.2f - i * 1.1f,
                      i % 2 == 0 ? new Color(0.85f, 0.95f, 1f) : new Color(0.20f, 0.55f, 0.85f), 0.08f);
            // Pocas de lava no Vulcao
            var rng = new System.Random(777);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(-47f, 0f, -36f), 27f, 5f);
                Disco(p, 2.2f + (float)rng.NextDouble() * 2.4f,
                      new Color(1f, 0.42f, 0.08f), 0.10f, 0.85f);
            }
        }

        Color CorCaminho(int regiao)
        {
            switch (regiao)
            {
                case 1: return new Color(0.55f, 0.38f, 0.28f);
                case 2: return new Color(0.78f, 0.62f, 0.40f);
                case 3: return new Color(0.55f, 0.40f, 0.26f); // ponte de madeira
                case 4: return new Color(0.62f, 0.50f, 0.34f);
                case 5: return new Color(0.70f, 0.78f, 0.88f);
                case 6: return new Color(0.45f, 0.40f, 0.55f);
                default: return new Color(0.72f, 0.60f, 0.42f);
            }
        }

        Color CorCasa(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return new Color(0.85f, 0.25f, 0.22f);
                case TipoCasa.Evento: return new Color(0.95f, 0.80f, 0.20f);
                case TipoCasa.Bau: return new Color(0.75f, 0.52f, 0.20f);
                case TipoCasa.Neutra: return new Color(0.25f, 0.55f, 0.95f);
                case TipoCasa.EntradaVilarejo: return new Color(0.35f, 0.85f, 0.45f);
                case TipoCasa.Vilarejo: return new Color(0.95f, 0.95f, 0.90f);
                case TipoCasa.Arena: return new Color(0.95f, 0.55f, 0.15f);
                case TipoCasa.Subchefe: return new Color(0.55f, 0.10f, 0.12f);
                case TipoCasa.Portao: return new Color(0.55f, 0.30f, 0.90f);
                case TipoCasa.ChefeFinal: return new Color(0.15f, 0.10f, 0.30f);
                default: return Color.white;
            }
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

        void CriarCaminhosECasas()
        {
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
                    bool ponte = casa.regiao == 3 || Casa(vizinho).regiao == 3;
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "Caminho",
                        meio + new Vector3(0f, ponte ? 0.24f : 0.10f, 0f),
                        new Vector3(1.6f, 0.10f, comprimento),
                        CorCaminho(casa.regiao), 0f, new Vector3(0f, angulo, 0f));
                }
            }
            foreach (CasaDados casa in Casas)
            {
                TipoCasa tipo = casa.TipoEnum;
                bool especial = tipo == TipoCasa.Arena || tipo == TipoCasa.Subchefe ||
                                tipo == TipoCasa.Portao || tipo == TipoCasa.ChefeFinal ||
                                tipo == TipoCasa.Vilarejo;
                float raio = especial ? 1.55f : 1.05f;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "Casa" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.18f, 0f),
                    new Vector3(raio * 2f, 0.24f, raio * 2f), CorCasa(tipo),
                    especial ? 0.25f : 0f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "CasaCentro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.32f, 0f),
                    new Vector3(raio * 1.1f, 0.06f, raio * 1.1f), new Color(0.96f, 0.94f, 0.88f));
                CriarRotulo(SimboloCasa(tipo), casa.Posicao + new Vector3(0f, 1.15f, 0f),
                            0.055f, new Color(0.15f, 0.12f, 0.10f));
                if (!string.IsNullOrEmpty(casa.rotulo) &&
                    (especial || tipo == TipoCasa.EntradaVilarejo))
                {
                    CriarRotulo(casa.rotulo, casa.Posicao + new Vector3(0f, 3.4f, 0f),
                                0.085f, Color.white);
                }
            }
        }

        void CriarRotulo(string texto, Vector3 pos, float tamanho, Color cor)
        {
            if (string.IsNullOrEmpty(texto)) return;
            var go = new GameObject("Rotulo_" + texto);
            go.transform.SetParent(raizMapa, false);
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
            // Casas em volta do centro, deixando as saidas livres.
            float[] angulos = { 15f, 65f, 115f, 165f, 205f, 250f, 295f, 340f };
            Color[] telhados =
            {
                new Color(0.80f, 0.30f, 0.22f), new Color(0.35f, 0.50f, 0.80f),
                new Color(0.85f, 0.60f, 0.25f), new Color(0.45f, 0.65f, 0.35f)
            };
            for (int i = 0; i < angulos.Length; i++)
            {
                float rad = angulos[i] * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 16.5f, 0f, Mathf.Sin(rad) * 16.5f);
                float rotY = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                ModelosQuest.Casa(raizMapa, pos, rotY,
                    new Color(0.94f, 0.88f, 0.74f), telhados[i % telhados.Length], 1.15f);
            }
            // Fonte deslocada do centro (o heroi nasce no centro)
            Vector3 fonte = new Vector3(6.5f, 0f, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FonteBase",
                fonte + new Vector3(0f, 0.35f, 0f), new Vector3(3.2f, 0.7f, 3.2f),
                new Color(0.75f, 0.78f, 0.82f));
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FonteAgua",
                fonte + new Vector3(0f, 0.72f, 0f), new Vector3(2.8f, 0.10f, 2.8f),
                new Color(0.35f, 0.70f, 0.95f), 0.25f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FontePilar",
                fonte + new Vector3(0f, 1.1f, 0f), new Vector3(0.35f, 1.4f, 0.35f),
                new Color(0.75f, 0.78f, 0.82f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FonteTopo",
                fonte + new Vector3(0f, 1.95f, 0f), new Vector3(0.55f, 0.55f, 0.55f),
                new Color(0.55f, 0.85f, 1f), 0.5f);
            // Barracas de mercado e lampioes
            for (int i = 0; i < 4; i++)
            {
                float rad = (22f + i * 90f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 15.5f, 0f, Mathf.Sin(rad) * 15.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "Barraca",
                    pos + new Vector3(0f, 0.7f, 0f), new Vector3(2.4f, 1.4f, 1.6f),
                    new Color(0.70f, 0.52f, 0.34f));
                ModelosQuest.Cone(raizMapa, "Toldo", pos + new Vector3(0f, 1.4f, 0f),
                    1.9f, 1.0f, telhados[i % telhados.Length], 4);
            }
            for (int i = 0; i < 6; i++)
            {
                float rad = (30f + i * 60f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 7f, 0f, Mathf.Sin(rad) * 7f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "LampiaoPoste",
                    pos + new Vector3(0f, 1.1f, 0f), new Vector3(0.14f, 2.2f, 0.14f),
                    new Color(0.30f, 0.28f, 0.30f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Lampiao",
                    pos + new Vector3(0f, 2.35f, 0f), new Vector3(0.42f, 0.42f, 0.42f),
                    new Color(1f, 0.88f, 0.55f), 0.9f);
            }
            // Modelo trocavel opcional do vilarejo (centro decorativo)
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Vilarejo_Centro", 6f, "Vilarejo_Centro");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = new Vector3(-6.5f, 0f, 0f);
            }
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

            chefe = AcharCasa(TipoCasa.Subchefe, 1);
            if (chefe != null)
                ModelosQuest.Castelo(raizMapa, AtrasDaCasa(chefe, 10f, out rotY), rotY,
                    new Color(0.30f, 0.24f, 0.24f), new Color(0.85f, 0.30f, 0.12f), 1.15f);
            chefe = AcharCasa(TipoCasa.Subchefe, 2);
            if (chefe != null) CriarTemploEsfinge(AtrasDaCasa(chefe, 11f, out rotY), rotY);
            chefe = AcharCasa(TipoCasa.Subchefe, 3);
            if (chefe != null)
                ModelosQuest.Castelo(raizMapa, AtrasDaCasa(chefe, 10f, out rotY), rotY,
                    new Color(0.55f, 0.58f, 0.62f), new Color(0.20f, 0.40f, 0.70f), 1.1f);
            chefe = AcharCasa(TipoCasa.Subchefe, 4);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 9f, out rotY);
                ModelosQuest.Arvore(raizMapa, pos, 3.4f, new Color(0.25f, 0.65f, 0.30f), false);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OrbeArvore",
                    pos + new Vector3(0f, 6.5f, 0f), new Vector3(1.1f, 1.1f, 1.1f),
                    new Color(0.55f, 1f, 0.60f), 1.0f);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 5);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 10f, out rotY);
                ModelosQuest.Castelo(raizMapa, pos, rotY,
                    new Color(0.88f, 0.94f, 1f), new Color(0.45f, 0.70f, 0.98f), 1.2f);
                ModelosQuest.Cone(raizMapa, "EspiraoGelo", pos + new Vector3(0f, 9f, 0f),
                    1.6f, 7f, new Color(0.75f, 0.92f, 1f), 8, 0.35f);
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
                ModelosQuest.Castelo(raizMapa, final.Posicao + new Vector3(0f, 0f, 13f), 180f,
                    new Color(0.16f, 0.13f, 0.28f), new Color(0.45f, 0.20f, 0.75f), 1.7f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OlhoFortaleza",
                    final.Posicao + new Vector3(0f, 13f, 9f), new Vector3(1.6f, 1.6f, 1.6f),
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
            ModelosQuest.Cone(t, "PiramideTemplo", new Vector3(0f, 0f, -3f), 7.5f, 8f, pedra, 4)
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
            Vector3 centro = AtrasDaCasa(arena, 7.5f, out rotArena);
            for (int i = 0; i < 14; i++)
            {
                float rad = i * Mathf.PI * 2f / 14f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 5.2f, 0f, Mathf.Sin(rad) * 5.2f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ColiseuParede",
                    pos + new Vector3(0f, 1.5f, 0f), new Vector3(2.3f, 3f, 0.7f),
                    new Color(0.72f, 0.58f, 0.44f), 0f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        void CriarRuinas(CasaDados arena, Color pedra)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 7.5f, out rotArena);
            var rng = new System.Random(arena.id * 31 + 7);
            for (int i = 0; i < 7; i++)
            {
                float rad = i * Mathf.PI * 2f / 7f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 5f, 0f, Mathf.Sin(rad) * 5f);
                float altura = 1.6f + (float)rng.NextDouble() * 2.6f;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "ColunaRuina",
                    pos + new Vector3(0f, altura * 0.5f, 0f), new Vector3(0.9f, altura, 0.9f), pedra);
            }
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoRuina",
                centro + new Vector3(0f, 4.4f, -5f), new Vector3(6.5f, 0.8f, 1f), pedra);
        }

        void CriarFarol(CasaDados arena)
        {
            if (arena == null) return;
            Vector3 pos = arena.Posicao + new Vector3(-4.5f, 0f, -3f);
            for (int i = 0; i < 4; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FarolFaixa",
                    pos + new Vector3(0f, 1.1f + i * 2.2f, 0f),
                    new Vector3(2.4f - i * 0.25f, 2.2f, 2.4f - i * 0.25f),
                    i % 2 == 0 ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.85f, 0.25f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FarolLuz",
                pos + new Vector3(0f, 9.6f, 0f), new Vector3(1.1f, 1.1f, 1.1f),
                new Color(1f, 0.92f, 0.55f), 1.2f);
            ModelosQuest.Cone(raizMapa, "FarolTelhado", pos + new Vector3(0f, 10.1f, 0f),
                1.3f, 1.6f, new Color(0.30f, 0.32f, 0.40f), 10);
        }

        void CriarAnfiteatroGelo(CasaDados arena)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 7.5f, out rotArena);
            for (int i = 0; i < 12; i++)
            {
                float rad = i * Mathf.PI * 2f / 12f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 5.2f, 0f, Mathf.Sin(rad) * 5.2f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BlocoGelo",
                    pos + new Vector3(0f, 1.1f, 0f), new Vector3(2.5f, 2.2f, 0.9f),
                    new Color(0.80f, 0.92f, 1f), 0.20f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        void CriarPortao()
        {
            CasaDados portao = AcharCasa(TipoCasa.Portao, 6);
            if (portao == null) return;
            Vector3 centro = portao.Posicao;
            Color pedra = new Color(0.32f, 0.30f, 0.40f);
            // Muralha para os dois lados
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "MuralhaE",
                centro + new Vector3(-13f, 2.6f, 0f), new Vector3(17f, 5.2f, 1.6f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "MuralhaD",
                centro + new Vector3(13f, 2.6f, 0f), new Vector3(17f, 5.2f, 1.6f), pedra);
            ModelosQuest.Torre(raizMapa, centro + new Vector3(-4.6f, 0f, 0f),
                pedra, new Color(0.45f, 0.20f, 0.75f), 8.5f, 1.7f);
            ModelosQuest.Torre(raizMapa, centro + new Vector3(4.6f, 0f, 0f),
                pedra, new Color(0.45f, 0.20f, 0.75f), 8.5f, 1.7f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoPortao",
                centro + new Vector3(0f, 6.6f, 0f), new Vector3(11f, 1.4f, 1.8f), pedra);
            // Porta que desce ao abrir (referencia guardada p/ animacao)
            PortaPortao = ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "PortaDas5Chaves",
                centro + new Vector3(0f, PortaFechadaY, 0f), new Vector3(6.4f, 6f, 0.7f),
                new Color(0.22f, 0.16f, 0.34f));
            for (int i = 0; i < 5; i++)
            {
                ModelosQuest.Primitivo(PrimitiveType.Sphere, PortaPortao.transform, "Fechadura" + i,
                    new Vector3(-0.36f + i * 0.18f, 0.05f, -0.62f),
                    new Vector3(0.09f, 0.09f, 0.09f), Catalogo.CoresChave[i], 0.8f);
            }
            // Modelo trocavel opcional do portao (decorativo, ao lado)
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Portao_CincoChaves", 9f, "Portao_CincoChaves");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = centro + new Vector3(15f, 0f, 4f);
            }
        }

        void CriarMontanhas()
        {
            // Vulcao grande a oeste da regiao de lava
            ModelosQuest.Cone(raizMapa, "VulcaoGrande", new Vector3(-76f, 0f, -44f),
                13f, 17f, new Color(0.32f, 0.26f, 0.26f), 14);
            Disco(new Vector3(-76f, 16.4f, -44f), 3.4f, new Color(1f, 0.45f, 0.10f), 0.5f, 1.0f);
            ModelosQuest.Cone(raizMapa, "VulcaoMenor", new Vector3(-38f, 0f, -58f),
                8f, 10f, new Color(0.36f, 0.30f, 0.30f), 12);
            Disco(new Vector3(-38f, 9.5f, -58f), 2.1f, new Color(1f, 0.45f, 0.10f), 0.4f, 1.0f);
            // Montanhas das Sombras (norte) e do Gelo (nordeste)
            var rng = new System.Random(4242);
            for (int i = 0; i < 9; i++)
            {
                float x = -44f + i * 11f + (float)rng.NextDouble() * 4f;
                float altura = 13f + (float)rng.NextDouble() * 9f;
                ModelosQuest.Cone(raizMapa, "MontanhaSombra", new Vector3(x, 0f, 104f),
                    8f + (float)rng.NextDouble() * 4f, altura,
                    new Color(0.30f, 0.28f, 0.42f), 9);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = 34f + i * 10f;
                float altura = 10f + (float)rng.NextDouble() * 7f;
                ModelosQuest.Cone(raizMapa, "MontanhaGelo", new Vector3(x, 0f, 70f),
                    7f + (float)rng.NextDouble() * 3f, altura,
                    new Color(0.90f, 0.95f, 1f), 9);
            }
            // Dunas do Deserto
            for (int i = 0; i < 7; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(-47f, 0f, 36f), 28f, 6f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Duna",
                    p + new Vector3(0f, -0.6f, 0f),
                    new Vector3(9f + (float)rng.NextDouble() * 7f, 2.6f, 6f),
                    new Color(0.93f, 0.79f, 0.52f));
            }
        }

        Vector3 PontoNoBioma(System.Random rng, Vector3 centro, float raio, float longeDasCasas)
        {
            for (int tentativa = 0; tentativa < 40; tentativa++)
            {
                double ang = rng.NextDouble() * Mathf.PI * 2.0;
                double dist = Mathf.Sqrt((float)rng.NextDouble()) * raio;
                Vector3 p = centro + new Vector3((float)(System.Math.Cos(ang) * dist), 0f,
                                                 (float)(System.Math.Sin(ang) * dist));
                bool ok = true;
                foreach (CasaDados casa in Casas)
                {
                    float dx = casa.x - p.x;
                    float dz = casa.z - p.z;
                    if (dx * dx + dz * dz < longeDasCasas * longeDasCasas) { ok = false; break; }
                }
                if (ok) return p;
            }
            return centro + new Vector3(raio, 0f, 0f);
        }

        void CriarDecoracoes()
        {
            var rng = new System.Random(20261224);
            // Vulcao: pedras escuras, arvores mortas, cristais de lava
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(-47f, 0f, -36f), 29f, 4.4f);
                int sorte = rng.Next(3);
                if (sorte == 0) ModelosQuest.Pedra(raizMapa, p, 0.8f + (float)rng.NextDouble(), new Color(0.28f, 0.24f, 0.24f));
                else if (sorte == 1) ModelosQuest.Arvore(raizMapa, p, 0.9f, new Color(0.25f, 0.20f, 0.18f), true);
                else ModelosQuest.Cone(raizMapa, "CristalLava", p, 0.45f, 1.6f, new Color(1f, 0.50f, 0.12f), 6, 0.8f);
            }
            // Deserto: cactos, palmeiras, pedras de areia, piramides pequenas
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(-47f, 0f, 36f), 29f, 4.4f);
                int sorte = rng.Next(4);
                if (sorte == 0) CriarCacto(p);
                else if (sorte == 1) CriarPalmeira(p);
                else if (sorte == 2) ModelosQuest.Pedra(raizMapa, p, 0.7f + (float)rng.NextDouble(), new Color(0.82f, 0.68f, 0.45f));
                else ModelosQuest.Cone(raizMapa, "PiramidePequena", p, 2.4f, 2.6f, new Color(0.88f, 0.74f, 0.50f), 4)
                        .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            // Ilhas: palmeiras e pedras nas ilhas, barcos no mar
            Vector3[] ilhas =
            {
                new Vector3(-16f, 0f, -33f), new Vector3(-25f, 0f, -50f),
                new Vector3(7f, 0f, -47f), new Vector3(24f, 0f, -64f),
                new Vector3(-20f, 0f, -19f), new Vector3(18f, 0f, -40f)
            };
            for (int i = 0; i < 20; i++)
            {
                Vector3 centro = ilhas[rng.Next(ilhas.Length)];
                Vector3 p = PontoNoBioma(rng, centro, 8f, 4.2f);
                if (rng.Next(2) == 0) CriarPalmeira(p);
                else ModelosQuest.Pedra(raizMapa, p, 0.6f + (float)rng.NextDouble() * 0.7f, new Color(0.60f, 0.62f, 0.65f));
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = new Vector3(-18f + i * 13f, 0f, -66f + (i % 2) * 22f);
                CriarBarco(p, rng.Next(360));
            }
            // Floresta: arvores, cogumelos, flores
            for (int i = 0; i < 42; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(47f, 0f, -36f), 29f, 4.2f);
                int sorte = rng.Next(4);
                if (sorte <= 1)
                    ModelosQuest.Arvore(raizMapa, p, 0.9f + (float)rng.NextDouble() * 0.7f,
                        new Color(0.20f + (float)rng.NextDouble() * 0.15f, 0.55f, 0.28f), rng.Next(3) == 0);
                else if (sorte == 2) CriarCogumelo(p);
                else ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Flor",
                        p + new Vector3(0f, 0.35f, 0f), new Vector3(0.5f, 0.5f, 0.5f),
                        new Color(0.95f, 0.55f + (float)rng.NextDouble() * 0.3f, 0.75f), 0.3f);
            }
            // Gelo: pinheiros nevados, cristais, pedras de neve
            for (int i = 0; i < 30; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(47f, 0f, 36f), 29f, 4.4f);
                int sorte = rng.Next(3);
                if (sorte == 0) ModelosQuest.Arvore(raizMapa, p, 0.9f + (float)rng.NextDouble() * 0.6f, new Color(0.55f, 0.75f, 0.70f), true);
                else if (sorte == 1) ModelosQuest.Cone(raizMapa, "CristalGelo", p, 0.55f, 2.2f, new Color(0.70f, 0.92f, 1f), 6, 0.45f);
                else ModelosQuest.Pedra(raizMapa, p, 0.8f + (float)rng.NextDouble(), new Color(0.92f, 0.96f, 1f));
            }
            // Sombras: arvores mortas, cristais roxos, pedras escuras
            for (int i = 0; i < 28; i++)
            {
                Vector3 p = PontoNoBioma(rng, new Vector3(0f, 0f, 74f), 27f, 4.4f);
                int sorte = rng.Next(3);
                if (sorte == 0) ModelosQuest.Arvore(raizMapa, p, 1f, new Color(0.20f, 0.16f, 0.30f), true);
                else if (sorte == 1) ModelosQuest.Cone(raizMapa, "CristalSombra", p, 0.5f, 2f, new Color(0.65f, 0.35f, 1f), 6, 0.8f);
                else ModelosQuest.Pedra(raizMapa, p, 0.8f + (float)rng.NextDouble(), new Color(0.30f, 0.28f, 0.40f));
            }
            // Arredores do vilarejo: arvores e flores
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = PontoNoBioma(rng, Vector3.zero, 18f, 4.6f);
                if (p.magnitude < 13.5f) continue;
                ModelosQuest.Arvore(raizMapa, p, 0.85f, new Color(0.35f, 0.70f, 0.35f), rng.Next(2) == 0);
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

        void CriarRotulosRegiao()
        {
            CriarRotulo("VILAREJO INICIAL", new Vector3(0f, 9f, 0f), 0.16f, Color.white);
            CriarRotulo("1. VULCÃO", new Vector3(-47f, 10f, -36f), 0.18f, new Color(1f, 0.75f, 0.55f));
            CriarRotulo("2. DESERTO", new Vector3(-47f, 10f, 36f), 0.18f, new Color(1f, 0.92f, 0.70f));
            CriarRotulo("3. ILHAS DA TEMPESTADE", new Vector3(0f, 10f, -52f), 0.16f, new Color(0.80f, 0.92f, 1f));
            CriarRotulo("4. FLORESTA ANCIÃ", new Vector3(47f, 10f, -36f), 0.18f, new Color(0.80f, 1f, 0.80f));
            CriarRotulo("5. REINO DE GELO", new Vector3(47f, 10f, 36f), 0.18f, Color.white);
            CriarRotulo("6. REINO DAS SOMBRAS", new Vector3(0f, 12f, 80f), 0.18f, new Color(0.85f, 0.70f, 1f));
        }
    }
}
