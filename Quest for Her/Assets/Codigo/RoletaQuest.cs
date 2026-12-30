using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Roleta 3D embaixo da tela (Lote 2; giro refeito no Lote 11):
    // disco colorido com segmentos 1-6 e ponteiro dourado no topo,
    // preso a camera para ficar sempre visivel na parte inferior
    // durante o mapa. A moldura bonita (aro trancado com pontas
    // e gemas, gema-ponteiro e placa GIRAR) e a imagem
    // MolduraRoleta.png do HUD, com o centro vazado: o disco daqui
    // gira DENTRO dela. Sem a imagem extraida, o aro/pontas/
    // contas 3D daqui sao a moldura por codigo (fallback no
    // mesmo lugar, nada muda de posicao nem de tamanho).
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
    // Imagem do Edlu (Lote 14: "roleta troca ela pela imagem que
    // mandei, gere o modelo de fora e dentro"): FORA e a
    // MolduraRoleta.png (aro trancado dourado com 12 pontas e
    // gemas, gema-ponteiro vermelha no topo, placa do GIRAR
    // ROLETA embaixo, centro vazado, sem texto pintado) e DENTRO
    // e a DiscoRoleta.png (6 fatias 1 vermelho 2 laranja 3
    // amarelo 4 verde 5 azul 6 roxo, divisorias e centro
    // dourados, numeros dourados serifados PINTADOS no padrao da
    // imagem). As duas nascem por codigo (roleta-kit/
    // gerar_roleta_lote14.py), entao fatia/numero/parada alinham
    // exato por construcao. Numero UMA vez so: com a imagem do
    // disco o codigo NAO desenha numero, divisoria, pino nem
    // cubo por cima (tudo ja pintado); sem ela, o fallback por
    // codigo desenha o mais perto possivel ja no Play (fatias
    // nas mesmas cores antigas, numeros dourados padrao com
    // contorno marrom, aro marrom/dourado com pontas e gemas).
    // Com a imagem da moldura, o ornamento 3D (aro/contas/
    // engrenagens/gema) tambem nao nasce: quem enfeita e a
    // imagem, e o ponteiro 3D tremendo continua sendo a
    // lingueta logo abaixo da gema vermelha. O caminho usado
    // (imagem ou codigo, disco e moldura) vai pro Console.
    //
    // Disco colorido (Lote 12, foto do Edlu: "roleta toda branca"):
    // a causa era o fundo creme (filete) com a frente em z=-0,002,
    // NA FRENTE do plano dos segmentos (z=0) -- ele cobria as 6
    // fatias coloridas e so apareciam os numeros e o cubo. Agora
    // a ordem em Z e garantida por medida: segmentos em z=-0,010,
    // fundo escuro atras (frente em z=+0,015) e aro mais atras
    // ainda; fundo escuro de proposito, para nunca existir disco
    // branco em caminho nenhum. (Lote 12 o disco-imagem era so
    // fatias e o numero era do codigo; no Lote 14 o numero
    // dourado vai pintado na imagem e o codigo so desenha
    // numero no fallback sem imagem -- uma vez so nos dois
    // caminhos, ver acima.) As UVs dos segmentos mapeiam o
    // disco inteiro na imagem: fatia do valor v cai sobre a
    // fatia v da imagem, com o numero v pintado nela.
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
    // no plano. Vale pro numero do codigo (fallback); o numero
    // pintado do Lote 14 nao tem copia nenhuma p/ inverter.
    // ------------------------------------------------------------------
    public class RoletaQuest : MonoBehaviour
    {
        Transform disco;
        Transform ponteiroPivo;
        readonly Transform[] numeros = new Transform[6];
        readonly MeshRenderer[] segmentos = new MeshRenderer[6];
        // Malhas dos segmentos sao criadas em runtime (nao sao assets).
        // Guardar a propriedade permite libera-las ao destruir a roleta,
        // inclusive quando o jogador reinicia e a cena e reconstruida.
        readonly Mesh[] malhasSegmentos = new Mesh[6];
        int valorDestacado = -1;
        float anguloPonteiro;       // tremida da lingueta (graus)
        float velocidadePonteiro;
        // Imagem do disco (Lote 12): null = fatias coloridas por
        // codigo. Dois materiais proprios (normal e destaque do
        // vencedor) para nao mexer no cache compartilhado.
        Material materialDiscoImagem;
        Material materialDiscoDestaque;
        // Lote 14: quais imagens do zip existem. Disco com imagem
        // = numeros pintados (codigo nao desenha numero nenhum);
        // moldura com imagem = sem ornamento 3D em volta.
        bool temImagemDisco;
        bool temImagemMoldura;
        public float Rotacao { get; private set; }
        public bool Girando { get; private set; }

        // Uma cor viva por numero (pedido do Edlu: "cada numero
        // com fundo colorido"). Sao as MESMAS cores pintadas nas
        // fatias do DiscoRoleta.png do zip: com ou sem imagem, o
        // 1 e vermelho, o 2 laranja, e assim por diante.
        static readonly Color[] CoresSegmento =
        {
            new Color(0.69f, 0.19f, 0.19f), // 1 vermelho
            new Color(0.85f, 0.48f, 0.15f), // 2 laranja
            new Color(0.89f, 0.72f, 0.23f), // 3 amarelo
            new Color(0.24f, 0.54f, 0.31f), // 4 verde
            new Color(0.18f, 0.43f, 0.71f), // 5 azul
            new Color(0.48f, 0.29f, 0.62f)  // 6 roxo
        };

        public void Construir(Camera cam)
        {
            // Segunda chamada duplicaria disco/aro na hierarquia
            // (so o novo giraria, o velho ficaria parado na tela).
            if (disco != null) return;
            if (cam == null)
            {
                Debug.LogWarning("[Quest] Roleta: Construir sem " +
                                 "camera; roleta nao nasceu.");
                return;
            }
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

            Color madeira = new Color(0.43f, 0.30f, 0.16f);
            Color dourado = new Color(0.83f, 0.64f, 0.24f);

            PrepararImagens();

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
            // Fundo escuro atras das fatias nasce SEMPRE (e ele
            // que garante disco nunca branco, com ou sem imagem);
            // o aro de madeira so no fallback sem moldura-imagem.
            if (!temImagemMoldura)
            {
                var aro = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Aro",
                    new Vector3(0f, 0f, 0.048f), new Vector3(0.78f, 0.05f, 0.78f), madeira);
                aro.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            var filete = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Filete",
                new Vector3(0f, 0f, 0.030f), new Vector3(0.71f, 0.03f, 0.71f),
                new Color(0.27f, 0.18f, 0.10f), 0.15f);
            filete.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            disco = new GameObject("Disco").transform;
            disco.SetParent(transform, false);

            for (int i = 0; i < 6; i++)
            {
                float angCentro = i * 60f; // graus a partir do topo, sentido horario
                CriarSegmento(i, angCentro);
                // Com a imagem do disco, divisoria/pino/numero ja
                // estao pintados nela: desenhar por cima duplicaria
                // (numero uma vez so). O tique continua pela conta
                // do giro, a cada fronteira de 60 graus.
                if (!temImagemDisco)
                {
                    CriarDivisoriaEPino(angCentro + 30f, dourado);
                    CriarNumero(i, angCentro);
                }
            }

            // Cupula central dourada (fallback; com a imagem ela
            // ja vem pintada no disco).
            if (!temImagemDisco)
            {
                var cubo = ModelosQuest.Primitivo(PrimitiveType.Cylinder, disco, "Cubo",
                    new Vector3(0f, 0f, -0.03f), new Vector3(0.20f, 0.05f, 0.20f),
                    new Color(0.57f, 0.40f, 0.13f), 0.35f);
                cubo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, disco, "CuboCentro",
                    new Vector3(0f, 0f, -0.055f), new Vector3(0.14f, 0.14f, 0.08f),
                    new Color(0.98f, 0.85f, 0.48f), 0.65f);
            }

            // Ornamento do aro SO no fallback sem a imagem da
            // moldura (Lote 14), o mais perto da imagem do Edlu:
            // 12 pontas douradas apontando para fora, contas
            // douradas no aro marrom, gemas coloridas nas
            // fronteiras das fatias e gema vermelha no topo.
            // Com a MolduraRoleta.png nada disto nasce (a imagem
            // ja traz aro trancado, pontas e gemas; duplicar
            // sujaria o vazado). Sem texto 3D ROLETA: titulo uma
            // vez so, no HUD.
            if (!temImagemMoldura)
            {
                for (int i = 0; i < 12; i++)
                {
                    float angGraus = i * 30f;
                    float rad = angGraus * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Sin(rad),
                                              Mathf.Cos(rad), 0f);
                    ModelosQuest.Cone(transform, "Ponta" + i,
                        dir * 0.425f + new Vector3(0f, 0f, 0.01f),
                        0.045f, 0.15f, dourado, 8, 0.55f)
                        .transform.localRotation =
                        Quaternion.Euler(0f, 0f, -angGraus);
                }
                for (int i = 0; i < 24; i++)
                {
                    float ang = i * Mathf.PI * 2f / 24f;
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, transform,
                        "Conta" + i,
                        new Vector3(Mathf.Sin(ang), Mathf.Cos(ang), -0.02f)
                            * 0.395f,
                        new Vector3(0.045f, 0.045f, 0.045f),
                        i % 2 == 0 ? dourado
                                   : new Color(0.43f, 0.30f, 0.16f), 0.6f);
                }
                Color[] coresGema =
                {
                    new Color(0.78f, 0.19f, 0.21f),
                    new Color(0.16f, 0.66f, 0.38f),
                    new Color(0.15f, 0.65f, 0.67f)
                };
                for (int i = 0; i < 6; i++)
                {
                    float rad = (i * 60f + 30f) * Mathf.Deg2Rad;
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, transform,
                        "Gema" + i,
                        new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), -0.045f)
                            * 0.375f,
                        new Vector3(0.05f, 0.05f, 0.05f),
                        coresGema[i % 3], 0.9f);
                }
                ModelosQuest.Primitivo(PrimitiveType.Sphere, transform,
                    "GemaTopo",
                    new Vector3(0f, 0.375f, -0.05f),
                    new Vector3(0.07f, 0.07f, 0.06f),
                    new Color(0.78f, 0.19f, 0.21f), 1.0f);
            }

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

        // O disco cria malhas proprias (uma por fatia) e materiais
        // proprios para as duas imagens. Unity nao libera esses objetos
        // nativos apenas por destruir os GameObjects que os referenciam;
        // descarte explicito evita acumulo em reinicios/reconstrucoes.
        void OnDestroy()
        {
            for (int i = 0; i < malhasSegmentos.Length; i++)
            {
                if (malhasSegmentos[i] != null)
                    Destroy(malhasSegmentos[i]);
                malhasSegmentos[i] = null;
            }
            if (materialDiscoImagem != null)
                Destroy(materialDiscoImagem);
            if (materialDiscoDestaque != null)
                Destroy(materialDiscoDestaque);
            materialDiscoImagem = null;
            materialDiscoDestaque = null;
        }

        // Estilo UNICO dos numeros 1-6 (Lote 14, imagem do Edlu):
        // dourado claro com contorno marrom escuro grosso, o
        // mesmo padrao pintado no DiscoRoleta.png e o mesmo nos
        // 6, no vencedor e nos demais. Estes numeros do codigo
        // so nascem no fallback sem a imagem do disco (com ela,
        // vale o numero pintado, uma vez so). A leitura na TV
        // vem da borda: dourado x contorno e forte em qualquer
        // fatia, e o contorno marrom segura ate o amarelo do 3
        // (onde dourado sozinho sumiria). Camadas do Lote 13
        // intactas (sortingOrder + separacao em Z).
        static readonly Color CorNumeroPreenchimento =
            new Color(1.00f, 0.87f, 0.52f);
        static readonly Color CorNumeroContorno =
            new Color(0.29f, 0.17f, 0.06f);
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
                new Color(0.83f, 0.64f, 0.24f), 0.5f);
            filete.transform.localRotation =
                Quaternion.Euler(0f, 0f, -angGraus);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, disco,
                "Pino" + Mathf.RoundToInt(angGraus),
                dir * 0.345f + new Vector3(0f, 0f, -0.025f),
                new Vector3(0.038f, 0.038f, 0.038f), dourado, 0.8f);
        }

        void CriarSegmento(int indice, float angCentroGraus)
        {
            // Fatia de 59 graus (folga de 1) com raio 0.34, no
            // plano XY. Lote 14: quase encostando na vizinha para
            // a divisoria dourada pintada no DiscoRoleta.png
            // aparecer inteira (com 56 graus ela era cortada e
            // sobrava faixa escura do fundo entre as fatias).
            const float raio = 0.34f;
            const int passos = 10;
            float inicio = (angCentroGraus - 29.5f) * Mathf.Deg2Rad;
            float fim = (angCentroGraus + 29.5f) * Mathf.Deg2Rad;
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
            malhasSegmentos[indice] = mesh;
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
            else Debug.LogWarning("[Quest] Roleta: fatia " +
                (indice + 1) + " sem material (shader base " +
                "faltando); conferir o Console no Play.");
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
                // Mais contraste no resultado: o segmento vencedor
                // se separa com clareza das outras cinco fatias.
                Color clara = Color.Lerp(CoresSegmento[indice],
                                         Color.white, 0.45f);
                return ModelosQuest.Mat(clara, 0.95f);
            }
            // Emissivo alto: a cor fica viva mesmo com o sol do
            // mapa de costas para o disco preso a camera.
            return ModelosQuest.Mat(CoresSegmento[indice], 0.70f);
        }

        // Le as imagens do zip da roleta uma vez na construcao
        // (Lote 14): MolduraRoleta (fora) e DiscoRoleta (dentro,
        // COM os numeros dourados pintados no padrao da imagem
        // do Edlu). Com o disco-imagem, o codigo nao desenha
        // numero/divisoria/cubo por cima; sem ele (ou sem shader
        // compativel), vale o fallback desenhado por codigo nas
        // mesmas cores, com numeros dourados do codigo. Com a
        // moldura-imagem, o ornamento 3D nao nasce. O caminho
        // usado vai pro Console, p/ conferir no Play.
        void PrepararImagens()
        {
            materialDiscoImagem = null;
            materialDiscoDestaque = null;
            temImagemDisco = false;
            temImagemMoldura =
                ModelosQuest.TexturaInterface("MolduraRoleta") != null;
            Debug.Log("[Quest] Roleta: moldura " +
                      (temImagemMoldura
                          ? "pela imagem MolduraRoleta.png " +
                            "(aro trancado, pontas e gemas)."
                          : "desenhada por codigo (sem " +
                            "MolduraRoleta.png; extrair " +
                            "QuestForHer_Roleta.zip)."));
            Texture2D tex = ModelosQuest.TexturaInterface("DiscoRoleta");
            if (tex == null)
            {
                Debug.Log("[Quest] Roleta: disco desenhado por " +
                          "codigo, numeros dourados do codigo " +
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
                                 "DiscoRoleta.png; disco e numeros " +
                                 "dourados por codigo.");
                return;
            }
            materialDiscoImagem = new Material(shader);
            materialDiscoImagem.mainTexture = tex;
            if (materialDiscoImagem.HasProperty("_BaseMap"))
                materialDiscoImagem.SetTexture("_BaseMap", tex);
            DefinirTint(materialDiscoImagem, Color.white);
            // Destaque do vencedor com imagem: mesmo desenho,
            // tint acima de 1 clareando a fatia sorteada.
            materialDiscoDestaque = new Material(shader);
            materialDiscoDestaque.mainTexture = tex;
            if (materialDiscoDestaque.HasProperty("_BaseMap"))
                materialDiscoDestaque.SetTexture("_BaseMap", tex);
            DefinirTint(materialDiscoDestaque,
                        new Color(1.45f, 1.45f, 1.45f, 1f));
            temImagemDisco = true;
            Debug.Log("[Quest] Roleta: disco pela imagem " +
                      "DiscoRoleta.png (numeros dourados pintados; " +
                      "codigo nao desenha numero por cima).");
        }

        // Tint nos dois nomes de propriedade: Sprites/Default e
        // Unlit usam _Color, o Particles/Unlit do URP usa
        // _BaseColor -- so .color deixava o destaque do vencedor
        // invisivel no caminho URP, sem aviso.
        static void DefinirTint(Material mat, Color cor)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", cor);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", cor);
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
            if (Girando)
            {
                Debug.LogWarning("[Quest] Roleta: GirarPara com " +
                                 "giro em andamento ignorado.");
                yield break;
            }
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
                // Um tique por pino cruzado: no comeco do giro o
                // disco passa de 60 graus/frame a 30 fps, e um
                // tique so dessincronizava som/lingueta do pino.
                while (pino > ultimoPino)
                {
                    ultimoPino++;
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

        // Segmento vencedor clareia e pulsa duas vezes (fallback:
        // escala do numero do codigo; com imagem: brilho da
        // fatia, sem tocar no numero pintado nem no padrao dele);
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
                float pulso = 1f + 0.40f * Mathf.Sin(frac * Mathf.PI * 2f)
                              * (1f - frac);
                if (numeros[i] != null)
                    numeros[i].localScale = Vector3.one * pulso;
                if (temImagemDisco && materialDiscoDestaque != null)
                {
                    float brilho = 1.30f + 0.35f * (pulso - 1f) / 0.30f;
                    DefinirTint(materialDiscoDestaque,
                        new Color(brilho, brilho, brilho, 1f));
                }
                yield return null;
            }
            if (numeros[i] != null)
                numeros[i].localScale = Vector3.one * 1.15f;
            if (temImagemDisco && materialDiscoDestaque != null)
                DefinirTint(materialDiscoDestaque,
                    new Color(1.45f, 1.45f, 1.45f, 1f));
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
