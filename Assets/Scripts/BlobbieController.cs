using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BlobbieController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpForce = 7f;
    public float rotateSpeed = 12f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.25f;
    public LayerMask groundMask = ~0;

    [Header("Size Influence")]
    [Tooltip("Bigger Blobbie moves a bit slower. 0 = no effect.")]
    public float sizeSlowdown = 0.05f;
    [Tooltip("Bigger Blobbie jumps a bit lower. 0 = no effect.")]
    public float sizeJumpPenalty = 0.05f;

    Rigidbody rb;
    BlobbieGrowth growth;
    Transform cam;
    bool isGrounded;
    bool jumpQueued;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        growth = GetComponent<BlobbieGrowth>();
        rb.freezeRotation = true;
        if (Camera.main != null) cam = Camera.main.transform;
    }

    void Update()
    {
        if (groundCheck != null)
            isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);

        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame && isGrounded)
            jumpQueued = true;
    }

    void FixedUpdate()
    {
        float h = 0f, v = 0f;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
        }

        Vector3 input = new Vector3(h, 0f, v);
        if (input.sqrMagnitude > 1f) input.Normalize();

        // Camera-relative movement
        Vector3 dir = input;
        if (cam != null && input.sqrMagnitude > 0.01f)
        {
            Vector3 fwd = cam.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = cam.right; right.y = 0f; right.Normalize();
            dir = fwd * input.z + right * input.x;
        }

        float size = growth != null ? growth.CurrentSize : 1f;
        float speed = moveSpeed / (1f + sizeSlowdown * Mathf.Max(0f, size - 1f));

        Vector3 targetVel = dir * speed;
        Vector3 vel = rb.linearVelocity;
        vel.x = targetVel.x;
        vel.z = targetVel.z;
        rb.linearVelocity = vel;

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotateSpeed * Time.fixedDeltaTime);
        }

        if (jumpQueued)
        {
            jumpQueued = false;
            float jp = jumpForce / (1f + sizeJumpPenalty * Mathf.Max(0f, size - 1f));
            Vector3 jv = rb.linearVelocity;
            jv.y = jp;
            rb.linearVelocity = jv;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
