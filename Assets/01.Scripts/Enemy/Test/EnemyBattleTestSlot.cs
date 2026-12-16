using UnityEngine;

namespace EnemyTesting
{
    public class EnemyBattleTestSlot : MonoBehaviour, IDiceDropTarget
    {
        [SerializeField] private int slotId;

        public int GetSlotId()
        {
            return slotId;
        }
    }
}
