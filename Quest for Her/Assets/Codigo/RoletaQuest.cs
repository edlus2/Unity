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
        public float Rotacao { get; private set; }
        public bool Girando { get; private set; }

        static readonly Color[] CoresSegmento =
        {
            new Color(0.85f, 0.18f, 0.16f), // 1 vermelho
            new Color(0.94f, 0.50f, 0.10f), // 2 laranja
            new Color(0.96f, 0.76f, 0.12f), // 3 amarelo
            new Color(0.20f, 0.68f, 0.28f), // 4 verde
            new Color(0.14f, 0.45f, 0.92f), // 5 azul
            new Color(0.52f, 0.26f, 0.86f)  // 6 roxo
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

            // Aro de madeira + filete dourado atras do disco
            var aro = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Aro",
                new Vector3(0f, 0f, 0.035f), new Vector3(0.78f, 0.05f, 0.78f), madeira);
            aro.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Fundo creme: aparece so nas folgas entre segmentos.
            var filete = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Filete",
                new Vector3(0f, 0f, 0.018f), new Vector3(0.72f, 0.04f, 0.72f),
                new Color(0.98f, 0.95f, 0.86f), 0.25f);
            filete.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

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

        // Numero do segmento (fica em pe quando para no ponteiro).
        // Creme com contorno escuro (4 copias deslocadas atras):
        // le na TV sobre qualquer cor de segmento -- o numero
        // escuro de antes sumia no azul/roxo e o branco sumiria
        // no amarelo.
        void CriarNumero(int indice, float angCentro)
        {
            float rad = angCentro * Mathf.Deg2Rad;
            Vector3 posNum = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f)
                             * 0.222f;
            posNum.z = -0.035f;
            var goNum = new GameObject("Numero" + (indice + 1));
            goNum.transform.SetParent(disco, false);
            goNum.transform.localPosition = posNum;
            goNum.transform.localRotation = Quaternion.Euler(0f, 0f, -angCentro);
            numeros[indice] = goNum.transform;
            Color contorno = new Color(0.16f, 0.10f, 0.20f);
            float d = 0.0075f;
            CriarTextoNumero(goNum.transform, indice, new Vector3(-d, 0f, 0.004f), contorno);
            CriarTextoNumero(goNum.transform, indice, new Vector3(d, 0f, 0.004f), contorno);
            CriarTextoNumero(goNum.transform, indice, new Vector3(0f, -d, 0.004f), contorno);
            CriarTextoNumero(goNum.transform, indice, new Vector3(0f, d, 0.004f), contorno);
            CriarTextoNumero(goNum.transform, indice, Vector3.zero,
                             new Color(1f, 0.97f, 0.88f));
        }

        void CriarTextoNumero(Transform pai, int indice, Vector3 pos,
                              Color cor)
        {
            var go = new GameObject("Texto");
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = (indice + 1).ToString();
            tm.fontSize = 84;
            tm.characterSize = 0.027f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = cor;
            tm.fontStyle = FontStyle.Bold;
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
                dir * 0.215f + new Vector3(0f, 0f, -0.012f),
                new Vector3(0.014f, 0.25f, 0.012f),
                new Color(0.98f, 0.95f, 0.86f), 0.35f);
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
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Segmento" + (indice + 1));
            go.transform.SetParent(disco, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material matSeg = ModelosQuest.Mat(CoresSegmento[indice], 0.55f);
            if (matSeg != null) mr.sharedMaterial = matSeg;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            segmentos[indice] = mr;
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
                Color clara = Color.Lerp(CoresSegmento[i], Color.white, 0.35f);
                Material mat = ModelosQuest.Mat(clara, 0.9f);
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
                Material mat = ModelosQuest.Mat(CoresSegmento[i], 0.55f);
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
