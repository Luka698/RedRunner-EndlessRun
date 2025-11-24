using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

using BayatGames.SaveGameFree;
using BayatGames.SaveGameFree.Serializers;

using RedRunner.Characters;
using RedRunner.Collectables;
using RedRunner.TerrainGeneration;
using RedRunner.Utilities;
using RedRunner.UI;

namespace RedRunner
{
    public sealed class GameManager : MonoBehaviour
    {
        public delegate void AudioEnabledHandler(bool active);
        public delegate void ScoreHandler(float newScore, float highScore, float lastScore);
        public delegate void ResetHandler();

        public static event ResetHandler OnReset;
        public static event ScoreHandler OnScoreChanged;
        public static event AudioEnabledHandler OnAudioEnabled;

        private static GameManager m_Singleton;

        // Cờ: nếu true → sau khi reload scene sẽ tự vào game luôn (Replay)
        public static bool s_AutoStartAfterReload = false;

        public static GameManager Singleton
        {
            get { return m_Singleton; }
        }

        [SerializeField]
        private Character m_MainCharacter;

        [SerializeField]
        [TextArea(3, 30)]
        private string m_ShareText;

        [SerializeField]
        private string m_ShareUrl;

        // ===================== SCORING CONFIG =====================
        [Header("Scoring Settings")]
        [Tooltip("Đi được 1 mét (1 đơn vị Unity) sẽ cộng bao nhiêu điểm.")]
        [SerializeField]
        private float m_DistanceScoreFactor = 100f;  // 1m = 100 điểm

        [Tooltip("Mỗi 1 xu sẽ cộng bao nhiêu điểm.")]
        [SerializeField]
        private int m_CoinScoreValue = 100;          // 1 coin = 100 điểm

        [Header("Speed Settings")]
        [Tooltip("Mỗi 1 điểm sẽ làm tăng bao nhiêu hệ số tốc độ.")]
        [SerializeField]
        private float m_SpeedPerPoint = 0.001f;

        [Tooltip("Giới hạn hệ số tốc độ tối đa (VD: 3 => gấp 3 lần tốc độ cơ bản).")]
        [SerializeField]
        private float m_MaxSpeedMultiplier = 3f;

        private float m_StartScoreX = 0f;
        private float m_HighScore = 0f;
        private float m_LastScore = 0f;
        private float m_Score = 0f;
        private float m_Distance = 0f;   // quãng đường đã chạy (m)

        private bool m_GameStarted = false;
        private bool m_GameRunning = false;
        private bool m_AudioEnabled = true;

        /// <summary>
        /// Coin gameplay (không cộng dồn giữa các lần chơi).
        /// </summary>
        public Property<int> m_Coin = new Property<int>(0);

        #region Getters

        public bool gameStarted
        {
            get { return m_GameStarted; }
        }

        public bool gameRunning
        {
            get { return m_GameRunning; }
        }

        public bool audioEnabled
        {
            get { return m_AudioEnabled; }
        }

        /// <summary>
        /// Tổng điểm hiện tại (distance + coin).
        /// </summary>
        public float Score
        {
            get { return m_Score; }
        }

        /// <summary>
        /// Quãng đường đã chạy (m) – dùng cho UI.
        /// </summary>
        public float Distance
        {
            get { return m_Distance; }
        }

        /// <summary>
        /// Hệ số dùng cho UI (Score -> Distance nếu cần).
        /// </summary>
        public float DISTANCE_SCORE_FACTOR
        {
            get { return m_DistanceScoreFactor; }
        }

        /// <summary>
        /// Hệ số tăng tốc dựa trên điểm (được RedCharacter dùng).
        /// </summary>
        public float SpeedMultiplier
        {
            get
            {
                float baseMult = 1f + m_Score * m_SpeedPerPoint;
                return Mathf.Clamp(baseMult, 1f, m_MaxSpeedMultiplier);
            }
        }

        #endregion

