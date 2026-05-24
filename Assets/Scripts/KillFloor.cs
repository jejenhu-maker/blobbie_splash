using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KillFloor : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        var growth = other.GetComponentInParent<BlobbieGrowth>();
        if (growth == null) return;

        if (growth.GetComponent<BlobbieController>() != null)
        {
            GameManager.Instance?.Lose();
            return;
        }

        Destroy(growth.gameObject);
    }
}
