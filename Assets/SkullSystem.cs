using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 스컬의 핵심 메카닉: 다양한 스컬(해골)을 교체하며 능력이 바뀐다.
/// </summary>
public class SkullSystem : MonoBehaviour
{
    [System.Serializable]
    public class SkullData
    {
        public string skullName;
        public SkullType type;
        public int attackDamage = 10;
        public float moveSpeedBonus = 0f;  // 추가 이동속도
        public Color skullColor = Color.white;
        [TextArea] public string description;
    }

    public enum SkullType
    {
        Basic,      // 기본 스컬: 균형잡힌 능력
        Fire,       // 화염 스컬: 불 데미지 추가
        Lightning,  // 번개 스컬: 빠른 속도 + 약한 공격
        Shadow,     // 그림자 스컬: 강력한 공격 + 느림
    }

    [Header("스컬 목록")]
    public List<SkullData> skulls = new List<SkullData>();
    public int currentSkullIndex = 0;

    [Header("번개 스컬 - 연쇄 번개")]
    public float lightningRadius = 3f;
    public LayerMask enemyLayer;

    [Header("화염 스컬 - 도트 데미지")]
    public int fireDotDamage = 3;
    public float fireDotDuration = 3f;

    SpriteRenderer spriteRenderer;
    PlayerController playerController;

    public SkullData CurrentSkull => skulls.Count > 0 ? skulls[currentSkullIndex] : null;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerController = GetComponent<PlayerController>();

        // 기본 스컬 목록 초기화 (인스펙터에서 설정하지 않은 경우)
        if (skulls.Count == 0)
        {
            skulls.Add(new SkullData
            {
                skullName = "기본 스컬",
                type = SkullType.Basic,
                attackDamage = 10,
                moveSpeedBonus = 0f,
                skullColor = new Color(0.9f, 0.9f, 0.9f),
                description = "균형잡힌 능력을 가진 기본 스컬"
            });
            skulls.Add(new SkullData
            {
                skullName = "화염 스컬",
                type = SkullType.Fire,
                attackDamage = 8,
                moveSpeedBonus = 0f,
                skullColor = new Color(1f, 0.4f, 0.1f),
                description = "공격 시 적에게 화염 도트 데미지를 입힌다"
            });
            skulls.Add(new SkullData
            {
                skullName = "번개 스컬",
                type = SkullType.Lightning,
                attackDamage = 7,
                moveSpeedBonus = 3f,
                skullColor = new Color(0.4f, 0.8f, 1f),
                description = "이동속도가 증가하고 공격이 주변 적에게 튄다"
            });
            skulls.Add(new SkullData
            {
                skullName = "그림자 스컬",
                type = SkullType.Shadow,
                attackDamage = 18,
                moveSpeedBonus = -1.5f,
                skullColor = new Color(0.3f, 0.1f, 0.5f),
                description = "강력하지만 이동속도가 느려진다"
            });
        }

        ApplySkullStats();
    }

    public void SwapSkull()
    {
        currentSkullIndex = (currentSkullIndex + 1) % skulls.Count;
        ApplySkullStats();

        // UI 알림
        GameManager.Instance?.ShowSkullNotification(CurrentSkull.skullName);

        Debug.Log($"[스컬] {CurrentSkull.skullName} 장착! {CurrentSkull.description}");
    }

    void ApplySkullStats()
    {
        if (CurrentSkull == null) return;

        // 색상 변경
        if (spriteRenderer != null)
            spriteRenderer.color = CurrentSkull.skullColor;

        // 이동속도 적용
        if (playerController != null)
            playerController.moveSpeed = 7f + CurrentSkull.moveSpeedBonus;
    }

    public int GetAttackDamage()
    {
        return CurrentSkull?.attackDamage ?? 10;
    }

    /// <summary>
    /// 현재 스컬에 따른 특수 효과 적용 (공격 히트 시 호출)
    /// </summary>
    public void ApplySkullEffect(GameObject target)
    {
        if (CurrentSkull == null) return;

        switch (CurrentSkull.type)
        {
            case SkullType.Fire:
                FireEffect(target);
                break;
            case SkullType.Lightning:
                LightningEffect(target);
                break;
            case SkullType.Shadow:
                ShadowEffect(target);
                break;
        }
    }

    void FireEffect(GameObject target)
    {
        // 도트 데미지 코루틴 시작
        HealthSystem hs = target.GetComponent<HealthSystem>();
        if (hs != null)
            StartCoroutine(ApplyFireDot(hs));
    }

    IEnumerator ApplyFireDot(HealthSystem target)
    {
        float elapsed = 0f;
        float tick = 0.5f;
        float nextTick = tick;

        while (elapsed < fireDotDuration && target != null && !target.IsDead)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= nextTick)
            {
                target.TakeDamage(fireDotDamage);
                nextTick += tick;
            }
            yield return null;
        }
    }

    void LightningEffect(GameObject primaryTarget)
    {
        // 주변 적에게 연쇄 번개
        Collider2D[] nearbyEnemies = Physics2D.OverlapCircleAll(
            primaryTarget.transform.position, lightningRadius, enemyLayer);

        foreach (var enemy in nearbyEnemies)
        {
            if (enemy.gameObject == primaryTarget) continue;
            HealthSystem hs = enemy.GetComponent<HealthSystem>();
            hs?.TakeDamage(GetAttackDamage() / 2); // 연쇄 데미지는 절반
        }
    }

    void ShadowEffect(GameObject target)
    {
        // 그림자 스컬: 넉백 + 기절 효과
        Rigidbody2D rb = target.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            Vector2 knockbackDir = (target.transform.position - transform.position).normalized;
            rb.AddForce(knockbackDir * 8f, ForceMode2D.Impulse);
        }
    }
}
