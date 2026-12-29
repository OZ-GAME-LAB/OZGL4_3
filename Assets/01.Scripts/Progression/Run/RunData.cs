using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace OZGL.Progression
{
    public sealed class RunData
    {
        private readonly List<int> clearedNodeIds = new();
        private readonly Dictionary<string, int> items = new();

        public IReadOnlyList<RunPartyMember> PartyMembers { get; }
        public int CurrentStage { get; private set; } = 1;
        public StageData Stage { get; private set; }
        public global::BattleResult? StageResult { get; private set; }
        public int? CurrentNodeId { get; private set; }
        public IReadOnlyList<int> ClearedNodeIds { get; }
        public int Gold { get; private set; }
        // 런에서 획득한 총 경험치. 캐릭터별 레벨과는 별도로 집계한다.
        public int Experience { get; private set; }
        public (int Gold, int Experience) LastBattleGains { get; private set; }
        public RewardData PendingReward { get; private set; }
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
            if (PendingReward != null)
                throw new InvalidOperationException("이전 전투의 보상을 먼저 선택하거나 건너뛰세요.");
            if (stage == CurrentStage)
                return;

            CurrentStage = stage;
            LastBattleGains = default;
            Stage = null;
            StageResult = null;
            CurrentNodeId = null;
            clearedNodeIds.Clear();
        }

        public void BeginStage(StageData stage)
        {
            if (stage == null)
                throw new ArgumentNullException(nameof(stage));
            if (stage.GetLaunchError() is string error)
                throw new ArgumentException(error, nameof(stage));

            EnterStage(stage.StageId);
            LastBattleGains = default;
            Stage = stage;
            StageResult = null;
            clearedNodeIds.Clear();
            CurrentNodeId = stage.StartNodeId;
            TryClearCurrentNode();
        }

        public bool CanEnterBattle(int nodeId)
        {
            if (Stage == null || StageResult.HasValue || PendingReward != null || CurrentNodeId is not int current ||
                !clearedNodeIds.Contains(current) || clearedNodeIds.Contains(nodeId))
                return false;

            var node = Stage.GetNode(nodeId);
            return node != null && node.IsBattle && node.Encounter != null &&
                   Stage.GetNode(current)?.NextNodeIds.Contains(nodeId) == true;
        }

        public bool TryEnterBattle(int nodeId)
        {
            if (!CanEnterBattle(nodeId))
                return false;

            LastBattleGains = default;
            CurrentNodeId = nodeId;
            return true;
        }

        public void FinishBattle(global::BattleResult result)
        {
            if (Stage == null || StageResult.HasValue || CurrentNodeId is not int id || clearedNodeIds.Contains(id))
                return;

            if (result == global::BattleResult.Defeat)
            {
                StageResult = result;
                return;
            }

            // 같은 전투 결과가 여러 번 전달되어도 최초 클리어에만 지급한다.
            if (result != global::BattleResult.Victory || !TryClearCurrentNode())
                return;

            var reward = Stage.GetReward(id);
            if (reward != null)
            {
                int gold = Math.Min(reward.Gold, int.MaxValue - Gold);
                int experience = Math.Min(reward.Experience, int.MaxValue - Experience);
                if (gold > 0)
                    AddGold(gold);
                Experience += experience;
                LastBattleGains = (gold, experience);
                if (reward.ItemIds.Count > 0)
                    PendingReward = reward;
            }

            if (Stage.GetNode(id).Type == NodeType.Boss)
                StageResult = result;
        }

        public bool TryClaimReward(string itemId)
        {
            if (PendingReward == null || !PendingReward.ItemIds.Contains(itemId))
                return false;

            AddItem(itemId);
            PendingReward = null;
            return true;
        }

        public bool TrySkipReward()
        {
            if (PendingReward == null)
                return false;

            PendingReward = null;
            return true;
        }

        public void EnterNode(int nodeId)
        {
            if (nodeId < 0)
                throw new ArgumentOutOfRangeException(nameof(nodeId));
            if (Stage != null)
            {
                if (!TryEnterBattle(nodeId))
                    throw new InvalidOperationException("현재 위치에서 진입할 수 없는 노드입니다.");
                return;
            }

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
