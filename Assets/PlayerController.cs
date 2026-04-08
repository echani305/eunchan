using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("이동")]
    public float moveSpeed = 7f;
    public float jumpForce = 14f;

    [Header("대시")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.8f;

    [Header("공격")]
    public float attackCooldown = 0.35f;
    public float attackRange = 1.2f;
    public int attackDamage = 10;
    public LayerMask enemyLayer;
    public Transform attackPoint;

    [Header("지면 체크")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;

    // 내부 상태
    Rigidbody2D rb;
    Animator anim;
    HealthSystem health;
    SkullSystem skullSystem;

    bool isGrounded;
    bool isDashing;
    bool isAttacking;
    float dashCooldownTimer;
    float attackCooldownTimer;
    float dashTimer;
    int facingDir = 1; // 1=오른쪽, -1=왼쪽

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        health = GetComponent<HealthSystem>();
        skullSystem = GetComponent<SkullSystem>();
    }

    void Update()
    {
        if (health != null && health.IsDead) return;

        CheckGround();
        HandleMovement();
        HandleJump();
        HandleDash();
        HandleAttack();
        HandleSkullSwap();
        UpdateAnimator();

        // 쿨다운 감소
        if (dashCooldownTimer > 0) dashCooldownTimer -= Time.deltaTime;
        if (attackCooldownTimer > 0) attackCooldownTimer -= Time.deltaTime;
    }

    void CheckGround()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    void HandleMovement()
    {
        if (isDashing) return;

        float moveX = Input.GetAxisRaw("Horizontal");

        if (moveX != 0)
        {
            facingDir = (int)Mathf.Sign(moveX);
            transform.localScale = new Vector3(facingDir, 1, 1);
        }

        rb.linearVelocity = new Vector2(moveX * moveSpeed, rb.linearVelocity.y);
    }

    void HandleJump()
    {
        if (isDashing) return;

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            anim.SetTrigger("Jump");
        }
    }

    void HandleDash()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift) && !isDashing && dashCooldownTimer <= 0)
        {
            StartCoroutine(DashRoutine());
        }
    }

    IEnumerator DashRoutine()
    {
        isDashing = true;
        dashCooldownTimer = dashCooldown;
        anim.SetTrigger("Dash");

        float gravity = rb.gravityScale;
        rb.gravityScale = 0;
        rb.linearVelocity = new Vector2(facingDir * dashSpeed, 0);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = gravity;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        isDashing = false;
    }

    void HandleAttack()
    {
        if (Input.GetMouseButtonDown(0) && !isAttacking && attackCooldownTimer <= 0)
        {
            StartCoroutine(AttackRoutine());
        }
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        attackCooldownTimer = attackCooldown;
        anim.SetTrigger("Attack");

        // 현재 스컬에 따른 공격 데미지
        int dmg = attackDamage;
        if (skullSystem != null) dmg = skullSystem.GetAttackDamage();

        // 히트박스 검사
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);
        foreach (var hit in hits)
        {
            HealthSystem enemyHealth = hit.GetComponent<HealthSystem>();
            if (enemyHealth != null)
                enemyHealth.TakeDamage(dmg);

            // 스컬 특수 효과
            if (skullSystem != null)
                skullSystem.ApplySkullEffect(hit.gameObject);
        }

        yield return new WaitForSeconds(0.2f);
        isAttacking = false;
    }

    void HandleSkullSwap()
    {
        if (Input.GetKeyDown(KeyCode.E) && skullSystem != null)
        {
            skullSystem.SwapSkull();
        }
    }

    void UpdateAnimator()
    {
        anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        anim.SetBool("IsGrounded", isGrounded);
        anim.SetBool("IsDashing", isDashing);
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
