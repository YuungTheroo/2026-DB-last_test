using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;

public class RankingManager : MonoBehaviour
{
    // ==================================
    // 1. 서버 설정
    // ==================================

    [Header("Server Settings")]
    [SerializeField] private string serverURL =
        "http://127.0.0.1:5000";

    // ==================================
    // 2. UI 설정
    // ==================================

    [Header("Ranking UI")]
    [SerializeField] private TMP_Text rankingText;
    [SerializeField] private TMP_Text statusText;

    [SerializeField] private Button retryButton;
    [SerializeField] private Button restartButton;

    // ==================================
    // 3. 내부 변수
    // ==================================

    private ScoreData currentResult;

    private bool isSaved;
    private bool isBusy;

    // ==================================
    // 4. JSON 데이터 클래스
    // ==================================

    [Serializable]
    public class ScoreData
    {
        public string player_name;
        public int score;
        public int play_time;
    }

    [Serializable]
    public class RankingData
    {
        public int rank_position;
        public string player_name;
        public string game_name;
        public int game_score;
        public string play_time;
    }

    [Serializable]
    public class RankingResponse
    {
        public RankingData[] rankings;
    }

    // ==================================
    // 5. 게임 종료 시 실행
    // ==================================

    public void ShowRanking(
        string playerName,
        int score,
        int playTime)
    {
        if (isBusy)
            return;

        currentResult = new ScoreData();

        currentResult.player_name = playerName;
        currentResult.score = score;
        currentResult.play_time = playTime;

        isSaved = false;

        rankingText.text = "Loading...";
        statusText.text = "";

        StartCoroutine(SaveAndLoad());
    }

    // ==================================
    // 6. 점수 저장 및 랭킹 조회
    // ==================================

    private IEnumerator SaveAndLoad()
    {
        SetBusy(true);

        if (!isSaved)
        {
            statusText.text = "Saving score...";

            yield return StartCoroutine(
                SaveScore()
            );
        }

        yield return StartCoroutine(
            FetchRanking()
        );

        yield return StartCoroutine(
            FetchResults()
        );

        SetBusy(false);
    }

    // ==================================
    // 7. 경기 결과 저장
    // ==================================

    private IEnumerator SaveScore()
    {
        string json =
            JsonUtility.ToJson(currentResult);

        byte[] body =
            Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request =
            new UnityWebRequest(
                serverURL + "/score",
                "POST"
            ))
        {
            request.uploadHandler =
                new UploadHandlerRaw(body);

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.timeout = 10;

            yield return request.SendWebRequest();

            // 저장 실패
            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                statusText.text =
                    "Save not confirmed. Check server.";

                Debug.LogError(
                    request.error + "\n" +
                    request.downloadHandler.text
                );

                yield break;
            }

            // 저장 성공
            isSaved = true;

            statusText.text =
                "Score saved successfully.";

            Debug.Log(
                "Save Result : " +
                request.downloadHandler.text
            );
        }
    }

    // ==================================
    // 8. 상위 5명 랭킹 조회
    // ==================================

    private IEnumerator FetchRanking()
    {
        using (UnityWebRequest request =
            UnityWebRequest.Get(
                serverURL + "/ranking?game_id=1"
            ))
        {
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                rankingText.text =
                    "Ranking unavailable.";

                if (isSaved)
                {
                    statusText.text =
                        "Saved, but ranking load failed.";
                }

                Debug.LogError(request.error);

                yield break;
            }

            DisplayRanking(
                request.downloadHandler.text
            );
        }
    }

    // ==================================
    // 9. 랭킹 화면 출력
    // ==================================

    private void DisplayRanking(string json)
    {
        RankingResponse response;

        try
        {
            response =
                JsonUtility.FromJson<RankingResponse>(
                    json
                );
        }
        catch (Exception error)
        {
            rankingText.text =
                "Invalid ranking data.";

            Debug.LogError(error.Message);

            return;
        }

        if (response == null ||
            response.rankings == null ||
            response.rankings.Length == 0)
        {
            rankingText.text =
                "No ranking data.";

            return;
        }

        StringBuilder builder =
            new StringBuilder();

        foreach (RankingData player
            in response.rankings)
        {
            builder.AppendLine(
                player.rank_position + ".    " +
                player.player_name + "    " +
                player.game_name + "    " +
                player.game_score + " PT    " +
                player.play_time
            );
        }

        rankingText.text = builder.ToString();

        if (isSaved)
        {
            statusText.text =
                "Score saved successfully.";
        }
    }

    // ==================================
    // 10. 전체 경기 결과 조회
    // ==================================

    private IEnumerator FetchResults()
    {
        using (UnityWebRequest request =
            UnityWebRequest.Get(
                serverURL + "/results?game_id=1"
            ))
        {
            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);

                yield break;
            }

            Debug.Log(
                "All Game Results :\n" +
                request.downloadHandler.text
            );
        }
    }

    // ==================================
    // 11. 저장 재시도 및 새로고침
    // ==================================

    public void Retry()
    {
        if (isBusy || currentResult == null)
            return;

        StartCoroutine(SaveAndLoad());
    }

    // ==================================
    // 12. 버튼 상태 변경
    // ==================================

    private void SetBusy(bool busy)
    {
        isBusy = busy;

        retryButton.interactable = !busy;
        restartButton.interactable = !busy;
    }
}