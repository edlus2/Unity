using System.Collections.Generic;
using UnityEngine;

// Opções do jogador (persistidas em PlayerPrefs, chaves novas "Orbit_Opcao_*").
// Não mexe em nenhuma chave antiga do PerfilManager: o progresso continua intacto.
public static class OpcoesOrbit
{
    public static float volumeMusica = 0.55f;   // 0..1
    public static float volumeEfeitos = 0.85f;  // 0..1
    public static int qualidadeGrafica = 1;      // 0 = Baixa, 1 = Média, 2 = Alta
    public static bool reduzirTremida = false;
    public static bool reduzirClaroes = false;
    public static bool textoMaior = false;
    public static bool altoContraste = false;

    private static bool carregado = false;

    public static void GarantirCarregado()
    {
        if (carregado) return;
        carregado = true;
        volumeMusica = Mathf.Clamp01(PlayerPrefs.GetFloat("Orbit_Opcao_VolMusica", 0.55f));
        volumeEfeitos = Mathf.Clamp01(PlayerPrefs.GetFloat("Orbit_Opcao_VolEfeitos", 0.85f));
        qualidadeGrafica = Mathf.Clamp(PlayerPrefs.GetInt("Orbit_Opcao_Qualidade", 1), 0, 2);
        reduzirTremida = PlayerPrefs.GetInt("Orbit_Opcao_ReduzirTremida", 0) == 1;
        reduzirClaroes = PlayerPrefs.GetInt("Orbit_Opcao_ReduzirClaroes", 0) == 1;
        textoMaior = PlayerPrefs.GetInt("Orbit_Opcao_TextoMaior", 0) == 1;
        altoContraste = PlayerPrefs.GetInt("Orbit_Opcao_AltoContraste", 0) == 1;
        AplicarQualidade();
    }

    public static void Salvar()
    {
        PlayerPrefs.SetFloat("Orbit_Opcao_VolMusica", volumeMusica);
        PlayerPrefs.SetFloat("Orbit_Opcao_VolEfeitos", volumeEfeitos);
        PlayerPrefs.SetInt("Orbit_Opcao_Qualidade", qualidadeGrafica);
        PlayerPrefs.SetInt("Orbit_Opcao_ReduzirTremida", reduzirTremida ? 1 : 0);
        PlayerPrefs.SetInt("Orbit_Opcao_ReduzirClaroes", reduzirClaroes ? 1 : 0);
        PlayerPrefs.SetInt("Orbit_Opcao_TextoMaior", textoMaior ? 1 : 0);
        PlayerPrefs.SetInt("Orbit_Opcao_AltoContraste", altoContraste ? 1 : 0);
        PlayerPrefs.Save();
        AplicarQualidade();
        SonsOrbit.AtualizarVolumes();
    }

    private static void AplicarQualidade()
    {
        // Mapeia Baixa/Média/Alta para os níveis que existirem no projeto, sem estourar.
        int totalNiveis = QualitySettings.names != null ? QualitySettings.names.Length : 1;
        if (totalNiveis <= 0) return;
        int nivel = Mathf.RoundToInt(qualidadeGrafica / 2f * (totalNiveis - 1));
        QualitySettings.SetQualityLevel(Mathf.Clamp(nivel, 0, totalNiveis - 1), true);
    }

    // Fator aplicado aos tamanhos de fonte do HUD quando "texto maior" está ligado.
    public static float FatorTexto => textoMaior ? 1.22f : 1f;

    // Fator da tremida de câmera / clarões (1 = normal).
    public static float FatorTremida => reduzirTremida ? 0.25f : 1f;
    public static float FatorClaroes => reduzirClaroes ? 0.30f : 1f;
}

// Sons 100% sintetizados por código (nenhum arquivo de áudio).
// Uso: SonsOrbit.Tocar(SonsOrbit.Som.Tiro); SonsOrbit.IniciarMusica();
public static class SonsOrbit
{
    public enum Som
    {
        Clique, Confirmar, Voltar, Tiro, TiroPesado, Explosao, ExplosaoGrande,
        Alerta, Captura, Contagem, Renascer, Poder, Dano, Compra, Vitoria, Derrota
    }

    private static GameObject objetoAudio;
    private static AudioSource fonteMusica;
    private static readonly List<AudioSource> fontesEfeitos = new List<AudioSource>();
    private static readonly Dictionary<Som, AudioClip> clips = new Dictionary<Som, AudioClip>();
    private static readonly Dictionary<Som, float> ultimoToque = new Dictionary<Som, float>();
    private static AudioClip clipMusica;
    private static System.Random rng = new System.Random(12345);

    private static void GarantirObjeto()
    {
        if (objetoAudio != null) return;
        OpcoesOrbit.GarantirCarregado();
        objetoAudio = new GameObject("SonsOrbit (gerado por código)");
        Object.DontDestroyOnLoad(objetoAudio);

        fonteMusica = objetoAudio.AddComponent<AudioSource>();
        fonteMusica.loop = true;
        fonteMusica.playOnAwake = false;
        fonteMusica.volume = OpcoesOrbit.volumeMusica * 0.5f;

        for (int i = 0; i < 10; i++)
        {
            AudioSource fonte = objetoAudio.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fontesEfeitos.Add(fonte);
        }
    }

