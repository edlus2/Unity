using System.Collections.Generic;
using UnityEngine;

// ============================================================================
// ModeloOrbit — sistema único de alinhamento de modelos 3D do Orbit Dominion.
//
// O Edlu cria os modelos no PC e sobe os FBX para Assets/Resources/Modelos3D/
// com os nomes combinados (ver LEIA-ME.md). Este sistema pluga o modelo no
// jogo sem ele precisar se preocupar com escala, origem ou orientação:
//
// - Suporte vazio entre o pai e o modelo: a escala/centralização é aplicada
//   no suporte, SEM tocar na rotação importada do FBX (foi zerar essa
//   rotação que deixou a nave de bico para baixo no primeiro teste).
// - Escala automática para o tamanho alvo (maior dimensão ou só a altura).
// - Centralização pelo centro (nave) ou pela base (pés no chão: tropas,
//   decorações, casinha).
// - Colliders do modelo são removidos (quem manda na colisão é o jogo).
// - Tingimento de facção suave, que parte sempre das cores originais do
//   modelo (não estraga a textura nem acumula cor a cada captura).
//
// AJUSTE DE GIRO: se algum modelo ficar de costas ou de lado no jogo, mude
// o valor dele na tabela "AjusteGiro" abaixo (graus no eixo Y: 180 = vira
// de costas, 90 / -90 = vira de lado). É um número por tipo de modelo.
// ============================================================================
public static class ModeloOrbit
{
    public enum Ancoragem { Centro, Base }

    public class Opcoes
    {
        public string nomeSuporte = "Modelo_Plugado";
        public float tamanhoAlvo = 2.6f;      // metros no mundo
        public bool usarAltura = false;       // true: tamanhoAlvo é a altura; false: maior dimensão
        // Se todos > 0, normaliza o modelo EXATAMENTE para estas
        // dimensoes de mundo (largura x altura x comprimento),
        // esticando/achatando cada eixo. Usado nas bases: todas com
        // o mesmo tamanho final, independente do modelo do Tripo
        // (umas vinham achatadas, quase no chao).
        public Vector3 dimensoesAlvo = Vector3.zero;
        public bool preservarProporcoes = false; // encaixa na caixa sem deformar
        public bool manterTamanhoOriginal = false; // true: não reescala, só centraliza
        public Ancoragem ancoragem = Ancoragem.Centro;
        public float giroYGraus = 0f;         // ajuste fino de orientação (ver AjusteGiro)
        public float deslocamentoY = 0f;      // sobe/desce o modelo (metros no mundo)
        public bool aplicarTint = false;
        public Color corTint = Color.white;
        public float forcaTint = 0.55f;       // 0 = cor original, 1 = cor da facção chapada
        public bool removerColliders = true;
        // Preenchido pelo Plugar: textura de cor em Resources
        // (Modelos3D/Texturas/<Modelo>_Color), usada quando o Unity não
        // extraiu a textura embutida do FBX e o material veio branco.
        public string caminhoTexturaCor = null;
        public string nomeModelo = null;
    }

    // ---- Tabela de ajuste de giro (graus Y) por tipo de modelo ----
    // Mexa aqui se um modelo novo entrar virado. Não precisa mexer em mais nada.
    public static class AjusteGiro
    {
        public const float Nave = 0f;
        public const float Casinha = 0f;      // Base_Casinha.fbx (posto)
        public const float BaseCentral = 0f;  // Base_Central.fbx
        public const float Decoracao = 0f;    // todas as Decoracao_*.fbx

        // Base própria de cada personagem (Base_0..9_<Nome>), na
        // ordem do catálogo de líderes. A Base_0_VanguardaEstelar
        // (Tripo, 19/12) veio com a entrada para +Z, giro 0; os
        // outros continuam 0 até cada modelo ser revisado.
        public static readonly float[] BasePorLider =
        {
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f
        };

        public static float GiroBase(int liderId)
        {
            return (liderId >= 0 && liderId < BasePorLider.Length)
                ? BasePorLider[liderId] : BaseCentral;
        }

        // Na ordem do catálogo: Soldado, Atirador, Tanque, Artilharia,
        // Colosso, Corredor, Sniper, Walker, Orbital, Titã, Rover,
        // ET, Caminhão Médico, Torre Fixa, Gerador de Energia.
        // Caminhão Médico provisório (Chao_1, 21/12): frente para +X
        // no FBX (nó sem o giro Y -90 dos modelos do Tripo); -90 traz
        // a frente para +Z, direção do movimento. Conferir de novo
        // quando o modelo definitivo do Tripo for baixado.
        public static readonly float[] TropaPorTipo =
        {
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -90f, 0f, 0f
        };

        // Acesso protegido: tipo novo sem entrada na tabela gira 0
        // em vez de estourar o array (foi o bug do Rover, id 10).
        public static float GiroTropa(int tipo)
        {
            return (tipo >= 0 && tipo < TropaPorTipo.Length)
                ? TropaPorTipo[tipo] : 0f;
        }

        // Modelos de voo e de chão por personagem (Voo_0..Voo_9 e
        // Chao_0..Chao_9), na ordem do catálogo de líderes do
        // PerfilManager: Vanguarda Estelar, Nave Batedora ET, Mutante
        // Alado Zumbi, Comandante Grey, Colosso Infectado, Interceptor
        // Ciborgue, Rainha Enxame, Arconte Plasmático, Titã Mecânico
        // X-9, Imperador Galáctico.
        // Nave_6_RainhaEnxame (Tripo, 20/12) veio com o bico para
        // -Z (conferido na geometria/preview); giro 180 foi testado e a foto do Edlu (20/12)
        // mostrou a nave de costas no lobby; giro 0 e o certo.
        public static readonly float[] VooPorLider =
        {
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f
        };

        // Chao_0 (robô azul de uma roda, sem rig, arma já apontando
        // para a frente): o FBX do Tripo veio virado 45 graus (a
        // referência era de frente em 3/4) — no arquivo, a
        // frente/arma aponta na diagonal +X+Z (conferido na
        // geometria: eixo de simetria a +45 e ponta da arma no
        // extremo +X+Z). MAS o Unity espelha o eixo X ao importar
        // FBX (mão direita -> mão esquerda), então no jogo a frente
        // cai na diagonal -X+Z, ou seja, a -45 do +Z do conjunto.
        // O giro certo é +45, que traz a frente para o +Z (rumo =
        // atan2(mira.x, mira.z), +Z = direção do tiro). Com -45 ele
        // ficava a -90, atirando de lado (foto do Edlu em 19/12).
        // Os outros Chao_* continuam 0 até cada modelo ser revisado.
        public static readonly float[] ChaoPorLider =
        {
            45f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f
        };

        // Chao_Inimigo (robô vermelho do comandante): mesmo caminho
        // de geração/importação do Chao_0, frente +Z, giro 0 pelo
        // mesmo motivo acima.
        public const float ChaoInimigo = 0f;

        // Soldado ET animado (Soldados/Tropa_11_ET.fbx). Mexa aqui
        // se ele entrar de costas/de lado na batalha.
        public const float PersonagemBatedoraET = 0f;

        // DORMENTE: giro da antiga navinha de ET de chão
        // (Chao_NavinhaET/Chao_ET). Pousado hoje continua a mesma
        // nave, menor; o disco ET é só a nave de voo do personagem 3.
        public const float ChaoET = 0f;

        public static float GiroVoo(int liderId)
        {
            return (liderId >= 0 && liderId < VooPorLider.Length)
                ? VooPorLider[liderId] : Nave;
        }

        public static float GiroChao(int liderId)
        {
            return (liderId >= 0 && liderId < ChaoPorLider.Length)
                ? ChaoPorLider[liderId] : 0f;
        }
    }

    // ------------------------------------------- nomes novos dos arquivos
    // Renomeação pedida pelo Edlu: o nome do arquivo carrega o número e
    // o nome do personagem/tropa, para identificar fácil na pasta
    // (Nave_0_VanguardaEstelar, Tropa_2_TanqueBlindado...). Sem acento,
    // sem espaço. O carregador procura PRIMEIRO o nome novo e depois o
    // antigo (Voo_0, Chao_0, Tropa_Tanque...), nas subpastas certas e na
    // raiz de Modelos3D/: nada quebra antes, durante ou depois de ele
    // renomear os arquivos no Unity. Os ids do catálogo NÃO mudam, só
    // os nomes de arquivo — saves intactos. Tabela completa no LEIA-ME.
    public static readonly string[] NomesNavePorLider =
    {
        "Nave_0_VanguardaEstelar",   // 0 Vanguarda Estelar (era Voo_0)
        "Nave_1_BatedoraET",         // 1 Nave Batedora ET (era Voo_1)
        "Nave_2_MutanteAladoZumbi",  // 2 Mutante Alado Zumbi (era Voo_2)
        "Nave_3_ComandanteGrey",     // 3 Comandante Grey (era Voo_3)
        "Nave_4_ColossoInfectado",   // 4 Colosso Infectado (era Voo_4)
        "Nave_5_InterceptorCiborgue",// 5 Interceptor Ciborgue (era Voo_5)
        "Nave_6_RainhaEnxame",       // 6 Rainha Enxame (era Voo_6)
        "Nave_7_ArcontePlasmatico",  // 7 Arconte Plasmático (era Voo_7)
        "Nave_8_TitaMecanicoX9",     // 8 Titã Mecânico X-9 (era Voo_8)
        "Nave_9_ImperadorGalactico"  // 9 Imperador Galáctico (era Voo_9)
    };

