using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DadosLider
{
    public int id;
    public string nome;
    public string faccaoTag;
    // Disparos por personagem (23/12): nomes do tiro normal e
    // do Poder 1; descricaoPoder2 guarda o nome do Poder 2 e,
    // ao fim do catalogo, vira o resumo "tiro | Poder 1 |
    // Poder 2" que a Bolsa ja mostra (sem tela nova).
    public string descricaoTiro;
    public string descricaoPoder1;
    public string descricaoPoder2;
    public int preco;
    public float velocidadeVoo;
    public float vidaMaxima;
    public float danoTiro;
    public int tipoPoder2;
}

[System.Serializable]
public class DadosSkin
{
    public int id;
    public int liderId;       // skin pertence só a este personagem
    public int numeroSkin;    // 0 padrão; 1..3 skins personalizadas
    public string nome;
    public string nomeModelo; // Skin_<lider>_<numero>_<Nome> em Skins/
    public int preco;
    public Color corSkin;
}

[System.Serializable]
public class DadosTropaCatalogo
{
    public int id;
    public string nome;
    public string nomeCurto;
    // Classificação exibida nos cards/detalhes (ex.: "Soldado").
    // Vazia = classificação genérica de tropa/soldado da tela.
    public string classificacao;
    public int custoEnergiaPartida;
    public float tempoConstrucao;
    public int precoLoja;
    public float vidaBase;
    public float danoBase;
    public float velocidade;
    public float alcance;
    public float cadencia;
    public Vector3 escala;
}

public class PerfilManager : MonoBehaviour
{
    public static PerfilManager Instance;

    [Header("Dados do Jogador (Salvos Automaticamente)")]
    public int moedas = 300;
    public int[] faseCampanhaDesbloqueada = new int[3] { 1, 1, 1 };
    public bool[] nivelCampanhaConcluido = new bool[3] { false, false, false };
    public int recordeOndasSobrevivencia = 0;
    public int liderEquipadoId = 0;
    public int skinEquipadaId = 0; // compatibilidade: skin do líder atual
    public int[] skinEquipadaPorLider = new int[10];
    public int[] slotsTropasEquipadas = new int[5] { 0, 1, 2, 3, 4 };

    [Header("Catálogos do Jogo")]
    public List<DadosLider> catalogoLideres = new List<DadosLider>();
    public List<DadosSkin> catalogoSkins = new List<DadosSkin>();
    public List<DadosTropaCatalogo> catalogoTropas = new List<DadosTropaCatalogo>();

    // TESTE (19/12, pedido do Edlu): tudo grátis/desbloqueado por
    // enquanto — naves, skins, tropas (incl. Batedora ET e a
    // exclusiva) e os poderes de cada nave, como se já tivesse
    // comprado tudo. A opção de comprar continua na loja, mas os
    // itens já aparecem comprados e nada debita moedas. Para
    // voltar ao normal depois, é só trocar para false: o save de
    // compras reais continua intacto (nada é gravado como comprado
    // por causa disto).
    public const bool TudoGratisParaTeste = true;

