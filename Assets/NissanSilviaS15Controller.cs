using UnityEngine;
using System.Collections;

/// <summary>
/// Nissan Silvia S15 Racing Car Controller
/// Mengikuti logika mobil asli: RWD (Rear Wheel Drive), SR20DET engine
/// Hierarki mengikuti model: Wheel1A_3D > 3DWheel Front/Rear L/R
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class NissanSilviaS15Controller : MonoBehaviour
{
    [Header("=== ENGINE - SR20DET ===")]
    [Tooltip("Torsi maksimum SR20DET (Nm). Stock ~274Nm, Racing ~400Nm")]
    public float maxTorque = 400f;
    [Tooltip("Tenaga pengereman")]
    public float brakeTorque = 2000f;
    [Tooltip("RPM maksimum sebelum limiter")]
    public float maxRPM = 8500f;
    [Tooltip("RPM idle")]
    public float idleRPM = 900f;
    [Tooltip("Kecepatan maksimum (km/h)")]
    public float maxSpeed = 250f;

    [Header("=== TRANSMISSION - 6 Speed Manual ===")]
    // S15 menggunakan transmisi 6 percepatan
    [Tooltip("Gear ratios: Neutral, 1st, 2nd, 3rd, 4th, 5th, 6th, Reverse")]
    public float[] gearRatios = { 0f, 3.308f, 1.96f, 1.388f, 1.096f, 0.868f, 0.706f, -3.308f };
    public float finalDriveRatio = 4.083f; // Final drive S15
    private int currentGear = 1;
    private float currentRPM = 900f;
    public bool autoShift = true;

    [Header("=== WHEEL COLLIDERS ===")]
    // Sesuai hierarki: 3DWheel Front L, Front R, Rear L, Rear R
    [Tooltip("Drag dari objek polySurface1 (Front Left Wheel)")]
    public WheelCollider wheelFrontLeft;
    [Tooltip("Drag dari objek polySurface71 (Front Right Wheel)")]
    public WheelCollider wheelFrontRight;
    [Tooltip("Drag dari objek polySurface141 (Rear Left Wheel)")]
    public WheelCollider wheelRearLeft;
    [Tooltip("Drag dari objek polySurface214 (Rear Right Wheel)")]
    public WheelCollider wheelRearRight;

    [Header("=== WHEEL MESH TRANSFORMS ===")]
    // Transform untuk mesh roda agar berputar sesuai WheelCollider
    public Transform meshFrontLeft;    // 3DWheel Front L mesh
    public Transform meshFrontRight;   // 3DWheel Front R mesh
    public Transform meshRearLeft;     // 3DWheel Rear L mesh
    public Transform meshRearRight;    // 3DWheel Rear R mesh

    [Header("=== SUSPENSION ===")]
    [Tooltip("Tinggi suspensi (meter)")]
    public float suspensionDistance = 0.15f;
    [Tooltip("Spring rate - lebih tinggi = lebih keras")]
    public float suspensionSpring = 35000f;
    [Tooltip("Damper - mencegah bouncing")]
    public float suspensionDamper = 4500f;
    [Tooltip("Target posisi suspensi (0=atas, 1=bawah)")]
    public float suspensionTargetPosition = 0.3f;

    [Header("=== STEERING ===")]
    [Tooltip("Sudut belok maksimum (derajat)")]
    public float maxSteeringAngle = 35f;
    [Tooltip("Kecepatan input steering")]
    public float steeringSpeed = 3f;
    private float currentSteeringAngle = 0f;

    [Header("=== DRIFT / HANDLING ===")]
    [Tooltip("S15 terkenal bisa drift - nilai tinggi = mudah oversteer")]
    public float driftFactor = 0.95f;
    [Tooltip("Downforce aerodinamis")]
    public float downforce = 100f;
    [Tooltip("Center of Mass - lebih rendah = lebih stabil")]
    public Vector3 centerOfMass = new Vector3(0f, -0.3f, 0.1f);

    [Header("=== HANDBRAKE ===")]
    public float handbrakeTorque = 3000f;
    private bool isHandbrakeActive = false;

    [Header("=== CALIPER VISUALS ===")]
    // Sesuai hierarki: Calliper1_Gloss_A dengan sub CalliperBadge & CalliperExotic6
    public Transform[] calliperFrontLeft;   // CalliperBadge Front L, CalliperExotic6 Front L
    public Transform[] calliperFrontRight;
    public Transform[] calliperRearLeft;
    public Transform[] calliperRearRight;

    [Header("=== AUDIO ===")]
    public AudioSource engineAudio;
    public AudioClip engineIdleClip;
    public AudioClip engineRevClip;
    public AudioSource tireScreechAudio;

    // ---- Private Variables ----
    private Rigidbody rb;
    private float throttleInput;
    private float brakeInput;
    private float steeringInput;
    private float handbrakeInput;
    private float speedKPH;
    private float engineTorqueOutput;

    // UI / Debug info
    [Header("=== INFO (Read Only) ===")]
    [SerializeField] private float _speedKPH;
    [SerializeField] private int _currentGear;
    [SerializeField] private float _currentRPM;
    [SerializeField] private bool _isDrifting;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Set center of mass - penting untuk handling
        rb.centerOfMass = centerOfMass;

        // Setup semua 4 wheel collider
        SetupWheelColliders();
    }

    void SetupWheelColliders()
    {
        WheelCollider[] allWheels = { wheelFrontLeft, wheelFrontRight, wheelRearLeft, wheelRearRight };

        foreach (WheelCollider wc in allWheels)
        {
            if (wc == null) continue;

            // Suspension
            JointSpring spring = wc.suspensionSpring;
            spring.spring = suspensionSpring;
            spring.damper = suspensionDamper;
            spring.targetPosition = suspensionTargetPosition;
            wc.suspensionSpring = spring;
            wc.suspensionDistance = suspensionDistance;

            // Forward friction - grip ban S15 (Bridgestone Potenza)
            WheelFrictionCurve fwdFriction = wc.forwardFriction;
            fwdFriction.extremumSlip = 0.4f;
            fwdFriction.extremumValue = 1f;
            fwdFriction.asymptoteSlip = 0.8f;
            fwdFriction.asymptoteValue = 0.75f;
            fwdFriction.stiffness = 1.8f;
            wc.forwardFriction = fwdFriction;

            // Sideways friction
            WheelFrictionCurve sideFriction = wc.sidewaysFriction;
            sideFriction.extremumSlip = 0.3f;
            sideFriction.extremumValue = 1f;
            sideFriction.asymptoteSlip = 0.5f;
            sideFriction.asymptoteValue = 0.75f;
            sideFriction.stiffness = 1.8f;
            wc.sidewaysFriction = sideFriction;

            // Ukuran roda S15 racing (235/40 R18)
            wc.radius = 0.32f;
            wc.mass = 20f;
        }
    }

    void Update()
    {
        GetInput();
        UpdateUI();
        HandleAudio();
        UpdateWheelMeshes();
    }

    void FixedUpdate()
    {
        ApplyDownforce();
        HandleEngine();
        HandleSteering();
        HandleBrakes();
        HandleDrift();
        AutoGearShift();
    }

    void GetInput()
    {
        // Input standar Unity
        throttleInput = Input.GetAxis("Vertical");      // W/S atau Up/Down
        steeringInput = Input.GetAxis("Horizontal");    // A/D atau Left/Right
        brakeInput = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
        handbrakeInput = Input.GetKey(KeyCode.Space) ? 1f : 0f;

        // Manual gear shift
        if (!autoShift)
        {
            if (Input.GetKeyDown(KeyCode.E)) ShiftUp();
            if (Input.GetKeyDown(KeyCode.Q)) ShiftDown();
        }

        // Throttle hanya saat maju (bukan input negatif)
        throttleInput = Mathf.Clamp(throttleInput, -1f, 1f);
        isHandbrakeActive = handbrakeInput > 0.5f;
    }

    void HandleEngine()
    {
        speedKPH = rb.linearVelocity.magnitude * 3.6f;

        // Hitung RPM berdasarkan kecepatan dan gear
        float wheelRPM = 0f;
        if (wheelRearLeft != null) wheelRPM += wheelRearLeft.rpm;
        if (wheelRearRight != null) wheelRPM += wheelRearRight.rpm;
        wheelRPM /= 2f;

        if (currentGear > 0 && currentGear < gearRatios.Length)
            currentRPM = Mathf.Abs(wheelRPM) * gearRatios[currentGear] * finalDriveRatio;

        currentRPM = Mathf.Clamp(currentRPM + idleRPM, idleRPM, maxRPM);

        // Torsi engine - kurva tenaga SR20DET
        float rpmFactor = Mathf.Clamp01(currentRPM / maxRPM);
        float torqueCurve = CalculateTorqueCurve(rpmFactor);
        engineTorqueOutput = maxTorque * torqueCurve * Mathf.Abs(throttleInput);

        // S15 = RWD! Hanya roda belakang yang mendapat tenaga
        if (throttleInput > 0)
        {
            // Maju
            if (wheelRearLeft != null) wheelRearLeft.motorTorque = engineTorqueOutput;
            if (wheelRearRight != null) wheelRearRight.motorTorque = engineTorqueOutput;
        }
        else if (throttleInput < 0)
        {
            // Mundur (gear reverse)
            if (speedKPH < 5f) // Hanya bisa mundur saat hampir berhenti
            {
                if (wheelRearLeft != null) wheelRearLeft.motorTorque = -engineTorqueOutput * 0.5f;
                if (wheelRearRight != null) wheelRearRight.motorTorque = -engineTorqueOutput * 0.5f;
            }
        }
        else
        {
            // Engine brake
            if (wheelRearLeft != null) wheelRearLeft.motorTorque = 0f;
            if (wheelRearRight != null) wheelRearRight.motorTorque = 0f;
        }

        // Batas kecepatan
        if (speedKPH > maxSpeed)
        {
            if (wheelRearLeft != null) wheelRearLeft.motorTorque = 0f;
            if (wheelRearRight != null) wheelRearRight.motorTorque = 0f;
        }
    }

    // Kurva torsi SR20DET - peak torque di sekitar 4400 RPM
    float CalculateTorqueCurve(float rpmNormalized)
    {
        if (rpmNormalized < 0.1f) return 0.5f;
        if (rpmNormalized < 0.5f) return Mathf.Lerp(0.5f, 1.0f, (rpmNormalized - 0.1f) / 0.4f);
        if (rpmNormalized < 0.65f) return 1.0f; // Peak torque zone
        return Mathf.Lerp(1.0f, 0.6f, (rpmNormalized - 0.65f) / 0.35f); // Drop off setelah peak
    }

    void HandleSteering()
    {
        // Steering angle berkurang saat kecepatan tinggi (Ackermann-like)
        float speedFactor = Mathf.Clamp01(1f - (speedKPH / 200f) * 0.5f);
        float targetAngle = steeringInput * maxSteeringAngle * speedFactor;

        currentSteeringAngle = Mathf.Lerp(currentSteeringAngle, targetAngle, Time.fixedDeltaTime * steeringSpeed * 5f);

        if (wheelFrontLeft != null) wheelFrontLeft.steerAngle = currentSteeringAngle;
        if (wheelFrontRight != null) wheelFrontRight.steerAngle = currentSteeringAngle;
    }

    void HandleBrakes()
    {
        // Brake bias depan 60% : belakang 40% (racing setup)
        float frontBias = 0.6f;
        float rearBias = 0.4f;

        if (brakeInput > 0.1f)
        {
            if (wheelFrontLeft != null) wheelFrontLeft.brakeTorque = brakeTorque * frontBias * brakeInput;
            if (wheelFrontRight != null) wheelFrontRight.brakeTorque = brakeTorque * frontBias * brakeInput;
            if (wheelRearLeft != null) wheelRearLeft.brakeTorque = brakeTorque * rearBias * brakeInput;
            if (wheelRearRight != null) wheelRearRight.brakeTorque = brakeTorque * rearBias * brakeInput;
        }
        else
        {
            if (wheelFrontLeft != null) wheelFrontLeft.brakeTorque = 0f;
            if (wheelFrontRight != null) wheelFrontRight.brakeTorque = 0f;
        }

        // Handbrake - hanya roda belakang (untuk drift!)
        if (isHandbrakeActive)
        {
            if (wheelRearLeft != null) wheelRearLeft.brakeTorque = handbrakeTorque;
            if (wheelRearRight != null) wheelRearRight.brakeTorque = handbrakeTorque;
        }
        else if (brakeInput < 0.1f)
        {
            if (wheelRearLeft != null) wheelRearLeft.brakeTorque = 0f;
            if (wheelRearRight != null) wheelRearRight.brakeTorque = 0f;
        }
    }

    void HandleDrift()
    {
        // S15 terkenal sebagai drift car - kurangi sideways friction saat gas penuh + belok
        bool isDrifting = false;

        if (Mathf.Abs(throttleInput) > 0.7f && Mathf.Abs(steeringInput) > 0.3f && speedKPH > 30f)
        {
            isDrifting = true;
            WheelFrictionCurve sideFriction = wheelRearLeft.sidewaysFriction;
            sideFriction.stiffness = Mathf.Lerp(sideFriction.stiffness, driftFactor, Time.fixedDeltaTime * 5f);
            wheelRearLeft.sidewaysFriction = sideFriction;
            wheelRearRight.sidewaysFriction = sideFriction;
        }
        else
        {
            WheelFrictionCurve sideFriction = wheelRearLeft.sidewaysFriction;
            sideFriction.stiffness = Mathf.Lerp(sideFriction.stiffness, 1.8f, Time.fixedDeltaTime * 3f);
            wheelRearLeft.sidewaysFriction = sideFriction;
            wheelRearRight.sidewaysFriction = sideFriction;
        }

        _isDrifting = isDrifting;
    }

    void ApplyDownforce()
    {
        // Aerodinamis S15 - makin cepat makin menempel ke tanah
        rb.AddForce(-transform.up * downforce * rb.linearVelocity.magnitude);
    }

    void AutoGearShift()
    {
        if (!autoShift) return;

        if (currentRPM > maxRPM * 0.85f && currentGear < gearRatios.Length - 2)
        {
            ShiftUp();
        }
        else if (currentRPM < maxRPM * 0.25f && currentGear > 1)
        {
            ShiftDown();
        }
    }

    void ShiftUp()
    {
        if (currentGear < gearRatios.Length - 2)
        {
            currentGear++;
            StartCoroutine(GearShiftDelay());
        }
    }

    void ShiftDown()
    {
        if (currentGear > 1)
        {
            currentGear--;
        }
    }

    IEnumerator GearShiftDelay()
    {
        // Simulasi clutch saat pindah gigi
        float savedTorque = maxTorque;
        maxTorque = 0f;
        yield return new WaitForSeconds(0.15f);
        maxTorque = savedTorque;
    }

    void UpdateWheelMeshes()
    {
        // Sinkronisasi mesh roda dengan WheelCollider
        UpdateSingleWheel(wheelFrontLeft, meshFrontLeft);
        UpdateSingleWheel(wheelFrontRight, meshFrontRight);
        UpdateSingleWheel(wheelRearLeft, meshRearLeft);
        UpdateSingleWheel(wheelRearRight, meshRearRight);
    }

    void UpdateSingleWheel(WheelCollider wc, Transform mesh)
    {
        if (wc == null || mesh == null) return;

        Vector3 pos;
        Quaternion rot;
        wc.GetWorldPose(out pos, out rot);
        mesh.position = pos;
        mesh.rotation = rot;
    }

    void HandleAudio()
    {
        if (engineAudio == null) return;

        // Pitch engine mengikuti RPM
        float normalizedRPM = currentRPM / maxRPM;
        engineAudio.pitch = Mathf.Lerp(0.6f, 2.0f, normalizedRPM);
        engineAudio.volume = Mathf.Lerp(0.3f, 1.0f, Mathf.Abs(throttleInput) * 0.7f + 0.3f);
    }

    void UpdateUI()
    {
        _speedKPH = speedKPH;
        _currentGear = currentGear;
        _currentRPM = currentRPM;
    }

    // =============================================
    // PUBLIC GETTERS untuk HUD / UI script lainnya
    // =============================================
    public float GetSpeedKPH() => speedKPH;
    public int GetCurrentGear() => currentGear;
    public float GetRPM() => currentRPM;
    public float GetMaxRPM() => maxRPM;
    public bool IsDrifting() => _isDrifting;
    public float GetThrottle() => throttleInput;

    void OnDrawGizmos()
    {
        // Visualisasi center of mass di editor
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.position + transform.TransformDirection(centerOfMass), 0.05f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + transform.TransformDirection(centerOfMass), 0.1f);
    }
}
