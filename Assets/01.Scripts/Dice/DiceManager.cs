using System;
using System.Collections.Generic;
using UnityEngine;

public class DiceManager : MonoBehaviour
{

    private Dictionary<int, Dice> _activeDice = new Dictionary<int, Dice>();
    private int _nextDiceId = 1;

    // 현재 선택중인 주사위 ID
    private int _selectedDiceId = -1;
    public event Action<IReadOnlyList<Dice>> OnDiceRolled;

    public event Action OnDiceCleared;

    public event Action<int> OnDiceConsumed;

    public event Action<int, int> OnDiceFaceChanged;
    // 첫번째 int : 바뀔 주사위
    // 두번째 int : 어떤 숫자로 바꿀것인지

    public event Action<Dice> OnDiceAdded;

    // 선택된 주사위가 바뀌었을때 UI에 알림(-1일 경우 선택 해제)
    public event Action<int> OnDiceSelectionChanged;

    public IReadOnlyList<Dice> RollDice(int count)
    {
        // 이전 턴 남은 주사위 먼저 정리
        ClearDice();

        // 이번에 새로 굴린 주사위들을 담을 리스트 준비
        List<Dice> rolledList = new List<Dice>();

        // 0 이하가 들어오면 생성하지 않고 빈 리스트 반환 (에러 방어)
        if (count <= 0)
        {
            return rolledList;
        }

        // count번 반복하면서 새 주사위 생성
        for (int i = 0; i < count; i++)
        {
            int id = _nextDiceId;
            _nextDiceId++;

            // Dice 생성자 안에서 1~6 눈금이 자동으로 굴려짐
            Dice newDice = new Dice(id);

            // 내부 관리용 딕셔너리 + 반환용 리스트에 각각 등록
            _activeDice.Add(id, newDice);
            rolledList.Add(newDice);
        }

        if (OnDiceRolled != null)
        {
            OnDiceRolled.Invoke(rolledList);
        }

        return rolledList;
    }

    // DiceData 목록(특수 주사위 풀)을 기반으로 주사위들을 생성하고 굴린 뒤 목록 반환
    public IReadOnlyList<Dice> RollDice(IReadOnlyList<DiceData> dicePool)
    {
        // 이전 턴 남은 주사위 먼저 정리
        ClearDice();

        // 이번에 새로 굴린 주사위들을 담을 리스트 준비
        List<Dice> rolledList = new List<Dice>();

        // 목록이 비어 있으면 생성하지 않고 빈 리스트 반환 (에러 방어)
        if (dicePool == null || dicePool.Count == 0)
        {
            return rolledList;
        }

        // 전달받은 DiceData 순서대로 특수 주사위 생성 (항목이 null이면 기본 1~6 주사위로 폴백)
        for (int i = 0; i < dicePool.Count; i++)
        {
            int id = _nextDiceId;
            _nextDiceId++;

            DiceData data = dicePool[i];
            Dice newDice = new Dice(id, data);

            _activeDice.Add(id, newDice);
            rolledList.Add(newDice);
        }

        if (OnDiceRolled != null)
        {
            OnDiceRolled.Invoke(rolledList);
        }

        return rolledList;
    }

    public void ClearDice()
    {
        // 보관중인 주사위 없으면 바로 종료
        if (_activeDice.Count == 0)
        {
            return;
        }


        // 보관 중인 모든 주사위 제거
        _activeDice.Clear();
        ClearSelection();

        if (OnDiceCleared != null)
        {
            OnDiceCleared.Invoke();
        }
    }


    // 해당 ID의 주사위가 현재 사용 가능한 상태인지 조회

    public bool TryGetDice(int diceId, out Dice dice)
    {
        // 딕셔너리 검색
        Dice foundDice;
        bool exists = _activeDice.TryGetValue(diceId, out foundDice);

        if (!exists || foundDice.IsConsumed())
        {
            dice = null;
            return false;
        }

        dice = foundDice;
        return true;
    }


