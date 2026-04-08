using UnityEngine;
using UnityEngine.Events;

public class HealthSystem : MonoBehaviour
{
    [Header("체력")]
    public int maxHp = 100;
    public int currentHp;

    [Header("무적시간 (피격 후)")]
    public float invincibleDuration = 0.5f;
    float invincibleTimer;

    public bool IsDead => currentHp <= 0;

    // 외부에서 구독 가능한 이벤트
    public UnityEvent<int, int> OnHpChanged;   // (currentHp, maxHp)
    public UnityEvent OnDeath;
    public UnityEvent OnDamaged;

    void Awake()
    {
        currentHp = maxHp;
    }

    void Update()
    {
        if (invincibleTimer > 0) invincibleTimer -= Time.deltaTime;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || invincibleTimer > 0) return;

        currentHp = Mathf.Max(0, currentHp - damage);
        invincibleTimer = invincibleDuration;

        OnHpChanged?.Invoke(currentHp, maxHp);
        OnDamaged?.Invoke();

        if (IsDead)
            Die();
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        OnHpChanged?.Invoke(currentHp, maxHp);
    }

    void Die()
    {
        OnDeath?.Invoke();

        // 플레이어면 GameManager에 통보
        if (CompareTag("Player"))
        {
            GameManager.Instance?.OnPlayerDead();
        }
        else
        {
            // 적이면 점수 추가 후 비활성화
            GameManager.Instance?.AddScore(50);
            gameObject.SetActive(false);
        }
    }
}
