using System;
using UnityEngine;

public class PowerManager : MonoBehaviour
{
    [Header("전력 초기 설정")]
    public int maxPower = 100;              // 최대 전력 상한선 (100%)
    public int currentPower = 100;          // 현재 잔여 전력

    [Header("지속 소모 설정 (x초마다 한 번에 차감)")]
    public float drainIntervalX = 3f;       // x초 주기 (테스트할 땐 2f~3f로 맞춰보세요)
    public int cctvDrainAmount = 1;         // CCTV 작동 시 x초당 1%
    public int doorDrainAmount = 2;         // 닫힌 문 1개당 x초당 2%
    private float drainTimer = 0f;

    [Header("이상 현상 보고 증감 설정")]
    public int reportSuccessRecoverK = 10;  // 보고 성공 시 회복량 k%
    public int reportFailPenalty = 30;      // 보고 실패(오보고) 시 감소량 30%

    [Header("장치 상태 (시작 시 모두 꺼짐/열림 = 소모량 0%)")]
    public bool isLeftDoorClosed = false;   // 왼쪽 문(셔터)
    public bool isRightDoorClosed = false;  // 오른쪽 문(셔터)
    public bool isCCTVOpen = false;         // CCTV 모니터
    public bool isPowerOut = false;         // 전력 고갈(정전) 여부

    [Header("스테이지 클리어 목표 시간 (초)")]
    public float stageGoalTime = 180f;      // 예: 180초(3분) 버티면 클리어
    private float elapsedTime = 0f;
    private bool isGameEnded = false;

    // UI 및 외부(팀원 A) 연동용 이벤트
    public static event Action<int> OnPowerChanged;         // 전력(%) 갱신 시
    public static event Action OnPowerOutage;               // 0% 이하 정전(Game Over) 시
    public static event Action OnStageClear;                // 목표 시간 생존(Clear) 시
    public static event Action OnReportFailedWarning;       // 오보고 시 화면 중앙 WARNING 표시용

    void Start()
    {
        // 1단계: 초기화 및 시작
        currentPower = maxPower;
        isLeftDoorClosed = false;
        isRightDoorClosed = false;
        isCCTVOpen = false;
        isPowerOut = false;
        isGameEnded = false;
        drainTimer = 0f;
        elapsedTime = 0f;

        NotifyPowerChanged();
    }

    void Update()
    {
        if (isGameEnded) return;

        // 4단계: 스테이지 목표 시간 체크
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= stageGoalTime)
        {
            TriggerStageClear();
            return;
        }

        // 2단계: 지속 소모 (x초마다 한 번에 차감)
        int currentDrain = GetTotalDrainPerInterval();
        if (currentDrain > 0)
        {
            drainTimer += Time.deltaTime;
            if (drainTimer >= drainIntervalX)
            {
                drainTimer -= drainIntervalX;
                ConsumePower(currentDrain);
            }
        }
        else
        {
            // 작동 중인 장치가 없으면(소모율 0%) 타이머도 초기화
            drainTimer = 0f;
        }
    }

    // 현재 작동 중인 모든 장치의 x초당 소모율 합산
    public int GetTotalDrainPerInterval()
    {
        int total = 0;
        if (isCCTVOpen) total += cctvDrainAmount;           // +1%
        if (isLeftDoorClosed) total += doorDrainAmount;     // +2%
        if (isRightDoorClosed) total += doorDrainAmount;    // +2%
        return total;
    }

    // 전력 차감 및 0% 이하 즉시 검사
    private void ConsumePower(int amount)
    {
        if (isGameEnded) return;

        currentPower -= amount;
        if (currentPower <= 0)
        {
            currentPower = 0;
            NotifyPowerChanged();
            TriggerPowerOutage();
            return;
        }

        NotifyPowerChanged();
        Debug.Log($"[전력 차감] -{amount}% (현재 잔여 전력: {currentPower}%)");
    }

    // 3단계: 이상 현상 보고 성공 (팀원 A가 호출) -> +k% 회복 (최대 100%)
    public void OnReportSuccess()
    {
        if (isGameEnded) return;

        int before = currentPower;
        currentPower = Mathf.Min(currentPower + reportSuccessRecoverK, maxPower);
        NotifyPowerChanged();
        Debug.Log($"[보고 성공] 전력 회복! {before}% -> {currentPower}% (+{reportSuccessRecoverK}%)");
    }

    // 3단계: 이상 현상 보고 실패 (팀원 A가 호출) -> -30% 패널티 + WARNING
    public void OnReportFailure()
    {
        if (isGameEnded) return;

        Debug.LogWarning("[보고 실패] WARNING! 잘못된 보고로 전력 -30% 패널티!");
        OnReportFailedWarning?.Invoke();
        ConsumePower(reportFailPenalty);
    }

    // 레버(문) 조작 - 왼쪽 문
    public void ToggleLeftDoor()
    {
        if (isGameEnded) return;
        isLeftDoorClosed = !isLeftDoorClosed;
        Debug.Log("왼쪽 문 상태: " + (isLeftDoorClosed ? "폐쇄(닫힘)" : "열림"));
    }

    // 레버(문) 조작 - 오른쪽 문
    public void ToggleRightDoor()
    {
        if (isGameEnded) return;
        isRightDoorClosed = !isRightDoorClosed;
        Debug.Log("오른쪽 문 상태: " + (isRightDoorClosed ? "폐쇄(닫힘)" : "열림"));
    }

    // CCTV 모니터 열기/닫기 (팀원 A가 호출)
    public void SetCCTVState(bool isOpen)
    {
        if (isGameEnded) return;
        isCCTVOpen = isOpen;
        Debug.Log("CCTV 모니터 상태: " + (isCCTVOpen ? "켜짐" : "꺼짐"));
    }

    // 괴물 AI가 문 개폐 여부 확인할 때 호출
    public bool IsDoorClosed(DoorSide side)
    {
        if (side == DoorSide.Left) return isLeftDoorClosed;
        if (side == DoorSide.Right) return isRightDoorClosed;
        return false;
    }

    private void NotifyPowerChanged()
    {
        OnPowerChanged?.Invoke(currentPower);
    }

    // 4단계: 전력 고갈 -> 모든 기능 정지 및 Game Over
    private void TriggerPowerOutage()
    {
        isGameEnded = true;
        isPowerOut = true;
        isLeftDoorClosed = false;
        isRightDoorClosed = false;
        isCCTVOpen = false;

        OnPowerOutage?.Invoke();
        Debug.LogError("[GAME OVER] 전력 고갈(0%)! 모든 방어 및 모니터 기능이 정지됩니다.");
    }

    // 4단계: 스테이지 클리어
    private void TriggerStageClear()
    {
        isGameEnded = true;
        OnStageClear?.Invoke();
        Debug.Log("[STAGE CLEAR] 목표 시간까지 생존하여 스테이지를 클리어했습니다!");
    }
}