    private HashSet<int> lideresComprados = new HashSet<int>();
    private HashSet<int> skinsCompradas = new HashSet<int>();
    private HashSet<int> tropasCompradas = new HashSet<int>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InicializarCatalogos();
        CarregarPerfil();
    }

    private void InicializarCatalogos()
    {
        catalogoLideres.Clear();
        catalogoLideres.Add(new DadosLider { id = 0, nome = "Vanguarda Estelar", faccaoTag = "Inicial", descricaoTiro = "Pulso Duplo Paralelo", descricaoPoder1 = "Leque Estelar", descricaoPoder2 = "Turbo + Cura", preco = 0, velocidadeVoo = 14f, vidaMaxima = 280f, danoTiro = 22f, tipoPoder2 = 0 });
        catalogoLideres.Add(new DadosLider { id = 1, nome = "Nave Batedora ET", faccaoTag = "ET", descricaoTiro = "Agulha ET Perseguidora", descricaoPoder1 = "Enxame Guiado", descricaoPoder2 = "Voo + Cura", preco = 250, velocidadeVoo = 17.5f, vidaMaxima = 240f, danoTiro = 20f, tipoPoder2 = 0 });
        catalogoLideres.Add(new DadosLider { id = 2, nome = "Mutante Alado Zumbi", faccaoTag = "Zumbi", descricaoTiro = "Cuspe Tóxico em Área", descricaoPoder1 = "Cuspe Nuvem", descricaoPoder2 = "Nuvem Tóxica", preco = 250, velocidadeVoo = 13f, vidaMaxima = 340f, danoTiro = 26f, tipoPoder2 = 1 });
        catalogoLideres.Add(new DadosLider { id = 3, nome = "Comandante Grey", faccaoTag = "ET", descricaoTiro = "Raio Psiônico Perfurante", descricaoPoder1 = "Lanças Mentais", descricaoPoder2 = "Sobrecarga", preco = 450, velocidadeVoo = 16f, vidaMaxima = 290f, danoTiro = 30f, tipoPoder2 = 2 });
        catalogoLideres.Add(new DadosLider { id = 4, nome = "Colosso Infectado", faccaoTag = "Zumbi", descricaoTiro = "Bola Infectada Pesada", descricaoPoder1 = "Bola Infectada", descricaoPoder2 = "Veneno Mortal", preco = 450, velocidadeVoo = 11.5f, vidaMaxima = 450f, danoTiro = 32f, tipoPoder2 = 1 });
        catalogoLideres.Add(new DadosLider { id = 5, nome = "Interceptor Ciborgue", faccaoTag = "Mecha", descricaoTiro = "Rajada Ciborgue", descricaoPoder1 = "Rajada Total", descricaoPoder2 = "Propulsão Máx.", preco = 650, velocidadeVoo = 18.5f, vidaMaxima = 330f, danoTiro = 28f, tipoPoder2 = 0 });
        catalogoLideres.Add(new DadosLider { id = 6, nome = "Rainha Enxame", faccaoTag = "Zumbi", descricaoTiro = "Esporo Ondulante Fragmentável", descricaoPoder1 = "Chuva Esporos", descricaoPoder2 = "Esporo Ácido", preco = 800, velocidadeVoo = 14f, vidaMaxima = 420f, danoTiro = 35f, tipoPoder2 = 1 });
        catalogoLideres.Add(new DadosLider { id = 7, nome = "Arconte Plasmático", faccaoTag = "ET", descricaoTiro = "Arco de Plasma em Cadeia", descricaoPoder1 = "Tempestade", descricaoPoder2 = "Fúria Plasma", preco = 950, velocidadeVoo = 16.5f, vidaMaxima = 360f, danoTiro = 40f, tipoPoder2 = 2 });
        catalogoLideres.Add(new DadosLider { id = 8, nome = "Titã Mecânico X-9", faccaoTag = "Mecha", descricaoTiro = "Canhão de Trilho X-9", descricaoPoder1 = "Tiro de Cerco", descricaoPoder2 = "Blindagem X-9", preco = 1200, velocidadeVoo = 12.5f, vidaMaxima = 540f, danoTiro = 42f, tipoPoder2 = 2 });
        catalogoLideres.Add(new DadosLider { id = 9, nome = "Imperador Galáctico", faccaoTag = "Supremo", descricaoTiro = "Lança Imperial Perseguidora", descricaoPoder1 = "Decreto Real", descricaoPoder2 = "Poder Supremo", preco = 1500, velocidadeVoo = 17f, vidaMaxima = 500f, danoTiro = 48f, tipoPoder2 = 1 });

        // Resumo dos disparos na descricao que a Bolsa exibe
        // ("Poder especial: tiro | Poder 1 | Poder 2"). Os
        // nomes soltos ficam nos campos acima para uso futuro
        // (ex.: rotulo das caixas de poder do HUD de batalha).
        foreach (DadosLider lider in catalogoLideres)
            lider.descricaoPoder2 = lider.descricaoTiro + " | "
                + lider.descricaoPoder1 + " | "
                + lider.descricaoPoder2;

        // Skin personalizada por nave (20/12): cada personagem tem
        // a padrão (0) + 3 skins próprias (1..3), modelo 3D separado
        // parecido com a nave dele, outra cor/estilo. Skin de um
        // personagem nunca equipa em outro. Arquivos futuros:
        // Modelos3D/Skins/Skin_<lider>_<1..3>_<Nome>.fbx (+ textura
        // Texturas/Skins/<mesmo nome>_Color.jpg); sem o FBX, vale a
        // nave padrão dele tingida com corSkin.
        catalogoSkins.Clear();
        string[] nomesSkin = { "Padrão", "Carmesim", "Neon", "Imperial" };
        int[] precosSkin = { 0, 150, 300, 500 };
        Color[] coresSkin =
        {
            new Color(0.15f, 0.55f, 1f), new Color(0.9f, 0.15f, 0.2f),
            new Color(0.65f, 0.15f, 0.95f), new Color(1f, 0.8f, 0.1f)
        };
        foreach (DadosLider lider in catalogoLideres)
            for (int n = 0; n < 4; n++)
                catalogoSkins.Add(new DadosSkin
                {
                    id = lider.id * 10 + n,
                    liderId = lider.id,
                    numeroSkin = n,
                    nome = nomesSkin[n],
                    nomeModelo = ModeloOrbit.NomeSkinLider(lider.id, n),
                    preco = precosSkin[n],
                    corSkin = coresSkin[n]
                });

        // Balanceamento 22/12 (DPS = danoBase/cadencia; eficiencia
        // comparada por energia): Corredor era a tropa mais
        // eficiente do jogo (22,5 DPS por 65) e o Tita dominava
        // vida E dano por energia (400/52 por 260) -- os dois
        // ficaram mais caros/lentos. Tanque, Artilharia e Colosso
        // eram dominados por Rover/Orbital/Walker (mais caros e
        // piores) e ganharam vida/dano. Sniper apagava o Atirador
        // (+50% DPS e +33% alcance por +22% de custo): Sniper
        // caiu um pouco e Atirador subiu. Soldado (base/creep),
        // Walker, Rover (95/4,5s combinados) e Medico (110/5,5s)
        // ficaram como estavam; a cura do Medico caiu no
        // TropaController (6%/s -> 4,5%/s, sem empilhar).
        catalogoTropas.Clear();
        catalogoTropas.Add(new DadosTropaCatalogo { id = 0, nome = "Soldado Recruta", nomeCurto = "Soldado", custoEnergiaPartida = 50, tempoConstrucao = 3.0f, precoLoja = 0, vidaBase = 55f, danoBase = 12f, velocidade = 5.2f, alcance = 6.5f, cadencia = 1.0f, escala = new Vector3(0.6f, 0.6f, 0.6f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 1, nome = "Atirador Preciso", nomeCurto = "Atirador", custoEnergiaPartida = 90, tempoConstrucao = 4.5f, precoLoja = 0, vidaBase = 70f, danoBase = 24f, velocidade = 4.5f, alcance = 10.5f, cadencia = 1.3f, escala = new Vector3(0.55f, 0.95f, 0.55f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 2, nome = "Tanque Blindado", nomeCurto = "Tanque", custoEnergiaPartida = 130, tempoConstrucao = 6.0f, precoLoja = 0, vidaBase = 190f, danoBase = 24f, velocidade = 3.8f, alcance = 7.0f, cadencia = 1.2f, escala = new Vector3(1.1f, 0.65f, 1.1f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 3, nome = "Artilharia Pesada", nomeCurto = "Artilharia", custoEnergiaPartida = 160, tempoConstrucao = 7.5f, precoLoja = 0, vidaBase = 110f, danoBase = 48f, velocidade = 3.0f, alcance = 12.0f, cadencia = 1.8f, escala = new Vector3(0.95f, 0.95f, 1.2f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 4, nome = "Colosso de Cerco", nomeCurto = "Colosso", custoEnergiaPartida = 205, tempoConstrucao = 9.0f, precoLoja = 0, vidaBase = 310f, danoBase = 40f, velocidade = 2.8f, alcance = 8.0f, cadencia = 1.1f, escala = new Vector3(1.4f, 1.3f, 1.4f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 5, nome = "Corredor Mutante (Exclusivo)", nomeCurto = "Corredor", custoEnergiaPartida = 85, tempoConstrucao = 4.0f, precoLoja = 9999, vidaBase = 80f, danoBase = 18f, velocidade = 7.2f, alcance = 5.5f, cadencia = 0.8f, escala = new Vector3(0.65f, 0.7f, 0.65f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 6, nome = "Sniper Alienígena", nomeCurto = "Sniper ET", custoEnergiaPartida = 120, tempoConstrucao = 5.0f, precoLoja = 300, vidaBase = 75f, danoBase = 34f, velocidade = 4.3f, alcance = 14.0f, cadencia = 1.5f, escala = new Vector3(0.55f, 1.1f, 0.55f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 7, nome = "Walker de Plasma", nomeCurto = "Walker", custoEnergiaPartida = 150, tempoConstrucao = 6.5f, precoLoja = 450, vidaBase = 210f, danoBase = 30f, velocidade = 4.0f, alcance = 8.5f, cadencia = 1.0f, escala = new Vector3(1.1f, 1.0f, 1.1f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 8, nome = "Canhão Orbital", nomeCurto = "Orbital", custoEnergiaPartida = 200, tempoConstrucao = 8.0f, precoLoja = 600, vidaBase = 130f, danoBase = 58f, velocidade = 2.6f, alcance = 15.0f, cadencia = 2.0f, escala = new Vector3(1.15f, 1.1f, 1.3f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 9, nome = "Titã Destruidor", nomeCurto = "Titã", custoEnergiaPartida = 295, tempoConstrucao = 11.0f, precoLoja = 850, vidaBase = 380f, danoBase = 46f, velocidade = 3.1f, alcance = 9.0f, cadencia = 1.0f, escala = new Vector3(1.6f, 1.5f, 1.6f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 10, nome = "Rover Blindado", nomeCurto = "Rover", custoEnergiaPartida = 95, tempoConstrucao = 4.5f, precoLoja = 250, vidaBase = 130f, danoBase = 20f, velocidade = 5.6f, alcance = 7.0f, cadencia = 1.0f, escala = new Vector3(1.0f, 0.6f, 1.2f) });
        // ET (19/12): o personagem ET animado vira soldado comprável
        // com a arma na mão (SoldadoETOrbit). Nome só "ET" e
        // classificação Soldado (não é batedor; a Nave Batedora ET é
        // o líder id 1). Tropa leve de tiro: entre o Soldado e o
        // Atirador em custo/alcance, mais rápida que os dois.
        // Números ajustáveis pelo Edlu.
        catalogoTropas.Add(new DadosTropaCatalogo { id = 11, nome = "ET", nomeCurto = "ET", classificacao = "Soldado", custoEnergiaPartida = 80, tempoConstrucao = 4.0f, precoLoja = 300, vidaBase = 80f, danoBase = 17f, velocidade = 5.4f, alcance = 8.5f, cadencia = 0.9f, escala = new Vector3(0.6f, 0.6f, 0.6f) });
        // Caminhão Médico (21/12): suporte puro, NÃO atira
        // (danoBase 0). Colocado no chão, procura o aliado ferido
        // mais perto, vai até ele e cura todos os aliados no raio
        // (alcance = raio de cura; a taxa %/s fica no
        // TropaController). Vida de veículo leve (aguenta chegar
        // na frente, mas precisa de escolta), velocidade entre o
        // Tanque e o Rover. Números provisórios, ajustáveis.
        catalogoTropas.Add(new DadosTropaCatalogo { id = 12, nome = "Caminhão Médico", nomeCurto = "Médico", classificacao = "Suporte", custoEnergiaPartida = 110, tempoConstrucao = 5.5f, precoLoja = 350, vidaBase = 140f, danoBase = 0f, velocidade = 4.8f, alcance = 5.5f, cadencia = 1.0f, escala = new Vector3(1.0f, 0.7f, 1.2f) });
        // Estruturas compráveis (estudo AirMech): constroem na
        // base central como qualquer tropa, o jogador embarca e
        // solta onde quer; depois de soltas ficam FIXAS (ordens
        // não as movem; dá para reembarcar e reposicionar).
        // velocidade 0 = fixa de verdade (o TropaController nem
        // entra no caminho de marcha delas).
        // Torre Fixa: defesa de ponto com vida de pesado e DPS
        // de Artilharia (30 a cada 1,1 s = 27,3/s, alcance 11 m),
        // sem a mobilidade dela -- o preço é o lugar escolhido.
        // Gerador: não atira (dano/alcance 0); rende +3 de
        // energia/s p/ o dono enquanto vivo e solto no chão
        // (GameManager.RendaGeradoresPorSegundo), ou seja, paga
        // os 120 de custo em 40 s se ninguém derrubar. Preços de
        // loja provisórios; no teste continua tudo grátis
        // (TudoGratisParaTeste, como o resto do catálogo).
        catalogoTropas.Add(new DadosTropaCatalogo { id = 13, nome = "Torre Fixa", nomeCurto = "Torre", classificacao = "Estrutura", custoEnergiaPartida = 150, tempoConstrucao = 7.0f, precoLoja = 500, vidaBase = 320f, danoBase = 30f, velocidade = 0f, alcance = 11.0f, cadencia = 1.1f, escala = new Vector3(1.0f, 1.0f, 1.0f) });
        catalogoTropas.Add(new DadosTropaCatalogo { id = 14, nome = "Gerador de Energia", nomeCurto = "Gerador", classificacao = "Estrutura", custoEnergiaPartida = 120, tempoConstrucao = 6.0f, precoLoja = 450, vidaBase = 220f, danoBase = 0f, velocidade = 0f, alcance = 0f, cadencia = 1.0f, escala = new Vector3(1.0f, 1.0f, 1.0f) });
    }

    public void CarregarPerfil()
    {
        if (faseCampanhaDesbloqueada == null || faseCampanhaDesbloqueada.Length < 3)
            faseCampanhaDesbloqueada = new int[3] { 1, 1, 1 };
        if (nivelCampanhaConcluido == null || nivelCampanhaConcluido.Length < 3)
            nivelCampanhaConcluido = new bool[3] { false, false, false };
        if (slotsTropasEquipadas == null || slotsTropasEquipadas.Length < 5)
            slotsTropasEquipadas = new int[5] { 0, 1, 2, 3, 4 };
        moedas = PlayerPrefs.GetInt("Perfil_Moedas", 300);
        for (int n = 0; n < 3; n++)
        {
            // Save fora da faixa (antigo/corrompido) é corrigido
            // na leitura: fase liberada sempre 1..10, e nível
            // concluído libera a Fase 10 para replay.
            faseCampanhaDesbloqueada[n] = Mathf.Clamp(
                PlayerPrefs.GetInt("Perfil_Campanha_" + n, 1), 1, 10);
            nivelCampanhaConcluido[n] = PlayerPrefs.GetInt("Perfil_Campanha_Conc_" + n, 0) == 1;
            if (nivelCampanhaConcluido[n])
                faseCampanhaDesbloqueada[n] = 10;
        }
        recordeOndasSobrevivencia = PlayerPrefs.GetInt("Perfil_RecordeOndas", 0);
        liderEquipadoId = PlayerPrefs.GetInt("Perfil_LiderEquipado", 0);
        if (skinEquipadaPorLider == null || skinEquipadaPorLider.Length < 10)
            skinEquipadaPorLider = new int[10];
        for (int i = 0; i < 10; i++)
        {
            int salva = PlayerPrefs.GetInt("Perfil_SkinLider_" + i, i * 10);
            DadosSkin cand = catalogoSkins.Find(x => x.id == salva);
            skinEquipadaPorLider[i] =
                (cand != null && cand.liderId == i) ? salva : i * 10;
        }
        skinEquipadaId = skinEquipadaPorLider[
            Mathf.Clamp(liderEquipadoId, 0, 9)];

        lideresComprados.Clear();
        lideresComprados.Add(0);
        foreach (var l in catalogoLideres)
            if (PlayerPrefs.GetInt("Lider_Comp_" + l.id, l.id == 0 ? 1 : 0) == 1) lideresComprados.Add(l.id);

        skinsCompradas.Clear();
        foreach (var s in catalogoSkins)
            if (s.numeroSkin == 0 || PlayerPrefs.GetInt(
                "Skin_Comp_" + s.id, 0) == 1) skinsCompradas.Add(s.id);
        // Migração das skins GLOBAIS antigas (ids 0..5, antes da
        // skin por nave de 20/12): 1 Carmesim e 3 Ouro Imperial
        // caem nas chaves novas da Vanguarda (ids 1 e 3) sozinhos;
        // 4 Sombra Neon e 5 Titânio Branco não têm id novo e a
        // compra sumia ao desligar o tudo-grátis. Entram como a
        // Neon (2) e a Imperial (3) da Vanguarda — o mais perto
        // que existe hoje. Chaves antigas ficam intocadas e isto
        // é só união (nunca remove posse), então rodar a cada
        // abertura não duplica nem apaga nada.
        if (PlayerPrefs.GetInt("Skin_Comp_4", 0) == 1)
            skinsCompradas.Add(2);
        if (PlayerPrefs.GetInt("Skin_Comp_5", 0) == 1)
            skinsCompradas.Add(3);
        // Skin equipada antiga era uma só p/ todas as naves
        // ("Perfil_SkinEquipada" 0..5) e nunca era lida no formato
        // novo: semeia a lembrança da Vanguarda com o equivalente,
        // só se o formato novo ainda não gravou nada p/ ela (save
        // que já rodou o formato novo tem a chave nova e manda).
        if (!PlayerPrefs.HasKey("Perfil_SkinLider_0") &&
            PlayerPrefs.HasKey("Perfil_SkinEquipada"))
        {
            int antiga = PlayerPrefs.GetInt(
                "Perfil_SkinEquipada", 0);
            int[] equivalente = { 0, 1, 2, 3, 2, 3 };
            if (antiga >= 0 && antiga < equivalente.Length)
                skinEquipadaPorLider[0] = equivalente[antiga];
        }

        tropasCompradas.Clear();
        for (int i = 0; i < 5; i++) tropasCompradas.Add(i);
        foreach (var t in catalogoTropas)
            if (PlayerPrefs.GetInt("Tropa_Comp_" + t.id, t.id < 5 ? 1 : 0) == 1) tropasCompradas.Add(t.id);

        for (int s = 0; s < 5; s++)
            slotsTropasEquipadas[s] = PlayerPrefs.GetInt("Slot_Tropa_" + s, s);

        SanearPerfilEmMemoria();
    }

    // Save antigo/corrompido, fim do modo de teste (item só
    // liberado, sem compra real) ou campo público mexido por
    // fora (recorde, moedas): valor fora da faixa é corrigido
    // em memória na leitura E antes de cada gravação, para um
    // valor inválido nunca voltar ao disco nem deixar Bolsa/
    // Loja vazias ou a batalha com nave/skin/tropa que não é
    // do jogador. No modo de teste Possui* é true p/ tudo do
    // catálogo, então nada muda para o Edlu testar. Nunca
    // apaga chave nem posse real: só volta o EQUIPADO ao
    // padrão quando ele não é válido/possuído.
    private void SanearPerfilEmMemoria()
    {
        if (faseCampanhaDesbloqueada == null ||
            faseCampanhaDesbloqueada.Length < 3)
            faseCampanhaDesbloqueada = new int[3] { 1, 1, 1 };
        if (nivelCampanhaConcluido == null ||
            nivelCampanhaConcluido.Length < 3)
            nivelCampanhaConcluido = new bool[3];
        if (slotsTropasEquipadas == null ||
            slotsTropasEquipadas.Length < 5)
            slotsTropasEquipadas = new int[5] { 0, 1, 2, 3, 4 };
        if (skinEquipadaPorLider == null ||
            skinEquipadaPorLider.Length < 10)
            skinEquipadaPorLider = new int[10];
        for (int n = 0; n < 3; n++)
        {
            faseCampanhaDesbloqueada[n] = Mathf.Clamp(
                faseCampanhaDesbloqueada[n], 1, 10);
            if (nivelCampanhaConcluido[n])
                faseCampanhaDesbloqueada[n] = 10;
        }
        moedas = Mathf.Clamp(moedas, 0, 999999999);
        recordeOndasSobrevivencia =
            Mathf.Max(0, recordeOndasSobrevivencia);
        if (!PossuiLider(liderEquipadoId)) liderEquipadoId = 0;
        for (int i = 0; i < 10; i++)
        {
            DadosSkin equipada = catalogoSkins.Find(
                x => x.id == skinEquipadaPorLider[i]);
            if (equipada == null || equipada.liderId != i ||
                !PossuiSkin(skinEquipadaPorLider[i]))
                skinEquipadaPorLider[i] = i * 10;
        }
        skinEquipadaId = skinEquipadaPorLider[
            Mathf.Clamp(liderEquipadoId, 0, 9)];

        // Esquadrão: posição com tropa repetida, fora do
        // catálogo ou sem posse ganha a primeira tropa possuída
        // que ainda não está no esquadrão (as 5 iniciais são
        // sempre possuídas, então sempre há substituta).
        HashSet<int> tropasNoEsquadrao = new HashSet<int>();
        for (int s = 0; s < 5; s++)
        {
            int cand = slotsTropasEquipadas[s];
            if (catalogoTropas.Exists(x => x.id == cand) &&
                PossuiTropa(cand) && !tropasNoEsquadrao.Contains(cand))
            {
                tropasNoEsquadrao.Add(cand);
                continue;
            }
            DadosTropaCatalogo substituta = catalogoTropas.Find(
                x => PossuiTropa(x.id) &&
                    !tropasNoEsquadrao.Contains(x.id));
            slotsTropasEquipadas[s] =
                substituta != null ? substituta.id : s;
            tropasNoEsquadrao.Add(slotsTropasEquipadas[s]);
        }
    }

    public void SalvarPerfil()
    {
        // Grava só valor saneado (ver SanearPerfilEmMemoria):
        // array curto/nulo ou equipado inválido não quebra o
        // save nem volta ao disco.
        SanearPerfilEmMemoria();
        PlayerPrefs.SetInt("Perfil_Moedas", moedas);
        for (int n = 0; n < 3; n++)
        {
            PlayerPrefs.SetInt("Perfil_Campanha_" + n, faseCampanhaDesbloqueada[n]);
            PlayerPrefs.SetInt("Perfil_Campanha_Conc_" + n, nivelCampanhaConcluido[n] ? 1 : 0);
        }
        PlayerPrefs.SetInt("Perfil_RecordeOndas", recordeOndasSobrevivencia);
        PlayerPrefs.SetInt("Perfil_LiderEquipado", liderEquipadoId);
        PlayerPrefs.SetInt("Perfil_SkinEquipada", skinEquipadaId);
        if (skinEquipadaPorLider != null)
            for (int i = 0; i < Mathf.Min(10, skinEquipadaPorLider.Length); i++)
                PlayerPrefs.SetInt("Perfil_SkinLider_" + i,
                    skinEquipadaPorLider[i]);

        foreach (int id in lideresComprados) PlayerPrefs.SetInt("Lider_Comp_" + id, 1);
        foreach (int id in skinsCompradas) PlayerPrefs.SetInt("Skin_Comp_" + id, 1);
        foreach (int id in tropasCompradas) PlayerPrefs.SetInt("Tropa_Comp_" + id, 1);
        for (int s = 0; s < 5; s++) PlayerPrefs.SetInt("Slot_Tropa_" + s, slotsTropasEquipadas[s]);

        PlayerPrefs.Save();
    }

    public bool NivelTorreEstaLiberado(int nivelIndex)
    {
        if (nivelCampanhaConcluido == null ||
            nivelCampanhaConcluido.Length < 3)
            nivelCampanhaConcluido = new bool[3];
        if (nivelIndex <= 0) return true;
        if (nivelIndex == 1) return nivelCampanhaConcluido[0];
        if (nivelIndex == 2) return nivelCampanhaConcluido[1];
        return false;
    }

    public void RegistrarVitoriaFaseTorre(int nivelIndex, int faseVencida)
    {
        nivelIndex = Mathf.Clamp(nivelIndex, 0, 2);
        faseVencida = Mathf.Clamp(faseVencida, 1, 10);
        if (faseCampanhaDesbloqueada == null ||
            faseCampanhaDesbloqueada.Length < 3)
            faseCampanhaDesbloqueada = new int[3] { 1, 1, 1 };
        if (nivelCampanhaConcluido == null ||
            nivelCampanhaConcluido.Length < 3)
            nivelCampanhaConcluido = new bool[3];
        if (faseVencida >= faseCampanhaDesbloqueada[nivelIndex] && faseVencida < 10)
            faseCampanhaDesbloqueada[nivelIndex] = faseVencida + 1;
        if (faseVencida == 10)
        {
            nivelCampanhaConcluido[nivelIndex] = true;
            // Fechar o nível libera a Fase 10 para replay (antes
            // podia ficar concluído com a grade travada atrás).
            faseCampanhaDesbloqueada[nivelIndex] = 10;
        }
        SalvarPerfil();
    }

    // Esta fase deste nível já foi vencida alguma vez? (pelo
    // save: fases antes da liberada, ou a 10 com nível fechado).
    // Decide recompensa cheia x repetição e os textos de fim.
    public bool FaseCampanhaJaConcluida(int nivelIndex, int fase)
    {
        nivelIndex = Mathf.Clamp(nivelIndex, 0, 2);
        fase = Mathf.Clamp(fase, 1, 10);
        if (nivelCampanhaConcluido != null &&
            nivelIndex < nivelCampanhaConcluido.Length &&
            nivelCampanhaConcluido[nivelIndex])
            return true;
        if (faseCampanhaDesbloqueada == null ||
            nivelIndex >= faseCampanhaDesbloqueada.Length)
            return false;
        return fase < Mathf.Clamp(
            faseCampanhaDesbloqueada[nivelIndex], 1, 10);
    }

    // Posse REAL gravada no save, ignorando o tudo-grátis de
    // teste: é o que o brinde de chefe confere antes de gravar
    // o desbloqueio (senão, no teste, ele nunca era gravado).
    public bool PossuiLiderReal(int id) => lideresComprados.Contains(id);
    public bool PossuiSkinReal(int id) => skinsCompradas.Contains(id);
    public bool PossuiTropaReal(int id) => tropasCompradas.Contains(id);

    public void AdicionarMoedas(int qtd)
    {
        // Soma com teto e piso: recompensa nunca estoura o int
        // (virando saldo negativo) nem deixa saldo negativo.
        // Salva mesmo com qtd 0: quem chamou pode ter mexido no
        // recorde logo antes (derrota na onda 0) e ele persiste.
        moedas = (int)System.Math.Max(0L, System.Math.Min(
            999999999L, (long)moedas + qtd));
        SalvarPerfil();
    }

    // ---- Labirinto (nome novo do modo de fases; os métodos "Torre" acima
    // continuam existindo para não quebrar nada — o save é o mesmo) ----
    public bool NivelLabirintoEstaLiberado(int nivelIndex) => NivelTorreEstaLiberado(nivelIndex);
    public void RegistrarVitoriaFaseLabirinto(int nivelIndex, int faseVencida)
        => RegistrarVitoriaFaseTorre(nivelIndex, faseVencida);

    // Quantidade de fases já liberadas somando os 3 níveis da Campanha.
    public int TotalFasesLabirintoLiberadas()
    {
        int total = 0;
        for (int n = 0; n < 3; n++)
            total += Mathf.Clamp(faseCampanhaDesbloqueada[n], 1, 10);
        return total;
    }

    public int QuantidadeLideresComprados() =>
        TudoGratisParaTeste ? catalogoLideres.Count : lideresComprados.Count;
    public int QuantidadeSkinsCompradas() =>
        TudoGratisParaTeste ? catalogoSkins.Count : skinsCompradas.Count;
    public int QuantidadeTropasCompradas() =>
        TudoGratisParaTeste ? catalogoTropas.Count : tropasCompradas.Count;

    // Coleção REAL do save, ignorando o modo de teste: é o que
    // conquista (Colecionador) e a tela de Progresso mostram,
    // para o "tudo liberado" não fingir coleção completa nem
    // desbloquear conquista sozinho. Skins contam só as
    // personalizadas (1..3), sem as 10 padrão.
    public int QuantidadeLideresCompradosReais() => lideresComprados.Count;
    public int QuantidadeTropasCompradasReais() => tropasCompradas.Count;
    public int QuantidadeSkinsCompradasReais() =>
        catalogoSkins.FindAll(s => s.numeroSkin > 0 &&
            skinsCompradas.Contains(s.id)).Count;

    // Fases distintas da Campanha já concluídas (0..30), pelo
    // save: nível fechado vale 10; senão, as fases antes da
    // liberada atual. Repetir fase não infla este número.
    public int FasesCampanhaConcluidasDistintas()
    {
        int total = 0;
        for (int n = 0; n < 3; n++)
            total += nivelCampanhaConcluido[n]
                ? 10
                : Mathf.Clamp(faseCampanhaDesbloqueada[n] - 1, 0, 9);
        return total;
    }
    // Desbloqueio sem compra (recompensa de chefe/conquista):
    // grava no save real mesmo no teste com tudo grátis.
    // Id fora do catálogo é ignorado: gravar chave órfã inflava
    // a coleção real (conquista Colecionador) até a próxima
    // abertura, quando a leitura a descartava em silêncio.
    public void DesbloquearLiderGratis(int id) { if (catalogoLideres.Exists(x => x.id == id) && !lideresComprados.Contains(id)) { lideresComprados.Add(id); SalvarPerfil(); } }
    public void DesbloquearSkinGratis(int id) { if (catalogoSkins.Exists(x => x.id == id) && !skinsCompradas.Contains(id)) { skinsCompradas.Add(id); SalvarPerfil(); } }
    public void DesbloquearTropaGratis(int id) { if (catalogoTropas.Exists(x => x.id == id) && !tropasCompradas.Contains(id)) { tropasCompradas.Add(id); SalvarPerfil(); } }

    // No modo de teste tudo conta como já comprado (só ids que
    // existem no catálogo); fora dele, vale o save de sempre.
    public bool PossuiLider(int id) => lideresComprados.Contains(id) ||
        (TudoGratisParaTeste && catalogoLideres.Exists(x => x.id == id));
    public bool PossuiSkin(int id)
    {
        DadosSkin item = catalogoSkins.Find(x => x.id == id);
        return item != null && (item.numeroSkin == 0 ||
            skinsCompradas.Contains(id) || TudoGratisParaTeste);
    }

    public List<DadosSkin> SkinsDoLider(int liderId) =>
        catalogoSkins.FindAll(x => x.liderId == liderId);
    public List<DadosSkin> SkinsDoLiderEquipado() =>
        SkinsDoLider(liderEquipadoId);
    public bool PossuiTropa(int id) => tropasCompradas.Contains(id) ||
        (TudoGratisParaTeste && catalogoTropas.Exists(x => x.id == id));

    public bool ComprarLider(int id)
    {
        DadosLider item = catalogoLideres.Find(x => x.id == id);
        if (item == null) return false;
        if (TudoGratisParaTeste) { liderEquipadoId = id; SalvarPerfil(); return true; }
        if (PossuiLider(id) || moedas < item.preco) return false;
        moedas -= item.preco;
        lideresComprados.Add(id);
        liderEquipadoId = id;
        SalvarPerfil();
        return true;
    }

    public bool ComprarSkin(int id)
    {
        DadosSkin item = catalogoSkins.Find(x => x.id == id);
        if (item == null || item.liderId != liderEquipadoId) return false;
        if (TudoGratisParaTeste) { EquiparSkin(id); return true; }
        if (PossuiSkin(id) || moedas < item.preco) return false;
        moedas -= item.preco;
        skinsCompradas.Add(id);
        skinEquipadaPorLider[item.liderId] = id;
        skinEquipadaId = id;
        SalvarPerfil();
        return true;
    }

    public bool ComprarTropa(int id)
    {
        DadosTropaCatalogo item = catalogoTropas.Find(x => x.id == id);
        if (item == null) return false;
        if (TudoGratisParaTeste) return true;
        if (PossuiTropa(id) || moedas < item.precoLoja) return false;
        moedas -= item.precoLoja;
        tropasCompradas.Add(id);
        SalvarPerfil();
        return true;
    }

    public void EquiparLider(int id)
    {
        if (!PossuiLider(id)) return;
        if (skinEquipadaPorLider == null ||
            skinEquipadaPorLider.Length < 10)
            skinEquipadaPorLider = new int[10];
        liderEquipadoId = id;
        // Cada nave lembra a própria skin equipada.
        skinEquipadaId = skinEquipadaPorLider[Mathf.Clamp(id, 0, 9)];
        SalvarPerfil();
    }
    public void EquiparSkin(int id)
    {
        DadosSkin item = catalogoSkins.Find(x => x.id == id);
        if (item == null || item.liderId != liderEquipadoId ||
            !PossuiSkin(id)) return;
        skinEquipadaPorLider[item.liderId] = id;
        skinEquipadaId = id;
        SalvarPerfil();
    }
    public void EquiparTropaNoSlot(int slotIndex, int tropaId)
    {
        if (slotIndex < 0 || slotIndex >= 5 || !PossuiTropa(tropaId))
            return;
        // Tropa que já está no esquadrão troca de posição com a
        // da posição alvo (antes a Bolsa ignorava o clique e
        // não dava para reordenar o esquadrão; e nenhum caminho
        // pode duplicar a mesma tropa em duas posições).
        int posicaoAtual = -1;
        for (int i = 0; i < 5; i++)
            if (slotsTropasEquipadas[i] == tropaId) posicaoAtual = i;
        if (posicaoAtual == slotIndex) return;
        if (posicaoAtual >= 0)
            slotsTropasEquipadas[posicaoAtual] =
                slotsTropasEquipadas[slotIndex];
        slotsTropasEquipadas[slotIndex] = tropaId;
        SalvarPerfil();
    }

    public DadosLider ObterLiderEquipado() => catalogoLideres.Find(x => x.id == liderEquipadoId) ?? catalogoLideres[0];
    // Skin lembrada de um personagem qualquer (não só o
    // equipado): a Bolsa mostra a skin da nave focada, não a
    // da nave equipada.
    public DadosSkin ObterSkinDoLider(int liderId)
    {
        if (skinEquipadaPorLider == null ||
            skinEquipadaPorLider.Length < 10)
            skinEquipadaPorLider = new int[10];
        int id = skinEquipadaPorLider[Mathf.Clamp(liderId, 0, 9)];
        return catalogoSkins.Find(x => x.id == id && x.liderId == liderId)
            ?? catalogoSkins.Find(x => x.liderId == liderId && x.numeroSkin == 0);
    }
    public DadosSkin ObterSkinEquipada() => ObterSkinDoLider(liderEquipadoId);
    public DadosTropaCatalogo ObterTropaNoSlot(int slot)
    {
        int s = Mathf.Clamp(slot, 0, 4);
        if (catalogoTropas == null || catalogoTropas.Count == 0)
            return null;
        int id = slotsTropasEquipadas != null &&
            s < slotsTropasEquipadas.Length
            ? slotsTropasEquipadas[s] : s;
        return catalogoTropas.Find(x => x.id == id)
            ?? catalogoTropas[Mathf.Min(s, catalogoTropas.Count - 1)];
    }
}