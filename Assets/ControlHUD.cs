using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ControlHUD : MonoBehaviour
{
    [Header("연결 필수")]
    public PowerManager powerManager;

    [Header("전력 표시 텍스트 (모니터 좌측 하단 배치 추천)")]
    public TMP_Text powerText;

    [Header("문 레버 버튼 텍스트 및 색상")]
    public TMP_Text leftDoorText;
    public Image leftDoorImage;
    public TMP_Text rightDoorText;
    public Image rightDoorImage;

    [Header("경고 및 결과 표시 (선택 연결)")]
    public GameObject warningPanel;   // 오보고 시 잠깐 뜰 화면 중앙 WARNING 오브젝트

    private Color openColor = Color.white;
    private Color closedColor = new Color(0.6f, 1f, 0.6f);
    private Color outColor = new Color(1f, 0.5f, 0.5f);

    private void OnEnable()
    {
        PowerManager.OnReportFailedWarning += ShowWarning;
    }

    private void OnDisable()
    {
        PowerManager.OnReportFailedWarning -= ShowWarning;
    }

    void Update()
    {
        if (powerManager == null) return;

        // 전력(%) 표시
        if (powerText != null)
        {
            if (powerManager.isPowerOut)
                powerText.text = "전력: 0% (정전)";
            else
                powerText.text = $"전력: {powerManager.currentPower}%";
        }

        UpdateDoorVisual(leftDoorText, leftDoorImage, "왼쪽 문", powerManager.isLeftDoorClosed);
        UpdateDoorVisual(rightDoorText, rightDoorImage, "오른쪽 문", powerManager.isRightDoorClosed);
    }

    private void UpdateDoorVisual(TMP_Text label, Image img, string doorName, bool isClosed)
    {
        if (label != null)
        {
            if (powerManager.isPowerOut) label.text = $"{doorName} (정전)";
            else label.text = isClosed ? $"{doorName} (폐쇄)" : $"{doorName} (열림)";
        }

        if (img != null)
        {
            if (powerManager.isPowerOut) img.color = outColor;
            else img.color = isClosed ? closedColor : openColor;
        }
    }

    private void ShowWarning()
    {
        if (warningPanel == null) return;
        warningPanel.SetActive(true);
        CancelInvoke(nameof(HideWarning));
        Invoke(nameof(HideWarning), 1.5f); // 1.5초 뒤 자동으로 경고 숨김
    }

    private void HideWarning()
    {
        if (warningPanel != null) warningPanel.SetActive(false);
    }
}
