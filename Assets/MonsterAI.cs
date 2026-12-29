using System;
using UnityEngine;

public class MonsterAI : MonoBehaviour
{
    [Header("기본 정보")]
    public string monsterName;          // 예: 직장인 괴물
    public MapNode startRoom;           // 처음 배치될 방 (예: Room_Worker)
    public MapNode currentNode;         // 현재 위치한 방/통로

    [Header("활성화 및 AI 레벨")]
    public bool isActive = false;       // 활성화 여부
    public int aiLevel = 3;             // 기본 AI 레벨 (초기 3, 상한 17)
    public int tempBonus = 0;           // 누적 임시 가산점 (실패 시 +2, 성공 시 0)
    public const int HARD_CAP = 17;     // 기본 AI 레벨 하드 캡 (17 = 85%)

    [Header("이동 주기 (N초)")]
    public float moveInterval = 5f;     // N초마다 이동 판정
    private float moveTimer = 0f;

    [Header("입구(1·4번) 공격 대기 타이밍")]
    public float attackWaitTime = 4f;   // 입구 도달 후 첫 공격 판정까지 대기 시간
    public float attackRetryTime = 2f;  // 공격 판정 실패 시 재판정 대기 시간
    private float attackTimer = 0f;
    private bool isWaitingAtEntrance = false;

    [Header("전진 보정 상태")]
    public bool forceForwardNext = false; // 직전 턴에 25% 후퇴했으면 true

    // 참조
    private PowerManager powerManager;
    private MapNode[] allDreamRooms;    // 방어 성공 시 25% 확률 귀환용 (4개 방)

    // 외부 연동용 이벤트 (팀원 A의 CCTV 노이즈, 표정 변화, 게임오버 등)
    public static event Action<float> OnMonsterMoved;           // 이동 시 노이즈(초)
    public static event Action<DoorSide, bool> OnEntranceAlert; // (입구 방향, 진입 여부)
    public static event Action<string> OnGameOver;              // 게임오버 발생

    // MonsterManager가 시작할 때 호출해 주는 초기화 함수
    public void Initialize(PowerManager powerMgr, MapNode[] dreamRooms)
    {
        powerManager = powerMgr;
        allDreamRooms = dreamRooms;
        isActive = false;
        aiLevel = 3;
        tempBonus = 0;
        forceForwardNext = false;
        isWaitingAtEntrance = false;
        moveTimer = 0f;
        attackTimer = 0f;

        // 시작 방에 비활성 상태로 배치
        MoveToNode(startRoom, false);
        gameObject.SetActive(false); // 비활성 시 화면에서 숨김
    }

    // 괴물 활성화
    public void Activate()
    {
        if (isActive) return;
        isActive = true;
        aiLevel = 3;
        tempBonus = 0;
        moveTimer = 0f;
        gameObject.SetActive(true);
        MoveToNode(startRoom, false);
        Debug.Log($"[활성화] {monsterName} 활성화! (시작 방: {startRoom.nodeName}, AI 레벨: {aiLevel})");
    }

    // T초마다 AI 레벨 상승 (+2 ~ +3, 하드 캡 17)
    public void IncreaseAILevel(int amount)
    {
        int before = aiLevel;
        aiLevel = Mathf.Min(aiLevel + amount, HARD_CAP);
        Debug.Log($"[레벨업] {monsterName} AI 레벨: {before} -> {aiLevel} (+{amount})");
    }

