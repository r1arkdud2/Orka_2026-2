using System.Collections.Generic;
using UnityEngine;

public enum NodeType
{
    OuterRoom,      // 직장인 꿈, 학생 꿈
    Corridor,       // 2, 3, 5, 6번 통로
    InnerRoom,      // 백수 꿈, 아이 꿈
    Entrance        // 1, 4번 통로 (관제실 입구)
}

public enum DoorSide
{
    None,
    Left,           // Entrance_1 (좌측 문)
    Right           // Entrance_4 (우측 문)
}

public class MapNode : MonoBehaviour
{
    public string nodeName;
    public NodeType nodeType;

    [Header("겹침 방지용 슬롯 (입구는 1개만 연결)")]
    public Transform[] slots;

    [Header("이 구역에서 갈 수 있는 다음 구역들")]
    public MapNode forwardNode;     // 통로일 때 전진 대상 (백수/아이 꿈)
    public MapNode backwardNode;    // 통로일 때 후퇴 대상 (직장인/학생 꿈)
    public MapNode[] sideCorridors; // 방일 때 이동할 양쪽 통로 (2개)
    public MapNode entranceNode;    // 내곽 방(백수/아이)일 때 연결된 입구(1번 또는 4번)

    [Header("관제실 연결 (Entrance_1, 4 전용)")]
    public Transform controlRoom;   // Control (0, 0) 연결
    public DoorSide doorSide;       // Left(Entrance_1) 또는 Right(Entrance_4)

    // 현재 이 구역에 있는 괴물 목록
    public List<GameObject> occupants = new List<GameObject>();

    // 입구(1·4번)에 이미 다른 괴물이 있는지 체크
    public bool IsEntranceOccupied()
    {
        return nodeType == NodeType.Entrance && occupants.Count >= 1;
    }

    // 괴물을 이 구역의 빈 슬롯에 배치하고 위치 반환
    public Transform RegisterOccupant(GameObject monster)
    {
        if (!occupants.Contains(monster))
            occupants.Add(monster);

        if (slots == null || slots.Length == 0)
            return transform;

        int slotIndex = Mathf.Clamp(occupants.IndexOf(monster), 0, slots.Length - 1);
        return slots[slotIndex];
    }

    // 괴물이 다른 구역으로 떠날 때 제거
    public void RemoveOccupant(GameObject monster)
    {
        if (occupants.Contains(monster))
            occupants.Remove(monster);
    }
}
