using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro - install via Package Manager jika belum ada

/// <summary>
/// HUD untuk Nissan Silvia S15
/// Menampilkan: Speedometer, RPM, Gear, Drift indicator
/// </summary>
public class S15HUD : MonoBehaviour
{
    [Header("=== REFERENSI ===")]
    public NissanSilviaS15Controller carController;

    [Header("=== UI ELEMENTS ===")]
    [Tooltip("Text kecepatan (km/h)")]
    public TextMeshProUGUI speedText;

    [Tooltip("Text gear sekarang")]
    public TextMeshProUGUI gearText;

    [Tooltip("Text RPM")]
    public TextMeshProUGUI rpmText;

    [Tooltip("Text indikator drift")]
    public TextMeshProUGUI driftText;

    [Tooltip("Image jarum RPM gauge (rotate)")]
    public RectTransform rpmNeedle;

    [Tooltip("Image jarum speedometer (rotate)")]
    public RectTransform speedNeedle;

    [Header("=== NEEDLE SETTINGS ===")]
    public float rpmNeedleMinAngle = -130f;
    public float rpmNeedleMaxAngle = 130f;
    public float speedNeedleMinAngle = -130f;
    public float speedNeedleMaxAngle = 130f;
    public float maxSpeedDisplay = 280f;

    void Update()
    {
        if (carController == null) return;

        float spd = carController.GetSpeedKPH();
        float rpm = carController.GetRPM();
        float maxRPM = carController.GetMaxRPM();
        int gear = carController.GetCurrentGear();
        bool drifting = carController.IsDrifting();

        // Update text
        if (speedText != null)
            speedText.text = Mathf.RoundToInt(spd).ToString();

        if (gearText != null)
            gearText.text = gear == 7 ? "R" : gear.ToString();

        if (rpmText != null)
            rpmText.text = Mathf.RoundToInt(rpm).ToString("N0");

        if (driftText != null)
        {
            driftText.gameObject.SetActive(drifting);
            driftText.text = "DRIFT!";
        }

        // Update needles
        if (rpmNeedle != null)
        {
            float rpmNorm = rpm / maxRPM;
            float angle = Mathf.Lerp(rpmNeedleMinAngle, rpmNeedleMaxAngle, rpmNorm);
            rpmNeedle.localRotation = Quaternion.Euler(0, 0, -angle);
        }

        if (speedNeedle != null)
        {
            float spdNorm = spd / maxSpeedDisplay;
            float angle = Mathf.Lerp(speedNeedleMinAngle, speedNeedleMaxAngle, spdNorm);
            speedNeedle.localRotation = Quaternion.Euler(0, 0, -angle);
        }
    }
}
