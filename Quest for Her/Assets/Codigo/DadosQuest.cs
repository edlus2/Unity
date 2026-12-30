using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Dados, catalogos e regras numericas do Quest for Her (Lote 2).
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
        ChefeFinal,
        // Lote 13: vilarejo simples dentro de uma regiao (5 por
        // regiao 1..5), cada um com chefe local. Nao confundir
        // com Vilarejo (o Inicial, no centro do mapa).
        VilarejoLocal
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
        // Lote 13: indice 0..4 do vilarejo local dentro da regiao
        // (tipo VilarejoLocal); -1 nas demais casas. Aponta para
        // Catalogo.Vilarejos[(regiao-1)*5 + vilarejo].
        public int vilarejo = -1;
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
        // v6 (Lote 9): conquistas. v7 (Lote 10): tutorial de dicas.
        // v9 (Lote 13): mapa espalhado com ids novos + vilarejos
        // locais (migracao no CarregarSave volta a posicao ao
        // vilarejo e marca vilarejos de regiao com chave).
        // Campos novos sao aditivos; save antigo sem eles carrega
        // com os padroes e o Normalizar recria/completa as listas
        // (sem transformar dado nenhum).
        public int versao = 9;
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
        // Lote 14: nao ha cajado (so arma, escudo e roupa). Os
        // campos cajadoNivel/equipCajado ficam no save SO para o
        // JSON antigo carregar sem erro; ninguem le o valor e o
        // Normalizar zera equipCajado e tira os ids 30-39 da
        // lista. Nao renumerar nada: arma 0-9, escudo 10-19 e
        // roupa 20-29 continuam os mesmos ids de sempre.
        public int cajadoNivel;
        public int armaduraNivel;
        // Lote 3: equipamentos colecionaveis da Bolsa. ids do catalogo
        // (slot*10 + tier): 0-9 armas, 10-19 escudos, 20-29 roupas
        // (30 pecas, Lote 14). armaNivel etc. ficam so para migrar
        // save antigo.
        public List<int> equipamentos = new List<int> { 0, 10, 20 };
        public int equipArma = 0;
        public int equipEscudo = 10;
        public int equipRoupa = 20;
        public int equipCajado = -1; // legado, ver acima
        // Ate o Lote 3: uma missao por vez, paga sozinha ao completar.
        // Ficam so para migrar o save antigo sem perder progresso.
        public int missaoAtual = -1;
        public int missaoProgresso;
        public List<bool> missoesFeitas = new List<bool> { false, false, false, false, false, false };
        // Lote 4: quadro da taverna com 3 ofertas, ate 2 missoes ativas
        // (listas paralelas id/progresso) e entrega na taverna.
        public List<int> missoesAtivas = new List<int>();
        public List<int> missoesProgresso = new List<int>();
        public List<int> missoesOfertadas = new List<int>();
        public int missoesConcluidasTotal;
        // Lote 4: evento da semana (indice no catalogo + semana a que
        // pertence; semana = 1 + turnos/7) e anuncio pendente.
        public int eventoSemana = -1;
        public int semanaEvento = -1;
        public bool anuncioEventoPendente;
        public bool musicaLigada = true;
        // Anti-farm: visita/conversa so contam missao 1x por turno.
        public int ultimoTurnoVisitaVilarejo = -1;
        public int ultimoTurnoConversaCasa = -1;
        public List<int> derrotadosPorRegiao = new List<int> { 0, 0, 0, 0, 0, 0, 0 };
        public int conversasCasa;
        public int vitorias;
        public int derrotas;
        // Lote 9: contadores das conquistas que ainda nao existiam
        // (os demais reusam vitorias/nivel/chaves/arenas/missoes/
        // turnos/conversas/equipamentos/banco/derrotas/regioes).
        // Save antigo comeca do zero nestes tres: nao ha como saber
        // quantos baus/eventos/compras ja aconteceram.
        public int bausAbertos;
        public int eventosVividos;
        public int comprasFeitas;
        // Lote 9: maior nivel de conquista JA PAGO por familia
        // (0..5), na ordem de FamiliasConquistas (Conquistas.cs).
        // E o que impede recompensa duplicada ao recarregar: nivel
        // <= valor guardado nunca paga de novo. Lista curta/nula de
        // save antigo e completada no Normalizar/Conquistas.cs,
        // nunca indexada sem conferir o tamanho.
        public List<int> conquistasPagas = new List<int>();
        // Lote 10: tutorial de dicas contextuais (Tutorial.cs).
        // Bits das dicas ja aprendidas (uma por dica, na ordem do
        // Tutorial.cs) e quantas partidas o tutorial ja acompanhou
        // (teto de 3). Save antigo sem os campos carrega zerado e a
        // migracao versao < 7 marca veterano como tudo aprendido.
        public int tutorialDicasAprendidas;
        public int tutorialPartidas;
        // Lote 11: preferencias da pausa. tamanhoTexto 0=Normal
        // 1=Grande 2=Muito grande; qualidadeGrafica 0=automatica
        // 1=Baixa 2=Media 3=Alta. Save antigo carrega 0/0.
        public int tamanhoTexto;
        public int qualidadeGrafica;
        // Lote 13: vilarejos locais liberados, 25 no total
        // (indice (regiao-1)*5 + vilarejo, regioes 1..5). So com
        // os 5 de uma regiao o subchefe dela pode ser desafiado
        // (quem ja tem a chave nao precisa refazer: a migracao
        // marca os 5 e ChefeRegiaoLiberado aceita a chave).
        public List<bool> vilarejosLiberados = new List<bool>();

        public int TotalChaves
        {
            get
            {
                // O save pode vir com dados extras (por exemplo, um JSON
                // editado ou de outra versao). O jogo so tem cinco chaves:
                // entradas fora desse catalogo nao podem liberar o Portao.
                int n = 0;
                if (chaves != null)
                    for (int i = 0; i < 5 && i < chaves.Count; i++)
                        if (chaves[i]) n++;
                return n;
            }
        }

        // Leituras seguras: lista curta/nula (save antigo) nunca
        // estoura indice; retorna o padrao. O catalogo de chaves e
        // fixamente 0..4: valores excedentes no JSON sao ignorados.
        public bool TemChave(int i)
        {
            return chaves != null && i >= 0 && i < 5 &&
                   i < chaves.Count && chaves[i];
        }

        // Lote 6: regioes em ordem obrigatoria
        // 1 Vulcao -> 2 Deserto -> 3 Ilhas -> 4 Floresta -> 5 Gelo
        // -> Portao das 5 Chaves/Sombras. Vilarejo (0) sempre livre e
        // o Vulcao (1) nasce aberto. Uma regiao 2..5 esta liberada se
        // TODAS as anteriores tem chave; quem ja tem a chave da propria
        // regiao (save antigo fora de ordem) nunca fica trancado fora
        // dela. As Sombras (6) seguem a regra antiga: a rota de
        // aproximacao ate o Portao das 5 Chaves e livre e quem tranca
        // e a porta (casas alemPortao), senao nao daria para chegar
        // ao portao para abri-lo com as 5 chaves.
        public bool RegiaoLiberada(int regiao)
        {
            if (regiao <= 1 || regiao >= 6) return true;
            if (TemChave(regiao - 1)) return true;
            for (int i = 0; i < regiao - 1; i++)
                if (!TemChave(i)) return false;
            return true;
        }

        // Primeira regiao (1..5) ainda sem chave: e o objetivo atual.
        // Retorna 6 quando as 5 chaves ja foram conquistadas.
        public int ProximaRegiao()
        {
            for (int regiao = 1; regiao <= 5; regiao++)
                if (!TemChave(regiao - 1)) return regiao;
            return 6;
        }

        // Indice (0..4) da primeira chave que falta para entrar na
        // regiao, ou -1 se ela ja estiver liberada.
        public int ChaveQueFaltaPara(int regiao)
        {
            if (RegiaoLiberada(regiao)) return -1;
            for (int i = 0; i < regiao - 1 && i < 5; i++)
                if (!TemChave(i)) return i;
            return -1;
        }

        public bool TemHabilidade(int i)
        {
            return habilidades != null && i >= 0 &&
                   i < habilidades.Count && habilidades[i];
        }

        // Lote 13: vilarejos locais (5 por regiao 1..5).
        public bool VilarejoLiberado(int regiao, int vilarejo)
        {
            if (regiao < 1 || regiao > 5 || vilarejo < 0 || vilarejo > 4)
                return false;
            if (TemChave(regiao - 1)) return true;
            int indice = (regiao - 1) * 5 + vilarejo;
            return vilarejosLiberados != null &&
                   indice < vilarejosLiberados.Count &&
                   vilarejosLiberados[indice];
        }

        public int VilarejosLiberadosNaRegiao(int regiao)
        {
            if (regiao < 1 || regiao > 5) return 0;
            if (TemChave(regiao - 1)) return 5;
            int n = 0;
            for (int i = 0; i < 5; i++)
                if (VilarejoLiberado(regiao, i)) n++;
            return n;
        }

        public int TotalVilarejosLiberados()
        {
            int n = 0;
            for (int regiao = 1; regiao <= 5; regiao++)
                n += VilarejosLiberadosNaRegiao(regiao);
            return n;
        }

        // Subchefe so pode ser desafiado com os 5 vilarejos da
        // regiao liberados (ou com a chave ja conquistada).
        public bool ChefeRegiaoLiberado(int regiao)
        {
            if (regiao < 1 || regiao > 5) return true;
            return TemChave(regiao - 1) ||
                   VilarejosLiberadosNaRegiao(regiao) >= 5;
        }

        public int QtdItem(int i)
        {
            return itens != null && i >= 0 && i < itens.Count ? itens[i] : 0;
        }

        // Garante tamanhos das listas mesmo se o save vier de versao antiga.
        public void Normalizar()
        {
            // Save de lote antigo pode vir com lista nula/curta:
            // recria e completa em vez de estourar indice depois.
            Garantir(ref itens, 5, 0);
            Garantir(ref chaves, 5, false);
            Garantir(ref arenas, 5, false);
            Garantir(ref habilidades, 5, false);
            Garantir(ref vilarejosLiberados, 25, false);
            heroi = Mathf.Clamp(heroi, 0, 1);
            if (missoesFeitas == null) missoesFeitas = new List<bool>();
            Garantir(ref missoesFeitas, Catalogo.Missoes.Length, false);
            if (missoesAtivas == null) missoesAtivas = new List<int>();
            if (missoesProgresso == null) missoesProgresso = new List<int>();
            if (missoesOfertadas == null) missoesOfertadas = new List<int>();
            // Ativas: ids validos, sem repetir, no maximo 2, progresso
            // paralelo sempre do mesmo tamanho e nunca negativo.
            var ativasOk = new List<int>();
            var progressoOk = new List<int>();
            for (int i = 0; i < missoesAtivas.Count && ativasOk.Count < 2; i++)
            {
                int id = missoesAtivas[i];
                if (id < 0 || id >= Catalogo.Missoes.Length) continue;
                if (ativasOk.Contains(id)) continue;
                ativasOk.Add(id);
                int prog = i < missoesProgresso.Count ? missoesProgresso[i] : 0;
                progressoOk.Add(Mathf.Clamp(prog, 0,
                    Catalogo.Missoes[id].quantidade));
            }
            missoesAtivas = ativasOk;
            missoesProgresso = progressoOk;
            var ofertasOk = new List<int>();
            foreach (int id in missoesOfertadas)
            {
                if (id < 0 || id >= Catalogo.Missoes.Length) continue;
                if (ofertasOk.Contains(id) || missoesAtivas.Contains(id)) continue;
                if (missoesFeitas[id] && !Catalogo.Missoes[id].repetivel) continue;
                ofertasOk.Add(id);
                if (ofertasOk.Count >= 3) break;
            }
            missoesOfertadas = ofertasOk;
            missoesConcluidasTotal = Mathf.Max(0, missoesConcluidasTotal);
            if (eventoSemana < -1 || eventoSemana >= Catalogo.EventosSemana.Length)
                eventoSemana = -1;
            Garantir(ref derrotadosPorRegiao, 7, 0);
            for (int i = 0; i < derrotadosPorRegiao.Count; i++)
                derrotadosPorRegiao[i] = Mathf.Max(0, derrotadosPorRegiao[i]);
            // Tetos generosos contra save editado/corrompido:
            // nivel gigante transborda 100*nivel e trava o laco
            // de level-up; xp/itens negativos quebram loja e HUD.
            nivel = Mathf.Clamp(nivel, 1, 1000);
            xp = Mathf.Clamp(xp, 0, 100 * nivel);
            for (int i = 0; i < itens.Count; i++)
                itens[i] = Mathf.Clamp(itens[i], 0, 999);
            ouro = Mathf.Clamp(ouro, 0, 9999999);
            banco = Mathf.Clamp(banco, 0, 9999999);
            // Lote 9: contadores nunca negativos e lista de niveis
            // pagos sempre existente, com valores presos em 0..5.
            // Completar ate o numero de familias e papel do
            // Conquistas.cs (quem conhece o catalogo de familias).
            turnos = Mathf.Max(0, turnos);
            // Anti-farm/evento presos ao relogio real: save editado
            // com ultimoTurno alem dos turnos travava visita e
            // conversa p/ missao ate os turnos alcancarem o valor.
            ultimoTurnoVisitaVilarejo = Mathf.Clamp(
                ultimoTurnoVisitaVilarejo, -1, turnos);
            ultimoTurnoConversaCasa = Mathf.Clamp(
                ultimoTurnoConversaCasa, -1, turnos);
            semanaEvento = Mathf.Clamp(semanaEvento, -1,
                                       1 + turnos / 7);
            conversasCasa = Mathf.Max(0, conversasCasa);
            vitorias = Mathf.Max(0, vitorias);
            derrotas = Mathf.Max(0, derrotas);
            bausAbertos = Mathf.Max(0, bausAbertos);
            eventosVividos = Mathf.Max(0, eventosVividos);
            comprasFeitas = Mathf.Max(0, comprasFeitas);
            if (conquistasPagas == null)
            {
                Debug.LogWarning("[Quest] save com conquistasPagas nula " +
                                 "recriada.");
                conquistasPagas = new List<int>();
            }
            for (int i = 0; i < conquistasPagas.Count; i++)
                conquistasPagas[i] = Mathf.Clamp(conquistasPagas[i], 0, 5);
            // Lote 10: bits do tutorial presos nas 9 dicas e
            // partidas nunca negativas (save editado/corrompido nao
            // revive dica nem estoura o teto para tras).
            tutorialDicasAprendidas &= (1 << 9) - 1;
            tutorialPartidas = Mathf.Clamp(tutorialPartidas, 0, 999);
            if (equipamentos == null) equipamentos = new List<int>();
            // Lote 14 (migracao sem cajado): id fora do catalogo
            // atual (30-39 do cajado antigo, negativo, editado)
            // sai da lista e repetido nao infla a colecao x/30.
            // Idempotente: rodar de novo nao muda mais nada, e a
            // peca equipada dos 3 slots continua a mesma.
            var equipamentosOk = new List<int>();
            foreach (int id in equipamentos)
                if (id >= 0 && id < Catalogo.Equipamentos.Length &&
                    !equipamentosOk.Contains(id))
                    equipamentosOk.Add(id);
            equipamentos = equipamentosOk;
            // Peca inicial de cada slot sempre na Bolsa.
            for (int slot = 0; slot < 3; slot++)
                if (!equipamentos.Contains(slot * 10)) equipamentos.Add(slot * 10);
            equipArma = GarantirEquipado(equipArma, 0);
            equipEscudo = GarantirEquipado(equipEscudo, 1);
            equipRoupa = GarantirEquipado(equipRoupa, 2);
            equipCajado = -1; // legado do save antigo, sem uso
            tamanhoTexto = Mathf.Clamp(tamanhoTexto, 0, 2);
            qualidadeGrafica = Mathf.Clamp(qualidadeGrafica, 0, 3);
        }

        int GarantirEquipado(int id, int slot)
        {
            if (id >= slot * 10 && id < slot * 10 + 10 &&
                equipamentos.Contains(id))
                return id;
            int melhor = slot * 10;
            foreach (int possuido in equipamentos)
                if (possuido >= slot * 10 && possuido < slot * 10 + 10 &&
                    possuido > melhor)
                    melhor = possuido;
            return melhor;
        }

        static void Garantir<T>(ref List<T> lista, int tamanho, T padrao)
        {
            if (lista == null)
            {
                Debug.LogWarning("[Quest] save com lista nula recriada " +
                                 "(tamanho " + tamanho + ").");
                lista = new List<T>();
            }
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

    // Peca de equipamento colecionavel da Bolsa (Lote 3).
    // slot: 0 arma, 1 escudo, 2 roupa/armadura (Lote 14: sem cajado).
    public class EquipDef
    {
        public int id;
        public int slot;
        public int tier;           // 0..9, escada de poder
        public string nome;
        public string descricao;
        public int ataque;
        public int defesa;
        public int magia;
        public int hpBonus;
        public int preco;
        public Color cor;          // cor principal da peca no heroi
        public Color corDetalhe;   // gema/emblema/filete da peca
        // Lote 10: modelo 3D proprio de cada peca. O Edlu gera o
        // boneco do heroi SEM arma e cada peca separada no Tripo;
        // o jogo encaixa a peca no socket da mao/costas/corpo.
        // modelo = nome exato do FBX sem ".fbx" (ex.:
        // "Arma_2_LaminaDoVulcao"); pasta = subpasta de
        // Assets/Resources/Modelos3D/Equipamentos/. Sem o FBX, o
        // ModelosQuest monta a peca provisoria por codigo com a
        // forma/cor desta peca - trocar e so jogar o FBX na pasta.
        public string modelo;
        public string pasta;
        // Socket onde a peca encaixa no heroi:
        // "SocketMaoDireita" (arma, nos dois herois),
        // "SocketMaoEsquerda" (escudo) ou "SocketCorpo"
        // (roupa: capa/manto/armadura sobreposta). Ver
        // ModelosQuest.AplicarEquipamento e o LEIA-ME de
        // Modelos3D/Equipamentos.
        public string socket;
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
        public int acessorio;      // visual provisorio: 0 nenhum, 1 chifres, 2 crista,
                                   // 3 cristal, 4 chapeu, 5 orelhas, 6 tentaculos,
                                   // 7 cauda longa, 8 asas pequenas

        public MonstroDef(string nome, int forma, Color cor, Color detalhe, int hp,
                          int ataque, int defesa, int xp, int ouroMin, int ouroMax,
                          int fraqueza, float chanceVeneno, string modelo,
                          int acessorio = 0, float escalaModelo = 1f)
        {
            this.nome = nome; this.forma = forma; this.cor = cor; this.detalhe = detalhe;
            this.hp = hp; this.ataque = ataque; this.defesa = defesa; this.xp = xp;
            this.ouroMin = ouroMin; this.ouroMax = ouroMax; this.fraqueza = fraqueza;
            this.chanceVeneno = chanceVeneno; this.modelo = modelo;
            this.acessorio = acessorio;
            this.escala = escalaModelo;
        }
    }

    // Lote 13: vilarejo simples de uma regiao + chefe local
    // (mini-chefe). A ordem no Catalogo.Vilarejos e (regiao-1)*5 +
    // indice da casa no mapa.json (campo vilarejo), do mais perto
    // da entrada ao mais fundo da regiao.
    public class VilarejoDef
    {
        public string nome;
        public MonstroDef chefe;
        public int itemRecompensa;   // indice em Catalogo.Itens
        public VilarejoDef(string nome, MonstroDef chefe,
                           int itemRecompensa)
        {
            this.nome = nome;
            this.chefe = chefe;
            this.itemRecompensa = itemRecompensa;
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
        // 0 derrotar monstros, 1 vencer arena, 2 obter chave,
        // 3 abrir baus, 4 conversar em casa, 5 visitar o vilarejo,
        // 6 coletar ouro (batalhas, baus e eventos)
        public int tipo;
        public int regiaoAlvo;     // 0 = qualquer regiao
        public int quantidade;
        public int recompensaOuro;
        public int recompensaItem; // indice no catalogo de itens, -1 = nenhum
        public int recompensaEquipBonus; // -1 = sem equipamento; senao
                                   // bonus de tier ao sortear a peca
        public bool repetivel;     // volta ao quadro depois de entregue
        public MissaoDef(string nome, string descricao, int tipo, int regiaoAlvo,
                         int quantidade, int recompensaOuro, int recompensaItem,
                         int recompensaEquipBonus = -1, bool repetivel = true)
        {
            this.nome = nome; this.descricao = descricao; this.tipo = tipo;
            this.regiaoAlvo = regiaoAlvo; this.quantidade = quantidade;
            this.recompensaOuro = recompensaOuro; this.recompensaItem = recompensaItem;
            this.recompensaEquipBonus = recompensaEquipBonus;
            this.repetivel = repetivel;
        }
    }

    // Evento da semana (Lote 4): um por semana, anunciado em painel,
    // efeito real enquanto durar. ids estaveis (save guarda o indice).
    public class EventoSemanaDef
    {
        public string nome;
        public string descricao;   // efeito, em linguagem de jogador
        public string icone;       // letra/simbolo curto para o HUD
        public Color cor;
        public EventoSemanaDef(string nome, string descricao, string icone, Color cor)
        {
            this.nome = nome; this.descricao = descricao;
            this.icone = icone; this.cor = cor;
        }
    }

    // Viajante das casas neutras (Lote 4): quem esta na casa muda por
    // casa e por semana. tipo: 0 mercador, 1 ferreira, 2 curandeira,
    // 3 bardo. Visual provisorio montado por codigo no jogo.
    public class ViajanteDef
    {
        public string nome;        // nome completo, com apelido
        public string nomeCurto;   // para botao/toast
        public string oficio;
        public string fala;        // fala de chegada
        public string falaCompra;  // fala ao comprar/usar o servico
        public Color corRoupa;
        public Color corAcessorio;
        public int acessorio;      // 0 mochila, 1 martelo, 2 cruz, 3 alaude
        public ViajanteDef(string nome, string nomeCurto, string oficio,
                           string fala, string falaCompra,
                           Color corRoupa, Color corAcessorio, int acessorio)
        {
            this.nome = nome; this.nomeCurto = nomeCurto; this.oficio = oficio;
            this.fala = fala; this.falaCompra = falaCompra;
            this.corRoupa = corRoupa; this.corAcessorio = corAcessorio;
            this.acessorio = acessorio;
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
            "Chave de Fogo", "Chave de Areia", "Chave da Tempestade",
            "Chave da Floresta", "Chave de Gelo"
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
            new Color(0.84f, 0.68f, 0.42f), // deserto
            new Color(0.16f, 0.45f, 0.75f), // ilhas (mar)
            new Color(0.18f, 0.50f, 0.26f), // floresta
            new Color(0.70f, 0.82f, 0.94f), // gelo
            new Color(0.30f, 0.26f, 0.42f)  // sombras
        };

        // Recompensa unica de cada arena (indice 0..4 = regioes 1..5)
        public static readonly string[] NomesRecompensaArena =
        {
            "Espada de Lava + Resistência ao Fogo",
            "Botas do Passo Leve",
            "Bênção das Marés + Amuleto da Tempestade",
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

        // Equipamentos do ferreiro: 3 pecas x niveis 0..5 (provisorio,
        // legado; o catalogo colecionavel abaixo e o que vale)
        public static readonly string[] NomesPeca = { "Arma", "Escudo", "Roupa" };
        public static readonly string[,] NomesEquipamento =
        {
            { "Espada de Madeira", "Espada Curta", "Espada de Ferro", "Espada de Aço", "Espada Rúnica", "Espada Real" },
            { "Escudo de Madeira", "Escudo Reforçado", "Escudo de Ferro", "Escudo de Aço", "Escudo Rúnico", "Escudo Real" },
            { "Roupa de Viagem", "Armadura de Couro", "Couro Reforçado", "Cota de Malha", "Armadura de Placas", "Armadura Real" }
        };
        public static readonly int[,] BonusEquipamento =
        {
            { 0, 3, 6, 10, 15, 21 },   // arma -> ataque
            { 1, 3, 5, 8, 11, 15 },    // escudo -> defesa
            { 0, 2, 4, 7, 10, 14 }     // armadura -> defesa
        };
        // preco para subir DO nivel i para i+1
        public static readonly int[] PrecoUpgrade = { 80, 180, 350, 650, 1100 };

        // ----- Equipamentos colecionaveis (Lote 3) -----
        // 10 pecas por slot em escada de poder, nomes por elemento/
        // regiao. Lote 14: 3 slots (arma/escudo/roupa), 30 pecas;
        // ids slot*10+tier sem renumerar (save antigo mantem as
        // pecas 0-29 e perde so as 30-39 do cajado, no Normalizar).
        public static readonly string[] NomesSlotEquip =
            { "Armas", "Escudos", "Roupas" };
        public static readonly string[] NomesRaridade =
            { "Comum", "Incomum", "Raro", "Épico", "Lendário", "Mítico" };
        public static readonly Color[] CoresRaridade =
        {
            new Color(0.85f, 0.85f, 0.88f), new Color(0.45f, 0.85f, 0.45f),
            new Color(0.35f, 0.65f, 0.98f), new Color(0.72f, 0.40f, 0.98f),
            new Color(0.98f, 0.72f, 0.22f), new Color(0.98f, 0.40f, 0.55f)
        };

        public static int RaridadeDoTier(int tier)
        {
            if (tier <= 1) return 0;
            if (tier <= 3) return 1;
            if (tier <= 5) return 2;
            if (tier <= 7) return 3;
            if (tier == 8) return 4;
            return 5;
        }

        public static readonly EquipDef[] Equipamentos = CriarEquipamentos();

        static EquipDef[] CriarEquipamentos()
        {
            string[][] nomes =
            {
                new[] { "Espada de Madeira", "Espada Curta de Ferro",
                        "Lâmina do Vulcão", "Cimitarra das Dunas",
                        "Espada Coral da Tempestade", "Lâmina da Floresta Anciã",
                        "Espada de Cristal Glacial", "Espada Rúnica",
                        "Espada Real do Guardião", "Lâmina do Amanhecer" },
                new[] { "Escudo de Madeira com Coração", "Escudo Reforçado",
                        "Escudo de Basalto", "Escudo do Escaravelho Dourado",
                        "Escudo Concha da Tempestade", "Escudo de Carvalho Vivo",
                        "Escudo Glacial", "Escudo Rúnico",
                        "Escudo Real", "Escudo do Amanhecer" },
                new[] { "Roupa de Viagem", "Armadura de Couro",
                        "Manto de Cinzas", "Manto do Oásis",
                        "Capa das Marés", "Manto da Floresta",
                        "Manto de Neve Eterna", "Armadura Rúnica",
                        "Armadura Real", "Manto do Amanhecer" }
            };
            string[] origens =
            {
                "do vilarejo", "do ferreiro", "do Vulcão", "do Deserto",
                "das Ilhas da Tempestade", "da Floresta Anciã",
                "do Reino de Gelo", "das ruínas antigas",
                "da realeza", "da lenda do resgate"
            };
            int[] poder = { 0, 3, 6, 9, 12, 15, 18, 22, 27, 33 };
            int[] poderDefesa = { 1, 3, 5, 7, 9, 11, 13, 16, 19, 23 };
            int[] precos = { 0, 140, 340, 650, 1100, 1750, 2600, 3900, 5800, 8500 };
            Color[] coresTier =
            {
                new Color(0.62f, 0.45f, 0.28f), new Color(0.72f, 0.76f, 0.82f),
                new Color(0.95f, 0.42f, 0.14f), new Color(0.92f, 0.72f, 0.30f),
                new Color(0.25f, 0.62f, 0.95f), new Color(0.32f, 0.78f, 0.38f),
                new Color(0.68f, 0.90f, 1.00f), new Color(0.66f, 0.42f, 0.98f),
                new Color(0.98f, 0.80f, 0.28f), new Color(1.00f, 0.55f, 0.62f)
            };
            // Lote 10: nome exato do FBX de cada peca (sem acento,
            // numero do tier na frente, igual ao padrao do Orbit).
            // NAO renomear depois que o Edlu gerar: o codigo procura
            // exatamente este nome na pasta do slot.
            string[][] modelos =
            {
                new[] { "Arma_0_EspadaMadeira", "Arma_1_EspadaCurtaFerro",
                        "Arma_2_LaminaDoVulcao", "Arma_3_CimitarraDasDunas",
                        "Arma_4_EspadaCoralTempestade",
                        "Arma_5_LaminaFlorestaAncia",
                        "Arma_6_EspadaCristalGlacial", "Arma_7_EspadaRunica",
                        "Arma_8_EspadaRealGuardiao",
                        "Arma_9_LaminaDoAmanhecer" },
                new[] { "Escudo_0_MadeiraCoracao", "Escudo_1_Reforcado",
                        "Escudo_2_Basalto",
                        "Escudo_3_EscaravelhoDourado",
                        "Escudo_4_ConchaTempestade",
                        "Escudo_5_CarvalhoVivo", "Escudo_6_Glacial",
                        "Escudo_7_Runico", "Escudo_8_Real",
                        "Escudo_9_DoAmanhecer" },
                new[] { "Roupa_0_Viagem", "Roupa_1_ArmaduraCouro",
                        "Roupa_2_MantoCinzas", "Roupa_3_MantoOasis",
                        "Roupa_4_CapaMares", "Roupa_5_MantoFloresta",
                        "Roupa_6_MantoNeveEterna", "Roupa_7_ArmaduraRunica",
                        "Roupa_8_ArmaduraReal", "Roupa_9_MantoAmanhecer" }
            };
            string[] pastas = { "Armas", "Escudos", "Roupas" };
            // Cor do detalhe (gema/emblema) por tier: contrasta com
            // a cor principal para a peca ler de longe no mapa.
            Color[] coresDetalhe =
            {
                new Color(0.88f, 0.92f, 0.98f), new Color(0.92f, 0.72f, 0.30f),
                new Color(1.00f, 0.82f, 0.30f), new Color(0.30f, 0.65f, 0.95f),
                new Color(0.95f, 0.85f, 0.40f), new Color(0.98f, 0.85f, 0.45f),
                new Color(0.35f, 0.65f, 0.98f), new Color(0.95f, 0.85f, 1.00f),
                new Color(0.88f, 0.22f, 0.28f), new Color(1.00f, 0.90f, 0.55f)
            };
            var lista = new List<EquipDef>();
            for (int slot = 0; slot < 3; slot++)
            {
                for (int tier = 0; tier < 10; tier++)
                {
                    var e = new EquipDef();
                    e.id = slot * 10 + tier;
                    e.slot = slot;
                    e.tier = tier;
                    e.nome = nomes[slot][tier];
                    e.preco = precos[tier];
                    e.cor = coresTier[tier];
                    e.corDetalhe = coresDetalhe[tier];
                    e.modelo = modelos[slot][tier];
                    e.pasta = pastas[slot];
                    e.socket = SocketDoSlot(slot);
                    e.descricao = "Peça " + origens[tier] + ", " +
                        NomesRaridade[RaridadeDoTier(tier)].ToLower() +
                        ". Guarde na Bolsa e equipe quando quiser.";
                    // Lote 14 (sem cajado): a Magia que era do
                    // cajado foi redistribuida p/ arma (lamina
                    // encantada, 55% do poder) e roupa (amuleto/
                    // manto, 1+tier). Tier 0-1 ficam iguais ao
                    // inicio antigo; no tier 9 sao 28 de Magia de
                    // equipamento contra 39 de antes (simulacao
                    // em ferramentas/simular_lote14_bolsa.py:
                    // chefes duram +0,1 a +1,3 turnos, vitoria
                    // mantida nos dois herois).
                    if (slot == 0)
                    {
                        e.ataque = poder[tier];
                        e.magia = Mathf.RoundToInt(poder[tier] * 0.55f);
                    }
                    if (slot == 1) { e.defesa = poderDefesa[tier]; e.hpBonus = tier * 3; }
                    if (slot == 2)
                    {
                        e.defesa = Mathf.Max(0, poderDefesa[tier] - 1);
                        e.hpBonus = tier * 5;
                        e.magia = 1 + tier;
                    }
                    lista.Add(e);
                }
            }
            return lista.ToArray();
        }

        public static EquipDef EquipPorId(int id)
        {
            return Equipamentos[Mathf.Clamp(id, 0, Equipamentos.Length - 1)];
        }

        // Socket padrao de cada slot (Lote 14, sem cajado): arma
        // na mao direita dos dois herois, escudo na esquerda,
        // roupa no corpo - a mesma peca no mapa, na batalha e
        // na previa da Bolsa.
        public static string SocketDoSlot(int slot)
        {
            switch (slot)
            {
                case 1: return "SocketMaoEsquerda";  // escudo
                case 2: return "SocketCorpo";        // roupa
                default: return "SocketMaoDireita";  // arma
            }
        }

        // Caminho Resources do FBX da peca, sem extensao:
        // "Modelos3D/Equipamentos/Armas/Arma_2_LaminaDoVulcao".
        public static string CaminhoModeloEquip(int id)
        {
            EquipDef e = EquipPorId(id);
            return "Modelos3D/Equipamentos/" + e.pasta + "/" + e.modelo;
        }

        // Nome do arquivo que o Edlu joga na pasta (com .fbx).
        public static string ArquivoModeloEquip(int id)
        {
            return EquipPorId(id).modelo + ".fbx";
        }

        // Icone do slot no kit de interface (Resources/Interface).
        public static string IconeDoSlot(int slot)
        {
            switch (slot)
            {
                case 1: return "IconeEscudo";
                case 2: return "IconeRoupa";
                default: return "IconeArma";
            }
        }

        public static int EquipadoDoSlot(SaveJogo s, int slot)
        {
            switch (slot)
            {
                case 1: return s.equipEscudo;
                case 2: return s.equipRoupa;
                default: return s.equipArma;
            }
        }

        // Sorteia uma peca ainda nao possuida, com tier conforme a
        // regiao (perto do vilarejo fraca, nas Sombras forte).
        // Retorna -1 se ja tiver tudo da faixa.
        public static int SortearEquipamento(SaveJogo s, int regiao, int bonusTier)
        {
            int tierMin = Mathf.Clamp(regiao, 0, 6) + bonusTier;
            int tierMax = Mathf.Clamp(tierMin + 2, 0, 9);
            tierMin = Mathf.Clamp(tierMin, 0, 9);
            // Sorteia dentro das pecas que faltam na faixa: tentar
            // 24 vezes no escuro devolvia -1 por azar (~6% faltando
            // so 1 peca) e o jogador recebia "repetido vendido"
            // com peca ainda faltando na Bolsa.
            var faltantes = new List<int>();
            for (int slot = 0; slot < 3; slot++) // Lote 14: sem cajado
                for (int tier = tierMin; tier <= tierMax; tier++)
                {
                    int id = slot * 10 + tier;
                    if (!s.equipamentos.Contains(id)) faltantes.Add(id);
                }
            if (faltantes.Count == 0) return -1;
            return faltantes[UnityEngine.Random.Range(
                0, faltantes.Count)];
        }

        // ids 0-5 sao os do Lote 3 (save antigo aponta para eles);
        // nao renumerar. Recompensas pensadas para somar ~30-45% ao
        // ouro que o objetivo ja rende, sem virar fonte principal.
        public static readonly MissaoDef[] Missoes =
        {
            new MissaoDef("Estradas perigosas", "Derrote 3 monstros em qualquer região.", 0, 0, 3, 80, -1),
            new MissaoDef("Cinzas do Vulcão", "Derrote 3 monstros no Vulcão.", 0, 1, 3, 100, 0),
            new MissaoDef("Areias inquietas", "Derrote 3 monstros no Deserto.", 0, 2, 3, 120, 1),
            new MissaoDef("Glória na arena", "Vença o desafio de qualquer arena.", 1, 0, 1, 200, 3),
            new MissaoDef("A primeira chave", "Obtenha qualquer uma das 5 chaves.", 2, 0, 1, 200, 4, -1, false),
            new MissaoDef("Sombras ao norte", "Derrote 5 monstros no Reino das Sombras.", 0, 6, 5, 350, 3),
            new MissaoDef("Caçador de baús", "Abra 3 baús pelo caminho.", 3, 0, 3, 120, 0),
            new MissaoDef("Coração de casa", "Converse em casa 2 vezes (1 por dia).", 4, 0, 2, 60, 1),
            new MissaoDef("Volta ao lar", "Visite o Vilarejo Inicial 2 vezes (1 por dia).", 5, 0, 2, 60, -1),
            new MissaoDef("Bolsa cheia", "Colete 500 de ouro em batalhas, baús e eventos.", 6, 0, 500, 120, -1),
            new MissaoDef("Marés bravias", "Derrote 3 monstros nas Ilhas da Tempestade.", 0, 3, 3, 140, 2),
            new MissaoDef("Folhas inquietas", "Derrote 3 monstros na Floresta Anciã.", 0, 4, 3, 160, 0),
            new MissaoDef("Frio que morde", "Derrote 3 monstros no Reino de Gelo.", 0, 5, 3, 180, 1),
            new MissaoDef("Caçador experiente", "Derrote 8 monstros em qualquer região.", 0, 0, 8, 200, -1, 0),
            new MissaoDef("Tesouro perdido", "Abra 5 baús pelo caminho.", 3, 0, 5, 220, -1, 0),
            new MissaoDef("Grande fortuna", "Colete 1500 de ouro em batalhas, baús e eventos.", 6, 0, 1500, 300, 3),
            new MissaoDef("Campeão do povo", "Vença o desafio de qualquer arena.", 1, 0, 1, 250, -1, 0),
            new MissaoDef("Guardião das estradas", "Derrote 12 monstros em qualquer região.", 0, 0, 12, 320, -1, 1)
        };

        // Eventos da semana (ids estaveis). Um ativo por vez; a cada
        // semana nova sorteia outro, diferente do anterior.
        public static readonly EventoSemanaDef[] EventosSemana =
        {
            new EventoSemanaDef("Feira no Vilarejo",
                "Mercado, ferreiro e hospedaria do vilarejo com 20% de desconto a semana toda.",
                "F", new Color(0.98f, 0.72f, 0.22f)),
            new EventoSemanaDef("Chuva Abençoada",
                "Pousar em casa neutra (viajante) ou casa de evento recupera 15% do HP.",
                "C", new Color(0.35f, 0.70f, 0.98f)),
            new EventoSemanaDef("Vento a Favor",
                "A roleta anda +1 casa em todo giro (soma com o Passo Leve).",
                "V", new Color(0.55f, 0.92f, 0.80f)),
            new EventoSemanaDef("Noite dos Monstros",
                "Monstros comuns e hordas de arena com +15% de HP e ataque, mas +50% de ouro e XP. Chefes não mudam.",
                "N", new Color(0.72f, 0.40f, 0.98f)),
            new EventoSemanaDef("Semana da Fortuna",
                "Baús melhores: menos armadilha e baú vazio, mais tesouro e equipamento, e +50% no ouro dos baús.",
                "$", new Color(0.98f, 0.85f, 0.30f)),
            new EventoSemanaDef("Estrelas Cadentes",
                "Vitórias em batalha rendem +25% de XP a semana toda.",
                "*", new Color(0.85f, 0.88f, 1.00f))
        };

        // Viajantes das casas neutras: quem aparece muda conforme a
        // casa e a semana (eles andam pelo mundo).
        public static readonly ViajanteDef[] Viajantes =
        {
            new ViajanteDef("Seu Bento, o Mercador", "SEU BENTO", "Mercador ambulante",
                "\"Poção, antídoto e conversa boa, viajante! Preço de estrada, um tiquinho acima da cidade.\"",
                "\"Boa compra! Que a estrada seja leve com você.\"",
                new Color(0.85f, 0.55f, 0.18f), new Color(0.45f, 0.30f, 0.16f), 0),
            new ViajanteDef("Lina, a Ferreira Viajante", "LINA", "Ferreira viajante",
                "\"Minha forja de estrada está aberta, viajante! Peças forjadas no caminho, preço melhor que o da cidade — pode levar mais de uma.\"",
                "\"Cuida bem dela. Aço bom reconhece mão boa.\"",
                new Color(0.55f, 0.30f, 0.22f), new Color(0.72f, 0.76f, 0.82f), 1),
            new ViajanteDef("Dona Rosa, a Curandeira", "DONA ROSA", "Curandeira da estrada",
                "\"Senta aqui, meu bem. Chá de ervas, curativo e você volta novo para a estrada.\"",
                "\"Pronto. E juízo lá fora, ouviu?\"",
                new Color(0.92f, 0.88f, 0.80f), new Color(0.88f, 0.28f, 0.28f), 2),
            new ViajanteDef("Tomé, o Bardo", "TOMÉ", "Bardo andarilho",
                "\"Ouvi dizer que alguém procura uma filha... Senta, que eu canto o que sei dos monstros daqui.\"",
                "\"Que a canção te leve de volta para casa.\"",
                new Color(0.30f, 0.55f, 0.75f), new Color(0.62f, 0.42f, 0.24f), 3)
        };

        // Dicas da taverna (fraquezas provisorias)
        public static readonly string[] DicasTaverna =
        {
            "O Vilarejo é porto seguro: descanse na hospedaria e guarde o ouro no banco antes de viajar.",
            "No Vulcão, golem, slime e esqueleto têm defesa alta: magia fura melhor que espada. Goblin e morcego caem no físico.",
            "No Deserto, múmia, serpente e fantasma temem magia; escorpião e cacto caem no golpe físico. Leve antídoto!",
            "Nas Ilhas, quase tudo do mar resiste a magia: confie na espada. Leve antídoto para a água-viva elétrica.",
            "Na Floresta, fada, treant e coruja quase não sentem a espada: use magia. Lobo e javali caem no físico.",
            "No Reino de Gelo, tudo é fraco contra magia. Leve poções de mana e prepare-se para o Cavaleiro Glacial.",
            "No Reino das Sombras, espectro e golem de obsidiana só caem com magia. O Soberano das Sombras não perdoa descuido: vá de HP cheio."
        };

        static Color C(float r, float g, float b) { return new Color(r, g, b); }

        // Monstros comuns por regiao (indice = regiao): 10 por regiao, nomes
        // da imagem de referencia do Edlu (Lote 2), stats em escada pela
        // posicao na lista. Sombras tambem ganhou 10 proprios.
        public static readonly MonstroDef[][] MonstrosPorRegiao =
        {
            new MonstroDef[0],
            new[] // 1 Vulcao (10 monstros da referencia)
            {
                new MonstroDef("Goblin de Fogo", 0, C(0.85f,0.40f,0.15f), C(0.95f,0.75f,0.25f), 34, 10, 2, 30, 18, 48, 0, 0.00f, "Monstro_Vulcao_GoblinDeFogo", 5),
                new MonstroDef("Morcego de Lava", 2, C(0.45f,0.20f,0.18f), C(0.95f,0.45f,0.10f), 42, 11, 2, 38, 27, 63, 0, 0.00f, "Monstro_Vulcao_MorcegoDeLava", 1),
                new MonstroDef("Salamandra de Fogo", 1, C(0.90f,0.35f,0.12f), C(1.00f,0.80f,0.25f), 50, 13, 2, 46, 36, 78, 1, 0.10f, "Monstro_Vulcao_SalamandraDeFogo", 2),
                new MonstroDef("Slime de Magma", 5, C(0.95f,0.50f,0.15f), C(1.00f,0.85f,0.35f), 58, 14, 3, 54, 45, 93, 1, 0.00f, "Monstro_Vulcao_SlimeDeMagma", 3),
                new MonstroDef("Diabrete das Cinzas", 0, C(0.35f,0.25f,0.30f), C(0.95f,0.40f,0.15f), 66, 15, 3, 62, 54, 108, 1, 0.00f, "Monstro_Vulcao_DiabreteDasCinzas", 1),
                new MonstroDef("Besouro Brasa", 1, C(0.30f,0.22f,0.20f), C(0.95f,0.55f,0.15f), 74, 16, 3, 70, 63, 123, 0, 0.00f, "Monstro_Vulcao_BesouroBrasa", 3),
                new MonstroDef("Golem de Pedra", 4, C(0.50f,0.48f,0.50f), C(0.95f,0.45f,0.12f), 82, 18, 4, 78, 72, 138, 1, 0.00f, "Monstro_Vulcao_GolemDePedra", 3),
                new MonstroDef("Esqueleto Flamejante", 0, C(0.92f,0.88f,0.80f), C(0.95f,0.50f,0.15f), 90, 19, 4, 86, 81, 153, 1, 0.00f, "Monstro_Vulcao_EsqueletoFlamejante", 2),
                new MonstroDef("Cão de Lava", 1, C(0.40f,0.25f,0.22f), C(0.95f,0.45f,0.12f), 98, 20, 4, 94, 90, 168, 0, 0.00f, "Monstro_Vulcao_CaoDeLava", 7),
                new MonstroDef("Fênix Jovem", 2, C(0.95f,0.55f,0.15f), C(1.00f,0.85f,0.30f), 94, 20, 5, 102, 99, 183, 1, 0.00f, "Monstro_Vulcao_FenixJovem", 2)
            },
            new[] // 2 Deserto (10 monstros da referencia)
            {
                new MonstroDef("Múmia Travessa", 0, C(0.88f,0.82f,0.68f), C(0.65f,0.55f,0.40f), 52, 14, 4, 50, 32, 62, 1, 0.10f, "Monstro_Deserto_MumiaTravessa", 0),
                new MonstroDef("Escorpião das Areias", 1, C(0.82f,0.62f,0.28f), C(0.45f,0.30f,0.15f), 61, 15, 4, 58, 41, 77, 0, 0.25f, "Monstro_Deserto_EscorpiaoDasAreias", 7),
                new MonstroDef("Cacto Guerreiro", 0, C(0.35f,0.65f,0.35f), C(0.90f,0.45f,0.55f), 70, 17, 4, 66, 50, 92, 0, 0.00f, "Monstro_Deserto_CactoGuerreiro", 2),
                new MonstroDef("Escaravelho Dourado", 1, C(0.90f,0.72f,0.25f), C(0.35f,0.55f,0.85f), 79, 18, 5, 74, 59, 107, 0, 0.00f, "Monstro_Deserto_EscaravelhoDourado", 3),
                new MonstroDef("Serpente de Areia", 3, C(0.85f,0.70f,0.40f), C(0.60f,0.45f,0.25f), 88, 19, 5, 82, 68, 122, 1, 0.30f, "Monstro_Deserto_SerpenteDeAreia", 0),
                new MonstroDef("Gênio Pequeno", 0, C(0.45f,0.70f,0.95f), C(0.95f,0.80f,0.30f), 97, 20, 5, 90, 77, 137, 1, 0.00f, "Monstro_Deserto_GenioPequeno", 4),
                new MonstroDef("Verme da Duna", 3, C(0.78f,0.62f,0.45f), C(0.55f,0.40f,0.28f), 106, 22, 6, 98, 86, 152, 0, 0.00f, "Monstro_Deserto_VermeDaDuna", 0),
                new MonstroDef("Fantasma do Oásis", 2, C(0.85f,0.92f,0.95f), C(0.45f,0.75f,0.90f), 115, 23, 6, 106, 95, 167, 1, 0.00f, "Monstro_Deserto_FantasmaDoOasis", 0),
                new MonstroDef("Hiena do Deserto", 1, C(0.72f,0.58f,0.38f), C(0.40f,0.30f,0.20f), 124, 24, 6, 114, 104, 182, 0, 0.00f, "Monstro_Deserto_HienaDoDeserto", 5),
                new MonstroDef("Golem de Arenito", 4, C(0.85f,0.70f,0.48f), C(0.35f,0.55f,0.85f), 133, 26, 7, 122, 113, 197, 1, 0.00f, "Monstro_Deserto_GolemDeArenito", 3)
            },
            new[] // 3 Ilhas (10 monstros da referencia)
            {
                new MonstroDef("Pirata Esqueleto", 0, C(0.90f,0.88f,0.82f), C(0.20f,0.22f,0.35f), 72, 18, 5, 72, 45, 75, 0, 0.00f, "Monstro_Ilhas_PirataEsqueleto", 4),
                new MonstroDef("Tubarão Martelo", 5, C(0.55f,0.65f,0.75f), C(0.90f,0.93f,0.95f), 82, 19, 5, 80, 54, 90, 0, 0.00f, "Monstro_Ilhas_TubaraoMartelo", 2),
                new MonstroDef("Água-Viva Elétrica", 5, C(0.65f,0.80f,0.98f), C(0.95f,0.90f,0.35f), 92, 21, 5, 88, 63, 105, 0, 0.20f, "Monstro_Ilhas_AguaVivaEletrica", 6),
                new MonstroDef("Caranguejo Gigante", 5, C(0.88f,0.38f,0.25f), C(0.95f,0.75f,0.45f), 102, 22, 6, 96, 72, 120, 0, 0.00f, "Monstro_Ilhas_CaranguejoGigante", 1),
                new MonstroDef("Sereia Mística", 5, C(0.40f,0.75f,0.70f), C(0.90f,0.55f,0.75f), 112, 23, 6, 104, 81, 135, 0, 0.10f, "Monstro_Ilhas_SereiaMistica", 2),
                new MonstroDef("Polvo Bebê", 5, C(0.92f,0.60f,0.70f), C(0.98f,0.85f,0.88f), 122, 24, 6, 112, 90, 150, 0, 0.00f, "Monstro_Ilhas_PolvoBebe", 6),
                new MonstroDef("Gaivota Pirata", 2, C(0.95f,0.95f,0.95f), C(0.25f,0.30f,0.45f), 132, 26, 7, 120, 99, 165, 0, 0.00f, "Monstro_Ilhas_GaivotaPirata", 4),
                new MonstroDef("Cavalo-Marinho Raio", 5, C(0.95f,0.80f,0.30f), C(0.35f,0.65f,0.95f), 142, 27, 7, 128, 108, 180, 1, 0.15f, "Monstro_Ilhas_CavaloMarinhoRaio", 2),
                new MonstroDef("Elemental de Água", 0, C(0.35f,0.65f,0.95f), C(0.75f,0.92f,1.00f), 152, 28, 7, 136, 117, 195, 1, 0.00f, "Monstro_Ilhas_ElementalDeAgua", 3),
                new MonstroDef("Peixe-Espada", 5, C(0.40f,0.60f,0.85f), C(0.85f,0.90f,0.95f), 162, 30, 8, 144, 126, 210, 0, 0.00f, "Monstro_Ilhas_PeixeEspada", 2)
            },
            new[] // 4 Floresta (10 monstros da referencia)
            {
                new MonstroDef("Cogumelo Venenoso", 0, C(0.92f,0.87f,0.72f), C(0.88f,0.28f,0.22f), 92, 22, 6, 95, 55, 85, 0, 0.25f, "Monstro_Floresta_CogumeloVenenoso", 4),
                new MonstroDef("Lobo da Floresta", 1, C(0.45f,0.48f,0.45f), C(0.30f,0.55f,0.30f), 103, 23, 6, 103, 64, 100, 0, 0.00f, "Monstro_Floresta_LoboDaFloresta", 5),
                new MonstroDef("Planta Carnívora", 3, C(0.35f,0.70f,0.35f), C(0.90f,0.35f,0.45f), 114, 25, 6, 111, 73, 115, 1, 0.15f, "Monstro_Floresta_PlantaCarnivora", 0),
                new MonstroDef("Fada Travessa", 2, C(0.95f,0.80f,0.85f), C(0.65f,0.90f,0.60f), 125, 26, 7, 119, 82, 130, 1, 0.00f, "Monstro_Floresta_FadaTravessa", 8),
                new MonstroDef("Slime Verde", 5, C(0.45f,0.85f,0.45f), C(0.75f,0.98f,0.65f), 136, 27, 7, 127, 91, 145, 0, 0.00f, "Monstro_Floresta_SlimeVerde", 0),
                new MonstroDef("Treant Jovem", 4, C(0.45f,0.35f,0.25f), C(0.35f,0.70f,0.35f), 147, 28, 7, 135, 100, 160, 1, 0.00f, "Monstro_Floresta_TreantJovem", 2),
                new MonstroDef("Besouro Rinoceronte", 1, C(0.35f,0.30f,0.38f), C(0.60f,0.50f,0.70f), 158, 30, 8, 143, 109, 175, 0, 0.00f, "Monstro_Floresta_BesouroRinoceronte", 1),
                new MonstroDef("Coruja Sábia", 2, C(0.62f,0.48f,0.35f), C(0.92f,0.85f,0.65f), 169, 31, 8, 151, 118, 190, 1, 0.00f, "Monstro_Floresta_CorujaSabia", 5),
                new MonstroDef("Duende do Bosque", 0, C(0.55f,0.75f,0.45f), C(0.45f,0.65f,0.30f), 180, 32, 8, 159, 127, 205, 1, 0.00f, "Monstro_Floresta_DuendeDoBosque", 5),
                new MonstroDef("Javali Selvagem", 1, C(0.55f,0.42f,0.35f), C(0.90f,0.88f,0.80f), 191, 34, 9, 167, 136, 220, 0, 0.00f, "Monstro_Floresta_JavaliSelvagem", 1)
            },
            new[] // 5 Gelo (10 monstros da referencia)
            {
                new MonstroDef("Pinguim Guerreiro", 0, C(0.25f,0.30f,0.42f), C(0.95f,0.95f,0.95f), 112, 27, 8, 125, 70, 100, 1, 0.00f, "Monstro_Gelo_PinguimGuerreiro", 4),
                new MonstroDef("Slime de Gelo", 5, C(0.70f,0.90f,1.00f), C(0.95f,0.99f,1.00f), 124, 28, 8, 133, 79, 115, 1, 0.00f, "Monstro_Gelo_SlimeDeGelo", 3),
                new MonstroDef("Yeti Bebê", 4, C(0.94f,0.96f,0.99f), C(0.60f,0.75f,0.92f), 136, 30, 8, 141, 88, 130, 1, 0.00f, "Monstro_Gelo_YetiBebe", 5),
                new MonstroDef("Lobo Ártico", 1, C(0.90f,0.94f,0.99f), C(0.55f,0.72f,0.92f), 148, 31, 9, 149, 97, 145, 1, 0.00f, "Monstro_Gelo_LoboArtico", 5),
                new MonstroDef("Urso Polar", 1, C(0.96f,0.97f,0.99f), C(0.75f,0.85f,0.95f), 160, 32, 9, 157, 106, 160, 1, 0.00f, "Monstro_Gelo_UrsoPolar", 5),
                new MonstroDef("Boneco de Neve Vivo", 0, C(0.97f,0.98f,1.00f), C(0.92f,0.45f,0.18f), 172, 34, 9, 165, 115, 175, 1, 0.00f, "Monstro_Gelo_BonecoDeNeveVivo", 4),
                new MonstroDef("Elemental de Gelo", 0, C(0.65f,0.88f,1.00f), C(0.95f,0.99f,1.00f), 184, 35, 10, 173, 124, 190, 1, 0.00f, "Monstro_Gelo_ElementalDeGelo", 3),
                new MonstroDef("Morcego Glacial", 2, C(0.55f,0.75f,0.95f), C(0.90f,0.96f,1.00f), 196, 36, 10, 181, 133, 205, 1, 0.00f, "Monstro_Gelo_MorcegoGlacial", 1),
                new MonstroDef("Foca Mágica", 5, C(0.88f,0.92f,0.96f), C(0.65f,0.80f,0.95f), 208, 37, 10, 189, 142, 220, 1, 0.00f, "Monstro_Gelo_FocaMagica", 2),
                new MonstroDef("Golem de Cristal", 4, C(0.75f,0.90f,1.00f), C(0.45f,0.70f,0.98f), 220, 39, 11, 197, 151, 235, 1, 0.00f, "Monstro_Gelo_GolemDeCristal", 3)
            },
            new[] // 6 Sombras (10 monstros da referencia)
            {
                new MonstroDef("Cultista Sombrio", 0, C(0.28f,0.22f,0.42f), C(0.68f,0.32f,0.92f), 132, 31, 9, 155, 85, 115, 0, 0.10f, "Monstro_Sombras_CultistaSombrio", 4),
                new MonstroDef("Morcego Sombrio", 2, C(0.30f,0.25f,0.45f), C(0.70f,0.40f,0.95f), 145, 32, 9, 163, 94, 130, 0, 0.00f, "Monstro_Sombras_MorcegoSombrio", 1),
                new MonstroDef("Aranha da Penumbra", 1, C(0.25f,0.20f,0.35f), C(0.75f,0.30f,0.85f), 158, 34, 9, 171, 103, 145, 1, 0.30f, "Monstro_Sombras_AranhaDaPenumbra", 7),
                new MonstroDef("Slime de Trevas", 5, C(0.35f,0.28f,0.55f), C(0.70f,0.45f,0.98f), 171, 35, 10, 179, 112, 160, 1, 0.00f, "Monstro_Sombras_SlimeDeTrevas", 0),
                new MonstroDef("Gárgula", 2, C(0.42f,0.42f,0.52f), C(0.72f,0.32f,0.92f), 184, 36, 10, 187, 121, 175, 0, 0.00f, "Monstro_Sombras_Gargula", 1),
                new MonstroDef("Serpente do Abismo", 3, C(0.30f,0.25f,0.50f), C(0.75f,0.40f,0.98f), 197, 38, 10, 195, 130, 190, 1, 0.25f, "Monstro_Sombras_SerpenteDoAbismo", 0),
                new MonstroDef("Coruja do Eclipse", 2, C(0.35f,0.30f,0.52f), C(0.85f,0.75f,0.98f), 210, 39, 11, 203, 139, 205, 1, 0.00f, "Monstro_Sombras_CorujaDoEclipse", 5),
                new MonstroDef("Golem de Obsidiana", 4, C(0.22f,0.20f,0.32f), C(0.70f,0.35f,0.98f), 223, 40, 11, 211, 148, 220, 1, 0.00f, "Monstro_Sombras_GolemDeObsidiana", 3),
                new MonstroDef("Cavaleiro Sombrio", 0, C(0.18f,0.18f,0.30f), C(0.62f,0.28f,0.88f), 236, 41, 11, 219, 157, 235, 0, 0.00f, "Monstro_Sombras_CavaleiroSombrio", 2),
                new MonstroDef("Espectro", 2, C(0.68f,0.62f,0.88f), C(0.88f,0.82f,1.00f), 249, 43, 12, 227, 166, 250, 1, 0.15f, "Monstro_Sombras_Espectro", 0)
            }

        };

        // Balanceamento 2026-12-29 (aprovado pelo Edlu, simulacao
        // ferramentas/simular_balanceamento.py): Farao das Dunas
        // virou fraco a FISICO (era magia) - 4 dos 5 subchefes +
        // chefe final eram fracos a magia e a Mae derretia todos
        // em 6-8 turnos enquanto o Pai levava 9-12. Agora 3 magia
        // (Brasas, Silvestre, Glacial) x 2 fisico (Farao, Kraken).
        // Subchefes (indice 0..4 = regioes 1..5) e chefe final.
        // Lote 8 (simulacao Monte Carlo, ver RELATORIO-LOTE8-BATALHA):
        // HP/ataque subiram porque caiam em 3,8-6,4 turnos sem gastar
        // pocao; agora duram ~6-11 turnos no nivel esperado.
        public static readonly MonstroDef[] Subchefes =
        {
            new MonstroDef("Senhor das Brasas", 4, C(0.55f,0.20f,0.12f), C(1.00f,0.55f,0.10f), 260, 23, 8, 300, 300, 420, 1, 0.10f, "Chefe_Vulcao", 1),
            new MonstroDef("Faraó das Dunas", 0, C(0.30f,0.26f,0.34f), C(0.95f,0.78f,0.30f), 360, 28, 11, 420, 450, 600, 0, 0.15f, "Chefe_Deserto", 5),
            new MonstroDef("Kraken Capitão", 5, C(0.85f,0.50f,0.70f), C(0.25f,0.25f,0.40f), 470, 34, 12, 560, 600, 800, 0, 0.15f, "Chefe_Ilhas", 6),
            new MonstroDef("Guardião Silvestre", 4, C(0.42f,0.35f,0.25f), C(0.30f,0.65f,0.30f), 610, 39, 15, 720, 750, 1000, 1, 0.20f, "Chefe_Floresta", 2),
            new MonstroDef("Cavaleiro Glacial", 0, C(0.78f,0.90f,1.00f), C(0.30f,0.55f,0.95f), 750, 45, 17, 900, 950, 1250, 1, 0f, "Chefe_Gelo", 3)
        };

        public static readonly MonstroDef ChefeFinal =
            new MonstroDef("Soberano das Sombras", 0, C(0.16f,0.12f,0.30f), C(0.72f,0.30f,1.00f), 950, 52, 20, 2000, 2000, 2500, 1, 0.20f, "Chefe_Final", 2);

        // Elite que fecha a horda de cada arena (indice 0..4)
        public static readonly MonstroDef[] ElitesArena =
        {
            new MonstroDef("Campeão do Coliseu", 0, C(0.80f,0.45f,0.20f), C(0.95f,0.80f,0.30f), 190, 21, 8, 260, 250, 350, 0, 0f, "Arena_Vulcao_Elite"),
            new MonstroDef("Campeão das Ruínas", 0, C(0.75f,0.60f,0.35f), C(0.90f,0.30f,0.25f), 250, 26, 10, 360, 350, 480, 1, 0.15f, "Arena_Deserto_Elite"),
            new MonstroDef("Campeão do Farol", 5, C(0.30f,0.60f,0.75f), C(0.95f,0.85f,0.35f), 330, 32, 11, 480, 480, 650, 0, 0.10f, "Arena_Ilhas_Elite"),
            new MonstroDef("Campeão da Floresta", 1, C(0.35f,0.60f,0.30f), C(0.85f,0.70f,0.30f), 430, 37, 13, 620, 620, 820, 1, 0.20f, "Arena_Floresta_Elite"),
            new MonstroDef("Campeão do Anfiteatro", 4, C(0.85f,0.92f,1.00f), C(0.40f,0.65f,0.95f), 520, 42, 15, 780, 800, 1050, 1, 0f, "Arena_Gelo_Elite")
        };

        // Lote 13: 25 vilarejos locais (5 por regiao 1..5, na
        // ordem do campo vilarejo das casas do mapa.json, da
        // entrada ao fundo da regiao). Mini-chefe mais forte que
        // o comum tipico da regiao e mais fraco que o subchefe
        // (HP ~42-58% do subchefe, ataque ~82-98%; simulacao em
        // ferramentas/simular_lote13_mapa.py). Nomes PROVISORIOS.
        // modelo: FBX futuro em Modelos3D/Chefes/ com este nome
        // exato; sem arquivo, o provisorio por codigo usa a forma
        // (a palavra-chave no nome escolhe o construtor, igual
        // aos monstros comuns). Recompensa alem do ouro/XP do
        // chefe: item + descanso dos moradores (cura parcial,
        // no JogoQuestForHer.Batalha).
        public static readonly VilarejoDef[] Vilarejos =
        {
            // 1 Vulcao
            // Balanceamento 2026-12-29: Capataz Brasa aliviado
            // (HP 115->88, ataque 19->15, defesa 6->4, fraqueza
            // magia->fisico). Era parede so pro Pai no nivel 1
            // (0,1% de vitoria no fisico; Mae passava com 99,9%).
            new VilarejoDef("Cinzal", new MonstroDef("Capataz Brasa", 0, C(0.80f,0.35f,0.12f), C(0.95f,0.75f,0.25f), 88, 15, 4, 150, 130, 190, 0, 0f, "Vilarejo_Vulcao_1_GoblinCinzal", 5), 0),
            new VilarejoDef("Pedra Quente", new MonstroDef("Forjadora Ígnea", 0, C(0.55f,0.30f,0.22f), C(1.00f,0.60f,0.15f), 125, 20, 7, 165, 145, 210, 0, 0f, "Vilarejo_Vulcao_2_EsqueletoForjadora", 2), 1),
            new VilarejoDef("Margem da Lava", new MonstroDef("Guardião de Magma", 4, C(0.65f,0.25f,0.12f), C(1.00f,0.80f,0.30f), 135, 21, 8, 180, 160, 230, 1, 0.10f, "Vilarejo_Vulcao_3_GolemMagma", 3), 0),
            new VilarejoDef("Fumaça Baixa", new MonstroDef("Bruxa Sibila das Cinzas", 2, C(0.40f,0.32f,0.38f), C(0.95f,0.45f,0.15f), 142, 21, 7, 195, 175, 250, 0, 0.10f, "Vilarejo_Vulcao_4_MorcegoSibila", 1), 2),
            new VilarejoDef("Cratera Menor", new MonstroDef("Arauto das Brasas", 2, C(0.95f,0.50f,0.15f), C(1.00f,0.85f,0.35f), 152, 22, 8, 215, 195, 280, 1, 0f, "Vilarejo_Vulcao_5_FenixArauto", 2), 3),
            // 2 Deserto
            new VilarejoDef("Poço Seco", new MonstroDef("Capitão Areia", 0, C(0.85f,0.65f,0.35f), C(0.45f,0.30f,0.15f), 160, 23, 8, 210, 180, 260, 1, 0.10f, "Vilarejo_Deserto_1_MumiaCapitao", 0), 0),
            new VilarejoDef("Duna Alta", new MonstroDef("Sacerdote do Sol", 0, C(0.95f,0.80f,0.35f), C(0.85f,0.45f,0.15f), 172, 24, 9, 225, 195, 280, 0, 0f, "Vilarejo_Deserto_2_GenioSacerdote", 4), 1),
            new VilarejoDef("Oásis Pequeno", new MonstroDef("Rainha das Miragens", 2, C(0.85f,0.92f,0.95f), C(0.45f,0.75f,0.90f), 184, 25, 9, 245, 215, 305, 1, 0f, "Vilarejo_Deserto_3_FantasmaRainha", 0), 0),
            new VilarejoDef("Caravana Parada", new MonstroDef("Chefe dos Saqueadores", 1, C(0.72f,0.58f,0.38f), C(0.40f,0.30f,0.20f), 196, 26, 10, 265, 235, 330, 0, 0.15f, "Vilarejo_Deserto_4_EscorpiaoSaqueador", 7), 2),
            new VilarejoDef("Pedra do Sol", new MonstroDef("Guardião de Arenito", 4, C(0.85f,0.70f,0.48f), C(0.35f,0.55f,0.85f), 208, 27, 10, 290, 260, 365, 1, 0f, "Vilarejo_Deserto_5_GolemArenito", 3), 3),
            // 3 Ilhas da Tempestade
            new VilarejoDef("Porto Calmo", new MonstroDef("Capitã Maré Baixa", 0, C(0.90f,0.88f,0.82f), C(0.20f,0.22f,0.35f), 210, 28, 9, 280, 240, 340, 0, 0f, "Vilarejo_Ilhas_1_EsqueletoCapita", 4), 0),
            new VilarejoDef("Baía Serena", new MonstroDef("Sereia Capitã", 5, C(0.40f,0.75f,0.70f), C(0.90f,0.55f,0.75f), 224, 29, 10, 300, 260, 365, 1, 0.10f, "Vilarejo_Ilhas_2_SereiaCapita", 6), 1),
            new VilarejoDef("Ilha das Conchas", new MonstroDef("Caranguejo Rei", 5, C(0.88f,0.38f,0.25f), C(0.95f,0.75f,0.45f), 238, 30, 11, 325, 285, 400, 0, 0f, "Vilarejo_Ilhas_3_CaranguejoRei", 1), 0),
            new VilarejoDef("Ponta do Vento", new MonstroDef("Gaivota Capitã", 2, C(0.95f,0.95f,0.95f), C(0.25f,0.30f,0.45f), 252, 31, 10, 350, 310, 435, 0, 0f, "Vilarejo_Ilhas_4_GaivotaCapita", 4), 2),
            new VilarejoDef("Ancoradouro", new MonstroDef("Tubarão Capitão", 5, C(0.55f,0.65f,0.75f), C(0.90f,0.93f,0.95f), 268, 32, 11, 380, 340, 475, 1, 0f, "Vilarejo_Ilhas_5_TubaraoCapitao", 2), 3),
            // 4 Floresta Ancia
            new VilarejoDef("Raiz Velha", new MonstroDef("Duende Chefe", 0, C(0.55f,0.75f,0.45f), C(0.45f,0.65f,0.30f), 270, 32, 11, 360, 310, 440, 1, 0.10f, "Vilarejo_Floresta_1_DuendeChefe", 5), 0),
            new VilarejoDef("Clareira Alta", new MonstroDef("Coruja Anciã", 2, C(0.62f,0.48f,0.35f), C(0.92f,0.85f,0.65f), 288, 33, 12, 385, 335, 470, 0, 0f, "Vilarejo_Floresta_2_CorujaAncia", 5), 1),
            new VilarejoDef("Vila do Musgo", new MonstroDef("Treant Guardião", 4, C(0.45f,0.35f,0.25f), C(0.35f,0.70f,0.35f), 306, 35, 13, 415, 365, 515, 1, 0.15f, "Vilarejo_Floresta_3_TreantGuardiao", 2), 0),
            new VilarejoDef("Copa Baixa", new MonstroDef("Lobo Alfa", 1, C(0.45f,0.48f,0.45f), C(0.30f,0.55f,0.30f), 324, 36, 12, 445, 395, 555, 0, 0f, "Vilarejo_Floresta_4_LoboAlfa", 5), 2),
            new VilarejoDef("Riozinho", new MonstroDef("Planta Rainha", 3, C(0.35f,0.70f,0.35f), C(0.90f,0.35f,0.45f), 345, 37, 14, 480, 430, 600, 1, 0.20f, "Vilarejo_Floresta_5_PlantaRainha", 0), 3),
            // 5 Reino de Gelo
            new VilarejoDef("Vila da Neve", new MonstroDef("Pinguim Capitão", 0, C(0.25f,0.30f,0.42f), C(0.95f,0.95f,0.95f), 335, 37, 13, 460, 400, 560, 1, 0f, "Vilarejo_Gelo_1_PinguimCapitao", 4), 0),
            new VilarejoDef("Pinheiro Branco", new MonstroDef("Alfa do Gelo", 1, C(0.90f,0.94f,0.99f), C(0.55f,0.72f,0.92f), 356, 38, 14, 490, 430, 600, 0, 0f, "Vilarejo_Gelo_2_LoboAlfa", 5), 1),
            new VilarejoDef("Lago Congelado", new MonstroDef("Foca Rainha", 5, C(0.88f,0.92f,0.96f), C(0.65f,0.80f,0.95f), 378, 40, 14, 525, 465, 650, 1, 0f, "Vilarejo_Gelo_3_FocaRainha", 2), 0),
            new VilarejoDef("Aurora Baixa", new MonstroDef("Elemental da Aurora", 0, C(0.65f,0.88f,1.00f), C(0.95f,0.99f,1.00f), 400, 41, 15, 560, 500, 700, 0, 0f, "Vilarejo_Gelo_4_ElementalAurora", 3), 2),
            new VilarejoDef("Muralha de Gelo", new MonstroDef("Golem de Cristal Ancião", 4, C(0.75f,0.90f,1.00f), C(0.45f,0.70f,0.98f), 425, 43, 16, 605, 545, 760, 1, 0f, "Vilarejo_Gelo_5_GolemCristal", 3), 3)
        };

        // Vilarejo local da casa (null se nao for casa de vilarejo
        // ou indice fora da faixa: save/mapa editado nao estoura).
        public static VilarejoDef VilarejoDaCasa(CasaDados casa)
        {
            if (casa == null || casa.regiao < 1 || casa.regiao > 5 ||
                casa.vilarejo < 0 || casa.vilarejo > 4)
                return null;
            return Vilarejos[(casa.regiao - 1) * 5 + casa.vilarejo];
        }
    }

    public static class Regras
    {
        // Stats base provisorios: pai mais fisico, mae mais magica.
        public static int HpMax(SaveJogo s)
        {
            int baseHp = s.heroi == 0 ? 120 : 100;
            int crescimento = s.heroi == 0 ? 12 : 10;
            return baseHp + (s.nivel - 1) * crescimento
                + Catalogo.EquipPorId(s.equipEscudo).hpBonus
                + Catalogo.EquipPorId(s.equipRoupa).hpBonus;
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
            int total = baseAtk + crescimento
                + Catalogo.EquipPorId(s.equipArma).ataque;
            if (s.TemHabilidade(0)) total += 8; // Espada de Lava
            return total;
        }

        public static int Defesa(SaveJogo s)
        {
            int baseDef = s.heroi == 0 ? 8 : 7;
            int total = baseDef + (s.nivel - 1)
                + Catalogo.EquipPorId(s.equipEscudo).defesa
                + Catalogo.EquipPorId(s.equipRoupa).defesa;
            if (s.TemHabilidade(3)) total += 4; // Armadura de Carvalho
            if (s.TemHabilidade(4)) total += 3; // Escudo Glacial
            return total;
        }

        public static int Magia(SaveJogo s)
        {
            // Balanceamento 2026-12-29: Magia base do Pai 9->11
            // (resposta melhor contra chefe fraco a magia, sem
            // apagar a identidade fisica dele; Mae segue 15).
            int baseMag = s.heroi == 0 ? 11 : 15;
            int crescimento = (s.nivel - 1) * (s.heroi == 0 ? 1 : 2);
            // Lote 14: Magia vem do nivel + arma encantada +
            // roupa/amuleto (sem cajado; ver CriarEquipamentos).
            int total = baseMag + crescimento
                + Catalogo.EquipPorId(s.equipArma).magia
                + Catalogo.EquipPorId(s.equipRoupa).magia;
            if (s.TemHabilidade(2)) total += 5; // Amuleto da Tempestade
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
            if (fraqueza) dano *= 1.4f; // Lote 8: 1.5 derretia chefe fraco a magia
            return Mathf.Max(2, Mathf.RoundToInt(dano));
        }

        public static int DanoDoInimigo(SaveJogo s, Inimigo inimigo, bool especial, bool defendendo)
        {
            float bruto = inimigo.ataque * (especial ? 1.45f : 1f);
            float dano = (bruto - Defesa(s) * 0.55f) * UnityEngine.Random.Range(0.85f, 1.15f);
            if (inimigo.regiao == 1 && s.TemHabilidade(0)) dano *= 0.5f; // Resistencia ao Fogo
            if (defendendo) dano *= 0.5f;
            return Mathf.Max(1, Mathf.RoundToInt(dano));
        }

        public static Inimigo CriarInimigo(MonstroDef def, int regiao, int nivelCasa,
                                           bool chefe, bool elite,
                                           bool noiteDosMonstros = false)
        {
            int relativo = chefe || elite ? 0 : Mathf.Max(0, nivelCasa - regiao);
            float escala = 1f + relativo * 0.07f;
            // Evento Noite dos Monstros: so monstros comuns/horda
            // (quem chama decide); chefes e elite ficam como estao.
            float fatorNoite = noiteDosMonstros ? 1.15f : 1f;
            float fatorRecompensa = noiteDosMonstros ? 1.50f : 1f;
            var inimigo = new Inimigo();
            inimigo.def = def;
            inimigo.nome = def.nome;
            inimigo.regiao = regiao;
            inimigo.ehChefe = chefe;
            inimigo.ehElite = elite;
            // Balanceamento 2026-12-29: monstro comum do Deserto
            // em diante mais grosso (HP x1,25, ataque x1,08) -
            // morria em 2-3 turnos custando <8% do HP. Chefe,
            // elite de arena e chefe de vilarejo nao mudam
            // (elite=true); Vulcao (regiao 1) tambem nao, e o
            // comeco do jogo. XP/ouro nao sobem junto.
            bool comumGrosso = !chefe && !elite && regiao >= 2;
            float fatorHpComum = comumGrosso ? 1.25f : 1f;
            float fatorAtkComum = comumGrosso ? 1.08f : 1f;
            inimigo.hpMax = Mathf.RoundToInt(def.hp * escala * fatorNoite * fatorHpComum);
            inimigo.hp = inimigo.hpMax;
            inimigo.ataque = Mathf.RoundToInt(def.ataque *
                (1f + relativo * 0.04f) * fatorNoite * fatorAtkComum);
            inimigo.defesa = def.defesa + relativo / 3;
            inimigo.xp = Mathf.RoundToInt(def.xp * escala * fatorRecompensa);
            // Lote 8: ouro tambem escala com a profundidade da casa
            // (antes so XP escalava e o ouro comum ficava para tras
            // frente aos precos de equipamento das regioes finais).
            inimigo.ouro = Mathf.RoundToInt(
                UnityEngine.Random.Range(def.ouroMin, def.ouroMax + 1) *
                escala * fatorRecompensa);
            return inimigo;
        }

        // Sorteia entre os 10 da regiao conforme a profundidade da casa:
        // perto do vilarejo saem os primeiros da lista, perto do chefe os
        // ultimos (stats em escada), sempre com alguma variedade.
        public static MonstroDef SortearMonstro(int regiao, int nivelCasa)
        {
            var lista = Catalogo.MonstrosPorRegiao[Mathf.Clamp(regiao, 1, 6)];
            float fracao = Mathf.Clamp01((nivelCasa - regiao) / 7f);
            float centro = fracao * (lista.Length - 1);
            int indice = Mathf.RoundToInt(centro +
                UnityEngine.Random.Range(-2.5f, 2.5f));
            indice = Mathf.Clamp(indice, 0, lista.Length - 1);
            return lista[indice];
        }
    }
}