    public static void AtualizarVolumes()
    {
        if (fonteMusica != null)
            fonteMusica.volume = OpcoesOrbit.volumeMusica * 0.5f;
    }

    public static void IniciarMusica()
    {
        GarantirObjeto();
        if (clipMusica == null) clipMusica = GerarMusica();
        if (fonteMusica.clip != clipMusica)
            fonteMusica.clip = clipMusica;
        fonteMusica.volume = OpcoesOrbit.volumeMusica * 0.5f;
        if (!fonteMusica.isPlaying)
            fonteMusica.Play();
    }

    public static void Tocar(Som som, float volume = 1f)
    {
        // Limite de repetição: tiros/explosões em massa não viram chiado.
        float intervaloMinimo = (som == Som.Tiro || som == Som.TiroPesado) ? 0.07f : 0.12f;
        float agora = Time.unscaledTime;
        if (ultimoToque.TryGetValue(som, out float anterior) && agora - anterior < intervaloMinimo)
            return;
        ultimoToque[som] = agora;

        GarantirObjeto();
        AudioClip clip = ObterClip(som);
        if (clip == null) return;

        AudioSource livre = null;
        foreach (AudioSource fonte in fontesEfeitos)
        {
            if (fonte != null && !fonte.isPlaying) { livre = fonte; break; }
        }
        if (livre == null) livre = fontesEfeitos[0];

        livre.pitch = 0.94f + (float)rng.NextDouble() * 0.12f;
        livre.PlayOneShot(clip, Mathf.Clamp01(volume) * OpcoesOrbit.volumeEfeitos);
    }

    private static AudioClip ObterClip(Som som)
    {
        if (clips.TryGetValue(som, out AudioClip existente) && existente != null)
            return existente;
        AudioClip novo = GerarClip(som);
        clips[som] = novo;
        return novo;
    }

    private const int TaxaAmostragem = 22050;

    private static AudioClip GerarClip(Som som)
    {
        switch (som)
        {
            case Som.Clique: return Tom("clique", 0.07f, 880f, 660f, 0.35f, false);
            case Som.Confirmar: return Sequencia("confirmar", new[] { 660f, 990f }, 0.09f, 0.40f);
            case Som.Voltar: return Sequencia("voltar", new[] { 520f, 380f }, 0.09f, 0.35f);
            case Som.Tiro: return Tom("tiro", 0.12f, 1250f, 420f, 0.30f, true);
            case Som.TiroPesado: return Tom("tiro_pesado", 0.22f, 520f, 130f, 0.55f, true);
            case Som.Explosao: return Ruido("explosao", 0.45f, 0.65f, 900f);
            case Som.ExplosaoGrande: return Ruido("explosao_grande", 0.95f, 0.90f, 420f);
            case Som.Alerta: return Sequencia("alerta", new[] { 980f, 980f }, 0.13f, 0.50f);
            case Som.Captura: return Sequencia("captura", new[] { 523f, 659f, 784f, 1046f }, 0.11f, 0.45f);
            case Som.Contagem: return Tom("contagem", 0.14f, 740f, 740f, 0.45f, false);
            case Som.Renascer: return Sequencia("renascer", new[] { 440f, 660f, 880f }, 0.12f, 0.50f);
            case Som.Poder: return Tom("poder", 0.35f, 300f, 1200f, 0.50f, true);
            case Som.Dano: return Tom("dano", 0.16f, 220f, 110f, 0.50f, true);
            case Som.Compra: return Sequencia("compra", new[] { 1318f, 1760f }, 0.09f, 0.40f);
            case Som.Vitoria: return Sequencia("vitoria", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.16f, 0.55f);
            case Som.Derrota: return Sequencia("derrota", new[] { 392f, 330f, 262f, 196f }, 0.22f, 0.50f);
            default: return Tom("padrao", 0.1f, 660f, 660f, 0.3f, false);
        }
    }

