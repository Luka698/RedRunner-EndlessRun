using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RedRunner.UI;
using System.Linq;

namespace RedRunner
{
    public enum UIScreenInfo
    {
        LOADING_SCREEN,
        START_SCREEN,
        END_SCREEN,
        PAUSE_SCREEN,
        IN_GAME_SCREEN
    }

    public class UIManager : MonoBehaviour
    {

        private static UIManager m_Singleton;

        public static UIManager Singleton
        {
            get
            {
                return m_Singleton;
            }
        }

        [SerializeField]
        private List<UIScreen> m_Screens;
        private UIScreen m_ActiveScreen;
        private UIWindow m_ActiveWindow;
        [SerializeField]
        private Texture2D m_CursorDefaultTexture;
        [SerializeField]
        private Texture2D m_CursorClickTexture;
        [SerializeField]
        private float m_CursorHideDelay = 1f;

        public List<UIScreen> UISCREENS
        {
            get
            {
                return m_Screens;
            }
        }

        public UIScreen GetUIScreen(UIScreenInfo screenInfo)
        {
            return m_Screens.Find(el => el.ScreenInfo == screenInfo);
        }

        void Awake()
        {
            if (m_Singleton != null)
            {
                Destroy(gameObject);
                return;
            }

            m_Singleton = this;
            Cursor.SetCursor(m_CursorDefaultTexture, Vector2.zero, CursorMode.Auto);

            // 🔥 Quan trọng: khi scene vừa load, tắt tất cả screen (kể cả Loading)
            CloseAllScreens();
        }

        // ❌ Không auto Init nữa, để GameManager quyết định
        void Start()
        {
            // empty
        }

        /// <summary>
        /// Được GameManager.Init() gọi ở lần mở game đầu tiên
        /// -> Mở màn LOADING, sau đó GameManager.Load() sẽ mở START_SCREEN.
        /// </summary>
        public void Init()
        {
            var loadingScreen = GetUIScreen(UIScreenInfo.LOADING_SCREEN);
            OpenScreen(loadingScreen);
        }

        void Update()
        {
            if (Input.GetButtonDown("Cancel"))
            {
                var pauseScreen = GetUIScreen(UIScreenInfo.PAUSE_SCREEN);
                var ingameScreen = GetUIScreen(UIScreenInfo.IN_GAME_SCREEN);

                if (!pauseScreen.IsOpen)
                {
                    if (m_ActiveScreen == ingameScreen)
                    {
                        if (IsAsScreenOpen())
                            CloseAllScreens();

                        OpenScreen(pauseScreen);
                        GameManager.Singleton.StopGame();
                    }
                }
                else
                {
                    if (m_ActiveScreen == pauseScreen)
                    {
                        CloseScreen(pauseScreen);
                        OpenScreen(ingameScreen);
                        GameManager.Singleton.ResumeGame();
                    }
                }
            }

            if (Input.GetMouseButtonDown(0))
            {
                Cursor.SetCursor(m_CursorClickTexture, Vector2.zero, CursorMode.Auto);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                Cursor.SetCursor(m_CursorDefaultTexture, Vector2.zero, CursorMode.Auto);
            }
        }

        public void OpenWindow(UIWindow window)
        {
            window.Open();
            m_ActiveWindow = window;
        }

        public void CloseWindow(UIWindow window)
        {
            if (m_ActiveWindow == window)
            {
                m_ActiveWindow = null;
            }
            window.Close();
        }

        public void CloseActiveWindow()
        {
            if (m_ActiveWindow != null)
            {
                CloseWindow(m_ActiveWindow);
            }
        }

        public void OpenScreen(UIScreen screen)
        {
            if (screen == null) return;

            CloseAllScreens();
            screen.UpdateScreenStatus(true);
            m_ActiveScreen = screen;
        }

        public void CloseScreen(UIScreen screen)
        {
            if (screen == null) return;

            if (m_ActiveScreen == screen)
            {
                m_ActiveScreen = null;
            }
            screen.UpdateScreenStatus(false);
        }

        public void CloseAllScreens()
        {
            if (m_Screens == null) return;

            foreach (var screen in m_Screens)
            {
                if (screen != null)
                {
                    screen.UpdateScreenStatus(false);
                }
            }
            m_ActiveScreen = null;
        }

        bool IsAsScreenOpen()
        {
            if (m_Screens == null) return false;

            foreach (var screen in m_Screens)
            {
                if (screen != null && screen.IsOpen)
                    return true;
            }

            return false;
        }
    }

}