    // 스킬 발동에 사용한 주사위 1개를 소모 처리하고 목록에서 제거
    public void ConsumeDice(int diceId)
    {
        // 딕셔너리에서 해당 ID의 주사위 찾기
        Dice targetDice;
        bool exists = _activeDice.TryGetValue(diceId, out targetDice);

        // 이미 없거나 잘못된 ID면 에러 없이 무시 (중복 소모 방어)
        if (!exists)
        {
            return;
        }

        // 소모 상태로 표시하고 활성 목록에서 제거
        targetDice.MarkConsumed();
        _activeDice.Remove(diceId);

        if (_selectedDiceId == diceId)
        {
            ClearSelection();
        }

        if (OnDiceConsumed != null)
        {
            OnDiceConsumed.Invoke(diceId);
        }
    }

    public bool ModifyDiceFace(int diceId, int delta)
    {
        Dice targetDice;
        if (!TryGetDice(diceId, out targetDice))
        {
            return false;
        }

        int prevFace = targetDice.GetFace();
        int newFace = targetDice.ModifyFace(delta);

        // 이미 최소(1) 또는 최대(6)라서 눈금이 안 바뀌었으면 실패 반환
        if (newFace == prevFace)
        {
            return false;
        }

        if (OnDiceFaceChanged != null)
        {
            OnDiceFaceChanged.Invoke(diceId, newFace);
        }

        return true;
    }

    public bool RerollDice(int diceId)
    {
        // 사용 가능한 주사위인지 확인
        Dice targetDice;
        if (!TryGetDice(diceId, out targetDice))
        {
            return false;
        }

        // Dice.cs의 기존 Roll()을 재사용해 _faces 중 무작위 눈금 다시 뽑기
        int newFace = targetDice.Roll();


        if (OnDiceFaceChanged != null)
        {
            OnDiceFaceChanged.Invoke(diceId, newFace);
        }

        return true;
    }

    // 현재 사용 가능한 모든 주사위 목록을 복사본으로 반환
    public IReadOnlyList<Dice> GetActiveDice()
    {
        List<Dice> result = new List<Dice>();

        foreach (Dice dice in _activeDice.Values)
        {
            if (dice != null && !dice.IsConsumed())
            {
                result.Add(dice);
            }
        }

        return result;
    }

    // 기존 주사위를 유지한 채 턴 도중 주사위 1개를 새로 생성해 추가 (data가 null이면 기본 1~6 주사위)
    public Dice AddDice(DiceData data = null)
    {
        int id = _nextDiceId;
        _nextDiceId++;

        Dice newDice = new Dice(id, data);
        _activeDice.Add(id, newDice);

        if (OnDiceAdded != null)
        {
            OnDiceAdded.Invoke(newDice);
        }

        return newDice;
    }

    // 현재 선택된 주사위 ID 반환 (-1이면 선택 없음)
    public int GetSelectedDiceId()
    {
        return _selectedDiceId;
    }

    // 주사위 선택 (이미 선택된 주사위를 다시 클릭하면 토글 해제)
    public void SelectDice(int diceId)
    {
        if (_selectedDiceId == diceId)
        {
            ClearSelection();
            return;
        }

        Dice targetDice;
        if (!TryGetDice(diceId, out targetDice))
        {
            return;
        }

        _selectedDiceId = diceId;

        if (OnDiceSelectionChanged != null)
        {
            OnDiceSelectionChanged.Invoke(_selectedDiceId);
        }
    }

    // 현재 주사위 선택 해제
    public void ClearSelection()
    {
        if (_selectedDiceId == -1)
        {
            return;
        }

        _selectedDiceId = -1;

        if (OnDiceSelectionChanged != null)
        {
            OnDiceSelectionChanged.Invoke(-1);
        }
    }

    // 특정 주사위의 눈금을 원하는 값(targetFace)으로 즉시 고정
    public bool SetDiceFace(int diceId, int targetFace)
    {
        Dice targetDice;
        if (!TryGetDice(diceId, out targetDice))
        {
            return false;
        }

        int prevFace = targetDice.GetFace();
        int newFace = targetDice.SetFace(targetFace);

        // 이미 같은 눈금이면 실패 반환 (눈금 고정 아이템 헛소모 방지)
        if (newFace == prevFace)
        {
            return false;
        }

        if (OnDiceFaceChanged != null)
        {
            OnDiceFaceChanged.Invoke(diceId, newFace);
        }

        return true;
    }
}