    private static AudioClip Tom(string nome, float duracao, float freqIni, float freqFim, float volume, bool comRuido)
    {
        int amostras = Mathf.Max(1, (int)(TaxaAmostragem * duracao));
        float[] dados = new float[amostras];
        double fase = 0;
        float ruidoAnterior = 0f;
        for (int i = 0; i < amostras; i++)
        {
            float t = i / (float)amostras;
            float freq = Mathf.Lerp(freqIni, freqFim, t);
            fase += 2.0 * System.Math.PI * freq / TaxaAmostragem;
            float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
            float valor = Mathf.Sin((float)fase) * 0.8f + Mathf.Sin((float)fase * 2f) * 0.2f;
            if (comRuido)
            {
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                ruidoAnterior = Mathf.Lerp(ruidoAnterior, ruido, 0.35f);
                valor = valor * 0.55f + ruidoAnterior * 0.45f;
            }
            dados[i] = valor * envelope * volume;
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    private static AudioClip Sequencia(string nome, float[] notas, float duracaoNota, float volume)
    {
        int amostrasNota = Mathf.Max(1, (int)(TaxaAmostragem * duracaoNota));
        int amostras = amostrasNota * notas.Length;
        float[] dados = new float[amostras];
        for (int n = 0; n < notas.Length; n++)
        {
            double fase = 0;
            for (int i = 0; i < amostrasNota; i++)
            {
                float t = i / (float)amostrasNota;
                fase += 2.0 * System.Math.PI * notas[n] / TaxaAmostragem;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                float valor = Mathf.Sin((float)fase) * 0.75f + Mathf.Sin((float)fase * 2f) * 0.25f;
                dados[n * amostrasNota + i] = valor * envelope * volume;
            }
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    private static AudioClip Ruido(string nome, float duracao, float volume, float corteHz)
    {
        int amostras = Mathf.Max(1, (int)(TaxaAmostragem * duracao));
        float[] dados = new float[amostras];
        float filtro = 0f;
        float alfa = Mathf.Clamp01(corteHz / TaxaAmostragem * 2f);
        double faseGrave = 0;
        for (int i = 0; i < amostras; i++)
        {
            float t = i / (float)amostras;
            float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
            filtro = Mathf.Lerp(filtro, ruido, alfa * (1f - t * 0.7f));
            faseGrave += 2.0 * System.Math.PI * Mathf.Lerp(90f, 38f, t) / TaxaAmostragem;
            float grave = Mathf.Sin((float)faseGrave) * 0.6f;
            float envelope = Mathf.Pow(1f - t, 1.6f);
            dados[i] = (filtro * 0.8f + grave) * envelope * volume;
        }
        AudioClip clip = AudioClip.Create(nome, amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Música simples em loop: acordes suaves + baixo + melodia espaçada (16 segundos).
    private static AudioClip GerarMusica()
    {
        float duracao = 16f;
        int amostras = (int)(TaxaAmostragem * duracao);
        float[] dados = new float[amostras];

        // Progressão Am - F - C - G (frequências base)
        float[][] acordes =
        {
            new[] { 110.00f, 220.00f, 261.63f, 329.63f },
            new[] { 87.31f, 174.61f, 220.00f, 261.63f },
            new[] { 130.81f, 261.63f, 329.63f, 392.00f },
            new[] { 98.00f, 196.00f, 246.94f, 293.66f }
        };
        float[] melodia = { 440f, 0f, 523.25f, 0f, 659.25f, 0f, 523.25f, 0f,
                            349.23f, 0f, 440f, 0f, 523.25f, 0f, 440f, 0f,
                            392f, 0f, 523.25f, 0f, 659.25f, 0f, 783.99f, 0f,
                            587.33f, 0f, 493.88f, 0f, 392f, 0f, 0f, 0f };

        for (int i = 0; i < amostras; i++)
        {
            float tempo = i / (float)TaxaAmostragem;
            int compasso = Mathf.Min(3, (int)(tempo / 4f));
            float tempoCompasso = tempo - compasso * 4f;
            float[] acorde = acordes[compasso];

            float valor = 0f;
            // Baixo pulsante (fundamental)
            float pulsoBaixo = 0.55f + 0.45f * Mathf.Sin(tempo * Mathf.PI * 2f);
            valor += Mathf.Sin(2f * Mathf.PI * acorde[0] * tempo) * 0.20f * pulsoBaixo;
            // Acorde suave com ataque/liberacao por compasso
            float envelopeAcorde = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tempoCompasso / 4f));
            for (int n = 1; n < acorde.Length; n++)
                valor += Mathf.Sin(2f * Mathf.PI * acorde[n] * tempo) * 0.055f * envelopeAcorde;
            // Melodia (notas de 0,5 s)
            int passo = Mathf.Min(melodia.Length - 1, (int)(tempo / 0.5f));
            float freqMelodia = melodia[passo];
            if (freqMelodia > 0f)
            {
                float tNota = tempo - passo * 0.5f;
                float envelopeNota = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tNota / 0.5f));
                valor += Mathf.Sin(2f * Mathf.PI * freqMelodia * tempo) * 0.10f * envelopeNota;
                valor += Mathf.Sin(4f * Mathf.PI * freqMelodia * tempo) * 0.03f * envelopeNota;
            }
            // Bumbo/chimbal sintetizados bem discretos
            float tempoBatida = tempo % 0.5f;
            if (tempoBatida < 0.09f)
                valor += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 55f, tempoBatida / 0.09f) * tempoBatida)
                         * 0.16f * (1f - tempoBatida / 0.09f);
            float tempoChimbal = (tempo + 0.25f) % 0.5f;
            if (tempoChimbal < 0.04f)
                valor += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.035f * (1f - tempoChimbal / 0.04f);

            // Fade nas pontas para o loop não estalar
            float fade = Mathf.Clamp01(Mathf.Min(tempo, duracao - tempo) / 0.25f);
            dados[i] = Mathf.Clamp(valor, -0.9f, 0.9f) * fade;
        }

        AudioClip clip = AudioClip.Create("musica_orbit", amostras, 1, TaxaAmostragem, false);
        clip.SetData(dados, 0);
        return clip;
    }
}
