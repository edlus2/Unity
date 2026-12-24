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
            new Color(0.90f, 0.30f, 0.25f), // 1 vermelho
            new Color(0.95f, 0.62f, 0.18f), // 2 laranja
            new Color(0.98f, 0.85f, 0.25f), // 3 amarelo
            new Color(0.35f, 0.78f, 0.38f), // 4 verde
            new Color(0.25f, 0.58f, 0.95f), // 5 azul
            new Color(0.62f, 0.38f, 0.92f)  // 6 roxo
        };

        public void Construir(Camera cam)
        {
            transform.SetParent(cam.transform, false);
            transform.localPosition = new Vector3(0f, -0.38f, 1.55f);
            transform.localRotation = Quaternion.identity;

            Color madeira = new Color(0.42f, 0.28f, 0.16f);
            Color dourado = new Color(0.95f, 0.78f, 0.30f);

            // Aro de madeira + filete dourado atras do disco
            var aro = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Aro",
                new Vector3(0f, 0f, 0.035f), new Vector3(0.78f, 0.05f, 0.78f), madeira);
            aro.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var filete = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform, "Filete",
                new Vector3(0f, 0f, 0.018f), new Vector3(0.72f, 0.04f, 0.72f), dourado, 0.35f);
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
                tm.fontSize = 72;
                tm.characterSize = 0.020f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Color.white;
                tm.fontStyle = FontStyle.Bold;
            }

            // Cubo central dourado com estrela
            var cubo = ModelosQuest.Primitivo(PrimitiveType.Cylinder, disco, "Cubo",
                new Vector3(0f, 0f, -0.03f), new Vector3(0.20f, 0.05f, 0.20f), dourado, 0.45f);
            cubo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, disco, "CuboCentro",
                new Vector3(0f, 0f, -0.065f), new Vector3(0.09f, 0.09f, 0.09f),
                new Color(0.90f, 0.30f, 0.35f), 0.7f);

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
                triangulos.Add(0);
                triangulos.Add(i + 2);
                triangulos.Add(i + 1);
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
            mr.sharedMaterial = ModelosQuest.Mat(CoresSegmento[indice], 0.30f);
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
