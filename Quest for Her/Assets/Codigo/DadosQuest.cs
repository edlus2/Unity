using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Dados, catalogos e regras numericas do Quest for Her (Lote 1).
    // ATENCAO: nomes de monstros, stats, precos e recompensas sao
    // PROVISORIOS (o Edlu ainda nao definiu o sistema de batalha em
    // detalhe). O manual dele manda na estrutura: 1 jogador, pai OU mae,
    // vilarejo no centro, 5 regioes com subchefe e chave, arenas
    // opcionais, Portao das 5 Chaves e chefe final no Reino das Sombras.
    // ------------------------------------------------------------------

    public enum Regiao
    {
        Vilarejo = 0,
        Vulcao = 1,
        Deserto = 2,
        Ilhas = 3,
        Floresta = 4,
        Gelo = 5,
        Sombras = 6
    }

    public enum TipoCasa
    {
        Vilarejo,
        EntradaVilarejo,
        Batalha,
        Evento,
        Bau,
        Neutra,
        Arena,
        Subchefe,
        Portao,
        ChefeFinal
    }

    // Casa do tabuleiro, vinda de Assets/Resources/Mapa/mapa.json
    [Serializable]
    public class CasaDados
    {
        public int id;
        public int regiao;
        public string tipo;
        public float x;
        public float z;
        public int nivel;
        public string rotulo;
        public bool alemPortao;
        public List<int> vizinhos = new List<int>();

        public Regiao RegiaoEnum { get { return (Regiao)regiao; } }
        public Vector3 Posicao { get { return new Vector3(x, 0f, z); } }

        public TipoCasa TipoEnum
        {
            get
            {
                TipoCasa t;
                if (Enum.TryParse(tipo, out t)) return t;
                return TipoCasa.Neutra;
            }
        }
    }

    [Serializable]
    public class MapaDados
    {
        public List<CasaDados> casas = new List<CasaDados>();
    }

    // Save completo (PlayerPrefs + JsonUtility)
    [Serializable]
    public class SaveJogo
    {
        public int versao = 1;
        public int heroi;               // 0 = pai, 1 = mae
        public int nivel = 1;
        public int xp;
        public int hp;
        public int mp;
        public int ouro = 120;
        public int banco;
        public int casaAtual;
        public int turnos;
        public bool envenenado;
        public bool portaoAberto;
        public bool chefeFinalDerrotado;
        public List<int> itens = new List<int> { 2, 1, 0, 0, 0 };
        public List<bool> chaves = new List<bool> { false, false, false, false, false };
        public List<bool> arenas = new List<bool> { false, false, false, false, false };
        public List<bool> habilidades = new List<bool> { false, false, false, false, false };
        public int armaNivel;
        public int escudoNivel;
        public int cajadoNivel;
        public int armaduraNivel;
        public int missaoAtual = -1;
        public int missaoProgresso;
        public List<bool> missoesFeitas = new List<bool> { false, false, false, false, false, false };
        public List<int> derrotadosPorRegiao = new List<int> { 0, 0, 0, 0, 0, 0, 0 };
        public int vitorias;
        public int derrotas;

        public int TotalChaves
        {
            get
            {
                int n = 0;
                foreach (bool c in chaves) if (c) n++;
                return n;
            }
        }

        // Garante tamanhos das listas mesmo se o save vier de versao antiga.
        public void Normalizar()
        {
            Garantir(itens, 5, 0);
            Garantir(chaves, 5, false);
            Garantir(arenas, 5, false);
            Garantir(habilidades, 5, false);
            Garantir(missoesFeitas, Catalogo.Missoes.Length, false);
            Garantir(derrotadosPorRegiao, 7, 0);
            nivel = Mathf.Max(1, nivel);
            ouro = Mathf.Max(0, ouro);
            banco = Mathf.Max(0, banco);
        }

        static void Garantir<T>(List<T> lista, int tamanho, T padrao)
        {
            if (lista == null) return;
            while (lista.Count < tamanho) lista.Add(padrao);
        }
    }

    public class ItemDef
    {
        public string nome;
        public string descricao;
        public int preco;
        public ItemDef(string nome, string descricao, int preco)
        {
            this.nome = nome; this.descricao = descricao; this.preco = preco;
        }
    }

    public class MonstroDef
    {
        public string nome;
        public int forma;          // 0 humanoide, 1 quadrupede, 2 voador, 3 serpente, 4 golem, 5 aquatico
        public Color cor;
        public Color detalhe;
        public int hp;
        public int ataque;
        public int defesa;
        public int xp;
        public int ouroMin;
        public int ouroMax;
        public int fraqueza;       // 0 = fisico, 1 = magia
        public float chanceVeneno;
        public string modelo;      // nome do FBX esperado em Resources/Modelos3D/...
        public float escala = 1f;

        public MonstroDef(string nome, int forma, Color cor, Color detalhe, int hp,
                          int ataque, int defesa, int xp, int ouroMin, int ouroMax,
                          int fraqueza, float chanceVeneno, string modelo)
        {
            this.nome = nome; this.forma = forma; this.cor = cor; this.detalhe = detalhe;
            this.hp = hp; this.ataque = ataque; this.defesa = defesa; this.xp = xp;
            this.ouroMin = ouroMin; this.ouroMax = ouroMax; this.fraqueza = fraqueza;
            this.chanceVeneno = chanceVeneno; this.modelo = modelo;
        }
    }

    // Inimigo concreto de uma batalha (stats ja escalados pela casa)
    public class Inimigo
    {
        public MonstroDef def;
        public string nome;
        public int hpMax;
        public int hp;
        public int ataque;
        public int defesa;
        public int xp;
        public int ouro;
        public bool ehChefe;
        public bool ehElite;
        public int regiao;
    }

    public class MissaoDef
    {
        public string nome;
        public string descricao;
        public int tipo;           // 0 derrotar monstros, 1 vencer arena, 2 obter chave
        public int regiaoAlvo;     // 0 = qualquer regiao
        public int quantidade;
        public int recompensaOuro;
        public int recompensaItem; // indice no catalogo de itens, -1 = nenhum
        public MissaoDef(string nome, string descricao, int tipo, int regiaoAlvo,
                         int quantidade, int recompensaOuro, int recompensaItem)
        {
            this.nome = nome; this.descricao = descricao; this.tipo = tipo;
            this.regiaoAlvo = regiaoAlvo; this.quantidade = quantidade;
            this.recompensaOuro = recompensaOuro; this.recompensaItem = recompensaItem;
        }
    }

    public static class Catalogo
    {
        public static readonly string[] NomesRegiao =
        {
            "Vilarejo Inicial", "Vulcão", "Deserto", "Ilhas da Tempestade",
            "Floresta Anciã", "Reino de Gelo", "Reino das Sombras"
        };

        // indice 0..4 = regioes 1..5
        public static readonly string[] NomesChave =
        {
            "Chave de Fogo", "Chave de Areia", "Chave das Tempestades",
            "Chave da Natureza", "Chave de Gelo"
        };

        public static readonly Color[] CoresChave =
        {
            new Color(0.95f, 0.35f, 0.10f), new Color(0.90f, 0.70f, 0.25f),
            new Color(0.20f, 0.55f, 0.95f), new Color(0.30f, 0.75f, 0.35f),
            new Color(0.65f, 0.90f, 1.00f)
        };

        public static readonly Color[] CoresRegiao =
        {
            new Color(0.45f, 0.75f, 0.35f), // vilarejo
            new Color(0.35f, 0.22f, 0.20f), // vulcao
            new Color(0.90f, 0.76f, 0.48f), // deserto
            new Color(0.16f, 0.45f, 0.75f), // ilhas (mar)
            new Color(0.20f, 0.55f, 0.28f), // floresta
            new Color(0.88f, 0.94f, 1.00f), // gelo
            new Color(0.30f, 0.26f, 0.42f)  // sombras
        };

        // Recompensa unica de cada arena (indice 0..4 = regioes 1..5)
        public static readonly string[] NomesRecompensaArena =
        {
            "Espada de Lava + Resistência ao Fogo",
            "Botas do Passo Leve",
            "Cajado da Tempestade + Bênção das Marés",
            "Armadura de Carvalho + Pele de Carvalho",
            "Escudo Glacial + Coração Gelado"
        };

        public static readonly string[] DescricoesRecompensaArena =
        {
            "+8 de Ataque e metade do dano dos monstros do Vulcão.",
            "A roleta anda +1 casa e fugir de batalha comum sempre funciona.",
            "+5 de Magia e recupera 5% do HP ao vencer uma batalha.",
            "+4 de Defesa e recupera 2 de HP a cada casa andada.",
            "+3 de Defesa e 20% de chance de o inimigo congelar e perder o turno."
        };

        public static readonly ItemDef[] Itens =
        {
            new ItemDef("Poção de Vida", "Recupera 50% do HP máximo.", 40),
            new ItemDef("Poção de Mana", "Recupera 50% do MP máximo.", 35),
            new ItemDef("Antídoto", "Cura envenenamento.", 25),
            new ItemDef("Elixir", "Recupera todo o HP e todo o MP.", 150),
            new ItemDef("Pergaminho de Viagem", "Volta na hora para o Vilarejo Inicial (fora de batalha).", 80)
        };

        // Equipamentos do ferreiro: 4 pecas x niveis 0..5 (provisorio)
        public static readonly string[] NomesPeca = { "Arma", "Escudo", "Cajado", "Armadura" };
        public static readonly string[,] NomesEquipamento =
        {
            { "Espada de Madeira", "Espada Curta", "Espada de Ferro", "Espada de Aço", "Espada Rúnica", "Espada Real" },
            { "Escudo de Madeira", "Escudo Reforçado", "Escudo de Ferro", "Escudo de Aço", "Escudo Rúnico", "Escudo Real" },
            { "Cajado Simples", "Cajado de Carvalho", "Cajado de Cristal", "Cajado Rúnico", "Cajado do Arcanjo", "Cajado Real" },
            { "Roupa de Viagem", "Armadura de Couro", "Couro Reforçado", "Cota de Malha", "Armadura de Placas", "Armadura Real" }
        };
        public static readonly int[,] BonusEquipamento =
        {
            { 0, 3, 6, 10, 15, 21 },   // arma -> ataque
            { 1, 3, 5, 8, 11, 15 },    // escudo -> defesa
            { 1, 3, 6, 10, 15, 21 },   // cajado -> magia
            { 0, 2, 4, 7, 10, 14 }     // armadura -> defesa
        };
        // preco para subir DO nivel i para i+1
        public static readonly int[] PrecoUpgrade = { 80, 180, 350, 650, 1100 };

        public static readonly MissaoDef[] Missoes =
        {
            new MissaoDef("Estradas perigosas", "Derrote 3 monstros em qualquer região.", 0, 0, 3, 100, -1),
            new MissaoDef("Cinzas do Vulcão", "Derrote 3 monstros no Vulcão.", 0, 1, 3, 150, 0),
            new MissaoDef("Areias inquietas", "Derrote 3 monstros no Deserto.", 0, 2, 3, 200, 1),
            new MissaoDef("Glória na arena", "Vença o desafio de qualquer arena.", 1, 0, 1, 300, 3),
            new MissaoDef("A primeira chave", "Obtenha qualquer uma das 5 chaves.", 2, 0, 1, 250, 4),
            new MissaoDef("Sombras ao norte", "Derrote 5 monstros no Reino das Sombras.", 0, 6, 5, 600, 3)
        };

        // Dicas da taverna (fraquezas provisorias)
        public static readonly string[] DicasTaverna =
        {
            "O Vilarejo é porto seguro: descanse na hospedaria e guarde o ouro no banco antes de viajar.",
            "No Vulcão, os monstros de pedra e cinza têm defesa alta: magia fura melhor que espada.",
            "No Deserto, múmias e serpentes temem magia; o escorpião, pelo contrário, cai no golpe físico.",
            "Nas Ilhas, criaturas do mar resistem a magia. Confie na espada e leve antídoto para a enguia.",
            "Na Floresta, espíritos quase não sentem a espada: use magia. O lobo musgoso cai no físico.",
            "No Gelo, quase tudo é fraco contra magia de fogo... digo, contra magia em geral. Leve poções de mana.",
            "No Reino das Sombras, espectros só caem com magia e o Chefe das Sombras não perdoa descuido: vá de HP cheio."
        };

        static Color C(float r, float g, float b) { return new Color(r, g, b); }

        // Monstros comuns por regiao (indice = regiao). Nomes/stats PROVISORIOS.
        public static readonly MonstroDef[][] MonstrosPorRegiao =
        {
            new MonstroDef[0],
            new[] // 1 Vulcao
            {
                new MonstroDef("Goblin de Brasa", 0, C(0.75f,0.35f,0.15f), C(0.95f,0.70f,0.20f), 38, 11, 2, 35, 20, 45, 0, 0f, "Monstro_Vulcao_GoblinDeBrasa"),
                new MonstroDef("Morcego de Lava", 2, C(0.45f,0.20f,0.18f), C(0.95f,0.45f,0.10f), 30, 13, 1, 32, 15, 40, 0, 0f, "Monstro_Vulcao_MorcegoDeLava"),
                new MonstroDef("Salamandra Ígnea", 1, C(0.85f,0.30f,0.10f), C(1.00f,0.80f,0.25f), 48, 14, 4, 45, 30, 60, 1, 0.10f, "Monstro_Vulcao_SalamandraIgnea"),
                new MonstroDef("Golem de Cinzas", 4, C(0.40f,0.38f,0.40f), C(0.95f,0.40f,0.10f), 70, 15, 8, 60, 40, 80, 1, 0f, "Monstro_Vulcao_GolemDeCinzas")
            },
            new[] // 2 Deserto
            {
                new MonstroDef("Escorpião de Areia", 1, C(0.80f,0.60f,0.25f), C(0.45f,0.30f,0.15f), 55, 16, 5, 55, 35, 70, 0, 0.25f, "Monstro_Deserto_EscorpiaoDeAreia"),
                new MonstroDef("Múmia Errante", 0, C(0.85f,0.80f,0.65f), C(0.60f,0.50f,0.35f), 65, 17, 4, 65, 45, 90, 1, 0.10f, "Monstro_Deserto_MumiaErrante"),
                new MonstroDef("Bandido das Dunas", 0, C(0.55f,0.40f,0.25f), C(0.80f,0.20f,0.20f), 58, 19, 4, 60, 60, 120, 0, 0f, "Monstro_Deserto_BandidoDasDunas"),
                new MonstroDef("Serpente do Oásis", 3, C(0.35f,0.65f,0.40f), C(0.90f,0.85f,0.40f), 62, 18, 3, 68, 40, 85, 1, 0.30f, "Monstro_Deserto_SerpenteDoOasis")
            },
            new[] // 3 Ilhas da Tempestade
            {
                new MonstroDef("Caranguejo Tempestuoso", 5, C(0.85f,0.35f,0.25f), C(0.95f,0.75f,0.45f), 85, 20, 9, 80, 50, 100, 0, 0f, "Monstro_Ilhas_CaranguejoTempestuoso"),
                new MonstroDef("Pirata Afogado", 0, C(0.30f,0.45f,0.55f), C(0.15f,0.20f,0.30f), 78, 23, 5, 85, 80, 150, 0, 0f, "Monstro_Ilhas_PirataAfogado"),
                new MonstroDef("Enguia Elétrica", 3, C(0.25f,0.55f,0.80f), C(0.95f,0.90f,0.30f), 70, 24, 3, 90, 45, 95, 0, 0.20f, "Monstro_Ilhas_EnguiaEletrica"),
                new MonstroDef("Sereia Sombria", 5, C(0.35f,0.70f,0.65f), C(0.55f,0.30f,0.70f), 82, 25, 5, 100, 70, 140, 0, 0.10f, "Monstro_Ilhas_SereiaSombria")
            },
            new[] // 4 Floresta Ancia
            {
                new MonstroDef("Lobo Musgoso", 1, C(0.35f,0.50f,0.30f), C(0.55f,0.40f,0.25f), 95, 26, 6, 105, 55, 110, 0, 0f, "Monstro_Floresta_LoboMusgoso"),
                new MonstroDef("Cogumelo Vivo", 0, C(0.90f,0.85f,0.70f), C(0.85f,0.25f,0.20f), 88, 24, 7, 100, 45, 95, 0, 0.25f, "Monstro_Floresta_CogumeloVivo"),
                new MonstroDef("Aranha Anciã", 1, C(0.30f,0.22f,0.35f), C(0.70f,0.25f,0.25f), 100, 29, 6, 120, 70, 140, 1, 0.30f, "Monstro_Floresta_AranhaAncia"),
                new MonstroDef("Espírito da Mata", 2, C(0.55f,0.85f,0.60f), C(0.90f,1.00f,0.80f), 90, 30, 4, 130, 65, 130, 1, 0f, "Monstro_Floresta_EspiritoDaMata")
            },
            new[] // 5 Reino de Gelo
            {
                new MonstroDef("Lobo de Gelo", 1, C(0.85f,0.92f,1.00f), C(0.45f,0.65f,0.90f), 120, 32, 8, 140, 70, 140, 1, 0f, "Monstro_Gelo_LoboDeGelo"),
                new MonstroDef("Boneco Amaldiçoado", 0, C(0.95f,0.97f,1.00f), C(0.90f,0.40f,0.15f), 115, 30, 7, 135, 60, 125, 1, 0f, "Monstro_Gelo_BonecoAmaldicoado"),
                new MonstroDef("Coruja Glacial", 2, C(0.70f,0.85f,0.95f), C(0.25f,0.40f,0.70f), 105, 35, 6, 150, 75, 150, 1, 0f, "Monstro_Gelo_CorujaGlacial"),
                new MonstroDef("Yeti Jovem", 4, C(0.92f,0.95f,0.98f), C(0.55f,0.65f,0.80f), 160, 34, 11, 170, 90, 180, 1, 0f, "Monstro_Gelo_YetiJovem")
            },
            new[] // 6 Reino das Sombras
            {
                new MonstroDef("Cultista Sombrio", 0, C(0.25f,0.20f,0.40f), C(0.65f,0.30f,0.90f), 140, 36, 8, 180, 90, 180, 0, 0.10f, "Monstro_Sombras_CultistaSombrio"),
                new MonstroDef("Gárgula", 2, C(0.40f,0.40f,0.48f), C(0.70f,0.30f,0.90f), 155, 38, 12, 195, 85, 170, 0, 0f, "Monstro_Sombras_Gargula"),
                new MonstroDef("Cavaleiro Sombrio", 0, C(0.18f,0.18f,0.28f), C(0.60f,0.25f,0.85f), 175, 41, 13, 220, 120, 240, 0, 0f, "Monstro_Sombras_CavaleiroSombrio"),
                new MonstroDef("Espectro", 2, C(0.65f,0.60f,0.85f), C(0.85f,0.80f,1.00f), 130, 43, 5, 230, 100, 200, 1, 0.15f, "Monstro_Sombras_Espectro")
            }
        };

        // Subchefes (indice 0..4 = regioes 1..5) e chefe final. PROVISORIOS.
        public static readonly MonstroDef[] Subchefes =
        {
            new MonstroDef("Senhor da Caldeira", 4, C(0.55f,0.20f,0.12f), C(1.00f,0.55f,0.10f), 170, 20, 8, 300, 300, 420, 1, 0.10f, "Chefe_Vulcao"),
            new MonstroDef("Guardião da Esfinge", 4, C(0.85f,0.68f,0.38f), C(0.25f,0.45f,0.80f), 235, 25, 11, 420, 450, 600, 1, 0.15f, "Chefe_Deserto"),
            new MonstroDef("Kraken da Fortaleza", 5, C(0.35f,0.30f,0.65f), C(0.85f,0.45f,0.70f), 320, 30, 12, 560, 600, 800, 0, 0.15f, "Chefe_Ilhas"),
            new MonstroDef("Guardião da Árvore Sagrada", 4, C(0.30f,0.50f,0.28f), C(0.55f,0.38f,0.22f), 400, 35, 15, 720, 750, 1000, 1, 0.20f, "Chefe_Floresta"),
            new MonstroDef("Soberano do Palácio de Gelo", 0, C(0.75f,0.90f,1.00f), C(0.30f,0.55f,0.95f), 490, 40, 17, 900, 950, 1250, 1, 0f, "Chefe_Gelo")
        };

        public static readonly MonstroDef ChefeFinal =
            new MonstroDef("Chefe das Sombras", 0, C(0.12f,0.10f,0.22f), C(0.70f,0.25f,1.00f), 700, 48, 20, 2000, 2000, 2500, 1, 0.20f, "Chefe_Final");

        // Elite que fecha a horda de cada arena (indice 0..4)
        public static readonly MonstroDef[] ElitesArena =
        {
            new MonstroDef("Campeão do Coliseu", 0, C(0.80f,0.45f,0.20f), C(0.95f,0.80f,0.30f), 150, 19, 8, 260, 250, 350, 0, 0f, "Arena_Vulcao_Elite"),
            new MonstroDef("Campeão das Ruínas", 0, C(0.75f,0.60f,0.35f), C(0.90f,0.30f,0.25f), 210, 24, 10, 360, 350, 480, 1, 0.15f, "Arena_Deserto_Elite"),
            new MonstroDef("Campeão do Farol", 5, C(0.30f,0.60f,0.75f), C(0.95f,0.85f,0.35f), 280, 29, 11, 480, 480, 650, 0, 0.10f, "Arena_Ilhas_Elite"),
            new MonstroDef("Campeão da Floresta", 1, C(0.35f,0.60f,0.30f), C(0.85f,0.70f,0.30f), 360, 34, 13, 620, 620, 820, 1, 0.20f, "Arena_Floresta_Elite"),
            new MonstroDef("Campeão do Anfiteatro", 4, C(0.85f,0.92f,1.00f), C(0.40f,0.65f,0.95f), 440, 39, 15, 780, 800, 1050, 1, 0f, "Arena_Gelo_Elite")
        };
    }

    public static class Regras
    {
        // Stats base provisorios: pai mais fisico, mae mais magica.
        public static int HpMax(SaveJogo s)
        {
            int baseHp = s.heroi == 0 ? 120 : 100;
            int crescimento = s.heroi == 0 ? 12 : 10;
            return baseHp + (s.nivel - 1) * crescimento;
        }

        public static int MpMax(SaveJogo s)
        {
            int baseMp = s.heroi == 0 ? 30 : 55;
            int crescimento = s.heroi == 0 ? 3 : 5;
            return baseMp + (s.nivel - 1) * crescimento;
        }

        public static int Ataque(SaveJogo s)
        {
            int baseAtk = s.heroi == 0 ? 14 : 11;
            int crescimento = (s.nivel - 1) * (s.heroi == 0 ? 2 : 1) + (s.nivel - 1) / 2;
            int total = baseAtk + crescimento + Catalogo.BonusEquipamento[0, s.armaNivel];
            if (s.habilidades[0]) total += 8; // Espada de Lava
            return total;
        }

        public static int Defesa(SaveJogo s)
        {
            int baseDef = s.heroi == 0 ? 8 : 7;
            int total = baseDef + (s.nivel - 1)
                + Catalogo.BonusEquipamento[1, s.escudoNivel]
                + Catalogo.BonusEquipamento[3, s.armaduraNivel];
            if (s.habilidades[3]) total += 4; // Armadura de Carvalho
            if (s.habilidades[4]) total += 3; // Escudo Glacial
            return total;
        }

        public static int Magia(SaveJogo s)
        {
            int baseMag = s.heroi == 0 ? 9 : 15;
            int crescimento = (s.nivel - 1) * (s.heroi == 0 ? 1 : 2);
            int total = baseMag + crescimento + Catalogo.BonusEquipamento[2, s.cajadoNivel];
            if (s.habilidades[2]) total += 5; // Cajado da Tempestade
            return total;
        }

        public static int XpParaProximoNivel(SaveJogo s)
        {
            return 100 * s.nivel;
        }

        public const int CustoMagia = 8;
        public const int PrecoHospedaria = 30;

        // Dano fisico/magico com variacao; fraqueza multiplica.
        public static int DanoDoHeroi(SaveJogo s, Inimigo alvo, bool magia)
        {
            float bruto = magia ? Magia(s) * 1.25f : Ataque(s);
            float mitigacao = alvo.defesa * (magia ? 0.30f : 0.55f);
            float dano = (bruto - mitigacao) * UnityEngine.Random.Range(0.85f, 1.15f);
            bool fraqueza = (alvo.def.fraqueza == 1) == magia;
            if (fraqueza) dano *= 1.5f;
            return Mathf.Max(2, Mathf.RoundToInt(dano));
        }

        public static int DanoDoInimigo(SaveJogo s, Inimigo inimigo, bool especial, bool defendendo)
        {
            float bruto = inimigo.ataque * (especial ? 1.45f : 1f);
            float dano = (bruto - Defesa(s) * 0.55f) * UnityEngine.Random.Range(0.85f, 1.15f);
            if (inimigo.regiao == 1 && s.habilidades[0]) dano *= 0.5f; // Resistencia ao Fogo
            if (defendendo) dano *= 0.5f;
            return Mathf.Max(1, Mathf.RoundToInt(dano));
        }

        public static Inimigo CriarInimigo(MonstroDef def, int regiao, int nivelCasa,
                                           bool chefe, bool elite)
        {
            int relativo = chefe || elite ? 0 : Mathf.Max(0, nivelCasa - regiao);
            float escala = 1f + relativo * 0.07f;
            var inimigo = new Inimigo();
            inimigo.def = def;
            inimigo.nome = def.nome;
            inimigo.regiao = regiao;
            inimigo.ehChefe = chefe;
            inimigo.ehElite = elite;
            inimigo.hpMax = Mathf.RoundToInt(def.hp * escala);
            inimigo.hp = inimigo.hpMax;
            inimigo.ataque = Mathf.RoundToInt(def.ataque * (1f + relativo * 0.04f));
            inimigo.defesa = def.defesa + relativo / 3;
            inimigo.xp = Mathf.RoundToInt(def.xp * escala);
            inimigo.ouro = UnityEngine.Random.Range(def.ouroMin, def.ouroMax + 1);
            return inimigo;
        }

        public static MonstroDef SortearMonstro(int regiao)
        {
            var lista = Catalogo.MonstrosPorRegiao[Mathf.Clamp(regiao, 1, 6)];
            return lista[UnityEngine.Random.Range(0, lista.Length)];
        }
    }
}
