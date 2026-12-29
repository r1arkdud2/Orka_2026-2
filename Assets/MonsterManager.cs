using System.Collections.Generic;
using UnityEngine;

public class MonsterManager : MonoBehaviour
{
    [Header("연결 필수")]
    public PowerManager powerManager;
    public MonsterAI[] allMonsters;     // 괴물 4마리 연결
    public MapNode[] allDreamRooms;     // 꿈 구역 4곳 연결 (직장인, 학생, 백수, 아이)

    [Header("시스템 활성화 여부 (StageManager가 자동 설정)")]
    public bool isMonsterSystemEnabled = true;

    [Header("T초 주기 스케일링 설정")]
    public float scaleIntervalT = 20f;  // T초 주기 (테스트할 때는 10f 정도로 줄여보세요!)
    private float scaleTimer = 0f;

    private List<MonsterAI> inactiveMonsters = new List<MonsterAI>();

    void Start()
    {
        Time.timeScale = 1f;
        inactiveMonsters.Clear();

        // 1) 모든 괴물 초기화 및 비활성 목록에 등록
        foreach (MonsterAI monster in allMonsters)
        {
            monster.Initialize(powerManager, allDreamRooms);
            inactiveMonsters.Add(monster);
        }

        // 1스테이지처럼 괴물 비활성화 스테이지면 여기서 종료!
        if (!isMonsterSystemEnabled)
        {
            Debug.Log("[MonsterManager] 이번 스테이지는 괴물이 등장하지 않습니다.");
            return;
        }

        // 2) 시작 시 무작위 1마리 첫 활성화 (AI 레벨 3)
        ActivateRandomMonster();
    }

    void Update()
    {
        // 괴물 시스템이 꺼져 있으면 T초 타이머도 돌지 않음
        if (!isMonsterSystemEnabled) return;
        if (powerManager == null || powerManager.isPowerOut) return;

        // T초 주기 루프
        scaleTimer += Time.deltaTime;
        if (scaleTimer >= scaleIntervalT)
        {
            scaleTimer = 0f;
            RunScalingStep();
        }
    }

    private void RunScalingStep()
    {
        // 먼저 기존에 활성화되어 있던 괴물들만 AI 레벨 +2 ~ +3 상승
        // (방금 막 활성화될 괴물은 이번 턴 상승에서 자동 제외!)
        foreach (MonsterAI monster in allMonsters)
        {
            if (monster.isActive)
            {
                int boost = Random.Range(2, 4); // 2 또는 3
                monster.IncreaseAILevel(boost);
            }
        }

        // 아직 비활성 상태인 괴물이 남아 있다면 1마리 추가 활성화
        if (inactiveMonsters.Count > 0)
        {
            ActivateRandomMonster();
        }
    }

    private void ActivateRandomMonster()
    {
        if (inactiveMonsters.Count == 0) return;

        int index = Random.Range(0, inactiveMonsters.Count);
        MonsterAI target = inactiveMonsters[index];
        inactiveMonsters.RemoveAt(index);

        target.Activate();
    }
}
