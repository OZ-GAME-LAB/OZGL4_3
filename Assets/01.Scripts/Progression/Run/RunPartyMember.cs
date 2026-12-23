using System;

namespace OZGL.Progression
{
    // 캐릭터 에셋은 공유하고, 남은 체력은 파티원별로 보관한다.
    public sealed class RunPartyMember
    {
        public CharacterData Data { get; }
        public string DisplayName { get; internal set; }
        public int CurrentHp { get; private set; }

        internal RunPartyMember(CharacterData data)
        {
            if (data == null || data.maxHp <= 0)
                throw new ArgumentException("파티원에게 유효한 캐릭터와 최대 HP가 필요합니다.", nameof(data));

            Data = data;
            DisplayName = data.characterName;
            CurrentHp = data.maxHp;
        }

        public void SetCurrentHp(int hp)
        {
            CurrentHp = Math.Clamp(hp, 0, Data.maxHp);
        }
    }
}
