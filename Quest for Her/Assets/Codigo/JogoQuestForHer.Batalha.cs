using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Batalha por turnos: atacar, magia, defender, item e fugir.
    // (Sistema provisorio - o Edlu ainda vai definir os detalhes.)
    public partial class JogoQuestForHer
    {
        Inimigo inimigo;
        GameObject inimigoObj;
        readonly List<string> logBatalha = new List<string>();
        bool batalhaOcupada;
        int tipoBatalha;      // 0 comum, 1 arena, 2 subchefe, 3 chefe final
        int regiaoBatalha;
        int arenaEtapa;       // 0..2 horda, 3 elite
        CasaDados casaBatalha;
        bool mostrandoItensBatalha;
        int turnoBatalha;
        GameObject anelBatalha;

        void AdicionarLog(string texto)
        {
            logBatalha.Add(texto);
            while (logBatalha.Count > 30) logBatalha.RemoveAt(0);
        }

        void PrepararBatalha(CasaDados casa, int tipo, Inimigo novoInimigo, string intro)
        {
            RemoverViajanteVisual();
            casaBatalha = casa;
            tipoBatalha = tipo;
            regiaoBatalha = casa.regiao;
            turnoBatalha = 0;
            mostrandoItensBatalha = false;
            batalhaOcupada = false;
            logBatalha.Clear();
            DefinirInimigo(novoInimigo);
            if (anelBatalha != null) Destroy(anelBatalha);
            Vector3 meio = (heroiT.position + inimigoObj.transform.position) * 0.5f;
            anelBatalha = ModelosQuest.Primitivo(PrimitiveType.Cylinder, transform,
                "AnelBatalha", new Vector3(meio.x, 0.16f, meio.z),
                new Vector3(13f, 0.14f, 13f),
                Catalogo.CoresRegiao[Mathf.Clamp(casa.regiao, 0, 6)], 0.22f);
            tela = Tela.Batalha;
            cameraSnap = true;
            AdicionarLog(intro);
            sons.Tocar("golpe");
        }

        void DefinirInimigo(Inimigo novoInimigo)
        {
            inimigo = novoInimigo;
            if (inimigoObj != null) Destroy(inimigoObj);
            inimigoObj = ModelosQuest.CriarMonstro(inimigo.def,
                                                  inimigo.ehChefe || inimigo.ehElite);
            inimigoObj.transform.SetParent(transform, false);
            Vector3 frente = heroiT.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 pos = heroiT.position + frente * 7.6f;
            pos.y = 0.10f;
            inimigoObj.transform.position = pos;
            inimigoObj.transform.rotation =
                Quaternion.LookRotation((heroiT.position - pos).normalized);
            heroiT.rotation = Quaternion.LookRotation(frente);
        }

        void IniciarBatalhaComum(CasaDados casa)
        {
            int regiao = Mathf.Clamp(casa.regiao, 1, 6);
            MonstroDef def = Regras.SortearMonstro(regiao, casa.nivel);
            Inimigo novo = Regras.CriarInimigo(def, regiao, casa.nivel,
                false, false, EventoAtivo(3)); // Noite dos Monstros
            PrepararBatalha(casa, 0, novo,
                "Um " + def.nome + " apareceu no caminho!" +
                (EventoAtivo(3)
                    ? " (Noite dos Monstros: mais forte, +50% de ouro/XP!)"
                    : ""));
        }

        void IniciarBatalhaArena(CasaDados casa)
        {
            arenaEtapa = 0;
            Inimigo novo = CriarInimigoArena(casa, 0);
            PrepararBatalha(casa, 1, novo,
                "A arena ruge! Horda 1 de 4: " + novo.nome + ". Sem fugir!");
        }

        Inimigo CriarInimigoArena(CasaDados casa, int etapa)
        {
            if (etapa >= 3)
            {
                MonstroDef elite = Catalogo.ElitesArena[casa.regiao - 1];
                return Regras.CriarInimigo(elite, casa.regiao, casa.nivel, false, true);
            }
            MonstroDef def = Regras.SortearMonstro(casa.regiao, casa.nivel + etapa);
            // Horda da arena tambem entra na Noite dos Monstros; o
            // elite (etapa 3) nao.
            return Regras.CriarInimigo(def, casa.regiao, casa.nivel + etapa,
                false, false, EventoAtivo(3));
        }

        void IniciarBatalhaSubchefe(CasaDados casa)
        {
            MonstroDef def = Catalogo.Subchefes[casa.regiao - 1];
            Inimigo novo = Regras.CriarInimigo(def, casa.regiao, casa.nivel, true, false);
            PrepararBatalha(casa, 2, novo,
                def.nome + " guarda a " + Catalogo.NomesChave[casa.regiao - 1] +
                "! Não há como fugir.");
        }

        void IniciarBatalhaChefeFinal(CasaDados casa)
        {
            Inimigo novo = Regras.CriarInimigo(Catalogo.ChefeFinal, 6, casa.nivel, true, false);
            PrepararBatalha(casa, 3, novo,
                "\"Você veio buscar sua filha, " + NomeHeroi() +
                "? Então passe por mim!\" - Soberano das Sombras");
        }

        // ---------------- Acoes do jogador ----------------

        void AcaoAtacar(bool magia)
        {
            if (batalhaOcupada || inimigo == null) return;
            if (magia && save.mp < Regras.CustoMagia)
            {
                sons.Tocar("negado");
                AdicionarLog("MP insuficiente para magia (custa " + Regras.CustoMagia + ").");
                return;
            }
            if (magia) save.mp -= Regras.CustoMagia;
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            StartCoroutine(ExecutarAtaqueHeroi(magia));
        }

        void AcaoDefender()
        {
            if (batalhaOcupada || inimigo == null) return;
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            AdicionarLog(NomeHeroi() + " se defende e recupera um pouco de MP.");
            save.mp = Mathf.Min(Regras.MpMax(save), save.mp + 4);
            StartCoroutine(TurnoInimigo(true));
        }

        void AcaoItemBatalha(int indice)
        {
            if (batalhaOcupada || inimigo == null) return;
            if (indice == 4)
            {
                sons.Tocar("negado");
                AdicionarLog("O Pergaminho de Viagem não funciona em batalha.");
                return;
            }
            int antes = save.itens[indice];
            string resultado = UsarItem(indice);
            if (save.itens[indice] >= antes)
            {
                sons.Tocar("negado");
                AdicionarLog(resultado);
                return;
            }
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            AdicionarLog(resultado);
            StartCoroutine(TurnoInimigo(false));
        }

        void AcaoFugir()
        {
            if (batalhaOcupada || inimigo == null) return;
            if (tipoBatalha != 0)
            {
                sons.Tocar("negado");
                AdicionarLog("Não dá para fugir desta batalha!");
                return;
            }
            mostrandoItensBatalha = false;
            batalhaOcupada = true;
            StartCoroutine(ExecutarFuga());
        }

        IEnumerator ExecutarFuga()
        {
            yield return new WaitForSeconds(0.45f);
            bool conseguiu = save.habilidades[1] || Random.value < 0.70f;
            if (conseguiu)
            {
                sons.Tocar("passo");
                EncerrarBatalhaParaMapa();
                Toast("Você fugiu da batalha.");
            }
            else
            {
                AdicionarLog("Não conseguiu fugir!");
                yield return StartCoroutine(TurnoInimigo(false));
            }
        }

        IEnumerator ExecutarAtaqueHeroi(bool magia)
        {
            Vector3 posOriginal = heroiT.position;
            if (!magia && inimigoObj != null)
            {
                Vector3 direcao = inimigoObj.transform.position - posOriginal;
                direcao.y = 0f;
                Vector3 avancar = posOriginal + direcao.normalized * 1.6f;
                float tempo = 0f;
                while (tempo < 0.18f)
                {
                    tempo += Time.deltaTime;
                    heroiT.position = Vector3.Lerp(posOriginal, avancar, tempo / 0.18f);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(0.25f);
            }

            int dano = Regras.DanoDoHeroi(save, inimigo, magia);
            inimigo.hp -= dano;
            bool fraqueza = (inimigo.def.fraqueza == 1) == magia;
            sons.Tocar(magia ? "magia" : "golpe");
            AdicionarLog((magia ? "Magia" : "Ataque") + " de " + NomeHeroi() +
                         ": " + dano + " de dano em " + inimigo.nome +
                         (fraqueza ? " (fraqueza!)" : "") + ".");

            if (inimigoObj != null)
            {
                Vector3 posInimigo = inimigoObj.transform.position;
                float tempo = 0f;
                while (tempo < 0.28f)
                {
                    tempo += Time.deltaTime;
                    inimigoObj.transform.position = posInimigo +
                        new Vector3(Random.Range(-0.14f, 0.14f), 0f, Random.Range(-0.14f, 0.14f));
                    yield return null;
                }
                inimigoObj.transform.position = posInimigo;
            }
            heroiT.position = posOriginal;

            if (inimigo.hp <= 0)
            {
                yield return StartCoroutine(VitoriaBatalhaRotina());
            }
            else
            {
                yield return StartCoroutine(TurnoInimigo(false));
            }
        }

        IEnumerator TurnoInimigo(bool defendendo)
        {
            yield return new WaitForSeconds(0.65f);
            if (inimigo == null) { batalhaOcupada = false; yield break; }
            turnoBatalha++;

            if (save.habilidades[4] && Random.value < 0.20f)
            {
                AdicionarLog(inimigo.nome + " congelou com o Coração Gelado e perdeu o turno!");
                sons.Tocar("magia");
            }
            else if (inimigo.hp < inimigo.hpMax * 0.30f && Random.value < 0.22f &&
                     !inimigo.ehChefe)
            {
                int cura = Mathf.RoundToInt(inimigo.hpMax * 0.15f);
                inimigo.hp = Mathf.Min(inimigo.hpMax, inimigo.hp + cura);
                sons.Tocar("cura");
                AdicionarLog(inimigo.nome + " se curou em " + cura + " de HP!");
            }
            else
            {
                bool especial = turnoBatalha % 3 == 0;
                int dano = Regras.DanoDoInimigo(save, inimigo, especial, defendendo);
                save.hp -= dano;
                sons.Tocar("dano");
                AdicionarLog(inimigo.nome + (especial ? " usou um golpe especial" : " atacou") +
                             ": " + dano + " de dano em você" +
                             (defendendo ? " (defesa reduziu)" : "") + ".");
                if (inimigo.def.chanceVeneno > 0f && !save.envenenado &&
                    Random.value < inimigo.def.chanceVeneno)
                {
                    save.envenenado = true;
                    AdicionarLog("Você foi envenenado! Use um antídoto.");
                }
                // Tremida rapida do heroi
                Vector3 posOriginal = heroiT.position;
                float tempo = 0f;
                while (tempo < 0.22f)
                {
                    tempo += Time.deltaTime;
                    heroiT.position = posOriginal +
                        new Vector3(Random.Range(-0.10f, 0.10f), 0f, Random.Range(-0.10f, 0.10f));
                    yield return null;
                }
                heroiT.position = posOriginal;
            }

            if (save.hp > 0 && save.envenenado)
            {
                int danoVeneno = Mathf.Max(2, Mathf.RoundToInt(Regras.HpMax(save) * 0.04f));
                save.hp -= danoVeneno;
                AdicionarLog("O veneno causa " + danoVeneno + " de dano.");
            }

            if (save.hp <= 0)
            {
                DerrotaBatalha();
                yield break;
            }
            batalhaOcupada = false;
        }

        // ---------------- Fim da batalha ----------------

        IEnumerator VitoriaBatalhaRotina()
        {
            sons.Tocar("vitoria");
            if (inimigoObj != null)
            {
                Quaternion de = inimigoObj.transform.rotation;
                Quaternion para = de * Quaternion.Euler(-82f, 0f, 0f);
                float tempo = 0f;
                while (tempo < 0.55f)
                {
                    tempo += Time.deltaTime;
                    inimigoObj.transform.rotation =
                        Quaternion.Slerp(de, para, Mathf.Clamp01(tempo / 0.55f));
                    yield return null;
                }
                yield return new WaitForSeconds(0.35f);
            }

            save.vitorias++;
            save.derrotadosPorRegiao[regiaoBatalha]++;
            save.ouro += inimigo.ouro;
            int xpGanho = EventoAtivo(5) // Estrelas Cadentes: +25% XP
                ? Mathf.RoundToInt(inimigo.xp * 1.25f) : inimigo.xp;
            string recompensa = "+" + inimigo.ouro + " de ouro, +" + xpGanho +
                " de XP" + (EventoAtivo(5) ? " (Estrelas Cadentes!)" : "") + ".";
            recompensa += GanharXp(xpGanho);
            recompensa += RegistrarProgressoMissao(0, regiaoBatalha);
            recompensa += RegistrarProgressoMissao(6, regiaoBatalha, inimigo.ouro);
            // Drop de equipamento (Lote 3): comum as vezes, chefe e
            // elite sempre, com tier conforme a regiao.
            if (tipoBatalha == 3)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, 6, 3));
            else if (tipoBatalha == 2)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 2));
            else if (tipoBatalha == 1 && arenaEtapa >= 3)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 1));
            else if (tipoBatalha == 0 && UnityEngine.Random.value < 0.18f)
                recompensa += GanharEquipamento(
                    Catalogo.SortearEquipamento(save, regiaoBatalha, 0));
            if (save.habilidades[2]) // Bencao das Mares
            {
                int cura = Mathf.RoundToInt(Regras.HpMax(save) * 0.05f);
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + cura);
                recompensa += "\nBênção das Marés: +" + cura + " de HP.";
            }

            // Arena: proxima horda ou elite
            if (tipoBatalha == 1 && arenaEtapa < 3)
            {
                arenaEtapa++;
                int cura = Mathf.RoundToInt(Regras.HpMax(save) * 0.20f);
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + cura);
                save.mp = Mathf.Min(Regras.MpMax(save),
                    save.mp + Mathf.RoundToInt(Regras.MpMax(save) * 0.20f));
                AdicionarLog(inimigo.nome + " caiu! " + recompensa);
                AdicionarLog("Você recupera o fôlego (+" + cura + " de HP). " +
                             (arenaEtapa < 3
                                 ? "Horda " + (arenaEtapa + 1) + " de 4 vem aí!"
                                 : "Agora o ELITE da arena!"));
                DefinirInimigo(CriarInimigoArena(casaBatalha, arenaEtapa));
                AdicionarLog("Entra em cena: " + inimigo.nome + "!");
                batalhaOcupada = false;
                Salvar();
                yield break;
            }

            string titulo = "Vitória!";
            string texto = inimigo.nome + " foi derrotado!\n" + recompensa;
            System.Action depois = delegate
            {
                EncerrarBatalhaParaMapa();
            };

            if (tipoBatalha == 1)
            {
                recompensa += RegistrarProgressoMissao(1, regiaoBatalha);
                texto = inimigo.nome + " foi derrotado! Você venceu a arena!\n" + recompensa;
                if (!save.arenas[regiaoBatalha - 1])
                {
                    save.arenas[regiaoBatalha - 1] = true;
                    save.habilidades[regiaoBatalha - 1] = true;
                    sons.Tocar("chave");
                    texto += "\n\nRECOMPENSA ÚNICA: " +
                             Catalogo.NomesRecompensaArena[regiaoBatalha - 1] + "\n" +
                             Catalogo.DescricoesRecompensaArena[regiaoBatalha - 1];
                }
                else
                {
                    texto += "\n(A recompensa única desta arena você já tinha.)";
                }
            }
            else if (tipoBatalha == 2)
            {
                save.chaves[regiaoBatalha - 1] = true;
                sons.Tocar("chave");
                texto += RegistrarProgressoMissao(2, regiaoBatalha);
                titulo = Catalogo.NomesChave[regiaoBatalha - 1] + " conquistada!";
                texto += "\n\nVocê agora tem " + save.TotalChaves + " de 5 chaves.\n" +
                         TextoObjetivo();
            }
            else if (tipoBatalha == 3)
            {
                save.chefeFinalDerrotado = true;
                sons.Tocar("chave");
                titulo = "O Soberano das Sombras caiu!";
                texto += "\n\nAtrás do trono, uma porta se abre... e lá está ela, " +
                         "correndo para os seus braços.";
                depois = delegate
                {
                    EncerrarBatalhaParaMapa();
                    MostrarFilhaAoLado();
                    tela = Tela.Vitoria;
                };
            }

            Salvar();
            MostrarMensagem(titulo, texto, depois);
            batalhaOcupada = false;
        }

        void DerrotaBatalha()
        {
            sons.Tocar("derrota");
            int perda = Mathf.RoundToInt(save.ouro * 0.30f);
            save.ouro -= perda;
            save.derrotas++;
            save.hp = Mathf.RoundToInt(Regras.HpMax(save) * 0.5f);
            save.mp = Regras.MpMax(save);
            save.envenenado = false;
            save.casaAtual = 0;
            casaAnterior = -1;
            string texto = (tipoBatalha == 1
                    ? "Você caiu na arena e foi carregado de volta ao vilarejo."
                    : "Você desmaiou e acordou na hospedaria do Vilarejo Inicial.") +
                "\n\nPerdeu " + perda + " de ouro carregado (o do banco está a salvo: " +
                save.banco + ").\nHP restaurado pela metade. " + TextoObjetivo();
            Salvar();
            MostrarMensagem("Derrota...", texto, delegate
            {
                EncerrarBatalhaParaMapa();
                PosicionarHeroiNaCasa(0);
            });
            batalhaOcupada = false;
        }

        void EncerrarBatalhaParaMapa()
        {
            if (inimigoObj != null) Destroy(inimigoObj);
            if (anelBatalha != null) Destroy(anelBatalha);
            anelBatalha = null;
            inimigoObj = null;
            inimigo = null;
            mostrandoItensBatalha = false;
            batalhaOcupada = false;
            tela = Tela.Mapa;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            cameraSnap = true;
            Salvar();
        }

        // ---------------- Interface da batalha ----------------

        void DesenharBatalha()
        {
            DesenharHud();
            if (inimigo == null) return;

            // Painel do inimigo
            float painelW = Mathf.Min(460f * escalaUI, Screen.width * 0.46f);
            Rect painelInimigo = new Rect(Screen.width - painelW - 16f * escalaUI,
                                          176f * escalaUI, painelW, 104f * escalaUI);
            Painel(painelInimigo);
            string selo = tipoBatalha == 3 ? "CHEFE FINAL"
                : tipoBatalha == 2 ? "SUBCHEFE - " + Catalogo.NomesChave[regiaoBatalha - 1]
                : tipoBatalha == 1 ? (arenaEtapa >= 3 ? "ELITE DA ARENA"
                                        : "ARENA - horda " + (arenaEtapa + 1) + "/4")
                : Catalogo.NomesRegiao[regiaoBatalha];
            GUI.Label(new Rect(painelInimigo.x + 16f * escalaUI, painelInimigo.y + 8f * escalaUI,
                               painelW - 32f * escalaUI, 34f * escalaUI),
                      inimigo.nome, estiloTexto);
            GUI.Label(new Rect(painelInimigo.x + 16f * escalaUI, painelInimigo.y + 40f * escalaUI,
                               painelW - 32f * escalaUI, 26f * escalaUI),
                      selo, estiloPequeno);
            Barra(new Rect(painelInimigo.x + 16f * escalaUI, painelInimigo.y + 68f * escalaUI,
                           painelW - 32f * escalaUI, 24f * escalaUI),
                  (float)Mathf.Max(0, inimigo.hp) / inimigo.hpMax,
                  new Color(0.88f, 0.30f, 0.25f),
                  "HP " + Mathf.Max(0, inimigo.hp) + "/" + inimigo.hpMax);

            // Registro da batalha
            float logW = Mathf.Min(640f * escalaUI, Screen.width * 0.56f);
            float logH = 196f * escalaUI;
            Rect painelLog = new Rect(16f * escalaUI, Screen.height - logH - 16f * escalaUI,
                                      logW, logH);
            Painel(painelLog, true);
            int inicio = Mathf.Max(0, logBatalha.Count - 7);
            string textoLog = "";
            for (int i = inicio; i < logBatalha.Count; i++)
                textoLog += logBatalha[i] + "\n";
            GUI.Label(new Rect(painelLog.x + 16f * escalaUI, painelLog.y + 10f * escalaUI,
                               logW - 32f * escalaUI, logH - 20f * escalaUI),
                      textoLog, estiloPequeno);

            // Acoes
            float acoesW = Mathf.Min(430f * escalaUI, Screen.width * 0.40f);
            Rect painelAcoes = new Rect(Screen.width - acoesW - 16f * escalaUI,
                                        Screen.height - logH - 16f * escalaUI,
                                        acoesW, logH);
            Painel(painelAcoes);
            GUI.enabled = !batalhaOcupada;
            if (mostrandoItensBatalha)
            {
                float y = painelAcoes.y + 12f * escalaUI;
                for (int i = 0; i < Catalogo.Itens.Length; i++)
                {
                    GUI.enabled = !batalhaOcupada && save.itens[i] > 0 && i != 4;
                    if (Botao(new Rect(painelAcoes.x + 14f * escalaUI, y,
                                       acoesW - 28f * escalaUI, 32f * escalaUI),
                              Catalogo.Itens[i].nome + "  x" + save.itens[i] +
                              (i == 4 ? " (não usa em batalha)" : "")))
                    {
                        AcaoItemBatalha(i);
                    }
                    y += 38f * escalaUI;
                }
                GUI.enabled = !batalhaOcupada;
                if (Botao(new Rect(painelAcoes.x + 14f * escalaUI, y,
                                   acoesW - 28f * escalaUI, 32f * escalaUI), "VOLTAR"))
                    mostrandoItensBatalha = false;
            }
            else
            {
                float bw = (acoesW - 42f * escalaUI) / 2f;
                float bh = 58f * escalaUI;
                float x0 = painelAcoes.x + 14f * escalaUI;
                float y0 = painelAcoes.y + 14f * escalaUI;
                if (Botao(new Rect(x0, y0, bw, bh), "ATACAR", true))
                    AcaoAtacar(false);
                GUI.enabled = !batalhaOcupada && save.mp >= Regras.CustoMagia;
                if (Botao(new Rect(x0 + bw + 14f * escalaUI, y0, bw, bh),
                          "MAGIA (" + Regras.CustoMagia + " MP)", true))
                    AcaoAtacar(true);
                GUI.enabled = !batalhaOcupada;
                if (Botao(new Rect(x0, y0 + bh + 12f * escalaUI, bw, bh), "DEFENDER"))
                    AcaoDefender();
                if (Botao(new Rect(x0 + bw + 14f * escalaUI, y0 + bh + 12f * escalaUI, bw, bh),
                          "ITEM"))
                    mostrandoItensBatalha = true;
                GUI.enabled = !batalhaOcupada && tipoBatalha == 0;
                if (Botao(new Rect(x0, y0 + (bh + 12f * escalaUI) * 2f,
                                   acoesW - 28f * escalaUI, bh - 8f * escalaUI),
                          tipoBatalha == 0 ? "FUGIR" : "SEM FUGA NESTA BATALHA"))
                    AcaoFugir();
                GUI.enabled = true;
            }
            GUI.enabled = true;
        }
    }
}
