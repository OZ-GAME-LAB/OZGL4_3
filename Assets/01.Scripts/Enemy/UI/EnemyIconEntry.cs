using System;
using UnityEngine;

[Serializable]
public struct EnemyIconEntry
{
    [SerializeField] private EnemyActionType actionType;
    [SerializeField] private DebuffType debuffType;
    [SerializeField] private Sprite sprite;
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private Sprite rearSprite;
    [SerializeField] private Sprite allSprite;

    public EnemyActionType ActionType => actionType;
    public DebuffType DebuffType => debuffType;
    public Sprite Sprite => sprite;
    public Sprite FrontSprite => frontSprite;
    public Sprite RearSprite => rearSprite;
    public Sprite AllSprite => allSprite;
}