    public const string NomeNavePadrao = "Nave_Padrao";      // era NaveLider
    // ET (soldado comprável id 11, SoldadoETOrbit):
    // Soldados/Tropa_11_ET.fbx, com rig e clips agree/walk/shoot,
    // textura Texturas/Tropa_11_ET_Color.jpg. (Limpeza 19/12:
    // forma pousada ET do líder removida; o soldado fica, agora na
    // pasta Soldados/ igual às outras tropas, a pedido do Edlu.)
    public const string NomeSoldadoET = "Tropa_11_ET";
    // Nome antigo do mesmo FBX, quando ele morava em Personagens/.
    // Continua como reserva no carregador/textura/clips: se o
    // pacote novo ainda não foi extraído, o arquivo antigo ainda
    // é achado; depois de extrair, pode apagar o antigo.
    public const string NomePersonagemBatedoraET = "Personagem_1_BatedoraET";
    // Arma separada da Batedora ET (Armas/Arma_1_BatedoraET.fbx,
    // textura em Texturas/Arma_1_BatedoraET_Color.jpg): presa na mão
    // direita do soldado ET por código (SoldadoETOrbit). Cano ao
    // longo do +X do arquivo, sem material FactionColor.
    public const string NomeArmaBatedoraET = "Arma_1_BatedoraET";
    // Arma do soldado básico (tropa 0): ainda NÃO existe — Edlu vai
    // gerar depois. Quando existir Armas/Arma_0_SoldadoRecruta.fbx,
    // o SoldadoRecrutaOrbit prende na mão direita sozinho, igual à
    // arma do ET.
    public const string NomeArmaSoldadoRecruta = "Arma_0_SoldadoRecruta";
    public const string NomeChaoET = "Chao_NavinhaET";       // era Chao_ET
    // Robô de uma roda do comandante inimigo (forma pousada dele):
    // Personagens/Chao_Inimigo.fbx INTEIRO, uma peça só, do jeito que
    // veio do Tripo (decisão do Edlu em 19/12: não dividir o boneco,
    // roda não precisa mover, igual aos tanques soldados). Partes
    // fatiadas, _Pivos.txt e _Rig antigos são IGNORADOS mesmo se
    // continuarem na pasta.
    public const string NomeChaoInimigo = "Chao_Inimigo";
    // Tower Defence Sci-Fi Turret (free, Drive 25/12): visual dos
    // guardas dos postos neutros (GuardaNeutro). Sem o zip, o
    // guarda volta ao visual de tropa de antes.
    public const string NomeTorreNeutra = "Base_TorreNeutra_TowerDefence";

    // Robô de uma roda por personagem: Chao_<id>_<Nome>, mesmo número
    // e nome da nave (Chao_0_VanguardaEstelar...). Sem o arquivo, o
    // personagem pousa como mini nave menor, como antes.
    public static string NomeChaoLider(int liderId)
    {
        if (liderId < 0 || liderId >= NomesNavePorLider.Length) return null;
        return "Chao_" + NomesNavePorLider[liderId].Substring(5);
    }

    // Base própria de cada personagem: Base_<id>_<Nome>, mesmo
    // número e nome da nave (Base_0_VanguardaEstelar...), em
    // Modelos3D/bases/. Sem o arquivo, a base central do jogador
    // continua a Base_Central de sempre (ver BaseController).
    public static string NomeBaseLider(int liderId)
    {
        if (liderId < 0 || liderId >= NomesNavePorLider.Length) return null;
        return "Base_" + NomesNavePorLider[liderId].Substring(5);
    }

    public static readonly string[] NomesTropaPorTipo =
    {
        "Tropa_0_SoldadoRecruta",    // 0 Soldado Recruta (era Tropa_Soldado)
        "Tropa_1_AtiradorPreciso",   // 1 Atirador Preciso (era Tropa_Atirador)
        "Tropa_2_TanqueBlindado",    // 2 Tanque Blindado (era Tropa_Tanque)
        "Tropa_3_ArtilhariaPesada",  // 3 Artilharia Pesada (era Tropa_Artilharia)
        "Tropa_4_ColossoDeCerco",    // 4 Colosso de Cerco (era Tropa_Colosso)
        "Tropa_5_CorredorMutante",   // 5 Corredor Mutante (era Tropa_Corredor)
        "Tropa_6_SniperAlienigena",  // 6 Sniper Alienígena (era Tropa_Sniper)
        "Tropa_7_WalkerDePlasma",    // 7 Walker de Plasma (era Tropa_Walker)
        "Tropa_8_CanhaoOrbital",     // 8 Canhão Orbital (era Tropa_Orbital)
        "Tropa_9_TitaDestruidor",    // 9 Titã Destruidor (era Tropa_Tita)
        "Tropa_10_RoverBlindado",    // 10 Rover Blindado (era Chao_0)
        "Tropa_11_ET",               // 11 ET (soldado, em Soldados/;
                                     // nome antigo no alias abaixo)
        "Tropa_12_CaminhaoMedico",   // 12 Caminhão Médico (suporte,
                                     // em Soldados/; textura
                                     // Texturas/Soldados/
                                     // Tropa_12_CaminhaoMedico_Color)
        "Tropa_13_TorreFixa",        // 13 Torre Fixa (estrutura,
                                     // em Soldados/; sem FBX vale
                                     // a forma por código)
        "Tropa_14_GeradorEnergia"    // 14 Gerador de Energia
                                     // (estrutura; idem)
    };

    private static readonly string[] NomesAntigosTropaPorTipo =
    {
        "Tropa_Soldado", "Tropa_Atirador", "Tropa_Tanque",
        "Tropa_Artilharia", "Tropa_Colosso", "Tropa_Corredor",
        "Tropa_Sniper", "Tropa_Walker", "Tropa_Orbital", "Tropa_Tita",
        "Chao_0",
        // A tropa 11 é o Tropa_11_ET em Soldados/; o alias mantém o
        // nome antigo Personagem_1_BatedoraET (Personagens/) e a
        // textura antiga como reserva durante a troca de pasta.
        NomePersonagemBatedoraET,
        "Tropa_CaminhaoMedico",      // 12, sem número (reserva)
        "Tropa_TorreFixa",           // 13, sem número (reserva)
        "Tropa_GeradorEnergia"       // 14, sem número (reserva)
    };

    // Retratos (Modelos3D/Retratos/): Lider_<id>_<Nome> e o mesmo nome
    // do modelo da tropa; antigos Lider_<id> e Tropa_<id> continuam
    // valendo como reserva.
    public static string NomeArquivoRetratoLider(int liderId)
    {
        if (liderId < 0 || liderId >= NomesNavePorLider.Length) return null;
        return "Lider_" + NomesNavePorLider[liderId].Substring(5);
    }

    public static string NomeArquivoRetratoTropa(int tipo)
    {
        if (tipo < 0 || tipo >= NomesTropaPorTipo.Length) return null;
        return NomesTropaPorTipo[tipo];
    }

    // Imagem de poder por personagem (Modelos3D/Poderes/):
    // Poder_<id>_<Nome>_1/_2; antigos Poder_<id>_1/_2 e gerais
    // Poder_1/Poder_2 continuam valendo.
    public static string NomeArquivoPoderLider(int liderId, int numeroPoder)
    {
        if (liderId < 0 || liderId >= NomesNavePorLider.Length) return null;
        return "Poder_" + NomesNavePorLider[liderId].Substring(5) +
               "_" + numeroPoder;
    }

    // Nome alternativo (novo <-> antigo) de um modelo, ou null.
    private static Dictionary<string, string> aliasesNomes;

    public static string NomeAlternativoModelo(string nomeModelo)
    {
        if (string.IsNullOrEmpty(nomeModelo)) return null;
        if (aliasesNomes == null)
        {
            aliasesNomes = new Dictionary<string, string>();
            for (int i = 0; i < NomesNavePorLider.Length; i++)
            {
                aliasesNomes[NomesNavePorLider[i]] = "Voo_" + i;
                aliasesNomes["Voo_" + i] = NomesNavePorLider[i];
            }
            for (int i = 0; i < NomesTropaPorTipo.Length; i++)
            {
                aliasesNomes[NomesTropaPorTipo[i]] = NomesAntigosTropaPorTipo[i];
                aliasesNomes[NomesAntigosTropaPorTipo[i]] = NomesTropaPorTipo[i];
            }
            aliasesNomes[NomeNavePadrao] = "NaveLider";
            aliasesNomes["NaveLider"] = NomeNavePadrao;
            aliasesNomes[NomeChaoET] = "Chao_ET";
            aliasesNomes["Chao_ET"] = NomeChaoET;
        }
        return aliasesNomes.TryGetValue(nomeModelo, out string alternativo)
            ? alternativo : null;
    }

    // ------------------------------------------------- modelos do líder
    // Cada personagem tem o modelo próprio em
    // Assets/Resources/Modelos3D/: Nave_<id>_<Nome>.fbx (antigo
    // Voo_<id>), com o id do catálogo de líderes (0 a 9); sem ele,
    // vale a nave padrão Nave_Padrao.fbx. É a MESMA nave voando e
    // pousado — no chão ela só fica um pouco menor e assentada
    // (escalaNavePousada no LiderController/InimigoIA, aplicado pelo
    // RastroMotorOrbit). Não há mais troca para navinha de ET nem
    // carro no pouso; o disco ET é só a nave de voo do personagem 3
    // (Comandante Grey). CaminhoModeloChaoLider abaixo ficou
    // dormente, guardado caso a troca um dia volte.
    // Modelo de voo próprio do personagem (nome novo; o antigo Voo_<id>
    // continua achado pelo alias do carregador), ou null.
    public static string CaminhoModeloVooProprioLider(int liderId)
    {
        if (liderId < 0 || liderId >= NomesNavePorLider.Length) return null;
        string proprio = "Modelos3D/" + NomesNavePorLider[liderId];
        return ExisteModelo(proprio) ? proprio : null;
    }

    // Skin personalizada: Skin_<lider>_<1..3>_<Nome>, em Skins/.
    // Número 0 é a nave padrão do personagem (sem modelo de skin).
    public static string NomeSkinLider(int liderId, int numeroSkin)
    {
        if (liderId < 0 || liderId >= NomesNavePorLider.Length ||
            numeroSkin <= 0) return null;
        return "Skin_" + liderId + "_" + numeroSkin + "_" +
            NomesNavePorLider[liderId].Substring(7);
    }

