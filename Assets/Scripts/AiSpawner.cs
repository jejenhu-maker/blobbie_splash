using System.Collections.Generic;
using UnityEngine;

public class AiSpawner : MonoBehaviour
{
    [Header("Population")]
    public int targetCount = 4;
    public float spawnInterval = 2f;

    [Header("Spawn Range")]
    public Vector2 areaMin = new Vector2(-15f, -15f);
    public Vector2 areaMax = new Vector2(15f, 15f);
    public Vector2 wanderAreaMin = new Vector2(-22f, -22f);
    public Vector2 wanderAreaMax = new Vector2(22f, 22f);

    [Header("Size Range")]
    [Tooltip("Random starting size for newly spawned AI slimes.")]
    public float minStartSize = 0.8f;
    public float maxStartSize = 1.8f;

    [Header("Look")]
    public Color[] paletteColors = new[]
    {
        new Color(1f, 0.5f, 0.3f),
        new Color(0.5f, 1f, 0.5f),
        new Color(0.9f, 0.4f, 0.9f),
        new Color(1f, 0.85f, 0.2f),
        new Color(0.4f, 0.7f, 1f),
    };

    readonly List<GameObject> alive = new List<GameObject>();
    float nextCheckTime;

    void Start()
    {
        for (int i = 0; i < targetCount; i++) Spawn();
    }

    void Update()
    {
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + spawnInterval;

        alive.RemoveAll(g => g == null);
        if (alive.Count < targetCount) Spawn();
    }

    public void ClearAndReseed()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
            if (alive[i] != null) Destroy(alive[i]);
        alive.Clear();
        for (int i = 0; i < targetCount; i++) Spawn();
    }

    void Spawn()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "AiSlime";
        go.transform.SetParent(transform, true);
        float x = Random.Range(areaMin.x, areaMax.x);
        float z = Random.Range(areaMin.y, areaMax.y);
        float size = Random.Range(minStartSize, maxStartSize);
        // Spawn safely above ground; physics drops them. Avoids initial collider penetration.
        go.transform.position = new Vector3(x, size * 0.5f + 1.0f, z);

        var color = paletteColors.Length > 0 ? paletteColors[Random.Range(0, paletteColors.Length)] : Color.white;
        var renderer = go.GetComponent<MeshRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        renderer.sharedMaterial = mat;

        var solid = go.GetComponent<SphereCollider>();
        solid.isTrigger = false;

        var rb = go.AddComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        var eatTrigger = go.AddComponent<SphereCollider>();
        eatTrigger.isTrigger = true;
        eatTrigger.radius = 0.6f;

        var growth = go.AddComponent<BlobbieGrowth>();
        growth.startSize = size;

        var eater = go.AddComponent<BlobbieEater>();
        eater.hintRadius = 6f;

        var edible = go.AddComponent<EdibleObject>();
        edible.autoSetTrigger = false;
        edible.growthSource = growth;
        edible.dynamicSizeBuffer = 0.3f;
        edible.dynamicGrowthRatio = 0.5f;
        edible.hintRenderer = renderer;

        var ai = go.AddComponent<AiSlimeController>();
        ai.wanderAreaMin = wanderAreaMin;
        ai.wanderAreaMax = wanderAreaMax;

        alive.Add(go);
    }
}
