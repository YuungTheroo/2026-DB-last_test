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
    // ==================================
    // 1. 게임 설정
    // ==================================

    [Header("Game Settings")]
    [SerializeField] private int columns = 17;
    [SerializeField] private int rows = 10;

    [Range(1f, 120f)]
    [SerializeField] private float timeLimit = 120f;

    // ==================================
    // 2. 사과 설정
    // ==================================

    [Header("Apple Settings")]
    [SerializeField] private Apple applePrefab;
    [SerializeField] private RectTransform appleGrid;

    // ==================================
    // 3. 기존 게임 UI
    // ==================================

    [Header("Game UI")]
    [SerializeField] private RectTransform selectionBox;

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text sumText;

    // 플레이어 이름 표시
    [SerializeField] private TMP_Text playerText;

    // ==================================
    // 4. 게임 시작 화면
    // ==================================

    [Header("Start UI")]
    [SerializeField] private GameObject startPanel;

    [SerializeField] private TMP_InputField nameInputField;

    [SerializeField] private TMP_Text startStatusText;

    // ==================================
    // 5. 게임 종료 화면
    // ==================================

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;

    [SerializeField] private TMP_Text finalScoreText;

    [SerializeField] private RankingManager rankingManager;

    // ==================================
    // 6. 내부 변수
    // ==================================

    private RectTransform boardRect;

    private List<Apple> apples =
        new List<Apple>();

    private List<Apple> selectedApples =
        new List<Apple>();

    private string playerName;

    private int score;
    private int selectedSum;

    private float remainingTime;

    private bool isPlaying;
    private bool isDragging;

    private Vector2 dragStart;
    private Vector2 dragEnd;

    // ==================================
    // 7. 최초 실행
    // ==================================

    private void Start()
    {
        boardRect = GetComponent<RectTransform>();

        GenerateApples();

        ShowStartMenu();
    }

    // ==================================
    // 8. 사과 생성
    // ==================================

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

    // ==================================
    // 9. 시작 화면 표시
    // ==================================

    public void ShowStartMenu()
    {
        isPlaying = false;
        isDragging = false;

        ClearSelection();

        gameOverPanel.SetActive(false);
        startPanel.SetActive(true);

        startStatusText.text = "";
    }

    // ==================================
    // 10. 게임 시작
    // ==================================

    public void StartGame()
    {
        if (isPlaying)
            return;

        string inputName =
            nameInputField.text.Trim();

        // 이름이 입력되지 않은 경우
        if (string.IsNullOrWhiteSpace(inputName))
        {
            startStatusText.text =
                "Enter your player name.";

            return;
        }

        // 이름 길이 확인
        if (inputName.Length > 20)
        {
            startStatusText.text =
                "Name is too long.";

            return;
        }

        // 이름에 제어 문자가 있는지 검사
        foreach (char character in inputName)
        {
            if (char.IsControl(character))
            {
                startStatusText.text =
                    "Invalid player name.";

                return;
            }
        }

        // 플레이어 이름 저장
        playerName = inputName;

        // 점수 및 시간 초기화
        score = 0;
        remainingTime = timeLimit;

        ClearSelection();

        // 사과 숫자 무작위 생성
        foreach (Apple apple in apples)
        {
            int number = Random.Range(1, 10);

            apple.Initialize(number);
        }

        // 플레이어 이름 출력
        playerText.text =
            "PLAYER : " + playerName;

        UpdateScoreUI();
        UpdateTimerUI();

        // 시작 및 종료 화면 숨기기
        startPanel.SetActive(false);
        gameOverPanel.SetActive(false);

        // 게임 시작
        isPlaying = true;
    }

    // ==================================
    // 11. 타이머
    // ==================================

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

    // ==================================
    // 12. 마우스 클릭 시작
    // ==================================

    public void OnPointerDown(
        PointerEventData eventData)
    {
        if (!isPlaying)
            return;

        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (!GetLocalPosition(
            eventData, out dragStart))
            return;

        dragEnd = dragStart;

        isDragging = true;

        selectionBox.gameObject.SetActive(true);

        UpdateSelection();
    }

    // ==================================
    // 13. 마우스 드래그
    // ==================================

    public void OnDrag(
        PointerEventData eventData)
    {
        if (!isPlaying || !isDragging)
            return;

        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (!GetLocalPosition(
            eventData, out dragEnd))
            return;

        UpdateSelection();
    }

    // ==================================
    // 14. 마우스 클릭 종료
    // ==================================

    public void OnPointerUp(
        PointerEventData eventData)
    {
        if (!isPlaying || !isDragging)
            return;

        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (GetLocalPosition(
            eventData, out Vector2 position))
        {
            dragEnd = position;

            UpdateSelection();
        }

        // 숫자의 합이 10이면 제거
        if (selectedSum == 10)
        {
            RemoveSelectedApples();
        }

        ClearSelection();

        // 모든 사과를 제거하면 게임 종료
        if (score == apples.Count)
        {
            EndGame();
        }
    }

    // ==================================
    // 15. 마우스 좌표 변환
    // ==================================

    private bool GetLocalPosition(
        PointerEventData eventData,
        out Vector2 position)
    {
        bool success =
            RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                boardRect,
                eventData.position,
                eventData.pressEventCamera,
                out position
            );

        if (!success)
            return false;

        // 게임판 안으로 좌표 제한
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

    // ==================================
    // 16. 드래그 영역 계산
    // ==================================

    private void UpdateSelection()
    {
        float minX =
            Mathf.Min(dragStart.x, dragEnd.x);

        float maxX =
            Mathf.Max(dragStart.x, dragEnd.x);

        float minY =
            Mathf.Min(dragStart.y, dragEnd.y);

        float maxY =
            Mathf.Max(dragStart.y, dragEnd.y);

        // 드래그 박스 위치
        selectionBox.anchoredPosition =
            (dragStart + dragEnd) / 2f;

        // 드래그 박스 크기
        selectionBox.sizeDelta =
            new Vector2(
                maxX - minX,
                maxY - minY
            );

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
                boardRect.InverseTransformPoint(
                    worldCenter
                );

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

    // ==================================
    // 17. 사과 제거 및 점수 증가
    // ==================================

    private void RemoveSelectedApples()
    {
        foreach (Apple apple in selectedApples)
        {
            apple.Remove();

            score++;
        }

        UpdateScoreUI();
    }

    // ==================================
    // 18. 선택 초기화
    // ==================================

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

    // ==================================
    // 19. 게임 UI 갱신
    // ==================================

    private void UpdateScoreUI()
    {
        scoreText.text =
            "SCORE : " + score;
    }

    private void UpdateTimerUI()
    {
        timerText.text =
            "TIME : " +
            Mathf.CeilToInt(remainingTime);
    }

    private void UpdateSumUI()
    {
        sumText.text =
            "SUM : " + selectedSum;

        sumText.color =
            selectedSum == 10
            ? Color.green
            : Color.black;
    }

    // ==================================
    // 20. 게임 종료 및 랭킹 저장
    // ==================================

    private void EndGame()
    {
        if (!isPlaying)
            return;

        isPlaying = false;

        ClearSelection();

        // 실제 경기 소요시간
        int playTime = Mathf.Clamp(
            Mathf.CeilToInt(
                timeLimit - remainingTime
            ),
            0,
            120
        );

        // 최종 점수 표시
        finalScoreText.text =
            "FINAL SCORE : " + score;

        // 게임 종료 화면 활성화
        gameOverPanel.SetActive(true);

        // RankingManager에 데이터 전달
        rankingManager.ShowRanking(
            playerName,
            score,
            playTime
        );
    }

    // ==================================
    // 21. 창 포커스 해제 시 선택 취소
    // ==================================

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && isDragging)
        {
            ClearSelection();
        }
    }
}