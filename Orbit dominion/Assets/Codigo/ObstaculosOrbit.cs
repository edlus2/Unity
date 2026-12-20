using System.Collections.Generic;
using UnityEngine;

// ============================================================================
// ObstaculosOrbit — modelos 3D sólidos para as unidades terrestres.
//
// Antes as unidades atravessavam árvores, pedras e as próprias bases.
// Agora cada decoração grande é registrada na geração do mapa com
// posição (x,z) + raio, e as bases entram pela lista pronta do
// GameManager (todasAsBases, no máximo 5). A colisão é círculo-círculo
// no plano do chão: quem está dentro é empurrado para fora com
// velocidade limitada (desliza ao redor em vez de travar ou teleportar)
// e as tropas ganham um desvio tangencial ao se aproximar, para
// contornarem em vez de ficarem empurrando o tronco de frente.
//
// Desempenho (Xbox One): nada de busca na cena por quadro. As
// decorações vivem numa grade espacial (células de 8 m); resolver a
// posição de uma unidade olha só a célula dela (cada obstáculo é
// registrado em todas as células que o círculo dele alcança) e as
// até 5 bases da lista. Sem alocação por chamada.
//
// Quem usa: tropas e creeps (MoverPara + posição final), guardas
// (só posição final — são estacionários), nave do jogador e do
// inimigo POUSADAS. Voando, passa por cima de tudo, como deve ser.
//
// Raios das bases propositalmente menores que o alcance de ataque
// mais curto das tropas (Corredor: 5,5 x 0,85 = para a 4,68 m do
// centro) e que o raio de cura/evolução (5,5/6,5 m): ninguém fica
// impedido de atacar, capturar, curar ou evoluir uma base.
// ============================================================================
public static class ObstaculosOrbit
{
    // Raio de bloqueio das bases (o modelo da central tem ~2,6 m de
    // raio visual e o da casinha ~2,0 m; bloqueia um pouco por dentro
    // da borda para a unidade encostar sem flutuar longe do modelo).
    public const float RaioBaseCentral = 2.4f;
    public const float RaioCasinha = 1.9f;

    private struct Obstaculo
    {
        public float x;
        public float z;
        public float raio;
    }

    private const float TamanhoCelula = 8f;

    // Velocidade máxima do empurrão para fora (m/s). Maior que a
    // velocidade de qualquer tropa (máx. 7,2) para segurar a
    // superfície, mas limitada para quem nasce dentro de uma base
    // sair deslizando em ~0,3 s em vez de teleportar.
    private const float VelocidadeEmpurrao = 8f;

    private static readonly List<Obstaculo> decoracoes =
        new List<Obstaculo>(128);
    private static readonly Dictionary<long, List<int>> grade =
        new Dictionary<long, List<int>>(256);

    public static int QuantidadeDecoracoes => decoracoes.Count;

    // Chamado na geração do mapa, uma vez por decoração grande.
    // Decoração pequena (arbusto, cogumelo, flor, lagoa, craterinha,
    // poço de lava) não é registrada: continua atravessável.
    public static void RegistrarDecoracao(Vector3 posicao, float raio)
    {
        if (raio <= 0.05f) return;

        int indice = decoracoes.Count;
        decoracoes.Add(new Obstaculo
        {
            x = posicao.x,
            z = posicao.z,
            raio = raio
        });

        int celX0 = CelulaDe(posicao.x - raio);
        int celX1 = CelulaDe(posicao.x + raio);
        int celZ0 = CelulaDe(posicao.z - raio);
        int celZ1 = CelulaDe(posicao.z + raio);
        for (int cx = celX0; cx <= celX1; cx++)
        {
            for (int cz = celZ0; cz <= celZ1; cz++)
            {
                long chave = ChaveCelula(cx, cz);
                if (!grade.TryGetValue(chave, out List<int> lista))
                {
                    lista = new List<int>(8);
                    grade[chave] = lista;
                }
                lista.Add(indice);
            }
        }
    }

