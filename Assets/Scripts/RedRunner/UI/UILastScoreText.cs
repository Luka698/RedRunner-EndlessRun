using UnityEngine;
using UnityEngine.UI;

namespace RedRunner.UI
{
    public class UILastScoreText : Text
    {
        protected override void Awake()
        {
            GameManager.OnScoreChanged += GameManager_OnScoreChanged;
            base.Awake();
        }

        void OnDestroy()
        {
            GameManager.OnScoreChanged -= GameManager_OnScoreChanged;
        }

        void GameManager_OnScoreChanged(float newScore, float highScore, float lastScore)
        {
            // Nếu game vẫn đang chạy thì ẩn text
            if (GameManager.Singleton != null && GameManager.Singleton.gameRunning)
            {
                text = "";
                return;
            }

            int lastScoreInt = Mathf.FloorToInt(lastScore);
            text = "Score: " + lastScoreInt.ToString();
        }
    }
}
