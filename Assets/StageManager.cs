using UnityEngine;

public class StageManager : MonoBehaviour
{
    [Header("스테이지 1~4 설정 파일 (순서대로 4개 연결)")]
    public StageConfig[] stageConfigs;

    [Header("현재 실행할 스테이지 번호 (1 ~ 4)")]
    [Range(1, 4)]
    public int currentStage = 1;

    [Header("연결 필수")]
    public PowerManager powerManager;
    public MonsterManager monsterManager;

    void Awake()
    {
        ApplyStageConfig(currentStage);
    }

    public void ApplyStageConfig(int stageNumber)
    {
        int index = stageNumber - 1;
        if (stageConfigs == null || index < 0 || index >= stageConfigs.Length || stageConfigs[index] == null)
        {
            Debug.LogError($"[StageManager] 스테이지 {stageNumber} 설정 파일이 연결되지 않았습니다!");
            return;
        }

        StageConfig config = stageConfigs[index];

        // 1) 전력 매니저에 x초, 목표 시간, 회복량 k% 적용
        if (powerManager != null)
        {
            powerManager.drainIntervalX = config.powerDrainIntervalX;
            powerManager.stageGoalTime = config.stageGoalTime;
            powerManager.reportSuccessRecoverK = config.reportSuccessRecoverK;
        }

        // 2) 괴물 매니저에 t초와 모든 괴물에게 n초 적용
        if (monsterManager != null)
        {
            monsterManager.isMonsterSystemEnabled = config.enableMonsters;
            monsterManager.scaleIntervalT = config.aiScaleIntervalT;

            if (monsterManager.allMonsters != null)
            {
                foreach (MonsterAI monster in monsterManager.allMonsters)
                {
                    if (monster != null)
                        monster.moveInterval = config.monsterMoveIntervalN;
                }
            }
        }

        Debug.Log($"[스테이지 {stageNumber} 시작] x={config.powerDrainIntervalX}초, n={config.monsterMoveIntervalN}초, t={config.aiScaleIntervalT}초 적용 완료!");
    }
}
