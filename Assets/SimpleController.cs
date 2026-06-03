using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ArcadeCubeDrift : MonoBehaviour
{
    [Header("Engine & Speed")]
    public float acceleration = 80f;
    public float maxSpeed = 35f; // Batas kecepatan agar mobil bisa dikontrol
    public float gravity = 30f;

    [Header("Steering (Handling)")]
    public float normalSteering = 100f; // Belok biasa
    public float driftSteering = 180f;  // Belok jauh lebih tajam saat drift

    [Header("Drift Mechanics")]
    [Tooltip("Grip saat jalan biasa (Kecil = sangat grip)")]
    public float normalDriftFactor = 0.1f; 
    [Tooltip("Kelincinhan saat pencet Rem Tangan/Space (Besar = ngesot)")]
    public float slidingDriftFactor = 0.98f; 
    
    [Header("Nitro / Boost")]
    public float boostMultiplier = 1.5f; // Kecepatan x1.5 saat pencet Shift

    private Rigidbody rb;
    private float speedInput;
    private float turnInput;
    private bool isDrifting;
    private bool isBoosting;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.7f, 0); // Diperendah lagi agar anti-guling saat drift tajam
    }

    void Update()
    {
        speedInput = Input.GetAxis("Vertical");
        turnInput = Input.GetAxis("Horizontal");
        
        // Cek Input Tombol Arcade
        // Aktifkan drift HANYA jika pencet Spasi DAN mobil sedang melaju lumayan cepat
        isDrifting = Input.GetKey(KeyCode.Space) && rb.linearVelocity.magnitude > 5f && Mathf.Abs(turnInput) > 0.1f;
        
        // Pencet Kiri Shift untuk Nitro/Boost
        isBoosting = Input.GetKey(KeyCode.LeftShift);
    }

    void FixedUpdate()
    {
        // 1. Kalkulasi Tenaga & Batas Kecepatan (Top Speed Limiter)
        float currentAccel = isBoosting ? acceleration * boostMultiplier : acceleration;
        float currentMaxSpeed = isBoosting ? maxSpeed * boostMultiplier : maxSpeed;

        if (Mathf.Abs(speedInput) > 0.1f)
        {
            rb.AddForce(transform.forward * speedInput * currentAccel, ForceMode.Acceleration);
        }

        // Tahan kecepatan mobil agar tidak lebih dari maxSpeed (Top Speed Limiter)
        Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (flatVelocity.magnitude > currentMaxSpeed)
        {
            Vector3 limitedVel = flatVelocity.normalized * currentMaxSpeed;
            rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }

        // 2. Kalkulasi Setir Cerdas (Arcade Handling)
        // Setir otomatis jadi lebih responsif/tajam saat masuk mode drift
        float currentSteering = isDrifting ? driftSteering : normalSteering;
        
        if (rb.linearVelocity.magnitude > 1f)
        {
            float direction = Mathf.Sign(Vector3.Dot(rb.linearVelocity, transform.forward));
            Quaternion turnRot = Quaternion.Euler(0f, turnInput * currentSteering * direction * Time.fixedDeltaTime, 0f);
            rb.MoveRotation(rb.rotation * turnRot);
        }

        // 3. Eksekusi Fisika Drift
        ApplyArcadeDrift();

        // Gravitasi buatan agar lengket ke aspal
        rb.AddForce(Vector3.down * gravity, ForceMode.Acceleration);
    }

    void ApplyArcadeDrift()
    {
        float currentY = rb.linearVelocity.y;
        Vector3 forwardVel = transform.forward * Vector3.Dot(rb.linearVelocity, transform.forward);
        Vector3 rightVel = transform.right * Vector3.Dot(rb.linearVelocity, transform.right);

        // Pilih licin atau grip berdasarkan apakah player menekan tombol Space
        float activeDriftFactor = isDrifting ? slidingDriftFactor : normalDriftFactor;
        
        Vector3 newVel = forwardVel + (rightVel * activeDriftFactor);
        newVel.y = currentY;
        rb.linearVelocity = newVel;
    }
}