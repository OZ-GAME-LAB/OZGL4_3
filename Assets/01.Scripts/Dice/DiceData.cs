using UnityEngine;

// 주사위 종류(기본·홀수·짝수 등 특수 주사위)를 정의하는 ScriptableObject 데이터
[CreateAssetMenu(fileName = "NewDiceData", menuName = "Game/Dice")]
public class DiceData : ScriptableObject
{
    // 주사위 이름 (예: 기본 주사위, 홀수 주사위, 짝수 주사위)
    [SerializeField] private string _diceName = "기본 주사위";

    // 주사위 설명 (툴팁 및 UI 표시용)
    [TextArea]
    [SerializeField] private string _description = "1~6 눈금이 나오는 기본 6면체 주사위";

    // 이 주사위가 가질 수 있는 면 구성 (예: 홀수 전용이면 { 1, 3, 5 })
    [SerializeField] private int[] _faces = { 1, 2, 3, 4, 5, 6 };

    // UI에서 주사위 종류를 구분하기 위한 배경 색상
    [SerializeField] private Color _diceColor = new Color(0.95f, 0.92f, 0.84f, 1f);

    // 주사위 이름 반환
    public string GetDiceName()
    {
        return _diceName;
    }

    // 주사위 설명 반환
    public string GetDescription()
    {
        return _description;
    }

    // 주사위 면 배열의 복사본 반환 (비어 있으면 기본 1~6 반환)
    public int[] GetFaces()
    {
        if (_faces != null && _faces.Length > 0)
        {
            return (int[])_faces.Clone();
        }

        return (int[])Dice.DefaultFaces.Clone();
    }

    // 주사위 UI 배경 색상 반환
    public Color GetDiceColor()
    {
        return _diceColor;
    }
}
