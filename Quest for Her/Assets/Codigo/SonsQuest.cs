using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Sons sintetizados por codigo (sem arquivos de audio).
    //
    // Lote 9: efeitos em camadas (tom + harmonicos + ruido filtrado),
    // temas por bioma com melodia + arpejo de harmonia + baixo +
    // pad de acordes + ambiente (+ percussao leve onde combina),
    // volumes de musica e de efeitos separados e persistidos em
    // PlayerPrefs (chaves proprias, fora do save do jogo).
    //
    // Desempenho: nada e gerado no Awake. Cada efeito e gerado na
    // primeira vez que toca (clipes curtos a 22050 Hz: o maior tem
    // ~1,3 s) e fica em cache; cada tema (loop de 16 s) so e gerado
    // ao entrar na regiao/tela dele, gerado em fatias de ~3 ms
    // por frame para nao travar a troca de regiao/batalha, tambem
    // com cache. Quem quiser
    // esquentar o cache sem travar um frame pode chamar
    // PrecarregarProximoEssencial() uma vez por frame na tela de
    // titulo ate retornar false.
    //
    // Sem estourar: todo clipe passa por limitador de pico (efeitos
    // no maximo 0,89; temas normalizados para pico 0,75) e os
    // volumes de saida ficam abaixo disso. Efeitos tocam num pool
    // de 8 vozes com anti-repeticao por nome, entao o mesmo som
    // chamado varias vezes no mesmo frame nao soma consigo mesmo.
    // O ruido usa gerador proprio com semente fixa: nao consome o
    // Random do jogo (roleta/sorteios ficam intactos).
    //
    // API publica:
    //   Tocar(nome) / Tocar(nome, escalaVolume, tom)
    //   DefinirTemaMusica(tema)   titulo, vila, vulcao, deserto,
    //                             ilhas, floresta, gelo, sombras,
    //                             batalha (crossfade de ~1,6 s)
    //   DefinirMusicaLigada(bool) liga/desliga (o save guarda isso)
    //   VolumeMusica / VolumeEfeitos          0..1
    //   DefinirVolumeMusica(v, salvar)        idem efeitos
    //   AjustarVolumeMusica(delta) -> novo    idem efeitos
    //   SalvarVolumes() / RestaurarVolumesPadrao()
    //   PrecarregarProximoEssencial() -> ainda falta gerar?
    //
    // Nomes de efeito: foco, confirmar, voltar, clique (legado,
    // confirmacao neutra), negado, passo, roleta (tique do giro),
    // roletaParada, bauAbrir, bauPremio, bauVazio, armadilha,
    // moeda, chave, golpe, magia, dano, cura, portao, vitoria,
    // derrota, subiuNivel, eventoSemana, missaoPronta, entrega,
    // viajante, bardo.
    public class SonsQuest : MonoBehaviour
    {
        const int Taxa = 22050;
        const float PicoMaximoEfeito = 0.89f;
        const float PicoTema = 0.75f;
        const int TotalVozes = 8;

        public const float VolumeMusicaPadrao = 0.75f;
        public const float VolumeEfeitosPadrao = 0.85f;
        const string ChaveVolumeMusica = "QuestForHer.VolumeMusica";
        const string ChaveVolumeEfeitos = "QuestForHer.VolumeEfeitos";

        // Efeitos: pool de vozes (uma por som simultaneo).
        readonly AudioSource[] vozes = new AudioSource[TotalVozes];
        readonly float[] escalaDaVoz = new float[TotalVozes];
        int proximaVoz;
        int contadorToques;
        readonly Dictionary<string, AudioClip> clips =
            new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> ultimoToque =
            new Dictionary<string, float>();

        // Musica: duas fontes em loop para o crossfade.
        AudioSource musicaA;
        AudioSource musicaB;
        bool usandoA = true;
        string temaAtual = "";
        float volumeTemaAtual;
        float volumeTemaAnterior;
        float crossfade = 1f; // 0..1, 1 = troca terminada
        bool musicaLigada = true;
        readonly Dictionary<string, AudioClip> temas =
            new Dictionary<string, AudioClip>();
        // Tema pedido mas ainda gerando em fatias (ver
        // GerarTemaEmFatias): o atual continua tocando ate o novo
        // ficar pronto. So o ultimo pedido vale.
        string temaPendente = "";
        readonly HashSet<string> temasGerando =
            new HashSet<string>();

        float volumeMusica = VolumeMusicaPadrao;
        float volumeEfeitos = VolumeEfeitosPadrao;
        // Abaixamento temporario da musica sob sons grandes
        // (vitoria, derrota, portao, premio do bau...).
        float fatorAbaixamento = 1f;
        float abaixamentoAlvo = 1f;
        float abaixamentoAte;

        public bool MusicaLigada { get { return musicaLigada; } }
        public string TemaAtual { get { return temaAtual; } }
        public float VolumeMusica { get { return volumeMusica; } }
        public float VolumeEfeitos { get { return volumeEfeitos; } }

        void Awake()
        {
            volumeMusica = Mathf.Clamp01(PlayerPrefs.GetFloat(
                ChaveVolumeMusica, VolumeMusicaPadrao));
            volumeEfeitos = Mathf.Clamp01(PlayerPrefs.GetFloat(
                ChaveVolumeEfeitos, VolumeEfeitosPadrao));
            for (int i = 0; i < TotalVozes; i++)
            {
                AudioSource v = gameObject.AddComponent<AudioSource>();
                v.playOnAwake = false;
                v.loop = false;
                v.volume = volumeEfeitos;
                vozes[i] = v;
                escalaDaVoz[i] = 1f;
            }
            musicaA = CriarFonteMusica();
            musicaB = CriarFonteMusica();
            // Nenhum clipe gerado aqui: tudo e preguicoso (ver topo).
        }

        private AudioSource CriarFonteMusica()
        {
            AudioSource f = gameObject.AddComponent<AudioSource>();
            f.playOnAwake = false;
            f.loop = true;
            f.volume = 0f;
            return f;
        }

        // ---------------- Volumes ----------------

        // salvar=false serve para arrastar um slider sem gravar no
        // disco a cada frame; ao soltar, chamar SalvarVolumes().
        // Para botoes de passo (esquerda/direita na pausa), o padrao
        // salvar=true ja resolve.
        public void DefinirVolumeMusica(float volume, bool salvar = true)
        {
            volumeMusica = Mathf.Clamp01(volume);
            AplicarVolumesMusica();
            if (salvar) SalvarVolumes();
        }

        public void DefinirVolumeEfeitos(float volume, bool salvar = true)
        {
            volumeEfeitos = Mathf.Clamp01(volume);
            for (int i = 0; i < TotalVozes; i++)
                if (vozes[i] != null)
                    vozes[i].volume = volumeEfeitos * escalaDaVoz[i];
            if (salvar) SalvarVolumes();
        }

        // Atalhos para a pausa: AjustarVolumeMusica(0.1f) ao apertar
        // direita, (-0.1f) ao apertar esquerda. Retorna o novo valor
        // (0..1) para a tela mostrar em porcentagem.
        public float AjustarVolumeMusica(float delta)
        {
            DefinirVolumeMusica(volumeMusica + delta);
            return volumeMusica;
        }

        public float AjustarVolumeEfeitos(float delta)
        {
            DefinirVolumeEfeitos(volumeEfeitos + delta);
            return volumeEfeitos;
        }

        public void SalvarVolumes()
        {
            PlayerPrefs.SetFloat(ChaveVolumeMusica, volumeMusica);
            PlayerPrefs.SetFloat(ChaveVolumeEfeitos, volumeEfeitos);
            PlayerPrefs.Save();
        }

        public void RestaurarVolumesPadrao()
        {
            DefinirVolumeMusica(VolumeMusicaPadrao, false);
            DefinirVolumeEfeitos(VolumeEfeitosPadrao, false);
            SalvarVolumes();
        }

        public void DefinirMusicaLigada(bool ligada)
        {
            musicaLigada = ligada;
            AplicarVolumesMusica();
        }

        // ---------------- Efeitos ----------------

        // Toca um efeito pelo nome (gera na primeira vez, depois usa
        // o cache). escalaVolume multiplica so este toque (0..1,5);
        // tom e a altura (1 = normal, 1,06 = um semitom acima) e
        // serve, por exemplo, para o tique da roleta subir conforme
        // ela desacelera. Nome desconhecido: silencio, sem erro.
        public void Tocar(string nome, float escalaVolume = 1f,
                          float tom = 1f)
        {
            if (string.IsNullOrEmpty(nome) || volumeEfeitos <= 0f) return;
            float agora = Time.unscaledTime;
            float anterior;
            if (ultimoToque.TryGetValue(nome, out anterior) &&
                agora - anterior < IntervaloMinimo(nome))
                return; // mesmo som repetido no mesmo instante
            AudioClip clip = ObterEfeito(nome);
            if (clip == null) return;
            ultimoToque[nome] = agora;
            contadorToques++;

            int voz = EscolherVoz();
            AudioSource fonte = vozes[voz];
            float escala = Mathf.Clamp(escalaVolume, 0f, 1.5f);
            escalaDaVoz[voz] = escala;
            fonte.clip = clip;
            fonte.volume = volumeEfeitos * escala;
            fonte.pitch = Mathf.Clamp(tom, 0.5f, 2f) *
                          VariacaoDeTom(nome);
            fonte.Play();

            if (AbaixaMusica(nome))
            {
                abaixamentoAlvo = 0.5f;
                abaixamentoAte = agora + 1.1f;
            }
        }

        static float IntervaloMinimo(string nome)
        {
            switch (nome)
            {
                case "roleta": return 0.02f;
                case "foco":
                case "clique": return 0.04f;
                case "passo": return 0.09f;
                default: return 0.06f;
            }
        }

        // Passo e tique variam um pouquinho de altura a cada toque
        // para nao soar robotico; menu fica sempre igual.
        float VariacaoDeTom(string nome)
        {
            if (nome == "passo")
                return new[] { 0.94f, 1f, 1.06f, 1f }[contadorToques % 4];
            if (nome == "roleta")
                return new[] { 0.97f, 1f, 1.03f, 1f }[contadorToques % 4];
            return 1f;
        }

        static bool AbaixaMusica(string nome)
        {
            return nome == "vitoria" || nome == "derrota" ||
                   nome == "portao" || nome == "bauPremio" ||
                   nome == "subiuNivel" || nome == "chave";
        }

        int EscolherVoz()
        {
            for (int i = 0; i < TotalVozes; i++)
            {
                int candidata = (proximaVoz + i) % TotalVozes;
                if (vozes[candidata] != null && !vozes[candidata].isPlaying)
                {
                    proximaVoz = (candidata + 1) % TotalVozes;
                    return candidata;
                }
            }
            // Todas ocupadas: rouba a mais antiga da fila.
            int roubada = proximaVoz;
            proximaVoz = (proximaVoz + 1) % TotalVozes;
            return roubada;
        }

        static readonly string[] Essenciais =
        {
            "foco", "confirmar", "voltar", "negado", "clique",
            "roleta", "roletaParada", "passo"
        };
        int indicePrecarregar;

        // Gera um efeito essencial por chamada (menu/roleta/passo).
        // Retorna true enquanto ainda falta algum. Pensado para a
        // tela de titulo chamar uma vez por frame, sem micro-pausa.
        public bool PrecarregarProximoEssencial()
        {
            while (indicePrecarregar < Essenciais.Length)
            {
                string nome = Essenciais[indicePrecarregar++];
                if (!clips.ContainsKey(nome))
                {
                    ObterEfeito(nome);
                    return indicePrecarregar < Essenciais.Length;
                }
            }
            return false;
        }

        AudioClip ObterEfeito(string nome)
        {
            AudioClip clip;
            if (clips.TryGetValue(nome, out clip)) return clip;
            clip = GerarEfeito(nome);
            if (clip != null) clips[nome] = clip;
            return clip;
        }

        // Receitas dos efeitos. Cada um monta camadas num buffer e
        // passa pelo limitador de pico no fim.
        AudioClip GerarEfeito(string nome)
        {
            float[] d;
            switch (nome)
            {
                case "foco": // menu: blip curto e discreto
                    d = NovoBuffer(0.07f);
                    Tom(d, 0f, 0.07f, 1047f, 1175f, 0.20f, 0.004f, 6f,
                        0.25f, 0f);
                    break;
                case "confirmar": // menu: dois tons subindo
                    d = NovoBuffer(0.24f);
                    Tom(d, 0f, 0.14f, 784f, 784f, 0.30f, 0.004f, 5f,
                        0.30f, 0.10f);
                    Tom(d, 0.07f, 0.17f, 1175f, 1175f, 0.32f, 0.004f,
                        4f, 0.30f, 0.10f);
                    break;
                case "voltar": // menu: dois tons descendo, mais macio
                    d = NovoBuffer(0.24f);
                    Tom(d, 0f, 0.14f, 659f, 659f, 0.26f, 0.005f, 5f,
                        0.25f, 0f);
                    Tom(d, 0.07f, 0.17f, 494f, 494f, 0.27f, 0.005f, 4f,
                        0.25f, 0f);
                    break;
                case "clique": // legado: confirmacao neutra
                    d = NovoBuffer(0.09f);
                    Tom(d, 0f, 0.09f, 880f, 990f, 0.24f, 0.003f, 7f,
                        0.30f, 0f);
                    Ruido(d, 0f, 0.03f, 0.10f, 0.80f, 0.002f, 8f, 7,
                          true);
                    break;
                case "negado": // dois tons graves descendo
                    d = NovoBuffer(0.30f);
                    Tom(d, 0f, 0.15f, 220f, 220f, 0.30f, 0.006f, 3f,
                        0.35f, 0.18f);
                    Tom(d, 0.13f, 0.17f, 185f, 174f, 0.32f, 0.006f, 3f,
                        0.35f, 0.18f);
                    break;
                case "passo": // baque abafado + atrito curto
                    d = NovoBuffer(0.13f);
                    Tom(d, 0f, 0.12f, 110f, 62f, 0.34f, 0.004f, 6f,
                        0.20f, 0f);
                    Ruido(d, 0f, 0.09f, 0.55f, 0.18f, 0.003f, 7f, 13,
                          false);
                    break;
                case "roleta": // tique do giro: pino batendo na
                    // lingueta do ponteiro (Lote 11: mais seco e
                    // curto, para acompanhar o giro rapido do
                    // comeco sem virar zumbido; quem chama sobe o
                    // tom conforme desacelera)
                    d = NovoBuffer(0.045f);
                    Tom(d, 0f, 0.045f, 2093f, 1760f, 0.22f, 0.001f,
                        11f, 0.25f, 0f);
                    Ruido(d, 0f, 0.028f, 0.30f, 0.88f, 0.001f, 12f,
                          17, true);
                    Tom(d, 0f, 0.03f, 523f, 392f, 0.12f, 0.001f, 10f,
                        0.20f, 0f);
                    break;
                case "roletaParada": // baque + sininho de chegada
                    d = NovoBuffer(0.50f);
                    Tom(d, 0f, 0.16f, 180f, 90f, 0.34f, 0.003f, 6f,
                        0.20f, 0f);
                    Ruido(d, 0f, 0.05f, 0.22f, 0.50f, 0.002f, 9f, 19,
                          false);
                    Tom(d, 0.03f, 0.30f, 784f, 784f, 0.24f, 0.004f, 4f,
                        0.35f, 0f);
                    Tom(d, 0.11f, 0.32f, 1047f, 1047f, 0.26f, 0.004f,
                        3.5f, 0.35f, 0f);
                    Tom(d, 0.19f, 0.31f, 1319f, 1319f, 0.24f, 0.004f,
                        3f, 0.35f, 0f);
                    break;
                case "bauAbrir": // trinco + rangido da tampa
                    d = NovoBuffer(0.60f);
                    Ruido(d, 0f, 0.05f, 0.36f, 0.70f, 0.002f, 8f, 23,
                          true);
                    Tom(d, 0f, 0.10f, 320f, 210f, 0.26f, 0.004f, 6f,
                        0.30f, 0.10f);
                    Tom(d, 0.08f, 0.42f, 150f, 95f, 0.26f, 0.05f, 2.2f,
                        0.45f, 0.25f, 9f, 0.05f);
                    Tom(d, 0.10f, 0.36f, 880f, 1320f, 0.07f, 0.06f,
                        2.5f, 0f, 0f, 7f, 0.03f);
                    Ruido(d, 0.08f, 0.40f, 0.20f, 0.25f, 0.05f, 3f, 29,
                          false);
                    break;
                case "bauPremio": // arpejo brilhante + moedas
                    d = NovoBuffer(0.80f);
                    Notas(d, new[] { 1047f, 1319f, 1568f, 2093f },
                          0f, 0.09f, 0.42f, 0.26f, 0.40f);
                    Ruido(d, 0.05f, 0.45f, 0.10f, 0.90f, 0.01f, 4f, 31,
                          true);
                    Tom(d, 0.30f, 0.45f, 2637f, 2637f, 0.10f, 0.005f,
                        3f, 0.30f, 0f);
                    break;
                case "bauVazio": // baque oco e descida curta
                    d = NovoBuffer(0.45f);
                    Tom(d, 0f, 0.30f, 150f, 95f, 0.34f, 0.004f, 5f,
                        0.25f, 0f);
                    Tom(d, 0.05f, 0.28f, 330f, 262f, 0.18f, 0.01f, 4f,
                        0.20f, 0f);
                    Ruido(d, 0f, 0.08f, 0.20f, 0.30f, 0.003f, 7f, 37,
                          false);
                    break;
                case "armadilha": // estalo + queda
                    d = NovoBuffer(0.45f);
                    Ruido(d, 0f, 0.06f, 0.42f, 0.75f, 0.001f, 9f, 41,
                          true);
                    Tom(d, 0.02f, 0.38f, 440f, 196f, 0.30f, 0.005f, 3.5f,
                        0.40f, 0.20f);
                    Tom(d, 0.10f, 0.30f, 220f, 147f, 0.20f, 0.01f, 4f,
                        0.30f, 0f);
                    break;
                case "moeda":
                    d = NovoBuffer(0.34f);
                    Tom(d, 0f, 0.16f, 988f, 988f, 0.26f, 0.003f, 5f,
                        0.40f, 0f);
                    Tom(d, 0.08f, 0.26f, 1319f, 1319f, 0.28f, 0.003f,
                        3.5f, 0.40f, 0f);
                    break;
                case "chave": // brilho subindo (chave/elixir)
                    d = NovoBuffer(0.75f);
                    Notas(d, new[] { 784f, 988f, 1175f, 1568f },
                          0f, 0.11f, 0.40f, 0.26f, 0.40f);
                    Tom(d, 0.36f, 0.38f, 2093f, 2093f, 0.12f, 0.005f,
                        3f, 0.30f, 0f);
                    break;
                case "golpe":
                    d = NovoBuffer(0.20f);
                    Ruido(d, 0f, 0.14f, 0.50f, 0.55f, 0.002f, 7f, 43,
                          false);
                    Tom(d, 0f, 0.18f, 190f, 75f, 0.42f, 0.003f, 6f,
                        0.30f, 0.10f);
                    break;
                case "magia":
                    d = NovoBuffer(0.42f);
                    Tom(d, 0f, 0.42f, 500f, 1250f, 0.30f, 0.03f, 2.2f,
                        0.35f, 0.10f, 11f, 0.04f);
                    Ruido(d, 0.05f, 0.32f, 0.08f, 0.90f, 0.04f, 3f, 47,
                          true);
                    break;
                case "dano":
                    d = NovoBuffer(0.28f);
                    Tom(d, 0f, 0.28f, 330f, 135f, 0.36f, 0.004f, 3.5f,
                        0.40f, 0.20f);
                    Ruido(d, 0f, 0.16f, 0.30f, 0.45f, 0.003f, 6f, 53,
                          false);
                    break;
                case "cura":
                    d = NovoBuffer(0.60f);
                    Notas(d, new[] { 523f, 659f, 784f },
                          0f, 0.12f, 0.42f, 0.24f, 0.25f);
                    Tom(d, 0.24f, 0.36f, 1047f, 1047f, 0.14f, 0.02f,
                        2.5f, 0.25f, 0f);
                    break;
                case "portao": // pedra grave + sino distante
                    d = NovoBuffer(1.30f);
                    Tom(d, 0f, 1.20f, 65f, 98f, 0.42f, 0.08f, 1.4f,
                        0.35f, 0.15f);
                    Ruido(d, 0f, 0.90f, 0.30f, 0.12f, 0.08f, 2f, 59,
                          false);
                    Tom(d, 0.35f, 0.90f, 196f, 196f, 0.16f, 0.01f, 2f,
                        0.40f, 0.15f);
                    Tom(d, 0.35f, 0.90f, 294f, 294f, 0.10f, 0.01f, 2f,
                        0.30f, 0f);
                    break;
                case "vitoria": // fanfarra curta com acorde final
                    d = NovoBuffer(1.20f);
                    Notas(d, new[] { 523f, 659f, 784f, 1047f },
                          0f, 0.14f, 0.40f, 0.30f, 0.30f);
                    Tom(d, 0.56f, 0.62f, 523f, 523f, 0.18f, 0.01f, 2f,
                        0.30f, 0.10f);
                    Tom(d, 0.56f, 0.62f, 659f, 659f, 0.18f, 0.01f, 2f,
                        0.30f, 0.10f);
                    Tom(d, 0.56f, 0.62f, 784f, 784f, 0.18f, 0.01f, 2f,
                        0.30f, 0.10f);
                    Tom(d, 0.56f, 0.62f, 1047f, 1047f, 0.20f, 0.01f,
                        2f, 0.35f, 0.10f);
                    Ruido(d, 0.50f, 0.45f, 0.07f, 0.90f, 0.02f, 3.5f,
                          61, true);
                    break;
                case "derrota": // descida menor com harmonia grave
                    d = NovoBuffer(1.35f);
                    Notas(d, new[] { 392f, 330f, 262f, 196f },
                          0f, 0.24f, 0.55f, 0.28f, 0.25f);
                    Tom(d, 0f, 1.10f, 98f, 98f, 0.16f, 0.05f, 1.6f,
                        0.30f, 0f);
                    Tom(d, 0.72f, 0.60f, 147f, 147f, 0.14f, 0.02f, 2f,
                        0.25f, 0f);
                    break;
                case "subiuNivel":
                    d = NovoBuffer(0.90f);
                    Notas(d, new[] { 659f, 784f, 988f, 1319f },
                          0f, 0.11f, 0.45f, 0.28f, 0.35f);
                    Tom(d, 0.44f, 0.44f, 1568f, 1568f, 0.16f, 0.008f,
                        2.5f, 0.35f, 0f);
                    Ruido(d, 0.30f, 0.40f, 0.07f, 0.90f, 0.02f, 3.5f,
                          67, true);
                    break;
                case "eventoSemana":
                    d = NovoBuffer(0.65f);
                    Notas(d, new[] { 659f, 784f, 988f },
                          0f, 0.15f, 0.42f, 0.27f, 0.30f);
                    break;
                case "missaoPronta":
                    d = NovoBuffer(0.50f);
                    Notas(d, new[] { 784f, 1047f },
                          0f, 0.14f, 0.40f, 0.28f, 0.30f);
                    break;
                case "entrega":
                    d = NovoBuffer(0.85f);
                    Notas(d, new[] { 523f, 659f, 784f, 1047f, 1319f },
                          0f, 0.12f, 0.42f, 0.27f, 0.30f);
                    break;
                case "viajante":
                    d = NovoBuffer(0.42f);
                    Notas(d, new[] { 587f, 740f },
                          0f, 0.13f, 0.36f, 0.24f, 0.25f);
                    break;
                case "bardo": // dedilhado de alaude
                    d = NovoBuffer(0.95f);
                    Notas(d, new[] { 440f, 554f, 659f, 554f, 440f },
                          0f, 0.16f, 0.42f, 0.26f, 0.20f);
                    Tom(d, 0f, 0.80f, 220f, 220f, 0.10f, 0.01f, 2f,
                        0.25f, 0f);
                    break;
                default:
                    return null;
            }
            LimitarPico(d, PicoMaximoEfeito);
            return CriarClip("efeito_" + nome, d);
        }

        // ---------------- Sintese basica ----------------

        static float[] NovoBuffer(float duracao)
        {
            return new float[Mathf.Max(1, Mathf.RoundToInt(Taxa * duracao))];
        }

        // Tom com varredura de frequencia, harmonicos 2/3, vibrato
        // opcional e envelope ataque + decaimento exponencial, com
        // fade nos ultimos 15% para nunca cortar seco.
        static void Tom(float[] dados, float inicio, float duracao,
                        float freqInicio, float freqFim, float volume,
                        float ataque, float decaimento,
                        float harmonico2, float harmonico3,
                        float vibratoHz = 0f, float vibratoProf = 0f)
        {
            int de = Mathf.RoundToInt(inicio * Taxa);
            int total = Mathf.RoundToInt(duracao * Taxa);
            float fase = 0f;
            float normaliza = 1f + harmonico2 + harmonico3;
            for (int i = 0; i < total && de + i < dados.Length; i++)
            {
                float t = (float)i / Taxa;
                float frac = total > 1 ? (float)i / (total - 1) : 1f;
                float freq = Mathf.Lerp(freqInicio, freqFim, frac);
                if (vibratoHz > 0f)
                    freq *= 1f + vibratoProf *
                        Mathf.Sin(2f * Mathf.PI * vibratoHz * t);
                fase += 2f * Mathf.PI * freq / Taxa;
                float envelope = Mathf.Min(1f, t / Mathf.Max(ataque, 0.001f)) *
                                 Mathf.Exp(-decaimento * frac);
                if (frac > 0.85f)
                    envelope *= 0.5f + 0.5f * Mathf.Cos(
                        Mathf.PI * (frac - 0.85f) / 0.15f);
                float valor = Mathf.Sin(fase) +
                              harmonico2 * Mathf.Sin(fase * 2f) +
                              harmonico3 * Mathf.Sin(fase * 3f);
                dados[de + i] += valor / normaliza * volume * envelope;
            }
        }

        // Sequencia de notas dedilhadas (cada uma com a quinta
        // abaixo bem baixinha, como harmonia).
        static void Notas(float[] dados, float[] frequencias,
                          float inicio, float passoNota, float durNota,
                          float volume, float harmonico2)
        {
            for (int n = 0; n < frequencias.Length; n++)
            {
                float comeco = inicio + n * passoNota;
                Tom(dados, comeco, durNota, frequencias[n],
                    frequencias[n], volume, 0.005f, 3.2f, harmonico2, 0.08f);
                Tom(dados, comeco, durNota, frequencias[n] * 0.5f,
                    frequencias[n] * 0.5f, volume * 0.35f, 0.008f, 2.6f,
                    0.20f, 0f);
            }
        }

        // Ruido filtrado (um polo). suavidade baixa = abafado
        // (passo, pedra); passaAlta = brilho/estalo (moedas, tique).
        // Semente fixa: mesmo som sempre, sem tocar no Random do jogo.
        static void Ruido(float[] dados, float inicio, float duracao,
                          float volume, float suavidade, float ataque,
                          float decaimento, int semente, bool passaAlta)
        {
            int de = Mathf.RoundToInt(inicio * Taxa);
            int total = Mathf.RoundToInt(duracao * Taxa);
            uint estado = (uint)(semente * 2654435761u + 12345u);
            float filtro = 0f;
            for (int i = 0; i < total && de + i < dados.Length; i++)
            {
                float t = (float)i / Taxa;
                float frac = total > 1 ? (float)i / (total - 1) : 1f;
                estado = estado * 1664525u + 1013904223u;
                float bruto = ((estado >> 8) & 0xFFFFu) / 32767.5f - 1f;
                filtro += suavidade * (bruto - filtro);
                float saida = passaAlta ? bruto - filtro : filtro;
                float envelope = Mathf.Min(1f, t / Mathf.Max(ataque, 0.001f)) *
                                 Mathf.Exp(-decaimento * frac);
                if (frac > 0.85f)
                    envelope *= 0.5f + 0.5f * Mathf.Cos(
                        Mathf.PI * (frac - 0.85f) / 0.15f);
                dados[de + i] += saida * volume * envelope;
            }
        }

        // Limitador de pico: so abaixa se passar do teto (preserva
        // o volume relativo pensado para cada efeito).
        static void LimitarPico(float[] dados, float teto)
        {
            float pico = 0f;
            for (int i = 0; i < dados.Length; i++)
                pico = Mathf.Max(pico, Mathf.Abs(dados[i]));
            if (pico <= teto || pico <= 0f) return;
            float ganho = teto / pico;
            for (int i = 0; i < dados.Length; i++) dados[i] *= ganho;
        }

        // Normaliza para o pico alvo (sobe ou desce): temas ficam
        // todos no mesmo nivel, sem um bioma gritar mais que outro.
        static void NormalizarPico(float[] dados, float alvo)
        {
            float pico = 0f;
            for (int i = 0; i < dados.Length; i++)
                pico = Mathf.Max(pico, Mathf.Abs(dados[i]));
            if (pico <= 0f) return;
            float ganho = alvo / pico;
            for (int i = 0; i < dados.Length; i++) dados[i] *= ganho;
        }

        static AudioClip CriarClip(string nome, float[] dados)
        {
            AudioClip clip = AudioClip.Create(nome, dados.Length, 1,
                                              Taxa, false);
            clip.SetData(dados, 0);
            return clip;
        }

        // ---------------- Musica por bioma ----------------

        // Pede um tema. Repetir o mesmo nao faz nada; trocar faz
        // crossfade sem corte. Tema desconhecido: mantem o atual.
        public void DefinirTemaMusica(string tema)
        {
            if (string.IsNullOrEmpty(tema)) return;
            if (tema == temaAtual)
            {
                // Voltou ao tema que ja toca: cancela o pedido
                // pendente (a geracao dele aborta na proxima fatia).
                temaPendente = "";
                return;
            }
            if (tema == temaPendente) return; // ja gerando
            AudioClip clip;
            if (temas.TryGetValue(tema, out clip))
            {
                temaPendente = "";
                AplicarTema(tema, clip);
                return;
            }
            ReceitaTema receita = Receita(tema);
            if (receita == null)
            {
                temaPendente = ""; // desconhecido: mantem o atual
                return;
            }
            // Sem cache: gera em fatias por frame (o loop de 16 s
            // sao ~362 mil amostras com varias funcoes por amostra;
            // gerar de uma vez travava o frame ao entrar na regiao/
            // batalha, pior no Xbox). O tema atual segue tocando e
            // o crossfade comeca quando o novo ficar pronto.
            temaPendente = tema;
            if (temasGerando.Add(tema))
                StartCoroutine(GerarTemaEmFatias(tema, receita));
        }

        void AplicarTema(string tema, AudioClip clip)
        {
            AudioSource nova = usandoA ? musicaB : musicaA;
            usandoA = !usandoA;
            nova.clip = clip;
            nova.volume = 0f;
            nova.Play();
            volumeTemaAnterior = VolumeBaseDoTema(temaAtual);
            temaAtual = tema;
            volumeTemaAtual = VolumeBaseDoTema(tema);
            crossfade = 0f;
        }

        // Nivel da fonte antes do VolumeMusica do jogador. Prudente:
        // a musica fica atras dos efeitos e da leitura.
        static float VolumeBaseDoTema(string tema)
        {
            if (tema == "batalha" || tema == "sombras") return 0.24f;
            return 0.27f;
        }

        void Update()
        {
            if (musicaA == null || musicaB == null) return;
            if (crossfade < 1f)
                crossfade = Mathf.Min(1f,
                    crossfade + Time.unscaledDeltaTime / 1.6f);
            // Abaixamento sob sons grandes, voltando suave.
            float alvo = Time.unscaledTime < abaixamentoAte
                ? abaixamentoAlvo : 1f;
            fatorAbaixamento = Mathf.MoveTowards(fatorAbaixamento, alvo,
                Time.unscaledDeltaTime * 2.5f);
            AplicarVolumesMusica();
            AudioSource anterior = usandoA ? musicaB : musicaA;
            if (crossfade >= 1f && anterior.isPlaying)
                anterior.Stop();
        }

        void AplicarVolumesMusica()
        {
            if (musicaA == null || musicaB == null) return;
            if (!musicaLigada || volumeMusica <= 0f)
            {
                musicaA.volume = 0f;
                musicaB.volume = 0f;
                return;
            }
            AudioSource atual = usandoA ? musicaA : musicaB;
            AudioSource anterior = usandoA ? musicaB : musicaA;
            // Curvas seno/cosseno: nao soma alto no meio da troca.
            float geral = volumeMusica * fatorAbaixamento;
            atual.volume = geral * volumeTemaAtual *
                Mathf.Sin(crossfade * Mathf.PI * 0.5f);
            anterior.volume = geral * volumeTemaAnterior *
                Mathf.Cos(crossfade * Mathf.PI * 0.5f);
        }

        // Receita de cada tema: raiz (Hz), escala em semitons,
        // progressao de 4 acordes (graus da escala, 4 s cada),
        // brilho do timbre, semente da melodia, densidade da melodia
        // e do arpejo, percussao leve e ambiente (0 nenhum,
        // 1 vento/mar, 2 rumble grave, 3 passaros, 4 sinos de gelo).
        class ReceitaTema
        {
            public float raiz;
            public int[] escala;
            public int[] progressao;
            public float brilho;
            public int semente;
            public float densidadeMelodia;
            public float densidadeArpejo;
            public float percussao;
            public int ambiente;
            public float volumeAmbiente;
        }

        static ReceitaTema Receita(string tema)
        {
            int[] maior = { 0, 2, 4, 7, 9, 12, 14, 16 };
            int[] menor = { 0, 3, 5, 7, 10, 12, 15, 17 };
            int[] progMaior = { 0, 5, 3, 4 };   // I - vi - IV - V
            int[] progMenor = { 0, 3, 5, 4 };   // i - III - VI - VII
            switch (tema)
            {
                case "titulo":
                    return new ReceitaTema { raiz = 196f, escala = maior,
                        progressao = progMaior, brilho = 0.35f,
                        semente = 11, densidadeMelodia = 0.55f,
                        densidadeArpejo = 0.50f, percussao = 0f,
                        ambiente = 3, volumeAmbiente = 0.045f };
                case "vila":
                    return new ReceitaTema { raiz = 220f, escala = maior,
                        progressao = progMaior, brilho = 0.40f,
                        semente = 23, densidadeMelodia = 0.65f,
                        densidadeArpejo = 0.75f, percussao = 0.25f,
                        ambiente = 3, volumeAmbiente = 0.055f };
                case "vulcao":
                    return new ReceitaTema { raiz = 146.83f, escala = menor,
                        progressao = progMenor, brilho = 0.25f,
                        semente = 37, densidadeMelodia = 0.45f,
                        densidadeArpejo = 0.40f, percussao = 0.45f,
                        ambiente = 2, volumeAmbiente = 0.15f };
                case "deserto":
                    return new ReceitaTema { raiz = 174.61f,
                        escala = new[] { 0, 2, 3, 7, 8, 12, 14, 15 },
                        progressao = progMenor, brilho = 0.30f,
                        semente = 41, densidadeMelodia = 0.50f,
                        densidadeArpejo = 0.60f, percussao = 0.35f,
                        ambiente = 1, volumeAmbiente = 0.095f };
                case "ilhas":
                    return new ReceitaTema { raiz = 261.63f, escala = maior,
                        progressao = progMaior, brilho = 0.45f,
                        semente = 53, densidadeMelodia = 0.65f,
                        densidadeArpejo = 0.80f, percussao = 0.30f,
                        ambiente = 1, volumeAmbiente = 0.12f };
                case "floresta":
                    return new ReceitaTema { raiz = 246.94f, escala = maior,
                        progressao = progMaior, brilho = 0.42f,
                        semente = 67, densidadeMelodia = 0.60f,
                        densidadeArpejo = 0.70f, percussao = 0.15f,
                        ambiente = 3, volumeAmbiente = 0.095f };
                case "gelo":
                    return new ReceitaTema { raiz = 293.66f,
                        escala = new[] { 0, 2, 4, 6, 9, 11, 12, 14 },
                        progressao = progMaior, brilho = 0.55f,
                        semente = 71, densidadeMelodia = 0.45f,
                        densidadeArpejo = 0.55f, percussao = 0f,
                        ambiente = 4, volumeAmbiente = 0.075f };
                case "sombras":
                    return new ReceitaTema { raiz = 130.81f, escala = menor,
                        progressao = progMenor, brilho = 0.22f,
                        semente = 83, densidadeMelodia = 0.40f,
                        densidadeArpejo = 0.35f, percussao = 0.20f,
                        ambiente = 1, volumeAmbiente = 0.085f };
                case "batalha":
                    return new ReceitaTema { raiz = 164.81f, escala = menor,
                        progressao = progMenor, brilho = 0.38f,
                        semente = 97, densidadeMelodia = 0.80f,
                        densidadeArpejo = 0.90f, percussao = 0.85f,
                        ambiente = 2, volumeAmbiente = 0.06f };
                default:
                    return null;
            }
        }

        // Frequencia de um grau da escala (graus acima do fim sobem
        // de oitava, entao acorde/arpejo nunca achatam na ponta).
        static float FreqGrau(ReceitaTema r, int grau)
        {
            int n = r.escala.Length;
            int oitava = grau / n;
            int resto = grau % n;
            if (resto < 0) { resto += n; oitava--; }
            return r.raiz * Mathf.Pow(2f,
                (r.escala[resto] + 12f * oitava) / 12f);
        }

        // Loop de 16 s a 22050 Hz (~1,4 MB por tema em memoria,
        // gerado so ao entrar na regiao/tela e guardado em cache).
        // Camadas: pad de acordes com deslize entre acordes, baixo
        // em padrao (raiz-raiz-quinta-raiz), arpejo de harmonia,
        // melodia sorteada com semente fixa (sempre a mesma, notas
        // espacadas com pausas), percussao leve e ambiente.
        // O loop fecha sem clique: envelopes nascem e morrem dentro
        // do passo, ambiente usa ciclos inteiros e o fim e costurado
        // ao inicio com crossfade de potencia igual (0,4 s).
        IEnumerator GerarTemaEmFatias(string nome, ReceitaTema r)
        {
            float duracao = 16f;
            int amostras = (int)(Taxa * duracao);
            // Gera 0,4 s alem do loop: esse rabo e fundido no inicio
            // (ver costura no fim), entao a emenda nao clica.
            int costura = (int)(Taxa * 0.4f);
            float[] dados = new float[amostras + costura];
            var aleatorio = new System.Random(r.semente);

            // Melodia: 32 passos de 0,5 s, passeio pela escala.
            int passos = 32;
            int[] melodia = new int[passos];
            int grau = 4;
            for (int i = 0; i < passos; i++)
            {
                if (aleatorio.NextDouble() > r.densidadeMelodia)
                {
                    melodia[i] = -1;
                    continue;
                }
                grau = Mathf.Clamp(grau + aleatorio.Next(-2, 3), 0,
                                   r.escala.Length - 1);
                melodia[i] = grau;
            }
            // Arpejo: quais passos tocam (semente propria).
            bool[] arpejoToca = new bool[passos];
            for (int i = 0; i < passos; i++)
                arpejoToca[i] =
                    aleatorio.NextDouble() <= r.densidadeArpejo;
            int[] desenhoArpejo = { 0, 2, 4, 7, 4, 2, 4, 7 };
            // Tabela de frequencias dos graus usados (evita Pow por
            // amostra: a geracao do tema nao pode dar micro-pausa).
            float[] freqGraus = new float[17];
            for (int g = 0; g < freqGraus.Length; g++)
                freqGraus[g] = FreqGrau(r, g);
            int[] desenhoBaixo = { 0, 0, 4, 2 }; // por segundo do compasso
            int[] vozesAcorde = { 0, 2, 4 };

            float[] fasesPad = new float[3];
            uint estadoRuido = (uint)(r.semente * 2654435761u + 999u);
            float filtroRuido = 0f;

            // Orcamento por frame: gera ate ~3 ms e devolve o
            // frame (confere o relogio a cada 1024 amostras).
            float inicioFatia = Time.realtimeSinceStartup;
            for (int i = 0; i < dados.Length; i++)
            {
                if (i > 0 && (i & 1023) == 0 &&
                    Time.realtimeSinceStartup - inicioFatia > 0.003f)
                {
                    yield return null;
                    // Pedido trocado no meio: aborta sem cachear
                    // (se pedirem de novo, gera do zero) para nao
                    // disputar frame com a geracao do tema novo.
                    if (temaPendente != nome)
                    {
                        temasGerando.Remove(nome);
                        yield break;
                    }
                    inicioFatia = Time.realtimeSinceStartup;
                }
                // Posicao musical dentro do loop (o rabo alem dos
                // 16 s continua do comeco, como o loop tocando).
                float t = (float)(i % amostras) / Taxa;
                int compasso = Mathf.Min(3, (int)(t / 4f));
                float noCompasso = t - compasso * 4f;
                int grauAcorde = r.progressao[compasso];
                int grauSeguinte =
                    r.progressao[(compasso + 1) % 4];
                float valor = 0f;

                // Pad: 3 vozes deslizando para o acorde seguinte no
                // ultimo meio segundo do compasso (sem salto seco).
                float deslize = noCompasso > 3.5f
                    ? (noCompasso - 3.5f) / 0.5f : 0f;
                deslize = deslize * deslize * (3f - 2f * deslize);
                for (int v = 0; v < 3; v++)
                {
                    float fAtual = freqGraus[grauAcorde + vozesAcorde[v]];
                    float fSeguinte =
                        freqGraus[grauSeguinte + vozesAcorde[v]];
                    float f = Mathf.Lerp(fAtual, fSeguinte, deslize);
                    fasesPad[v] += 2f * Mathf.PI * f / Taxa;
                    float respiro = 0.80f + 0.20f * Mathf.Sin(
                        2f * Mathf.PI * t / duracao * 2f + v * 2.1f);
                    valor += Mathf.Sin(fasesPad[v]) * 0.042f * respiro;
                }

                // Baixo: uma nota por segundo, ataque macio.
                int segundo = Mathf.Min(15, (int)t);
                float tBaixo = t - segundo;
                int grauBaixo = grauAcorde + desenhoBaixo[segundo % 4];
                float fBaixo = freqGraus[grauBaixo] * 0.5f;
                float faseBaixo = 2f * Mathf.PI * fBaixo * tBaixo;
                float envBaixo = Mathf.Min(1f, tBaixo / 0.015f) *
                    (0.55f + 0.45f * Mathf.Exp(-3f * tBaixo));
                if (tBaixo > 0.92f)
                    envBaixo *= 0.5f + 0.5f * Mathf.Cos(
                        Mathf.PI * (tBaixo - 0.92f) / 0.08f);
                valor += (Mathf.Sin(faseBaixo) +
                          0.25f * Mathf.Sin(faseBaixo * 2f)) / 1.25f *
                         0.20f * envBaixo;

                // Arpejo de harmonia: notas do acorde dedilhadas.
                int passo = Mathf.Min(passos - 1, (int)(t / 0.5f));
                float tPasso = t - passo * 0.5f;
                if (arpejoToca[passo])
                {
                    float f = freqGraus[grauAcorde +
                        desenhoArpejo[passo % 8]];
                    float fase = 2f * Mathf.PI * f * tPasso;
                    float envelope = Mathf.Min(1f, tPasso / 0.006f) *
                        Mathf.Exp(-5f * (tPasso / 0.5f));
                    valor += (Mathf.Sin(fase) +
                              r.brilho * 0.5f * Mathf.Sin(fase * 2f)) /
                             (1f + r.brilho * 0.5f) *
                             0.060f * envelope;
                }

                // Melodia: nota do passo atual e a anterior ainda
                // soando (cada nota dura ate 1 s, sobrepondo a proxima).
                for (int k = 0; k < 2; k++)
                {
                    int p = passo - k;
                    if (p < 0) continue;
                    int grauNota = melodia[p];
                    if (grauNota < 0) continue;
                    float tNota = t - p * 0.5f;
                    if (tNota > 1f) continue;
                    float f = freqGraus[grauNota] * 2f;
                    float fase = 2f * Mathf.PI * f * tNota;
                    float envelope = Mathf.Min(1f, tNota / 0.02f) *
                        Mathf.Exp(-2.4f * tNota);
                    if (tNota > 0.9f)
                        envelope *= 0.5f + 0.5f * Mathf.Cos(
                            Mathf.PI * (tNota - 0.9f) / 0.1f);
                    valor += (Mathf.Sin(fase) +
                              r.brilho * 0.45f * Mathf.Sin(fase * 2f) +
                              r.brilho * 0.15f * Mathf.Sin(fase * 3f)) /
                             (1f + r.brilho * 0.6f) *
                             0.150f * envelope;
                }

                // Percussao leve: baque no tempo, chocalho no contratempo.
                if (r.percussao > 0f)
                {
                    int sub = Mathf.Min(63, (int)(t / 0.25f));
                    float tSub = t - sub * 0.25f;
                    if (sub % 4 == 0)
                    {
                        // Frequencia caindo 120 -> 70 Hz (fase integrada).
                        float fase = 2f * Mathf.PI *
                            (120f * tSub - 100f * tSub * tSub);
                        valor += Mathf.Sin(fase) * 0.16f * r.percussao *
                            Mathf.Min(1f, tSub / 0.004f) *
                            Mathf.Exp(-9f * tSub);
                    }
                    estadoRuido = estadoRuido * 1664525u + 1013904223u;
                    float bruto =
                        ((estadoRuido >> 8) & 0xFFFFu) / 32767.5f - 1f;
                    filtroRuido += 0.85f * (bruto - filtroRuido);
                    if (sub % 2 == 1)
                        valor += (bruto - filtroRuido) * 0.055f *
                            r.percussao * Mathf.Min(1f, tSub / 0.004f) *
                            Mathf.Exp(-11f * tSub);
                }

                valor += Ambiente(r, t, duracao);
                dados[i] = valor;
            }

            // Costura do loop: o inicio vira a continuacao natural
            // do fim (rabo gerado alem dos 16 s) e funde para o
            // comeco original com potencia igual, sem clique e sem
            // mergulho de volume.
            for (int i = 0; i < costura; i++)
            {
                float frac = (float)i / costura;
                float angulo = frac * Mathf.PI * 0.5f;
                dados[i] = dados[amostras + i] * Mathf.Cos(angulo) +
                           dados[i] * Mathf.Sin(angulo);
            }
            float[] loop = new float[amostras];
            System.Array.Copy(dados, loop, amostras);
            NormalizarPico(loop, PicoTema);
            AudioClip clip = CriarClip("tema_" + nome, loop);
            temas[nome] = clip;
            temasGerando.Remove(nome);
            if (temaPendente == nome)
            {
                temaPendente = "";
                AplicarTema(nome, clip);
            }
        }

        // Camada de ambiente periodica (ciclos inteiros no loop de
        // 16 s e envelopes que nascem/morrem em zero: sem clique).
        static float Ambiente(ReceitaTema r, float t, float duracao)
        {
            float fase = 2f * Mathf.PI * t / duracao;
            switch (r.ambiente)
            {
                case 1: // vento/mar: sopro que vai e volta
                {
                    float sopro = 0.5f + 0.5f * Mathf.Sin(fase * 2f);
                    float onda = Mathf.Sin(fase * 41f) * 0.4f +
                                 Mathf.Sin(fase * 67f + 1.3f) * 0.35f +
                                 Mathf.Sin(fase * 113f + 2.1f) * 0.25f;
                    return onda * sopro * r.volumeAmbiente;
                }
                case 2: // rumble grave (vulcao/batalha)
                    return (Mathf.Sin(fase * 7f) * 0.7f +
                            Mathf.Sin(fase * 11f + 0.7f) * 0.3f) *
                           r.volumeAmbiente;
                case 3: // passaros: dois piados por loop
                {
                    float ciclo = t % 8f;
                    if (ciclo < 1f || ciclo > 1.18f) return 0f;
                    float local = ciclo - 1f;
                    float f = 2400f + 700f *
                        Mathf.Sin(local / 0.18f * Mathf.PI);
                    float envelope = Mathf.Sin(local / 0.18f * Mathf.PI);
                    return Mathf.Sin(2f * Mathf.PI * f * local) *
                           envelope * r.volumeAmbiente;
                }
                case 4: // sinos de gelo: brilhos raros
                {
                    float ciclo = t % 4f;
                    if (ciclo < 0.5f || ciclo > 1.7f) return 0f;
                    float local = ciclo - 0.5f;
                    float envelope = Mathf.Exp(-local * 3f) *
                        Mathf.Min(1f, local / 0.01f);
                    if (local > 1.05f)
                        envelope *= 0.5f + 0.5f * Mathf.Cos(
                            Mathf.PI * (local - 1.05f) / 0.15f);
                    return (Mathf.Sin(2f * Mathf.PI * 1568f * local) *
                                0.6f +
                            Mathf.Sin(2f * Mathf.PI * 2093f * local) *
                                0.4f) * envelope * r.volumeAmbiente;
                }
                default:
                    return 0f;
            }
        }
    }
}
