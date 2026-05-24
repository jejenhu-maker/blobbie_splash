using UnityEngine;
using UnityEngine.Events;

public class BlobbieGrowth : MonoBehaviour
{
    [Header("Size")]
    public float startSize = 1f;
    public float minSize = 0.5f;
    public float maxSize = 20f;

    [Header("Visual Scale Mapping")]
    [Tooltip("Local scale = baseScale * CurrentSize")]
    public float baseScale = 1f;

    [Header("Feedback")]
    public float scaleLerpSpeed = 8f;

    [Header("Ground Tracking")]
    [Tooltip("When scale grows, lift transform.position by half the scale delta so the sphere bottom stays at the same y. Prevents slimes sinking into the ground as they grow.")]
    public bool liftOnGrow = true;

    public float CurrentSize { get; private set; }
    public bool IsDead { get; private set; }

    public UnityEvent<float> OnSizeChanged;
    public UnityEvent OnDied;

    float targetScale;

    void Awake()
    {
        CurrentSize = startSize;
        targetScale = baseScale * CurrentSize;
        transform.localScale = Vector3.one * targetScale;
    }

    void Start()
    {
        OnSizeChanged?.Invoke(CurrentSize);
    }

    void Update()
    {
        float current = transform.localScale.x;
        float next = Mathf.Lerp(current, targetScale, Time.deltaTime * scaleLerpSpeed);
        float delta = next - current;
        if (Mathf.Abs(delta) < 1e-5f) return;

        transform.localScale = Vector3.one * next;
        if (liftOnGrow)
            transform.position += Vector3.up * (delta * 0.5f);
    }

    public bool TryEat(EdibleObject obj)
    {
        if (IsDead || obj == null) return false;
        if (CurrentSize < obj.requiredSize) return false;

        Grow(obj.growthValue);
        return true;
    }

    public void Grow(float amount)
    {
        if (IsDead) return;
        SetSize(CurrentSize + amount);
    }

    public void Shrink(float amount)
    {
        if (IsDead) return;
        SetSize(CurrentSize - amount);
        if (CurrentSize <= minSize)
        {
            CurrentSize = minSize;
            IsDead = true;
            OnDied?.Invoke();
        }
    }

    public void ResetToStart()
    {
        IsDead = false;
        CurrentSize = startSize;
        targetScale = baseScale * CurrentSize;
        transform.localScale = Vector3.one * targetScale;
        OnSizeChanged?.Invoke(CurrentSize);
    }

    void SetSize(float newSize)
    {
        CurrentSize = Mathf.Clamp(newSize, minSize, maxSize);
        targetScale = baseScale * CurrentSize;
        OnSizeChanged?.Invoke(CurrentSize);
    }
}
