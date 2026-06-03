using UnityEngine;
using System.Collections;

public class MustangController : MonoBehaviour
{
    [Header("Wheel Colliders")]
    public WheelCollider frontLeftCollider;
    public WheelCollider frontRightCollider;
    public WheelCollider rearLeftCollider;
    public WheelCollider rearRightCollider;

    [Header("Visual Wheels (Model Rims)")]
    public Transform frontLeftTransform;
    public Transform frontRightTransform;
    public Transform rearLeftTransform;
    public Transform rearRightTransform;

    [Header("Mustang Specs")]
    public float maxMotorTorque = 2500f; // Torsi tinggi khas Muscle Car
    public float maxSteeringAngle = 35f;
    public float maxSpeedKmH = 250f; // Top speed Mustang
    public float brakeForce = 5000f;

    [Header("Engine Logic")]
    public float autoTurnOffTime = 5f; // Waktu diam sebelum mesin mati (detik)
    private bool isEngineOn = false;
    private bool isStartingEngine = false;
    private float idleTimer = 0f;

    private float currentTorque;
    private float currentSteerAngle;
    private float currentBrakeForce;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Menurunkan titik tengah gravitasi agar mobil tidak mudah terbalik
        rb.centerOfMass = new Vector3(0, -0.5f, 0); 
    }

    void Update()
    {
        HandleEngineLogic();
    }

    void FixedUpdate()
    {
        if (isEngineOn && !isStartingEngine)
        {
            HandleMotor();
            HandleSteering();
        }
        else
        {
            // Jika mesin mati, pastikan mobil tidak digas
            currentTorque = 0f;
            ApplyMotorTorque(0f);
        }

        UpdateVisualWheels();
    }

    private void HandleEngineLogic()
    {
        // Mendapatkan kecepatan saat ini dalam km/jam
        float currentSpeed = rb.linearVelocity.magnitude * 3.6f;

        // Logika Menyalakan Mesin
        if (Input.GetKeyDown(KeyCode.W) && !isEngineOn && !isStartingEngine)
        {
            StartCoroutine(StartEngineRoutine());
        }

        // Logika Mematikan Mesin Otomatis (Idle)
        if (isEngineOn && currentSpeed < 1f && Input.GetAxis("Vertical") == 0)
        {
            idleTimer += Time.deltaTime;
            if (idleTimer >= autoTurnOffTime)
            {
                isEngineOn = false;
                idleTimer = 0f;
                Debug.Log("Mesin Mati Otomatis karena idle.");
            }
        }
        else
        {
            idleTimer = 0f; // Reset timer jika mobil bergerak atau digas
        }
    }

    private IEnumerator StartEngineRoutine()
    {
        isStartingEngine = true;
        Debug.Log("Starting Engine... Vroom!");
        
        // Jeda simulasi mesin menyala (bisa ditambahkan efek suara di sini nanti)
        yield return new WaitForSeconds(0.8f); 
        
        isEngineOn = true;
        isStartingEngine = false;
        Debug.Log("Mesin Menyala! Siap jalan.");
    }

    private void HandleMotor()
    {
        float speed = rb.linearVelocity.magnitude * 3.6f;
        
        // Batasi top speed
        if (speed < maxSpeedKmH)
        {
            currentTorque = maxMotorTorque * Input.GetAxis("Vertical");
        }
        else
        {
            currentTorque = 0f; // Hentikan penambahan torsi jika sudah max speed
        }

        // Rem menggunakan spasi
        currentBrakeForce = Input.GetKey(KeyCode.Space) ? brakeForce : 0f;

        // Mustang biasanya penggerak roda belakang (RWD)
        ApplyMotorTorque(currentTorque);
        ApplyBrakeForce(currentBrakeForce);
    }

    private void ApplyMotorTorque(float torque)
    {
        rearLeftCollider.motorTorque = torque;
        rearRightCollider.motorTorque = torque;
    }

    private void ApplyBrakeForce(float braking)
    {
        frontLeftCollider.brakeTorque = braking;
        frontRightCollider.brakeTorque = braking;
        rearLeftCollider.brakeTorque = braking;
        rearRightCollider.brakeTorque = braking;
    }

    private void HandleSteering()
    {
        // Roda depan yang belok
        currentSteerAngle = maxSteeringAngle * Input.GetAxis("Horizontal");
        frontLeftCollider.steerAngle = currentSteerAngle;
        frontRightCollider.steerAngle = currentSteerAngle;
    }

    private void UpdateVisualWheels()
    {
        // Sinkronisasi perputaran/belokan WheelCollider ke model 3D (Rims)
        UpdateSingleWheel(frontLeftCollider, frontLeftTransform);
        UpdateSingleWheel(frontRightCollider, frontRightTransform);
        UpdateSingleWheel(rearLeftCollider, rearLeftTransform);
        UpdateSingleWheel(rearRightCollider, rearRightTransform);
    }

    private void UpdateSingleWheel(WheelCollider col, Transform trans)
    {
        Vector3 pos;
        Quaternion rot;
        col.GetWorldPose(out pos, out rot);
        // trans.position = pos;
        // trans.rotation = rot;
    }
}