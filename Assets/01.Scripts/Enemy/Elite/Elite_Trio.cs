using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public enum TrioId
{
    Guard,
    Raider,
    Berserker
}

public class Elite_Trio : EnemyController
{
    [Header("트리오 구성")]
    [SerializeField] private TrioId memberId;
    [SerializeField] private TrioId partnerAId;

    [Header("변경 될 페이즈")]
    [SerializeField] private EnemyPhaseData afterPartnerA;
    [SerializeField] private EnemyPhaseData afterPartnerB;
    [SerializeField] private EnemyPhaseData afterBoth;

    [Header("체력 표시")]
    [SerializeField] private CombatHealthView healthView;

    private const int maxPartnersCount = 2;

    private readonly List<Elite_Trio> partners = new(maxPartnersCount);

    private bool partnerADead;
    private bool partnerBDead;

    private EnemyPhaseData pendingPhase;
    private int pendingTransitions;

    private void Start()
    {
        BindHealthView(healthView);
    }

    public override void InitializeAllies(List<EnemyController> allies)
    {
        UnsubscribePartners();

        partnerADead = false;
        partnerBDead = false;
        pendingPhase = null;
        pendingTransitions = 0;

        if (allies == null)
            return;

        foreach (EnemyController enemy in allies)
        {
            if (enemy is not Elite_Trio partner)
                continue;

            if (partner == this || partner.memberId == memberId)
                continue;

            partners.Add(partner);
            partner.OnDeathCompleted += HandlePartnerDeath;
        }

        if (partners.Count != maxPartnersCount)
        {
            Utils.LogWarning<Elite_Trio>("트리오는 3명으로 구성되어야 함");
            UnsubscribePartners();
        }
    }

    private void HandlePartnerDeath(EnemyController enemy)
    {
        if (NowHp <= 0)
            return;

        if (enemy is not Elite_Trio partner)
            return;

        partner.OnDeathCompleted -= HandlePartnerDeath;

        if (partner.memberId == partnerAId)
        {
            if (partnerADead)
                return;

            partnerADead = true;
        }
        else
        {
            if (partnerBDead)
                return;

            partnerBDead = true;
        }

        if (partnerADead && partnerBDead)
            pendingPhase = afterBoth;
        else
            pendingPhase = partnerADead ? afterPartnerA : afterPartnerB;

        pendingTransitions++;

        RequestIntentRefresh();
    }

    public override bool TryGetIntents(int turnNumber, List<EnemyIntent> result)
    {
        if (result == null)
            return false;

        if (pendingTransitions > 0)
        {
            if (combat == null || !combat.TryChangePhase(pendingPhase, pendingTransitions))
            {
                result.Clear();
                Utils.LogWarning<Elite_Trio>("트리오 페이즈 설정 확인 필요");
                return false;
            }

            pendingPhase = null;
            pendingTransitions = 0;
        }

        return base.TryGetIntents(turnNumber, result);
    }

    private void UnsubscribePartners()
    {
        foreach (Elite_Trio partner in partners)
        {
            if (partner != null)
                partner.OnDeathCompleted -= HandlePartnerDeath;
        }

        partners.Clear();
    }

    protected override void OnDestroy()
    {
        UnsubscribePartners();
        base.OnDestroy();
    }
}
