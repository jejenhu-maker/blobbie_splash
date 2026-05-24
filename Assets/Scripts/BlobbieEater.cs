using UnityEngine;

[RequireComponent(typeof(BlobbieGrowth))]
public class BlobbieEater : MonoBehaviour
{
    [Header("Hint Detection")]
    public float hintRadius = 4f;
    public LayerMask edibleLayer = ~0;
    public float hintRefreshInterval = 0.2f;

    BlobbieGrowth growth;
    float nextHintTime;
    readonly Collider[] hintBuffer = new Collider[32];

    void Awake()
    {
        growth = GetComponent<BlobbieGrowth>();
    }

    void Update()
    {
        if (Time.time >= nextHintTime)
        {
            nextHintTime = Time.time + hintRefreshInterval;
            UpdateHints();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        var edible = other.GetComponent<EdibleObject>();
        if (edible != null)
        {
            if (growth.TryEat(edible))
                edible.OnEaten(growth);
            return;
        }

        var trap = other.GetComponent<Trap>();
        if (trap != null)
            trap.OnBlobbieEnter(growth);

        var finish = other.GetComponent<FinishZone>();
        if (finish != null)
            finish.OnBlobbieEnter(growth);
    }

    void OnTriggerStay(Collider other)
    {
        var trap = other.GetComponent<Trap>();
        if (trap != null && trap.continuous)
            trap.OnBlobbieStay(growth);
    }

    void UpdateHints()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, hintRadius, hintBuffer, edibleLayer, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var edible = hintBuffer[i].GetComponent<EdibleObject>();
            if (edible == null) continue;
            edible.SetHint(growth.CurrentSize >= edible.requiredSize);
        }
    }
}