        void Awake()
        {
            if (m_Singleton != null)
            {
                Destroy(gameObject);
                return;
            }

            SaveGame.Serializer = new SaveGameBinarySerializer();
            m_Singleton = this;
            m_Score = 0f;
            m_Distance = 0f;
            m_Coin.Value = 0;

            // ========== LOAD AUDIO ENABLED ==========
            if (SaveGame.Exists("audioEnabled"))
            {
                try
                {
                    SetAudioEnabled(SaveGame.Load<bool>("audioEnabled"));
                }
                catch (Exception e)
                {
                    Debug.LogWarning("SaveGame: lỗi load 'audioEnabled', reset về true.\n" + e);
                    SetAudioEnabled(true);
                }
            }
            else
            {
                SetAudioEnabled(true);
            }

            // ========== LOAD LAST SCORE ==========
            if (SaveGame.Exists("lastScore"))
            {
                try
                {
                    m_LastScore = SaveGame.Load<float>("lastScore");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("SaveGame: lỗi load 'lastScore', reset về 0.\n" + e);
                    m_LastScore = 0f;
                }
            }
            else
            {
                m_LastScore = 0f;
            }

            // ========== LOAD HIGH SCORE ==========
            if (SaveGame.Exists("highScore"))
            {
                try
                {
                    m_HighScore = SaveGame.Load<float>("highScore");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("SaveGame: lỗi load 'highScore', reset về 0.\n" + e);
                    m_HighScore = 0f;
                }
            }
            else
            {
                m_HighScore = 0f;
            }
        }

        void UpdateDeathEvent(bool isDead)
        {
            if (isDead)
            {
                StartCoroutine(DeathCrt());
            }
            else
            {
                StopCoroutine("DeathCrt");
            }
        }

        IEnumerator DeathCrt()
        {
            // Lưu lại lastScore & cập nhật highScore nếu cần
            m_LastScore = m_Score;
            if (m_Score > m_HighScore)
            {
                m_HighScore = m_Score;
            }

            // ✅ Lưu ngay ra file để lần replay sau đọc đúng
            SaveScoresToDisk();

            // Đợi 1.5s cho animation chết
            yield return new WaitForSecondsRealtime(1.5f);

            // Dừng game trước
            EndGame();

            // Bắn event sau khi game đã dừng -> UI EndScreen nhận đúng trạng thái
            if (OnScoreChanged != null)
            {
                OnScoreChanged(m_Score, m_HighScore, m_LastScore);
            }

            // Mở màn hình END
            var endScreen = UIManager.Singleton.GetUIScreen(UIScreenInfo.END_SCREEN);
            if (endScreen != null)
            {
                UIManager.Singleton.OpenScreen(endScreen);
            }
        }

        private void Start()
        {
            m_MainCharacter.IsDead.AddEventAndFire(UpdateDeathEvent, this);

            // Mốc start là vị trí ban đầu của nhân vật
            m_StartScoreX = m_MainCharacter.transform.position.x;

            // Nếu vừa bấm Replay → sau khi reload Scene
            if (s_AutoStartAfterReload)
            {
                s_AutoStartAfterReload = false;

                // Không reset terrain / enemy nữa, vì scene mới đã sạch
                StartGame();

                var inGame = UIManager.Singleton.GetUIScreen(UIScreenInfo.IN_GAME_SCREEN);
                if (inGame != null)
                {
                    UIManager.Singleton.OpenScreen(inGame);
                }
            }
            else
            {
                // Flow bình thường: Loading -> Start
                Init();
            }
        }

        public void Init()
        {
            EndGame();
            UIManager.Singleton.Init();
            StartCoroutine(Load());
        }

        void Update()
        {
            if (m_GameRunning)
            {
                // Quãng đường chạy được kể từ mốc start hiện tại (đơn vị ~ mét)
                float rawDistance = Mathf.Max(
                    0f,
                    m_MainCharacter.transform.position.x - m_StartScoreX
                );
                m_Distance = rawDistance;

                // Điểm từ quãng đường (1m = m_DistanceScoreFactor điểm)
                float distanceScore = Mathf.Floor(m_Distance) * m_DistanceScoreFactor;

                // Điểm từ coin
                float coinScore = m_Coin.Value * m_CoinScoreValue;

                float newScore = distanceScore + coinScore;

                if (!Mathf.Approximately(newScore, m_Score))
                {
                    m_Score = newScore;
                    if (OnScoreChanged != null)
                    {
                        OnScoreChanged(m_Score, m_HighScore, m_LastScore);
                    }
                }
            }
        }

        IEnumerator Load()
        {
            var startScreen = UIManager.Singleton.GetUIScreen(UIScreenInfo.START_SCREEN);
            yield return new WaitForSecondsRealtime(3f);
            if (startScreen != null)
            {
                UIManager.Singleton.OpenScreen(startScreen);
            }
        }

        void OnApplicationQuit()
        {
            // Lưu lần cuối cho chắc
            SaveScoresToDisk();
        }

