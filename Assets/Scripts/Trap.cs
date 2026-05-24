using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Trap : MonoBehaviour
{
    [Header("Damage")]
    [Tooltip("Size lost on contact (or per second if continuous).")]
    public float damage = 0.5f;

    [Tooltip("If true, damage is applied every second while inside.")]
    public bool continuous = false;

    [Header("Feedback")]
    public GameObject hitVfxPrefab;
    public AudioClip hitSfx;
    public float cooldown = 0.2f;

    float lastHitTime = -999f;

    void Awake()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    public void OnBlobbieEnter(BlobbieGrowth blobbie)
    {
        if (continuous) return;
        if (Time.time - lastHitTime < cooldown) return;
        lastHitTime = Time.time;
        ApplyDamage(blobbie, damage);
    }

    public void OnBlobbieStay(BlobbieGrowth blobbie)
    {
        if (!continuous) return;
        ApplyDamage(blobbie, damage * Time.deltaTime);
    }

    void ApplyDamage(BlobbieGrowth blobbie, float amount)
    {
        blobbie.Shrink(amount);
        if (hitVfxPrefab != null)
            Instantiate(hitVfxPrefab, blobbie.transform.position, Quaternion.identity);
        if (hitSfx != null)
            AudioSource.PlayClipAtPoint(hitSfx, blobbie.transform.position);
    }
}
