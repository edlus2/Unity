using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Sons sintetizados por codigo (sem arquivos de audio).
    // Efeitos: senoides com envelope e um pouco de ruido.
    // Lote 4: musica ambiente por bioma/tela, tambem sintetizada
    // (acordes + melodia pentatonica + camada de ambiente), em loop
    // de 12 s gerado sob demanda e guardado em cache, com crossfade
    // de ~1,6 s ao trocar de regiao/tela e volume prudente (0,15).
    public class SonsQuest : MonoBehaviour
    {
        AudioSource fonte;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        // Musica: duas fontes em loop para o crossfade.
        AudioSource musicaA;
        AudioSource musicaB;
        bool usandoA = true;
        string temaAtual = "";
        float volumeTemaAtual;
        float volumeTemaAnterior;
        float crossfade; // 0..1, 1 = troca terminada
        bool musicaLigada = true;
        readonly Dictionary<string, AudioClip> temas = new Dictionary<string, AudioClip>();

        public bool MusicaLigada { get { return musicaLigada; } }
        public string TemaAtual { get { return temaAtual; } }

        void Awake()
        {
            fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.volume = 0.55f;
            musicaA = CriarFonteMusica();
            musicaB = CriarFonteMusica();
            crossfade = 1f;
            GerarClips();
        }

        private AudioSource CriarFonteMusica()
        {
            AudioSource f = gameObject.AddComponent<AudioSource>();
            f.playOnAwake = false;
            f.loop = true;
            f.volume = 0f;
            return f;
        }

        public void DefinirMusicaLigada(bool ligada)
        {
            musicaLigada = ligada;
            if (!ligada)
            {
                if (musicaA != null) musicaA.volume = 0f;
                if (musicaB != null) musicaB.volume = 0f;
            }
        }

        // Pede um tema (titulo, vila, vulcao, deserto, ilhas,
        // floresta, gelo, sombras, batalha). Repetir o mesmo tema
        // nao faz nada; trocar faz crossfade sem corte.
        public void DefinirTemaMusica(string tema)
        {
            if (string.IsNullOrEmpty(tema) || tema == temaAtual) return;
            AudioClip clip = ObterTema(tema);
            if (clip == null) return;
            AudioSource nova = usandoA ? musicaB : musicaA;
            usandoA = !usandoA;
            nova.clip = clip;
            nova.volume = 0f;
            nova.Play();
            volumeTemaAnterior = VolumeDoTema(temaAtual);
            temaAtual = tema;
            volumeTemaAtual = VolumeDoTema(tema);
            crossfade = 0f;
        }

        static float VolumeDoTema(string tema)
        {
            // Prudente: musica fica atras dos efeitos e da leitura.
            return tema == "batalha" ? 0.125f : 0.15f;
        }

        void Update()
        {
            if (musicaA == null || musicaB == null) return;
            if (!musicaLigada)
            {
                musicaA.volume = 0f;
                musicaB.volume = 0f;
                return;
            }
            if (crossfade < 1f)
                crossfade = Mathf.Min(1f, crossfade + Time.deltaTime / 1.6f);
            AudioSource atual = usandoA ? musicaA : musicaB;
            AudioSource anterior = usandoA ? musicaB : musicaA;
            // Curvas suaves (seno/cosseno) para nao somar alto no meio.
            atual.volume = volumeTemaAtual *
                Mathf.Sin(crossfade * Mathf.PI * 0.5f);
            anterior.volume = volumeTemaAnterior *
                Mathf.Cos(crossfade * Mathf.PI * 0.5f);
            if (crossfade >= 1f && anterior.isPlaying)
                anterior.Stop();
        }

        // Receita de cada tema: nota raiz (Hz), escala em semitons,
        // andamento (notas por loop), brilho do timbre, semente da
        // melodia e tipo de ambiente (0 nenhum, 1 vento/mar,
        // 2 rumble grave, 3 passaros, 4 sinos de gelo).
        class ReceitaTema
        {
            public float raiz;
            public int[] escala;
            public int notasPorLoop;
            public float brilho;
            public int semente;
            public int ambiente;
            public float volumeAmbiente;
        }

        static ReceitaTema Receita(string tema)
        {
            // Pentatonicas/tons inteiros calmos; batalha mais tensa.
            int[] maior = { 0, 2, 4, 7, 9, 12, 14, 16 };
            int[] menor = { 0, 3, 5, 7, 10, 12, 15, 17 };
            switch (tema)
            {
                case "titulo":
                    return new ReceitaTema { raiz = 196f, escala = maior,
                        notasPorLoop = 16, brilho = 0.35f, semente = 11,
                        ambiente = 3, volumeAmbiente = 0.05f };
                case "vila":
                    return new ReceitaTema { raiz = 220f, escala = maior,
                        notasPorLoop = 16, brilho = 0.40f, semente = 23,
                        ambiente = 3, volumeAmbiente = 0.06f };
                case "vulcao":
                    return new ReceitaTema { raiz = 146.83f, escala = menor,
                        notasPorLoop = 12, brilho = 0.25f, semente = 37,
                        ambiente = 2, volumeAmbiente = 0.16f };
                case "deserto":
                    return new ReceitaTema { raiz = 174.61f,
                        escala = new[] { 0, 2, 3, 7, 8, 12, 14, 15 },
                        notasPorLoop = 12, brilho = 0.30f, semente = 41,
                        ambiente = 1, volumeAmbiente = 0.10f };
                case "ilhas":
                    return new ReceitaTema { raiz = 261.63f, escala = maior,
                        notasPorLoop = 16, brilho = 0.45f, semente = 53,
                        ambiente = 1, volumeAmbiente = 0.13f };
                case "floresta":
                    return new ReceitaTema { raiz = 246.94f, escala = maior,
                        notasPorLoop = 16, brilho = 0.42f, semente = 67,
                        ambiente = 3, volumeAmbiente = 0.10f };
                case "gelo":
                    return new ReceitaTema { raiz = 293.66f,
                        escala = new[] { 0, 2, 4, 6, 9, 11, 12, 14 },
                        notasPorLoop = 12, brilho = 0.55f, semente = 71,
                        ambiente = 4, volumeAmbiente = 0.08f };
                case "sombras":
                    return new ReceitaTema { raiz = 130.81f, escala = menor,
                        notasPorLoop = 12, brilho = 0.22f, semente = 83,
                        ambiente = 1, volumeAmbiente = 0.09f };
                case "batalha":
                    return new ReceitaTema { raiz = 164.81f, escala = menor,
                        notasPorLoop = 24, brilho = 0.38f, semente = 97,
                        ambiente = 2, volumeAmbiente = 0.07f };
                default:
                    return null;
            }
        }

        AudioClip ObterTema(string tema)
        {
            AudioClip clip;
            if (temas.TryGetValue(tema, out clip)) return clip;
            ReceitaTema receita = Receita(tema);
            if (receita == null) return null;
            clip = GerarTema(tema, receita);
            temas[tema] = clip;
            return clip;
        }

        // Loop de 12 s a 22050 Hz (leve na memoria: ~1 MB por tema,
        // gerado so quando o jogador entra na regiao/tela).
        // Progressao de 4 acordes (graus I-vi-IV-V ou menor), baixo na
        // raiz, melodia sorteada com semente fixa (sempre a mesma,
        // sem repetir de forma irritante: notas longas e espacadas)
        // e ambiente periodico, tudo fechando o loop sem clique.
        AudioClip GerarTema(string nome, ReceitaTema r)
        {
            int taxa = 22050;
            float duracao = 12f;
            int amostras = (int)(taxa * duracao);
            float[] dados = new float[amostras];
            // Progressao: graus da escala (indices), 3 s por acorde.
            int[] progressao = { 0, 5, 3, 4 };
            var aleatorio = new System.Random(r.semente);
            int totalNotas = r.notasPorLoop;
            float durNota = duracao / totalNotas;
            // Melodia: passeio pela escala, com pausas.
            int[] melodia = new int[totalNotas];
            int grau = 4;
            for (int i = 0; i < totalNotas; i++)
            {
                if (aleatorio.NextDouble() < 0.22) { melodia[i] = -1; continue; }
                grau = Mathf.Clamp(grau + aleatorio.Next(-2, 3), 0,
                                   r.escala.Length - 1);
                melodia[i] = grau;
            }
            float faseBaixo = 0f;
            float[] fasesAcorde = new float[3];
            float faseMelodia = 0f;
            for (int i = 0; i < amostras; i++)
            {
                float t = (float)i / taxa;
                int acorde = Mathf.Min(3, (int)(t / 3f));
                int grauAcorde = progressao[acorde] % r.escala.Length;
                float freqRaiz = r.raiz *
                    Mathf.Pow(2f, r.escala[grauAcorde] / 12f) * 0.5f;
                // Baixo macio
                faseBaixo += 2f * Mathf.PI * freqRaiz / taxa;
                float valor = Mathf.Sin(faseBaixo) * 0.20f;
                // Acorde (raiz, terca da escala, quinta) bem baixinho
                int[] intervalos = { 0, 2, 4 };
                for (int v = 0; v < 3; v++)
                {
                    int g = Mathf.Min(r.escala.Length - 1,
                                      grauAcorde + intervalos[v]);
                    float f = r.raiz * Mathf.Pow(2f, r.escala[g] / 12f);
                    fasesAcorde[v] += 2f * Mathf.PI * f / taxa;
                    float respiro = 0.75f + 0.25f *
                        Mathf.Sin(2f * Mathf.PI * t / duracao * 4f + v);
                    valor += Mathf.Sin(fasesAcorde[v]) * 0.055f * respiro;
                }
                // Melodia com envelope por nota
                int indiceNota = Mathf.Min(totalNotas - 1, (int)(t / durNota));
                int grauNota = melodia[indiceNota];
                if (grauNota >= 0)
                {
                    float f = r.raiz * 2f *
                        Mathf.Pow(2f, r.escala[grauNota] / 12f);
                    faseMelodia += 2f * Mathf.PI * f / taxa;
                    float dentro = (t - indiceNota * durNota) / durNota;
                    float envelope = Mathf.Sin(
                        Mathf.Clamp01(dentro) * Mathf.PI);
                    envelope *= envelope;
                    valor += (Mathf.Sin(faseMelodia) +
                              r.brilho * 0.4f * Mathf.Sin(faseMelodia * 2f)) *
                             0.16f * envelope;
                }
                valor += Ambiente(r, t, duracao);
                // Limitador simples: nunca estoura.
                dados[i] = Mathf.Clamp(valor, -0.85f, 0.85f);
            }
            // Costura do loop: mistura os ultimos 0,25 s com o inicio.
            int costura = taxa / 4;
            for (int i = 0; i < costura; i++)
            {
                float frac = (float)i / costura;
                int pos = amostras - costura + i;
                dados[pos] = dados[pos] * (1f - frac) + dados[i] * frac;
            }
            return CriarClip("tema_" + nome, dados, taxa);
        }

        // Camada de ambiente periodica (ciclos inteiros no loop,
        // entao nao clica ao repetir).
        float Ambiente(ReceitaTema r, float t, float duracao)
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
                case 3: // passaros: piados curtos esparsos
                {
                    float ciclo = (t * 0.5f) % 3f; // um pio a cada ~6 s
                    if (ciclo > 0.18f) return 0f;
                    float f = 2400f + 700f * Mathf.Sin(ciclo / 0.18f *
                                                        Mathf.PI);
                    float envelope = Mathf.Sin(ciclo / 0.18f * Mathf.PI);
                    return Mathf.Sin(2f * Mathf.PI * f * t) *
                           envelope * r.volumeAmbiente;
                }
                case 4: // sinos de gelo: brilhos raros
                {
                    float ciclo = t % 4f;
                    if (ciclo > 1.2f) return 0f;
                    float envelope = Mathf.Exp(-ciclo * 3f);
                    return (Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.6f +
                            Mathf.Sin(2f * Mathf.PI * 2093f * t) * 0.4f) *
                           envelope * r.volumeAmbiente;
                }
                default:
                    return 0f;
            }
        }

        public void Tocar(string nome)
        {
            AudioClip clip;
            if (fonte != null && clips.TryGetValue(nome, out clip))
                fonte.PlayOneShot(clip);
        }

        void GerarClips()
        {
            clips["clique"] = Tom(660f, 0.07f, 0.35f);
            clips["roleta"] = Tom(880f, 0.05f, 0.25f);
            clips["passo"] = Ruido(0.07f, 0.18f);
            clips["golpe"] = Ruido(0.14f, 0.45f);
            clips["magia"] = Varredura(500f, 1250f, 0.28f, 0.35f);
            clips["dano"] = Varredura(320f, 140f, 0.22f, 0.40f);
            clips["moeda"] = Sequencia(new[] { 990f, 1320f }, 0.09f, 0.32f);
            clips["vitoria"] = Sequencia(new[] { 523f, 659f, 784f, 1047f }, 0.16f, 0.38f);
            clips["derrota"] = Sequencia(new[] { 392f, 330f, 262f, 196f }, 0.22f, 0.38f);
            clips["chave"] = Sequencia(new[] { 784f, 988f, 1175f, 1568f }, 0.15f, 0.38f);
            clips["portao"] = Varredura(110f, 220f, 0.9f, 0.50f);
            clips["cura"] = Varredura(620f, 930f, 0.35f, 0.30f);
            clips["negado"] = Tom(180f, 0.18f, 0.35f);
            clips["eventoSemana"] = Sequencia(new[] { 659f, 784f, 988f }, 0.14f, 0.34f);
            clips["missaoPronta"] = Sequencia(new[] { 784f, 1047f }, 0.13f, 0.34f);
            clips["entrega"] = Sequencia(new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.13f, 0.36f);
            clips["viajante"] = Sequencia(new[] { 587f, 740f }, 0.11f, 0.28f);
            clips["bardo"] = Sequencia(new[] { 440f, 554f, 659f, 554f, 440f }, 0.16f, 0.30f);
        }

        AudioClip Tom(float frequencia, float duracao, float volume)
        {
            int taxa = 44100;
            int amostras = Mathf.Max(1, (int)(taxa * duracao));
            float[] dados = new float[amostras];
            for (int i = 0; i < amostras; i++)
            {
                float t = (float)i / taxa;
                float envelope = 1f - (float)i / amostras;
                dados[i] = Mathf.Sin(2f * Mathf.PI * frequencia * t) * volume * envelope;
            }
            return CriarClip("tom", dados, taxa);
        }

        AudioClip Varredura(float de, float para, float duracao, float volume)
        {
            int taxa = 44100;
            int amostras = Mathf.Max(1, (int)(taxa * duracao));
            float[] dados = new float[amostras];
            float fase = 0f;
            for (int i = 0; i < amostras; i++)
            {
                float frac = (float)i / amostras;
                float freq = Mathf.Lerp(de, para, frac);
                fase += 2f * Mathf.PI * freq / taxa;
                float envelope = Mathf.Sin(frac * Mathf.PI);
                dados[i] = Mathf.Sin(fase) * volume * envelope;
            }
            return CriarClip("varredura", dados, taxa);
        }

        AudioClip Ruido(float duracao, float volume)
        {
            int taxa = 44100;
            int amostras = Mathf.Max(1, (int)(taxa * duracao));
            float[] dados = new float[amostras];
            float anterior = 0f;
            for (int i = 0; i < amostras; i++)
            {
                float envelope = 1f - (float)i / amostras;
                float bruto = Random.Range(-1f, 1f);
                anterior = Mathf.Lerp(anterior, bruto, 0.35f); // suaviza o ruido
                dados[i] = anterior * volume * envelope;
            }
            return CriarClip("ruido", dados, taxa);
        }

        AudioClip Sequencia(float[] frequencias, float duracaoNota, float volume)
        {
            int taxa = 44100;
            int porNota = Mathf.Max(1, (int)(taxa * duracaoNota));
            float[] dados = new float[porNota * frequencias.Length];
            for (int n = 0; n < frequencias.Length; n++)
            {
                for (int i = 0; i < porNota; i++)
                {
                    float t = (float)i / taxa;
                    float envelope = 1f - 0.6f * ((float)i / porNota);
                    dados[n * porNota + i] =
                        Mathf.Sin(2f * Mathf.PI * frequencias[n] * t) * volume * envelope;
                }
            }
            return CriarClip("sequencia", dados, taxa);
        }

        AudioClip CriarClip(string nome, float[] dados, int taxa)
        {
            AudioClip clip = AudioClip.Create(nome, dados.Length, 1, taxa, false);
            clip.SetData(dados, 0);
            return clip;
        }
    }
}