    void Update()
    {
        if (!isActive || powerManager == null || powerManager.isPowerOut) return;

        // 1) 관제실 입구(1·4번)에 도착한 상태 -> 공격 대기 타이머 실행
        if (isWaitingAtEntrance)
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                TryAttack();
            }
            return;
        }

        // 2) 일반 구역 -> N초마다 이동 판정 실행
        moveTimer += Time.deltaTime;
        if (moveTimer >= moveInterval)
        {
            moveTimer = 0f;
            TryMove();
        }
    }

    // N초 주기 이동 판정
    private void TryMove()
    {
        int threshold = aiLevel + tempBonus; // 판정 기준치

        // 100% 확정 이동 (하드 캡 17 예외 돌파)
        if (threshold >= 20)
        {
            Debug.Log($"[확정 이동] {monsterName} 기준치 {threshold} (>=20)! 난수 없이 100% 이동 성공");
            tempBonus = 0;
            ExecutePathSelection();
            return;
        }

        // 1 ~ 20 난수 뽑기
        int roll = UnityEngine.Random.Range(1, 21);

        if (roll <= threshold)
        {
            Debug.Log($"[이동 성공] {monsterName} 난수({roll}) <= 기준치({threshold} = AI {aiLevel} + 가산점 {tempBonus})");
            tempBonus = 0; // 성공 시 임시 가산점 초기화
            ExecutePathSelection();
        }
        else
        {
            tempBonus += 2; // 실패 시 +2 누적
            Debug.Log($"[이동 실패] {monsterName} 난수({roll}) > 기준치({threshold}) -> 대기 (임시 가산점 +{tempBonus})");
        }
    }

    // 경로 선택 및 이동 규칙
    private void ExecutePathSelection()
    {
        MapNode nextNode = null;

        switch (currentNode.nodeType)
        {
            case NodeType.OuterRoom:
                // 직장인 꿈 / 학생 꿈: 양쪽 통로 50:50
                nextNode = PickRandom(currentNode.sideCorridors);
                forceForwardNext = false;
                break;

            case NodeType.Corridor:
                // 2·3·5·6 통로: 전진 75% / 후퇴 25% (단, 직전 후퇴 시 100% 전진 보정)
                if (forceForwardNext)
                {
                    nextNode = currentNode.forwardNode;
                    forceForwardNext = false;
                    Debug.Log($"[전진 보정] {monsterName} 100% 전진 -> {nextNode.nodeName}");
                }
                else
                {
                    if (UnityEngine.Random.value <= 0.75f)
                    {
                        nextNode = currentNode.forwardNode;
                        forceForwardNext = false;
                    }
                    else
                    {
                        nextNode = currentNode.backwardNode;
                        forceForwardNext = true; // 다음 통로 판정 시 100% 전진 예약
                        Debug.Log($"[후퇴] {monsterName} 25% 후퇴 -> {nextNode.nodeName} (다음 턴 전진 보정 ON)");
                    }
                }
                break;

            case NodeType.InnerRoom:
                // 백수 꿈 / 아이 꿈: 입구(1·4번) 60% / 위아래 통로 각 20%
                float r = UnityEngine.Random.value;
                if (r <= 0.60f)
                {
                    // 입구(60%) 당첨 -> 이미 다른 괴물이 있는지 체크
                    if (currentNode.entranceNode != null && currentNode.entranceNode.IsEntranceOccupied())
                    {
                        // 입구 진입 취소 -> 나머지 우회 통로 50:50 이동
                        nextNode = PickRandom(currentNode.sideCorridors);
                        Debug.Log($"[입구 우회] {currentNode.entranceNode.nodeName} 만석! {monsterName} 우회 -> {nextNode.nodeName}");
                    }
                    else
                    {
                        nextNode = currentNode.entranceNode;
                    }
                }
                else
                {
                    // 나머지 40% -> 두 우회 통로 각 20% (50:50)
                    nextNode = PickRandom(currentNode.sideCorridors);
                }
                forceForwardNext = false;
                break;
        }

        if (nextNode != null)
        {
            MoveToNode(nextNode, true);
        }
    }

    // 실제 좌표 이동 및 슬롯 관리
    private void MoveToNode(MapNode targetNode, bool triggerEvent)
    {
        if (currentNode != null)
            currentNode.RemoveOccupant(gameObject);

        currentNode = targetNode;
        Transform slot = currentNode.RegisterOccupant(gameObject);
        transform.position = slot.position;

        if (triggerEvent)
            OnMonsterMoved?.Invoke(0.5f); // CCTV 0.5초 노이즈 요청

        // 입구(1·4번) 도착 시 공격 대기 모드 진입
        if (currentNode.nodeType == NodeType.Entrance)
        {
            isWaitingAtEntrance = true;
            attackTimer = attackWaitTime;
            OnEntranceAlert?.Invoke(currentNode.doorSide, true); // 경고 표정 ON
            Debug.Log($"[입구 도달!] {monsterName}이(가) {currentNode.nodeName}에 도착! ({attackWaitTime}초 후 공격 판정)");
        }
    }

    // 관제실 입구 최종 공격 판정
    private void TryAttack()
    {
        int threshold = aiLevel + tempBonus;

        // 100% 확정 공격 (기준치 20 이상)
        if (threshold >= 20)
        {
            Debug.Log($"[확정 공격] {monsterName} 기준치 {threshold} (>=20)! 난수 없이 문 개폐 체크");
            ResolveAttack();
            return;
        }

        int roll = UnityEngine.Random.Range(1, 21);

        if (roll <= threshold)
        {
            Debug.Log($"[공격 판정 성공] {monsterName} 난수({roll}) <= 기준치({threshold})");
            ResolveAttack();
        }
        else
        {
            // 공격 판정 실패 -> 처음 등장한 방(startRoom)으로 복귀
            DoorSide side = currentNode.doorSide;
            isWaitingAtEntrance = false;
            moveTimer = 0f;
            tempBonus = 0; // 가산점을 유지하고 싶다면 이 줄을 tempBonus += 2; 로 바꾸세요!

            OnEntranceAlert?.Invoke(side, false); // 경고 표정 해제
            MoveToNode(startRoom, true);          // 처음 등장한 방으로 이동

            Debug.Log($"[공격 판정 실패] {monsterName} 난수({roll}) > 기준치({threshold}) -> 처음 방({startRoom.nodeName})으로 복귀!");
        }
    }


    // 문 개폐 여부에 따른 방어 성공 / 게임오버 처리
    private void ResolveAttack()
    {
        DoorSide side = currentNode.doorSide;
        bool isClosed = powerManager.IsDoorClosed(side);

        if (isClosed)
        {
            // 방어 성공!
            Debug.Log($"[방어 성공] {side} 문이 닫혀 있어 {monsterName}을(를) 막았습니다! 처음 방({startRoom.nodeName})으로 귀환합니다.");
            isWaitingAtEntrance = false;
            tempBonus = 0; // 가산점 초기화
            moveTimer = 0f;
            OnEntranceAlert?.Invoke(side, false); // 경고 표정 해제
            MoveToNode(startRoom, true);          // 처음 등장한 방으로 이동
        }
        else
        {
            // 방어 실패 -> Game Over
            Debug.LogError($"[GAME OVER] {side} 문이 열려 있어 {monsterName}이(가) 관제실에 진입했습니다!");
            if (currentNode.controlRoom != null)
                transform.position = currentNode.controlRoom.position;

            isWaitingAtEntrance = false;
            OnGameOver?.Invoke(monsterName);
            Time.timeScale = 0f; // 게임 일시정지
        }
    }

    private MapNode PickRandom(MapNode[] nodes)
    {
        if (nodes == null || nodes.Length == 0) return null;
        return nodes[UnityEngine.Random.Range(0, nodes.Length)];
    }
}