    // Mapa novo/limpeza entre partidas: as decorações antigas somem
    // junto com o terreno (MapaTerrenoOrbit.Limpar chama isto).
    public static void LimparDecoracoes()
    {
        decoracoes.Clear();
        grade.Clear();
    }

    private static int CelulaDe(float coordenada)
    {
        return Mathf.FloorToInt(coordenada / TamanhoCelula);
    }

    private static long ChaveCelula(int cx, int cz)
    {
        return ((long)cx << 32) ^ (uint)cz;
    }

    // Empurra a posição para fora de qualquer obstáculo (decoração
    // registrada ou base ativa), no plano x/z. Duas passadas para o
    // caso de dois obstáculos vizinhos: sair de um não pode jogar
    // de volta para dentro do outro e prender a unidade no meio —
    // como o empurrão é limitado e as decorações nascem longe das
    // estradas/casinhas, na prática uma passada resolve.
    public static Vector3 Resolver(Vector3 posicao, float raioUnidade, float dt)
    {
        if (dt <= 0f) return posicao;
        float empurraoMax = VelocidadeEmpurrao * dt;

        for (int passada = 0; passada < 2; passada++)
        {
            bool empurrou = false;

            // Decorações da célula atual (o registro cobre todas as
            // células que o círculo alcança, então não precisa olhar
            // as vizinhas).
            long chave = ChaveCelula(
                CelulaDe(posicao.x), CelulaDe(posicao.z));
            if (grade.TryGetValue(chave, out List<int> indices))
            {
                for (int i = 0; i < indices.Count; i++)
                {
                    Obstaculo o = decoracoes[indices[i]];
                    if (EmpurrarParaFora(ref posicao, raioUnidade,
                            o.x, o.z, o.raio, empurraoMax))
                        empurrou = true;
                }
            }

            // Bases: lista pronta do GameManager (sem busca na cena),
            // sempre na posição atual — vale para portal do Onda e
            // para base reposicionada a cada partida.
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.todasAsBases != null)
            {
                for (int i = 0; i < gm.todasAsBases.Length; i++)
                {
                    BaseController b = gm.todasAsBases[i];
                    if (b == null || !b.gameObject.activeInHierarchy)
                        continue;
                    Vector3 centro = b.transform.position;
                    float raioBase = b.ehBaseCentral
                        ? RaioBaseCentral
                        : RaioCasinha;
                    if (EmpurrarParaFora(ref posicao, raioUnidade,
                            centro.x, centro.z, raioBase, empurraoMax))
                        empurrou = true;
                }
            }

            if (!empurrou) break;
        }

