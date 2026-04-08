using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthSystem))]
public class EnemyController : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, Attack, Hurt, Dead }

    [Header("이동")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float patrolDistance = 4f;  // 시작지점 기준 순찰 범위

    [Header("감지")]
    public float detectRange = 6f;
    public float attackRange = 1.2f;

    [Header("공격")]
    public int attackDamage = 8;
    public float attackCooldown = 1.2f;
    public Transform attackPoint;
    public LayerMask playerLayer;

    [Header("패트롤 방향 전환")]
    public Transform wallCheck;
    public Transform ledgeCheck;
    public float checkRadius = 0.2f;
    public LayerMask groundLayer;

    Rigidbody2D rb;
    Animator anim;
    HealthSystem health;
    Transform player;

    EnemyState state = EnemyState.Patrol;
    int facingDir = 1;
    Vector3 startPos;
    float attackCooldownTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        health = GetComponent<HealthSystem>();

        health.OnDamaged.AddListener(OnHurt);
        health.OnDeath.AddListener(OnDead);
    }

    void Start()
    {
        startPos = transform.position;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj) player = playerObj.transform;
    }

    void Update()
    {
        if (state == EnemyState.Dead) return;
        if (attackCooldownTimer > 0) attackCooldownTimer -= Time.deltaTime;

        float distToPlayer = player != null ? Vector2.Distance(transform.position, player.position) : float.MaxValue;

        switch (state)
        {
            case EnemyState.Patrol:
                Patrol();
                if (distToPlayer <= detectRange)
                    state = EnemyState.Chase;
                break;

            case EnemyState.Chase:
                Chase();
                if (distToPlayer <= attackRange && attackCooldownTimer <= 0)
                    StartCoroutine(AttackRoutine());
                else if (distToPlayer > detectRange * 1.5f)
                    state = EnemyState.Patrol;
                break;

            case EnemyState.Attack:
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                break;

            case EnemyState.Hurt:
                // 애니메이션이 끝나면 Chase로 전환 (Animator에서 처리)
                break;
        }

        UpdateAnimator();
    }

    void Patrol()
    {
        bool hitWall = wallCheck != null && Physics2D.OverlapCircle(wallCheck.position, checkRadius, groundLayer);
        bool noLedge = ledgeCheck != null && !Physics2D.OverlapCircle(ledgeCheck.position, checkRadius, groundLayer);
        bool outOfRange = Mathf.Abs(transform.position.x - startPos.x) >= patrolDistance;

        if (hitWall || noLedge || outOfRange)
            Flip();

        rb.linearVelocity = new Vector2(facingDir * patrolSpeed, rb.linearVelocity.y);
    }

    void Chase()
    {
        if (player == null) return;

        int dir = player.position.x > transform.position.x ? 1 : -1;
        if (dir != facingDir) Flip();

        rb.linearVelocity = new Vector2(facingDir * chaseSpeed, rb.linearVelocity.y);
    }

    IEnumerator AttackRoutine()
    {
        state = EnemyState.Attack;
        attackCooldownTimer = attackCooldown;
        rb.linearVelocity = Vector2.zero;

        if (anim) anim.SetTrigger("Attack");

        yield return new WaitForSeconds(0.3f); // 공격 선딜

        // 히트박스 검사
        if (attackPoint != null)
        {
            Collider2D hit = Physics2D.OverlapCircle(attackPoint.position, attackRange, playerLayer);
            if (hit != null)
            {
                HealthSystem ph = hit.GetComponent<HealthSystem>();
                ph?.TakeDamage(attackDamage);
            }
        }

        yield return new WaitForSeconds(0.4f); // 공격 후딜
        state = EnemyState.Chase;
    }

    void OnHurt()
    {
        if (state == EnemyState.Dead) return;
        state = EnemyState.Hurt;
        if (anim) anim.SetTrigger("Hurt");
        // 짧은 딜레이 후 Chase로 복귀
        StartCoroutine(RecoverFromHurt());
    }

    IEnumerator RecoverFromHurt()
    {
        yield return new WaitForSeconds(0.3f);
        if (state == EnemyState.Hurt) state = EnemyState.Chase;
    }

    void OnDead()
    {
        state = EnemyState.Dead;
        rb.linearVelocity = Vector2.zero;
        rb.isKinematic = true;
        if (anim) anim.SetTrigger("Die");
    }

    void Flip()
    {
        facingDir *= -1;
        transform.localScale = new Vector3(facingDir, 1, 1);
    }

    void UpdateAnimator()
    {
        if (anim == null) return;
        anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
