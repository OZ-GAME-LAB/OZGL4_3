using System;
using System.Collections.Generic;
using UnityEngine;

// 전투에서 사용되는 단일 주사위 데이터 모델
[Serializable]
public class Dice
{
    // 기본 6면체 주사위의 면 구성 (1~6)
    public static readonly int[] DefaultFaces = { 1, 2, 3, 4, 5, 6 };

    // 최저치와 최고치는 임시로 설정되어 있습니다.
    public const int MinFace = 1;
    public const int MaxFace = 6;


    // 주사위 고유 번호
    private readonly int _id;

    // 특수 주사위 원본 데이터 (기본 주사위 직접 생성 시 null 가능)
    private readonly DiceData _data;

    // 현재 나와 있는 주사위 눈금
    private int _face;

    // 사용(소모) 여부
    private bool _isConsumed;

    // 주사위가 가질 수 있는 면 목록 (주사위 업그레이드 OR 교체 시 사용)
    private readonly int[] _faces;

    // 새 주사위를 생성하고 초기 눈금을 굴림 (faces가 비어 있으면 기본 1~6 적용)
    public Dice(int id, int[] faces = null)
    {
        _id = id;
        _data = null;

        // 기본 주사위와 별개로 홀수 주사위도 있다고 가정
        // 주사위에 면을 유지하기 위해 따로 Clone 하여 사용
        if (faces != null && faces.Length > 0)
        {
            _faces = (int[])faces.Clone();
        }
        else
        {
            _faces = (int[])DefaultFaces.Clone();
        }

        // 사용 여부 초기화
        _isConsumed = false;

        Roll();
    }

    // DiceData(ScriptableObject)를 기반으로 특수 주사위를 생성하고 초기 눈금을 굴림
    public Dice(int id, DiceData data)
    {
        _id = id;
        _data = data;

        if (data != null)
        {
            _faces = data.GetFaces();
        }
        else
        {
            _faces = (int[])DefaultFaces.Clone();
        }

        _isConsumed = false;

        Roll();
    }

    // 주사위 고유 ID 반환
    public int GetId()
    {
        return _id;
    }

    // 주사위의 원본 DiceData 반환 (기본 생성 시 null)
    public DiceData GetData()
    {
        return _data;
    }

    // 현재 나와 있는 주사위 눈금 반환
    public int GetFace()
    {
        return _face;
    }

    // 스킬 발동 등으로 이미 소모되었는지 여부 반환
    public bool IsConsumed()
    {
        return _isConsumed;
    }

    // 이 주사위의 전체 면 구성 (읽기 전용) 반환
    public IReadOnlyList<int> GetFaces()
    {
        return _faces;
    }

    // 주사위를 굴려 면 목록 중 무작위 눈금을 설정하고 반환
    public int Roll()
    {
        int index = UnityEngine.Random.Range(0, _faces.Length);
        _face = _faces[index];
        return _face;
    }

    // 주사위를 소모 완료 상태로 표시
    public void MarkConsumed()
    {
        _isConsumed = true;
    }

    // 현재 눈금을 delta 만큼 증가 또는 감소(delta < 0)시키고 최종 눈금을 반환
    public int ModifyFace(int delta)
    {
        return SetFace(_face + delta);
    }



    // 현재 눈금을 원하는 값으로 고정하고 눈금을 반환
    public int SetFace(int targetFace)
    {
        int nextFace = targetFace;

        if(nextFace < MinFace)
        {
            nextFace = MinFace;
        }

        else if (nextFace > MaxFace)
        {
            nextFace = MaxFace;
        }

        _face = nextFace;
        return _face;

    }
}
