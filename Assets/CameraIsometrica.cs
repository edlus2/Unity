using UnityEngine;

public class CameraIsometrica : MonoBehaviour
{
    public Transform alvo;
    public Vector3 deslocamento = new Vector3(0f, 18f, -15f);
    public float suavidade = 6f;

    void LateUpdate()
    {
        if (alvo == null) return;

        // Se estiver nos menus (antes da batalha iniciar), foca no Líder equipado como vitrine 3D!
        if (GameManager.Instance != null && !GameManager.Instance.JogoEstaAtivo() && !GameManager.Instance.PartidaJaTerminou())
        {
            HUDXbox hud = FindFirstObjectByType<HUDXbox>();
            if (hud != null && (hud.telaAtual == HUDXbox.TelaMenu.EscolherModo || hud.telaAtual == HUDXbox.TelaMenu.PrepBatalhaLivre || hud.telaAtual == HUDXbox.TelaMenu.Bolsa))
            {
                Vector3 posVitrine = alvo.position + new Vector3(0f, 4.2f, -6.5f);
                transform.position = Vector3.Lerp(transform.position, posVitrine, Time.unscaledDeltaTime * 5f);
                transform.LookAt(alvo.position + Vector3.up * 0.5f);
                alvo.Rotate(Vector3.up, 35f * Time.unscaledDeltaTime); // Gira o personagem devagar na vitrine
                return;
            }
        }

        // Visão normal de combate
        Vector3 posicaoDesejada = alvo.position + deslocamento;
        transform.position = Vector3.Lerp(transform.position, posicaoDesejada, suavidade * Time.deltaTime);
        transform.rotation = Quaternion.Euler(50f, 0f, 0f);
    }
}