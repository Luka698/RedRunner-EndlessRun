using UnityEngine;
using RedRunner.Characters;

namespace RedRunner.Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class PatrolEnemy : MonoBehaviour
    {
        [Header("Movement")]
        [Tooltip("Tốc độ di chuyển trên mặt đất.")]
        [SerializeField] private float moveSpeed = 2f;

        [Tooltip("Enemy sẽ đi qua đi lại trong khoảng này (tính từ vị trí spawn).")]
        [SerializeField] private float patrolRadius = 3f;

        [Header("Ground Check")]
        [Tooltip("Layer của mặt đất (Ground).")]
        [SerializeField] private LayerMask groundLayer;

        [Tooltip("Khoảng cách raycast xuống dưới để kiểm tra còn mặt đất.")]
        [SerializeField] private float groundCheckDistance = 1f;

        [Tooltip("Offset raycast về phía trước để phát hiện sắp hết đất.")]
        [SerializeField] private float groundCheckForwardOffset = 0.5f;

        private Rigidbody2D rb;
        private Collider2D col;
        private Vector3 startPosition;
        private int direction = 1; // 1 = sang phải, -1 = sang trái

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();

            // Đảm bảo enemy đứng trên mặt đất, không là trigger
            col.isTrigger = false;
            startPosition = transform.position;
        }

        void Update()
        {
            // Chỉ chạy AI khi game đang chạy
            if (GameManager.Singleton == null || !GameManager.Singleton.gameRunning)
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }

            PatrolMove();
        }

        private void PatrolMove()
        {
            // Di chuyển ngang
            rb.velocity = new Vector2(moveSpeed * direction, rb.velocity.y);

            // Flip hướng hiển thị sprite (nếu cần)
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction);
            transform.localScale = scale;

            // 1) Giới hạn trong patrolRadius
            float offsetFromStart = transform.position.x - startPosition.x;
            if (offsetFromStart > patrolRadius && direction > 0)
            {
                direction = -1;
                return;
            }
            else if (offsetFromStart < -patrolRadius && direction < 0)
            {
                direction = 1;
                return;
            }

            // 2) Kiểm tra sắp hết đất → quay đầu
            Vector2 origin = new Vector2(
                transform.position.x + direction * groundCheckForwardOffset,
                transform.position.y + 0.1f
            );

            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, groundLayer);

#if UNITY_EDITOR
            Debug.DrawRay(origin, Vector2.down * groundCheckDistance, hit ? Color.green : Color.red);
#endif

            if (!hit)
            {
                // Trước mặt không còn ground → quay đầu
                direction *= -1;
            }
        }

        // Player chạm vào là chết (dùng Collision hoặc Trigger đều được)
        private void OnCollisionEnter2D(Collision2D collision)
        {
            Character character = collision.collider.GetComponent<Character>();
            if (character != null)
            {
                character.Die(true);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Character character = other.GetComponent<Character>();
            if (character != null)
            {
                character.Die(true);
            }
        }

        // Reset khi GameManager reset
        private void OnEnable()
        {
            GameManager.OnReset += HandleReset;
        }

        private void OnDisable()
        {
            GameManager.OnReset -= HandleReset;
        }

        private void HandleReset()
        {
            transform.position = startPosition;
            direction = 1;
            rb.velocity = Vector2.zero;
        }
    }
}
