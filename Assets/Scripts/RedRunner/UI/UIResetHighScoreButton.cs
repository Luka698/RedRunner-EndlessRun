using UnityEngine;

namespace RedRunner.UI
{
    public class UIResetHighScoreButton : MonoBehaviour
    {
        public void OnResetHighScoreClicked()
        {
            if (GameManager.Singleton != null)
            {
                GameManager.Singleton.ResetHighScore();
            }
            else
            {
                Debug.LogWarning("UIResetHighScoreButton: GameManager.Singleton == null");
            }
        }
    }
}