        posicao = MapaTerrenoOrbit.ResolverCorte(posicao, dt);
        return posicao;
    }

    // Se a unidade está dentro do círculo, move para fora ao longo do
    // raio, no máximo empurraoMax neste quadro. Só a componente
    // radial é removida: o movimento tangencial continua, então a
    // unidade desliza ao redor do modelo em vez de parar seca.
    private static bool EmpurrarParaFora(
        ref Vector3 posicao, float raioUnidade,
        float centroX, float centroZ, float raioObstaculo,
        float empurraoMax)
    {
        float somaRaios = raioObstaculo + raioUnidade;
        float dx = posicao.x - centroX;
        float dz = posicao.z - centroZ;
        float dist2 = dx * dx + dz * dz;
        if (dist2 >= somaRaios * somaRaios) return false;

        float dist = Mathf.Sqrt(dist2);
        float penetracao = somaRaios - dist;
        float passo = Mathf.Min(penetracao, empurraoMax);

        if (dist > 0.001f)
        {
            posicao.x += dx / dist * passo;
            posicao.z += dz / dist * passo;
        }
        else
        {
            // Exatamente no centro (tropa pronta nasce no centro da
            // base): sai numa direção fixa derivada do centro, para
            // não ficar presa sem saber para onde empurrar.
            float angulo = Mathf.Atan2(centroZ, centroX) + 0.7f;
            posicao.x += Mathf.Cos(angulo) * passo;
            posicao.z += Mathf.Sin(angulo) * passo;
        }
        return true;
    }

    // Desvio para quem se move sozinho (tropas/creeps): se há um
    // obstáculo logo à frente, soma uma componente tangencial à
    // direção para contornar em vez de bater de frente e ficar
    // empurrando. O lado do desvio é o lado para o qual o centro do
    // obstáculo já está deslocado (caminho mais curto ao redor);
    // bem de frente, desvia sempre para o mesmo lado, sem oscilar.
    public static Vector3 DirecaoDesviando(
        Vector3 posicao, Vector3 direcao, float raioUnidade)
    {
        direcao.y = 0f;
        if (direcao.sqrMagnitude <= 0.01f) return direcao;
        direcao.Normalize();

        Vector3 desvio = Vector3.zero;

        // Olha a célula atual e as vizinhas: o obstáculo à frente
        // pode estar registrado só na célula seguinte.
        int celX = CelulaDe(posicao.x);
        int celZ = CelulaDe(posicao.z);
        for (int cx = celX - 1; cx <= celX + 1; cx++)
        {
            for (int cz = celZ - 1; cz <= celZ + 1; cz++)
            {
                if (!grade.TryGetValue(
                        ChaveCelula(cx, cz), out List<int> indices))
                    continue;
                for (int i = 0; i < indices.Count; i++)
                {
                    Obstaculo o = decoracoes[indices[i]];
                    AcumularDesvio(ref desvio, posicao, direcao,
                        raioUnidade, o.x, o.z, o.raio);
                }
            }
        }

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.todasAsBases != null)
        {
            for (int i = 0; i < gm.todasAsBases.Length; i++)
            {
                BaseController b = gm.todasAsBases[i];
                if (b == null || !b.gameObject.activeInHierarchy)
                    continue;
                Vector3 centro = b.transform.position;
                float raioBase = b.ehBaseCentral
                    ? RaioBaseCentral
                    : RaioCasinha;
                AcumularDesvio(ref desvio, posicao, direcao,
                    raioUnidade, centro.x, centro.z, raioBase);
            }
        }

        if (desvio.sqrMagnitude <= 0.0001f) return direcao;
        Vector3 resultado = direcao + desvio;
        resultado.y = 0f;
        return resultado.sqrMagnitude > 0.01f
            ? resultado.normalized
            : direcao;
    }

    private static void AcumularDesvio(
        ref Vector3 desvio, Vector3 posicao, Vector3 direcao,
        float raioUnidade, float centroX, float centroZ,
        float raioObstaculo)
    {
        float somaRaios = raioObstaculo + raioUnidade;
        // Começa a desviar um pouco antes de encostar.
        float alcanceDesvio = somaRaios + 1.4f;

        float dx = centroX - posicao.x;
        float dz = centroZ - posicao.z;
        float dist2 = dx * dx + dz * dz;
        if (dist2 > alcanceDesvio * alcanceDesvio) return;

        // Só desvia do que está à frente (atrás/lado já passou).
        float aFrente = dx * direcao.x + dz * direcao.z;
        if (aFrente <= 0f) return;

        // Distância perpendicular da linha de marcha ao centro: se a
        // linha já passa longe do círculo, não precisa desviar.
        float perpX = dx - direcao.x * aFrente;
        float perpZ = dz - direcao.z * aFrente;
        float perp2 = perpX * perpX + perpZ * perpZ;
        if (perp2 > somaRaios * somaRaios) return;

        // Tangente no sentido contrário ao deslocamento do centro:
        // centro à esquerda da marcha -> desvia para a direita.
        float lado = direcao.x * dz - direcao.z * dx; // cruzamento y
        float sinal = lado >= 0f ? 1f : -1f;
        Vector3 tangente = new Vector3(
            direcao.z * sinal, 0f, -direcao.x * sinal);

        // Mais forte quanto mais perto e mais de frente.
        float proximidade = 1f - Mathf.Sqrt(dist2) / alcanceDesvio;
        desvio += tangente * (0.35f + 1.15f * proximidade);
    }
}
