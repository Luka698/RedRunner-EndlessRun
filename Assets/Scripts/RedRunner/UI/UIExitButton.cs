using UnityEngine;

namespace RedRunner.UI
{
    public class UIExitButton : MonoBehaviour
    {
        // Hàm này sẽ được gọi khi bấm nút Exit
        public void OnExitClicked()
        {
            if (GameManager.Singleton != null)
            {
                GameManager.Singleton.ExitGame();
            }
            else
            {
                // Phòng trường hợp Singleton null vẫn thoát được
                Application.Quit();
            }

#if UNITY_EDITOR
            // Trong Editor thì Application.Quit() không thoát,
            // nên ta stop luôn Play Mode cho dễ test
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
