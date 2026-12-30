using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Historia encenada (Lote 5): abertura do rapto, conversa com
    // cada chefe antes da luta, cena da chave, fechaduras do portao
    // acendendo e resgate final com a família reunida. Falas nas
    // caixas de diálogo que ja existem (A/Enter avanca, B/Esc pula
    // a abertura), sem inventar nomes proprios novos para a família.
    public partial class JogoQuestForHer
    {
        bool historiaAtiva;
        Action aoTerminarDialogo;
        readonly List<GameObject> atoresHistoria = new List<GameObject>();

        void MostrarDialogoHistoria(string nome, List<string> falas, Action depois)
        {
            if (falas == null || falas.Count == 0)
            {
                Debug.LogWarning("[Quest] dialogo de historia sem falas " +
                                 "pulado: " + nome);
                historiaAtiva = false;
                if (depois != null) depois();
                return;
            }
            dialogoNome = nome;
            dialogoFalas.Clear();
            dialogoFalas.AddRange(falas);
            dialogoIndice = 0;
            dialogoAberto = true;
            aberturaOverlay = Time.time;
            aoTerminarDialogo = depois;
        }

        // Limpa os atores de cena (familia, sombra, chave). A chave
        // conquistada nao passa por dialogo, entao a saida da
        // batalha tambem chama isto (senao ela ficava flutuando
        // sobre o heroi na batalha seguinte, na mesma arena).
        void LimparAtoresHistoria()
        {
            foreach (GameObject ator in atoresHistoria)
                if (ator != null) Destroy(ator);
            atoresHistoria.Clear();
        }

        void EncerrarDialogoHistoria()
        {
            dialogoAberto = false;
            historiaAtiva = false;
            LimparAtoresHistoria();
            Action depois = aoTerminarDialogo;
            aoTerminarDialogo = null;
            if (depois != null) depois();
        }

        // Abertura ao novo jogo: família na frente de casa, o Soberano
        // das Sombras surge, leva a filha e o heroi jura resgata-la.
        void IniciarAberturaHistoria()
        {
            historiaAtiva = true;
            Vector3 casa = mapa.PosicaoCasa(0);
            GameObject conjuge = ModelosQuest.CriarHeroi(1 - save.heroi);
            conjuge.transform.SetParent(transform, false);
            conjuge.transform.localScale = Vector3.one * 1.28f;
            conjuge.transform.position = casa + new Vector3(3.4f, 0.10f, 2.2f);
            conjuge.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            atoresHistoria.Add(conjuge);

            GameObject filha = ModelosQuest.CriarFilha();
            filha.transform.SetParent(transform, false);
            filha.transform.localScale = Vector3.one * 1.15f;
            filha.transform.position = casa + new Vector3(1.8f, 0.10f, 3.4f);
            filha.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
            atoresHistoria.Add(filha);

            GameObject sombra = ModelosQuest.CriarMonstro(Catalogo.ChefeFinal, true);
            sombra.transform.SetParent(transform, false);
            sombra.transform.position = casa + new Vector3(-8.5f, 0.10f, 9f);
            sombra.transform.rotation = Quaternion.Euler(0f, 140f, 0f);
            atoresHistoria.Add(sombra);
            cameraSnap = true;
            sons.Tocar("portao");

            string heroi = NomeHeroi();
            string outro = save.heroi == 0 ? "Mãe" : "Pai";
            var falas = new List<string>
            {
                "Era uma manhã tranquila no Vilarejo Inicial. " + heroi +
                ", " + outro + " e a filhinha dos dois brincavam na frente de casa.",
                "De repente, o céu escurecéu... e o Soberano das Sombras " +
                "descéu sobre o vilarejo!",
                "\"A criança vem comigo, para a fortaleza no topo do mundo. " +
                "Se quiser vê-la de novo, traga as 5 chaves!\"",
                outro + ": \"Ele levou nossa filha! As chaves estao com os " +
                "chefes das cinco regiões...\"",
                heroi + ": \"Eu vou buscá-la. Vulcao, Deserto, Ilhas, " +
                "Floresta e Gelo - nenhum chefe vai me parar.\"",
                "Cada regiao tem 5 vilarejos dominados por chefes locais: " +
                "liberte os 5 para poder desafiar o chefe da chave. " +
                "A chave de uma regiao abre a proxima. Colete as 5 " +
                "chaves, abra o Portao das 5 Chaves ao norte " +
                "e resgate sua filha. Gire a roleta com A/Enter e ande " +
                "casa a casa com setas, WASD, analogico ou D-pad. " +
                "Start abre o mapa do alto. Boa jornada!"
            };
            MostrarDialogoHistoria("Jornada por Ela", falas, delegate
            {
                Toast(TextoObjetivo());
            });
        }

        // Conversa curta com o chefe antes da luta (arena de batalha).
        List<string> FalasDoChefe(int tipo, int regiao)
        {
            string heroi = NomeHeroi();
            if (tipo == 4)
                // Chefe local de vilarejo (Lote 13): fala curta,
                // sem gastar a cena do subchefe.
                return new List<string>
                {
                    "\"Este vilarejo e meu, " + heroi +
                    "! Ninguem passa daqui!\"",
                    heroi + ": \"O povo daqui vai ficar livre. " +
                    "E eu vou chegar ao chefe desta regiao!\""
                };
            if (tipo == 3)
                return new List<string>
                {
                    "\"Você atravessou o mundo inteiro, " + heroi + "...\"",
                    "\"Sua filha esta atrás daquela porta. Para abri-la, " +
                    "primeiro passe por mim!\"",
                    heroi + ": \"Então saia da frente. Eu vim buscá-la!\""
                };
            switch (regiao)
            {
                case 1:
                    return new List<string>
                    {
                        "\"Quem ousa pisar no meu vulcão? A Chave de Fogo " +
                        "não sai daqui!\"",
                        heroi + ": \"Minha filha precisa de mim. Entregue a chave!\""
                    };
                case 2:
                    return new List<string>
                    {
                        "\"As areias guardam a Chave de Areia ha mil anos, " +
                        "viajante.\"",
                        heroi + ": \"Mil anos acabam hoje, Farao.\""
                    };
                case 3:
                    return new List<string>
                    {
                        "\"Arrr! A Chave da Tempestade é o tesouro do meu navio!\"",
                        heroi + ": \"Tesouro nenhum vale mais que minha filha, capitão.\""
                    };
                case 4:
                    return new List<string>
                    {
                        "\"A floresta sussurra seu nome... e guarda a Chave da Floresta.\"",
                        heroi + ": \"A floresta vai entender: é pela minha filha.\""
                    };
                default:
                    return new List<string>
                    {
                        "\"O gelo não derrete, e a Chave de Gelo não muda de mãos.\"",
                        heroi + ": \"Então vou derreter esse gelo eu mesmo.\""
                    };
            }
        }

        // Cena ao pegar a chave: ela brilha sobre o heroi na arena.
        void MostrarChaveConquistada(int regiao)
        {
            GameObject chave = ModelosQuest.Primitivo(PrimitiveType.Sphere,
                transform, "ChaveConquistada",
                heroiT.position + new Vector3(0f, 5.2f, 0f),
                new Vector3(1.15f, 1.15f, 1.15f),
                Catalogo.CoresChave[Mathf.Clamp(regiao - 1, 0, 4)], 1.2f);
            atoresHistoria.Add(chave);
            ModelosQuest.Primitivo(PrimitiveType.Cube, chave.transform,
                "HasteChave", new Vector3(0f, -0.85f, 0f),
                new Vector3(0.28f, 1.1f, 0.28f),
                new Color(0.98f, 0.82f, 0.38f), 0.8f);
            sons.Tocar("chave");
        }

        // Resgate: conjuge tambem aparece ao lado, família reunida.
        void MostrarFamiliaReunida()
        {
            MostrarFilhaAoLado();
            if (conjugeObj != null) Destroy(conjugeObj);
            conjugeObj = ModelosQuest.CriarHeroi(1 - save.heroi);
            conjugeObj.transform.SetParent(transform, false);
            conjugeObj.transform.localScale = Vector3.one * 1.28f;
            Vector3 lado = heroiT.right;
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.01f) lado = Vector3.right;
            Vector3 pos = heroiT.position - lado.normalized * 2.6f;
            pos.y = 0.10f;
            conjugeObj.transform.position = pos;
            conjugeObj.transform.rotation = heroiT.rotation;
            cameraSnap = true;
        }
    }
}