    public static string CaminhoModeloSkinLider(int liderId, int numeroSkin)
    {
        string nome = NomeSkinLider(liderId, numeroSkin);
        if (nome == null) return null;
        string caminho = "Modelos3D/" + nome;
        return ExisteModelo(caminho) ? caminho : null;
    }

    // Modelo que aparece para o personagem com a skin equipada:
    // FBX da skin se existir, senão a nave dele (tingida pela cor).
    public static string CaminhoModeloVooLiderComSkin(
        int liderId, int numeroSkin)
    {
        return CaminhoModeloSkinLider(liderId, numeroSkin)
            ?? CaminhoModeloVooLider(liderId);
    }

    public static string CaminhoModeloVooLider(int liderId)
    {
        string proprio = CaminhoModeloVooProprioLider(liderId);
        if (proprio != null) return proprio;
        return ExisteModelo("Modelos3D/" + NomeNavePadrao)
            ? "Modelos3D/" + NomeNavePadrao : null;
    }

    // Arma da Batedora ET, ou null se o pacote da arma ainda não foi
    // extraído em Modelos3D/Armas/ (a tropa aparece sem arma, sem
    // erro — SoldadoETOrbit).
    public static string CaminhoModeloArmaBatedoraET()
    {
        string caminho = "Modelos3D/" + NomeArmaBatedoraET;
        return ExisteModelo(caminho) ? caminho : null;
    }

    // Arma do soldado básico, ou null enquanto o Edlu não gerar o
    // modelo (a tropa aparece sem arma, sem erro).
    public static string CaminhoModeloArmaSoldadoRecruta()
    {
        string caminho = "Modelos3D/" + NomeArmaSoldadoRecruta;
        return ExisteModelo(caminho) ? caminho : null;
    }

    // Robô de uma roda do personagem (forma pousada), ou null se ele
    // ainda não tem Chao_<id>_<Nome> em Personagens/ — aí pousado
    // continua a mini nave menor. Só o modelo INTEIRO vale: parte
    // fatiada (_Corpo etc.) sozinha não conta mais.
    public static string CaminhoModeloChaoLider(int liderId)
    {
        string nome = NomeChaoLider(liderId);
        if (nome == null) return null;
        if (ExisteModelo("Modelos3D/" + nome))
            return "Modelos3D/" + nome;
        return null;
    }

    // Base própria do personagem (base central do jogador), ou
    // null se ele ainda não tem Base_<id>_<Nome> em bases/ — aí a
    // base central continua a Base_Central atual.
    public static string CaminhoModeloBaseLider(int liderId)
    {
        string nome = NomeBaseLider(liderId);
        if (nome == null) return null;
        string caminho = "Modelos3D/" + nome;
        return ExisteModelo(caminho) ? caminho : null;
    }

    // Robô de uma roda do comandante inimigo, ou null sem o arquivo
    // (aí ele pousa como mini nave menor, igual ao jogador sem robô).
    public static string CaminhoModeloChaoInimigo()
    {
        if (ExisteModelo("Modelos3D/" + NomeChaoInimigo))
            return "Modelos3D/" + NomeChaoInimigo;
        return null;
    }

    // Cache de Resources.Load (inclusive dos que não existem, para não
    // procurar o mesmo FBX ausente dezenas de vezes por partida).
    private static readonly Dictionary<string, GameObject> cacheModelos =
        new Dictionary<string, GameObject>();

    // ------------------------------------------------- organização nova
    // Os FBX ficam organizados em subpastas dentro de Modelos3D/:
    //   Naves/      Nave_Padrao, Nave_0..9_<Nome>
    //               (nomes antigos NaveLider/Voo_* valem)
    //   Soldados/   Tropa_<id>_<Nome> (comprados com energia)
    //   Bases/      Base_Central, Base_Casinha, Base_<id>_<Nome>
    //               (base própria de cada personagem; a pasta real
    //               do Edlu é bases/ em minúsculas, também procurada)
    //   Decoracoes/ Decoracao_*
    //   Skins/      reservada para as skins futuras
    // O carregador procura PRIMEIRO na subpasta nova e, se não achar,
    // no lugar antigo (raiz de Modelos3D/). Assim nada quebra enquanto
    // os arquivos são movidos, e depois de mover tudo continua igual.
    public static string SubpastaDoModelo(string nomeModelo)
    {
        if (string.IsNullOrEmpty(nomeModelo)) return null;
        // Chao_0 (só ele, sem nome) virou tropa (Rover Blindado) e
        // mora em Soldados/. Chao_<id>_<Nome>/Chao_Inimigo são os
        // robôs de uma roda da forma pousada e moram em Personagens/
        // (modelo inteiro). A antiga navinha de
        // ET continua em Naves/.
        if (nomeModelo == "Chao_0") return "Soldados";
        if (nomeModelo.StartsWith("Tropa_")) return "Soldados";
        if (nomeModelo == NomeChaoET || nomeModelo == "Chao_ET")
            return "Naves";
        if (nomeModelo.StartsWith("Chao_")) return "Personagens";
        if (nomeModelo.StartsWith("Nave_") ||
            nomeModelo.StartsWith("Voo_") ||
            nomeModelo == "NaveLider") return "Naves";
        if (nomeModelo.StartsWith("Personagem_")) return "Personagens";
        if (nomeModelo.StartsWith("Arma_")) return "Armas";
        if (nomeModelo.StartsWith("Base_")) return "Bases";
        if (nomeModelo.StartsWith("Decoracao_")) return "Decoracoes";
        if (nomeModelo.StartsWith("Skin_")) return "Skins";
        return null;
    }

    // Organizacao nova (pedido do Edlu em 19/12): dentro de Naves/,
    // as naves da loja ficam em Loja/, a que comeca o jogo em
    // Padrao/ e a do inimigo em Inimigo/; o robo do inimigo fica em
    // Personagens/Inimigo/. O carregador procura a pasta nova
    // PRIMEIRO e depois todas as antigas (Naves/, Personagens/,
    // minusculas e a raiz de Modelos3D/): nada quebra antes, durante
    // ou depois de ele mover os binarios pelo Unity.
    public static string[] SubpastasDoModelo(string nomeModelo)
    {
        if (string.IsNullOrEmpty(nomeModelo)) return new string[0];
        if (nomeModelo == NomeNavePadrao || nomeModelo == "NaveLider")
            return new[] { "Naves/Padrao", "Naves" };
        if (nomeModelo == "Nave_Inimigo")
            return new[] { "Naves/Inimigo", "Naves" };
        if (nomeModelo.StartsWith("Nave_") || nomeModelo.StartsWith("Voo_"))
            return new[] { "Naves/Loja", "Naves" };
        if (nomeModelo == NomeChaoInimigo)
            return new[] { "Personagens/Inimigo", "Personagens", "Naves" };
        if (nomeModelo.StartsWith("Chao_") && nomeModelo != "Chao_0")
            return new[] { "Personagens", "Naves" };
        if (nomeModelo.StartsWith("Skin_"))
            return new[] { "Skins", "Skin" };
        // Organizacao restante (24/12): as pastas reais do Edlu sao
        // bases/ e decoracoes/ em minusculas; o padrao e Bases/ e
        // Decoracoes/. Os dois jeitos valem, novo primeiro, para ele
        // renomear pelo Unity quando quiser sem quebrar nada.
        if (nomeModelo.StartsWith("Base_"))
            return new[] { "Bases", "bases" };
        if (nomeModelo.StartsWith("Decoracao_"))
            return new[] { "Decoracoes", "decoracoes" };
        string sub = SubpastaDoModelo(nomeModelo);
        return sub != null ? new[] { sub } : new string[0];
    }

    // Texturas organizadas por tipo (Texturas/Naves, Texturas/
    // Soldados, Texturas/Decoracoes, Texturas/Bases, Texturas/
    // Armas, Texturas/Personagens, Texturas/Chao). A raiz antiga de
    // Texturas/ continua como reserva no AplicarTexturaSeFaltar.
    public static string SubpastaTextura(string nomeModelo)
    {
        if (string.IsNullOrEmpty(nomeModelo)) return null;
        if (nomeModelo == "Chao_0") return "Soldados"; // Rover
        if (nomeModelo.StartsWith("Nave_") || nomeModelo.StartsWith("Voo_") ||
            nomeModelo == "NaveLider") return "Naves";
        if (nomeModelo.StartsWith("Tropa_") ||
            nomeModelo.StartsWith("Personagem_")) return "Soldados";
        if (nomeModelo.StartsWith("Decoracao_")) return "Decoracoes";
        if (nomeModelo.StartsWith("Base_")) return "Bases";
        if (nomeModelo.StartsWith("Arma_")) return "Armas";
        if (nomeModelo.StartsWith("Chao_")) return "Personagens";
        if (nomeModelo.StartsWith("Skin_")) return "Skins";
        return null;
    }

    public static GameObject CarregarModelo(string caminhoResources)
    {
        if (string.IsNullOrEmpty(caminhoResources)) return null;
        if (cacheModelos.TryGetValue(caminhoResources, out GameObject emCache))
            return emCache;
        GameObject prefab = null;
        int barra = caminhoResources.LastIndexOf('/');
        string nome = barra >= 0
            ? caminhoResources.Substring(barra + 1) : caminhoResources;
        // Nome novo primeiro, nome antigo depois (renomeação em
        // andamento): cada candidato é procurado na subpasta dele
        // (maiúsculas e minúsculas) e na raiz de Modelos3D/.
        string[] candidatos = { nome, NomeAlternativoModelo(nome) };
        foreach (string candidato in candidatos)
        {
            if (prefab != null || string.IsNullOrEmpty(candidato)) continue;
            // Pasta nova primeiro, antigas depois (incl. minusculas:
            // bases/ e decoracoes/ foram criadas assim).
            foreach (string subpasta in SubpastasDoModelo(candidato))
            {
                if (prefab != null) break;
                prefab = Resources.Load<GameObject>(
                    "Modelos3D/" + subpasta + "/" + candidato);
                if (prefab == null)
                    prefab = Resources.Load<GameObject>(
                        "Modelos3D/" + subpasta.ToLowerInvariant() + "/" +
                        candidato);
            }
            if (prefab == null)
                prefab = Resources.Load<GameObject>(
                    "Modelos3D/" + candidato);
        }
        if (prefab == null)
            prefab = Resources.Load<GameObject>(caminhoResources);
        cacheModelos[caminhoResources] = prefab;
        return prefab;
    }

