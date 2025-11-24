using UnityEngine;

namespace RedRunner.UI
{
    public class UIReplayButton : MonoBehaviour
    {
        public void OnReplayClicked()
        {
            if (GameManager.Singleton == null)
            {
                Debug.LogWarning("UIReplayButton: GameManager.Singleton == null");
                return;
            }

            GameManager.Singleton.ReplayGame();
        }
    }
}
