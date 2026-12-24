using System;
using System.Collections.Generic;
using UnityEngine;

// Idioma do Orbit Dominion (lote 23/12, espanhol liberado em
// 24/12): Português (Brasil), English e Español nas Opções que
// já existem (sem tela/modo novo), escolha salva em PlayerPrefs
// na chave "Orbit_Opcao_Idioma" (0 pt-BR, 1 en, 2 es; nenhuma
// chave antiga muda; save de progresso intacto).
//
// Como funciona: tabela central chave -> { pt-BR, en, es }, com
// as 3 colunas preenchidas. O seletor das Opções desenha um
// segmento por idioma até QuantidadeDisponivel, então o
// Español entrou só subindo esse número para 3.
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
//   "INICIAR", placa de carregamento, emblemas): fora do pt-BR
//   (English/Español) o código pula as peças pintadas
//   VOLTAR/SELECIONAR/emblema do fim e usa o fallback escrito
//   por código (VOLVER/SELECCIONAR em espanhol); a arte da
//   tela inicial continua com "INICIAR" pintado até existir
//   arte en/es.
// - siglas de 2 letras dos cards (iniciais do nomeCurto pt-BR).
// - textos do Inspector ([Header]/[Tooltip]) e logs do Console.
// - qualquer frase futura sem entrada na tabela (sai em pt-BR).
public enum IdiomaOrbitTipo
{
    PortuguesBrasil = 0,
    English = 1,
    Espanol = 2
}

public static class IdiomaOrbit
{
    // Idiomas oferecidos nas Opções: pt-BR, English e Español
    // (um segmento para cada um no seletor).
    public const int QuantidadeDisponivel = 3;

    private const string ChaveSave = "Orbit_Opcao_Idioma";

    private static bool carregado = false;
    private static IdiomaOrbitTipo atual =
        IdiomaOrbitTipo.PortuguesBrasil;

    public static IdiomaOrbitTipo Atual
    {
        get { GarantirCarregado(); return atual; }
    }

    public static bool EhEspanol =>
        Atual == IdiomaOrbitTipo.Espanol;

    // Fora do pt-BR a escrita pintada nas artes (VOLTAR,
    // SELECIONAR, emblema do fim) não serve: o HUD pula essas
    // peças e escreve por código no idioma atual.
    public static bool EhNaoPortugues =>
        Atual != IdiomaOrbitTipo.PortuguesBrasil;

    // Nome legado usado pelo HUDXbox nessas 3 checagens de arte
    // pintada: vale para English E Español (não é "só inglês").
    // Renomear p/ EhNaoPortugues quando o HUD for mexido.
    public static bool EhIngles => EhNaoPortugues;

    // Sufixo da arte pintada do idioma atual ("" pt-BR, "_EN",
    // "_ES"), p/ placa de carregamento e botão da tela inicial
    // tentarem a arte do idioma e caírem p/ a pt-BR sem ela.
    public static string SufixoArte =>
        Atual == IdiomaOrbitTipo.English ? "_EN"
        : Atual == IdiomaOrbitTipo.Espanol ? "_ES" : "";

