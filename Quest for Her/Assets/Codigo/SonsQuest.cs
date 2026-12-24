using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Sons sintetizados por codigo (sem arquivos de audio).
    // Tudo procedural e simples: senoides com envelope e um pouco de ruido.
    public class SonsQuest : MonoBehaviour
    {
        AudioSource fonte;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        void Awake()
        {
            fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.volume = 0.55f;
            GerarClips();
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
