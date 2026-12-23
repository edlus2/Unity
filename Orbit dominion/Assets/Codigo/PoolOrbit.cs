using System;
using System.Collections.Generic;
using UnityEngine;

// ============================================================================
// PoolOrbit — reuso de objetos de batalha (projéteis e efeitos).
//
// Antes, cada tiro/faísca/explosão fazia Instantiate/CreatePrimitive +
// AddComponent na hora do disparo e Destroy no fim da vida. Em tiroteio
// pesado no Xbox isso vira travamento (alocação + coleta de lixo +
// criação/destruição de objetos do Unity a cada quadro).
//
// Aqui os objetos que já existiram voltam para uma pilha por chave e são
// reusados: quem pede recebe o objeto INATIVO, configura todos os campos
// (reset completo é responsabilidade de quem pede — ver Projetil e
// EfeitosOrbit) e só então ativa. Quem termina devolve em vez de destruir.
//
// Regras:
// - Chave é um número (long): constantes negativas para os tipos por
//   código e o InstanceID do prefab (com deslocamento) para projétil de
//   prefab. Sem string nova a cada tiro.
// - Cada pilha tem teto: passou do teto, o objeto devolvido é destruído
//   de verdade (a memória não cresce sem fim numa batalha longa).
// - Objeto destruído por fora (limpeza de arena do GameManager, troca de
//   cena) é detectado e descartado na hora de pegar da pilha.
// - Os objetos guardados ficam inativos sob uma raiz DontDestroyOnLoad,
//   então sobrevivem à limpeza entre partidas e já estão prontos na
//   partida seguinte (a limpeza do GameManager só acha objetos ativos).
// ============================================================================
public static class PoolOrbit
{
    private static readonly Dictionary<long, Stack<GameObject>> pilhas =
        new Dictionary<long, Stack<GameObject>>();
    private static Transform raizPool;

    private static Transform RaizPool()
    {
        if (raizPool == null)
        {
            GameObject raiz = new GameObject("Pool_Orbit (objetos reusados)");
            UnityEngine.Object.DontDestroyOnLoad(raiz);
            raizPool = raiz.transform;
        }
        return raizPool;
    }

    private static Stack<GameObject> Pilha(long chave)
    {
        Stack<GameObject> pilha;
        if (!pilhas.TryGetValue(chave, out pilha))
        {
            pilha = new Stack<GameObject>();
            pilhas[chave] = pilha;
        }
        return pilha;
    }

    // Quantos objetos prontos (inativos) existem para a chave.
    public static int Contagem(long chave)
    {
        Stack<GameObject> pilha;
        return pilhas.TryGetValue(chave, out pilha) ? pilha.Count : 0;
    }

    // Pega um objeto da pilha ou cria um novo com a fábrica.
    // Contrato: o objeto devolvido está INATIVO e sem pai; a fábrica
    // também deve devolver o objeto inativo. Quem chama configura tudo
    // e ativa no fim (SetActive(true)).
    public static GameObject Obter(long chave, Func<GameObject> criar)
    {
        Stack<GameObject> pilha = Pilha(chave);
        while (pilha.Count > 0)
        {
            GameObject obj = pilha.Pop();
            // Destruído por fora (limpeza de arena/troca de cena): o
            // Unity marca como null; descarta e tenta o próximo.
            if (obj == null) continue;
            // Ativo na pilha não deveria acontecer; se acontecer, é um
            // objeto vivo de verdade — não entregar duplicado.
            if (obj.activeSelf) continue;
            obj.transform.SetParent(null, false);
            return obj;
        }
        return criar != null ? criar() : null;
    }

    // Devolve o objeto para reuso (desativa e guarda), respeitando o
    // teto da pilha. Acima do teto, destrói de verdade.
    public static void Devolver(long chave, GameObject obj, int maximoGuardado)
    {
        if (obj == null) return;
        // Já guardado (devolução dupla): não empilha duas vezes, senão o
        // mesmo objeto seria entregue para dois tiros ao mesmo tempo.
        if (!obj.activeSelf && raizPool != null &&
            obj.transform.parent == raizPool)
            return;

        Stack<GameObject> pilha = Pilha(chave);
        if (pilha.Count >= Mathf.Max(0, maximoGuardado))
        {
            UnityEngine.Object.Destroy(obj);
            return;
        }
        obj.SetActive(false);
        obj.transform.SetParent(RaizPool(), false);
        pilha.Push(obj);
    }

    // Cria objetos adiantado até a pilha ter a quantidade pedida.
    // Devolve quantos foram criados nesta chamada (para o pré-aquecimento
    // gradual criar poucos por quadro e não travar a entrada da partida).
    public static int Preaquecer(long chave, int quantidade,
                                 Func<GameObject> criar, int maximoGuardado,
                                 int maximoNestaChamada)
    {
        int criados = 0;
        while (Contagem(chave) < quantidade &&
               criados < maximoNestaChamada)
        {
            GameObject obj = criar != null ? criar() : null;
            if (obj == null) break;
            Devolver(chave, obj, maximoGuardado);
            criados++;
        }
        return criados;
    }
}

// ============================================================================
// Pré-aquecimento gradual: quando a partida começa, cria aos poucos
// (2 objetos por quadro) os projéteis/efeitos que o tiroteio vai pedir,
// para os primeiros tiros não pagarem o custo de criação no meio da
// batalha. Não cria tudo de uma vez (não trava a entrada) e só roda uma
// vez por partida; nas partidas seguintes a pilha já está cheia e quase
// nada é criado. Não muda visual nem regra nenhuma: só adianta a
// criação de objetos que nasceriam de qualquer jeito, inativos.
// ============================================================================
public class PoolOrbitDriver : MonoBehaviour
{
    private struct TarefaPreaquecimento
    {
        public long chave;
        public int quantidade;
        public int maximoGuardado;
        public Func<GameObject> criar;
    }

