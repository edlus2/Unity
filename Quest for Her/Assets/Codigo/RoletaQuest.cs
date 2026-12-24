using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Roleta 3D embaixo da tela (Lote 2): disco colorido com segmentos
    // 1-6 e ponteiro dourado no topo, preso a camera para ficar sempre
    // visivel na parte inferior durante o mapa. O giro (com
    // desaceleracao) e controlado pelo jogo via DefinirRotacao.
    // ------------------------------------------------------------------
    public class RoletaQuest : MonoBehaviour
    {
        Transform disco;
        public float Rotacao { get; private set; }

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
            // Lote 3, referencia do Edlu: roleta embaixo no meio, com a
            // metade inferior saindo da tela e o titulo ROLETA acima.
            // Equilibrio com a reclamacao dele de roleta grande: o topo
            // do aro fica abaixo do centro da tela, sem cobrir o heroi
            // nem o caminho (diametro ~1/3 da altura da tela).
            transform.localPosition = new Vector3(0f, -0.74f, 2.35f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.88f;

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
                // Numero do segmento (fica em pe quando para no ponteiro)
                float rad = angCentro * Mathf.Deg2Rad;
                Vector3 posNum = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), -0.035f) * 0.215f;
                posNum.z = -0.035f;
                var goNum = new GameObject("Numero" + (i + 1));
                goNum.transform.SetParent(disco, false);
                goNum.transform.localPosition = posNum;
                goNum.transform.localRotation = Quaternion.Euler(0f, 0f, -angCentro);
                TextMesh tm = goNum.AddComponent<TextMesh>();
                tm.text = (i + 1).ToString();
                tm.fontSize = 84;
                tm.characterSize = 0.022f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                // Numero escuro sobre segmento vivo: contraste de verdade
                // (branco sumia no amarelo, foto do Gelo).
                tm.color = new Color(0.16f, 0.10f, 0.20f);
                tm.fontStyle = FontStyle.Bold;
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
            // Titulo ROLETA dourado acima do aro, como na referencia
            var goTitulo = new GameObject("TituloRoleta");
            goTitulo.transform.SetParent(transform, false);
            goTitulo.transform.localPosition = new Vector3(0f, 0.60f, -0.05f);
            TextMesh tmTitulo = goTitulo.AddComponent<TextMesh>();
            tmTitulo.text = "ROLETA";
            tmTitulo.fontSize = 96;
            tmTitulo.characterSize = 0.030f;
            tmTitulo.anchor = TextAnchor.MiddleCenter;
            tmTitulo.alignment = TextAlignment.Center;
            tmTitulo.fontStyle = FontStyle.Bold;
            tmTitulo.color = new Color(1f, 0.84f, 0.35f);
            // Gema azul no topo do aro
            ModelosQuest.Primitivo(PrimitiveType.Sphere, transform, "GemaTopo",
                new Vector3(0f, 0.435f, -0.06f), new Vector3(0.09f, 0.13f, 0.06f),
                new Color(0.30f, 0.80f, 1.00f), 1.0f);

            // Ponteiro dourado fixo no topo, apontando para baixo
            ModelosQuest.Cone(transform, "Ponteiro", new Vector3(0f, 0.46f, -0.04f),
                0.075f, 0.20f, dourado, 10, 0.8f)
                .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, transform, "PonteiroBase",
                new Vector3(0f, 0.47f, -0.04f), new Vector3(0.10f, 0.10f, 0.10f),
                new Color(0.85f, 0.25f, 0.28f), 0.6f);

            DefinirRotacao(0f);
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
        // Segmento do valor v fica a (v-1)*60 graus do topo; girar o
        // disco nesse angulo (sentido anti-horario no eixo Z) traz o
        // segmento para o topo.
        public float AnguloFinalPara(int valor, int voltas)
        {
            float alvo = (valor - 1) * 60f;
            float minimo = Rotacao + voltas * 360f;
            while (alvo < minimo) alvo += 360f;
            return alvo;
        }
    }
}
