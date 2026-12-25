using UnityEngine;
using UnityEngine.InputSystem;

// Câmera isométrica do Orbit Dominion: segue o líder com suavidade,
// zoom no scroll do mouse (ou LT/RT do controle), limites do mapa
// e tremida de impacto (respeita a opção "reduzir tremida").
public class CameraIsometrica : MonoBehaviour
{
    public Transform alvo;
    public Vector3 deslocamento = new Vector3(0f, 18f, -15f);
    public float suavidade = 6f;

    [Header("Zoom")]
    [Tooltip("1 = zoom normal. Menor aproxima, maior afasta.")]
    public float zoomMinimo = 0.62f;
    public float zoomMaximo = 1.55f;
    public float zoomAtual = 1f;

    private Vector3 velocidadeSuave;
    // Base da flutuacao do lider na vitrine dos menus (capturada ao
    // entrar; a nave nao gira mais, fica inclinada subindo/descendo).
    private float alturaBaseVitrine;
    private bool vitrineAtiva;
    private HUDXbox hudCache;
    private float tremidaRestante = 0f;
    private float tremidaForca = 0f;
    // Posição suave SEM o deslocamento da tremida: o SmoothDamp
    // parte daqui, não da posição já tremida do quadro anterior
    // (antes o deslocamento aleatório realimentava a suavização
    // e a tremida real ficava maior/errática que a pedida, mesmo
    // com "reduzir tremida" ligado).
    private Vector3 posicaoSuave;
    private bool posicaoSuaveValida = false;

    // Chame em explosões/dano grande: CameraIsometrica.Tremer(0.35f).
    private static CameraIsometrica instancia;

    public static void Tremer(float forca)
    {
        if (instancia == null) return;
        instancia.tremidaForca = Mathf.Max(instancia.tremidaForca, forca * OpcoesOrbit.FatorTremida);
        instancia.tremidaRestante = 0.35f;
    }

    // Botao provisorio MAPA TODO embaixo do PAUSA (25/12
    // 20:27): aperta e a camera afasta mostrando o mapa
    // inteiro, centrada; aperta de novo e volta ao zoom
    // normal seguindo o lider. So visual/teste.
    private bool zoomMapaTodo;
    private float neblinaInicioAntes;
    private float neblinaFimAntes;
    public static bool ZoomMapaTodoAtivo =>
        instancia != null && instancia.zoomMapaTodo;

    public static void AlternarZoomMapaTodo()
    {
        if (instancia == null) return;
        instancia.zoomMapaTodo = !instancia.zoomMapaTodo;
        if (instancia.zoomMapaTodo)
        {
            // De longe a neblina normal lavaria o fundo do
            // mapa: empurra p/ tras enquanto o zoom total
            // estiver ligado e devolve ao desligar.
            instancia.neblinaInicioAntes =
                RenderSettings.fogStartDistance;
            instancia.neblinaFimAntes =
                RenderSettings.fogEndDistance;
            RenderSettings.fogStartDistance = 240f;
            RenderSettings.fogEndDistance = 460f;
        }
        else if (instancia.neblinaFimAntes > 0f)
        {
            RenderSettings.fogStartDistance =
                instancia.neblinaInicioAntes;
            RenderSettings.fogEndDistance =
                instancia.neblinaFimAntes;
        }
    }

    void Awake()
    {
        instancia = this;
        OpcoesOrbit.GarantirCarregado();
    }

