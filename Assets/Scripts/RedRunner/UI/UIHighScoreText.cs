using UnityEngine;
using UnityEngine.UI;

namespace RedRunner.UI
{
    public class UIHighScoreText : Text
    {
        protected override void Awake()
        {
            base.Awake();
            GameManager.OnScoreChanged += GameManager_OnScoreChanged;

            // Nếu muốn, có thể set mặc định
            text = "High Score: 0";
        }

        void OnDestroy()
        {
            GameManager.OnScoreChanged -= GameManager_OnScoreChanged;
        }

        void GameManager_OnScoreChanged(float newScore, float highScore, float lastScore)
        {
            int hsInt = Mathf.FloorToInt(highScore);
            text = "High Score: " + hsInt;
        }
    }
}
