using UnityEngine;

public class CinematicCameraFollow : MonoBehaviour
{
    [Header("Target & Posisi")]
    [Tooltip("Masukkan DriftCar (Cube) kamu ke sini")]
    public Transform target; 
    [Tooltip("Posisi default kamera terhadap mobil (X: Kanan/Kiri, Y: Atas/Bawah, Z: Maju/Mundur)")]
    public Vector3 offset = new Vector3(0f, 3f, -7f);

    [Header("Smoothness (Efek Cinematic)")]
    [Tooltip("Semakin kecil angkanya = makin delay (tertinggal) posisinya saat mobil ngebut")]
    public float positionSmoothness = 5f; 
    [Tooltip("Semakin kecil angkanya = makin lambat kamera ikut berputar saat mobil drift")]
    public float rotationSmoothness = 5f; 

    [Header("Dynamic FOV (Efek Kecepatan)")]
    [Tooltip("Masukkan komponen Rigidbody mobil ke sini agar kamera tahu kecepatan mobil")]
    public Rigidbody targetRb; 
    public float minFOV = 60f; // FOV saat mobil diam/pelan
    public float maxFOV = 75f; // FOV saat mobil melaju kencang
    
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    // Menggunakan LateUpdate sangat penting untuk kamera agar kamera bergerak 
    // SETELAH pergerakan mobil di FixedUpdate selesai (menghindari kamera bergetar/jitter)
    void LateUpdate()
    {
        if (target == null) return;

        // 1. Smooth Posisi (Lerp)
        // Kamera mencari tahu posisi tujuannya berdasarkan titik mobil + offset
        Vector3 desiredPosition = target.TransformPoint(offset);
        // Lerp memindahkan kamera secara halus dari posisi sekarang ke posisi tujuan
        transform.position = Vector3.Lerp(transform.position, desiredPosition, positionSmoothness * Time.deltaTime);

        // 2. Smooth Rotasi (Slerp)
        // Cari tahu arah depan kamera (menghadap tepat ke mobil)
        Vector3 lookDirection = target.position - transform.position;
        if (lookDirection != Vector3.zero)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(lookDirection);
            // Slerp memutar kamera secara halus ke arah mobil
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationSmoothness * Time.deltaTime);
        }

        // 3. Efek Dynamic FOV
        if (targetRb != null && cam != null)
        {
            // Ambil kecepatan mobil saat ini (batasnya 35 seperti di script Arcade sebelumnya)
            float speedMultiplier = Mathf.Clamp01(targetRb.linearVelocity.magnitude / 35f); 
            float desiredFOV = Mathf.Lerp(minFOV, maxFOV, speedMultiplier);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, desiredFOV, Time.deltaTime * 3f);
        }
    }
}