    public static bool ExisteModelo(string caminhoResources)
    {
        return CarregarModelo(caminhoResources) != null;
    }

    // Pluga o FBX de Resources como filho do pai. Devolve o suporte criado,
    // ou null se o modelo não existir (aí quem chamou usa o visual primitivo).
    public static GameObject Plugar(Transform pai, string caminhoResources, Opcoes opcoes)
    {
        GameObject prefab = CarregarModelo(caminhoResources);
        if (prefab == null || pai == null) return null;
        if (opcoes == null) opcoes = new Opcoes();
        if (string.IsNullOrEmpty(opcoes.nomeModelo))
        {
            int barra = caminhoResources.LastIndexOf('/');
            opcoes.nomeModelo = barra >= 0
                ? caminhoResources.Substring(barra + 1) : caminhoResources;
        }
        if (string.IsNullOrEmpty(opcoes.caminhoTexturaCor))
            opcoes.caminhoTexturaCor =
                "Modelos3D/Texturas/" + opcoes.nomeModelo + "_Color";
        return PlugarPrefab(pai, prefab, opcoes);
    }

    // Pluga um prefab/FBX já referenciado (ex.: campo do Inspector).
    public static GameObject PlugarPrefab(Transform pai, GameObject prefab, Opcoes opcoes)
    {
        if (pai == null || prefab == null) return null;
        if (opcoes == null) opcoes = new Opcoes();

        GameObject suporte = new GameObject(opcoes.nomeSuporte);
        suporte.transform.SetParent(pai, false);

        // Suporte alinhado ao MUNDO, não ao pai: a raiz das bases na cena
        // está girada 90 graus e com escala 10x10x4 (herança do cilindro
        // antigo) e o líder tem escala achatada. Filho comum herdava isso e
        // o modelo ficava de lado, afundado e deformado. Aqui o suporte
        // nasce na posição do pai, só com o giro Y (rumo do pai + ajuste),
        // e a escala local compensa a do pai (ver AlinharSuporte).
        suporte.transform.position = pai.position;
        suporte.transform.rotation = RotacaoMundoDesejada(pai, opcoes.giroYGraus);
        suporte.transform.localScale = EscalaLocalParaMundo(
            pai, suporte.transform.rotation, 1f);

        GameObject instancia = Object.Instantiate(prefab, suporte.transform);
        instancia.name = opcoes.nomeSuporte + "_Importado";
        // Não resetar localPosition/localRotation/localScale da instância:
        // são a orientação e a escala que o Unity importou do FBX.

        if (opcoes.removerColliders)
        {
            foreach (Collider col in instancia.GetComponentsInChildren<Collider>(true))
                Object.Destroy(col);
        }

        // Animação do FBX (se tiver) não pode arrastar o objeto pelo mapa.
        foreach (Animator anim in instancia.GetComponentsInChildren<Animator>(true))
            anim.applyRootMotion = false;

        if (!AlinharSuporte(suporte, instancia, opcoes))
        {
            Object.Destroy(suporte);
            return null;
        }

        // Arvore Fantasy Forest: o FBX traz LOD0/LOD1/LOD2 soltos
        // (o LODGroup era do prefab do pacote). Sem isto os tres
        // desenham juntos; com isto, longe troca pelo leve, igual
        // ao prefab original (0,55 / 0,15 / 0,01).
        if (opcoes.nomeModelo == "Decoracao_ArvoreFantasia" &&
            instancia.GetComponentInChildren<LODGroup>(true) == null)
            ConfigurarLodArvoreFantasia(instancia);
        // Arvores do pacote Mobile ForestVision (Drive, 24/12) vem
        // como prefab otimizado com LODGroup de um nivel so
        // (screenRelativeHeight 0,1): de longe a arvore sumia.
        // Desligar o grupo mantem o renderer sempre visivel; a
        // malha ja e leve (1,4-2,7 mil triangulos).
        if (opcoes.nomeModelo != null &&
            opcoes.nomeModelo.StartsWith("Decoracao_"))
            foreach (LODGroup grupo in
                     instancia.GetComponentsInChildren<LODGroup>(true))
                // So o grupo de UM nivel desliga (arvore sumia de
                // longe). Prefab com LOD0/1/2 de verdade (cacto do
                // deserto) mantem o grupo: desligar desenharia os
                // tres niveis juntos, um dentro do outro.
                if (grupo.GetLODs().Length <= 1)
                    grupo.enabled = false;
        // Prefab de pacote pode trazer luz/camera/som dentro
        // (cristal SineVFX vem com Point Light): decoracao nao
        // ilumina nem filma nada, e luz repetida mata o Xbox.
        if (opcoes.nomeModelo != null &&
            opcoes.nomeModelo.StartsWith("Decoracao_"))
        {
            foreach (Light luz in
                     instancia.GetComponentsInChildren<Light>(true))
                Object.Destroy(luz);
            foreach (Camera camera in
                     instancia.GetComponentsInChildren<Camera>(true))
                Object.Destroy(camera);
            foreach (AudioSource som in
                     instancia.GetComponentsInChildren<AudioSource>(true))
                Object.Destroy(som);
        }

        // Script de pacote free nao entra: decoracao/estrutura so
        // precisa malha/material; script orfao viraria erro no Play.
        if (opcoes.nomeModelo != null &&
            (opcoes.nomeModelo.StartsWith("Decoracao_") ||
             opcoes.nomeModelo == NomeTorreNeutra ||
             opcoes.nomeModelo == "Tropa_13_TorreFixa" ||
             opcoes.nomeModelo == "Tropa_14_GeradorEnergia"))
            foreach (MonoBehaviour script in
                     instancia.GetComponentsInChildren<MonoBehaviour>(true))
                if (script != null) Object.Destroy(script);

        AplicarTexturaSeFaltar(instancia, opcoes);

        if (opcoes.aplicarTint)
            Tingir(suporte, opcoes.corTint, opcoes.forcaTint);

        return suporte;
    }

    // Pluga o FBX numa posição do mundo (decorações do mapa), já girado.
    public static GameObject PlugarEmPosicao(
        Transform pai, string caminhoResources, Vector3 posicaoMundo,
        float rotacaoYGraus, Opcoes opcoes)
    {
        if (opcoes == null) opcoes = new Opcoes();
        float giroOriginal = opcoes.giroYGraus;
        opcoes.giroYGraus = rotacaoYGraus + giroOriginal;
        GameObject suporte = Plugar(pai, caminhoResources, opcoes);
        opcoes.giroYGraus = giroOriginal;
        if (suporte == null) return null;

        // O alinhamento foi calculado em relação à origem do pai; aqui só
        // desloca o conjunto inteiro para o ponto do mapa (mantém o giro).
        Vector3 deslocamento = posicaoMundo - pai.position;
        suporte.transform.position += deslocamento;
        return suporte;
    }

