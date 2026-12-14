using TMPro;
using UnityEngine;

namespace EnemyTesting
{
    public class TestPlayerController : MonoBehaviour, IDamageReceiver
    {
        public int Id { get; private set; }
        public int NowHp { get; private set; }
        public int MaxHp { get; private set; }
        public bool IsDead => NowHp <= 0;

        private CombatHealthView healthView;

        public void Initialize(int id, int maxHp, TMP_FontAsset font)
        {
            Id = id;
            MaxHp = Mathf.Max(1, maxHp);
            NowHp = MaxHp;
            healthView = GetComponent<CombatHealthView>();
            if (healthView == null)
                healthView = gameObject.AddComponent<CombatHealthView>();
            healthView.Initialize(font);
            healthView.ShowHealth(NowHp, MaxHp);
        }

        public void ApplyHit(int targetId, float damage)
        {
            if (targetId == Id)
                TakeDamage(damage);
        }

        public void TakeDamage(float damage)
        {
            if (IsDead || damage <= 0f)
                return;

            NowHp = Mathf.Max(0, NowHp - Mathf.RoundToInt(damage));
            healthView.ShowHealth(NowHp, MaxHp);
            if (IsDead)
                Destroy(gameObject);
        }

        public void ApplyBattleHealth(int nowHp, int maxHp)
        {
            MaxHp = Mathf.Max(1, maxHp);
            NowHp = Mathf.Clamp(nowHp, 0, MaxHp);

            healthView.ShowHealth(NowHp, MaxHp);

            if (IsDead)
                Destroy(gameObject);
        }
    }
}
