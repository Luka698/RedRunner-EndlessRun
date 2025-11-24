using UnityEngine;
using UnityEngine.UI;

namespace RedRunner.UI
{
    public class UIScoreText : Text
    {
        protected override void Awake()
        {
            base.Awake();

            GameManager.OnScoreChanged += GameManager_OnScoreChanged;
            GameManager.OnReset += GameManager_OnReset;

            // Khởi tạo text lần đầu
            UpdateText(0f, 0f, 0f);
        }

        void OnDestroy()
        {
            GameManager.OnScoreChanged -= GameManager_OnScoreChanged;
            GameManager.OnReset -= GameManager_OnReset;
        }

        void GameManager_OnReset()
        {
            UpdateText(0f, 0f, 0f);
        }

        void GameManager_OnScoreChanged(float newScore, float highScore, float lastScore)
        {
            UpdateText(newScore, highScore, lastScore);
        }

        private void UpdateText(float newScore, float highScore, float lastScore)
        {
            if (GameManager.Singleton == null)
            {
                text = "Score: 0\nDistance: 0 m";
                return;
            }

            int scoreInt = Mathf.FloorToInt(GameManager.Singleton.Score);
            int distInt = Mathf.FloorToInt(GameManager.Singleton.Distance);

            // 2 dòng: Score + Distance
            text = "Score: " + scoreInt + "\nDistance: " + distInt + " m";
        }
    }
}