    // Rumo (só giro Y) do pai + ajuste fino: o modelo fica em pé no mundo
    // mesmo se o pai estiver tombado (bases) ou inclinado (nave em curva).
    public static Quaternion RotacaoMundoDesejada(Transform pai, float giroYGraus)
    {
        float rumoPai = 0f;
        if (pai != null)
        {
            Vector3 frente = pai.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude > 0.0001f)
                rumoPai = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
        }
        return Quaternion.Euler(0f, rumoPai + giroYGraus, 0f);
    }

    // Escala local que, sob um pai girado/escalado, resulta na escala de
    // mundo pedida (sem deformar). Usado pelo suporte dos modelos, pelo
    // anel das bases e pela barra de vida.
    public static Vector3 EscalaLocalParaMundo(
        Transform pai, Quaternion rotacaoMundo, float escalaMundo)
    {
        return EscalaLocalParaMundo(pai, rotacaoMundo,
            Vector3.one * escalaMundo);
    }

    // Versao por eixo (bases normalizadas): cada eixo do suporte
    // recebe a sua escala de mundo, compensando pai girado/escalado.
    public static Vector3 EscalaLocalParaMundo(
        Transform pai, Quaternion rotacaoMundo, Vector3 escalaMundo)
    {
        if (pai == null) return escalaMundo;
        Quaternion inversaPai = Quaternion.Inverse(pai.rotation);
        Vector3 perda = pai.lossyScale;
        // Sem array temporário: a barra de vida chama isto a cada quadro
        // para cada unidade (alocação por quadro vira coleta de lixo).
        Vector3 eixoX = inversaPai * (rotacaoMundo * Vector3.right);
        Vector3 eixoY = inversaPai * (rotacaoMundo * Vector3.up);
        Vector3 eixoZ = inversaPai * (rotacaoMundo * Vector3.forward);
        return new Vector3(
            escalaMundo.x / Mathf.Max(Vector3.Scale(perda, eixoX).magnitude, 0.0001f),
            escalaMundo.y / Mathf.Max(Vector3.Scale(perda, eixoY).magnitude, 0.0001f),
            escalaMundo.z / Mathf.Max(Vector3.Scale(perda, eixoZ).magnitude, 0.0001f));
    }

    // Inverso de EscalaLocalParaMundo: recupera a escala de mundo
    // por eixo de um suporte ja plugado (para reaplicar depois de
    // girar a base sem perder a normalizacao largura/altura/
    // comprimento).
    public static Vector3 EscalaMundoDoSuporte(
        Transform pai, Quaternion rotacaoMundo, Vector3 escalaLocal)
    {
        if (pai == null) return escalaLocal;
        Quaternion inversaPai = Quaternion.Inverse(pai.rotation);
        Vector3 perda = pai.lossyScale;
        Vector3 eixoX = inversaPai * (rotacaoMundo * Vector3.right);
        Vector3 eixoY = inversaPai * (rotacaoMundo * Vector3.up);
        Vector3 eixoZ = inversaPai * (rotacaoMundo * Vector3.forward);
        return new Vector3(
            escalaLocal.x * Mathf.Max(Vector3.Scale(perda, eixoX).magnitude, 0.0001f),
            escalaLocal.y * Mathf.Max(Vector3.Scale(perda, eixoY).magnitude, 0.0001f),
            escalaLocal.z * Mathf.Max(Vector3.Scale(perda, eixoZ).magnitude, 0.0001f));
    }

    // Mede o modelo já alinhado ao mundo, escala para o tamanho alvo e
    // assenta a âncora (centro ou pés) na posição do pai.
    private static bool AlinharSuporte(GameObject suporte, GameObject instancia, Opcoes opcoes)
    {
        if (!MedirLimitesMundo(instancia, out Bounds limites))
            return false;

        Transform pai = suporte.transform.parent;
        Vector3 alvo = opcoes.dimensoesAlvo;
        if (alvo.x > 0f && alvo.y > 0f && alvo.z > 0f &&
            !opcoes.manterTamanhoOriginal)
        {
            // Normalizacao exata por eixo (bases): mede nos eixos do
            // suporte (largura/altura/comprimento do modelo, nao da
            // caixa de mundo girada) e estica cada eixo ate o alvo.
            // O suporte nasceu com escala de mundo 1, entao o tamanho
            // local medido ja e o tamanho de mundo por eixo.
            if (!MedirLimitesLocais(instancia, suporte.transform,
                    out Bounds locais))
                return false;
            Vector3 tamanho = locais.size;
            if (tamanho.x <= 0.0001f || tamanho.y <= 0.0001f ||
                tamanho.z <= 0.0001f)
                return false;
            Vector3 escalaPorEixo = new Vector3(
                alvo.x / tamanho.x,
                alvo.y / tamanho.y,
                alvo.z / tamanho.z);
            if (opcoes.preservarProporcoes)
            {
                // Foto 25/12: base deformada/achatada pela
                // normalizacao eixo a eixo. Encaixe uniforme:
                // maior escala que cabe na caixa, proporcao intacta.
                float uniforme = Mathf.Min(escalaPorEixo.x,
                    Mathf.Min(escalaPorEixo.y, escalaPorEixo.z));
                escalaPorEixo = Vector3.one * uniforme;
            }
            suporte.transform.localScale = EscalaLocalParaMundo(
                pai, suporte.transform.rotation, escalaPorEixo);
        }
        else
        {
            float dimensao = opcoes.usarAltura
                ? limites.size.y
                : Mathf.Max(limites.size.x, limites.size.y, limites.size.z);
            if (dimensao <= 0.0001f) return false;

            float escalaMundo;
            if (opcoes.manterTamanhoOriginal)
            {
                // Modelos exclusivos do Inspector: tamanho exportado vezes a
                // escala do grupo que os espalha pelo mapa.
                escalaMundo = (pai != null)
                    ? Mathf.Max(Mathf.Abs(pai.lossyScale.x), 0.0001f) : 1f;
            }
            else
            {
                escalaMundo = opcoes.tamanhoAlvo / dimensao;
            }

            suporte.transform.localScale = EscalaLocalParaMundo(
                pai, suporte.transform.rotation, escalaMundo);
        }

        // Reassenta: âncora do modelo na posição do pai (+ deslocamento Y).
        if (!MedirLimitesMundo(instancia, out limites))
            return false;
        Vector3 ancora = opcoes.ancoragem == Ancoragem.Base
            ? new Vector3(limites.center.x, limites.min.y, limites.center.z)
            : limites.center;
        Vector3 posicaoAlvo = (pai != null ? pai.position : Vector3.zero)
            + Vector3.up * opcoes.deslocamentoY;
        suporte.transform.position += posicaoAlvo - ancora;
        return true;
    }

    private static bool MedirLimitesMundo(GameObject instancia, out Bounds limites)
    {
        limites = new Bounds();
        bool primeiro = true;
        foreach (Renderer r in instancia.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            if (primeiro)
            {
                limites = r.bounds;
                primeiro = false;
            }
            else
            {
                limites.Encapsulate(r.bounds);
            }
        }
        return !primeiro;
    }

    // Limites nos eixos do suporte: cantos da caixa de mundo de cada
    // renderer trazidos para o espaco local do suporte. E o que
    // separa largura de comprimento quando a base esta girada no mapa.
    private static bool MedirLimitesLocais(GameObject instancia,
        Transform suporte, out Bounds limites)
    {
        limites = new Bounds();
        bool primeiro = true;
        foreach (Renderer r in instancia.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            Bounds caixa = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 canto = new Vector3(
                    (i & 1) == 0 ? caixa.min.x : caixa.max.x,
                    (i & 2) == 0 ? caixa.min.y : caixa.max.y,
                    (i & 4) == 0 ? caixa.min.z : caixa.max.z);
                Vector3 local = suporte.InverseTransformPoint(canto);
                if (primeiro)
                {
                    limites = new Bounds(local, Vector3.zero);
                    primeiro = false;
                }
                else
                {
                    limites.Encapsulate(local);
                }
            }
        }
        return !primeiro;
    }

    private static void ConfigurarLodArvoreFantasia(GameObject instancia)
    {
        Renderer[] lod0 = null, lod1 = null, lod2 = null;
        foreach (Transform filho in
                 instancia.GetComponentsInChildren<Transform>(true))
        {
            if (filho.name.Contains("_LOD0"))
                lod0 = filho.GetComponentsInChildren<Renderer>(true);
            else if (filho.name.Contains("_LOD1"))
                lod1 = filho.GetComponentsInChildren<Renderer>(true);
            else if (filho.name.Contains("_LOD2"))
                lod2 = filho.GetComponentsInChildren<Renderer>(true);
        }
        if (lod0 == null || lod0.Length == 0) return;
        LODGroup grupo = instancia.GetComponent<LODGroup>();
        if (grupo == null) grupo = instancia.AddComponent<LODGroup>();
        var lods = new System.Collections.Generic.List<LOD>();
        lods.Add(new LOD(0.55f, lod0));
        if (lod1 != null && lod1.Length > 0)
            lods.Add(new LOD(0.15f, lod1));
        if (lod2 != null && lod2.Length > 0)
            lods.Add(new LOD(0.01f, lod2));
        grupo.SetLODs(lods.ToArray());
        grupo.RecalculateBounds();
    }

    // ------------------------------------------------------------- textura
    // O Unity nem sempre extrai a textura embutida do FBX (Tripo): o
    // material importado vem sem mapa e o modelo aparece branco. A textura
    // de cor de cada modelo vai também solta em
    // Assets/Resources/Modelos3D/Texturas/<Modelo>_Color.jpg e é aplicada
    // aqui, só nos materiais que estão sem mapa. Sem o arquivo solto, cai
    // numa cor de reserva por modelo (nunca branco chapado).
    private static readonly Dictionary<string, Texture2D> cacheTexturas =
        new Dictionary<string, Texture2D>();

    private static void AplicarTexturaSeFaltar(GameObject instancia, Opcoes opcoes)
    {
        Texture2D textura = null;
        if (!string.IsNullOrEmpty(opcoes.caminhoTexturaCor))
        {
            if (!cacheTexturas.TryGetValue(opcoes.caminhoTexturaCor, out textura))
            {
                textura = Resources.Load<Texture2D>(opcoes.caminhoTexturaCor);
                if (textura == null && !string.IsNullOrEmpty(opcoes.nomeModelo))
                {
                    // Textura acompanha a renomeação: tenta o nome novo e
                    // o antigo, em Texturas/ e em <Subpasta>/Texturas/.
                    string[] nomesTextura =
                    {
                        opcoes.nomeModelo,
                        NomeAlternativoModelo(opcoes.nomeModelo)
                    };
                    foreach (string nomeTextura in nomesTextura)
                    {
                        if (textura != null ||
                            string.IsNullOrEmpty(nomeTextura)) continue;
                        // Pasta nova por tipo primeiro
                        // (Texturas/Naves, Texturas/Soldados...),
                        // depois as outras subpastas por tipo (ex.:
                        // Chao_*_Color ficou em Texturas/Chao e
                        // Personagem_1 em Texturas/Personagens na
                        // organizacao de 19/12), raiz antiga de
                        // Texturas/ como reserva.
                        string tipoTextura = SubpastaTextura(nomeTextura);
                        string[] tiposTextura =
                        {
                            tipoTextura, "Naves", "Soldados",
                            "Decoracoes", "Bases", "Armas",
                            "Personagens", "Chao", "Skins"
                        };
                        foreach (string tipo in tiposTextura)
                        {
                            if (textura != null ||
                                string.IsNullOrEmpty(tipo)) continue;
                            textura = Resources.Load<Texture2D>(
                                "Modelos3D/Texturas/" + tipo + "/" +
                                nomeTextura + "_Color");
                            // Mesmo cuidado das pastas de modelo
                            // (24/12): textura em pasta minuscula
                            // (bases/, decoracoes/) tambem vale.
                            if (textura == null)
                                textura = Resources.Load<Texture2D>(
                                    "Modelos3D/Texturas/" +
                                    tipo.ToLowerInvariant() + "/" +
                                    nomeTextura + "_Color");
                        }
                        if (textura == null)
                            textura = Resources.Load<Texture2D>(
                                "Modelos3D/Texturas/" + nomeTextura + "_Color");
                        string subpasta = SubpastaDoModelo(nomeTextura);
                        if (textura == null && subpasta != null)
                            textura = Resources.Load<Texture2D>(
                                "Modelos3D/" + subpasta + "/Texturas/" +
                                nomeTextura + "_Color");
                    }
                }
                cacheTexturas[opcoes.caminhoTexturaCor] = textura;
            }
        }

        // Desempenho (Xbox/Baixa): decoração e tropa FBX não projetam
        // sombra do sol na qualidade Baixa. São os modelos que mais
        // repetem (Pinheiro/Ruína de ~30 mil triângulos, ~160
        // decorações no mapa) e a sombra deles redesenhava tudo de
        // novo no mapa de sombras; o disco de sombra de contato que
        // já existe sob cada um mantém o modelo assentado no chão.
        // Média/Alta não mudam; nave, base e personagem de chão
        // continuam projetando em qualquer qualidade.
        OpcoesOrbit.GarantirCarregado();
        bool semSombraSol = OpcoesOrbit.qualidadeGrafica <= 0 &&
            opcoes.nomeModelo != null &&
            (opcoes.nomeModelo.StartsWith("Decoracao_") ||
             opcoes.nomeModelo.StartsWith("Tropa_"));

        foreach (Renderer r in instancia.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            if (semSombraSol)
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            // sharedMaterials, nunca r.materials: ler .materials clona
            // um material novo para CADA instância (cada pinheiro,
            // cada tropa), quebrando o reaproveitamento/batching e
            // pagando a clonagem no nascimento da tropa. Quando a
            // textura/cor de reserva precisa entrar, entra num clone
            // ÚNICO em cache por material+textura, compartilhado por
            // todas as instâncias do mesmo modelo.
            Material[] materiais = r.sharedMaterials;
            bool mudou = false;
            for (int m = 0; m < materiais.Length; m++)
            {
                Material material = materiais[m];
                if (material == null) continue;
                // Slot de facção das tropas: quem pinta é o Tingir.
                // ChaoTeamColor é o mesmo slot no Caminhão Médico
                // provisório (Chao_1): sem textura, cor da facção.
                if (material.name != null &&
                    (material.name.Contains("FactionColor") ||
                     material.name.Contains("ChaoTeamColor")))
                    continue;
                // Arvore do Drive (Mobile ForestVision): material
                // antigo do Built-in (Nature/Tree) fica rosa no URP.
                // Converte para URP Lit mantendo o atlas (_MainTex),
                // com recorte alfa das folhas e dois lados. O
                // StartsWith("Decoracao_") cobre tambem os nomes
                // novos Decoracao_*Nova / Decoracao_*Novo.
                if (opcoes.nomeModelo != null &&
                    (opcoes.nomeModelo.StartsWith("Decoracao_") ||
                     opcoes.nomeModelo == NomeTorreNeutra ||
                     opcoes.nomeModelo == "Tropa_13_TorreFixa" ||
                     opcoes.nomeModelo == "Tropa_14_GeradorEnergia") &&
                    material.shader != null &&
                    !material.shader.name.StartsWith(
                        "Universal Render Pipeline"))
                {
                    materiais[m] = MaterialDecoracaoUrp(material, opcoes.nomeModelo);
                    mudou = true;
                    continue;
                }
                // Modelo com 2+ materiais e textura por material
                // (arvore Fantasy: casca bark01_bottom + folhas
                // tree_branches): a textura solta leva o nome do
                // material, nao uma unica _Color para todos.
                Texture2D texturaMaterial =
                    TexturaDoMaterial(opcoes.nomeModelo, material.name);
                if (texturaMaterial != null)
                {
                    materiais[m] = MaterialComTextura(
                        material, texturaMaterial);
                    mudou = true;
                    continue;
                }
                // Poste de luz escuro (26/12 14:00, foto dele:
                // postes todos brancos, sem cor): metal
                // grafite no corpo/braco, vidro da lanterna
                // continua aceso. Vale mesmo se o material
                // veio URP branco sem textura.
                if (opcoes.nomeModelo == "Decoracao_PosteLuz" &&
                    (material.name == null ||
                     !material.name.Contains("WindowGlass")))
                {
                    materiais[m] = MaterialComCor(material,
                        new Color(0.16f, 0.18f, 0.21f));
                    mudou = true;
                    continue;
                }
                bool temMapa =
                    (material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null) ||
                    (material.HasProperty("_MainTex") && material.GetTexture("_MainTex") != null);
                if (temMapa) continue;

                if (textura != null)
                {
                    materiais[m] = MaterialComTextura(material, textura);
                    mudou = true;
                }
                else if (CorReservaModelo(opcoes.nomeModelo, out Color reserva))
                {
                    materiais[m] = MaterialComCor(material, reserva);
                    mudou = true;
                }
            }
            if (mudou) r.sharedMaterials = materiais;
        }
    }

    // Converte material fora do URP (Built-in antigo, shader
    // proprio de pacote) para URP Lit mantendo textura/cor.
    // Arvore/pinheiro/arbusto do ForestVision mantem o clareamento
    // verde da foto de 24/12; cristal ganha cor/emissao do bioma
    // (o shader translucido original nao entra); o resto
    // (cogumelo, pedra) preserva a cor original, sem tingir.
    private static Material MaterialDecoracaoUrp(
        Material origem, string nomeModelo)
    {
        string chave = origem.GetHashCode() + "|decoracao-urp|" +
            nomeModelo;
        if (cacheMateriaisTextura.TryGetValue(chave, out Material pronto)
            && pronto != null)
            return pronto;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material material = shader != null
            ? new Material(shader) : new Material(origem);
        Texture textura = origem.HasProperty("_MainTex")
            ? origem.GetTexture("_MainTex") : null;
        if (textura == null && origem.HasProperty("_Albedo"))
            textura = origem.GetTexture("_Albedo");
        if (textura == null && origem.HasProperty("_BaseMap"))
            textura = origem.GetTexture("_BaseMap");
        bool arvore = nomeModelo != null &&
            (nomeModelo.Contains("Arvore") ||
             nomeModelo.Contains("Pinheiro") ||
             nomeModelo == "Decoracao_ArbustoNovo");
        bool cristalLua = nomeModelo == "Decoracao_CristalLua";
        bool cristalCratera = nomeModelo == "Decoracao_CristalCratera";
        if (cristalLua || cristalCratera)
        {
            // Mapa de emissao do pacote vira base+emissao: e a
            // parte que brilha no cristal original.
            Texture emissao = origem.HasProperty("_Emission")
                ? origem.GetTexture("_Emission") : null;
            if (emissao == null && origem.HasProperty("_EmissionMap"))
                emissao = origem.GetTexture("_EmissionMap");
            if (emissao != null) textura = emissao;
        }
        if (textura != null)
        {
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", textura);
            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", textura);
        }
        bool torreNeutra = nomeModelo == NomeTorreNeutra;
        if (torreNeutra)
        {
            // Standard -> URP Lit sem perder o PBR do pacote:
            // normal, oclusao e emissao (luzes azuis da foto)
            // vem dos mapas originais, nao da textura de cor.
            if (material.HasProperty("_BumpMap") &&
                origem.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap",
                    origem.GetTexture("_BumpMap"));
                material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_OcclusionMap") &&
                origem.HasProperty("_OcclusionMap"))
                material.SetTexture("_OcclusionMap",
                    origem.GetTexture("_OcclusionMap"));
            if (material.HasProperty("_EmissionMap") &&
                origem.HasProperty("_EmissionMap"))
                material.SetTexture("_EmissionMap",
                    origem.GetTexture("_EmissionMap"));
        }
        Color corBase = Color.white;
        if (arvore)
            // Foto de 24/12: pinheiro novo muito escuro, quase
            // preto. Multiplicador acima de 1 clareia a copa.
            corBase = new Color(1.45f, 1.6f, 1.45f, 1f);
        else if (cristalLua)
            corBase = new Color(0.55f, 0.85f, 1f, 1f);
        else if (cristalCratera)
            corBase = new Color(1f, 0.50f, 0.22f, 1f);
        else if (nomeModelo == "Decoracao_PosteLuz" &&
                 (origem.name == null ||
                  !origem.name.Contains("WindowGlass")))
            corBase = new Color(0.16f, 0.18f, 0.21f); // poste grafite, nao branco
        else if (origem.HasProperty("_Color"))
            corBase = origem.GetColor("_Color");
        else if (origem.HasProperty("_BaseColor"))
            corBase = origem.GetColor("_BaseColor");
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", corBase);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", corBase);
        if (material.HasProperty("_EmissionColor"))
        {
            if (arvore)
            {
                // Piso de luz fraco: copa nao fica preta na sombra.
                material.SetColor("_EmissionColor",
                    new Color(0.05f, 0.09f, 0.05f, 1f));
                material.EnableKeyword("_EMISSION");
            }
            else if (torreNeutra)
            {
                // Cor de emissao original (HDR do pacote), com o
                // mapa proprio ja ligado acima.
                material.SetColor("_EmissionColor",
                    origem.HasProperty("_EmissionColor")
                        ? origem.GetColor("_EmissionColor")
                        : Color.white);
                material.EnableKeyword("_EMISSION");
            }
            else if (nomeModelo == "Decoracao_PosteLuz" &&
                     origem.name != null &&
                     origem.name.Contains("WindowGlass"))
            {
                // Vidro da lanterna aceso (a Point Light do pacote
                // e removida: luz repetida mata o Xbox).
                material.SetColor("_EmissionColor",
                    new Color(1f, 0.72f, 0.42f, 1f) * 1.6f);
                if (textura != null &&
                    material.HasProperty("_EmissionMap"))
                    material.SetTexture("_EmissionMap", textura);
                material.EnableKeyword("_EMISSION");
            }
            else if (cristalLua || cristalCratera ||
                     nomeModelo == "Tropa_13_TorreFixa" ||
                     nomeModelo == "Tropa_14_GeradorEnergia")
            {
                material.SetColor("_EmissionColor", corBase * 0.55f);
                if (textura != null &&
                    material.HasProperty("_EmissionMap"))
                    material.SetTexture("_EmissionMap", textura);
                material.EnableKeyword("_EMISSION");
            }
        }
        if (arvore)
        {
            // Folha recortada do atlas: alfa vira recorte, dois lados.
            if (material.HasProperty("_AlphaClip"))
                material.SetFloat("_AlphaClip", 1f);
            if (material.HasProperty("_Cutoff"))
                material.SetFloat("_Cutoff",
                    origem.HasProperty("_Cutoff")
                        ? Mathf.Clamp(
                            origem.GetFloat("_Cutoff"), 0.05f, 0.9f)
                        : 0.5f);
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_ALPHATEST_ON");
        }
        bool ponteRampa = nomeModelo == "Decoracao_PonteRampa";
        if (ponteRampa && textura != null &&
            material.HasProperty("_BaseMap"))
        {
            // Ponte esticada 44 m: sem repetir, a grade do deck
            // (big_double/low_double) e as faixas de perigo
            // esticam junto e ficam borradas/gigantes. Repete a
            // textura no comprimento da peca.
            string nomeMat = origem.name ?? "";
            Vector2 repeticao =
                nomeMat.Contains("big_double") ||
                nomeMat.Contains("low_double")
                    ? new Vector2(1f, 6f)
                    : new Vector2(4f, 1f);
            material.SetTextureScale("_BaseMap", repeticao);
            if (material.HasProperty("_MainTex"))
                material.SetTextureScale("_MainTex", repeticao);
        }
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness",
                torreNeutra ? 0.63f
                : ponteRampa ? 0.45f
                : (cristalLua || cristalCratera) ? 0.85f : 0f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic",
                torreNeutra ? 0.65f
                : ponteRampa ? 0.55f
                : (cristalLua || cristalCratera) ? 0.1f : 0f);
        cacheMateriaisTextura[chave] = material;
        return material;
    }

    private static Texture2D TexturaDoMaterial(
        string nomeModelo, string nomeMaterial)
    {
        if (string.IsNullOrEmpty(nomeModelo) ||
            string.IsNullOrEmpty(nomeMaterial)) return null;
        string[] conhecidos =
            { "bark01_bottom", "tree_branches", "grassmesh" };
        foreach (string conhecido in conhecidos)
        {
            if (!nomeMaterial.Contains(conhecido)) continue;
            string caminho = "Modelos3D/Texturas/Decoracoes/" +
                nomeModelo + "_" + conhecido;
            if (!cacheTexturas.TryGetValue(caminho, out Texture2D tex))
            {
                tex = Resources.Load<Texture2D>(caminho);
                cacheTexturas[caminho] = tex;
            }
            return tex;
        }
        return null;
    }

    // Clones únicos por (material de origem + textura/cor aplicada):
    // 30 pinheiros dividem o mesmo material em vez de 30 cópias.
    private static readonly Dictionary<string, Material>
        cacheMateriaisTextura = new Dictionary<string, Material>();

    private static Material MaterialComTextura(
        Material origem, Texture2D textura)
    {
        string chave = origem.GetHashCode() + "|tex|" +
            textura.GetHashCode();
        if (cacheMateriaisTextura.TryGetValue(chave, out Material pronto)
            && pronto != null)
            return pronto;
        Material material = new Material(origem);
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", textura);
        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", textura);
        // Cor base branca para a textura aparecer como ela é
        // (o tingimento de facção mistura depois, se houver).
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        // Folha/grama recortada (tree_branches, grassmesh): alfa
        // vira recorte e desenha dos dois lados, como o shader
        // antigo do pacote fazia, mas no URP Lit.
        if (textura.name != null &&
            (textura.name.Contains("tree_branches") ||
             textura.name.Contains("grassmesh") ||
             textura.name.Contains("GramaFantasia")))
        {
            if (material.HasProperty("_AlphaClip"))
                material.SetFloat("_AlphaClip", 1f);
            if (material.HasProperty("_Cutoff"))
                material.SetFloat("_Cutoff", 0.45f);
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0f);
            material.EnableKeyword("_ALPHATEST_ON");
        }
        cacheMateriaisTextura[chave] = material;
        return material;
    }

    private static Material MaterialComCor(Material origem, Color cor)
    {
        string chave = origem.GetHashCode() + "|cor|" +
            cor.r.ToString("F3") + "," + cor.g.ToString("F3") + "," +
            cor.b.ToString("F3") + "," + cor.a.ToString("F3");
        if (cacheMateriaisTextura.TryGetValue(chave, out Material pronto)
            && pronto != null)
            return pronto;
        Material material = new Material(origem);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", cor);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", cor);
        cacheMateriaisTextura[chave] = material;
        return material;
    }

    // Material tingido em cache, para o Tingir (ModeloOrbitCores-
    // Originais): todas as tropas do mesmo tipo e facção dividem o
    // mesmo material em vez de cada uma clonar o seu. A chave leva
    // o material de origem e a cor final já misturada.
    internal static Material MaterialTingido(Material origem, Color corFinal)
    {
        string chave = origem.GetHashCode() + "|tint|" +
            corFinal.r.ToString("F3") + "," +
            corFinal.g.ToString("F3") + "," +
            corFinal.b.ToString("F3") + "," +
            corFinal.a.ToString("F3");
        if (cacheMateriaisTextura.TryGetValue(chave, out Material pronto)
            && pronto != null)
            return pronto;
        Material material = new Material(origem);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", corFinal);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", corFinal);
        cacheMateriaisTextura[chave] = material;
        return material;
    }

    // Cor aproximada de cada modelo, só para o caso de a textura solta
    // ainda não ter sido colocada na pasta Texturas.
    private static bool CorReservaModelo(string nomeModelo, out Color cor)
    {
        cor = Color.white;
        if (string.IsNullOrEmpty(nomeModelo)) return false;
        switch (nomeModelo)
        {
            case "Decoracao_Cacto": cor = new Color(0.25f, 0.55f, 0.30f); return true;
            case "Decoracao_Arvore": cor = new Color(0.25f, 0.52f, 0.28f); return true;
            case "Decoracao_Pinheiro": cor = new Color(0.18f, 0.42f, 0.30f); return true;
            case "Decoracao_Arbusto": cor = new Color(0.30f, 0.55f, 0.30f); return true;
            case "Decoracao_Cogumelo": cor = new Color(0.20f, 0.75f, 0.80f); return true;
            case "Decoracao_Cristal": cor = new Color(0.62f, 0.40f, 0.95f); return true;
            case "Decoracao_Osso": cor = new Color(0.88f, 0.84f, 0.74f); return true;
            case "Decoracao_Pedra": cor = new Color(0.52f, 0.52f, 0.55f); return true;
            case "Decoracao_Ruina": cor = new Color(0.58f, 0.56f, 0.52f); return true;
            case "Decoracao_Tronco": cor = new Color(0.45f, 0.33f, 0.22f); return true;
            case "Base_Central":
            case "Base_Casinha": cor = new Color(0.55f, 0.62f, 0.70f); return true;
            case "NaveLider":
            case NomeNavePadrao: cor = new Color(0.75f, 0.80f, 0.88f); return true;
            case "Tropa_12_CaminhaoMedico":
            case "Tropa_CaminhaoMedico":
                cor = new Color(0.92f, 0.94f, 0.95f); return true;
            default:
                if (nomeModelo.StartsWith("Tropa_"))
                {
                    cor = new Color(0.55f, 0.65f, 0.85f);
                    return true;
                }
                if (nomeModelo.StartsWith("Arma_"))
                {
                    cor = new Color(0.35f, 0.45f, 0.50f);
                    return true;
                }
                if (nomeModelo.StartsWith("Base_"))
                {
                    cor = new Color(0.55f, 0.62f, 0.70f);
                    return true;
                }
                if (nomeModelo.StartsWith("Personagem_"))
                {
                    cor = new Color(0.20f, 0.65f, 0.70f);
                    return true;
                }
                if (nomeModelo.StartsWith("Nave_") ||
                    nomeModelo.StartsWith("Voo_") ||
                    nomeModelo.StartsWith("Chao_"))
                {
                    cor = new Color(0.75f, 0.80f, 0.88f);
                    return true;
                }
                return false;
        }
    }

    // ------------------------------------------------------------------ tint
    // Tingimento de facção: se o modelo tiver material FactionColor, só
    // essas peças recebem a cor da facção e o resto mantém a pintura
    // original; sem esse slot, mistura suave no modelo todo. As cores
    // originais ficam guardadas na primeira vez, então trocar de dono
    // várias vezes não vai "sujando" o modelo.
    public static void Tingir(GameObject raiz, Color corFaccao, float forca)
    {
        if (raiz == null) return;
        ModeloOrbitCoresOriginais registro = raiz.GetComponent<ModeloOrbitCoresOriginais>();
        if (registro == null)
        {
            registro = raiz.AddComponent<ModeloOrbitCoresOriginais>();
            registro.Capturar(raiz);
        }
        registro.Aplicar(corFaccao, Mathf.Clamp01(forca));
    }

    // ------------------------------------------------------- materiais/primitivas
    // Helpers compartilhados para montar visuais por código (tropas,
    // decorações, casinha) com materiais reaproveitados por cor.
    private static readonly Dictionary<Color, Material> materiaisPorCor =
        new Dictionary<Color, Material>();
    private static readonly Dictionary<Color, Material> materiaisEmissivos =
        new Dictionary<Color, Material>();
    private static readonly Dictionary<Color, Material> materiaisTransparentes =
        new Dictionary<Color, Material>();

    private static Shader ShaderLit()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        return shader;
    }

    public static Material MaterialCor(Color cor)
    {
        if (materiaisPorCor.TryGetValue(cor, out Material existente) && existente != null)
            return existente;
        Material material = new Material(ShaderLit()) { color = cor };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.18f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.18f);
        materiaisPorCor[cor] = material;
        return material;
    }

    // Material que brilha sozinho (cristais, visores, núcleos, janelas).
    public static Material MaterialEmissivo(Color cor, float intensidade = 1.4f)
    {
        // Intensidade quantizada: luzes pulsantes não enchem o cache.
        intensidade = Mathf.Round(intensidade * 10f) / 10f;
        Color chave = new Color(cor.r, cor.g, cor.b, intensidade);
        if (materiaisEmissivos.TryGetValue(chave, out Material existente) && existente != null)
            return existente;
        Material material = new Material(ShaderLit()) { color = cor };
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", cor * intensidade);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        materiaisEmissivos[chave] = material;
        return material;
    }

    // Material transparente simples (água, nuvens, brilhos, anéis).
    // Sprites/Default existe em qualquer pipeline e respeita o alfa.
    public static Material MaterialTransparente(Color cor)
    {
        if (materiaisTransparentes.TryGetValue(cor, out Material existente) && existente != null)
            return existente;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = ShaderLit();
        Material material = new Material(shader) { color = cor };
        materiaisTransparentes[cor] = material;
        return material;
    }

    // Uma peça primitiva do visual composto. Sem collider, material da cor.
    public static GameObject Parte(
        Transform pai, string nome, PrimitiveType tipo,
        Vector3 posicaoLocal, Vector3 escalaLocal, Color cor,
        bool emissivo = false, bool projetarSombra = true)
    {
        return Parte(pai, nome, tipo, posicaoLocal, escalaLocal,
                     Vector3.zero, cor, emissivo, projetarSombra);
    }

    public static GameObject Parte(
        Transform pai, string nome, PrimitiveType tipo,
        Vector3 posicaoLocal, Vector3 escalaLocal, Vector3 rotacaoLocal, Color cor,
        bool emissivo = false, bool projetarSombra = true)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        obj.name = nome;
        Object.Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(pai, false);
        obj.transform.localPosition = posicaoLocal;
        obj.transform.localRotation = Quaternion.Euler(rotacaoLocal);
        obj.transform.localScale = escalaLocal;
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = emissivo ? MaterialEmissivo(cor) : MaterialCor(cor);
            // Peça emissiva (brilho) não projeta sombra na Baixa:
            // é detalhe pequeno e o mapa de sombras do Xbox agradece.
            bool sombra = projetarSombra &&
                !(emissivo && OpcoesOrbit.qualidadeGrafica <= 0);
            mr.shadowCastingMode = sombra
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return obj;
    }

    // Cone e pirâmide não existem como primitivas do Unity: malha por código,
    // compartilhada por todo mundo (pinheiros, cristais, telhados, garras).
    private static Mesh malhaCone;
    private static Mesh malhaPiramide;

    public static GameObject ParteCone(
        Transform pai, string nome, Vector3 posicaoLocal, Vector3 escalaLocal,
        Vector3 rotacaoLocal, Color cor, bool emissivo = false, bool projetarSombra = true)
    {
        if (malhaCone == null) malhaCone = CriarMalhaCone(12);
        return ParteMalha(pai, nome, malhaCone, posicaoLocal, escalaLocal, rotacaoLocal, cor, emissivo, projetarSombra);
    }

    public static GameObject PartePiramide(
        Transform pai, string nome, Vector3 posicaoLocal, Vector3 escalaLocal,
        Vector3 rotacaoLocal, Color cor, bool emissivo = false, bool projetarSombra = true)
    {
        if (malhaPiramide == null) malhaPiramide = CriarMalhaCone(4);
        return ParteMalha(pai, nome, malhaPiramide, posicaoLocal, escalaLocal, rotacaoLocal, cor, emissivo, projetarSombra);
    }

    private static GameObject ParteMalha(
        Transform pai, string nome, Mesh malha, Vector3 posicaoLocal,
        Vector3 escalaLocal, Vector3 rotacaoLocal, Color cor,
        bool emissivo, bool projetarSombra)
    {
        GameObject obj = new GameObject(nome);
        obj.transform.SetParent(pai, false);
        obj.transform.localPosition = posicaoLocal;
        obj.transform.localRotation = Quaternion.Euler(rotacaoLocal);
        obj.transform.localScale = escalaLocal;
        obj.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = emissivo ? MaterialEmissivo(cor) : MaterialCor(cor);
        bool sombra = projetarSombra &&
            !(emissivo && OpcoesOrbit.qualidadeGrafica <= 0);
        mr.shadowCastingMode = sombra
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;
        return obj;
    }

    // Cone de raio 0,5 e altura 1, base em y=-0,5 e ponta em y=+0,5
    // (mesma convenção de escala das primitivas do Unity).
    private static Mesh CriarMalhaCone(int lados)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangulos = new List<int>();

        Vector3 ponta = new Vector3(0f, 0.5f, 0f);
        Vector3 centroBase = new Vector3(0f, -0.5f, 0f);
        for (int i = 0; i < lados; i++)
        {
            float a0 = i / (float)lados * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)lados * Mathf.PI * 2f;
            // Pirâmide (4 lados) alinhada aos eixos, como um telhado.
            if (lados == 4)
            {
                a0 += Mathf.PI * 0.25f;
                a1 += Mathf.PI * 0.25f;
            }
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);

            int inicio = vertices.Count;
            vertices.Add(p0);
            vertices.Add(p1);
            vertices.Add(ponta);
            triangulos.Add(inicio);
            triangulos.Add(inicio + 2);
            triangulos.Add(inicio + 1);

            inicio = vertices.Count;
            vertices.Add(p0);
            vertices.Add(p1);
            vertices.Add(centroBase);
            triangulos.Add(inicio);
            triangulos.Add(inicio + 1);
            triangulos.Add(inicio + 2);
        }

        Mesh malha = new Mesh { name = lados == 4 ? "Piramide_Orbit" : "Cone_Orbit" };
        malha.SetVertices(vertices);
        malha.SetTriangles(triangulos, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        return malha;
    }
}

