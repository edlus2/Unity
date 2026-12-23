using System;
using System.Collections.Generic;
using UnityEngine;

// Idioma do Orbit Dominion (lote 23/12): Português (Brasil) e
// English nas Opções que já existem (sem tela/modo novo), escolha
// salva em PlayerPrefs na chave nova "Orbit_Opcao_Idioma" (nenhuma
// chave antiga muda; save de progresso intacto).
//
// Como funciona: tabela central chave -> { pt-BR, en, es }.
// A coluna do espanhol já existe (null por enquanto): para liberar
// Español depois é preencher a 3ª coluna e subir
// QuantidadeDisponivel para 3 — enum, save e desenho já aceitam.
//
// Integração mínima e segura (HUDXbox é mexido em lotes paralelos):
// os textos do jogo continuam escritos em pt-BR no código e são
// traduzidos NA HORA DE DESENHAR, nos helpers centrais
// (DesenharLabelLobby, botões, cards de modo, pausa etc.) e em
// pontos pontuais (fim, carregamento, dicas, HUD de batalha).
// Traduzir() casa o texto inteiro com a tabela e, em texto
// composto ("ONDA 3/10 • 5 inimigos"), troca as frases conhecidas
// da maior para a menor, respeitando fronteira de palavra.
// Texto sem entrada na tabela sai em pt-BR (nunca quebra, nunca
// some). Para traduzir algo novo: 1 linha na tabela abaixo.
// T(chave) existe para código novo que já nasce por chave.
//
// NÃO traduzido (documentado, fora do código de texto):
// - escrita PINTADA nas artes do kit (Fundo_inicio/Botoa_inicio
//   "INICIAR", placa de carregamento, emblemas): em English o
//   código pula as peças pintadas VOLTAR/SELECIONAR/emblema do
//   fim e usa o fallback escrito por código; a arte da tela
//   inicial continua com "INICIAR" pintado até existir arte EN.
// - siglas de 2 letras dos cards (iniciais do nomeCurto pt-BR).
// - textos do Inspector ([Header]/[Tooltip]) e logs do Console.
// - qualquer frase futura sem entrada na tabela (sai em pt-BR).
public enum IdiomaOrbitTipo
{
    PortuguesBrasil = 0,
    English = 1,
    Espanol = 2 // reservado: ainda não oferecido nas Opções
}

public static class IdiomaOrbit
{
    // Idiomas oferecidos hoje nas Opções (pt-BR e English).
    // Espanhol depois: preencher a coluna es e pôr 3 aqui.
    public const int QuantidadeDisponivel = 2;

    private const string ChaveSave = "Orbit_Opcao_Idioma";

    private static bool carregado = false;
    private static IdiomaOrbitTipo atual =
        IdiomaOrbitTipo.PortuguesBrasil;

    public static IdiomaOrbitTipo Atual
    {
        get { GarantirCarregado(); return atual; }
    }

    public static bool EhIngles =>
        Atual == IdiomaOrbitTipo.English;

    public static void GarantirCarregado()
    {
        if (carregado) return;
        carregado = true;
        int salvo = PlayerPrefs.GetInt(ChaveSave, 0);
        // Save antigo/corrompido ou espanhol ainda não liberado:
        // cai para pt-BR sem apagar a chave.
        atual = (salvo >= 0 && salvo < QuantidadeDisponivel)
            ? (IdiomaOrbitTipo)salvo
            : IdiomaOrbitTipo.PortuguesBrasil;
    }

    // Troca e salva na hora (a tela de Opções também salva o
    // resto via OpcoesOrbit.Salvar, sem conflito de chave).
    public static void Definir(IdiomaOrbitTipo idioma)
    {
        GarantirCarregado();
        int valor = Mathf.Clamp((int)idioma, 0,
            QuantidadeDisponivel - 1);
        atual = (IdiomaOrbitTipo)valor;
        cacheTraduzidos.Clear();
        PlayerPrefs.SetInt(ChaveSave, valor);
        PlayerPrefs.Save();
    }

    // ◀ ▶ / confirmar nas Opções: gira entre os disponíveis.
    public static void Alternar(int direcao)
    {
        int valor = (int)Atual + (direcao < 0 ? -1 : 1);
        valor = ((valor % QuantidadeDisponivel) +
            QuantidadeDisponivel) % QuantidadeDisponivel;
        Definir((IdiomaOrbitTipo)valor);
    }

    // Nome no próprio idioma (como se mostra no seletor).
    public static string NomeExibicao(IdiomaOrbitTipo idioma)
    {
        switch (idioma)
        {
            case IdiomaOrbitTipo.English: return "English";
            case IdiomaOrbitTipo.Espanol: return "Español";
            default: return "Português (Brasil)";
        }
    }

    // Texto por chave (código novo). Sem chave/coluna, pt-BR;
    // sem a chave, devolve a própria chave (visível no teste).
    public static string T(string chave)
    {
        if (string.IsNullOrEmpty(chave)) return chave;
        if (!Tabela.TryGetValue(chave, out string[] colunas))
            return chave;
        string texto = colunas[(int)Atual];
        return string.IsNullOrEmpty(texto) ? colunas[0] : texto;
    }

    public static string Formatar(string chave, params object[] args)
    {
        return string.Format(T(chave), args);
    }

    // Traduz um texto já escrito em pt-BR (inteiro ou composto).
    // Em pt-BR devolve o mesmo texto, sem custo nem mudança.
    private static readonly Dictionary<string, string>
        cacheTraduzidos = new Dictionary<string, string>();

    public static string Traduzir(string textoPt)
    {
        if (string.IsNullOrEmpty(textoPt) ||
            Atual == IdiomaOrbitTipo.PortuguesBrasil)
            return textoPt;
        if (cacheTraduzidos.TryGetValue(textoPt, out string pronto))
            return pronto;

        string resultado = textoPt;
        if (IndicePt.TryGetValue(textoPt, out string inteiro) &&
            !string.IsNullOrEmpty(inteiro))
        {
            resultado = inteiro;
        }
        else
        {
            // Composto: frases conhecidas, maior primeiro, só em
            // fronteira de palavra (não corta nome no meio).
            foreach (KeyValuePair<string, string> frase in Frases)
            {
                if (frase.Key.Length > resultado.Length) continue;
                resultado = TrocarFrase(resultado, frase.Key,
                    frase.Value);
            }
        }

        if (cacheTraduzidos.Count > 1024) cacheTraduzidos.Clear();
        cacheTraduzidos[textoPt] = resultado;
        return resultado;
    }

    private static string TrocarFrase(string texto, string de,
        string para)
    {
        int inicio = 0;
        while (inicio <= texto.Length - de.Length)
        {
            int pos = texto.IndexOf(de, inicio,
                StringComparison.Ordinal);
            if (pos < 0) break;
            bool bordaEsq = !char.IsLetter(de[0]) || pos == 0 ||
                !char.IsLetter(texto[pos - 1]);
            int fim = pos + de.Length;
            bool bordaDir = !char.IsLetter(de[de.Length - 1]) ||
                fim >= texto.Length || !char.IsLetter(texto[fim]);
            if (bordaEsq && bordaDir)
            {
                texto = texto.Substring(0, pos) + para +
                    texto.Substring(fim);
                inicio = pos + para.Length;
            }
            else
            {
                inicio = pos + 1;
            }
        }
        return texto;
    }

    // Índice pt-BR -> idioma atual, montado da tabela na 1ª uso
    // fora do pt-BR. Frases = entradas com 3+ letras úteis para
    // texto composto, ordenadas da maior para a menor.
    private static Dictionary<string, string> indicePt;
    private static List<KeyValuePair<string, string>> frases;

    private static Dictionary<string, string> IndicePt
    {
        get { GarantirIndice(); return indicePt; }
    }

    private static List<KeyValuePair<string, string>> Frases
    {
        get { GarantirIndice(); return frases; }
    }

    private static int indiceIdioma = -1;

    private static void GarantirIndice()
    {
        int idioma = (int)Atual;
        if (indicePt != null && indiceIdioma == idioma) return;
        indiceIdioma = idioma;
        indicePt = new Dictionary<string, string>();
        frases = new List<KeyValuePair<string, string>>();
        foreach (KeyValuePair<string, string[]> par in Tabela)
        {
            string pt = par.Value[0];
            string traduzido = par.Value[idioma];
            if (string.IsNullOrEmpty(pt) ||
                string.IsNullOrEmpty(traduzido) ||
                indicePt.ContainsKey(pt))
                continue;
            indicePt[pt] = traduzido;
            // Modelo com {0} não casa texto já formatado; os
            // fragmentos dele entram como entradas próprias.
            if (pt.Length >= 3 && pt.IndexOf("{0}") < 0)
                frases.Add(new KeyValuePair<string, string>(
                    pt, traduzido));
        }
        frases.Sort((a, b) =>
            b.Key.Length.CompareTo(a.Key.Length));
    }

