using UnityEngine;

[CreateAssetMenu(fileName = "StageConfig_1", menuName = "Game/Stage Config")]
public class StageConfig : ScriptableObject
{
    [Header("스테이지 정보")]
    public int stageNumber = 1;
    public bool enableMonsters = true;

    [Header("핵심 주기 설정 (초)")]
    public float powerDrainIntervalX = 3f;  // x초: 전력 차감 주기
    public float monsterMoveIntervalN = 5f; // n초: 괴물 이동 판정 주기
    public float aiScaleIntervalT = 20f;    // t초: 괴물 추가 활성화 & AI 레벨업 주기

    [Header("기타 스테이지 설정")]
    public float stageGoalTime = 180f;      // 클리어 목표 생존 시간 (초)
    public int reportSuccessRecoverK = 10;  // 보고 성공 시 전력 회복량 k%
}
