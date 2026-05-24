using System.Collections.Generic;
using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    [System.Serializable]
    public class FoodTemplate
    {
        public string templateName = "Candy";
        public Color color = Color.white;
        public float scale = 0.5f;
        public float requiredSize = 1f;
        public float growthValue = 0.25f;
        [Tooltip("Relative spawn probability among the templates in this spawner.")]
        public float weight = 1f;
    }

    [Header("Area")]
    [Tooltip("Spawns happen at random points inside (areaMin.x, y, areaMin.y) → (areaMax.x, y, areaMax.y).")]
    public Vector2 areaMin = new Vector2(-20f, -20f);
    public Vector2 areaMax = new Vector2(20f, 20f);
    public float spawnY = 0.3f;

    [Header("Cap")]
    [Tooltip("How many food items the spawner tries to keep alive in the world.")]
    public int targetCount = 25;

    [Tooltip("Seconds between spawn checks. Lower = more responsive but more overhead.")]
    public float spawnInterval = 0.5f;

    public List<FoodTemplate> templates = new List<FoodTemplate>();

    readonly List<EdibleObject> alive = new List<EdibleObject>();
    float nextCheckTime;
    float totalWeight;

    void Awake()
    {
        RecomputeWeights();
    }

    void Start()
    {
        for (int i = 0; i < targetCount; i++)
            SpawnOne();
    }

    void Update()
    {
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + spawnInterval;

        alive.RemoveAll(e => e == null);
        while (alive.Count < targetCount)
            SpawnOne();
    }

    public void ClearAndReseed()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
            if (alive[i] != null) Destroy(alive[i].gameObject);
        alive.Clear();
        for (int i = 0; i < targetCount; i++) SpawnOne();
    }

    void RecomputeWeights()
    {
        totalWeight = 0f;
        foreach (var t in templates) totalWeight += Mathf.Max(0f, t.weight);
    }

    FoodTemplate PickTemplate()
    {
        if (templates.Count == 0) return null;
        if (totalWeight <= 0f) RecomputeWeights();
        float roll = Random.value * totalWeight;
        float acc = 0f;
        foreach (var t in templates)
        {
            acc += Mathf.Max(0f, t.weight);
            if (roll <= acc) return t;
        }
        return templates[templates.Count - 1];
    }

    void SpawnOne()
    {
        var tpl = PickTemplate();
        if (tpl == null) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = tpl.templateName;
        go.transform.SetParent(transform, true);
        float x = Random.Range(areaMin.x, areaMax.x);
        float z = Random.Range(areaMin.y, areaMax.y);
        go.transform.position = new Vector3(x, spawnY, z);
        go.transform.localScale = Vector3.one * tpl.scale;

        var renderer = go.GetComponent<MeshRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tpl.color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tpl.color);
        renderer.sharedMaterial = mat;

        var col = go.GetComponent<Collider>();
        col.isTrigger = true;

        var edible = go.AddComponent<EdibleObject>();
        edible.requiredSize = tpl.requiredSize;
        edible.growthValue = tpl.growthValue;
        edible.hintRenderer = renderer;

        alive.Add(edible);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.2f);
        var center = new Vector3((areaMin.x + areaMax.x) * 0.5f, spawnY, (areaMin.y + areaMax.y) * 0.5f);
        var size = new Vector3(areaMax.x - areaMin.x, 0.1f, areaMax.y - areaMin.y);
        Gizmos.DrawCube(center, size);
    }
}
