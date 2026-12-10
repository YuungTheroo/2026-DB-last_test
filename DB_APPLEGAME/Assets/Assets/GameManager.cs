using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class GameManager : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    // =========================
    // 1. 게임 설정
    // =========================

    [Header("Game Settings")]
    [SerializeField] private int columns = 17;
    [SerializeField] private int rows = 10;
    [SerializeField] private float timeLimit = 120f;

    // =========================
    // 2. 사과 관련 오브젝트
    // =========================

    [Header("Apple Settings")]
    [SerializeField] private Apple applePrefab;
    [SerializeField] private RectTransform appleGrid;

    // =========================
    // 3. UI 관련 오브젝트
    // =========================

    [Header("UI Settings")]
    [SerializeField] private RectTransform selectionBox;

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text sumText;

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;

    // =========================
    // 4. 게임 내부 변수
    // =========================

    private RectTransform boardRect;

    private List<Apple> apples = new List<Apple>();

    private List<Apple> selectedApples
        = new List<Apple>();

    private int score;
    private int selectedSum;

    private float remainingTime;

    private bool isPlaying;
    private bool isDragging;

    private Vector2 dragStart;
    private Vector2 dragEnd;

    // =========================
    // 5. 게임 시작
    // =========================

    private void Start()
    {
        boardRect = GetComponent<RectTransform>();

        GenerateApples();

        RestartGame();
    }

    // =========================
    // 6. 사과 생성
    // =========================

    private void GenerateApples()
    {
        int appleCount = columns * rows;

        for (int i = 0; i < appleCount; i++)
        {
            Apple apple = Instantiate(
                applePrefab,
                appleGrid
            );

            apples.Add(apple);
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            appleGrid
        );
    }

    // =========================
    // 7. 게임 초기화 및 재시작
    // =========================

    public void RestartGame()
    {
        score = 0;
        remainingTime = timeLimit;

        isPlaying = true;
        isDragging = false;

        ClearSelection();

        gameOverPanel.SetActive(false);

        foreach (Apple apple in apples)
        {
            int randomNumber = Random.Range(1, 10);

            apple.Initialize(randomNumber);
        }

        UpdateScoreUI();
        UpdateTimerUI();
    }

    // =========================
    // 8. 제한 시간 계산
    // =========================

    private void Update()
    {
        if (!isPlaying)
            return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;

            UpdateTimerUI();
            EndGame();

            return;
        }

        UpdateTimerUI();
    }

    // =========================
    // 9. 마우스 클릭 시작
    // =========================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isPlaying)
            return;

        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!GetLocalPosition(eventData, out dragStart))
            return;

        dragEnd = dragStart;
        isDragging = true;

        selectionBox.gameObject.SetActive(true);

        UpdateSelection();
    }

    // =========================
    // 10. 마우스 드래그
    // =========================

    public void OnDrag(PointerEventData eventData)
    {
        if (!isPlaying || !isDragging)
            return;

        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!GetLocalPosition(eventData, out dragEnd))
            return;

        UpdateSelection();
    }

    // =========================
    // 11. 마우스 클릭 종료
    // =========================

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPlaying || !isDragging)
            return;

        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (GetLocalPosition(eventData, out Vector2 position))
        {
            dragEnd = position;
            UpdateSelection();
        }

        if (selectedSum == 10)
        {
            RemoveSelectedApples();
        }

        ClearSelection();
    }

    // =========================
    // 12. 마우스 좌표 변환
    // =========================

    private bool GetLocalPosition(
        PointerEventData eventData,
        out Vector2 position)
    {
        bool success =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                boardRect,
                eventData.position,
                eventData.pressEventCamera,
                out position
            );

        if (!success)
            return false;

        // 드래그 영역을 게임판 내부로 제한
        position.x = Mathf.Clamp(
            position.x,
            boardRect.rect.xMin,
            boardRect.rect.xMax
        );

        position.y = Mathf.Clamp(
            position.y,
            boardRect.rect.yMin,
            boardRect.rect.yMax
        );

        return true;
    }

    // =========================
    // 13. 드래그 영역 갱신
    // =========================

    private void UpdateSelection()
    {
        float minX = Mathf.Min(dragStart.x, dragEnd.x);
        float maxX = Mathf.Max(dragStart.x, dragEnd.x);

        float minY = Mathf.Min(dragStart.y, dragEnd.y);
        float maxY = Mathf.Max(dragStart.y, dragEnd.y);

        // 드래그 박스 위치
        selectionBox.anchoredPosition =
            (dragStart + dragEnd) / 2f;

        // 드래그 박스 크기
        selectionBox.sizeDelta = new Vector2(
            maxX - minX,
            maxY - minY
        );

        // 기존 선택 정보 초기화
        selectedApples.Clear();
        selectedSum = 0;

        // 모든 사과 검사
        foreach (Apple apple in apples)
        {
            if (apple.IsRemoved)
                continue;

            Vector3 worldCenter =
                apple.Rect.TransformPoint(
                    apple.Rect.rect.center
                );

            Vector3 localCenter =
                boardRect.InverseTransformPoint(worldCenter);

            bool isInside =
                localCenter.x >= minX &&
                localCenter.x <= maxX &&
                localCenter.y >= minY &&
                localCenter.y <= maxY;

            apple.SetSelected(isInside);

            if (isInside)
            {
                selectedApples.Add(apple);

                selectedSum += apple.Number;
            }
        }

        UpdateSumUI();
    }

    // =========================
    // 14. 선택한 사과 제거
    // =========================

    private void RemoveSelectedApples()
    {
        foreach (Apple apple in selectedApples)
        {
            apple.Remove();

            score++;
        }

        UpdateScoreUI();
    }

    // =========================
    // 15. 선택 초기화
    // =========================

    private void ClearSelection()
    {
        foreach (Apple apple in selectedApples)
        {
            apple.SetSelected(false);
        }

        selectedApples.Clear();

        selectedSum = 0;

        isDragging = false;

        selectionBox.gameObject.SetActive(false);

        UpdateSumUI();
    }

    // =========================
    // 16. UI 갱신
    // =========================

    private void UpdateScoreUI()
    {
        scoreText.text = "SCORE : " + score;
    }

    private void UpdateTimerUI()
    {
        timerText.text = "TIME : " +
            Mathf.CeilToInt(remainingTime);
    }

    private void UpdateSumUI()
    {
        sumText.text = "SUM : " + selectedSum;

        sumText.color = selectedSum == 10
            ? Color.green
            : Color.black;
    }

    // =========================
    // 17. 게임 종료
    // =========================

    private void EndGame()
    {
        isPlaying = false;

        ClearSelection();

        finalScoreText.text =
            "FINAL SCORE : " + score;

        gameOverPanel.SetActive(true);
    }
}