    private readonly List<TarefaPreaquecimento> fila =
        new List<TarefaPreaquecimento>();
    private bool preaqueceuNestaPartida = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CriarDriver()
    {
        GameObject obj = new GameObject("Pool_Orbit (pre-aquecimento)");
        DontDestroyOnLoad(obj);
        obj.AddComponent<PoolOrbitDriver>();
    }

    void Update()
    {
        bool partidaAtiva = GameManager.Instance != null &&
                            GameManager.Instance.JogoEstaAtivo();
        if (!partidaAtiva)
        {
            // Fora da partida (menu/lobby/fim): arma o pré-aquecimento
            // para a próxima entrada e abandona fila pela metade.
            preaqueceuNestaPartida = false;
            if (fila.Count > 0) fila.Clear();
            return;
        }

        if (!preaqueceuNestaPartida)
        {
            preaqueceuNestaPartida = true;
            MontarFila();
        }

        // 2 criações por quadro: em ~0,5 s a pilha está pronta, sem
        // nenhum quadro pagando a criação de dezenas de objetos.
        int orcamento = 2;
        while (orcamento > 0 && fila.Count > 0)
        {
            TarefaPreaquecimento tarefa = fila[0];
            int criados = PoolOrbit.Preaquecer(
                tarefa.chave, tarefa.quantidade, tarefa.criar,
                tarefa.maximoGuardado, orcamento);
            orcamento -= criados;
            if (PoolOrbit.Contagem(tarefa.chave) >= tarefa.quantidade)
                fila.RemoveAt(0);
            else if (criados == 0)
                fila.RemoveAt(0); // fábrica falhou: não trava a fila
        }
    }

    private void MontarFila()
    {
        fila.Clear();

        // Na qualidade Baixa (Xbox) pré-aquece metade: menos objetos
        // criados na entrada e menos memória parada; os tetos das
        // pilhas continuam os mesmos, então o tiroteio reusando não
        // muda — só os primeiros tiros criam sob demanda, como antes.
        OpcoesOrbit.GarantirCarregado();
        float fatorPreaquecimento =
            OpcoesOrbit.qualidadeGrafica <= 0 ? 0.5f : 1f;
        System.Func<int, int> qtd = quantidade =>
            Mathf.Max(3, Mathf.RoundToInt(quantidade * fatorPreaquecimento));

        // Projéteis primeiro (são os primeiros a sair na batalha).
        fila.Add(new TarefaPreaquecimento
        {
            chave = Projetil.ChavePoolEsfera,
            quantidade = qtd(Projetil.PreaquecerEsfera),
            maximoGuardado = Projetil.MaximoPoolEsfera,
            criar = Projetil.CriarEsferaParaPool
        });

        // Projétil de prefab (líder e torres): o prefab vem do líder da
        // cena; sem prefab ligado, esse caminho nem é usado.
        LiderController lider = RegistroOrbit.Lider;
        if (lider != null && lider.prefabProjetil != null)
        {
            GameObject prefab = lider.prefabProjetil;
            fila.Add(new TarefaPreaquecimento
            {
                chave = Projetil.ChavePoolPrefab(prefab),
                quantidade = qtd(Projetil.PreaquecerPrefab),
                maximoGuardado = Projetil.MaximoPoolPrefab,
                criar = () => Projetil.CriarPrefabParaPool(prefab)
            });
        }

        // Efeitos temporários (faíscas/explosões, expansões, destroços).
        fila.Add(new TarefaPreaquecimento
        {
            chave = EfeitosOrbit.ChavePoolParticulas,
            quantidade = qtd(EfeitosOrbit.PreaquecerParticulas),
            maximoGuardado = EfeitosOrbit.MaximoPoolParticulas,
            criar = EfeitosOrbit.CriarParticulasParaPool
        });
        fila.Add(new TarefaPreaquecimento
        {
            chave = EfeitosOrbit.ChavePoolExpansao,
            quantidade = qtd(EfeitosOrbit.PreaquecerExpansao),
            maximoGuardado = EfeitosOrbit.MaximoPoolExpansao,
            criar = EfeitosOrbit.CriarExpansaoParaPool
        });
        fila.Add(new TarefaPreaquecimento
        {
            chave = EfeitosOrbit.ChavePoolDestroco,
            quantidade = qtd(EfeitosOrbit.PreaquecerDestroco),
            maximoGuardado = EfeitosOrbit.MaximoPoolDestroco,
            criar = EfeitosOrbit.CriarDestrocoParaPool
        });

        // Discos de onda (poder/captura/pouso/morte/cura).
        fila.Add(new TarefaPreaquecimento
        {
            chave = OndaVisual.ChavePool,
            quantidade = qtd(OndaVisual.Preaquecer),
            maximoGuardado = OndaVisual.MaximoPool,
            criar = OndaVisual.CriarParaPool
        });

        // Bolinhas de cura da base central.
        fila.Add(new TarefaPreaquecimento
        {
            chave = FeixeCuraBase.ChavePool,
            quantidade = qtd(FeixeCuraBase.Preaquecer),
            maximoGuardado = FeixeCuraBase.MaximoPool,
            criar = FeixeCuraBase.CriarParaPool
        });
    }
}