// Guarda as cores originais de um modelo plugado para o tingimento de
// facção sempre partir do original (ver ModeloOrbit.Tingir).
public class ModeloOrbitCoresOriginais : MonoBehaviour
{
    private Renderer[] renderizadores;
    private Color[][] coresOriginais;
    private bool[][] ehMaterialFaccao;
    private bool temMaterialFaccao;

    public void Capturar(GameObject raiz)
    {
        List<Renderer> lista = new List<Renderer>();
        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null && !(r is ParticleSystemRenderer) &&
                !r.gameObject.name.Contains("BarraVida"))
                lista.Add(r);
        }
        renderizadores = lista.ToArray();
        coresOriginais = new Color[renderizadores.Length][];
        ehMaterialFaccao = new bool[renderizadores.Length][];
        temMaterialFaccao = false;
        for (int i = 0; i < renderizadores.Length; i++)
        {
            // sharedMaterials: ler .materials clonava um material
            // por tropa/base só para ler a cor original.
            Material[] materiais = renderizadores[i].sharedMaterials;
            coresOriginais[i] = new Color[materiais.Length];
            ehMaterialFaccao[i] = new bool[materiais.Length];
            for (int m = 0; m < materiais.Length; m++)
            {
                coresOriginais[i][m] = LerCor(materiais[m]);
                // Peças que mudam de cor por facção vêm num material
                // separado chamado FactionColor (tropas e veículos novos).
                ehMaterialFaccao[i][m] = materiais[m] != null &&
                    materiais[m].name != null &&
                    (materiais[m].name.Contains("FactionColor") ||
                     materiais[m].name.Contains("ChaoTeamColor"));
                if (ehMaterialFaccao[i][m]) temMaterialFaccao = true;
            }
        }
    }

    // Materiais de origem (antes de qualquer tingimento), para o
    // cache de tingidos partir sempre do mesmo material-base.
    private Material[][] materiaisOriginais;
    private Color ultimaCorAplicada = Color.clear;
    private float ultimaForcaAplicada = -1f;

    public void Aplicar(Color corFaccao, float forca)
    {
        if (renderizadores == null) return;
        // Mesmo tingimento já aplicado: nada a refazer (captura de
        // base repetindo a mesma cor, vitrine, etc.).
        if (ultimaForcaAplicada >= 0f &&
            ultimaCorAplicada == corFaccao &&
            Mathf.Abs(ultimaForcaAplicada - forca) < 0.0001f)
            return;
        ultimaCorAplicada = corFaccao;
        ultimaForcaAplicada = forca;
        if (materiaisOriginais == null)
        {
            materiaisOriginais = new Material[renderizadores.Length][];
            for (int i = 0; i < renderizadores.Length; i++)
                materiaisOriginais[i] = renderizadores[i] != null
                    ? renderizadores[i].sharedMaterials
                    : new Material[0];
        }
        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] == null) continue;
            Material[] origem = materiaisOriginais[i];
            Material[] materiais = new Material[origem.Length];
            for (int m = 0; m < origem.Length && m < coresOriginais[i].Length; m++)
            {
                Color original = coresOriginais[i][m];
                Color misturada;
                if (temMaterialFaccao)
                {
                    // Só as peças FactionColor trocam de cor (azul do
                    // jogador, vermelho do inimigo); o resto do modelo
                    // mantém a pintura original, sem lavar as cores.
                    misturada = (ehMaterialFaccao != null &&
                        i < ehMaterialFaccao.Length &&
                        m < ehMaterialFaccao[i].Length &&
                        ehMaterialFaccao[i][m])
                        ? corFaccao
                        : original;
                }
                else
                {
                    // Modelo sem slot de facção: tingimento suave no
                    // modelo todo, como sempre foi.
                    misturada = Color.Lerp(original, corFaccao, forca);
                }
                misturada.a = original.a;
                // Material tingido compartilhado em cache: tropas do
                // mesmo tipo/facção dividem um só (antes cada uma
                // clonava o seu via .materials). Sem mudança de cor,
                // fica o material de origem mesmo.
                materiais[m] = origem[m] == null ||
                        misturada == original
                    ? origem[m]
                    : ModeloOrbit.MaterialTingido(origem[m], misturada);
            }
            for (int m = coresOriginais[i].Length;
                 m < origem.Length; m++)
                materiais[m] = origem[m];
            renderizadores[i].sharedMaterials = materiais;
        }
    }

    private static Color LerCor(Material material)
    {
        if (material == null) return Color.white;
        if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
        if (material.HasProperty("_Color")) return material.GetColor("_Color");
        return Color.white;
    }

}