        // ====================== SAVE / LOAD HELPERS ======================
        private void SaveScoresToDisk()
        {
            try
            {
                SaveGame.Save<float>("lastScore", m_LastScore);
                SaveGame.Save<float>("highScore", m_HighScore);
            }
            catch (Exception e)
            {
                Debug.LogWarning("SaveGame: lỗi khi save điểm.\n" + e);
            }
        }

        // ====================== BASIC GAME FLOW ======================

        public void ExitGame()
        {
            Application.Quit();
        }

        public void ToggleAudioEnabled()
        {
            SetAudioEnabled(!m_AudioEnabled);
        }

        public void SetAudioEnabled(bool active)
        {
            m_AudioEnabled = active;
            AudioListener.volume = active ? 1f : 0f;
            if (OnAudioEnabled != null)
            {
                OnAudioEnabled(active);
            }
        }

        public void StartGame()
        {
            m_GameStarted = true;
            ResumeGame();
        }

        public void StopGame()
        {
            m_GameRunning = false;
            Time.timeScale = 0f;
        }

        public void ResumeGame()
        {
            m_GameRunning = true;
            Time.timeScale = 1f;
        }

        public void EndGame()
        {
            m_GameStarted = false;
            StopGame();
        }

        public void RespawnMainCharacter()
        {
            RespawnCharacter(m_MainCharacter);
        }

        public void RespawnCharacter(Character character)
        {
            Block block = TerrainGenerator.Singleton.GetCharacterBlock();
            if (block != null)
            {
                Vector3 position = block.transform.position;
                position.y += 2.56f;
                position.x += 1.28f;
                character.transform.position = position;
                character.Reset();

                // Nếu dùng respawn giữa chừng thì reset lại mốc distance
                m_StartScoreX = character.transform.position.x;
                m_Distance = 0f;
                m_Score = 0f;
                m_Coin.Value = 0;

                if (OnScoreChanged != null)
                {
                    OnScoreChanged(m_Score, m_HighScore, m_LastScore);
                }
            }
        }

        public void Reset()
        {
            // Mỗi lần chơi mới → reset điểm, coin, distance
            m_Score = 0f;
            m_Distance = 0f;
            m_Coin.Value = 0;

            if (OnReset != null)
            {
                OnReset();  // Terrain, enemies, coin, v.v… tự reset qua event
            }

            if (OnScoreChanged != null)
            {
                OnScoreChanged(m_Score, m_HighScore, m_LastScore);
            }
        }

        // ====================== RESET HIGH SCORE ======================

        /// <summary>
        /// Gọi từ nút Reset High Score ở Start Screen.
        /// Chỉ reset điểm lưu trữ (highScore, lastScore, coin), không reset map/gameplay.
        /// </summary>
        public void ResetHighScore()
        {
            m_HighScore = 0f;
            m_LastScore = 0f;
            m_Score = 0f;
            m_Distance = 0f;
            m_Coin.Value = 0;

            // Lưu vào file để lần mở game / reload scene sau không còn giá trị cũ
            try
            {
                SaveGame.Save<float>("highScore", 0f);
                SaveGame.Save<float>("lastScore", 0f);
                SaveGame.Save<int>("coin", 0);
            }
            catch (Exception e)
            {
                Debug.LogWarning("SaveGame: lỗi khi reset điểm.\n" + e);
            }

            // Cập nhật lại UI (HighScoreText, ScoreText, v.v.)
            if (OnScoreChanged != null)
            {
                OnScoreChanged(m_Score, m_HighScore, m_LastScore);
            }

            Debug.Log("✔ High Score đã được reset về 0.");
        }

        // ====================== REPLAY / HOME ======================

        public void ReplayGame()
        {
            s_AutoStartAfterReload = true;
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.buildIndex);
        }

        public void GoHome()
        {
            s_AutoStartAfterReload = false;
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.buildIndex);
        }

        // ====================== SHARE ======================

        public void ShareOnTwitter()
        {
            Share("https://twitter.com/intent/tweet?text={0}&url={1}");
        }

        public void ShareOnGooglePlus()
        {
            Share("https://plus.google.com/share?text={0}&href={1}");
        }

        public void ShareOnFacebook()
        {
            Share("https://www.facebook.com/sharer/sharer.php?u={1}");
        }

        public void Share(string url)
        {
            Application.OpenURL(string.Format(url, m_ShareText, m_ShareUrl));
        }

        [System.Serializable]
        public class LoadEvent : UnityEvent
        {

        }

    }

}
