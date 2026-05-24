using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FinishZone : MonoBehaviour
{
    [Tooltip("Blobbie must reach this size before entering to win.")]
    public float requiredSize = 5f;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    public void OnBlobbieEnter(BlobbieGrowth blobbie)
    {
        if (blobbie.IsDead) return;
        var gm = GameManager.Instance;
        if (gm == null) return;
        float goal = gm.GoalSize > 0f ? gm.GoalSize : requiredSize;
        if (blobbie.CurrentSize < goal) return;
        gm.WinLevel();
    }
}
