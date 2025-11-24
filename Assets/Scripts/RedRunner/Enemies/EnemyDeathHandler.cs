using RedRunner;
using RedRunner.Characters;
using UnityEngine;

public class EnemyDeathHandler : MonoBehaviour
{
    private void Update()
    {
        if (GameManager.Singleton.gameRunning == false)
        {
            GetComponent<Collider2D>().enabled = false;   // Tắt va chạm
            GetComponent<Rigidbody2D>().velocity = Vector2.zero; // Dừng chuyển động
        }
    }
}
