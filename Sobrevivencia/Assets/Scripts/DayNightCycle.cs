using UnityEngine;

/// <summary>
/// Ciclo dia/noite: o sol gira, a luz escurece à noite.
/// Os ataques só acontecem à noite (WaveManager.OnNightStart).
/// Dia completo dura DayLengthSeconds segundos (padrão: 4 minutos).
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    public Light Sun;
    public float TimeOfDay = 8f; // começa de manhã (8h)
    public float DayLengthSeconds = 240f;
    public int DayNumber = 1;

    public bool IsNight
    {
        get { return TimeOfDay >= 19f || TimeOfDay < 6f; }
    }

    private bool nightEventFired = false;
    private Color dayAmbient = new Color(0.55f, 0.55f, 0.6f);
    private Color nightAmbient = new Color(0.1f, 0.1f, 0.16f);

    public void Setup()
    {
        GameObject sunObj = new GameObject("Sol");
        Sun = sunObj.AddComponent<Light>();
        Sun.type = LightType.Directional;
        Sun.intensity = 1.2f;
        Sun.shadows = LightShadows.Soft;
        Sun.color = new Color(1f, 0.95f, 0.85f);
        RenderSettings.ambientLight = dayAmbient;
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        TimeOfDay += (24f / DayLengthSeconds) * Time.deltaTime;
        if (TimeOfDay >= 24f)
        {
            TimeOfDay -= 24f;
            DayNumber++;
        }

        // Sol gira no céu: 6h nasce, 12h auge, 18h se põe.
        float sunAngle = (TimeOfDay / 24f) * 360f - 90f;
        Sun.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);

        // 0 à noite, 1 ao meio-dia.
        float dayFactor = Mathf.Clamp01(Mathf.Sin((TimeOfDay - 6f) / 12f * Mathf.PI));
        Sun.intensity = 0.08f + dayFactor * 1.1f;
        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, dayFactor);

        if (IsNight && !nightEventFired)
        {
            nightEventFired = true;
            GameManager.Instance.WaveManager.OnNightStart();
        }
        else if (!IsNight)
        {
            nightEventFired = false;
        }
    }

    public string GetClockText()
    {
        int h = (int)TimeOfDay;
        int m = (int)((TimeOfDay - h) * 60f);
        return string.Format("Dia {0} - {1:00}:{2:00}", DayNumber, h, m);
    }
}
