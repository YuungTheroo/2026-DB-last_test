using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Apple : MonoBehaviour
{
    // 컴포넌트
    [SerializeField] private Image appleImage;
    [SerializeField] private TMP_Text numberText;

    // 사과의 숫자
    public int Number { get; private set; }

    // 사과의 제거 여부
    public bool IsRemoved { get; private set; }

    // 사과의 RectTransform 반환
    public RectTransform Rect
    {
        get { return (RectTransform)transform; }
    }

    // 사과 초기화
    public void Initialize(int number)
    {
        Number = number;
        IsRemoved = false;

        numberText.text = Number.ToString();

        appleImage.enabled = true;
        numberText.enabled = true;

        SetSelected(false);
    }

    // 사과 선택 상태 변경
    public void SetSelected(bool selected)
    {
        if (IsRemoved)
            return;

        if (selected)
            numberText.color = Color.yellow;
        else
            numberText.color = Color.white;
    }

    // 사과 제거
    public void Remove()
    {
        IsRemoved = true;

        appleImage.enabled = false;
        numberText.enabled = false;
    }
}