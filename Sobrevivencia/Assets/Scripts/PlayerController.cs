using UnityEngine;

/// <summary>
/// Jogador em primeira pessoa (CharacterController).
/// WASD mover | Mouse olhar | Shift correr | E coletar | Clique: machado
/// Q comer | R beber | B modo construir | 1-4 escolher peça | R girar peça | Esc menu.
/// PONTO DE TROCA (modelos 3D): o machado aqui é um placeholder de caixas.
/// Para trocar, substitua o machado por um prefab de modelo 3D preso à câmera.
/// O corpo do jogador não tem modelo (é primeira pessoa).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float WalkSpeed = 5f;
    public float RunSpeed = 8.5f;
    public float MouseSensitivity = 2f;
    public float InteractRange = 3.5f;
    public float AttackRange = 3.5f;
    public float AttackDamage = 25f;
    public float AttackCooldown = 0.45f;
    public float Gravity = 20f;

    private CharacterController controller;
    private Transform head;
    private Camera playerCamera;
    private GameObject axe;
    private float yaw = 0f;
    private float pitch = 0f;
    private float verticalVelocity = 0f;
    private float attackTimer = 0f;
    private float swingTimer = 0f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 0.9f, 0f);

        // Cabeça (a câmera da cena vira filha dela).
        GameObject headObj = new GameObject("Head");
        headObj.transform.SetParent(transform);
        headObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        head = headObj.transform;

        playerCamera = Camera.main;
        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(head);
            playerCamera.transform.localPosition = Vector3.zero;
            playerCamera.transform.localRotation = Quaternion.identity;
        }

        CreateAxe();
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        HandleLook();
        HandleMove();
        HandleInteract();
        HandleAttack();
        HandleSurvivalKeys();
        HandleBuildKeys();
        UpdateAxeSwing();
    }

    // ---------- Olhar e movimento ----------

    private void HandleLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        yaw += Input.GetAxis("Mouse X") * MouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * MouseSensitivity;
        pitch = Mathf.Clamp(pitch, -80f, 80f);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMove()
    {
        float x = 0f;
        float z = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) z += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) z -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;

        float speed = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? RunSpeed : WalkSpeed;
        Vector3 horizontal = (transform.forward * z + transform.right * x).normalized * speed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity -= Gravity * Time.deltaTime;

        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

        // Limite do mapa (não sair da floresta).
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, -47f, 47f);
        pos.z = Mathf.Clamp(pos.z, -47f, 47f);
        transform.position = pos;
    }

    // ---------- Interação e ataque ----------

    private void HandleInteract()
    {
        if (!Input.GetKeyDown(KeyCode.E)) return;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, InteractRange))
        {
            Gatherable g = hit.collider.GetComponentInParent<Gatherable>();
            if (g != null)
            {
                g.Collect();
                GameManager.Instance.UI.ShowInteractHint("Coletado!");
            }
        }
    }

    private void HandleAttack()
    {
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (!Input.GetMouseButtonDown(0)) return;
        if (attackTimer > 0f) return;
        attackTimer = AttackCooldown;
        swingTimer = 0.3f;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, AttackRange))
        {
            Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(AttackDamage);
                return;
            }
            Gatherable g = hit.collider.GetComponentInParent<Gatherable>();
            if (g != null)
            {
                g.HitByAxe();
            }
        }
    }

    // ---------- Teclas de sobrevivência e construção ----------

    private void HandleSurvivalKeys()
    {
        if (Input.GetKeyDown(KeyCode.Q)) GameManager.Instance.Stats.Eat();
        if (Input.GetKeyDown(KeyCode.R)) GameManager.Instance.Stats.Drink();
    }

    private void HandleBuildKeys()
    {
        BuildSystem build = GameManager.Instance.BuildSystem;
        if (build == null) return;
        if (Input.GetKeyDown(KeyCode.B)) build.ToggleBuildMode();
        if (!build.IsBuilding) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) build.SelectPiece(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) build.SelectPiece(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) build.SelectPiece(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) build.SelectPiece(3);
        if (Input.GetKeyDown(KeyCode.R)) build.RotateGhost();
    }

    void OnDisable()
    {
        // Ao sair do jogo, devolve o cursor.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ---------- Machado (placeholder) ----------

    private void CreateAxe()
    {
        axe = new GameObject("Machado");
        axe.transform.SetParent(playerCamera.transform);
        axe.transform.localPosition = new Vector3(0.35f, -0.32f, 0.55f);
        axe.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        handle.name = "Cabo";
        handle.transform.SetParent(axe.transform);
        handle.transform.localPosition = Vector3.zero;
        handle.transform.localScale = new Vector3(0.07f, 0.5f, 0.07f);
        handle.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.4f, 0.28f, 0.15f));
        Destroy(handle.GetComponent<Collider>());

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Lamina";
        head.transform.SetParent(axe.transform);
        head.transform.localPosition = new Vector3(0f, 0.28f, 0.08f);
        head.transform.localScale = new Vector3(0.05f, 0.16f, 0.3f);
        head.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.6f, 0.6f, 0.62f));
        Destroy(head.GetComponent<Collider>());
    }

    private void UpdateAxeSwing()
    {
        if (swingTimer <= 0f)
        {
            axe.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            return;
        }
        swingTimer -= Time.deltaTime;
        float t = 1f - (swingTimer / 0.3f); // 0 -> 1
        float angle = t < 0.5f ? -140f * t : -70f + 140f * (t - 0.5f);
        axe.transform.localRotation = Quaternion.Euler(angle, 0f, -10f);
    }
}