    public static void GarantirCarregado()
    {
        if (carregado) return;
        carregado = true;
        int salvo = PlayerPrefs.GetInt(ChaveSave, 0);
        // Save antigo/corrompido (fora de 0..2): cai para pt-BR
        // sem apagar a chave.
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

    // Tabela central: chave -> { pt-BR, en, es }.
    // pt-BR é o texto EXATO como está escrito hoje no código.
    private static readonly Dictionary<string, string[]> Tabela =
        new Dictionary<string, string[]>
    {
        { "opcoes.titulo", new[] { "OPÇÕES — CONFIGURAÇÕES", "OPTIONS — SETTINGS","OPCIONES — AJUSTES" } },
        { "opcoes.audio", new[] { "ÁUDIO", "AUDIO","AUDIO" } },
        { "opcoes.video", new[] { "VÍDEO & GRÁFICOS", "VIDEO & GRAPHICS","VIDEO Y GRÁFICOS" } },
        { "opcoes.acessibilidade", new[] { "ACESSIBILIDADE & CONFORTO", "ACCESSIBILITY & COMFORT","ACCESIBILIDAD Y COMODIDAD" } },
        { "opcoes.idioma", new[] { "Idioma / Language", "Language / Idioma","Idioma / Language" } },
        { "opcoes.musica", new[] { "Volume da música", "Music volume","Volumen de la música" } },
        { "opcoes.efeitos", new[] { "Volume dos efeitos", "Effects volume","Volumen de efectos" } },
        { "opcoes.qualidade", new[] { "Qualidade gráfica", "Graphics quality","Calidad gráfica" } },
        { "opcoes.tremida", new[] { "Reduzir tremida da câmera", "Reduce camera shake","Reducir vibración de cámara" } },
        { "opcoes.claroes", new[] { "Reduzir clarões", "Reduce flashes","Reducir destellos" } },
        { "opcoes.textoMaior", new[] { "Texto maior", "Larger text","Texto más grande" } },
        { "opcoes.contraste", new[] { "Alto contraste", "High contrast","Alto contraste" } },
        { "qualidade.baixa", new[] { "Baixa", "Low","Baja" } },
        { "qualidade.media", new[] { "Média", "Medium","Media" } },
        { "qualidade.alta", new[] { "Alta", "High","Alta" } },
        { "geral.ligado", new[] { "LIGADO", "ON","ACTIVADO" } },
        { "geral.desligado", new[] { "DESLIGADO", "OFF","DESACTIVADO" } },
        { "geral.voltar", new[] { "VOLTAR", "BACK","VOLVER" } },
        { "geral.selecionar", new[] { "SELECIONAR", "SELECT","SELECCIONAR" } },
        { "geral.sim", new[] { "SIM", "YES","SÍ" } },
        { "geral.nao", new[] { "NÃO", "NO","NO" } },
        { "geral.fechar", new[] { "Fechar", "Close","Cerrar" } },
        { "geral.moedas", new[] { "moedas", "coins","monedas" } },
        { "geral.moedasMaiusc", new[] { "MOEDAS", "COINS","MONEDAS" } },
        { "geral.energia", new[] { "ENERGIA", "ENERGY","ENERGÍA" } },
        { "geral.energiaMin", new[] { "energia", "energy","energía" } },
        { "geral.nivelAbrev", new[] { "Nv.", "Lv.","Nv." } },
        { "geral.pronto", new[] { "PRONTO", "READY","LISTO" } },
        { "geral.pronta", new[] { "PRONTA", "READY","LISTA" } },
        { "geral.prontos", new[] { "PRONTOS", "READY","LISTOS" } },
        { "geral.equipado", new[] { "EQUIPADO", "EQUIPPED","EQUIPADO" } },
        { "geral.equipar", new[] { "EQUIPAR", "EQUIP","EQUIPAR" } },
        { "geral.comprar", new[] { "COMPRAR", "BUY","COMPRAR" } },
        { "geral.jogar", new[] { "JOGAR", "PLAY","JUGAR" } },
        { "geral.iniciar", new[] { "INICIAR", "START","INICIAR" } },
        { "aba.inicio", new[] { "INÍCIO", "HOME","INICIO" } },
        { "aba.bolsa", new[] { "BOLSA", "INVENTORY","INVENTARIO" } },
        { "aba.loja", new[] { "LOJA", "SHOP","TIENDA" } },
        { "aba.progresso", new[] { "PROGRESSO", "PROGRESS","PROGRESO" } },
        { "aba.conquistas", new[] { "CONQUISTAS", "ACHIEVEMENTS","LOGROS" } },
        { "aba.opcoes", new[] { "OPÇÕES", "OPTIONS","OPCIONES" } },
        { "aba.comoJogar", new[] { "COMO JOGAR", "HOW TO PLAY","CÓMO JUGAR" } },
        { "titulo.sub", new[] { "ETs  &  MUTANTES", "ALIENS  &  MUTANTS","ALIENÍGENAS  &  MUTANTES" } },
        { "titulo.slogan", new[] { "Ação • Estratégia em Tempo Real • Conquista de Bases", "Action • Real-Time Strategy • Base Conquest","Acción • Estrategia en Tiempo Real • Conquista de Bases" } },
        { "titulo.iniciarJogo", new[] { "INICIAR JOGO", "START GAME","INICIAR JUEGO" } },
        { "titulo.pressione", new[] { "Pressione [A] ou [ENTER] para iniciar", "Press [A] or [ENTER] to start","Pulsa [A] o [ENTER] para empezar" } },
        { "lobby.statusLider", new[] { "STATUS DO LÍDER ATIVO", "ACTIVE LEADER STATUS","ESTADO DEL LÍDER ACTIVO" } },
        { "lobby.skin", new[] { "Skin: ", "Skin: ","Skin: " } },
        { "lobby.classe", new[] { "Classe: ", "Class: ","Clase: " } },
        { "lobby.velocidade", new[] { "VELOCIDADE", "SPEED","VELOCIDAD" } },
        { "lobby.escudo", new[] { "ESCUDO", "SHIELD","ESCUDO" } },
        { "lobby.potencia", new[] { "POTÊNCIA", "POWER","POTENCIA" } },
        { "lobby.inicial", new[] { "Inicial", "Starter","Inicial" } },
        { "modos.titulo", new[] { "MODOS DE JOGO", "GAME MODES","MODOS DE JUEGO" } },
        { "modo.livre", new[] { "LIVRE", "FREE","LIBRE" } },
        { "modo.livreSub", new[] { "BATALHA PERSONALIZADA", "CUSTOM BATTLE","BATALLA PERSONALIZADA" } },
        { "modo.livreDesc", new[] { "5 mapas diferentes, escolha a dificuldade e ganhe recompensa em moedas.", "5 different maps, choose the difficulty and earn coin rewards.","5 mapas diferentes, elige la dificultad y gana recompensas en monedas." } },
        { "modo.campanha", new[] { "CAMPANHA", "CAMPAIGN","CAMPAÑA" } },
        { "modo.campanhaSub", new[] { "MODO HISTÓRIA", "STORY MODE","MODO HISTORIA" } },
        { "modo.campanhaDesc", new[] { "Fácil, Normal e Avançado: 10 fases por nível, mini-chefe na 5 e chefe na 10.", "Easy, Normal and Advanced: 10 stages per level, mini-boss on 5 and boss on 10.","Fácil, Normal y Avanzado: 10 fases por nivel, minijefe en la 5 y jefe en la 10." } },
        { "modo.sobrevivencia", new[] { "SOBREVIVÊNCIA", "SURVIVAL","SUPERVIVENCIA" } },
        { "modo.sobrevSub", new[] { "DEFESA DE BASE", "BASE DEFENSE","DEFENSA DE BASE" } },
        { "modo.sobrevDesc", new[] { "Prepare-se antes de cada onda em 5 mapas de cerco e bata o seu recorde.", "Prepare before each wave on 5 siege maps and beat your record.","Prepárate antes de cada oleada en 5 mapas de asedio y supera tu récord." } },
        { "modo.dificuldade", new[] { "Dificuldade:  ", "Difficulty:  ","Dificultad:  " } },
        { "dif.facil", new[] { "FÁCIL", "EASY","FÁCIL" } },
        { "dif.normal", new[] { "NORMAL", "NORMAL","NORMAL" } },
        { "dif.dificil", new[] { "DIFÍCIL", "HARD","DIFÍCIL" } },
        { "dif.facilMin", new[] { "Fácil", "Easy","Fácil" } },
        { "dif.avancado", new[] { "Avançado", "Advanced","Avanzado" } },
        { "dif.dificilMin", new[] { "Difícil", "Hard","Difícil" } },
        { "mapa.planicie", new[] { "Planície", "Plains","Llanura" } },
        { "mapa.deserto", new[] { "Deserto", "Desert","Desierto" } },
        { "mapa.baseLunar", new[] { "Base Lunar", "Moon Base","Base Lunar" } },
        { "mapa.pantano", new[] { "Pântano", "Swamp","Pantano" } },
        { "mapa.cratera", new[] { "Cratera", "Crater","Cráter" } },
        { "mapa.planicieMaiusc", new[] { "PLANÍCIE", "PLAINS","LLANURA" } },
        { "mapa.desertoMaiusc", new[] { "DESERTO", "DESERT","DESIERTO" } },
        { "mapa.baseLunarMaiusc", new[] { "BASE LUNAR", "MOON BASE","BASE LUNAR" } },
        { "mapa.pantanoMaiusc", new[] { "PÂNTANO", "SWAMP","PANTANO" } },
        { "mapa.crateraMaiusc", new[] { "CRATERA", "CRATER","CRÁTER" } },
        { "mapa.nome1", new[] { "Mapa 1: Planície", "Map 1: Plains","Mapa 1: Llanura" } },
        { "mapa.nome2", new[] { "Mapa 2: Deserto", "Map 2: Desert","Mapa 2: Desierto" } },
        { "mapa.nome3", new[] { "Mapa 3: Base Lunar", "Map 3: Moon Base","Mapa 3: Base Lunar" } },
        { "mapa.nome4", new[] { "Mapa 4: Pântano", "Map 4: Swamp","Mapa 4: Pantano" } },
        { "mapa.nome5", new[] { "Mapa 5: Cratera", "Map 5: Crater","Mapa 5: Cráter" } },
        { "mapa.palavra", new[] { "Mapa", "Map","Mapa" } },
        { "mapa.cenario", new[] { "CENÁRIO: ", "MAP: ","ESCENARIO: " } },
        { "mapa.arenaCerco", new[] { "ARENA DE CERCO: ", "SIEGE ARENA: ","ARENA DE ASEDIO: " } },
        { "prep.livreTitulo", new[] { "MODO LIVRE — CONFIGURAR PARTIDA", "FREE MODE — MATCH SETUP","MODO LIBRE — CONFIGURAR PARTIDA" } },
        { "prep.selecaoMapa", new[] { "1. SELEÇÃO DE MAPA", "1. MAP SELECTION","1. SELECCIÓN DE MAPA" } },
        { "prep.dificuldade", new[] { "DIFICULDADE", "DIFFICULTY","DIFICULTAD" } },
        { "prep.recompensa", new[] { "Recompensa: +", "Reward: +","Recompensa: +" } },
        { "prep.recompensaMaiusc", new[] { "RECOMPENSA: ", "REWARD: ","RECOMPENSA: " } },
        { "prep.personagemSkin", new[] { "2. PERSONAGEM E SKIN", "2. CHARACTER AND SKIN","2. PERSONAJE Y SKIN" } },
        { "prep.trocarPersonagem", new[] { "TROCAR PERSONAGEM", "CHANGE CHARACTER","CAMBIAR PERSONAJE" } },
        { "prep.trocarSkin", new[] { "TROCAR SKIN", "CHANGE SKIN","CAMBIAR SKIN" } },
        { "prep.esquadra", new[] { "≫ ESQUADRA DE COMBATE", "≫ COMBAT SQUAD","≫ ESCUADRÓN DE COMBATE" } },
        { "prep.posicao", new[] { "POSIÇÃO ", "SLOT ","POSICIÓN " } },
        { "prep.iniciarLivre", new[] { "INICIAR MODO LIVRE!", "START FREE MODE!","¡INICIAR MODO LIBRE!" } },
        { "prep.escolhaSoldado", new[] { "ESCOLHA O SOLDADO PARA A POSIÇÃO ", "CHOOSE THE SOLDIER FOR SLOT ","ELIGE EL SOLDADO PARA LA POSICIÓN " } },
        { "raridade.comum", new[] { "COMUM", "COMMON","COMÚN" } },
        { "raridade.rara", new[] { "RARA", "RARE","RARA" } },
        { "raridade.epica", new[] { "ÉPICA", "EPIC","ÉPICA" } },
        { "raridade.lendaria", new[] { "LENDÁRIA", "LEGENDARY","LEGENDARIA" } },
        { "raridade.raro", new[] { "RARO", "RARE","RARO" } },
        { "raridade.epico", new[] { "ÉPICO", "EPIC","ÉPICO" } },
        { "raridade.lendario", new[] { "LENDÁRIO", "LEGENDARY","LEGENDARIO" } },
        { "raridade.mitico", new[] { "MÍTICO", "MYTHIC","MÍTICO" } },
        { "prep.campanhaTitulo", new[] { "CAMPANHA — SELEÇÃO DE FASE", "CAMPAIGN — STAGE SELECT","CAMPAÑA — SELECCIÓN DE FASE" } },
        { "prep.modoFacil", new[] { "1. MODO FÁCIL", "1. EASY MODE","1. MODO FÁCIL" } },
        { "prep.modoNormal", new[] { "2. MODO NORMAL", "2. NORMAL MODE","2. MODO NORMAL" } },
        { "prep.modoAvancado", new[] { "3. MODO AVANÇADO", "3. ADVANCED MODE","3. MODO AVANZADO" } },
        { "prep.bloqueado", new[] { "[BLOQUEADO]", "[LOCKED]","[BLOQUEADO]" } },
        { "prep.bloqueada", new[] { "BLOQUEADA", "LOCKED","BLOQUEADA" } },
        { "prep.liberarNormal", new[] { "Complete a Fase 10 do Modo Fácil para liberar o Modo Normal!", "Complete Stage 10 of Easy Mode to unlock Normal Mode!","¡Completa la Fase 10 del Modo Fácil para desbloquear el Modo Normal!" } },
        { "prep.liberarAvancado", new[] { "Complete a Fase 10 do Modo Normal para liberar o Modo Avançado!", "Complete Stage 10 of Normal Mode to unlock Advanced Mode!","¡Completa la Fase 10 del Modo Normal para desbloquear el Modo Avanzado!" } },
        { "prep.todosLiberados", new[] { "Todos os níveis da Campanha estão desbloqueados! Fase 5 = Mini-Chefe | Fase 10 = Chefe Final.", "All Campaign levels are unlocked! Stage 5 = Mini-Boss | Stage 10 = Final Boss.","¡Todos los niveles de la Campaña están desbloqueados! Fase 5 = Minijefe | Fase 10 = Jefe Final." } },
        { "prep.nivelConcluido", new[] { "Nível concluído! O ", "Level complete! ","¡Nivel completado! El " } },
        { "prep.jaLiberado", new[] { " já está liberado — troque na aba acima", " is now unlocked — switch in the tab above"," ya está desbloqueado — cambia en la pestaña de arriba" } },
        { "prep.fase", new[] { "FASE ", "STAGE ","FASE " } },
        { "prep.repetir", new[] { "Repetir: +", "Replay: +","Repetir: +" } },
        { "prep.miniChefe", new[] { "MINI-CHEFE", "MINI-BOSS","MINIJEFE" } },
        { "prep.chefeFinal", new[] { "CHEFE FINAL", "FINAL BOSS","JEFE FINAL" } },
        { "prep.concluida", new[] { "CONCLUÍDA", "COMPLETED","COMPLETADA" } },
        { "prep.liberada", new[] { "LIBERADA", "UNLOCKED","DESBLOQUEADA" } },
        { "prep.jogarFase", new[] { "JOGAR FASE ", "PLAY STAGE ","JUGAR FASE " } },
        { "prep.sobrevTitulo", new[] { "SOBREVIVÊNCIA — ARENA DE CERCO", "SURVIVAL — SIEGE ARENA","SUPERVIVENCIA — ARENA DE ASEDIO" } },
        { "prep.frentesPadrao", new[] { "2 Frentes • Cerco Padrão", "2 Fronts • Standard Siege","2 Frentes • Asedio Estándar" } },
        { "prep.frentesCalor", new[] { "2 Frentes • Calor Intenso", "2 Fronts • Intense Heat","2 Frentes • Calor Intenso" } },
        { "prep.frentesGravidade", new[] { "3 Frentes • Baixa Gravidade", "3 Fronts • Low Gravity","3 Frentes • Baja Gravedad" } },
        { "prep.frentesNevoa", new[] { "3 Frentes • Névoa Tóxica", "3 Fronts • Toxic Fog","3 Frentes • Niebla Tóxica" } },
        { "prep.frentesExtremo", new[] { "4 Frentes • Cerco Extremo", "4 Fronts • Extreme Siege","4 Frentes • Asedio Extremo" } },
        { "prep.mapaCerco", new[] { "1. MAPA DE CERCO", "1. SIEGE MAP","1. MAPA DE ASEDIO" } },
        { "prep.recorde", new[] { "★ RECORDE: ", "★ RECORD: ","★ RÉCORD: " } },
        { "prep.ondas", new[] { " ONDAS", " WAVES"," OLEADAS" } },
        { "prep.vitoriaMapa", new[] { "Vitória neste mapa: ", "Victory on this map: ","Victoria en este mapa: " } },
        { "prep.defesaEsquadra", new[] { "2. DEFESA E ESQUADRA", "2. DEFENSE AND SQUAD","2. DEFENSA Y ESCUADRÓN" } },
        { "prep.trocarComandante", new[] { "◄ TROCAR COMANDANTE ►", "◄ CHANGE COMMANDER ►","◄ CAMBIAR COMANDANTE ►" } },
        { "prep.trocarSkinSetas", new[] { "◄ TROCAR SKIN ►", "◄ CHANGE SKIN ►","◄ CAMBIAR SKIN ►" } },
        { "prep.esquadraEquipada", new[] { "ESQUADRA EQUIPADA (5 POSIÇÕES)", "EQUIPPED SQUAD (5 SLOTS)","ESCUADRÓN EQUIPADO (5 POSICIONES)" } },
        { "prep.iniciarSobrev", new[] { "INICIAR SOBREVIVÊNCIA!", "START SURVIVAL!","¡INICIAR SUPERVIVENCIA!" } },
        { "bolsa.titulo", new[] { "BOLSA DE EQUIPE", "TEAM INVENTORY","INVENTARIO DEL EQUIPO" } },
        { "bolsa.naves", new[] { "1. NAVES / PERSONAGEM", "1. SHIPS / CHARACTER","1. NAVES / PERSONAJE" } },
        { "bolsa.soldados", new[] { "2. SOLDADOS", "2. SOLDIERS","2. SOLDADOS" } },
        { "bolsa.skinsNave", new[] { "3. SKINS DA NAVE", "3. SHIP SKINS","3. SKINS DE LA NAVE" } },
        { "bolsa.equipAtivo", new[] { "EQUIPAMENTO ATIVO", "ACTIVE EQUIPMENT","EQUIPO ACTIVO" } },
        { "bolsa.esquadraoAtivo", new[] { "ESQUADRÃO ATIVO", "ACTIVE SQUAD","ESCUADRÓN ACTIVO" } },
        { "bolsa.detalhes", new[] { "DETALHES DO ITEM", "ITEM DETAILS","DETALLES DEL OBJETO" } },
        { "bolsa.blindagem", new[] { "BLINDAGEM", "ARMOR","BLINDAJE" } },
        { "bolsa.velChao", new[] { "VEL. CHÃO", "GROUND SPD","VEL. SUELO" } },
        { "bolsa.naveAssalto", new[] { "NAVE DE ASSALTO", "ASSAULT SHIP","NAVE DE ASALTO" } },
        { "bolsa.poderEspecial", new[] { "Poder especial: ", "Special power: ","Poder especial: " } },
        { "bolsa.skinDestaNave", new[] { ". Skin desta nave: ", ". Skin for this ship: ",". Skin de esta nave: " } },
        { "bolsa.padrao", new[] { "Padrão", "Default","Predeterminada" } },
        { "bolsa.tropa", new[] { "TROPA", "TROOP","TROPA" } },
        { "bolsa.custa", new[] { "Custa ", "Costs ","Cuesta " } },
        { "bolsa.custaEnergia", new[] { " de energia e leva ", " energy and takes "," de energía y tarda " } },
        { "bolsa.paraConstruir", new[] { "s para construir.", "s to build.","s en construirse." } },
        { "bolsa.naoAtiraCura", new[] { "Não atira: cura aliados em ", "Does not shoot: heals allies within ","No dispara: cura aliados en " } },
        { "bolsa.equiparPosicao", new[] { "EQUIPAR NA POSIÇÃO ", "EQUIP IN SLOT ","EQUIPAR EN LA POSICIÓN " } },
        { "bolsa.cura", new[] { "CURA", "HEAL","CURA" } },
        { "bolsa.raioCura", new[] { "RAIO CURA", "HEAL RADIUS","RADIO CURA" } },
        { "bolsa.alcance", new[] { "ALCANCE", "RANGE","ALCANCE" } },
        { "bolsa.cosmetico", new[] { "COSMÉTICO  •  ", "COSMETIC  •  ","COSMÉTICO  •  " } },
        { "bolsa.visualAplicado", new[] { "Visual aplicado à nave equipada (", "Look applied to the equipped ship (","Aspecto aplicado a la nave equipada (" } },
        { "bolsa.barrasNave", new[] { "). As barras são as da nave.", "). The bars are the ship's.","). Las barras son las de la nave." } },
        { "bolsa.inventario", new[] { "INVENTÁRIO  [", "INVENTORY  [","INVENTARIO  [" } },
        { "bolsa.vida", new[] { "VIDA", "HEALTH","VIDA" } },
        { "bolsa.dano", new[] { "DANO", "DAMAGE","DAÑO" } },
        { "bolsa.vel", new[] { "VEL", "SPD","VEL" } },
        { "bolsa.soldado", new[] { "SOLDADO", "SOLDIER","SOLDADO" } },
        { "bolsa.skinDe", new[] { "SKIN DE ", "SKIN FOR ","SKIN DE " } },
        { "loja.titulo", new[] { "LOJA GALÁCTICA", "GALACTIC SHOP","TIENDA GALÁCTICA" } },
        { "loja.personagem", new[] { "1. PERSONAGEM", "1. CHARACTER","1. PERSONAJE" } },
        { "loja.vitrine", new[] { "VITRINE 3D", "3D SHOWCASE","VITRINA 3D" } },
        { "loja.naColecao", new[] { "✓ NA COLEÇÃO", "✓ IN COLLECTION","✓ EN LA COLECCIÓN" } },
        { "loja.liberadoTeste", new[] { "✓ LIBERADO (TESTE)", "✓ UNLOCKED (TEST)","✓ DESBLOQUEADO (PRUEBA)" } },
        { "loja.modoTeste", new[] { "MODO TESTE — TUDO LIBERADO", "TEST MODE — EVERYTHING UNLOCKED","MODO PRUEBA — TODO DESBLOQUEADO" } },
        { "loja.saldo", new[] { "SALDO DISPONÍVEL", "AVAILABLE BALANCE","SALDO DISPONIBLE" } },
        { "loja.produtos", new[] { "PRODUTOS DISPONÍVEIS", "AVAILABLE PRODUCTS","PRODUCTOS DISPONIBLES" } },
        { "loja.naColecaoSemCheck", new[] { "NA COLEÇÃO", "IN COLLECTION","EN LA COLECCIÓN" } },
        { "loja.liberadoSemCheck", new[] { "LIBERADO (TESTE)", "UNLOCKED (TEST)","DESBLOQUEADO (PRUEBA)" } },
        { "loja.confirmar", new[] { "CONFIRMAR AQUISIÇÃO", "CONFIRM PURCHASE","CONFIRMAR COMPRA" } },
        { "loja.semMoedas", new[] { "MOEDAS INSUFICIENTES", "NOT ENOUGH COINS","MONEDAS INSUFICIENTES" } },
        { "loja.desejaGastar", new[] { "Deseja gastar ", "Spend ","¿Gastar " } },
        { "loja.paraDesbloquear", new[] { " moedas\npara desbloquear \"", " coins\nto unlock \""," monedas\npara desbloquear \"" } },
        { "loja.custaItem", new[] { "Este item custa ", "This item costs ","Este objeto cuesta " } },
        { "loja.masPossui", new[] { " moedas,\nmas você possui apenas ", " coins,\nbut you only have "," monedas,\npero solo tienes " } },
        { "loja.simComprar", new[] { "SIM, COMPRAR", "YES, BUY","SÍ, COMPRAR" } },
        { "tip.energia", new[] { "⚡ Energia:", "⚡ Energy:","⚡ Energía:" } },
        { "tip.vida", new[] { "♥ Vida:", "♥ Health:","♥ Vida:" } },
        { "tip.cura", new[] { "✚ Cura:", "✚ Heal:","✚ Cura:" } },
        { "tip.ataque", new[] { "⚔ Ataque:", "⚔ Attack:","⚔ Ataque:" } },
        { "tip.raioCura", new[] { "◎ Raio cura:", "◎ Heal radius:","◎ Radio cura:" } },
        { "tip.alcance", new[] { "◎ Alcance:", "◎ Range:","◎ Alcance:" } },
        { "tip.velocidade", new[] { "» Velocidade:", "» Speed:","» Velocidad:" } },
        { "tip.gera", new[] { "⚡ Gera:", "⚡ Generates:","⚡ Genera:" } },
        { "tip.fixa", new[] { "Fixa", "Fixed","Fija" } },
        { "bolsa.energiaS", new[] { "ENERGIA/S", "ENERGY/S","ENERGÍA/S" } },
        { "bolsa.estruturaTorre", new[] { "Estrutura fixa: embarque e solte onde quiser. Atira sozinha em inimigo a ", "Fixed structure: embark and drop it wherever you want. It shoots enemies on its own within ","Estructura fija: embarca y suéltala donde quieras. Dispara sola a enemigos a " } },
        { "bolsa.estruturaFim", new[] { "m; ordem não a move.", "m; orders do not move it.","m; las órdenes no la mueven." } },
        { "bolsa.estruturaGerador", new[] { "Estrutura fixa: embarque e solte onde quiser. Gera +", "Fixed structure: embark and drop it wherever you want. Generates +","Estructura fija: embarca y suéltala donde quieras. Genera +" } },
        { "bolsa.estruturaGeradorFim", new[] { " de energia/s enquanto vivo; ordem não a move.", " energy/s while alive; orders do not move it."," de energía/s mientras viva; las órdenes no la mueven." } },
        { "tip.tempo", new[] { "Tempo: ", "Time: ","Tiempo: " } },
        { "prog.titulo", new[] { "PROGRESSO E RECORDES", "PROGRESS AND RECORDS","PROGRESO Y RÉCORDS" } },
        { "prog.patenteMax", new[] { "Patente máxima alcançada: General Nv. 5!", "Maximum rank reached: General Lv. 5!","¡Rango máximo alcanzado: General Nv. 5!" } },
        { "prog.faltam", new[] { "Faltam ", "","Faltan " } },
        { "prog.xpPara", new[] { " XP para ", " XP to "," XP para " } },
        { "prog.patentes", new[] { "PATENTES (", "RANKS (","RANGOS (" } },
        { "prog.atual", new[] { "   • ATUAL", "   • CURRENT","   • ACTUAL" } },
        { "prog.estatisticas", new[] { "ESTATÍSTICAS GERAIS", "GENERAL STATISTICS","ESTADÍSTICAS GENERALES" } },
        { "prog.proximas", new[] { "PRÓXIMAS CONQUISTAS", "NEXT ACHIEVEMENTS","PRÓXIMOS LOGROS" } },
        { "prog.partidas", new[] { "Partidas: ", "Matches: ","Partidas: " } },
        { "prog.sequencia", new[] { "Sequência: ", "Streak: ","Racha: " } },
        { "prog.moedasGanhas", new[] { "Moedas Ganhas: ", "Coins Earned: ","Monedas Ganadas: " } },
        { "prog.postosDominados", new[] { "Postos Dominados: ", "Outposts Captured: ","Puestos Capturados: " } },
        { "prog.tropasCriadas", new[] { "Tropas Criadas: ", "Troops Created: ","Tropas Creadas: " } },
        { "prog.curaMedico", new[] { "Cura do Médico: ", "Medic Healing: ","Cura del Médico: " } },
        { "prog.conquistas", new[] { "Conquistas: ", "Achievements: ","Logros: " } },
        { "prog.niveis", new[] { " níveis", " levels"," niveles" } },
        { "prog.vitorias", new[] { "Vitórias: ", "Wins: ","Victorias: " } },
        { "prog.derrotas", new[] { "   •  Derrotas: ", "   •  Losses: ","   •  Derrotas: " } },
        { "prog.livre", new[] { "   •  Livre: ", "   •  Free: ","   •  Libre: " } },
        { "prog.maiorSequencia", new[] { "Maior sequência: ", "Best streak: ","Mejor racha: " } },
        { "prog.vitoriasMin", new[] { " vitórias", " wins"," victorias" } },
        { "prog.recorde", new[] { "Recorde: ", "Record: ","Récord: " } },
        { "prog.ondasVitorias", new[] { " ondas  •  Vitórias: ", " waves  •  Wins: "," oleadas  •  Victorias: " } },
        { "prog.saldoAtual", new[] { "Saldo atual: ", "Current balance: ","Saldo actual: " } },
        { "prog.postosTotal", new[] { "postos avançados no total", "outposts in total","puestos avanzados en total" } },
        { "prog.poderesUsados", new[] { "Poderes usados: ", "Powers used: ","Poderes usados: " } },
        { "prog.basesEvoluidas", new[] { "   •  Bases evoluídas: ", "   •  Bases upgraded: ","   •  Bases mejoradas: " } },
        { "prog.inimigosDerrotados", new[] { "Inimigos derrotados: ", "Enemies defeated: ","Enemigos derrotados: " } },
        { "prog.personagens", new[] { "Personagens: ", "Characters: ","Personajes: " } },
        { "prog.soldados", new[] { "   •  Soldados: ", "   •  Soldiers: ","   •  Soldados: " } },
        { "prog.skins", new[] { "   •  Skins: ", "   •  Skins: ","   •  Skins: " } },
        { "prog.todasFamilias", new[] { "Todas as famílias no nível 5! ★", "All families at level 5! ★","¡Todas las familias en nivel 5! ★" } },
        { "prog.niveisCompletos", new[] { "NÍVEIS COMPLETOS: ", "LEVELS COMPLETED: ","NIVELES COMPLETOS: " } },
        { "conq.todas", new[] { "TODAS", "ALL","TODOS" } },
        { "conq.emProgresso", new[] { "EM PROGRESSO", "IN PROGRESS","EN PROGRESO" } },
        { "conq.concluidas", new[] { "CONCLUÍDAS", "COMPLETED","COMPLETADOS" } },
        { "conq.nenhumaFamilia", new[] { "Nenhuma família no nível 5 ainda — siga evoluindo!", "No family at level 5 yet — keep progressing!","Ninguna familia en nivel 5 aún — ¡sigue progresando!" } },
        { "conq.noSaldo", new[] { " NO SALDO", " TO BALANCE"," AL SALDO" } },
        { "conq.familiaCompleta", new[] { "Família completa: meta final ", "Family complete: final goal ","Familia completa: meta final " } },
        { "conq.meta", new[] { ": meta ", ": goal ",": meta " } },
        { "guia.titulo", new[] { "COMO JOGAR — GUIA TÁTICO", "HOW TO PLAY — TACTICAL GUIDE","CÓMO JUGAR — GUÍA TÁCTICA" } },
        { "guia.objetivo", new[] { "OBJETIVO", "OBJECTIVE","OBJETIVO" } },
        { "guia.objetivoTexto", new[] { "Domine tudo! Neutralize postos avançados destruindo-os até a vida zerar e capture com 2+ infantaria dentro do anel por 4s (eles geram energia). Destrua a base central inimiga antes que destruam a sua!", "Dominate everything! Neutralize outposts by destroying them until their health reaches zero and capture them with 2+ infantry inside the ring for 4s (they generate energy). Destroy the enemy central base before they destroy yours!","¡Domínalo todo! Neutraliza puestos avanzados destruyéndolos hasta que su vida llegue a cero y captúralos con 2+ infantería dentro del anillo por 4s (generan energía). ¡Destruye la base central enemiga antes de que destruyan la tuya!" } },
        { "guia.modoLivre", new[] { "MODO LIVRE", "FREE MODE","MODO LIBRE" } },
        { "guia.descLivre", new[] { "5 mapas, escolha a dificuldade.", "5 maps, choose the difficulty.","5 mapas, elige la dificultad." } },
        { "guia.descCampanha", new[] { "10 fases por nível, bioma novo a cada fase, mini-chefe na 5 e chefe final na 10.", "10 stages per level, a new biome each stage, mini-boss on 5 and final boss on 10.","10 fases por nivel, bioma nuevo en cada fase, minijefe en la 5 y jefe final en la 10." } },
        { "guia.descSobrev", new[] { "Defenda sua base de ondas e bata recordes.", "Defend your base from waves and beat records.","Defiende tu base de las oleadas y supera récords." } },
        { "guia.voarCombate", new[] { "VOAR & COMBATE", "FLY & COMBAT","VOLAR Y COMBATE" } },
        { "guia.espaco", new[] { "ESPAÇO / A", "SPACE / A","ESPACIO / A" } },
        { "guia.voarPousar", new[] { "Voar e Pousar (no chão ataca chão/postos, no ar ataca naves).", "Fly and Land (on the ground you attack ground/outposts, in the air you attack ships).","Volar y Aterrizar (en el suelo atacas suelo/puestos, en el aire atacas naves)." } },
        { "guia.embarcar", new[] { "Embarcar e Soltar até 5 soldados.", "Pick up and drop up to 5 soldiers.","Embarcar y Soltar hasta 5 soldados." } },
        { "guia.tiroTriplo", new[] { "Tiro triplo.", "Triple shot.","Disparo triple." } },
        { "guia.poderPersonagem", new[] { "Poder especial do personagem.", "Character's special power.","Poder especial del personaje." } },
        { "guia.zoom", new[] { "Zoom da câmera (LT aproxima, RT afasta).", "Camera zoom (LT zooms in, RT zooms out).","Zoom de la cámara (LT acerca, RT aleja)." } },
        { "guia.evoluirPosto", new[] { "Evoluir posto avançado próximo.", "Upgrade a nearby outpost.","Mejorar un puesto avanzado cercano." } },
        { "guia.restauracao", new[] { "RESTAURAÇÃO: cure-se sobre a base central (rápido) ou sobre postos dominados (devagar, cura também os embarcados) — só após 3s sem sofrer dano.", "RESTORATION: heal over your central base (fast) or over captured outposts (slow, also heals embarked troops) — only after 3s without taking damage.","RESTAURACIÓN: cúrate sobre la base central (rápido) o sobre puestos capturados (despacio, también cura a los embarcados) — solo tras 3s sin recibir daño." } },
        { "guia.comando", new[] { "COMANDO DE SOLDADOS", "SOLDIER COMMAND","MANDO DE SOLDADOS" } },
        { "guia.trocarCard", new[] { "Trocar card de soldado.", "Switch soldier card.","Cambiar tarjeta de soldado." } },
        { "guia.criarSoldado", new[] { "Criar soldado (clique no card). Segurar D-pad ▲, [C] ou clique direito no card: fila automática (selo AUTO).", "Create soldier (click the card). Hold D-pad ▲, [C] or right-click the card: automatic queue (AUTO badge).","Crear soldado (clic en la tarjeta). Mantener D-pad ▲, [C] o clic derecho en la tarjeta: cola automática (sello AUTO)." } },
        { "guia.repetir", new[] { "Repetir última encomenda; segurar R3 cancela e desliga o AUTO daquela tropa (teclado: Backspace).", "Repeat last order; holding R3 cancels and turns off AUTO for that troop (keyboard: Backspace).","Repetir el último pedido; mantener R3 cancela y apaga el AUTO de esa tropa (teclado: Backspace)." } },
        { "guia.ordens", new[] { "Ordens: Avançar • Seguir • Defender • Patrulhar (teclado: 1/2/3 e G patrulha).", "Orders: Advance • Follow • Defend • Patrol (keyboard: 1/2/3 and G patrols).","Órdenes: Avanzar • Seguir • Defender • Patrullar (teclado: 1/2/3 y G patrulla)." } },
        { "guia.selecionarProximos", new[] { "Selecionar soldados próximos. Segurar [Q]/[LB] perto de um seu marca para reciclar; segurar de novo confirma e devolve metade do custo conforme a vida.", "Select nearby soldiers. Hold [Q]/[LB] near one of yours to mark it for recycling; hold again to confirm and get back half its cost based on its health.","Seleccionar soldados cercanos. Mantener [Q]/[LB] cerca de uno tuyo lo marca para reciclar; mantener de nuevo confirma y devuelve la mitad del costo según su vida." } },
        { "guia.regras", new[] { "REGRAS DE COMBATE", "COMBAT RULES","REGLAS DE COMBATE" } },
        { "guia.regrasTexto", new[] { "• Renasce em 5s na base central se morrer. Comandante inimigo também renasce.\n• Fique atento ao radar (canto inferior esquerdo) e ao alerta de base sob ataque!\n• No Livre e na Campanha, as bases centrais soltam soldadinhos automáticos de tempos em tempos.\n• Torre Fixa e Gerador: estruturas que você embarca e solta onde quiser. A Torre atira sozinha; o Gerador rende +3 de energia/s. Ordem não move estrutura — reembarque para reposicionar.", "• You respawn in 5s at the central base if you die. The enemy commander also respawns.\n• Watch the radar (bottom-left corner) and the base-under-attack alert!\n• In Free and Campaign, central bases release automatic troopers from time to time.\n• Fixed Turret and Generator: structures you embark and drop wherever you want. The Turret shoots on its own; the Generator yields +3 energy/s. Orders do not move structures — re-embark to reposition.","• Reapareces en 5s en la base central si mueres. El comandante enemigo también reaparece.\n• Vigila el radar (esquina inferior izquierda) y la alerta de base bajo ataque.\n• En Libre y Campaña, las bases centrales sueltan soldaditos automáticos de vez en cuando.\n• Torre Fija y Generador: estructuras que embarcas y sueltas donde quieras. La Torre dispara sola; el Generador da +3 de energía/s. Las órdenes no mueven estructuras — reembarca para reposicionar." } },
        { "guia.menus", new[] { "MENUS & NAVEGAÇÃO", "MENUS & NAVIGATION","MENÚS Y NAVEGACIÓN" } },
        { "guia.abas", new[] { "Trocar abas do topo; na Bolsa/Loja/Conquistas, [Y] ou [Q/E] troca a categoria/filtro.", "Switch top tabs; in Inventory/Shop/Achievements, [Y] or [Q/E] switches category/filter.","Cambiar pestañas superiores; en Inventario/Tienda/Logros, [Y] o [Q/E] cambia la categoría/filtro." } },
        { "guia.analogico", new[] { "D-pad / Analógico", "D-pad / Stick","D-pad / Stick" } },
        { "guia.navegar", new[] { "Navegar (WASD/setas no PC), [A/Enter] Confirmar, [B/ESC] Voltar.", "Navigate (WASD/arrows on PC), [A/Enter] Confirm, [B/ESC] Back.","Navegar (WASD/flechas en PC), [A/Enter] Confirmar, [B/ESC] Volver." } },
        { "guia.pausaOnda", new[] { "Pausa na batalha; na Sobrevivência, [View / Enter] inicia a onda já.", "Pause in battle; in Survival, [View / Enter] starts the wave now.","Pausa en batalla; en Supervivencia, [View / Enter] inicia la oleada ya." } },
        { "hud.proximaOnda", new[] { "PRÓXIMA ONDA ", "NEXT WAVE ","PRÓXIMA OLEADA " } },
        { "hud.onda", new[] { "ONDA ", "WAVE ","OLEADA " } },
        { "hud.inimigos", new[] { " inimigos", " enemies"," enemigos" } },
        { "hud.ondasInimigas", new[] { "Ondas Inimigas", "Enemy Waves","Oleadas Enemigas" } },
        { "hud.comandanteInimigo", new[] { "Comandante Inimigo", "Enemy Commander","Comandante Enemigo" } },
        { "hud.baseCentralInimiga", new[] { "Base central inimiga", "Enemy central base","Base central enemiga" } },
        { "hud.embarcadas", new[] { "EMBARCADAS ", "EMBARKED ","EMBARCADOS " } },
        { "hud.vel", new[] { "% vel.)", "% speed)","% vel.)" } },
        { "hud.preparoOnda", new[] { "PREPARO — ONDA ", "PREPARATION — WAVE ","PREPARACIÓN — OLEADA " } },
        { "hud.em", new[] { " em ", " in "," en " } },
        { "hud.iniciarJa", new[] { "[View] iniciar já", "[View] start now","[View] iniciar ya" } },
        { "hud.iniciarJaPc", new[] { "[Enter] iniciar já", "[Enter] start now","[Enter] iniciar ya" } },
        { "hud.energiaOnda", new[] { " energia da onda ", " wave energy "," energía de la oleada " } },
        { "hud.embarcar", new[] { "[RB] embarcar", "[RB] embark","[RB] embarcar" } },
        { "hud.embarcarPc", new[] { "[F] embarcar", "[F] embark","[F] embarcar" } },
        { "hud.pausa", new[] { "PAUSA", "PAUSE","PAUSA" } },
        { "hud.criar", new[] { "[D-Pad ↑] Criar", "[D-Pad ↑] Create","[D-Pad ↑] Crear" } },
        { "hud.criarPc", new[] { "[Z] Criar", "[Z] Create","[Z] Crear" } },
        { "hud.tecla", new[] { "[Tecla ", "[Key ","[Tecla " } },
        { "hud.ordemLinha", new[] { "[D-Pad ↓] ordem · segurar [D-Pad ↑] auto · [RB] embarcar/soltar", "[D-Pad ↓] order · hold [D-Pad ↑] auto · [RB] embark/drop","[D-Pad ↓] orden · mantener [D-Pad ↑] auto · [RB] embarcar/soltar" } },
        { "hud.ordemLinhaPc", new[] { "[1/2/3/G] ordem · [C] auto · [F] embarcar/soltar · [V] repetir", "[1/2/3/G] order · [C] auto · [F] embark/drop · [V] repeat","[1/2/3/G] orden · [C] auto · [F] embarcar/soltar · [V] repetir" } },
        { "hud.poder1", new[] { "PODER 1", "POWER 1","PODER 1" } },
        { "hud.poder2", new[] { "PODER 2", "POWER 2","PODER 2" } },
        { "hud.tiroTriplo", new[] { "TIRO TRIPLO", "TRIPLE SHOT","DISPARO TRIPLE" } },
        { "hud.especial", new[] { "ESPECIAL", "SPECIAL","ESPECIAL" } },
        { "hud.construcao", new[] { "CONSTRUÇÃO", "CONSTRUCTION","CONSTRUCCIÓN" } },
        { "hud.construcaoAuto", new[] { "CONSTRUÇÃO · AUTO", "CONSTRUCTION · AUTO","CONSTRUCCIÓN · AUTO" } },
        { "hud.auto", new[] { "AUTO", "AUTO","AUTO" } },
        { "hud.prontosFila", new[] { "Prontos: ", "Ready: ","Listos: " } },
        { "ordem.avancar", new[] { "AVANÇAR", "ADVANCE","AVANZAR" } },
        { "ordem.seguir", new[] { "SEGUIR", "FOLLOW","SEGUIR" } },
        { "ordem.defender", new[] { "DEFENDER", "DEFEND","DEFENDER" } },
        { "ordem.patrulhar", new[] { "PATRULHA", "PATROL","PATRULLA" } },
        { "hud.voceCaiu", new[] { "VOCÊ CAIU!", "YOU ARE DOWN!","¡HAS CAÍDO!" } },
        { "hud.renascendo", new[] { "Renascendo na sua base central...", "Respawning at your central base...","Reapareciendo en tu base central..." } },
        { "hud.acelerarRenascimentoControle", new[] { "[A] voltar agora por {0} de energia", "[A] come back now for {0} energy","[A] vuelve ahora por {0} de energía" } },
        { "hud.acelerarRenascimentoPc", new[] { "[ESPAÇO] voltar agora por {0} de energia", "[SPACE] come back now for {0} energy","[ESPACIO] vuelve ahora por {0} de energía" } },
        { "hud.acelerarSemEnergia", new[] { " · sem energia", " · not enough energy"," · sin energía" } },
        { "hud.baseCentral", new[] { "BASE CENTRAL", "CENTRAL BASE","BASE CENTRAL" } },
        { "hud.postoAvancado", new[] { "POSTO AVANÇADO", "OUTPOST","PUESTO AVANZADO" } },
        { "hud.sobAtaque", new[] { " SOB ATAQUE · ", " UNDER ATTACK · "," BAJO ATAQUE · " } },
        { "hud.dica", new[] { "DICA · ", "TIP · ","CONSEJO · " } },
        { "hud.dicaCarregamento", new[] { "DICA: ", "TIP: ","CONSEJO: " } },
        { "pausa.titulo", new[] { "JOGO PAUSADO", "GAME PAUSED","JUEGO EN PAUSA" } },
        { "pausa.controles", new[] { "CONTROLES XBOX E TECLADO", "XBOX AND KEYBOARD CONTROLS","CONTROLES XBOX Y TECLADO" } },
        { "pausa.mover", new[] { "Mover Líder", "Move Leader","Mover Líder" } },
        { "pausa.analogicoEsq", new[] { "Analógico Esquerdo / [WASD]", "Left Stick / [WASD]","Stick Izquierdo / [WASD]" } },
        { "pausa.mirar", new[] { "Mirar e Atirar", "Aim and Shoot","Apuntar y Disparar" } },
        { "pausa.mirarTecla", new[] { "2º Analógico / Mouse + Botão Esq.", "Right Stick / Mouse + Left Button","Stick Derecho / Ratón + Botón Izq." } },
        { "pausa.voarPousar", new[] { "Voar / Pousar", "Fly / Land","Volar / Aterrizar" } },
        { "pausa.voarTecla", new[] { "[A] / [ESPAÇO] (voando só acerta naves)", "[A] / [SPACE] (flying only hits ships)","[A] / [ESPACIO] (volando solo acierta naves)" } },
        { "pausa.tiroTriplo", new[] { "Tiro Triplo (Poder 1)", "Triple Shot (Power 1)","Disparo Triple (Poder 1)" } },
        { "pausa.especialLider", new[] { "Especial do Líder (Poder 2)", "Leader Special (Power 2)","Especial del Líder (Poder 2)" } },
        { "pausa.atirarParado", new[] { "Atirar Parado (Mira)", "Shoot While Still (Aim)","Disparar Quieto (Apuntar)" } },
        { "pausa.zoom", new[] { "Zoom da Câmera", "Camera Zoom","Zoom de la Cámara" } },
        { "pausa.zoomTecla", new[] { "[LT] Aproxima · [RT] Afasta / [Scroll]", "[LT] Zoom in · [RT] Zoom out / [Scroll]","[LT] Acerca · [RT] Aleja / [Scroll]" } },
        { "pausa.selecionarTropas", new[] { "Selecionar Tropas", "Select Troops","Seleccionar Tropas" } },
        { "pausa.reciclarSoldado", new[] { "Reciclar Soldado", "Recycle Soldier","Reciclar Soldado" } },
        { "pausa.reciclarTecla", new[] { "[LB] Segurar 2x / [Q] Segurar 2x", "[LB] Hold 2x / [Q] Hold 2x","[LB] Mantener 2x / [Q] Mantener 2x" } },
        { "pausa.embarcarSoltar", new[] { "Embarcar / Soltar", "Embark / Drop","Embarcar / Soltar" } },
        { "pausa.embarcarTecla", new[] { "[RB] / [F] (até 5 soldados)", "[RB] / [F] (up to 5 soldiers)","[RB] / [F] (hasta 5 soldados)" } },
        { "pausa.escolherSoldado", new[] { "Escolher Soldado", "Choose Soldier","Elegir Soldado" } },
        { "pausa.criarSoldado", new[] { "Criar Soldado", "Create Soldier","Crear Soldado" } },
        { "pausa.repetirCancelar", new[] { "Repetir / Cancelar", "Repeat / Cancel","Repetir / Cancelar" } },
        { "pausa.repetirTecla", new[] { "[R3] Toque/Segurar / [V] / [Backspace]", "[R3] Tap/Hold / [V] / [Backspace]","[R3] Tocar/Mantener / [V] / [Backspace]" } },
        { "pausa.ordens", new[] { "Ordens (Avançar/Seguir/Def./Patrulha)", "Orders (Advance/Follow/Def./Patrol)","Órdenes (Avanzar/Seguir/Def./Patrulla)" } },
        { "pausa.criarTecla", new[] { "[D-Pad ▲] / [Z] ou [4]–[8] (segurar ▲ / [C]: fila AUTO)", "[D-Pad ▲] / [Z] or [4]–[8] (hold ▲ / [C]: AUTO queue)","[D-Pad ▲] / [Z] o [4]–[8] (mantener ▲ / [C]: cola AUTO)" } },
        { "pausa.ordensTecla", new[] { "[D-Pad ▼] / [1] [2] [3] [G]", "[D-Pad ▼] / [1] [2] [3] [G]","[D-Pad ▼] / [1] [2] [3] [G]" } },
        { "pausa.evoluirBase", new[] { "Evoluir Base", "Upgrade Base","Mejorar Base" } },
        { "pausa.sobrevPronto", new[] { "Sobrevivência (Pronto)", "Survival (Ready)","Supervivencia (Listo)" } },
        { "pausa.sobrevTecla", new[] { "[View] Inicia onda / [Enter]", "[View] Start wave / [Enter]","[View] Inicia oleada / [Enter]" } },
        { "pausa.pausaContinuar", new[] { "Pausa / Continuar", "Pause / Resume","Pausa / Continuar" } },
        { "pausa.pausaTecla", new[] { "[Start/ESC] pausa · [B/ESC] continua", "[Start/ESC] pause · [B/ESC] resume","[Start/ESC] pausa · [B/ESC] continúa" } },
        { "pausa.combateMov", new[] { "COMBATE & MOVIMENTAÇÃO", "COMBAT & MOVEMENT","COMBATE Y MOVIMIENTO" } },
        { "pausa.gestao", new[] { "GESTÃO DE TROPAS & SISTEMA", "TROOP MANAGEMENT & SYSTEM","GESTIÓN DE TROPAS Y SISTEMA" } },
        { "pausa.continuar", new[] { "CONTINUAR", "RESUME","CONTINUAR" } },
        { "pausa.sairLobby", new[] { "SAIR PARA O LOBBY", "EXIT TO LOBBY","SALIR AL LOBBY" } },
        { "pausa.salvaAuto", new[] { "O jogo salva automaticamente", "The game saves automatically","El juego guarda automáticamente" } },
        { "fim.vitoria", new[] { "★ VITÓRIA! ★", "★ VICTORY! ★","★ ¡VICTORIA! ★" } },
        { "fim.derrota", new[] { "DERROTA", "DEFEAT","DERROTA" } },
        { "fim.missaoConcluida", new[] { "MISSÃO CONCLUÍDA", "MISSION COMPLETE","MISIÓN COMPLETADA" } },
        { "fim.missaoNao", new[] { "MISSÃO NÃO CONCLUÍDA", "MISSION FAILED","MISIÓN NO COMPLETADA" } },
        { "fim.recompensa", new[] { "RECOMPENSA DA PARTIDA", "MATCH REWARD","RECOMPENSA DE LA PARTIDA" } },
        { "fim.moedasGanhas", new[] { "MOEDAS GANHAS: +", "COINS EARNED: +","MONEDAS GANADAS: +" } },
        { "fim.saldoTotal", new[] { "SALDO TOTAL: ", "TOTAL BALANCE: ","SALDO TOTAL: " } },
        { "fim.estatisticas", new[] { "ESTATÍSTICAS DE COMBATE", "COMBAT STATISTICS","ESTADÍSTICAS DE COMBATE" } },
        { "fim.proximaFase", new[] { "PRÓXIMA FASE ►", "NEXT STAGE ►","SIGUIENTE FASE ►" } },
        { "fim.voltarLobby", new[] { "VOLTAR AO LOBBY", "BACK TO LOBBY","VOLVER AL LOBBY" } },
        { "fim.progressoSalvo", new[] { "Progresso Salvo", "Progress Saved","Progreso Guardado" } },
        { "fim.postosTotal", new[] { "Postos Avançados Dominados (total): ", "Outposts Captured (total): ","Puestos Avanzados Capturados (total): " } },
        { "carga.voltando", new[] { "VOLTANDO AO LOBBY", "RETURNING TO LOBBY","VOLVIENDO AL LOBBY" } },
        { "carga.carregando", new[] { "CARREGANDO A PARTIDA", "LOADING MATCH","CARGANDO LA PARTIDA" } },
        { "carga.preparandoPartida", new[] { "Preparando a partida...", "Preparing the match...","Preparando la partida..." } },
        { "carga.limpando", new[] { "Limpando a arena...", "Clearing the arena...","Limpiando la arena..." } },
        { "carga.preparandoMapa", new[] { "Preparando o mapa...", "Preparing the map...","Preparando el mapa..." } },
        { "carga.defensores", new[] { "Chamando os defensores...", "Calling the defenders...","Llamando a los defensores..." } },
        { "carga.comandantes", new[] { "Posicionando os comandantes...", "Positioning the commanders...","Colocando a los comandantes..." } },
        { "carga.pronto", new[] { "Pronto!", "Ready!","¡Listo!" } },
        { "carga.preparando", new[] { "Preparando ", "Preparing ","Preparando " } },
        { "carga.ajustandoBases", new[] { "Ajustando as bases no relevo...", "Adjusting bases to the terrain...","Ajustando las bases al relieve..." } },
        { "carga.espalhando", new[] { "Espalhando os modelos do mapa...", "Scattering map models...","Repartiendo los modelos del mapa..." } },
        { "carga.modelosProntos", new[] { "Modelos do mapa prontos!", "Map models ready!","¡Modelos del mapa listos!" } },
        { "carga.encerrando", new[] { "Encerrando a partida...", "Ending the match...","Terminando la partida..." } },
        { "carga.voltandoLobby", new[] { "Voltando ao lobby", "Returning to lobby","Volviendo al lobby" } },
        { "carga.recolhendo", new[] { "Recolhendo as tropas...", "Gathering the troops...","Recogiendo las tropas..." } },
        { "carga.desmontando", new[] { "Desmontando o mapa...", "Dismantling the map...","Desmontando el mapa..." } },
        { "carga.ceu", new[] { "Restaurando o céu do hangar...", "Restoring the hangar sky...","Restaurando el cielo del hangar..." } },
        { "carga.preparandoLobby", new[] { "Preparando o lobby...", "Preparing the lobby...","Preparando el lobby..." } },
        { "carga.modoCampanhaFase", new[] { "Modo Campanha — Fase ", "Campaign Mode — Stage ","Modo Campaña — Fase " } },
        { "carga.miniChefe", new[] { " (Mini-Chefe)", " (Mini-Boss)"," (Minijefe)" } },
        { "carga.chefeFinal", new[] { " (Chefe Final)", " (Final Boss)"," (Jefe Final)" } },
        { "carga.modoSobrevMapa", new[] { "Modo Sobrevivência — Mapa ", "Survival Mode — Map ","Modo Supervivencia — Mapa " } },
        { "carga.modoLivreMapa", new[] { "Modo Livre — Mapa ", "Free Mode — Map ","Modo Libre — Mapa " } },
        { "gm.campanhaFase", new[] { "CAMPANHA (", "CAMPAIGN (","CAMPAÑA (" } },
        { "gm.fase", new[] { " — FASE ", " — STAGE "," — FASE " } },
        { "gm.preparoOnda", new[] { "PREPARO ONDA ", "WAVE PREPARATION ","PREPARACIÓN OLEADA " } },
        { "gm.posicione", new[] { "s) — POSICIONE SEUS SOLDADOS!", "s) — POSITION YOUR SOLDIERS!","s) — ¡COLOCA A TUS SOLDADOS!" } },
        { "gm.sobrevMapa", new[] { "SOBREVIVÊNCIA (Mapa ", "SURVIVAL (Map ","SUPERVIVENCIA (Mapa " } },
        { "gm.onda", new[] { " — ONDA ", " — WAVE "," — OLEADA " } },
        { "gm.inimigos", new[] { " (Inimigos: ", " (Enemies: "," (Enemigos: " } },
        { "gm.livreMapa", new[] { "LIVRE — Mapa ", "FREE — Map ","LIBRE — Mapa " } },
        { "gm.miniChefeTag", new[] { " [MINI-CHEFE]", " [MINI-BOSS]"," [MINIJEFE]" } },
        { "gm.chefeFinalTag", new[] { " [CHEFE FINAL]", " [FINAL BOSS]"," [JEFE FINAL]" } },
        { "gm.ondaConcluida", new[] { "ONDA CONCLUÍDA!\nVocê resistiu a todas as ", "WAVE COMPLETE!\nYou survived all ","¡OLEADA COMPLETADA!\nResististe todas las " } },
        { "gm.ondasRecorde", new[] { " ondas!", " waves!"," oleadas!" } },
        { "gm.ondasVencidas", new[] { "   •  Ondas vencidas: ", "   •  Waves won: ","   •  Oleadas ganadas: " } },
        { "gm.recordeOndas", new[] { "\nRecorde de ondas: ", "\nWave record: ","\nRécord de oleadas: " } },
        { "gm.recompensaMini", new[] { "\nRECOMPENSA DO MINI-CHEFE: Skin Imperial da Vanguarda Estelar desbloqueada!", "\nMINI-BOSS REWARD: Imperial skin for the Stellar Vanguard unlocked!","\nRECOMPENSA DEL MINIJEFE: ¡Skin Imperial de la Vanguardia Estelar desbloqueada!" } },
        { "gm.recompensaChefe", new[] { "\nRECOMPENSA DO CHEFE FINAL: Tropa exclusiva Corredor Mutante desbloqueada!", "\nFINAL BOSS REWARD: Exclusive Mutant Runner troop unlocked!","\nRECOMPENSA DEL JEFE FINAL: ¡Tropa exclusiva Corredor Mutante desbloqueada!" } },
        { "gm.nivelDesbloqueado", new[] { "\nNÍVEL DESBLOQUEADO: Modo ", "\nLEVEL UNLOCKED: ","\nNIVEL DESBLOQUEADO: Modo " } },
        { "gm.agoraLiberado", new[] { " agora está liberado!", " mode is now unlocked!"," ya está desbloqueado!" } },
        { "gm.proximaLiberada", new[] { "\nPróxima fase liberada: ", "\nNext stage unlocked: ","\nSiguiente fase desbloqueada: " } },
        { "gm.proximaFase", new[] { "\nPróxima fase: ", "\nNext stage: ","\nSiguiente fase: " } },
        { "gm.jaLiberada40", new[] { " (já liberada; repetir paga 40%)", " (already unlocked; replay pays 40%)"," (ya desbloqueada; repetir paga 40%)" } },
        { "gm.fechouNivel", new[] { "\nVocê fechou este nível da Campanha!", "\nYou completed this Campaign level!","\n¡Completaste este nivel de la Campaña!" } },
        { "gm.nivelConcluido40", new[] { "\nNível já concluído (repetir paga 40%).", "\nLevel already completed (replay pays 40%).","\nNivel ya completado (repetir paga 40%)." } },
        { "gm.postosTotal", new[] { "\nPostos avançados dominados (total): ", "\nOutposts captured (total): ","\nPuestos avanzados capturados (total): " } },
        { "gm.vitoria", new[] { "VITÓRIA!", "VICTORY!","¡VICTORIA!" } },
        { "gm.resistiuOnda", new[] { "   •  Resistiu até a onda ", "   •  Survived until wave ","   •  Resististe hasta la oleada " } },
        { "gm.chefeReforcado", new[] { "\nChefe reforçado: domine os postos, evolua sua base e só então ataque a central.", "\nReinforced boss: capture the outposts, upgrade your base, and only then attack the central base.","\nJefe reforzado: captura los puestos, mejora tu base y solo entonces ataca la central." } },
        { "gm.domineAntes", new[] { "\nDomine os postos avançados antes de atacar a base central.", "\nCapture the outposts before attacking the central base.","\nCaptura los puestos avanzados antes de atacar la base central." } },
        { "gm.baseDestruida", new[] { "BASE DESTRUÍDA! Você resistiu até a Onda ", "BASE DESTROYED! You survived until Wave ","¡BASE DESTRUIDA! Resististe hasta la Oleada " } },
        { "gm.de", new[] { " de ", " of "," de " } },
        { "gm.derrotaBase", new[] { "DERROTA! Sua Base Central caiu.", "DEFEAT! Your Central Base has fallen.","¡DERROTA! Tu Base Central cayó." } },
        { "dica.carga0", new[] { "Domine os postos avançados: destrua um até a vida zerar para neutralizar e deixe 2+ infantaria (Soldado, Atirador, Corredor, Sniper ET, ET ou soldadinhos) dentro do anel por 4s. Ele rende energia e +4 no limite de tropas.", "Capture the outposts: destroy one until its health reaches zero to neutralize it, then keep 2+ infantry (Soldier, Marksman, Runner, ET Sniper, ET or troopers) inside the ring for 4s. It yields energy and +4 to the troop limit.","Captura los puestos avanzados: destruye uno hasta que su vida llegue a cero para neutralizarlo y deja 2+ infantería (Soldado, Tirador, Corredor, Francotirador ET, ET o soldaditos) dentro del anillo por 4s. Da energía y +4 al límite de tropas." } },
        { "dica.carga1", new[] { "No controle, [D-pad ←→] troca o card do soldado e [D-pad ↑] cria o soldado selecionado.", "On the controller, [D-pad ←→] switches the soldier card and [D-pad ↑] creates the selected soldier.","Con el mando, [D-pad ←→] cambia la tarjeta del soldado y [D-pad ↑] crea el soldado seleccionado." } },
        { "dica.carga2", new[] { "[D-pad ↓] alterna a ordem das tropas: Avançar, Seguir, Defender ou Patrulhar. Segurar [D-pad ↑] liga a fila automática do card.", "[D-pad ↓] cycles the troop order: Advance, Follow, Defend or Patrol. Holding [D-pad ↑] turns on the card's automatic queue.","[D-pad ↓] alterna la orden de las tropas: Avanzar, Seguir, Defender o Patrullar. Mantener [D-pad ↑] activa la cola automática de la tarjeta." } },
        { "dica.carga3", new[] { "[A] voa e pousa: voando você atira em naves; pousado, atira no chão e nos postos avançados.", "[A] flies and lands: flying you shoot ships; landed, you shoot the ground and outposts.","[A] vuela y aterriza: volando disparas a naves; aterrizado, disparas al suelo y a los puestos avanzados." } },
        { "dica.carga4", new[] { "[RB] pega um soldado por toque (até 5 embarcados) e solta todos de uma vez. Embarque na base central.", "[RB] picks up one soldier per tap (up to 5 embarked) and drops them all at once. Embark at the central base.","[RB] recoge un soldado por toque (hasta 5 embarcados) y los suelta todos de una vez. Embarca en la base central." } },
        { "dica.carga5", new[] { "[B] é o tiro triplo e [Y] é o poder especial do seu personagem. Guarde o especial para a base inimiga.", "[B] is the triple shot and [Y] is your character's special power. Save the special for the enemy base.","[B] es el disparo triple y [Y] es el poder especial de tu personaje. Guarda el especial para la base enemiga." } },
        { "dica.carga6", new[] { "Perto de um posto avançado seu, [L3] evolui a base: ela rende mais energia e fica mais forte.", "Near one of your outposts, [L3] upgrades the base: it yields more energy and gets stronger.","Cerca de un puesto avanzado tuyo, [L3] mejora la base: da más energía y se vuelve más fuerte." } },
        { "dica.carga7", new[] { "Zoom da câmera: [LT] aproxima e [RT] afasta. [Start] pausa a partida e [B] continua.", "Camera zoom: [LT] zooms in and [RT] zooms out. [Start] pauses the match and [B] resumes.","Zoom de la cámara: [LT] acerca y [RT] aleja. [Start] pausa la partida y [B] continúa." } },
        { "dica.carga8", new[] { "Na Sobrevivência, [View] inicia a onda já, sem esperar a contagem terminar.", "In Survival, [View] starts the wave now, without waiting for the countdown.","En Supervivencia, [View] inicia la oleada ya, sin esperar a que termine la cuenta atrás." } },
        { "dica.carga9", new[] { "Se você morrer, renasce na sua base após 5 segundos. Cure-se voando sobre a sua base central.", "If you die, you respawn at your base after 5 seconds. Heal by flying over your central base.","Si mueres, reapareces en tu base tras 5 segundos. Cúrate volando sobre tu base central." } },
        { "dica.carga10", new[] { "Fique de olho no radar: a seta vermelha na borda da tela aponta para a sua base sob ataque.", "Watch the radar: the red arrow at the screen edge points to your base under attack.","Vigila el radar: la flecha roja en el borde de la pantalla apunta a tu base bajo ataque." } },
        { "dica.carga11", new[] { "[LB] seleciona os soldados perto de você, para dar ordens só para eles.", "[LB] selects the soldiers near you, to give orders only to them.","[LB] selecciona los soldados cerca de ti, para dar órdenes solo a ellos." } },
        { "dica.carga12", new[] { "[R3] repete a última encomenda de soldado; segurar [R3] cancela a última da fila e devolve a energia.", "[R3] repeats the last soldier order; holding [R3] cancels the last in queue and refunds the energy.","[R3] repite el último pedido de soldado; mantener [R3] cancela el último de la cola y devuelve la energía." } },
        { "dica.carga13", new[] { "Sua base central solta soldadinhos automáticos que marcham para os postos avançados. Cure-se sobre um posto avançado seu, sem apanhar por 3 segundos.", "Your central base releases automatic troopers that march to the outposts. Heal over one of your outposts by taking no damage for 3 seconds.","Tu base central suelta soldaditos automáticos que marchan a los puestos avanzados. Cúrate sobre un puesto avanzado tuyo, sin recibir daño por 3 segundos." } },
        { "dica.carga14", new[] { "Reciclar: segure [LB] perto de um soldado seu para marcar e segure de novo para confirmar. Devolve metade do custo conforme a vida dele.", "Recycle: hold [LB] near one of your soldiers to mark it and hold again to confirm. Returns half its cost based on its health.","Reciclar: mantén [LB] cerca de un soldado tuyo para marcarlo y mantén de nuevo para confirmar. Devuelve la mitad del costo según su vida." } },
        { "dica.cargaPc14", new[] { "Reciclar: segure [Q] perto de um soldado seu para marcar e segure de novo para confirmar. Devolve metade do custo conforme a vida dele.", "Recycle: hold [Q] near one of your soldiers to mark it and hold again to confirm. Returns half its cost based on its health.","Reciclar: mantén [Q] cerca de un soldado tuyo para marcarlo y mantén de nuevo para confirmar. Devuelve la mitad del costo según su vida." } },
        { "dica.contextualReciclar", new[] { "Segure [LB] perto de um soldado seu para reciclar: segurar de novo confirma e devolve energia conforme a vida dele.", "Hold [LB] near one of your soldiers to recycle it: holding again confirms and returns energy based on its health.","Mantén [LB] cerca de un soldado tuyo para reciclarlo: mantener de nuevo confirma y devuelve energía según su vida." } },
        { "dica.contextualReciclarPc", new[] { "Segure [Q] perto de um soldado seu para reciclar: segurar de novo confirma e devolve energia conforme a vida dele.", "Hold [Q] near one of your soldiers to recycle it: holding again confirms and returns energy based on its health.","Mantén [Q] cerca de un soldado tuyo para reciclarlo: mantener de nuevo confirma y devuelve energía según su vida." } },
        { "dica.carga15", new[] { "Torre Fixa e Gerador são estruturas: construa na base, embarque e solte onde quiser. A Torre atira sozinha e o Gerador rende +3 de energia/s; ordem não move estrutura, reembarque para reposicionar.", "Fixed Turret and Generator are structures: build them at the base, embark and drop them wherever you want. The Turret shoots on its own and the Generator yields +3 energy/s; orders do not move structures, re-embark to reposition.","La Torre Fija y el Generador son estructuras: constrúyelos en la base, embarca y suéltalos donde quieras. La Torre dispara sola y el Generador da +3 de energía/s; las órdenes no mueven estructuras, reembarca para reposicionar." } },
        { "reciclar.confirmarControle", new[] { "Reciclar {0} (+{1} de energia)? Segure [LB] de novo para confirmar.", "Recycle {0} (+{1} energy)? Hold [LB] again to confirm.","¿Reciclar {0} (+{1} de energía)? Mantén [LB] de nuevo para confirmar." } },
        { "reciclar.confirmarPc", new[] { "Reciclar {0} (+{1} de energia)? Segure [Q] de novo para confirmar.", "Recycle {0} (+{1} energy)? Hold [Q] again to confirm.","¿Reciclar {0} (+{1} de energía)? Mantén [Q] de nuevo para confirmar." } },
        { "hud.tropasManutencao", new[] { "TROPAS {0}/{1}", "TROOPS {0}/{1}","TROPAS {0}/{1}" } },
        { "hud.dominanciaJogador", new[] { "DOMINÂNCIA +{0}/s", "DOMINANCE +{0}/s","DOMINANCIA +{0}/s" } },
        { "hud.dominanciaInimiga", new[] { "DOM. INIMIGA +{0}/s", "ENEMY DOM. +{0}/s","DOM. ENEMIGA +{0}/s" } },
        { "manutencao.limite", new[] { "Limite de tropas atingido ({0}/{1}): domine um Posto Avançado ou solte um Gerador para aumentar o teto.", "Troop limit reached ({0}/{1}): capture an Outpost or drop a Generator to raise the cap.","Límite de tropas alcanzado ({0}/{1}): domina un Puesto Avanzado o suelta un Generador para aumentar el tope." } },
        { "manutencao.limiteSobrevivencia", new[] { "Limite de tropas atingido ({0}/{1}): solte um Gerador no campo para aumentar o teto.", "Troop limit reached ({0}/{1}): drop a Generator in the field to raise the cap.","Límite de tropas alcanzado ({0}/{1}): suelta un Generador en el campo para aumentar el tope." } },
        { "captura.neutralizadoJogador", new[] { "Posto neutralizado! Deixe 2+ infantaria dentro do anel por 4s para dominar.", "Outpost neutralized! Keep 2+ infantry inside the ring for 4s to capture it.","¡Puesto neutralizado! Deja 2+ infantería dentro del anillo por 4s para dominarlo." } },
        { "captura.neutralizadoPerdido", new[] { "Seu posto foi neutralizado! Recapture com 2+ infantaria no anel ou expulse a do inimigo.", "Your outpost was neutralized! Recapture it with 2+ infantry in the ring or drive the enemy's out.","¡Tu puesto fue neutralizado! Recaptúralo con 2+ infantería en el anillo o expulsa a la del enemigo." } },
        { "captura.neutralizadoInimigo", new[] { "O inimigo neutralizou um posto! Corra com infantaria para contestar a captura.", "The enemy neutralized an outpost! Rush infantry in to contest the capture.","¡El enemigo neutralizó un puesto! Corre con infantería para disputar la captura." } },
        { "captura.dominado", new[] { "Posto Avançado dominado! +renda e +4 no limite de tropas.", "Outpost captured! +income and +4 to the troop limit.","¡Puesto Avanzado dominado! +ingresos y +4 al límite de tropas." } },
        { "captura.perdido", new[] { "Posto Avançado perdido para o inimigo!", "Outpost lost to the enemy!","¡Puesto Avanzado perdido ante el enemigo!" } },
        { "captura.inimigoDominou", new[] { "O inimigo dominou um Posto Avançado!", "The enemy captured an Outpost!","¡El enemigo dominó un Puesto Avanzado!" } },
        { "captura.recuperado", new[] { "O posto neutralizado se recuperou e voltou a ser neutro.", "The neutralized outpost recovered and is neutral again.","El puesto neutralizado se recuperó y volvió a ser neutro." } },
        { "captura.barra", new[] { "CAPTURA {0}/2 · {1}%", "CAPTURE {0}/2 · {1}%","CAPTURA {0}/2 · {1}%" } },
        { "captura.contestado", new[] { "CAPTURA CONTESTADA", "CAPTURE CONTESTED","CAPTURA DISPUTADA" } },
        { "captura.recuperando", new[] { "POSTO SE RECUPERANDO", "OUTPOST RECOVERING","PUESTO RECUPERÁNDOSE" } },
        { "dica.carga16", new[] { "Limite de tropas: você sustenta 12 soldados, +4 por Posto Avançado dominado e +4 por Gerador solto no campo. Torre, Gerador e soldadinhos automáticos não contam no limite.", "Troop limit: you can support 12 soldiers, +4 per captured Outpost and +4 per Generator dropped in the field. Turrets, Generators and automatic troopers do not count toward the limit.","Límite de tropas: sostienes 12 soldados, +4 por Puesto Avanzado dominado y +4 por Generador suelto en el campo. Torre, Generador y soldaditos automáticos no cuentan en el límite." } },
        { "dica.cargaPc0", new[] { "No teclado, [TAB] ou o scroll troca o card do soldado e [Z] (ou [4]–[8]) cria o soldado selecionado.", "On the keyboard, [TAB] or scroll switches the soldier card and [Z] (or [4]–[8]) creates the selected soldier.","Con el teclado, [TAB] o el scroll cambia la tarjeta del soldado y [Z] (o [4]–[8]) crea el soldado seleccionado." } },
        { "dica.cargaPc1", new[] { "As teclas [1], [2] e [3] dão as ordens das tropas e [G] manda patrulhar. [C] liga a fila automática do card selecionado.", "Keys [1], [2] and [3] give troop orders and [G] orders patrol. [C] turns on the selected card's automatic queue.","Las teclas [1], [2] y [3] dan las órdenes de las tropas y [G] manda patrullar. [C] activa la cola automática de la tarjeta seleccionada." } },
        { "dica.cargaPc2", new[] { "[ESPAÇO] voa e pousa: voando você atira em naves; pousado, atira no chão e nos postos avançados.", "[SPACE] flies and lands: flying you shoot ships; landed, you shoot the ground and outposts.","[ESPACIO] vuela y aterriza: volando disparas a naves; aterrizado, disparas al suelo y a los puestos avanzados." } },
        { "dica.cargaPc3", new[] { "[F] pega um soldado por toque (até 5 embarcados) e solta todos de uma vez. Embarque na base central.", "[F] picks up one soldier per tap (up to 5 embarked) and drops them all at once. Embark at the central base.","[F] recoge un soldado por toque (hasta 5 embarcados) y los suelta todos de una vez. Embarca en la base central." } },
        { "dica.cargaPc4", new[] { "[R] é o tiro triplo e [T] é o poder especial do seu personagem. Guarde o especial para a base inimiga.", "[R] is the triple shot and [T] is your character's special power. Save the special for the enemy base.","[R] es el disparo triple y [T] es el poder especial de tu personaje. Guarda el especial para la base enemiga." } },
        { "dica.cargaPc5", new[] { "Perto de um posto avançado seu, [E] evolui a base: ela rende mais energia e fica mais forte.", "Near one of your outposts, [E] upgrades the base: it yields more energy and gets stronger.","Cerca de un puesto avanzado tuyo, [E] mejora la base: da más energía y se vuelve más fuerte." } },
        { "dica.cargaPc6", new[] { "Zoom da câmera: o scroll aproxima e afasta. [ESC] pausa e continua a partida.", "Camera zoom: scroll zooms in and out. [ESC] pauses and resumes the match.","Zoom de la cámara: el scroll acerca y aleja. [ESC] pausa y continúa la partida." } },
        { "dica.cargaPc7", new[] { "Na Sobrevivência, [Enter] inicia a onda já, sem esperar a contagem terminar.", "In Survival, [Enter] starts the wave now, without waiting for the countdown.","En Supervivencia, [Enter] inicia la oleada ya, sin esperar a que termine la cuenta atrás." } },
        { "dica.cargaPc8", new[] { "[Q] seleciona os soldados próximos de você, para dar ordens só para eles.", "[Q] selects the soldiers near you, to give orders only to them.","[Q] selecciona los soldados cercanos a ti, para dar órdenes solo a ellos." } },
        { "dica.cargaPc9", new[] { "[V] repete a última encomenda de soldado; [Backspace] cancela a última da fila e devolve a energia.", "[V] repeats the last soldier order; [Backspace] cancels the last in queue and refunds the energy.","[V] repite el último pedido de soldado; [Backspace] cancela el último de la cola y devuelve la energía." } },
        { "dica.ctx0", new[] { "[A] pousa: no chão você atira no chão e nos Postos Avançados. [A] de novo voa.", "[A] lands: on the ground you shoot the ground and Outposts. [A] again to fly.","[A] aterriza: en el suelo disparas al suelo y a los Puestos Avanzados. [A] otra vez para volar." } },
        { "dica.ctx1", new[] { "[ESPAÇO] pousa: no chão você atira no chão e nos Postos Avançados. [ESPAÇO] de novo voa.", "[SPACE] lands: on the ground you shoot the ground and Outposts. [SPACE] again to fly.","[ESPACIO] aterriza: en el suelo disparas al suelo y a los Puestos Avanzados. [ESPACIO] otra vez para volar." } },
        { "dica.ctx2", new[] { "[D-pad ↑] cria o soldado do card aceso. Ele fica pronto na sua base central.", "[D-pad ↑] creates the soldier on the lit card. It readies at your central base.","[D-pad ↑] crea el soldado de la tarjeta iluminada. Queda listo en tu base central." } },
        { "dica.ctx3", new[] { "[Z] cria o soldado do card aceso (ou clique no card). Ele fica pronto na base central.", "[Z] creates the soldier on the lit card (or click the card). It readies at the central base.","[Z] crea el soldado de la tarjeta iluminada (o haz clic en la tarjeta). Queda listo en la base central." } },
        { "dica.ctx4", new[] { "[RB] embarca um soldado pronto por toque (até 5): voe até a base central. No campo, solta todos.", "[RB] embarks one ready soldier per tap (up to 5): fly to the central base. In the field, it drops them all.","[RB] embarca un soldado listo por toque (hasta 5): vuela hasta la base central. En el campo, los suelta todos." } },
        { "dica.ctx5", new[] { "[F] embarca um soldado pronto por toque (até 5): voe até a base central. No campo, solta todos.", "[F] embarks one ready soldier per tap (up to 5): fly to the central base. In the field, it drops them all.","[F] embarca un soldado listo por toque (hasta 5): vuela hasta la base central. En el campo, los suelta todos." } },
        { "dica.ctx6", new[] { "Domine o Posto Avançado: pouse com [A], derrube os guardas, atire até a vida zerar e deixe 2+ infantaria no anel por 4s.", "Capture the Outpost: land with [A], take down the guards, shoot until its health reaches zero and keep 2+ infantry in the ring for 4s.","Captura el Puesto Avanzado: aterriza con [A], derriba a los guardias, dispara hasta que su vida llegue a cero y deja 2+ infantería en el anillo por 4s." } },
        { "dica.ctx7", new[] { "Domine o Posto Avançado: pouse com [ESPAÇO], derrube os guardas, atire até a vida zerar e deixe 2+ infantaria no anel por 4s.", "Capture the Outpost: land with [SPACE], take down the guards, shoot until its health reaches zero and keep 2+ infantry in the ring for 4s.","Captura el Puesto Avanzado: aterriza con [ESPACIO], derriba a los guardias, dispara hasta que su vida llegue a cero y deja 2+ infantería en el anillo por 4s." } },
        { "dica.ctx8", new[] { "[B] tiro triplo · [Y] poder especial. Guarde o especial para grupos e bases.", "[B] triple shot · [Y] special power. Save the special for groups and bases.","[B] disparo triple · [Y] poder especial. Guarda el especial para grupos y bases." } },
        { "dica.ctx9", new[] { "[R] tiro triplo · [T] poder especial. Guarde o especial para grupos e bases.", "[R] triple shot · [T] special power. Save the special for groups and bases.","[R] disparo triple · [T] poder especial. Guarda el especial para grupos y bases." } },
        { "dica.ctx10", new[] { "[D-pad ↓] muda a ordem das tropas: Avançar, Seguir, Defender ou Patrulhar.", "[D-pad ↓] changes the troop order: Advance, Follow, Defend or Patrol.","[D-pad ↓] cambia la orden de las tropas: Avanzar, Seguir, Defender o Patrullar." } },
        { "dica.ctx11", new[] { "[1] [2] [3] dão a ordem das tropas e [G] manda patrulhar.", "[1] [2] [3] give the troop order and [G] orders patrol.","[1] [2] [3] dan la orden de las tropas y [G] manda patrullar." } },
        { "dica.ctx12", new[] { "a base central", "the central base","la base central" } },
        { "dica.ctx13", new[] { "o Posto Avançado", "the Outpost","el Puesto Avanzado" } },
        { "dica.ctx14", new[] { "[L3] evolui ", "[L3] upgrades ","[L3] mejora " } },
        { "dica.ctx15", new[] { "[E] evolui ", "[E] upgrades ","[E] mejora " } },
        { "dica.ctx16", new[] { " por ", " for "," por " } },
        { "dica.ctx17", new[] { " de energia: rende mais e fica mais forte.", " energy: yields more and gets stronger."," de energía: da más y se vuelve más fuerte." } },
        { "conq.titulo0", new[] { "Derrotar Bases", "Base Destroyer","Derrotar Bases" } },
        { "conq.desc0", new[] { "Derrote {0} bases (postos neutros/inimigos + central)", "Destroy {0} bases (neutral/enemy outposts + central)","Derrota {0} bases (puestos neutros/enemigos + central)" } },
        { "conq.titulo1", new[] { "Vitórias", "Victories","Victorias" } },
        { "conq.desc1", new[] { "Vença {0} partidas", "Win {0} matches","Gana {0} partidas" } },
        { "conq.titulo2", new[] { "Sequência de Vitórias", "Win Streak","Racha de Victorias" } },
        { "conq.desc2", new[] { "Vença {0} partidas seguidas", "Win {0} matches in a row","Gana {0} partidas seguidas" } },
        { "conq.titulo3", new[] { "Dono do Campo (Livre)", "Master of the Field (Free)","Dueño del Campo (Libre)" } },
        { "conq.desc3", new[] { "Vença {0} partidas no modo Livre", "Win {0} matches in Free mode","Gana {0} partidas en modo Libre" } },
        { "conq.titulo4", new[] { "Campanha: Fases Vencidas", "Campaign: Stages Won","Campaña: Fases Ganadas" } },
        { "conq.desc4", new[] { "Vença {0} fases da Campanha (vale repetir)", "Win {0} Campaign stages (replays count)","Gana {0} fases de la Campaña (vale repetir)" } },
        { "conq.titulo5", new[] { "Campanha: Exploração", "Campaign: Exploration","Campaña: Exploración" } },
        { "conq.desc5", new[] { "Complete {0} fases distintas da Campanha (de 30)", "Complete {0} distinct Campaign stages (of 30)","Completa {0} fases distintas de la Campaña (de 30)" } },
        { "conq.titulo6", new[] { "Sobrevivência: Recorde de Onda", "Survival: Wave Record","Supervivencia: Récord de Oleada" } },
        { "conq.desc6", new[] { "Chegue à onda {0} no modo Sobrevivência", "Reach wave {0} in Survival mode","Llega a la oleada {0} en modo Supervivencia" } },
        { "conq.titulo7", new[] { "Sobrevivência: Vitórias", "Survival: Victories","Supervivencia: Victorias" } },
        { "conq.desc7", new[] { "Vença a Sobrevivência {0} vez(es) (todas as ondas)", "Win Survival {0} time(s) (all waves)","Gana la Supervivencia {0} vez/veces (todas las oleadas)" } },
        { "conq.titulo8", new[] { "Postos Neutros Derrotados", "Neutral Outposts Destroyed","Puestos Neutros Derrotados" } },
        { "conq.desc8", new[] { "Derrote {0} postos avançados neutros", "Destroy {0} neutral outposts","Derrota {0} puestos avanzados neutros" } },
        { "conq.titulo9", new[] { "Postos Inimigos Retomados", "Enemy Outposts Retaken","Puestos Enemigos Recuperados" } },
        { "conq.desc9", new[] { "Retome {0} postos avançados do inimigo", "Retake {0} enemy outposts","Recupera {0} puestos avanzados del enemigo" } },
        { "conq.titulo10", new[] { "Bases Centrais Derrotadas", "Central Bases Destroyed","Bases Centrales Derrotadas" } },
        { "conq.desc10", new[] { "Derrube {0} base(s) central(is) inimiga(s)", "Destroy {0} enemy central base(s)","Derriba {0} base(s) central(es) enemiga(s)" } },
        { "conq.titulo11", new[] { "Exército em Marcha", "Army on the March","Ejército en Marcha" } },
        { "conq.desc11", new[] { "Crie {0} tropas na base central", "Create {0} troops at the central base","Crea {0} tropas en la base central" } },
        { "conq.titulo12", new[] { "Caçador", "Hunter","Cazador" } },
        { "conq.desc12", new[] { "Derrote {0} tropas inimigas", "Defeat {0} enemy troops","Derrota {0} tropas enemigas" } },
        { "conq.titulo13", new[] { "Guardas Neutros Derrotados", "Neutral Guards Defeated","Guardias Neutros Derrotados" } },
        { "conq.desc13", new[] { "Derrote {0} guardas de postos neutros", "Defeat {0} neutral outpost guards","Derrota {0} guardias de puestos neutros" } },
        { "conq.titulo14", new[] { "Derrubar a Nave Inimiga", "Shoot Down the Enemy Ship","Derribar la Nave Enemiga" } },
        { "conq.desc14", new[] { "Derrube a nave inimiga {0} vez(es)", "Shoot down the enemy ship {0} time(s)","Derriba la nave enemiga {0} vez/veces" } },
        { "conq.titulo15", new[] { "Poder Total", "Total Power","Poder Total" } },
        { "conq.desc15", new[] { "Use os poderes da nave {0} vezes", "Use ship powers {0} times","Usa los poderes de la nave {0} veces" } },
        { "conq.titulo16", new[] { "Anjo da Guarda", "Guardian Angel","Ángel de la Guarda" } },
        { "conq.desc16", new[] { "Cure {0} de vida com o Caminhão Médico", "Heal {0} health with the Medic Truck","Cura {0} de vida con el Camión Médico" } },
        { "conq.titulo17", new[] { "Fortaleza", "Fortress","Fortaleza" } },
        { "conq.desc17", new[] { "Evolua bases {0} vezes", "Upgrade bases {0} times","Mejora bases {0} veces" } },
        { "conq.titulo18", new[] { "Magnata", "Tycoon","Magnate" } },
        { "conq.desc18", new[] { "Ganhe {0} moedas no total (prêmios de partida)", "Earn {0} coins in total (match rewards)","Gana {0} monedas en total (premios de partida)" } },
        { "conq.titulo19", new[] { "Colecionador", "Collector","Coleccionista" } },
        { "conq.desc19", new[] { "Tenha {0} naves/personagens (compra real)", "Own {0} ships/characters (real purchase)","Ten {0} naves/personajes (compra real)" } },
        { "toast.conquista", new[] { "CONQUISTA: ", "ACHIEVEMENT: ","LOGRO: " } },
        { "toast.conquistas", new[] { "CONQUISTAS: ", "ACHIEVEMENTS: ","LOGROS: " } },
        { "toast.niveisDesbloqueados", new[] { " níveis desbloqueados  (+", " levels unlocked  (+"," niveles desbloqueados  (+" } },
        { "toast.moedasSaldo", new[] { " moedas no saldo)", " coins to balance)"," monedas al saldo)" } },
        { "toast.liberou", new[] { " — liberou ", " — unlocked "," — desbloqueó " } },
        { "toast.novaPatente", new[] { "NOVA PATENTE: ", "NEW RANK: ","NUEVO RANGO: " } },
        { "patente.recruta", new[] { "Recruta", "Recruit","Recluta" } },
        { "patente.veterano", new[] { "Veterano", "Veteran","Veterano" } },
        { "patente.elite", new[] { "Elite", "Elite","Élite" } },
        { "patente.tenente", new[] { "Tenente", "Lieutenant","Teniente" } },
        { "patente.capitao", new[] { "Capitão", "Captain","Capitán" } },
        { "patente.general", new[] { "General", "General","General" } },
        { "catalogo.0", new[] { "Vanguarda Estelar", "Stellar Vanguard","Vanguardia Estelar" } },
        { "catalogo.1", new[] { "Caça Estelar", "Star Fighter","Caza Estelar" } },
        { "catalogo.2", new[] { "Turbo + Cura Média", "Turbo + Medium Heal","Turbo + Cura" } },
        { "catalogo.3", new[] { "Nave Batedora ET", "Alien Scout Ship","Nave Exploradora ET" } },
        { "catalogo.4", new[] { "Super Velocidade + Cura", "Super Speed + Heal","Velocidad + Cura" } },
        { "catalogo.5", new[] { "Mutante Alado Zumbi", "Winged Zombie Mutant","Mutante Alado Zombi" } },
        { "catalogo.6", new[] { "Zumbi", "Zombie","Zombi" } },
        { "catalogo.7", new[] { "Nuvem Tóxica + Cura Horda", "Toxic Cloud + Horde Heal","Nube Tóxica + Cura" } },
        { "catalogo.8", new[] { "Comandante Grey", "Commander Grey","Comandante Grey" } },
        { "catalogo.9", new[] { "Sobrecarga + Cura", "Overload + Heal","Sobrecarga + Cura" } },
        { "catalogo.10", new[] { "Colosso Infectado", "Infected Colossus","Coloso Infectado" } },
        { "catalogo.11", new[] { "Veneno Mortal + Regeneração", "Deadly Poison + Regeneration","Veneno + Regeneración" } },
        { "catalogo.12", new[] { "Interceptor Ciborgue", "Cyborg Interceptor","Interceptor Cíborg" } },
        { "catalogo.13", new[] { "Mecha", "Mecha","Mecha" } },
        { "catalogo.14", new[] { "Propulsão Máxima + Reparo", "Maximum Propulsion + Repair","Impulso + Reparo" } },
        { "catalogo.15", new[] { "Rainha Enxame", "Swarm Queen","Reina Enjambre" } },
        { "catalogo.16", new[] { "Esporos Ácidos + Cura Massiva", "Acid Spores + Massive Heal","Esporas + Cura Total" } },
        { "catalogo.17", new[] { "Arconte Plasmático", "Plasma Archon","Arconte Plasmático" } },
        { "catalogo.18", new[] { "Fúria de Plasma + Escudo", "Plasma Fury + Shield","Furia Plasma + Escudo" } },
        { "catalogo.19", new[] { "Titã Mecânico X-9", "Mechanical Titan X-9","Titán Mecánico X-9" } },
        { "catalogo.20", new[] { "Blindagem Pesada + Reparo", "Heavy Armor + Repair","Blindaje + Reparo" } },
        { "catalogo.21", new[] { "Imperador Galáctico", "Galactic Emperor","Emperador Galáctico" } },
        { "catalogo.22", new[] { "Supremo", "Supreme","Supremo" } },
        { "catalogo.23", new[] { "Poder Supremo", "Supreme Power","Poder Supremo" } },
        { "catalogo.24", new[] { "Carmesim", "Crimson","Carmesí" } },
        { "catalogo.25", new[] { "Neon", "Neon","Neón" } },
        { "catalogo.26", new[] { "Imperial", "Imperial","Imperial" } },
        { "catalogo.27", new[] { "Soldado Recruta", "Recruit Soldier","Soldado Recluta" } },
        { "catalogo.28", new[] { "Soldado", "Soldier","Soldado" } },
        { "catalogo.29", new[] { "Atirador Preciso", "Precision Shooter","Tirador Preciso" } },
        { "catalogo.30", new[] { "Atirador", "Shooter","Tirador" } },
        { "catalogo.31", new[] { "Tanque Blindado", "Armored Tank","Tanque Blindado" } },
        { "catalogo.32", new[] { "Tanque", "Tank","Tanque" } },
        { "catalogo.33", new[] { "Artilharia Pesada", "Heavy Artillery","Artillería Pesada" } },
        { "catalogo.34", new[] { "Artilharia", "Artillery","Artillería" } },
        { "catalogo.35", new[] { "Colosso de Cerco", "Siege Colossus","Coloso de Asedio" } },
        { "catalogo.36", new[] { "Colosso", "Colossus","Coloso" } },
        { "catalogo.37", new[] { "Corredor Mutante (Exclusivo)", "Mutant Runner (Exclusive)","Corredor Mutante (Exclusivo)" } },
        { "catalogo.38", new[] { "Corredor", "Runner","Corredor" } },
        { "catalogo.39", new[] { "Sniper Alienígena", "Alien Sniper","Sniper Alienígena" } },
        { "catalogo.40", new[] { "Sniper ET", "Alien Sniper","Sniper ET" } },
        { "catalogo.41", new[] { "Walker de Plasma", "Plasma Walker","Walker de Plasma" } },
        { "catalogo.42", new[] { "Walker", "Walker","Walker" } },
        { "catalogo.43", new[] { "Canhão Orbital", "Orbital Cannon","Cañón Orbital" } },
        { "catalogo.44", new[] { "Orbital", "Orbital","Orbital" } },
        { "catalogo.45", new[] { "Titã Destruidor", "Destroyer Titan","Titán Destructor" } },
        { "catalogo.46", new[] { "Titã", "Titan","Titán" } },
        { "catalogo.47", new[] { "Rover Blindado", "Armored Rover","Rover Blindado" } },
        { "catalogo.48", new[] { "Rover", "Rover","Rover" } },
        { "catalogo.49", new[] { "Caminhão Médico", "Medic Truck","Camión Médico" } },
        { "catalogo.50", new[] { "Médico", "Medic","Médico" } },
        { "catalogo.51", new[] { "Suporte", "Support","Apoyo" } },
        { "catalogo.52", new[] { "ET", "Alien","ET" } },
        { "catalogo.53", new[] { "Torre Fixa", "Fixed Turret","Torre Fija" } },
        { "catalogo.54", new[] { "Torre", "Turret","Torre" } },
        { "catalogo.55", new[] { "Gerador de Energia", "Energy Generator","Generador de Energía" } },
        { "catalogo.56", new[] { "Gerador", "Generator","Generador" } },
        { "catalogo.57", new[] { "Estrutura", "Structure","Estructura" } },
        { "maiusc.VANGUARDA ESTELAR", new[] { "VANGUARDA ESTELAR", "STELLAR VANGUARD","VANGUARDIA ESTELAR" } },
        { "maiusc.SOLDADO RECRUTA", new[] { "SOLDADO RECRUTA", "RECRUIT SOLDIER","SOLDADO RECLUTA" } },
        { "maiusc.CAMINHÃO MÉDICO", new[] { "CAMINHÃO MÉDICO", "MEDIC TRUCK","CAMIÓN MÉDICO" } },
        { "maiusc.TORRE FIXA", new[] { "TORRE FIXA", "FIXED TURRET","TORRE FIJA" } },
        { "maiusc.GERADOR DE ENERGIA", new[] { "GERADOR DE ENERGIA", "ENERGY GENERATOR","GENERADOR DE ENERGÍA" } },
        { "maiusc.ESTRUTURA", new[] { "ESTRUTURA", "STRUCTURE","ESTRUCTURA" } },
        { "maiusc.AVANÇADO", new[] { "AVANÇADO", "ADVANCED","AVANZADO" } },
        { "conq.descPre0", new[] { "Derrote ", "Destroy ","Derrota " } },
        { "conq.descSuf0", new[] { " bases (postos neutros/inimigos + central)", " bases (neutral/enemy outposts + central)"," bases (puestos neutros/enemigos + central)" } },
        { "conq.descPre1", new[] { "Vença ", "Win ","Gana " } },
        { "conq.descSuf1", new[] { " partidas", " matches"," partidas" } },
        { "conq.descSuf2", new[] { " partidas seguidas", " matches in a row"," partidas seguidas" } },
        { "conq.descSuf3", new[] { " partidas no modo Livre", " matches in Free mode"," partidas en modo Libre" } },
        { "conq.descSuf4", new[] { " fases da Campanha (vale repetir)", " Campaign stages (replays count)"," fases de la Campaña (vale repetir)" } },
        { "conq.descPre5", new[] { "Complete ", "Complete ","Completa " } },
        { "conq.descSuf5", new[] { " fases distintas da Campanha (de 30)", " distinct Campaign stages (of 30)"," fases distintas de la Campaña (de 30)" } },
        { "conq.descPre6", new[] { "Chegue à onda ", "Reach wave ","Llega a la oleada " } },
        { "conq.descSuf6", new[] { " no modo Sobrevivência", " in Survival mode"," en modo Supervivencia" } },
        { "conq.descPre7", new[] { "Vença a Sobrevivência ", "Win Survival ","Gana la Supervivencia " } },
        { "conq.descSuf7", new[] { " vez(es) (todas as ondas)", " time(s) (all waves)"," vez/veces (todas las oleadas)" } },
        { "conq.descSuf8", new[] { " postos avançados neutros", " neutral outposts"," puestos avanzados neutros" } },
        { "conq.descPre9", new[] { "Retome ", "Retake ","Recupera " } },
        { "conq.descSuf9", new[] { " postos avançados do inimigo", " enemy outposts"," puestos avanzados del enemigo" } },
        { "conq.descPre10", new[] { "Derrube ", "Destroy ","Derriba " } },
        { "conq.descSuf10", new[] { " base(s) central(is) inimiga(s)", " enemy central base(s)"," base(s) central(es) enemiga(s)" } },
        { "conq.descPre11", new[] { "Crie ", "Create ","Crea " } },
        { "conq.descSuf11", new[] { " tropas na base central", " troops at the central base"," tropas en la base central" } },
        { "conq.descSuf12", new[] { " tropas inimigas", " enemy troops"," tropas enemigas" } },
        { "conq.descSuf13", new[] { " guardas de postos neutros", " neutral outpost guards"," guardias de puestos neutros" } },
        { "conq.descPre14", new[] { "Derrube a nave inimiga ", "Shoot down the enemy ship ","Derriba la nave enemiga " } },
        { "conq.descSuf14", new[] { " vez(es)", " time(s)"," vez/veces" } },
        { "conq.descPre15", new[] { "Use os poderes da nave ", "Use ship powers ","Usa los poderes de la nave " } },
        { "conq.descSuf15", new[] { " vezes", " times"," veces" } },
        { "conq.descPre16", new[] { "Cure ", "Heal ","Cura " } },
        { "conq.descSuf16", new[] { " de vida com o Caminhão Médico", " health with the Medic Truck"," de vida con el Camión Médico" } },
        { "conq.descPre17", new[] { "Evolua bases ", "Upgrade bases ","Mejora bases " } },
        { "conq.descPre18", new[] { "Ganhe ", "Earn ","Gana " } },
        { "conq.descSuf18", new[] { " moedas no total (prêmios de partida)", " coins in total (match rewards)"," monedas en total (premios de partida)" } },
        { "conq.descPre19", new[] { "Tenha ", "Own ","Ten " } },
        { "conq.descSuf19", new[] { " naves/personagens (compra real)", " ships/characters (real purchase)"," naves/personajes (compra real)" } },
        { "conq.niveisProximo", new[] { " níveis • próximo Nv. ", " levels • next Lv. "," niveles • siguiente Nv. " } },
        { "conq.concluidaCheck", new[] { "✓ CONCLUÍDA", "✓ COMPLETED","✓ COMPLETADO" } },
        { "prog.xpMais", new[] { " XP, +", " XP, +"," XP, +" } },
        { "geral.moedasCap", new[] { " Moedas", " Coins"," Monedas" } },
        { "modo.campanhaMin", new[] { "Campanha", "Campaign","Campaña" } },
        { "modo.sobrevMin", new[] { "Sobrevivência", "Survival","Supervivencia" } },
        { "modo.livreMin", new[] { "Livre", "Free","Libre" } },
        { "hud.radar", new[] { "RADAR: Você(Ciano) | Bases | Tropas", "RADAR: You(Cyan) | Bases | Troops","RADAR: Tú(Cian) | Bases | Tropas" } },
        { "bolsa.alcanceEsp", new[] { "Alcance ", "Range ","Alcance " } },
        { "bolsa.velEsp", new[] { "   •  VEL  ", "   •  SPD  ","   •  VEL  " } },
        { "prep.posicaoSo", new[] { "POSIÇÃO", "SLOT","POSICIÓN" } },
        { "prep.modoFacilSo", new[] { "MODO FÁCIL", "EASY MODE","MODO FÁCIL" } },
        { "prep.modoNormalSo", new[] { "MODO NORMAL", "NORMAL MODE","MODO NORMAL" } },
        { "prep.modoAvancadoSo", new[] { "MODO AVANÇADO", "ADVANCED MODE","MODO AVANZADO" } },
        { "prep.vitoriaMais", new[] { "Vitória: +", "Victory: +","Victoria: +" } },
        { "titulo.pressioneA", new[] { "Pressione [A] para iniciar", "Press [A] to start","Pulsa [A] para empezar" } },
        { "titulo.pressioneEnter", new[] { "Pressione [Enter] para iniciar", "Press [Enter] to start","Pulsa [Enter] para empezar" } },
        { "prep.frentesMaiusc", new[] { "FRENTES", "FRONTS","FRENTES" } },
        { "prep.cercoPadraoMaiusc", new[] { "CERCO PADRÃO", "STANDARD SIEGE","ASEDIO ESTÁNDAR" } },
        { "prep.calorMaiusc", new[] { "CALOR INTENSO", "INTENSE HEAT","CALOR INTENSO" } },
        { "prep.gravidadeMaiusc", new[] { "BAIXA GRAVIDADE", "LOW GRAVITY","BAJA GRAVEDAD" } },
        { "prep.nevoaMaiusc", new[] { "NÉVOA TÓXICA", "TOXIC FOG","NIEBLA TÓXICA" } },
        { "prep.cercoExtremoMaiusc", new[] { "CERCO EXTREMO", "EXTREME SIEGE","ASEDIO EXTREMO" } },
        { "conq.familiasNv", new[] { "/20 famílias no Nv. 5)", "/20 families at Lv. 5)","/20 familias en Nv. 5)" } },
        { "opcoes.secaoIdioma", new[] { "IDIOMA / LANGUAGE", "IDIOMA / LANGUAGE","IDIOMA / LANGUAGE" } },
        // Disparos por personagem (23/12): nomes do tiro/Poder 1/
        // Poder 2 do catalogo; o resumo composto da Bolsa
        // ("tiro | Poder 1 | Poder 2") traduz por fragmentos.
        { "disparo.0.tiro", new[] { "Pulso Duplo Paralelo", "Twin Parallel Pulse","Pulso Doble Paralelo" } },
        { "disparo.0.poder1", new[] { "Leque Estelar", "Stellar Fan","Abanico Astral" } },
        { "disparo.0.poder2", new[] { "Turbo + Cura", "Turbo + Heal","Turbo + Cura" } },
        { "disparo.1.tiro", new[] { "Agulha ET Perseguidora", "Homing Alien Needle","Aguja Perseguidora" } },
        { "disparo.1.poder1", new[] { "Enxame Guiado", "Guided Swarm","Enjambre Guiado" } },
        { "disparo.1.poder2", new[] { "Voo + Cura", "Flight + Heal","Vuelo + Cura" } },
        { "disparo.2.tiro", new[] { "Cuspe Tóxico em Área", "Toxic Area Spit","Escupitajo Tóxico" } },
        { "disparo.2.poder1", new[] { "Cuspe Nuvem", "Spit Cloud","Escupe Nube" } },
        { "disparo.2.poder2", new[] { "Nuvem Tóxica", "Toxic Cloud","Nube Tóxica" } },
        { "disparo.3.tiro", new[] { "Raio Psiônico Perfurante", "Piercing Psionic Beam","Rayo Psiónico Perforante" } },
        { "disparo.3.poder1", new[] { "Lanças Mentais", "Mind Lances","Lanzas Mentales" } },
        { "disparo.3.poder2", new[] { "Sobrecarga", "Overload","Sobrecarga" } },
        { "disparo.4.tiro", new[] { "Bola Infectada Pesada", "Heavy Infected Ball","Bola Infectada Pesada" } },
        { "disparo.4.poder1", new[] { "Bola Infectada", "Infected Ball","Bola Infectada" } },
        { "disparo.4.poder2", new[] { "Veneno Mortal", "Deadly Poison","Veneno Mortal" } },
        { "disparo.5.tiro", new[] { "Rajada Ciborgue", "Cyborg Burst","Ráfaga Cíborg" } },
        { "disparo.5.poder1", new[] { "Rajada Total", "Full Burst","Ráfaga Total" } },
        { "disparo.5.poder2", new[] { "Propulsão Máx.", "Max Propulsion","Propulsión Máx." } },
        { "disparo.6.tiro", new[] { "Esporo Ondulante Fragmentável", "Wavy Fragmenting Spore","Espora Ondulante Fragmentable" } },
        { "disparo.6.poder1", new[] { "Chuva Esporos", "Spore Rain","Lluvia Esporas" } },
        { "disparo.6.poder2", new[] { "Esporo Ácido", "Acid Spore","Espora Ácida" } },
        { "disparo.7.tiro", new[] { "Arco de Plasma em Cadeia", "Chain Plasma Arc","Arco de Plasma en Cadena" } },
        { "disparo.7.poder1", new[] { "Tempestade", "Tempest","Tempestad" } },
        { "disparo.7.poder2", new[] { "Fúria Plasma", "Plasma Fury","Furia Plasma" } },
        { "disparo.8.tiro", new[] { "Canhão de Trilho X-9", "X-9 Rail Cannon","Cañón de Riel X-9" } },
        { "disparo.8.poder1", new[] { "Tiro de Cerco", "Siege Shot","Disparo Asedio" } },
        { "disparo.8.poder2", new[] { "Blindagem X-9", "X-9 Armor","Blindaje X-9" } },
        { "disparo.9.tiro", new[] { "Lança Imperial Perseguidora", "Homing Imperial Lance","Lanza Imperial Perseguidora" } },
        { "disparo.9.poder1", new[] { "Decreto Real", "Royal Decree","Decreto Real" } },
        { "disparo.9.poder2", new[] { "Poder Supremo", "Supreme Power","Poder Supremo" } },
        // Desafios diários (24/12): topo da aba CONQUISTAS +
        // toast; nome/descrição por id do ProgressoOrbit.
        { "desafio.titulo", new[] { "DESAFIOS DE HOJE", "TODAY'S CHALLENGES","DESAFÍOS DE HOY" } },
        { "desafio.subtitulo", new[] { "Novos desafios amanhã • progresso só de hoje", "New challenges tomorrow • today's progress only","Nuevos desafíos mañana • progreso solo de hoy" } },
        { "desafio.concluido", new[] { "✓ CUMPRIDO", "✓ DONE","✓ CUMPLIDO" } },
        { "desafio.toast", new[] { "DESAFIO CUMPRIDO: {0}  (+{1} XP, +{2} moedas no saldo)", "CHALLENGE DONE: {0}  (+{1} XP, +{2} coins to balance)","DESAFÍO CUMPLIDO: {0}  (+{1} XP, +{2} monedas al saldo)" } },
        { "desafio.vencer_partidas.nome", new[] { "Dia de Vitória", "Winning Day","Día de Victoria" } },
        { "desafio.vencer_partidas.desc", new[] { "Vença {0} partidas hoje", "Win {0} matches today","Gana {0} partidas hoy" } },
        { "desafio.dominar_postos.nome", new[] { "Dominador de Postos", "Outpost Dominator","Dominador de Puestos" } },
        { "desafio.dominar_postos.desc", new[] { "Domine {0} postos avançados hoje", "Capture {0} outposts today","Captura {0} puestos avanzados hoy" } },
        { "desafio.criar_tropas.nome", new[] { "Fábrica de Tropas", "Troop Factory","Fábrica de Tropas" } },
        { "desafio.criar_tropas.desc", new[] { "Crie {0} tropas hoje", "Create {0} troops today","Crea {0} tropas hoy" } },
        { "desafio.derrotar_inimigos.nome", new[] { "Caçada do Dia", "Hunt of the Day","Cacería del Día" } },
        { "desafio.derrotar_inimigos.desc", new[] { "Derrote {0} tropas inimigas hoje", "Defeat {0} enemy troops today","Derrota {0} tropas enemigas hoy" } },
        { "desafio.usar_poderes.nome", new[] { "Poder em Uso", "Power in Use","Poder en Uso" } },
        { "desafio.usar_poderes.desc", new[] { "Use os poderes da nave {0} vezes hoje", "Use ship powers {0} times today","Usa los poderes de la nave {0} veces hoy" } },
        { "desafio.curar_medico.nome", new[] { "Plantão Médico", "Medic Shift","Turno Médico" } },
        { "desafio.curar_medico.desc", new[] { "Cure {0} de vida com o Caminhão Médico hoje", "Heal {0} health with the Medic Truck today","Cura {0} de vida con el Camión Médico hoy" } },
        { "desafio.evoluir_bases.nome", new[] { "Obras do Dia", "Works of the Day","Obras del Día" } },
        { "desafio.evoluir_bases.desc", new[] { "Evolua bases {0} vezes hoje", "Upgrade bases {0} times today","Mejora bases {0} veces hoy" } },
        { "desafio.vencer_livre.nome", new[] { "Dono do Campo Hoje", "Field Owner Today","Dueño del Campo Hoy" } },
        { "desafio.vencer_livre.desc", new[] { "Vença {0} partidas no modo Livre hoje", "Win {0} Free mode matches today","Gana {0} partidas en modo Libre hoy" } },
        { "desafio.vencer_fases.nome", new[] { "Rota da Campanha", "Campaign Route","Ruta de la Campaña" } },
        { "desafio.vencer_fases.desc", new[] { "Vença {0} fases da Campanha hoje", "Win {0} Campaign stages today","Gana {0} fases de la Campaña hoy" } },
        { "desafio.derrubar_nave.nome", new[] { "Caçador de Comandante", "Commander Hunter","Cazador de Comandante" } },
        { "desafio.derrubar_nave.desc", new[] { "Derrube a nave inimiga {0} vezes hoje", "Shoot down the enemy ship {0} times today","Derriba la nave enemiga {0} veces hoy" } },
        { "desafio.guardas_neutros.nome", new[] { "Limpa de Guardas", "Guard Cleanup","Limpieza de Guardias" } },
        { "desafio.guardas_neutros.desc", new[] { "Derrote {0} guardas de postos neutros hoje", "Defeat {0} neutral outpost guards today","Derrota {0} guardias de puestos neutros hoy" } },
        { "desafio.jogar_partidas.nome", new[] { "Presença em Campo", "Field Presence","Presencia en el Campo" } },
        { "desafio.jogar_partidas.desc", new[] { "Jogue {0} partidas hoje (vitória ou derrota)", "Play {0} matches today (win or lose)","Juega {0} partidas hoy (victoria o derrota)" } },
    };
}
