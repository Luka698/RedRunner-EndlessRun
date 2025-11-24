using UnityEngine;

namespace RedRunner.UI
{
    public class UIHomeButton : MonoBehaviour
    {
        public void OnHomeClicked()
        {
            if (GameManager.Singleton == null)
            {
                Debug.LogWarning("UIHomeButton: GameManager.Singleton == null");
                return;
            }

            GameManager.Singleton.GoHome();
        }
    }
}
