using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Roleta 3D embaixo da tela (Lote 2; giro refeito no Lote 11):
    // disco colorido com segmentos 1-6 e ponteiro dourado no topo,
    // preso a camera para ficar sempre visivel na parte inferior
    // durante o mapa. A moldura bonita (faixa do titulo, aro de
    // madeira/dourado, gema-ponteiro e placa GIRAR) e a imagem
    // MolduraRoleta.png do HUD, com o centro vazado: o disco daqui
    // gira DENTRO dela. Sem a imagem extraida, o aro/contas/
    // engrenagens 3D daqui continuam sendo a moldura por codigo
    // (fallback intacto, nada muda de lugar).
    //
    // Giro (Lote 11): GirarPara(valor, aoTique, aoParar) gira 5+
    // voltas em ~3 s com desaceleracao longa (ease-out quartico:
    // sai rapido e vai "crepitando" devagar no fim), tique a cada
    // pino de segmento que passa pelo ponteiro (o ponteiro treme
    // junto, como lingueta de roleta de verdade) e para EXATAMENTE
    // com o segmento do valor sorteado sob o ponteiro, com o
    // numero vencedor pulsando. Quem chama decide os sons pelos
    // callbacks (aoTique recebe a velocidade relativa 0..1).
    //
    // Disco colorido (Lote 12, foto do Edlu: "roleta toda branca"):
    // a causa era o fundo creme (filete) com a frente em z=-0,002,
    // NA FRENTE do plano dos segmentos (z=0) -- ele cobria as 6
    // fatias coloridas e so apareciam os numeros e o cubo. Agora
    // a ordem em Z e garantida por medida: segmentos em z=-0,010,
    // fundo escuro atras (frente em z=+0,015) e aro mais atras
    // ainda; fundo escuro de proposito, para nunca existir disco
    // branco em caminho nenhum. Cada numero tem a sua cor viva
    // desenhada POR CODIGO (fallback completo, sem zip nenhum).
    // Se existir Assets/Resources/Interface/DiscoRoleta.png (zip
    // QuestForHer_Roleta.zip, vale o mais recente), as fatias usam
    // essa imagem (so as fatias coloridas, SEM numeros pintados:
    // os numeros sao sempre do codigo, uma vez so, nos dois
    // caminhos). As UVs dos segmentos ja mapeiam o disco inteiro
    // na imagem: fatia do valor v cai sobre a fatia v da imagem.
    //
    // Numeros padrao (Lote 13, foto do Edlu: "uns estao preto e
    // outros branco"): a cor ja era a mesma nos 6 (branco com
    // contorno escuro); o que variava era a ORDEM DE DESENHO das
    // 9 copias transparentes de cada numero. O contorno ficava
    // so 0,004 atras do branco, com deslocamentos de 0,009 no
    // plano do disco: parado no 2, a copia diagonal do contorno
    // do 4 e do 6 ficava mais PERTO da camera (distancia
    // euclidiana) que o branco e era desenhada por cima dele --
    // numero escuro com uma lua branca escapando na borda,
    // exatamente a foto. Agora a camada e garantida duas vezes:
    // sortingOrder explicito (contorno 20, preenchimento 21,
    // iguais nos 6 numeros) e separacao em Z de 0,028 entre
    // contorno e preenchimento, maior que qualquer deslocamento
    // no plano. Vencedor continua pulsando so na escala, sem
    // mudar cor nenhuma.
    // ------------------------------------------------------------------
    public class RoletaQuest : MonoBehaviour
    {
        Transform disco;
        Transform ponteiroPivo;
        readonly Transform[] numeros = new Transform[6];
        readonly MeshRenderer[] segmentos = new MeshRenderer[6];
        int valorDestacado = -1;
        float anguloPonteiro;       // tremida da lingueta (graus)
        float velocidadePonteiro;
        // Imagem do disco (Lote 12): null = fatias coloridas por
        // codigo. Dois materiais proprios (normal e destaque do
        // vencedor) para nao mexer no cache compartilhado.
        Material materialDiscoImagem;
        Material materialDiscoDestaque;
        public float Rotacao { get; private set; }
        public bool Girando { get; private set; }

        // Uma cor viva por numero (pedido do Edlu: "cada numero
        // com fundo colorido"). Sao as MESMAS cores pintadas nas
        // fatias do DiscoRoleta.png do zip: com ou sem imagem, o
        // 1 e vermelho, o 2 laranja, e assim por diante.
        static readonly Color[] CoresSegmento =
        {
            new Color(0.90f, 0.22f, 0.18f), // 1 vermelho
            new Color(0.96f, 0.48f, 0.05f), // 2 laranja
            new Color(0.98f, 0.75f, 0.08f), // 3 amarelo
            new Color(0.15f, 0.69f, 0.29f), // 4 verde
            new Color(0.12f, 0.45f, 0.92f), // 5 azul
            new Color(0.54f, 0.26f, 0.86f)  // 6 roxo
        };

        public void Construir(Camera cam)
        {
            transform.SetParent(cam.transform, false);
            // Lote 7 (foto do Play: roleta gigante cobrindo heroi e
            // caminho): bem menor e mais baixa, casando com o vazado
            // da MolduraRoleta do HUD. Com FOV 46 a 2,35 m, escala
            // 0,50 da diametro de ~19% da altura da tela (antes ~34%)
            // e y -0,78 poe o centro a ~89% da altura: metade de
            // baixo atras da placa GIRAR e fora da tela, topo do aro
            // a ~79%, longe do centro e de quem anda. O vazado da
            // MolduraRoleta nova (Lote 11) foi desenhado em volta
            // destas mesmas medidas: nao mexer sem refazer a imagem.
            transform.localPosition = new Vector3(0f, -0.78f, 2.35f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.50f;

            Color madeira = new Color(0.42f, 0.28f, 0.16f);
            Color dourado = new Color(0.95f, 0.78f, 0.30f);

            // Aro de madeira + fundo atras do disco. ORDEM EM Z
            // (camera em -Z: menor z = mais perto). Lote 12: o
            // fundo antigo era creme com frente em z=-0,002, na
            // frente dos segmentos (z=0), e cobria as cores -- a
            // roleta "toda branca" da foto. Agora, medido:
            //   segmentos coloridos  z = -0,010 (plano)
            //   fundo escuro          centro z=0,030, espessura
            //                         0,03 -> frente em z=+0,015
            //   aro de madeira        centro z=0,048, espessura
            //                         0,05 -> frente em z=+0,023
            // Fundo MARROM ESCURO de proposito: ele so aparece nas
            // folgas de 4 graus entre fatias (le como divisoria) e
            // garante que nao existe caminho com disco branco.
            var aro = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Aro",
                new Vector3(0f, 0f, 0.048f), new Vector3(0.78f, 0.05f, 0.78f), madeira);
            aro.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var filete = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Filete",
                new Vector3(0f, 0f, 0.030f), new Vector3(0.71f, 0.03f, 0.71f),
                new Color(0.30f, 0.18f, 0.10f), 0.15f);
            filete.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            PrepararImagemDisco();

            disco = new GameObject("Disco").transform;
            disco.SetParent(transform, false);

            for (int i = 0; i < 6; i++)
            {
                float angCentro = i * 60f; // graus a partir do topo, sentido horario
                CriarSegmento(i, angCentro);
                CriarDivisoriaEPino(angCentro + 30f, dourado);
                CriarNumero(i, angCentro);
            }

            // Cubo central dourado com estrela
            var cubo = ModelosQuest.Primitivo(PrimitiveType.Cylinder, disco, "Cubo",
                new Vector3(0f, 0f, -0.03f), new Vector3(0.20f, 0.05f, 0.20f), dourado, 0.45f);
            cubo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, disco, "CuboCentro",
                new Vector3(0f, 0f, -0.065f), new Vector3(0.09f, 0.09f, 0.09f),
                new Color(0.90f, 0.30f, 0.35f), 0.7f);

            // Aro ornamentado: contas douradas em volta + gema no topo
            for (int i = 0; i < 18; i++)
            {
                float ang = i * Mathf.PI * 2f / 18f;
                ModelosQuest.Primitivo(PrimitiveType.Sphere, transform, "Conta" + i,
                    new Vector3(Mathf.Sin(ang), Mathf.Cos(ang), -0.02f) * 0.415f,
                    new Vector3(0.055f, 0.055f, 0.055f),
                    i % 3 == 0 ? new Color(0.35f, 0.75f, 0.98f) : dourado, 0.7f);
            }
            // Engrenagens decorativas nas laterais inferiores
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var engrenagem = ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    transform, "Engrenagem" + lado,
                    new Vector3(lado * 0.52f, -0.30f, 0.03f),
                    new Vector3(0.30f, 0.05f, 0.30f),
                    new Color(0.72f, 0.54f, 0.22f), 0.35f);
                engrenagem.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int dente = 0; dente < 8; dente++)
                {
                    float ang = dente * Mathf.PI / 4f;
                    ModelosQuest.Primitivo(PrimitiveType.Cube, transform,
                        "Dente" + lado + "_" + dente,
                        new Vector3(lado * 0.52f + Mathf.Sin(ang) * 0.17f,
                                    -0.30f + Mathf.Cos(ang) * 0.17f, 0.03f),
                        new Vector3(0.07f, 0.07f, 0.05f),
                        new Color(0.72f, 0.54f, 0.22f), 0.35f,
                        new Vector3(0f, 0f, -ang * Mathf.Rad2Deg));
                }
            }
            // Sem texto 3D ROLETA: o titulo vai uma vez so, no HUD,
            // sobre a faixa da MolduraRoleta (antes o TextMesh
            // aparecia fantasma atras da faixa, duplicado).
            // Gema azul no topo do aro
            ModelosQuest.Primitivo(PrimitiveType.Sphere, transform, "GemaTopo",
                new Vector3(0f, 0.435f, -0.06f), new Vector3(0.09f, 0.13f, 0.06f),
                new Color(0.30f, 0.80f, 1.00f), 1.0f);

            // Ponteiro dourado fixo no topo, apontando para baixo,
            // pendurado num pivo: a cada pino que passa no giro ele
            // e empurrado e volta tremendo (lingueta de roleta).
            // Com a MolduraRoleta nova, a ponta dele aparece logo
            // abaixo da gema vermelha da imagem, na mesma vertical:
            // gema (imagem) + ponteiro (3D) leem como uma peca so.
            ponteiroPivo = new GameObject("PonteiroPivo").transform;
            ponteiroPivo.SetParent(transform, false);
            ponteiroPivo.localPosition = new Vector3(0f, 0.47f, -0.04f);
            ModelosQuest.Cone(ponteiroPivo, "Ponteiro",
                new Vector3(0f, -0.075f, 0f),
                0.075f, 0.20f, dourado, 10, 0.8f)
                .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, ponteiroPivo,
                "PonteiroBase", Vector3.zero,
                new Vector3(0.10f, 0.10f, 0.10f),
                new Color(0.85f, 0.25f, 0.28f), 0.6f);

            DefinirRotacao(0f);
        }

        // Estilo UNICO dos numeros 1-6 (Lote 13): preenchimento
        // branco puro com contorno escuro grosso, o mesmo nos 6,
        // no vencedor e nos demais. Medido (contraste WCAG
        // contra cada fatia): branco sozinho some no amarelo do
        // 3 (1,67) e escuro sozinho enfraquece no roxo do 6
        // (3,24); juntos, toda fatia tem uma borda forte (pior
        // caso 4,24 no vermelho) e a borda branco x contorno e
        // 17,5 -- le na TV sobre qualquer cor.
        static readonly Color CorNumeroPreenchimento = Color.white;
        static readonly Color CorNumeroContorno =
            new Color(0.13f, 0.08f, 0.16f);
        // Camadas de desenho dos numeros (Lote 13): contorno
        // sempre atras do preenchimento, por sortingOrder e nao
        // pela distancia a camera (era ela que invertia o 4 e o
        // 6 na foto). Iguais nos 6 numeros.
        const int OrdemDesenhoContorno = 20;
        const int OrdemDesenhoPreenchimento = 21;

        // Numero do segmento (fica em pe quando para no ponteiro).
        void CriarNumero(int indice, float angCentro)
        {
            float rad = angCentro * Mathf.Deg2Rad;
            Vector3 posNum = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f)
                             * 0.222f;
            posNum.z = -0.045f; // na frente das fatias (z=-0,010)
            var goNum = new GameObject("Numero" + (indice + 1));
            goNum.transform.SetParent(disco, false);
            goNum.transform.localPosition = posNum;
            goNum.transform.localRotation = Quaternion.Euler(0f, 0f, -angCentro);
            numeros[indice] = goNum.transform;
            // Contorno escuro grosso: 8 copias deslocadas no
            // plano do disco, TODAS atras do preenchimento por
            // duas garantias (Lote 13): sortingOrder menor e
            // z=+0,014 (preenchimento em z=-0,014; separacao de
            // 0,028, bem maior que o deslocamento de 0,009 que
            // antes invertia a ordem pela distancia a camera).
            // Contorno em z local -0,031 continua na frente das
            // fatias (z=-0,010) e das divisorias (frente -0,028).
            float d = 0.009f;
            Vector2[] deslocamentos =
            {
                new Vector2(-d, 0f), new Vector2(d, 0f),
                new Vector2(0f, -d), new Vector2(0f, d),
                new Vector2(-d, -d), new Vector2(d, -d),
                new Vector2(-d, d), new Vector2(d, d)
            };
            foreach (Vector2 deslocamento in deslocamentos)
            {
                CriarTextoNumero(goNum.transform, indice,
                    new Vector3(deslocamento.x, deslocamento.y, 0.014f),
                    CorNumeroContorno, OrdemDesenhoContorno, "Contorno");
            }
            CriarTextoNumero(goNum.transform, indice,
                             new Vector3(0f, 0f, -0.014f),
                             CorNumeroPreenchimento,
                             OrdemDesenhoPreenchimento, "Preenchimento");
        }

        void CriarTextoNumero(Transform pai, int indice, Vector3 pos,
                              Color cor, int ordemDesenho, string nome)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = (indice + 1).ToString();
            tm.fontSize = 84;
            tm.characterSize = 0.030f; // maior p/ TV (Lote 12)
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = cor;
            tm.fontStyle = FontStyle.Bold;
            // Ordem de desenho explicita (Lote 13): sem isto, as
            // copias transparentes do numero se ordenam pela
            // distancia a camera e o contorno cobre o branco
            // nos numeros de baixo do disco (4 e 6 na foto).
            MeshRenderer renderizador = go.GetComponent<MeshRenderer>();
            if (renderizador != null)
                renderizador.sortingOrder = ordemDesenho;
        }

        // Filete dourado entre segmentos + pino na beirada: e o
        // pino que "bate" no ponteiro a cada 60 graus do giro
        // (tique e tremida sincronizados com o que se ve).
        void CriarDivisoriaEPino(float angGraus, Color dourado)
        {
            float rad = angGraus * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
            var filete = ModelosQuest.Primitivo(PrimitiveType.Cube, disco,
                "Divisoria" + Mathf.RoundToInt(angGraus),
                dir * 0.215f + new Vector3(0f, 0f, -0.022f),
                new Vector3(0.014f, 0.25f, 0.012f),
                new Color(0.98f, 0.92f, 0.78f), 0.35f);
            filete.transform.localRotation =
                Quaternion.Euler(0f, 0f, -angGraus);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, disco,
                "Pino" + Mathf.RoundToInt(angGraus),
                dir * 0.345f + new Vector3(0f, 0f, -0.025f),
                new Vector3(0.038f, 0.038f, 0.038f), dourado, 0.8f);
        }

        void CriarSegmento(int indice, float angCentroGraus)
        {
            // Fatia de 56 graus (folga de 4) com raio 0.34, no plano XY.
            const float raio = 0.34f;
            const int passos = 10;
            float inicio = (angCentroGraus - 28f) * Mathf.Deg2Rad;
            float fim = (angCentroGraus + 28f) * Mathf.Deg2Rad;
            var vertices = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var triangulos = new List<int>();
            for (int i = 0; i <= passos; i++)
            {
                float ang = Mathf.Lerp(inicio, fim, (float)i / passos);
                // angulo a partir do topo, sentido horario
                vertices.Add(new Vector3(Mathf.Sin(ang), Mathf.Cos(ang), 0f) * raio);
                uvs.Add(new Vector2(0.5f + Mathf.Sin(ang) * 0.5f,
                                    0.5f + Mathf.Cos(ang) * 0.5f));
            }
            for (int i = 0; i < passos; i++)
            {
                // Ordem invertida de proposito: a face visivel olha para
                // -Z (para a camera). Do jeito anterior os segmentos
                // eram descartados por backface e so aparecia o fundo
                // dourado -- a roleta "toda amarela" da foto.
                triangulos.Add(0);
                triangulos.Add(i + 1);
                triangulos.Add(i + 2);
            }
            var mesh = new Mesh();
            mesh.name = "SegmentoRoleta" + (indice + 1);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangulos, 0);
            // Normais explicitas para a camera (-Z): a fatia recebe
            // luz como uma folha de frente, sem depender da ordem
            // dos triangulos (e o material ja e dupla face, _Cull
            // desligado no ModelosQuest.Mat).
            var normais = new List<Vector3>();
            for (int i = 0; i < vertices.Count; i++)
                normais.Add(new Vector3(0f, 0f, -1f));
            mesh.SetNormals(normais);
            mesh.RecalculateBounds();

            var go = new GameObject("Segmento" + (indice + 1));
            go.transform.SetParent(disco, false);
            // z=-0,010: na frente do fundo escuro (frente +0,015)
            // com folga de sobra -- foi a falta disto que deixou a
            // roleta branca na foto do Lote 12.
            go.transform.localPosition = new Vector3(0f, 0f, -0.010f);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material matSeg = MaterialSegmento(indice, false);
            if (matSeg != null) mr.sharedMaterial = matSeg;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            segmentos[indice] = mr;
        }

        // Material da fatia: imagem DiscoRoleta.png se ela existir
        // (as UVs da fatia ja apontam para a fatia certa da
        // imagem), senao a cor viva do numero por codigo. Nos dois
        // caminhos a fatia e colorida -- nunca branca.
        Material MaterialSegmento(int indice, bool destaque)
        {
            if (materialDiscoImagem != null)
                return destaque ? materialDiscoDestaque
                                : materialDiscoImagem;
            if (destaque)
            {
                Color clara = Color.Lerp(CoresSegmento[indice],
                                         Color.white, 0.35f);
                return ModelosQuest.Mat(clara, 0.95f);
            }
            // Emissivo alto: a cor fica viva mesmo com o sol do
            // mapa de costas para o disco preso a camera.
            return ModelosQuest.Mat(CoresSegmento[indice], 0.70f);
        }

        // Le Resources/Interface/DiscoRoleta (zip da roleta) uma
        // vez na construcao. Sem o PNG (ou sem shader compativel),
        // fica null e valem as fatias coloridas por codigo. A
        // imagem tem SO as fatias (sem numeros pintados): quem
        // escreve os numeros e sempre o codigo, uma vez so.
        void PrepararImagemDisco()
        {
            materialDiscoImagem = null;
            materialDiscoDestaque = null;
            Texture2D tex = ModelosQuest.TexturaInterface("DiscoRoleta");
            if (tex == null)
            {
                Debug.Log("[Quest] Roleta: disco colorido por codigo " +
                          "(sem DiscoRoleta.png; extrair " +
                          "QuestForHer_Roleta.zip p/ a imagem).");
                return;
            }
            string[] candidatos =
            {
                "Sprites/Default",
                "Unlit/Transparent",
                "Universal Render Pipeline/Particles/Unlit",
                "Unlit/Texture"
            };
            Shader shader = null;
            foreach (string nome in candidatos)
            {
                shader = Shader.Find(nome);
                if (shader != null) break;
            }
            if (shader == null)
            {
                Debug.LogWarning("[Quest] Roleta: sem shader p/ o " +
                                 "DiscoRoleta.png; fatias coloridas " +
                                 "por codigo.");
                return;
            }
            materialDiscoImagem = new Material(shader);
            materialDiscoImagem.mainTexture = tex;
            if (materialDiscoImagem.HasProperty("_BaseMap"))
                materialDiscoImagem.SetTexture("_BaseMap", tex);
            materialDiscoImagem.color = Color.white;
            // Destaque do vencedor com imagem: mesmo desenho,
            // tint acima de 1 clareando a fatia sorteada.
            materialDiscoDestaque = new Material(shader);
            materialDiscoDestaque.mainTexture = tex;
            if (materialDiscoDestaque.HasProperty("_BaseMap"))
                materialDiscoDestaque.SetTexture("_BaseMap", tex);
            materialDiscoDestaque.color =
                new Color(1.45f, 1.45f, 1.45f, 1f);
            Debug.Log("[Quest] Roleta: disco colorido pela imagem " +
                      "DiscoRoleta.png (numeros por codigo).");
        }

        public void Mostrar(bool mostrar)
        {
            gameObject.SetActive(mostrar);
        }

        public void DefinirRotacao(float graus)
        {
            Rotacao = graus;
            if (disco != null)
                disco.localRotation = Quaternion.Euler(0f, 0f, graus);
        }

        // Angulo final para o valor parar no ponteiro, girando pelo
        // menos "voltas" voltas completas a partir da posicao atual.
        // Segmento do valor v fica a (v-1)*60 graus do topo (sentido
        // horario); girar o disco (valor-1)*60 no eixo Z traz esse
        // segmento de volta ao topo, sob o ponteiro, com o numero
        // em pe. So aceita 1-6: bonus de evento/habilidade soma
        // DEPOIS, no total que o jogo mostra (roletaMostrado pode
        // ser 7 ou 8; o disco para no valor sorteado 1-6).
        public float AnguloFinalPara(int valor, int voltas)
        {
            float alvo = (Mathf.Clamp(valor, 1, 6) - 1) * 60f;
            float minimo = Rotacao + voltas * 360f;
            while (alvo < minimo) alvo += 360f;
            return alvo;
        }

        // ----------------------------------------------------------
        // Giro de verdade (Lote 11). Uso pelo jogo:
        //   yield return roleta.GirarPara(valor,
        //       intensidade => sons.Tocar("roleta",
        //           0.55f + 0.45f * intensidade,
        //           0.92f + 0.25f * (1f - intensidade)),
        //       () => sons.Tocar("roletaParada"));
        // aoTique(intensidade 0..1) dispara a cada pino que passa
        // pelo ponteiro, ja desacelerando junto com o disco;
        // aoParar dispara no instante em que para no numero, e a
        // corrotina ainda segura ~0,55 s com o numero vencedor
        // pulsando antes de devolver o controle.
        // ----------------------------------------------------------
        public IEnumerator GirarPara(int valor,
                                     System.Action<float> aoTique,
                                     System.Action aoParar)
        {
            valor = Mathf.Clamp(valor, 1, 6);
            LimparDestaque();
            Girando = true;
            // Normaliza a posicao de partida (visual identico) para
            // a rotacao nao crescer sem fim ao longo da sessao.
            DefinirRotacao(Mathf.Repeat(Rotacao, 360f));
            float inicio = Rotacao;
            float alvo = AnguloFinalPara(valor, 5);
            const float duracao = 3.0f;
            float tempo = 0f;
            // Pino sob o ponteiro a cada rotacao = 30 + 60k (fronteira
            // entre segmentos); tique quando cruza uma fronteira.
            int ultimoPino = Mathf.FloorToInt((inicio - 30f) / 60f);
            while (tempo < duracao)
            {
                tempo += Time.deltaTime;
                float frac = Mathf.Clamp01(tempo / duracao);
                // Ease-out quartico: saida forte e cauda longa de
                // desaceleracao, o numero final "chegando" devagar.
                float restante = 1f - frac;
                float suave = 1f - restante * restante * restante * restante;
                float rotacao = Mathf.Lerp(inicio, alvo, suave);
                DefinirRotacao(rotacao);
                int pino = Mathf.FloorToInt((rotacao - 30f) / 60f);
                if (pino != ultimoPino)
                {
                    ultimoPino = pino;
                    // Velocidade relativa do disco (derivada da
                    // curva): 1 no comeco, ~0 no fim.
                    float intensidade = restante * restante * restante;
                    velocidadePonteiro -= 260f * (0.35f + 0.65f * intensidade);
                    if (aoTique != null) aoTique(intensidade);
                }
                yield return null;
            }
            // Para EXATAMENTE no valor (normalizado, mesmo visual).
            DefinirRotacao(Mathf.Repeat(alvo, 360f));
            Girando = false;
            if (aoParar != null) aoParar();
            yield return DestacarVencedor(valor);
        }

        // Segmento vencedor clareia e o numero pulsa duas vezes;
        // o destaque fica ate o proximo giro comecar.
        IEnumerator DestacarVencedor(int valor)
        {
            valorDestacado = valor;
            int i = valor - 1;
            if (segmentos[i] != null)
            {
                Material mat = MaterialSegmento(i, true);
                if (mat != null) segmentos[i].sharedMaterial = mat;
            }
            float tempo = 0f;
            const float duracao = 0.55f;
            while (tempo < duracao)
            {
                tempo += Time.deltaTime;
                float frac = Mathf.Clamp01(tempo / duracao);
                float pulso = 1f + 0.30f * Mathf.Sin(frac * Mathf.PI * 2f)
                              * (1f - frac);
                if (numeros[i] != null)
                    numeros[i].localScale = Vector3.one * pulso;
                yield return null;
            }
            if (numeros[i] != null)
                numeros[i].localScale = Vector3.one * 1.15f;
        }

        void LimparDestaque()
        {
            if (valorDestacado < 1) return;
            int i = valorDestacado - 1;
            if (segmentos[i] != null)
            {
                Material mat = MaterialSegmento(i, false);
                if (mat != null) segmentos[i].sharedMaterial = mat;
            }
            if (numeros[i] != null)
                numeros[i].localScale = Vector3.one;
            valorDestacado = -1;
        }

        // Mola da lingueta: cada pino empurra o ponteiro e ele
        // volta tremendo ate assentar no centro.
        void Update()
        {
            if (ponteiroPivo == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float aceleracao = -900f * anguloPonteiro
                               - 14f * velocidadePonteiro;
            velocidadePonteiro += aceleracao * dt;
            anguloPonteiro += velocidadePonteiro * dt;
            anguloPonteiro = Mathf.Clamp(anguloPonteiro, -20f, 20f);
            ponteiroPivo.localRotation =
                Quaternion.Euler(0f, 0f, anguloPonteiro);
        }
    }
}
