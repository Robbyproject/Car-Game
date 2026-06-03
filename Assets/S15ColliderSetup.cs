using UnityEngine;

/// <summary>
/// Setup Collider untuk Nissan Silvia S15
/// Menambahkan MeshCollider / BoxCollider ke bagian body
/// Berdasarkan hierarki model: LB:Base_Geo, LB:Engine_Geo, LB:Interior_Geo, dsb.
/// 
/// CARA PAKAI:
/// 1. Attach script ini ke root GameObject "FINAL_MODEL_LB_1"
/// 2. Klik "Setup Colliders" di Inspector (atau jalankan di Awake)
/// 3. Script akan otomatis assign collider ke mesh yang sesuai
/// </summary>
public class S15ColliderSetup : MonoBehaviour
{
    [Header("=== COLLIDER SETTINGS ===")]
    [Tooltip("Gunakan convex mesh collider (lebih performa, tapi kurang presisi)")]
    public bool useConvexColliders = true;

    [Tooltip("Layer untuk body mobil")]
    public string carBodyLayer = "Car";

    [Header("=== COLLIDER OVERRIDES ===")]
    [Tooltip("Jika true, buat box collider besar untuk keseluruhan body")]
    public bool useSimpleBodyCollider = false;

    [Tooltip("Ukuran box collider body (jika useSimpleBodyCollider = true)")]
    public Vector3 bodyColliderSize = new Vector3(1.75f, 1.35f, 4.5f);
    public Vector3 bodyColliderCenter = new Vector3(0f, 0.3f, 0.1f);

    [Header("=== DEBUG ===")]
    public bool showColliderGizmos = true;

    void Awake()
    {
        SetupAllColliders();
    }

    [ContextMenu("Setup Colliders")]
    public void SetupAllColliders()
    {
        if (useSimpleBodyCollider)
        {
            SetupSimpleBodyCollider();
        }
        else
        {
            SetupDetailedColliders();
        }

        SetupWheelAreasAsNonColliding();
        Debug.Log("[S15Collider] Setup selesai!");
    }

    /// <summary>
    /// Collider sederhana - 1 box besar untuk seluruh body
    /// Lebih performa, cocok untuk racing game
    /// </summary>
    void SetupSimpleBodyCollider()
    {
        // Cek apakah sudah ada
        BoxCollider existing = GetComponent<BoxCollider>();
        if (existing == null) existing = gameObject.AddComponent<BoxCollider>();

        existing.center = bodyColliderCenter;
        existing.size = bodyColliderSize;
        Debug.Log("[S15Collider] Simple body collider dipasang.");
    }

    /// <summary>
    /// Collider detail - berdasarkan nama mesh di hierarki
    /// </summary>
    void SetupDetailedColliders()
    {
        // Iterasi semua child
        MeshFilter[] allMeshFilters = GetComponentsInChildren<MeshFilter>();

        foreach (MeshFilter mf in allMeshFilters)
        {
            string name = mf.gameObject.name.ToLower();

            // Tentukan tipe collider berdasarkan nama mesh
            ColliderType type = DetermineColliderType(name);

            switch (type)
            {
                case ColliderType.Body:
                    AddMeshCollider(mf.gameObject, convex: true, isTrigger: false);
                    break;

                case ColliderType.Glass:
                    // Kaca - gunakan mesh collider non-convex tapi set layer
                    AddMeshCollider(mf.gameObject, convex: false, isTrigger: false);
                    break;

                case ColliderType.Wheel:
                    // Roda ditangani WheelCollider, skip mesh collider
                    break;

                case ColliderType.Interior:
                    // Interior - hanya trigger untuk deteksi
                    AddMeshCollider(mf.gameObject, convex: true, isTrigger: true);
                    break;

                case ColliderType.Skip:
                    // Badge, sticker, detail kecil - skip
                    break;
            }
        }
    }

    ColliderType DetermineColliderType(string objName)
    {
        // Body utama
        if (objName.Contains("base_geo") || objName.Contains("body"))
            return ColliderType.Body;

        // Kaca
        if (objName.Contains("window") || objName.Contains("glass"))
            return ColliderType.Glass;

        // Wheel mesh - skip (WheelCollider yang handle)
        if (objName.Contains("3dwheel") || objName.Contains("polysurface1") ||
            objName.Contains("polysurface71") || objName.Contains("polysurface141") ||
            objName.Contains("polysurface214"))
            return ColliderType.Wheel;

        // Interior
        if (objName.Contains("interior") || objName.Contains("seat"))
            return ColliderType.Interior;

        // Detail kecil - skip untuk performa
        if (objName.Contains("badge") || objName.Contains("emblem") ||
            objName.Contains("grille") || objName.Contains("light") ||
            objName.Contains("emissive") || objName.Contains("alt_map") ||
            objName.Contains("textured"))
            return ColliderType.Skip;

        // Default - body
        return ColliderType.Body;
    }

    void AddMeshCollider(GameObject obj, bool convex, bool isTrigger)
    {
        MeshCollider mc = obj.GetComponent<MeshCollider>();
        if (mc == null) mc = obj.AddComponent<MeshCollider>();

        mc.convex = convex;
        mc.isTrigger = isTrigger;
    }

    void SetupWheelAreasAsNonColliding()
    {
        // Wheel wells - tandai sebagai no collide agar roda bisa bergerak
        string[] wheelNames = { "3DWheel Front L", "3DWheel Front R", "3DWheel Rear L", "3DWheel Rear R" };

        foreach (string wName in wheelNames)
        {
            Transform t = transform.Find(wName);
            if (t != null)
            {
                // Nonaktifkan semua collider di area roda
                Collider[] cols = t.GetComponentsInChildren<Collider>();
                foreach (Collider c in cols)
                {
                    c.enabled = false;
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        if (!showColliderGizmos) return;

        if (useSimpleBodyCollider)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(bodyColliderCenter, bodyColliderSize);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(bodyColliderCenter, bodyColliderSize);
        }
    }

    enum ColliderType { Body, Glass, Wheel, Interior, Skip }
}