    // Tabela central: chave -> { pt-BR, en, es (futuro) }.
    // pt-BR é o texto EXATO como está escrito hoje no código.
    private static readonly Dictionary<string, string[]> Tabela =
        new Dictionary<string, string[]>
    {
        { "opcoes.titulo", new[] { "OPÇÕES — CONFIGURAÇÕES", "OPTIONS — SETTINGS", null } },
        { "opcoes.audio", new[] { "ÁUDIO", "AUDIO", null } },
        { "opcoes.video", new[] { "VÍDEO & GRÁFICOS", "VIDEO & GRAPHICS", null } },
        { "opcoes.acessibilidade", new[] { "ACESSIBILIDADE & CONFORTO", "ACCESSIBILITY & COMFORT", null } },
        { "opcoes.idioma", new[] { "Idioma / Language", "Language / Idioma", null } },
        { "opcoes.musica", new[] { "Volume da música", "Music volume", null } },
        { "opcoes.efeitos", new[] { "Volume dos efeitos", "Effects volume", null } },
        { "opcoes.qualidade", new[] { "Qualidade gráfica", "Graphics quality", null } },
        { "opcoes.tremida", new[] { "Reduzir tremida da câmera", "Reduce camera shake", null } },
        { "opcoes.claroes", new[] { "Reduzir clarões", "Reduce flashes", null } },
        { "opcoes.textoMaior", new[] { "Texto maior", "Larger text", null } },
        { "opcoes.contraste", new[] { "Alto contraste", "High contrast", null } },
        { "qualidade.baixa", new[] { "Baixa", "Low", null } },
        { "qualidade.media", new[] { "Média", "Medium", null } },
        { "qualidade.alta", new[] { "Alta", "High", null } },
        { "geral.ligado", new[] { "LIGADO", "ON", null } },
        { "geral.desligado", new[] { "DESLIGADO", "OFF", null } },
        { "geral.voltar", new[] { "VOLTAR", "BACK", null } },
        { "geral.selecionar", new[] { "SELECIONAR", "SELECT", null } },
        { "geral.sim", new[] { "SIM", "YES", null } },
        { "geral.nao", new[] { "NÃO", "NO", null } },
        { "geral.fechar", new[] { "Fechar", "Close", null } },
        { "geral.moedas", new[] { "moedas", "coins", null } },
        { "geral.moedasMaiusc", new[] { "MOEDAS", "COINS", null } },
        { "geral.energia", new[] { "ENERGIA", "ENERGY", null } },
        { "geral.energiaMin", new[] { "energia", "energy", null } },
        { "geral.nivelAbrev", new[] { "Nv.", "Lv.", null } },
        { "geral.pronto", new[] { "PRONTO", "READY", null } },
        { "geral.pronta", new[] { "PRONTA", "READY", null } },
        { "geral.prontos", new[] { "PRONTOS", "READY", null } },
        { "geral.equipado", new[] { "EQUIPADO", "EQUIPPED", null } },
        { "geral.equipar", new[] { "EQUIPAR", "EQUIP", null } },
        { "geral.comprar", new[] { "COMPRAR", "BUY", null } },
        { "geral.jogar", new[] { "JOGAR", "PLAY", null } },
        { "geral.iniciar", new[] { "INICIAR", "START", null } },
        { "aba.inicio", new[] { "INÍCIO", "HOME", null } },
        { "aba.bolsa", new[] { "BOLSA", "INVENTORY", null } },
        { "aba.loja", new[] { "LOJA", "SHOP", null } },
        { "aba.progresso", new[] { "PROGRESSO", "PROGRESS", null } },
        { "aba.conquistas", new[] { "CONQUISTAS", "ACHIEVEMENTS", null } },
        { "aba.opcoes", new[] { "OPÇÕES", "OPTIONS", null } },
        { "aba.comoJogar", new[] { "COMO JOGAR", "HOW TO PLAY", null } },
        { "titulo.sub", new[] { "ETs  &  MUTANTES", "ALIENS  &  MUTANTS", null } },
        { "titulo.slogan", new[] { "Ação • Estratégia em Tempo Real • Conquista de Bases", "Action • Real-Time Strategy • Base Conquest", null } },
        { "titulo.iniciarJogo", new[] { "INICIAR JOGO", "START GAME", null } },
        { "titulo.pressione", new[] { "Pressione [A] ou [ENTER] para iniciar", "Press [A] or [ENTER] to start", null } },
        { "lobby.statusLider", new[] { "STATUS DO LÍDER ATIVO", "ACTIVE LEADER STATUS", null } },
        { "lobby.skin", new[] { "Skin: ", "Skin: ", null } },
        { "lobby.classe", new[] { "Classe: ", "Class: ", null } },
        { "lobby.velocidade", new[] { "VELOCIDADE", "SPEED", null } },
        { "lobby.escudo", new[] { "ESCUDO", "SHIELD", null } },
        { "lobby.potencia", new[] { "POTÊNCIA", "POWER", null } },
        { "lobby.inicial", new[] { "Inicial", "Starter", null } },
        { "modos.titulo", new[] { "MODOS DE JOGO", "GAME MODES", null } },
        { "modo.livre", new[] { "LIVRE", "FREE", null } },
        { "modo.livreSub", new[] { "BATALHA PERSONALIZADA", "CUSTOM BATTLE", null } },
        { "modo.livreDesc", new[] { "5 mapas diferentes, escolha a dificuldade e ganhe recompensa em moedas.", "5 different maps, choose the difficulty and earn coin rewards.", null } },
        { "modo.campanha", new[] { "CAMPANHA", "CAMPAIGN", null } },
        { "modo.campanhaSub", new[] { "MODO HISTÓRIA", "STORY MODE", null } },
        { "modo.campanhaDesc", new[] { "Fácil, Normal e Avançado: 10 fases por nível, mini-chefe na 5 e chefe na 10.", "Easy, Normal and Advanced: 10 stages per level, mini-boss on 5 and boss on 10.", null } },
        { "modo.sobrevivencia", new[] { "SOBREVIVÊNCIA", "SURVIVAL", null } },
        { "modo.sobrevSub", new[] { "DEFESA DE BASE", "BASE DEFENSE", null } },
        { "modo.sobrevDesc", new[] { "Prepare-se antes de cada onda em 5 mapas de cerco e bata o seu recorde.", "Prepare before each wave on 5 siege maps and beat your record.", null } },
        { "modo.dificuldade", new[] { "Dificuldade:  ", "Difficulty:  ", null } },
        { "dif.facil", new[] { "FÁCIL", "EASY", null } },
        { "dif.normal", new[] { "NORMAL", "NORMAL", null } },
        { "dif.dificil", new[] { "DIFÍCIL", "HARD", null } },
        { "dif.facilMin", new[] { "Fácil", "Easy", null } },
        { "dif.avancado", new[] { "Avançado", "Advanced", null } },
        { "dif.dificilMin", new[] { "Difícil", "Hard", null } },
        { "mapa.planicie", new[] { "Planície", "Plains", null } },
        { "mapa.deserto", new[] { "Deserto", "Desert", null } },
        { "mapa.baseLunar", new[] { "Base Lunar", "Moon Base", null } },
        { "mapa.pantano", new[] { "Pântano", "Swamp", null } },
        { "mapa.cratera", new[] { "Cratera", "Crater", null } },
        { "mapa.planicieMaiusc", new[] { "PLANÍCIE", "PLAINS", null } },
        { "mapa.desertoMaiusc", new[] { "DESERTO", "DESERT", null } },
        { "mapa.baseLunarMaiusc", new[] { "BASE LUNAR", "MOON BASE", null } },
        { "mapa.pantanoMaiusc", new[] { "PÂNTANO", "SWAMP", null } },
        { "mapa.crateraMaiusc", new[] { "CRATERA", "CRATER", null } },
        { "mapa.nome1", new[] { "Mapa 1: Planície", "Map 1: Plains", null } },
        { "mapa.nome2", new[] { "Mapa 2: Deserto", "Map 2: Desert", null } },
        { "mapa.nome3", new[] { "Mapa 3: Base Lunar", "Map 3: Moon Base", null } },
        { "mapa.nome4", new[] { "Mapa 4: Pântano", "Map 4: Swamp", null } },
        { "mapa.nome5", new[] { "Mapa 5: Cratera", "Map 5: Crater", null } },
        { "mapa.palavra", new[] { "Mapa", "Map", null } },
        { "mapa.cenario", new[] { "CENÁRIO: ", "MAP: ", null } },
        { "mapa.arenaCerco", new[] { "ARENA DE CERCO: ", "SIEGE ARENA: ", null } },
        { "prep.livreTitulo", new[] { "MODO LIVRE — CONFIGURAR PARTIDA", "FREE MODE — MATCH SETUP", null } },
        { "prep.selecaoMapa", new[] { "1. SELEÇÃO DE MAPA", "1. MAP SELECTION", null } },
        { "prep.dificuldade", new[] { "DIFICULDADE", "DIFFICULTY", null } },
        { "prep.recompensa", new[] { "Recompensa: +", "Reward: +", null } },
        { "prep.recompensaMaiusc", new[] { "RECOMPENSA: ", "REWARD: ", null } },
        { "prep.personagemSkin", new[] { "2. PERSONAGEM E SKIN", "2. CHARACTER AND SKIN", null } },
        { "prep.trocarPersonagem", new[] { "TROCAR PERSONAGEM", "CHANGE CHARACTER", null } },
        { "prep.trocarSkin", new[] { "TROCAR SKIN", "CHANGE SKIN", null } },
        { "prep.esquadra", new[] { "≫ ESQUADRA DE COMBATE", "≫ COMBAT SQUAD", null } },
        { "prep.posicao", new[] { "POSIÇÃO ", "SLOT ", null } },
        { "prep.iniciarLivre", new[] { "INICIAR MODO LIVRE!", "START FREE MODE!", null } },
        { "prep.escolhaSoldado", new[] { "ESCOLHA O SOLDADO PARA A POSIÇÃO ", "CHOOSE THE SOLDIER FOR SLOT ", null } },
        { "raridade.comum", new[] { "COMUM", "COMMON", null } },
        { "raridade.rara", new[] { "RARA", "RARE", null } },
        { "raridade.epica", new[] { "ÉPICA", "EPIC", null } },
        { "raridade.lendaria", new[] { "LENDÁRIA", "LEGENDARY", null } },
        { "raridade.raro", new[] { "RARO", "RARE", null } },
        { "raridade.epico", new[] { "ÉPICO", "EPIC", null } },
        { "raridade.lendario", new[] { "LENDÁRIO", "LEGENDARY", null } },
        { "raridade.mitico", new[] { "MÍTICO", "MYTHIC", null } },
        { "prep.campanhaTitulo", new[] { "CAMPANHA — SELEÇÃO DE FASE", "CAMPAIGN — STAGE SELECT", null } },
        { "prep.modoFacil", new[] { "1. MODO FÁCIL", "1. EASY MODE", null } },
        { "prep.modoNormal", new[] { "2. MODO NORMAL", "2. NORMAL MODE", null } },
        { "prep.modoAvancado", new[] { "3. MODO AVANÇADO", "3. ADVANCED MODE", null } },
        { "prep.bloqueado", new[] { "[BLOQUEADO]", "[LOCKED]", null } },
        { "prep.bloqueada", new[] { "BLOQUEADA", "LOCKED", null } },
        { "prep.liberarNormal", new[] { "Complete a Fase 10 do Modo Fácil para liberar o Modo Normal!", "Complete Stage 10 of Easy Mode to unlock Normal Mode!", null } },
        { "prep.liberarAvancado", new[] { "Complete a Fase 10 do Modo Normal para liberar o Modo Avançado!", "Complete Stage 10 of Normal Mode to unlock Advanced Mode!", null } },
        { "prep.todosLiberados", new[] { "Todos os níveis da Campanha estão desbloqueados! Fase 5 = Mini-Chefe | Fase 10 = Chefe Final.", "All Campaign levels are unlocked! Stage 5 = Mini-Boss | Stage 10 = Final Boss.", null } },
        { "prep.nivelConcluido", new[] { "Nível concluído! O ", "Level complete! ", null } },
        { "prep.jaLiberado", new[] { " já está liberado — troque na aba acima", " is now unlocked — switch in the tab above", null } },
        { "prep.fase", new[] { "FASE ", "STAGE ", null } },
        { "prep.repetir", new[] { "Repetir: +", "Replay: +", null } },
        { "prep.miniChefe", new[] { "MINI-CHEFE", "MINI-BOSS", null } },
        { "prep.chefeFinal", new[] { "CHEFE FINAL", "FINAL BOSS", null } },
        { "prep.concluida", new[] { "CONCLUÍDA", "COMPLETED", null } },
        { "prep.liberada", new[] { "LIBERADA", "UNLOCKED", null } },
        { "prep.jogarFase", new[] { "JOGAR FASE ", "PLAY STAGE ", null } },
        { "prep.sobrevTitulo", new[] { "SOBREVIVÊNCIA — ARENA DE CERCO", "SURVIVAL — SIEGE ARENA", null } },
        { "prep.frentesPadrao", new[] { "2 Frentes • Cerco Padrão", "2 Fronts • Standard Siege", null } },
        { "prep.frentesCalor", new[] { "2 Frentes • Calor Intenso", "2 Fronts • Intense Heat", null } },
        { "prep.frentesGravidade", new[] { "3 Frentes • Baixa Gravidade", "3 Fronts • Low Gravity", null } },
        { "prep.frentesNevoa", new[] { "3 Frentes • Névoa Tóxica", "3 Fronts • Toxic Fog", null } },
        { "prep.frentesExtremo", new[] { "4 Frentes • Cerco Extremo", "4 Fronts • Extreme Siege", null } },
        { "prep.mapaCerco", new[] { "1. MAPA DE CERCO", "1. SIEGE MAP", null } },
        { "prep.recorde", new[] { "★ RECORDE: ", "★ RECORD: ", null } },
        { "prep.ondas", new[] { " ONDAS", " WAVES", null } },
        { "prep.vitoriaMapa", new[] { "Vitória neste mapa: ", "Victory on this map: ", null } },
        { "prep.defesaEsquadra", new[] { "2. DEFESA E ESQUADRA", "2. DEFENSE AND SQUAD", null } },
        { "prep.trocarComandante", new[] { "◄ TROCAR COMANDANTE ►", "◄ CHANGE COMMANDER ►", null } },
        { "prep.trocarSkinSetas", new[] { "◄ TROCAR SKIN ►", "◄ CHANGE SKIN ►", null } },
        { "prep.esquadraEquipada", new[] { "ESQUADRA EQUIPADA (5 POSIÇÕES)", "EQUIPPED SQUAD (5 SLOTS)", null } },
        { "prep.iniciarSobrev", new[] { "INICIAR SOBREVIVÊNCIA!", "START SURVIVAL!", null } },
        { "bolsa.titulo", new[] { "BOLSA DE EQUIPE", "TEAM INVENTORY", null } },
        { "bolsa.naves", new[] { "1. NAVES / PERSONAGEM", "1. SHIPS / CHARACTER", null } },
        { "bolsa.soldados", new[] { "2. SOLDADOS", "2. SOLDIERS", null } },
        { "bolsa.skinsNave", new[] { "3. SKINS DA NAVE", "3. SHIP SKINS", null } },
        { "bolsa.equipAtivo", new[] { "EQUIPAMENTO ATIVO", "ACTIVE EQUIPMENT", null } },
        { "bolsa.esquadraoAtivo", new[] { "ESQUADRÃO ATIVO", "ACTIVE SQUAD", null } },
        { "bolsa.detalhes", new[] { "DETALHES DO ITEM", "ITEM DETAILS", null } },
        { "bolsa.blindagem", new[] { "BLINDAGEM", "ARMOR", null } },
        { "bolsa.velChao", new[] { "VEL. CHÃO", "GROUND SPD", null } },
        { "bolsa.naveAssalto", new[] { "NAVE DE ASSALTO", "ASSAULT SHIP", null } },
        { "bolsa.poderEspecial", new[] { "Poder especial: ", "Special power: ", null } },
        { "bolsa.skinDestaNave", new[] { ". Skin desta nave: ", ". Skin for this ship: ", null } },
        { "bolsa.padrao", new[] { "Padrão", "Default", null } },
        { "bolsa.tropa", new[] { "TROPA", "TROOP", null } },
        { "bolsa.custa", new[] { "Custa ", "Costs ", null } },
        { "bolsa.custaEnergia", new[] { " de energia e leva ", " energy and takes ", null } },
        { "bolsa.paraConstruir", new[] { "s para construir.", "s to build.", null } },
        { "bolsa.naoAtiraCura", new[] { "Não atira: cura aliados em ", "Does not shoot: heals allies within ", null } },
        { "bolsa.equiparPosicao", new[] { "EQUIPAR NA POSIÇÃO ", "EQUIP IN SLOT ", null } },
        { "bolsa.cura", new[] { "CURA", "HEAL", null } },
        { "bolsa.raioCura", new[] { "RAIO CURA", "HEAL RADIUS", null } },
        { "bolsa.alcance", new[] { "ALCANCE", "RANGE", null } },
        { "bolsa.cosmetico", new[] { "COSMÉTICO  •  ", "COSMETIC  •  ", null } },
        { "bolsa.visualAplicado", new[] { "Visual aplicado à nave equipada (", "Look applied to the equipped ship (", null } },
        { "bolsa.barrasNave", new[] { "). As barras são as da nave.", "). The bars are the ship's.", null } },
        { "bolsa.inventario", new[] { "INVENTÁRIO  [", "INVENTORY  [", null } },
        { "bolsa.vida", new[] { "VIDA", "HEALTH", null } },
        { "bolsa.dano", new[] { "DANO", "DAMAGE", null } },
        { "bolsa.vel", new[] { "VEL", "SPD", null } },
        { "bolsa.soldado", new[] { "SOLDADO", "SOLDIER", null } },
        { "bolsa.skinDe", new[] { "SKIN DE ", "SKIN FOR ", null } },
        { "loja.titulo", new[] { "LOJA GALÁCTICA", "GALACTIC SHOP", null } },
        { "loja.personagem", new[] { "1. PERSONAGEM", "1. CHARACTER", null } },
        { "loja.vitrine", new[] { "VITRINE 3D", "3D SHOWCASE", null } },
        { "loja.naColecao", new[] { "✓ NA COLEÇÃO", "✓ IN COLLECTION", null } },
        { "loja.liberadoTeste", new[] { "✓ LIBERADO (TESTE)", "✓ UNLOCKED (TEST)", null } },
        { "loja.modoTeste", new[] { "MODO TESTE — TUDO LIBERADO", "TEST MODE — EVERYTHING UNLOCKED", null } },
        { "loja.saldo", new[] { "SALDO DISPONÍVEL", "AVAILABLE BALANCE", null } },
        { "loja.produtos", new[] { "PRODUTOS DISPONÍVEIS", "AVAILABLE PRODUCTS", null } },
        { "loja.naColecaoSemCheck", new[] { "NA COLEÇÃO", "IN COLLECTION", null } },
        { "loja.liberadoSemCheck", new[] { "LIBERADO (TESTE)", "UNLOCKED (TEST)", null } },
        { "loja.confirmar", new[] { "CONFIRMAR AQUISIÇÃO", "CONFIRM PURCHASE", null } },
        { "loja.semMoedas", new[] { "MOEDAS INSUFICIENTES", "NOT ENOUGH COINS", null } },
        { "loja.desejaGastar", new[] { "Deseja gastar ", "Spend ", null } },
        { "loja.paraDesbloquear", new[] { " moedas\npara desbloquear \"", " coins\nto unlock \"", null } },
        { "loja.custaItem", new[] { "Este item custa ", "This item costs ", null } },
        { "loja.masPossui", new[] { " moedas,\nmas você possui apenas ", " coins,\nbut you only have ", null } },
        { "loja.simComprar", new[] { "SIM, COMPRAR", "YES, BUY", null } },
        { "tip.energia", new[] { "⚡ Energia:", "⚡ Energy:", null } },
        { "tip.vida", new[] { "♥ Vida:", "♥ Health:", null } },
        { "tip.cura", new[] { "✚ Cura:", "✚ Heal:", null } },
        { "tip.ataque", new[] { "⚔ Ataque:", "⚔ Attack:", null } },
        { "tip.raioCura", new[] { "◎ Raio cura:", "◎ Heal radius:", null } },
        { "tip.alcance", new[] { "◎ Alcance:", "◎ Range:", null } },
        { "tip.velocidade", new[] { "» Velocidade:", "» Speed:", null } },
        { "tip.tempo", new[] { "Tempo: ", "Time: ", null } },
        { "prog.titulo", new[] { "PROGRESSO E RECORDES", "PROGRESS AND RECORDS", null } },
        { "prog.patenteMax", new[] { "Patente máxima alcançada: General Nv. 5!", "Maximum rank reached: General Lv. 5!", null } },
        { "prog.faltam", new[] { "Faltam ", "", null } },
        { "prog.xpPara", new[] { " XP para ", " XP to ", null } },
        { "prog.patentes", new[] { "PATENTES (", "RANKS (", null } },
        { "prog.atual", new[] { "   • ATUAL", "   • CURRENT", null } },
        { "prog.estatisticas", new[] { "ESTATÍSTICAS GERAIS", "GENERAL STATISTICS", null } },
        { "prog.proximas", new[] { "PRÓXIMAS CONQUISTAS", "NEXT ACHIEVEMENTS", null } },
        { "prog.partidas", new[] { "Partidas: ", "Matches: ", null } },
        { "prog.sequencia", new[] { "Sequência: ", "Streak: ", null } },
        { "prog.moedasGanhas", new[] { "Moedas Ganhas: ", "Coins Earned: ", null } },
        { "prog.postosDominados", new[] { "Postos Dominados: ", "Outposts Captured: ", null } },
        { "prog.tropasCriadas", new[] { "Tropas Criadas: ", "Troops Created: ", null } },
        { "prog.curaMedico", new[] { "Cura do Médico: ", "Medic Healing: ", null } },
        { "prog.conquistas", new[] { "Conquistas: ", "Achievements: ", null } },
        { "prog.niveis", new[] { " níveis", " levels", null } },
        { "prog.vitorias", new[] { "Vitórias: ", "Wins: ", null } },
        { "prog.derrotas", new[] { "   •  Derrotas: ", "   •  Losses: ", null } },
        { "prog.livre", new[] { "   •  Livre: ", "   •  Free: ", null } },
        { "prog.maiorSequencia", new[] { "Maior sequência: ", "Best streak: ", null } },
        { "prog.vitoriasMin", new[] { " vitórias", " wins", null } },
        { "prog.recorde", new[] { "Recorde: ", "Record: ", null } },
        { "prog.ondasVitorias", new[] { " ondas  •  Vitórias: ", " waves  •  Wins: ", null } },
        { "prog.saldoAtual", new[] { "Saldo atual: ", "Current balance: ", null } },
        { "prog.postosTotal", new[] { "postos avançados no total", "outposts in total", null } },
        { "prog.poderesUsados", new[] { "Poderes usados: ", "Powers used: ", null } },
        { "prog.basesEvoluidas", new[] { "   •  Bases evoluídas: ", "   •  Bases upgraded: ", null } },
        { "prog.inimigosDerrotados", new[] { "Inimigos derrotados: ", "Enemies defeated: ", null } },
        { "prog.personagens", new[] { "Personagens: ", "Characters: ", null } },
        { "prog.soldados", new[] { "   •  Soldados: ", "   •  Soldiers: ", null } },
        { "prog.skins", new[] { "   •  Skins: ", "   •  Skins: ", null } },
        { "prog.todasFamilias", new[] { "Todas as famílias no nível 5! ★", "All families at level 5! ★", null } },
        { "prog.niveisCompletos", new[] { "NÍVEIS COMPLETOS: ", "LEVELS COMPLETED: ", null } },
        { "conq.todas", new[] { "TODAS", "ALL", null } },
        { "conq.emProgresso", new[] { "EM PROGRESSO", "IN PROGRESS", null } },
        { "conq.concluidas", new[] { "CONCLUÍDAS", "COMPLETED", null } },
        { "conq.nenhumaFamilia", new[] { "Nenhuma família no nível 5 ainda — siga evoluindo!", "No family at level 5 yet — keep progressing!", null } },
        { "conq.noSaldo", new[] { " NO SALDO", " TO BALANCE", null } },
        { "conq.familiaCompleta", new[] { "Família completa: meta final ", "Family complete: final goal ", null } },
        { "conq.meta", new[] { ": meta ", ": goal ", null } },
        { "guia.titulo", new[] { "COMO JOGAR — GUIA TÁTICO", "HOW TO PLAY — TACTICAL GUIDE", null } },
        { "guia.objetivo", new[] { "OBJETIVO", "OBJECTIVE", null } },
        { "guia.objetivoTexto", new[] { "Domine tudo! Capture postos avançados destruindo-os até a vida zerar (eles mudam de dono e geram energia). Destrua a base central inimiga antes que destruam a sua!", "Dominate everything! Capture outposts by destroying them until their health reaches zero (they change owner and generate energy). Destroy the enemy central base before they destroy yours!", null } },
        { "guia.modoLivre", new[] { "MODO LIVRE", "FREE MODE", null } },
        { "guia.descLivre", new[] { "5 mapas, escolha a dificuldade.", "5 maps, choose the difficulty.", null } },
        { "guia.descCampanha", new[] { "10 fases por nível, bioma novo a cada fase, mini-chefe na 5 e chefe final na 10.", "10 stages per level, a new biome each stage, mini-boss on 5 and final boss on 10.", null } },
        { "guia.descSobrev", new[] { "Defenda sua base de ondas e bata recordes.", "Defend your base from waves and beat records.", null } },
        { "guia.voarCombate", new[] { "VOAR & COMBATE", "FLY & COMBAT", null } },
        { "guia.espaco", new[] { "ESPAÇO / A", "SPACE / A", null } },
        { "guia.voarPousar", new[] { "Voar e Pousar (no chão ataca chão/postos, no ar ataca naves).", "Fly and Land (on the ground you attack ground/outposts, in the air you attack ships).", null } },
        { "guia.embarcar", new[] { "Embarcar e Soltar até 5 soldados.", "Pick up and drop up to 5 soldiers.", null } },
        { "guia.tiroTriplo", new[] { "Tiro triplo.", "Triple shot.", null } },
        { "guia.poderPersonagem", new[] { "Poder especial do personagem.", "Character's special power.", null } },
        { "guia.zoom", new[] { "Zoom da câmera (LT aproxima, RT afasta).", "Camera zoom (LT zooms in, RT zooms out).", null } },
        { "guia.evoluirPosto", new[] { "Evoluir posto avançado próximo.", "Upgrade a nearby outpost.", null } },
        { "guia.restauracao", new[] { "RESTAURAÇÃO: cure-se sobre a base central (rápido) ou sobre postos dominados (devagar, cura também os embarcados) — só após 3s sem sofrer dano.", "RESTORATION: heal over your central base (fast) or over captured outposts (slow, also heals embarked troops) — only after 3s without taking damage.", null } },
        { "guia.comando", new[] { "COMANDO DE SOLDADOS", "SOLDIER COMMAND", null } },
        { "guia.trocarCard", new[] { "Trocar card de soldado.", "Switch soldier card.", null } },
        { "guia.criarSoldado", new[] { "Criar soldado (ou clique no card).", "Create soldier (or click the card).", null } },
        { "guia.repetir", new[] { "Repetir última encomenda; segurar R3 cancela (teclado: Backspace).", "Repeat last order; hold R3 to cancel (keyboard: Backspace).", null } },
        { "guia.ordens", new[] { "Ordens: Avançar • Seguir • Defender (teclado: 1/2/3).", "Orders: Advance • Follow • Defend (keyboard: 1/2/3).", null } },
        { "guia.selecionarProximos", new[] { "Selecionar soldados próximos.", "Select nearby soldiers.", null } },
        { "guia.regras", new[] { "REGRAS DE COMBATE", "COMBAT RULES", null } },
        { "guia.regrasTexto", new[] { "• Renasce em 5s na base central se morrer. Comandante inimigo também renasce.\n• Fique atento ao radar (canto inferior esquerdo) e ao alerta de base sob ataque!\n• No Livre e na Campanha, as bases centrais soltam soldadinhos automáticos de tempos em tempos.", "• You respawn in 5s at the central base if you die. The enemy commander also respawns.\n• Watch the radar (bottom-left corner) and the base-under-attack alert!\n• In Free and Campaign, central bases release automatic troopers from time to time.", null } },
        { "guia.menus", new[] { "MENUS & NAVEGAÇÃO", "MENUS & NAVIGATION", null } },
        { "guia.abas", new[] { "Trocar abas do topo; na Bolsa/Loja/Conquistas, [Y] ou [Q/E] troca a categoria/filtro.", "Switch top tabs; in Inventory/Shop/Achievements, [Y] or [Q/E] switches category/filter.", null } },
        { "guia.analogico", new[] { "D-pad / Analógico", "D-pad / Stick", null } },
        { "guia.navegar", new[] { "Navegar (WASD/setas no PC), [A/Enter] Confirmar, [B/ESC] Voltar.", "Navigate (WASD/arrows on PC), [A/Enter] Confirm, [B/ESC] Back.", null } },
        { "guia.pausaOnda", new[] { "Pausa na batalha; na Sobrevivência, [View / Enter] inicia a onda já.", "Pause in battle; in Survival, [View / Enter] starts the wave now.", null } },
        { "hud.proximaOnda", new[] { "PRÓXIMA ONDA ", "NEXT WAVE ", null } },
        { "hud.onda", new[] { "ONDA ", "WAVE ", null } },
        { "hud.inimigos", new[] { " inimigos", " enemies", null } },
        { "hud.ondasInimigas", new[] { "Ondas Inimigas", "Enemy Waves", null } },
        { "hud.comandanteInimigo", new[] { "Comandante Inimigo", "Enemy Commander", null } },
        { "hud.baseCentralInimiga", new[] { "Base central inimiga", "Enemy central base", null } },
        { "hud.embarcadas", new[] { "EMBARCADAS ", "EMBARKED ", null } },
        { "hud.vel", new[] { "% vel.)", "% speed)", null } },
        { "hud.preparoOnda", new[] { "PREPARO — ONDA ", "PREPARATION — WAVE ", null } },
        { "hud.em", new[] { " em ", " in ", null } },
        { "hud.iniciarJa", new[] { "[View] iniciar já", "[View] start now", null } },
        { "hud.iniciarJaPc", new[] { "[Enter] iniciar já", "[Enter] start now", null } },
        { "hud.energiaOnda", new[] { " energia da onda ", " wave energy ", null } },
        { "hud.embarcar", new[] { "[RB] embarcar", "[RB] embark", null } },
        { "hud.embarcarPc", new[] { "[F] embarcar", "[F] embark", null } },
        { "hud.pausa", new[] { "PAUSA", "PAUSE", null } },
        { "hud.criar", new[] { "[D-Pad ↑] Criar", "[D-Pad ↑] Create", null } },
        { "hud.criarPc", new[] { "[Z] Criar", "[Z] Create", null } },
        { "hud.tecla", new[] { "[Tecla ", "[Key ", null } },
        { "hud.ordemLinha", new[] { "[D-Pad ↓] ordem · [D-Pad ↑] criar · [RB] embarcar/soltar · [R3] repetir", "[D-Pad ↓] order · [D-Pad ↑] create · [RB] embark/drop · [R3] repeat", null } },
        { "hud.ordemLinhaPc", new[] { "[1/2/3] ordem · [Z] criar · [F] embarcar/soltar · [V] repetir", "[1/2/3] order · [Z] create · [F] embark/drop · [V] repeat", null } },
        { "hud.poder1", new[] { "PODER 1", "POWER 1", null } },
        { "hud.poder2", new[] { "PODER 2", "POWER 2", null } },
        { "hud.tiroTriplo", new[] { "TIRO TRIPLO", "TRIPLE SHOT", null } },
        { "hud.especial", new[] { "ESPECIAL", "SPECIAL", null } },
        { "hud.construcao", new[] { "CONSTRUÇÃO", "CONSTRUCTION", null } },
        { "hud.prontosFila", new[] { "Prontos: ", "Ready: ", null } },
        { "ordem.avancar", new[] { "AVANÇAR", "ADVANCE", null } },
        { "ordem.seguir", new[] { "SEGUIR", "FOLLOW", null } },
        { "ordem.defender", new[] { "DEFENDER", "DEFEND", null } },
        { "hud.voceCaiu", new[] { "VOCÊ CAIU!", "YOU ARE DOWN!", null } },
        { "hud.renascendo", new[] { "Renascendo na sua base central...", "Respawning at your central base...", null } },
        { "hud.baseCentral", new[] { "BASE CENTRAL", "CENTRAL BASE", null } },
        { "hud.postoAvancado", new[] { "POSTO AVANÇADO", "OUTPOST", null } },
        { "hud.sobAtaque", new[] { " SOB ATAQUE · ", " UNDER ATTACK · ", null } },
        { "hud.dica", new[] { "DICA · ", "TIP · ", null } },
        { "hud.dicaCarregamento", new[] { "DICA: ", "TIP: ", null } },
        { "pausa.titulo", new[] { "JOGO PAUSADO", "GAME PAUSED", null } },
        { "pausa.controles", new[] { "CONTROLES XBOX E TECLADO", "XBOX AND KEYBOARD CONTROLS", null } },
        { "pausa.mover", new[] { "Mover Líder", "Move Leader", null } },
        { "pausa.analogicoEsq", new[] { "Analógico Esquerdo / [WASD]", "Left Stick / [WASD]", null } },
        { "pausa.mirar", new[] { "Mirar e Atirar", "Aim and Shoot", null } },
        { "pausa.mirarTecla", new[] { "2º Analógico / Mouse + Botão Esq.", "Right Stick / Mouse + Left Button", null } },
        { "pausa.voarPousar", new[] { "Voar / Pousar", "Fly / Land", null } },
        { "pausa.voarTecla", new[] { "[A] / [ESPAÇO] (voando só acerta naves)", "[A] / [SPACE] (flying only hits ships)", null } },
        { "pausa.tiroTriplo", new[] { "Tiro Triplo (Poder 1)", "Triple Shot (Power 1)", null } },
        { "pausa.especialLider", new[] { "Especial do Líder (Poder 2)", "Leader Special (Power 2)", null } },
        { "pausa.atirarParado", new[] { "Atirar Parado (Mira)", "Shoot While Still (Aim)", null } },
        { "pausa.zoom", new[] { "Zoom da Câmera", "Camera Zoom", null } },
        { "pausa.zoomTecla", new[] { "[LT] Aproxima · [RT] Afasta / [Scroll]", "[LT] Zoom in · [RT] Zoom out / [Scroll]", null } },
        { "pausa.selecionarTropas", new[] { "Selecionar Tropas", "Select Troops", null } },
        { "pausa.embarcarSoltar", new[] { "Embarcar / Soltar", "Embark / Drop", null } },
        { "pausa.embarcarTecla", new[] { "[RB] / [F] (até 5 soldados)", "[RB] / [F] (up to 5 soldiers)", null } },
        { "pausa.escolherSoldado", new[] { "Escolher Soldado", "Choose Soldier", null } },
        { "pausa.criarSoldado", new[] { "Criar Soldado", "Create Soldier", null } },
        { "pausa.repetirCancelar", new[] { "Repetir / Cancelar", "Repeat / Cancel", null } },
        { "pausa.repetirTecla", new[] { "[R3] Toque/Segurar / [V] / [Backspace]", "[R3] Tap/Hold / [V] / [Backspace]", null } },
        { "pausa.ordens", new[] { "Ordens (Avançar/Seguir/Def.)", "Orders (Advance/Follow/Def.)", null } },
        { "pausa.evoluirBase", new[] { "Evoluir Base", "Upgrade Base", null } },
        { "pausa.sobrevPronto", new[] { "Sobrevivência (Pronto)", "Survival (Ready)", null } },
        { "pausa.sobrevTecla", new[] { "[View] Inicia onda / [Enter]", "[View] Start wave / [Enter]", null } },
        { "pausa.pausaContinuar", new[] { "Pausa / Continuar", "Pause / Resume", null } },
        { "pausa.pausaTecla", new[] { "[Start/ESC] pausa · [B/ESC] continua", "[Start/ESC] pause · [B/ESC] resume", null } },
        { "pausa.combateMov", new[] { "COMBATE & MOVIMENTAÇÃO", "COMBAT & MOVEMENT", null } },
        { "pausa.gestao", new[] { "GESTÃO DE TROPAS & SISTEMA", "TROOP MANAGEMENT & SYSTEM", null } },
        { "pausa.continuar", new[] { "CONTINUAR", "RESUME", null } },
        { "pausa.sairLobby", new[] { "SAIR PARA O LOBBY", "EXIT TO LOBBY", null } },
        { "pausa.salvaAuto", new[] { "O jogo salva automaticamente", "The game saves automatically", null } },
        { "fim.vitoria", new[] { "★ VITÓRIA! ★", "★ VICTORY! ★", null } },
        { "fim.derrota", new[] { "DERROTA", "DEFEAT", null } },
        { "fim.missaoConcluida", new[] { "MISSÃO CONCLUÍDA", "MISSION COMPLETE", null } },
        { "fim.missaoNao", new[] { "MISSÃO NÃO CONCLUÍDA", "MISSION FAILED", null } },
        { "fim.recompensa", new[] { "RECOMPENSA DA PARTIDA", "MATCH REWARD", null } },
        { "fim.moedasGanhas", new[] { "MOEDAS GANHAS: +", "COINS EARNED: +", null } },
        { "fim.saldoTotal", new[] { "SALDO TOTAL: ", "TOTAL BALANCE: ", null } },
        { "fim.estatisticas", new[] { "ESTATÍSTICAS DE COMBATE", "COMBAT STATISTICS", null } },
        { "fim.proximaFase", new[] { "PRÓXIMA FASE ►", "NEXT STAGE ►", null } },
        { "fim.voltarLobby", new[] { "VOLTAR AO LOBBY", "BACK TO LOBBY", null } },
        { "fim.progressoSalvo", new[] { "Progresso Salvo", "Progress Saved", null } },
        { "fim.postosTotal", new[] { "Postos Avançados Dominados (total): ", "Outposts Captured (total): ", null } },
        { "carga.voltando", new[] { "VOLTANDO AO LOBBY", "RETURNING TO LOBBY", null } },
        { "carga.carregando", new[] { "CARREGANDO A PARTIDA", "LOADING MATCH", null } },
        { "carga.preparandoPartida", new[] { "Preparando a partida...", "Preparing the match...", null } },
        { "carga.limpando", new[] { "Limpando a arena...", "Clearing the arena...", null } },
        { "carga.preparandoMapa", new[] { "Preparando o mapa...", "Preparing the map...", null } },
        { "carga.defensores", new[] { "Chamando os defensores...", "Calling the defenders...", null } },
        { "carga.comandantes", new[] { "Posicionando os comandantes...", "Positioning the commanders...", null } },
        { "carga.pronto", new[] { "Pronto!", "Ready!", null } },
        { "carga.preparando", new[] { "Preparando ", "Preparing ", null } },
        { "carga.ajustandoBases", new[] { "Ajustando as bases no relevo...", "Adjusting bases to the terrain...", null } },
        { "carga.espalhando", new[] { "Espalhando os modelos do mapa...", "Scattering map models...", null } },
        { "carga.modelosProntos", new[] { "Modelos do mapa prontos!", "Map models ready!", null } },
        { "carga.encerrando", new[] { "Encerrando a partida...", "Ending the match...", null } },
        { "carga.voltandoLobby", new[] { "Voltando ao lobby", "Returning to lobby", null } },
        { "carga.recolhendo", new[] { "Recolhendo as tropas...", "Gathering the troops...", null } },
        { "carga.desmontando", new[] { "Desmontando o mapa...", "Dismantling the map...", null } },
        { "carga.ceu", new[] { "Restaurando o céu do hangar...", "Restoring the hangar sky...", null } },
        { "carga.preparandoLobby", new[] { "Preparando o lobby...", "Preparing the lobby...", null } },
        { "carga.modoCampanhaFase", new[] { "Modo Campanha — Fase ", "Campaign Mode — Stage ", null } },
        { "carga.miniChefe", new[] { " (Mini-Chefe)", " (Mini-Boss)", null } },
        { "carga.chefeFinal", new[] { " (Chefe Final)", " (Final Boss)", null } },
        { "carga.modoSobrevMapa", new[] { "Modo Sobrevivência — Mapa ", "Survival Mode — Map ", null } },
        { "carga.modoLivreMapa", new[] { "Modo Livre — Mapa ", "Free Mode — Map ", null } },
        { "gm.campanhaFase", new[] { "CAMPANHA (", "CAMPAIGN (", null } },
        { "gm.fase", new[] { " — FASE ", " — STAGE ", null } },
        { "gm.preparoOnda", new[] { "PREPARO ONDA ", "WAVE PREPARATION ", null } },
        { "gm.posicione", new[] { "s) — POSICIONE SEUS SOLDADOS!", "s) — POSITION YOUR SOLDIERS!", null } },
        { "gm.sobrevMapa", new[] { "SOBREVIVÊNCIA (Mapa ", "SURVIVAL (Map ", null } },
        { "gm.onda", new[] { " — ONDA ", " — WAVE ", null } },
        { "gm.inimigos", new[] { " (Inimigos: ", " (Enemies: ", null } },
        { "gm.livreMapa", new[] { "LIVRE — Mapa ", "FREE — Map ", null } },
        { "gm.miniChefeTag", new[] { " [MINI-CHEFE]", " [MINI-BOSS]", null } },
        { "gm.chefeFinalTag", new[] { " [CHEFE FINAL]", " [FINAL BOSS]", null } },
        { "gm.ondaConcluida", new[] { "ONDA CONCLUÍDA!\nVocê resistiu a todas as ", "WAVE COMPLETE!\nYou survived all ", null } },
        { "gm.ondasRecorde", new[] { " ondas!", " waves!", null } },
        { "gm.ondasVencidas", new[] { "   •  Ondas vencidas: ", "   •  Waves won: ", null } },
        { "gm.recordeOndas", new[] { "\nRecorde de ondas: ", "\nWave record: ", null } },
        { "gm.recompensaMini", new[] { "\nRECOMPENSA DO MINI-CHEFE: Skin Imperial da Vanguarda Estelar desbloqueada!", "\nMINI-BOSS REWARD: Imperial skin for the Stellar Vanguard unlocked!", null } },
        { "gm.recompensaChefe", new[] { "\nRECOMPENSA DO CHEFE FINAL: Tropa exclusiva Corredor Mutante desbloqueada!", "\nFINAL BOSS REWARD: Exclusive Mutant Runner troop unlocked!", null } },
        { "gm.nivelDesbloqueado", new[] { "\nNÍVEL DESBLOQUEADO: Modo ", "\nLEVEL UNLOCKED: ", null } },
        { "gm.agoraLiberado", new[] { " agora está liberado!", " mode is now unlocked!", null } },
        { "gm.proximaLiberada", new[] { "\nPróxima fase liberada: ", "\nNext stage unlocked: ", null } },
        { "gm.proximaFase", new[] { "\nPróxima fase: ", "\nNext stage: ", null } },
        { "gm.jaLiberada40", new[] { " (já liberada; repetir paga 40%)", " (already unlocked; replay pays 40%)", null } },
        { "gm.fechouNivel", new[] { "\nVocê fechou este nível da Campanha!", "\nYou completed this Campaign level!", null } },
        { "gm.nivelConcluido40", new[] { "\nNível já concluído (repetir paga 40%).", "\nLevel already completed (replay pays 40%).", null } },
        { "gm.postosTotal", new[] { "\nPostos avançados dominados (total): ", "\nOutposts captured (total): ", null } },
        { "gm.vitoria", new[] { "VITÓRIA!", "VICTORY!", null } },
        { "gm.resistiuOnda", new[] { "   •  Resistiu até a onda ", "   •  Survived until wave ", null } },
        { "gm.chefeReforcado", new[] { "\nChefe reforçado: domine os postos, evolua sua base e só então ataque a central.", "\nReinforced boss: capture the outposts, upgrade your base, and only then attack the central base.", null } },
        { "gm.domineAntes", new[] { "\nDomine os postos avançados antes de atacar a base central.", "\nCapture the outposts before attacking the central base.", null } },
        { "gm.baseDestruida", new[] { "BASE DESTRUÍDA! Você resistiu até a Onda ", "BASE DESTROYED! You survived until Wave ", null } },
        { "gm.de", new[] { " de ", " of ", null } },
        { "gm.derrotaBase", new[] { "DERROTA! Sua Base Central caiu.", "DEFEAT! Your Central Base has fallen.", null } },
        { "dica.carga0", new[] { "Domine os postos avançados: destrua um até a vida zerar e ele muda de dono, rendendo energia e soldados para você.", "Capture the outposts: destroy one until its health reaches zero and it changes owner, yielding energy and soldiers for you.", null } },
        { "dica.carga1", new[] { "No controle, [D-pad ←→] troca o card do soldado e [D-pad ↑] cria o soldado selecionado.", "On the controller, [D-pad ←→] switches the soldier card and [D-pad ↑] creates the selected soldier.", null } },
        { "dica.carga2", new[] { "[D-pad ↓] alterna a ordem das tropas: Avançar, Seguir ou Defender. O nome da ordem aparece no HUD.", "[D-pad ↓] cycles the troop order: Advance, Follow or Defend. The order name appears on the HUD.", null } },
        { "dica.carga3", new[] { "[A] voa e pousa: voando você atira em naves; pousado, atira no chão e nos postos avançados.", "[A] flies and lands: flying you shoot ships; landed, you shoot the ground and outposts.", null } },
        { "dica.carga4", new[] { "[RB] pega um soldado por toque (até 5 embarcados) e solta todos de uma vez. Embarque na base central.", "[RB] picks up one soldier per tap (up to 5 embarked) and drops them all at once. Embark at the central base.", null } },
        { "dica.carga5", new[] { "[B] é o tiro triplo e [Y] é o poder especial do seu personagem. Guarde o especial para a base inimiga.", "[B] is the triple shot and [Y] is your character's special power. Save the special for the enemy base.", null } },
        { "dica.carga6", new[] { "Perto de um posto avançado seu, [L3] evolui a base: ela rende mais energia e fica mais forte.", "Near one of your outposts, [L3] upgrades the base: it yields more energy and gets stronger.", null } },
        { "dica.carga7", new[] { "Zoom da câmera: [LT] aproxima e [RT] afasta. [Start] pausa a partida e [B] continua.", "Camera zoom: [LT] zooms in and [RT] zooms out. [Start] pauses the match and [B] resumes.", null } },
        { "dica.carga8", new[] { "Na Sobrevivência, [View] inicia a onda já, sem esperar a contagem terminar.", "In Survival, [View] starts the wave now, without waiting for the countdown.", null } },
        { "dica.carga9", new[] { "Se você morrer, renasce na sua base após 5 segundos. Cure-se voando sobre a sua base central.", "If you die, you respawn at your base after 5 seconds. Heal by flying over your central base.", null } },
        { "dica.carga10", new[] { "Fique de olho no radar: a seta vermelha na borda da tela aponta para a sua base sob ataque.", "Watch the radar: the red arrow at the screen edge points to your base under attack.", null } },
        { "dica.carga11", new[] { "[LB] seleciona os soldados perto de você, para dar ordens só para eles.", "[LB] selects the soldiers near you, to give orders only to them.", null } },
        { "dica.carga12", new[] { "[R3] repete a última encomenda de soldado; segurar [R3] cancela a última da fila e devolve a energia.", "[R3] repeats the last soldier order; holding [R3] cancels the last in queue and refunds the energy.", null } },
        { "dica.carga13", new[] { "Sua base central solta soldadinhos automáticos que marcham para os postos avançados. Cure-se sobre um posto avançado seu, sem apanhar por 3 segundos.", "Your central base releases automatic troopers that march to the outposts. Heal over one of your outposts by taking no damage for 3 seconds.", null } },
        { "dica.cargaPc0", new[] { "No teclado, [TAB] ou o scroll troca o card do soldado e [Z] (ou [4]–[8]) cria o soldado selecionado.", "On the keyboard, [TAB] or scroll switches the soldier card and [Z] (or [4]–[8]) creates the selected soldier.", null } },
        { "dica.cargaPc1", new[] { "As teclas [1], [2] e [3] dão as ordens das tropas: Avançar, Seguir ou Defender. O nome da ordem aparece no HUD.", "Keys [1], [2] and [3] give troop orders: Advance, Follow or Defend. The order name appears on the HUD.", null } },
        { "dica.cargaPc2", new[] { "[ESPAÇO] voa e pousa: voando você atira em naves; pousado, atira no chão e nos postos avançados.", "[SPACE] flies and lands: flying you shoot ships; landed, you shoot the ground and outposts.", null } },
        { "dica.cargaPc3", new[] { "[F] pega um soldado por toque (até 5 embarcados) e solta todos de uma vez. Embarque na base central.", "[F] picks up one soldier per tap (up to 5 embarked) and drops them all at once. Embark at the central base.", null } },
        { "dica.cargaPc4", new[] { "[R] é o tiro triplo e [T] é o poder especial do seu personagem. Guarde o especial para a base inimiga.", "[R] is the triple shot and [T] is your character's special power. Save the special for the enemy base.", null } },
        { "dica.cargaPc5", new[] { "Perto de um posto avançado seu, [E] evolui a base: ela rende mais energia e fica mais forte.", "Near one of your outposts, [E] upgrades the base: it yields more energy and gets stronger.", null } },
        { "dica.cargaPc6", new[] { "Zoom da câmera: o scroll aproxima e afasta. [ESC] pausa e continua a partida.", "Camera zoom: scroll zooms in and out. [ESC] pauses and resumes the match.", null } },
        { "dica.cargaPc7", new[] { "Na Sobrevivência, [Enter] inicia a onda já, sem esperar a contagem terminar.", "In Survival, [Enter] starts the wave now, without waiting for the countdown.", null } },
        { "dica.cargaPc8", new[] { "[Q] seleciona os soldados próximos de você, para dar ordens só para eles.", "[Q] selects the soldiers near you, to give orders only to them.", null } },
        { "dica.cargaPc9", new[] { "[V] repete a última encomenda de soldado; [Backspace] cancela a última da fila e devolve a energia.", "[V] repeats the last soldier order; [Backspace] cancels the last in queue and refunds the energy.", null } },
        { "dica.ctx0", new[] { "[A] pousa: no chão você atira no chão e nos Postos Avançados. [A] de novo voa.", "[A] lands: on the ground you shoot the ground and Outposts. [A] again to fly.", null } },
        { "dica.ctx1", new[] { "[ESPAÇO] pousa: no chão você atira no chão e nos Postos Avançados. [ESPAÇO] de novo voa.", "[SPACE] lands: on the ground you shoot the ground and Outposts. [SPACE] again to fly.", null } },
        { "dica.ctx2", new[] { "[D-pad ↑] cria o soldado do card aceso. Ele fica pronto na sua base central.", "[D-pad ↑] creates the soldier on the lit card. It readies at your central base.", null } },
        { "dica.ctx3", new[] { "[Z] cria o soldado do card aceso (ou clique no card). Ele fica pronto na base central.", "[Z] creates the soldier on the lit card (or click the card). It readies at the central base.", null } },
        { "dica.ctx4", new[] { "[RB] embarca um soldado pronto por toque (até 5): voe até a base central. No campo, solta todos.", "[RB] embarks one ready soldier per tap (up to 5): fly to the central base. In the field, it drops them all.", null } },
        { "dica.ctx5", new[] { "[F] embarca um soldado pronto por toque (até 5): voe até a base central. No campo, solta todos.", "[F] embarks one ready soldier per tap (up to 5): fly to the central base. In the field, it drops them all.", null } },
        { "dica.ctx6", new[] { "Domine o Posto Avançado: pouse com [A] e atire até a vida zerar. Ele rende energia para você.", "Capture the Outpost: land with [A] and shoot until its health reaches zero. It yields energy for you.", null } },
        { "dica.ctx7", new[] { "Domine o Posto Avançado: pouse com [ESPAÇO] e atire até a vida zerar. Ele rende energia para você.", "Capture the Outpost: land with [SPACE] and shoot until its health reaches zero. It yields energy for you.", null } },
        { "dica.ctx8", new[] { "[B] tiro triplo · [Y] poder especial. Guarde o especial para grupos e bases.", "[B] triple shot · [Y] special power. Save the special for groups and bases.", null } },
        { "dica.ctx9", new[] { "[R] tiro triplo · [T] poder especial. Guarde o especial para grupos e bases.", "[R] triple shot · [T] special power. Save the special for groups and bases.", null } },
        { "dica.ctx10", new[] { "[D-pad ↓] muda a ordem das tropas: Avançar, Seguir ou Defender.", "[D-pad ↓] changes the troop order: Advance, Follow or Defend.", null } },
        { "dica.ctx11", new[] { "[1] [2] [3] dão a ordem das tropas: Avançar, Seguir ou Defender.", "[1] [2] [3] give the troop order: Advance, Follow or Defend.", null } },
        { "dica.ctx12", new[] { "a base central", "the central base", null } },
        { "dica.ctx13", new[] { "o Posto Avançado", "the Outpost", null } },
        { "dica.ctx14", new[] { "[L3] evolui ", "[L3] upgrades ", null } },
        { "dica.ctx15", new[] { "[E] evolui ", "[E] upgrades ", null } },
        { "dica.ctx16", new[] { " por ", " for ", null } },
        { "dica.ctx17", new[] { " de energia: rende mais e fica mais forte.", " energy: yields more and gets stronger.", null } },
        { "conq.titulo0", new[] { "Derrotar Bases", "Base Destroyer", null } },
        { "conq.desc0", new[] { "Derrote {0} bases (postos neutros/inimigos + central)", "Destroy {0} bases (neutral/enemy outposts + central)", null } },
        { "conq.titulo1", new[] { "Vitórias", "Victories", null } },
        { "conq.desc1", new[] { "Vença {0} partidas", "Win {0} matches", null } },
        { "conq.titulo2", new[] { "Sequência de Vitórias", "Win Streak", null } },
        { "conq.desc2", new[] { "Vença {0} partidas seguidas", "Win {0} matches in a row", null } },
        { "conq.titulo3", new[] { "Dono do Campo (Livre)", "Master of the Field (Free)", null } },
        { "conq.desc3", new[] { "Vença {0} partidas no modo Livre", "Win {0} matches in Free mode", null } },
        { "conq.titulo4", new[] { "Campanha: Fases Vencidas", "Campaign: Stages Won", null } },
        { "conq.desc4", new[] { "Vença {0} fases da Campanha (vale repetir)", "Win {0} Campaign stages (replays count)", null } },
        { "conq.titulo5", new[] { "Campanha: Exploração", "Campaign: Exploration", null } },
        { "conq.desc5", new[] { "Complete {0} fases distintas da Campanha (de 30)", "Complete {0} distinct Campaign stages (of 30)", null } },
        { "conq.titulo6", new[] { "Sobrevivência: Recorde de Onda", "Survival: Wave Record", null } },
        { "conq.desc6", new[] { "Chegue à onda {0} no modo Sobrevivência", "Reach wave {0} in Survival mode", null } },
        { "conq.titulo7", new[] { "Sobrevivência: Vitórias", "Survival: Victories", null } },
        { "conq.desc7", new[] { "Vença a Sobrevivência {0} vez(es) (todas as ondas)", "Win Survival {0} time(s) (all waves)", null } },
        { "conq.titulo8", new[] { "Postos Neutros Derrotados", "Neutral Outposts Destroyed", null } },
        { "conq.desc8", new[] { "Derrote {0} postos avançados neutros", "Destroy {0} neutral outposts", null } },
        { "conq.titulo9", new[] { "Postos Inimigos Retomados", "Enemy Outposts Retaken", null } },
        { "conq.desc9", new[] { "Retome {0} postos avançados do inimigo", "Retake {0} enemy outposts", null } },
        { "conq.titulo10", new[] { "Bases Centrais Derrotadas", "Central Bases Destroyed", null } },
        { "conq.desc10", new[] { "Derrube {0} base(s) central(is) inimiga(s)", "Destroy {0} enemy central base(s)", null } },
        { "conq.titulo11", new[] { "Exército em Marcha", "Army on the March", null } },
        { "conq.desc11", new[] { "Crie {0} tropas na base central", "Create {0} troops at the central base", null } },
        { "conq.titulo12", new[] { "Caçador", "Hunter", null } },
        { "conq.desc12", new[] { "Derrote {0} tropas inimigas", "Defeat {0} enemy troops", null } },
        { "conq.titulo13", new[] { "Guardas Neutros Derrotados", "Neutral Guards Defeated", null } },
        { "conq.desc13", new[] { "Derrote {0} guardas de postos neutros", "Defeat {0} neutral outpost guards", null } },
        { "conq.titulo14", new[] { "Derrubar a Nave Inimiga", "Shoot Down the Enemy Ship", null } },
        { "conq.desc14", new[] { "Derrube a nave inimiga {0} vez(es)", "Shoot down the enemy ship {0} time(s)", null } },
        { "conq.titulo15", new[] { "Poder Total", "Total Power", null } },
        { "conq.desc15", new[] { "Use os poderes da nave {0} vezes", "Use ship powers {0} times", null } },
        { "conq.titulo16", new[] { "Anjo da Guarda", "Guardian Angel", null } },
        { "conq.desc16", new[] { "Cure {0} de vida com o Caminhão Médico", "Heal {0} health with the Medic Truck", null } },
        { "conq.titulo17", new[] { "Fortaleza", "Fortress", null } },
        { "conq.desc17", new[] { "Evolua bases {0} vezes", "Upgrade bases {0} times", null } },
        { "conq.titulo18", new[] { "Magnata", "Tycoon", null } },
        { "conq.desc18", new[] { "Ganhe {0} moedas no total (prêmios de partida)", "Earn {0} coins in total (match rewards)", null } },
        { "conq.titulo19", new[] { "Colecionador", "Collector", null } },
        { "conq.desc19", new[] { "Tenha {0} naves/personagens (compra real)", "Own {0} ships/characters (real purchase)", null } },
        { "toast.conquista", new[] { "CONQUISTA: ", "ACHIEVEMENT: ", null } },
        { "toast.conquistas", new[] { "CONQUISTAS: ", "ACHIEVEMENTS: ", null } },
        { "toast.niveisDesbloqueados", new[] { " níveis desbloqueados  (+", " levels unlocked  (+", null } },
        { "toast.moedasSaldo", new[] { " moedas no saldo)", " coins to balance)", null } },
        { "toast.liberou", new[] { " — liberou ", " — unlocked ", null } },
        { "toast.novaPatente", new[] { "NOVA PATENTE: ", "NEW RANK: ", null } },
        { "patente.recruta", new[] { "Recruta", "Recruit", null } },
        { "patente.veterano", new[] { "Veterano", "Veteran", null } },
        { "patente.elite", new[] { "Elite", "Elite", null } },
        { "patente.tenente", new[] { "Tenente", "Lieutenant", null } },
        { "patente.capitao", new[] { "Capitão", "Captain", null } },
        { "patente.general", new[] { "General", "General", null } },
        { "catalogo.0", new[] { "Vanguarda Estelar", "Stellar Vanguard", null } },
        { "catalogo.1", new[] { "Caça Estelar", "Star Fighter", null } },
        { "catalogo.2", new[] { "Turbo + Cura Média", "Turbo + Medium Heal", null } },
        { "catalogo.3", new[] { "Nave Batedora ET", "Alien Scout Ship", null } },
        { "catalogo.4", new[] { "Super Velocidade + Cura", "Super Speed + Heal", null } },
        { "catalogo.5", new[] { "Mutante Alado Zumbi", "Winged Zombie Mutant", null } },
        { "catalogo.6", new[] { "Zumbi", "Zombie", null } },
        { "catalogo.7", new[] { "Nuvem Tóxica + Cura Horda", "Toxic Cloud + Horde Heal", null } },
        { "catalogo.8", new[] { "Comandante Grey", "Commander Grey", null } },
        { "catalogo.9", new[] { "Sobrecarga + Cura", "Overload + Heal", null } },
        { "catalogo.10", new[] { "Colosso Infectado", "Infected Colossus", null } },
        { "catalogo.11", new[] { "Veneno Mortal + Regeneração", "Deadly Poison + Regeneration", null } },
        { "catalogo.12", new[] { "Interceptor Ciborgue", "Cyborg Interceptor", null } },
        { "catalogo.13", new[] { "Mecha", "Mecha", null } },
        { "catalogo.14", new[] { "Propulsão Máxima + Reparo", "Maximum Propulsion + Repair", null } },
        { "catalogo.15", new[] { "Rainha Enxame", "Swarm Queen", null } },
        { "catalogo.16", new[] { "Esporos Ácidos + Cura Massiva", "Acid Spores + Massive Heal", null } },
        { "catalogo.17", new[] { "Arconte Plasmático", "Plasma Archon", null } },
        { "catalogo.18", new[] { "Fúria de Plasma + Escudo", "Plasma Fury + Shield", null } },
        { "catalogo.19", new[] { "Titã Mecânico X-9", "Mechanical Titan X-9", null } },
        { "catalogo.20", new[] { "Blindagem Pesada + Reparo", "Heavy Armor + Repair", null } },
        { "catalogo.21", new[] { "Imperador Galáctico", "Galactic Emperor", null } },
        { "catalogo.22", new[] { "Supremo", "Supreme", null } },
        { "catalogo.23", new[] { "Poder Supremo Completo", "Full Supreme Power", null } },
        { "catalogo.24", new[] { "Carmesim", "Crimson", null } },
        { "catalogo.25", new[] { "Neon", "Neon", null } },
        { "catalogo.26", new[] { "Imperial", "Imperial", null } },
        { "catalogo.27", new[] { "Soldado Recruta", "Recruit Soldier", null } },
        { "catalogo.28", new[] { "Soldado", "Soldier", null } },
        { "catalogo.29", new[] { "Atirador Preciso", "Precision Shooter", null } },
        { "catalogo.30", new[] { "Atirador", "Shooter", null } },
        { "catalogo.31", new[] { "Tanque Blindado", "Armored Tank", null } },
        { "catalogo.32", new[] { "Tanque", "Tank", null } },
        { "catalogo.33", new[] { "Artilharia Pesada", "Heavy Artillery", null } },
        { "catalogo.34", new[] { "Artilharia", "Artillery", null } },
        { "catalogo.35", new[] { "Colosso de Cerco", "Siege Colossus", null } },
        { "catalogo.36", new[] { "Colosso", "Colossus", null } },
        { "catalogo.37", new[] { "Corredor Mutante (Exclusivo)", "Mutant Runner (Exclusive)", null } },
        { "catalogo.38", new[] { "Corredor", "Runner", null } },
        { "catalogo.39", new[] { "Sniper Alienígena", "Alien Sniper", null } },
        { "catalogo.40", new[] { "Sniper ET", "Alien Sniper", null } },
        { "catalogo.41", new[] { "Walker de Plasma", "Plasma Walker", null } },
        { "catalogo.42", new[] { "Walker", "Walker", null } },
        { "catalogo.43", new[] { "Canhão Orbital", "Orbital Cannon", null } },
        { "catalogo.44", new[] { "Orbital", "Orbital", null } },
        { "catalogo.45", new[] { "Titã Destruidor", "Destroyer Titan", null } },
        { "catalogo.46", new[] { "Titã", "Titan", null } },
        { "catalogo.47", new[] { "Rover Blindado", "Armored Rover", null } },
        { "catalogo.48", new[] { "Rover", "Rover", null } },
        { "catalogo.49", new[] { "Caminhão Médico", "Medic Truck", null } },
        { "catalogo.50", new[] { "Médico", "Medic", null } },
        { "catalogo.51", new[] { "Suporte", "Support", null } },
        { "catalogo.52", new[] { "ET", "Alien", null } },
        { "maiusc.VANGUARDA ESTELAR", new[] { "VANGUARDA ESTELAR", "STELLAR VANGUARD", null } },
        { "maiusc.SOLDADO RECRUTA", new[] { "SOLDADO RECRUTA", "RECRUIT SOLDIER", null } },
        { "maiusc.CAMINHÃO MÉDICO", new[] { "CAMINHÃO MÉDICO", "MEDIC TRUCK", null } },
        { "maiusc.AVANÇADO", new[] { "AVANÇADO", "ADVANCED", null } },
        { "conq.descPre0", new[] { "Derrote ", "Destroy ", null } },
        { "conq.descSuf0", new[] { " bases (postos neutros/inimigos + central)", " bases (neutral/enemy outposts + central)", null } },
        { "conq.descPre1", new[] { "Vença ", "Win ", null } },
        { "conq.descSuf1", new[] { " partidas", " matches", null } },
        { "conq.descSuf2", new[] { " partidas seguidas", " matches in a row", null } },
        { "conq.descSuf3", new[] { " partidas no modo Livre", " matches in Free mode", null } },
        { "conq.descSuf4", new[] { " fases da Campanha (vale repetir)", " Campaign stages (replays count)", null } },
        { "conq.descPre5", new[] { "Complete ", "Complete ", null } },
        { "conq.descSuf5", new[] { " fases distintas da Campanha (de 30)", " distinct Campaign stages (of 30)", null } },
        { "conq.descPre6", new[] { "Chegue à onda ", "Reach wave ", null } },
        { "conq.descSuf6", new[] { " no modo Sobrevivência", " in Survival mode", null } },
        { "conq.descPre7", new[] { "Vença a Sobrevivência ", "Win Survival ", null } },
        { "conq.descSuf7", new[] { " vez(es) (todas as ondas)", " time(s) (all waves)", null } },
        { "conq.descSuf8", new[] { " postos avançados neutros", " neutral outposts", null } },
        { "conq.descPre9", new[] { "Retome ", "Retake ", null } },
        { "conq.descSuf9", new[] { " postos avançados do inimigo", " enemy outposts", null } },
        { "conq.descPre10", new[] { "Derrube ", "Destroy ", null } },
        { "conq.descSuf10", new[] { " base(s) central(is) inimiga(s)", " enemy central base(s)", null } },
        { "conq.descPre11", new[] { "Crie ", "Create ", null } },
        { "conq.descSuf11", new[] { " tropas na base central", " troops at the central base", null } },
        { "conq.descSuf12", new[] { " tropas inimigas", " enemy troops", null } },
        { "conq.descSuf13", new[] { " guardas de postos neutros", " neutral outpost guards", null } },
        { "conq.descPre14", new[] { "Derrube a nave inimiga ", "Shoot down the enemy ship ", null } },
        { "conq.descSuf14", new[] { " vez(es)", " time(s)", null } },
        { "conq.descPre15", new[] { "Use os poderes da nave ", "Use ship powers ", null } },
        { "conq.descSuf15", new[] { " vezes", " times", null } },
        { "conq.descPre16", new[] { "Cure ", "Heal ", null } },
        { "conq.descSuf16", new[] { " de vida com o Caminhão Médico", " health with the Medic Truck", null } },
        { "conq.descPre17", new[] { "Evolua bases ", "Upgrade bases ", null } },
        { "conq.descPre18", new[] { "Ganhe ", "Earn ", null } },
        { "conq.descSuf18", new[] { " moedas no total (prêmios de partida)", " coins in total (match rewards)", null } },
        { "conq.descPre19", new[] { "Tenha ", "Own ", null } },
        { "conq.descSuf19", new[] { " naves/personagens (compra real)", " ships/characters (real purchase)", null } },
        { "conq.niveisProximo", new[] { " níveis • próximo Nv. ", " levels • next Lv. ", null } },
        { "conq.concluidaCheck", new[] { "✓ CONCLUÍDA", "✓ COMPLETED", null } },
        { "prog.xpMais", new[] { " XP, +", " XP, +", null } },
        { "geral.moedasCap", new[] { " Moedas", " Coins", null } },
        { "modo.campanhaMin", new[] { "Campanha", "Campaign", null } },
        { "modo.sobrevMin", new[] { "Sobrevivência", "Survival", null } },
        { "modo.livreMin", new[] { "Livre", "Free", null } },
        { "hud.radar", new[] { "RADAR: Você(Ciano) | Bases | Tropas", "RADAR: You(Cyan) | Bases | Troops", null } },
        { "bolsa.alcanceEsp", new[] { "Alcance ", "Range ", null } },
        { "bolsa.velEsp", new[] { "   •  VEL  ", "   •  SPD  ", null } },
        { "prep.posicaoSo", new[] { "POSIÇÃO", "SLOT", null } },
        { "prep.modoFacilSo", new[] { "MODO FÁCIL", "EASY MODE", null } },
        { "prep.modoNormalSo", new[] { "MODO NORMAL", "NORMAL MODE", null } },
        { "prep.modoAvancadoSo", new[] { "MODO AVANÇADO", "ADVANCED MODE", null } },
        { "prep.vitoriaMais", new[] { "Vitória: +", "Victory: +", null } },
        { "titulo.pressioneA", new[] { "Pressione [A] para iniciar", "Press [A] to start", null } },
        { "titulo.pressioneEnter", new[] { "Pressione [Enter] para iniciar", "Press [Enter] to start", null } },
        { "prep.frentesMaiusc", new[] { "FRENTES", "FRONTS", null } },
        { "prep.cercoPadraoMaiusc", new[] { "CERCO PADRÃO", "STANDARD SIEGE", null } },
        { "prep.calorMaiusc", new[] { "CALOR INTENSO", "INTENSE HEAT", null } },
        { "prep.gravidadeMaiusc", new[] { "BAIXA GRAVIDADE", "LOW GRAVITY", null } },
        { "prep.nevoaMaiusc", new[] { "NÉVOA TÓXICA", "TOXIC FOG", null } },
        { "prep.cercoExtremoMaiusc", new[] { "CERCO EXTREMO", "EXTREME SIEGE", null } },
        { "conq.familiasNv", new[] { "/20 famílias no Nv. 5)", "/20 families at Lv. 5)", null } },
        { "opcoes.secaoIdioma", new[] { "IDIOMA / LANGUAGE", "IDIOMA / LANGUAGE", null } },
        // Disparos por personagem (23/12): nomes do tiro/Poder 1/
        // Poder 2 do catalogo; o resumo composto da Bolsa
        // ("tiro | Poder 1 | Poder 2") traduz por fragmentos.
        { "disparo.0.tiro", new[] { "Pulso Duplo Paralelo", "Twin Parallel Pulse", null } },
        { "disparo.0.poder1", new[] { "Leque Estelar", "Stellar Fan", null } },
        { "disparo.0.poder2", new[] { "Turbo, Cura e Escudo Curto", "Turbo, Heal and Short Shield", null } },
        { "disparo.1.tiro", new[] { "Agulha ET Perseguidora", "Homing Alien Needle", null } },
        { "disparo.1.poder1", new[] { "Enxame Guiado", "Guided Swarm", null } },
        { "disparo.1.poder2", new[] { "Super Velocidade e Cura", "Super Speed and Heal", null } },
        { "disparo.2.tiro", new[] { "Cuspe Tóxico em Área", "Toxic Area Spit", null } },
        { "disparo.2.poder1", new[] { "Cuspes em Nuvem", "Spit Cloud", null } },
        { "disparo.2.poder2", new[] { "Nuvem Tóxica e Cura da Horda", "Toxic Cloud and Horde Heal", null } },
        { "disparo.3.tiro", new[] { "Raio Psiônico Perfurante", "Piercing Psionic Beam", null } },
        { "disparo.3.poder1", new[] { "Lanças Mentais", "Mind Lances", null } },
        { "disparo.3.poder2", new[] { "Sobrecarga Radial e Cura", "Radial Overload and Heal", null } },
        { "disparo.4.tiro", new[] { "Bola Infectada Pesada", "Heavy Infected Ball", null } },
        { "disparo.4.poder1", new[] { "Arremesso Infectado", "Infected Throw", null } },
        { "disparo.4.poder2", new[] { "Veneno Mortal e Regeneração", "Deadly Poison and Regeneration", null } },
        { "disparo.5.tiro", new[] { "Rajada Ciborgue", "Cyborg Burst", null } },
        { "disparo.5.poder1", new[] { "Rajada Concentrada", "Concentrated Burst", null } },
        { "disparo.5.poder2", new[] { "Propulsão Máxima, Reparo e Tiro Traseiro", "Maximum Propulsion, Repair and Rear Shot", null } },
        { "disparo.6.tiro", new[] { "Esporo Ondulante Fragmentável", "Wavy Fragmenting Spore", null } },
        { "disparo.6.poder1", new[] { "Chuva de Esporos", "Spore Rain", null } },
        { "disparo.6.poder2", new[] { "Esporos Ácidos e Cura Massiva", "Acid Spores and Massive Heal", null } },
        { "disparo.7.tiro", new[] { "Arco de Plasma em Cadeia", "Chain Plasma Arc", null } },
        { "disparo.7.poder1", new[] { "Tempestade em Cadeia", "Chain Storm", null } },
        { "disparo.7.poder2", new[] { "Fúria de Plasma, Escudo e Cadeia", "Plasma Fury, Shield and Chain", null } },
        { "disparo.8.tiro", new[] { "Canhão de Trilho X-9", "X-9 Rail Cannon", null } },
        { "disparo.8.poder1", new[] { "Tiro de Cerco", "Siege Shot", null } },
        { "disparo.8.poder2", new[] { "Blindagem Pesada e Reparo", "Heavy Armor and Repair", null } },
        { "disparo.9.tiro", new[] { "Lança Imperial Perseguidora", "Homing Imperial Lance", null } },
        { "disparo.9.poder1", new[] { "Decreto Imperial", "Imperial Decree", null } },
    };
}