    void LateUpdate()
    {
        if (alvo == null) return;

        // Se estiver nos menus (antes da batalha iniciar), foca no Líder equipado como vitrine 3D!
        if (GameManager.Instance != null && !GameManager.Instance.JogoEstaAtivo() && !GameManager.Instance.PartidaJaTerminou())
        {
            if (hudCache == null) hudCache = FindFirstObjectByType<HUDXbox>();
            HUDXbox hud = hudCache;
            if (hud != null && (hud.telaAtual == HUDXbox.TelaMenu.EscolherModo || hud.telaAtual == HUDXbox.TelaMenu.PrepBatalhaLivre || hud.telaAtual == HUDXbox.TelaMenu.Bolsa))
            {
                if (!vitrineAtiva)
                {
                    vitrineAtiva = true;
                    // Zoom total nao vaza p/ proxima partida.
                    if (zoomMapaTodo) AlternarZoomMapaTodo();
                    alturaBaseVitrine = alvo.position.y;
                    // Sem barra de vida na vitrine dos menus.
                    foreach (BarraVida3D barra in
                        alvo.GetComponentsInChildren<BarraVida3D>(true))
                        barra.gameObject.SetActive(false);
                }
                // Sem giro 360: nave quase retinha, bico para a
                // esquerda e um pouco para o meio (frente e um
                // pouco do outro lado), flutuando devagar.
                float amplitude = OpcoesOrbit.reduzirTremida ? 0.04f : 0.09f;
                Vector3 posAlvo = alvo.position;
                posAlvo.y = alturaBaseVitrine
                    + Mathf.Sin(Time.unscaledTime * 1.4f) * amplitude;
                alvo.position = posAlvo;
                alvo.rotation = Quaternion.LookRotation(
                        new Vector3(-0.55f, 0f, -0.84f), Vector3.up)
                    * Quaternion.Euler(4f, 0f, 5f);
                Vector3 posVitrine = alvo.position + new Vector3(0f, 3.8f, -5.8f);
                // Na vitrine quem manda é o Lerp abaixo; ao voltar
                // para a batalha a posição suave recomeça daqui.
                posicaoSuaveValida = false;
                transform.position = Vector3.Lerp(transform.position, posVitrine, Time.unscaledDeltaTime * 5f);
                transform.LookAt(alvo.position + Vector3.up * 0.5f);
                return;
            }
        }

        if (vitrineAtiva)
        {
            // Saiu da vitrine: devolve a altura original do lider
            // e a barra de vida dele para a batalha.
            vitrineAtiva = false;
            Vector3 pos = alvo.position;
            pos.y = alturaBaseVitrine;
            alvo.position = pos;
            foreach (BarraVida3D barra in
                alvo.GetComponentsInChildren<BarraVida3D>(true))
                barra.gameObject.SetActive(true);
        }

        AtualizarZoom();

        Vector3 posicaoDesejada;
        if (zoomMapaTodo && GameManager.Instance != null
            && GameManager.Instance.JogoEstaAtivo())
        {
            // Mapa inteiro no quadro: centrada no meio do mapa,
            // afastada pelo fator que cobre largura e altura
            // (deslocamento normal ve ~52 m de largura e ~44 m
            // de profundidade no chao; margem de 8%).
            Vector2 tamanhoTodo =
                GameManager.Instance.TamanhoMapaAtual();
            float fatorTodo = Mathf.Max(
                tamanhoTodo.x / 52f, tamanhoTodo.y / 44f) * 1.08f;
            posicaoDesejada = deslocamento * fatorTodo;
        }
        else
        {
            // Visão normal de combate, com suavidade de verdade (sem solavanco).
            posicaoDesejada = alvo.position + deslocamento * zoomAtual;

            // Limites do mapa: a câmera não sai da área jogável.
            if (GameManager.Instance != null)
            {
                Vector2 tamanho = GameManager.Instance.TamanhoMapaAtual();
                posicaoDesejada.x = Mathf.Clamp(posicaoDesejada.x, -tamanho.x * 0.5f - 6f, tamanho.x * 0.5f + 6f);
                posicaoDesejada.z = Mathf.Clamp(posicaoDesejada.z, -tamanho.y * 0.5f - 18f, tamanho.y * 0.5f + 6f);
            }
        }

        float tempo = Mathf.Max(Time.deltaTime, 0.0001f);
        if (!posicaoSuaveValida)
        {
            posicaoSuave = transform.position;
            posicaoSuaveValida = true;
        }
        posicaoSuave = Vector3.SmoothDamp(
            posicaoSuave, posicaoDesejada, ref velocidadeSuave, 1f / Mathf.Max(1f, suavidade), Mathf.Infinity, tempo);
        transform.position = posicaoSuave;

        // Tremida de impacto: deslocamento por cima da posição
        // suave (sem realimentar o SmoothDamp) e amplitude
        // decaindo com o tempo restante — antes ficava em força
        // cheia os 0,35 s inteiros e cortava de uma vez.
        if (tremidaRestante > 0f && tremidaForca > 0.001f)
        {
            tremidaRestante -= Time.unscaledDeltaTime;
            float fracao = Mathf.Clamp01(tremidaRestante / 0.35f);
            Vector3 desloca = Random.insideUnitSphere
                * (tremidaForca * fracao);
            desloca.y *= 0.4f;
            transform.position = posicaoSuave + desloca;
            if (tremidaRestante <= 0f) tremidaForca = 0f;
        }

        transform.rotation = Quaternion.Euler(50f, 0f, 0f);
    }

    private void AtualizarZoom()
    {
        // Zoom so na batalha rodando: scroll/LT/RT nos menus
        // (rolar Bolsa/Loja/Conquistas) e na pausa nao podem
        // mudar a camera da partida pelas costas do jogador.
        if (GameManager.Instance == null
            || !GameManager.Instance.JogoEstaAtivo()
            || Time.timeScale <= 0f
            || zoomMapaTodo)
            return;

        float ajuste = 0f;

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                ajuste -= Mathf.Sign(scroll) * 0.09f;
        }

        if (Gamepad.current != null)
        {
            // LT aproxima, RT afasta. Zona morta de 0,12 com
            // reescala: gatilho descansando com deriva pequena
            // fazia o zoom andar sozinho ate o limite.
            float lt = Gamepad.current.leftTrigger.ReadValue();
            float rt = Gamepad.current.rightTrigger.ReadValue();
            lt = lt <= 0.12f ? 0f : (lt - 0.12f) / 0.88f;
            rt = rt <= 0.12f ? 0f : (rt - 0.12f) / 0.88f;
            ajuste += (rt - lt) * Time.unscaledDeltaTime * 0.9f;
        }

        if (Mathf.Abs(ajuste) > 0.0001f)
            zoomAtual = Mathf.Clamp(zoomAtual + ajuste, zoomMinimo, zoomMaximo);
    }
}
