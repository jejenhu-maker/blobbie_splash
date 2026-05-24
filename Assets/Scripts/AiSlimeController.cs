using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BlobbieGrowth))]
public class AiSlimeController : MonoBehaviour
{
    [Header("Speed")]
    public float wanderSpeed = 2.5f;
    public float seekSpeed = 3.5f;
    public float fleeSpeed = 4.5f;

    [Header("Vision")]
    public float visionRadius = 7f;
    [Tooltip("Anything bigger than (myself.CurrentSize + threatMargin) is treated as a threat to flee from.")]
    public float threatMargin = 0.3f;

    [Header("Wander")]
    public float wanderRetargetMin = 2f;
    public float wanderRetargetMax = 5f;
    public Vector2 wanderAreaMin = new Vector2(-20f, -20f);
    public Vector2 wanderAreaMax = new Vector2(20f, 20f);

    [Header("Scan Cadence")]
    public float scanInterval = 0.2f;
    public LayerMask scanMask = ~0;

    Rigidbody rb;
    BlobbieGrowth growth;
    Vector3 wanderTarget;
    float nextRetargetTime;
    float nextScanTime;

    Transform threat;
    Transform prey;

    readonly Collider[] scanBuffer = new Collider[32];

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        growth = GetComponent<BlobbieGrowth>();
        rb.freezeRotation = true;
        PickNewWanderTarget();
    }

    void Update()
    {
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + scanInterval;
            Scan();
        }
    }

    void FixedUpdate()
    {
        if (growth.IsDead) return;

        Vector3 dir;
        float speed;

        if (threat != null)
        {
            dir = (transform.position - threat.position);
            dir.y = 0f;
            speed = fleeSpeed;
        }
        else if (prey != null)
        {
            dir = (prey.position - transform.position);
            dir.y = 0f;
            speed = seekSpeed;
        }
        else
        {
            dir = wanderTarget - transform.position;
            dir.y = 0f;
            speed = wanderSpeed;
            if (dir.sqrMagnitude < 0.5f || Time.time >= nextRetargetTime)
                PickNewWanderTarget();
        }

        if (dir.sqrMagnitude > 0.001f) dir.Normalize();

        var vel = rb.linearVelocity;
        vel.x = dir.x * speed;
        vel.z = dir.z * speed;
        rb.linearVelocity = vel;
    }

    void Scan()
    {
        threat = null;
        prey = null;
        float bestThreatScore = float.NegativeInfinity;
        float bestPreyScore = float.NegativeInfinity;

        int count = Physics.OverlapSphereNonAlloc(transform.position, visionRadius, scanBuffer, scanMask, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var col = scanBuffer[i];
            if (col == null) continue;

            var otherGrowth = col.GetComponentInParent<BlobbieGrowth>();
            if (otherGrowth != null && otherGrowth != growth)
            {
                float diff = otherGrowth.CurrentSize - growth.CurrentSize;
                float dist = Vector3.Distance(transform.position, otherGrowth.transform.position);
                if (diff > threatMargin)
                {
                    float score = diff - dist * 0.1f;
                    if (score > bestThreatScore)
                    {
                        bestThreatScore = score;
                        threat = otherGrowth.transform;
                    }
                }
                else if (diff < -threatMargin)
                {
                    float score = -dist;
                    if (score > bestPreyScore)
                    {
                        bestPreyScore = score;
                        prey = otherGrowth.transform;
                    }
                }
                continue;
            }

            var edible = col.GetComponent<EdibleObject>();
            if (edible != null && growth.CurrentSize >= edible.requiredSize)
            {
                float dist = Vector3.Distance(transform.position, edible.transform.position);
                float score = -dist;
                if (score > bestPreyScore && threat == null)
                {
                    bestPreyScore = score;
                    prey = edible.transform;
                }
            }
        }
    }

    void PickNewWanderTarget()
    {
        float x = Random.Range(wanderAreaMin.x, wanderAreaMax.x);
        float z = Random.Range(wanderAreaMin.y, wanderAreaMax.y);
        wanderTarget = new Vector3(x, transform.position.y, z);
        nextRetargetTime = Time.time + Random.Range(wanderRetargetMin, wanderRetargetMax);
    }
}
