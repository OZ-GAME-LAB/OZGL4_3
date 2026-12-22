using UnityEngine;

namespace OZGL.Progression
{
    public static class RunManager
    {
        public static RunData Current { get; private set; }

        public static RunData StartRun(params CharacterData[] party)
        {
            Current = new RunData(party);
            return Current;
        }

        // 도메인 재로드가 꺼져 있어도 이전 플레이의 런을 이어받지 않는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void EndRun()
        {
            Current = null;
        }
    }
}
