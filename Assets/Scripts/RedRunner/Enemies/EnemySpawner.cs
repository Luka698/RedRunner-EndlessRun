using UnityEngine;
using RedRunner.Characters;

namespace RedRunner.Enemies
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Nhân vật chính (RedCharacter)")]
        [SerializeField] private Character player;

        [Tooltip("Prefab Enemy (đã có PatrolEnemy gắn sẵn)")]
        [SerializeField] private GameObject enemyPrefab;

        [Tooltip("Layer của mặt đất (ground)")]
        [SerializeField] private LayerMask groundLayer;

        [Header("Spawn Settings")]
        [Tooltip("Mỗi khi player đi thêm từng này mét sẽ thử spawn 1 enemy.")]
        [SerializeField] private float spawnDistanceStep = 15f;

        [Tooltip("Spawn enemy cách trước mặt player tối thiểu từng này mét.")]
        [SerializeField] private float minSpawnAhead = 8f;

        [Tooltip("Spawn enemy cách trước mặt player tối đa từng này mét.")]
        [SerializeField] private float maxSpawnAhead = 18f;

        [Tooltip("Khoảng ground tối thiểu cần có để spawn (tránh chỗ quá ngắn).")]
        [SerializeField] private float minGroundWidth = 3f;

        [Tooltip("Offset đặt enemy cao hơn mặt đất bao nhiêu.")]
        [SerializeField] private float spawnHeightOffset = 0.5f;

        private float nextSpawnDistance = 0f;

        void Start()
        {
            if (player == null)
            {
                // Tự tìm player trong scene nếu chưa gán
                player = FindObjectOfType<Character>();
            }

            if (player != null)
            {
                // Spawn đầu tiên sau khi đi được 1 đoạn
                nextSpawnDistance = GameManager.Singleton != null ? GameManager.Singleton.Distance + spawnDistanceStep : spawnDistanceStep;
            }
        }

        void Update()
        {
            if (GameManager.Singleton == null || !GameManager.Singleton.gameRunning)
            {
                return;
            }

            if (player == null)
            {
                return;
            }

            float currentDistance = GameManager.Singleton.Distance;

            // Khi player đã chạy vượt qua mốc nextSpawnDistance → thử spawn
            if (currentDistance >= nextSpawnDistance)
            {
                TrySpawnEnemyAhead();
                nextSpawnDistance = currentDistance + spawnDistanceStep;
            }
        }

        private void TrySpawnEnemyAhead()
        {
            if (enemyPrefab == null || player == null)
            {
                return;
            }

            // Chọn ngẫu nhiên một vị trí X phía trước player
            float aheadOffset = Random.Range(minSpawnAhead, maxSpawnAhead);
            float spawnX = player.transform.position.x + aheadOffset;

            // Raycast từ trên xuống để tìm mặt đất tại vị trí spawnX
            float rayStartY = player.transform.position.y + 10f;
            Vector2 rayOrigin = new Vector2(spawnX, rayStartY);
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, 30f, groundLayer);

#if UNITY_EDITOR
            Debug.DrawRay(rayOrigin, Vector2.down * 30f, hit ? Color.green : Color.red, 1f);
#endif

            if (!hit)
            {
                // Không có ground dưới vị trí này → bỏ qua
                return;
            }

            // Kiểm tra độ rộng ground quanh vị trí đó
            if (!HasEnoughGroundWidth(hit.point, minGroundWidth))
            {
                // Ground quá ngắn / sát mép → không spawn
                return;
            }

            // Tính vị trí spawn: đứng trên mặt đất 1 đoạn
            Vector3 spawnPos = hit.point;
            spawnPos.y += spawnHeightOffset;

            Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
        }

        /// <summary>
        /// Kiểm tra quanh điểm hit có đủ bề rộng mặt đất không.
        /// </summary>
        private bool HasEnoughGroundWidth(Vector2 centerPoint, float requiredWidth)
        {
            float half = requiredWidth / 2f;

            // Ray trái
            Vector2 leftOrigin = new Vector2(centerPoint.x - half, centerPoint.y + 0.5f);
            RaycastHit2D leftHit = Physics2D.Raycast(leftOrigin, Vector2.down, 2f, groundLayer);

            // Ray phải
            Vector2 rightOrigin = new Vector2(centerPoint.x + half, centerPoint.y + 0.5f);
            RaycastHit2D rightHit = Physics2D.Raycast(rightOrigin, Vector2.down, 2f, groundLayer);

#if UNITY_EDITOR
            Debug.DrawRay(leftOrigin, Vector2.down * 2f, leftHit ? Color.green : Color.yellow, 1f);
            Debug.DrawRay(rightOrigin, Vector2.down * 2f, rightHit ? Color.green : Color.yellow, 1f);
#endif

            // Chỉ spawn nếu cả trái và phải đều có ground
            return leftHit && rightHit;
        }
    }
}
