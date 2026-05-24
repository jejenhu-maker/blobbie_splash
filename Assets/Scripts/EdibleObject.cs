using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EdibleObject : MonoBehaviour
{
    [Header("Eat Rules")]
    [Tooltip("Blobbie must be at least this size to swallow this object.")]
    public float requiredSize = 1f;

    [Tooltip("How much Blobbie grows after eating this.")]
    public float growthValue = 0.2f;

    [Header("Behavior")]
    [Tooltip("If true (used for static food), Awake forces this collider to be a trigger.")]
    public bool autoSetTrigger = true;

    [Tooltip("If true, getting eaten triggers GameManager.Lose() instead of destroying this object. Used for the player slime.")]
    public bool isPlayerSlime = false;

    [Tooltip("Optional. If set, requiredSize and growthValue track this slime's current size each frame. Use this for AI slimes so they get harder to eat as they grow.")]
    public BlobbieGrowth growthSource;

    [Tooltip("Buffer added to growthSource.CurrentSize when computing requiredSize.")]
    public float dynamicSizeBuffer = 0.3f;

    [Tooltip("Fraction of growthSource.CurrentSize given as growthValue when eaten.")]
    public float dynamicGrowthRatio = 0.5f;

    [Header("Feedback")]
    public GameObject eatVfxPrefab;
    public AudioClip eatSfx;

    [Header("Hint Glow")]
    [Tooltip("Optional renderer that highlights when Blobbie is big enough to eat it.")]
    public Renderer hintRenderer;
    public Color hintColor = new Color(1f, 1f, 0.6f, 1f);

    Color originalEmission;
    Material hintMatInstance;
    bool hintInitialized;

    void Awake()
    {
        if (autoSetTrigger)
        {
            var col = GetComponent<Collider>();
            col.isTrigger = true;
        }
    }

    void Update()
    {
        if (growthSource != null)
        {
            requiredSize = growthSource.CurrentSize + dynamicSizeBuffer;
            growthValue = growthSource.CurrentSize * dynamicGrowthRatio;
        }
    }

    public void OnEaten(BlobbieGrowth eater)
    {
        if (eatVfxPrefab != null)
            Instantiate(eatVfxPrefab, transform.position, Quaternion.identity);
        if (eatSfx != null)
            AudioSource.PlayClipAtPoint(eatSfx, transform.position);

        if (isPlayerSlime)
        {
            GameManager.Instance?.Lose();
            return;
        }
        Destroy(gameObject);
    }

    public void SetHint(bool canBeEaten)
    {
        if (hintRenderer == null) return;
        if (!hintInitialized)
        {
            hintMatInstance = hintRenderer.material;
            originalEmission = hintMatInstance.HasProperty("_EmissionColor")
                ? hintMatInstance.GetColor("_EmissionColor")
                : Color.black;
            hintInitialized = true;
        }
        if (!hintMatInstance.HasProperty("_EmissionColor")) return;

        if (canBeEaten)
        {
            hintMatInstance.EnableKeyword("_EMISSION");
            hintMatInstance.SetColor("_EmissionColor", hintColor);
        }
        else
        {
            hintMatInstance.SetColor("_EmissionColor", originalEmission);
        }
    }
}
