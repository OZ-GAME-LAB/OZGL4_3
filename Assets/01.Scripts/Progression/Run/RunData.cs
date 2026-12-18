using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OZGL.Progression
{
    public sealed class RunData
    {
        private readonly List<int> clearedNodeIds = new();
        private readonly Dictionary<string, int> items = new();

        public IReadOnlyList<RunPartyMember> PartyMembers { get; }
        public int CurrentStage { get; private set; } = 1;
        public int? CurrentNodeId { get; private set; }
        public IReadOnlyList<int> ClearedNodeIds { get; }
        public int Gold { get; private set; }
        public IReadOnlyDictionary<string, int> Items { get; }

        internal RunData(IReadOnlyList<CharacterData> party)
        {
            if (party == null || party.Count == 0)
                throw new ArgumentException("출전할 파티원이 필요합니다.", nameof(party));

            var members = new List<RunPartyMember>(party.Count);
            foreach (var character in party)
                members.Add(new RunPartyMember(character));

            PartyMembers = members.AsReadOnly();
            ClearedNodeIds = clearedNodeIds.AsReadOnly();
            Items = new ReadOnlyDictionary<string, int>(items);
        }

        public void EnterStage(int stage)
        {
            if (stage < 1)
                throw new ArgumentOutOfRangeException(nameof(stage));
            if (stage == CurrentStage)
                return;

            CurrentStage = stage;
            CurrentNodeId = null;
            clearedNodeIds.Clear();
        }

        public void EnterNode(int nodeId)
        {
            if (nodeId < 0)
                throw new ArgumentOutOfRangeException(nameof(nodeId));

            CurrentNodeId = nodeId;
        }

        public bool TryClearCurrentNode()
        {
            if (CurrentNodeId is not int id || clearedNodeIds.Contains(id))
                return false;

            clearedNodeIds.Add(id);
            return true;
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            Gold = checked(Gold + amount);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || amount > Gold)
                return false;

            Gold -= amount;
            return true;
        }

        public void AddItem(string itemId, int count = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                throw new ArgumentException("아이템 ID가 필요합니다.", nameof(itemId));
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            items.TryGetValue(itemId, out int owned);
            items[itemId] = checked(owned + count);
        }

        public bool TryRemoveItem(string itemId, int count = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || count <= 0 ||
                !items.TryGetValue(itemId, out int owned) || count > owned)
                return false;

            if (owned == count)
                items.Remove(itemId);
            else
                items[itemId] = owned - count;
            return true;
        }
    }
}
