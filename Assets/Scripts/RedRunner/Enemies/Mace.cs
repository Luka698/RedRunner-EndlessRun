using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using RedRunner.Characters;
using RedRunner.Utilities;

namespace RedRunner.Enemies
{

    public class Mace : Enemy
    {

        [SerializeField]
        protected Collider2D m_Collider2D;
        [SerializeField]
        protected Animator m_Animator;
        [SerializeField]
        protected PathFollower m_PathFollower;
        [SerializeField]
        protected float m_MaulSpeed = 0.5f;
        [SerializeField]
        protected float m_MaulScale = 0.8f;
        [SerializeField]
        protected ParticleSystem m_ParticleSystem;

        public override Collider2D Collider2D
        {
            get
            {
                return m_Collider2D;
            }
        }

        protected virtual void Awake()
        {
            GameManager.OnReset += Reset;
        }

        protected virtual void OnDestroy()
        {
            GameManager.OnReset -= Reset;
        }

        void Reset()
        {
            // An toàn khi replay: check null trước khi dùng
            if (m_Animator != null)
            {
                m_Animator.SetTrigger("Reset");
            }

            if (m_PathFollower != null)
            {
                m_PathFollower.Stopped = false;
            }
        }

        void OnCollisionEnter2D(Collision2D collision2D)
        {
            // Không có contact nào thì thôi
            if (collision2D == null || collision2D.contactCount == 0)
            {
                return;
            }

            Vector2 position = collision2D.contacts[0].point;
            Character character = collision2D.collider.GetComponent<Character>();

            bool pressable = false;

            // Nếu chưa gán PathFollower thì bỏ qua phần xét hướng va chạm
            if (m_PathFollower != null)
            {
                Vector2 vel = m_PathFollower.Velocity;

                for (int i = 0; i < collision2D.contacts.Length; i++)
                {
                    if (!pressable)
                    {
                        Vector2 n = collision2D.contacts[i].normal;

                        pressable =
                            // đập từ trên xuống
                            ((n.y >= 0.8f && n.y <= 1f) && vel.y > m_MaulSpeed) ||
                            // đập từ dưới lên
                            ((n.y <= -0.8f && n.y >= -1f) && vel.y < m_MaulSpeed) ||
                            // đập từ trái sang phải
                            ((n.x >= 0.8f && n.x <= 1f) && vel.x < m_MaulSpeed) ||
                            // đập từ phải sang trái
                            ((n.x <= -0.8f && n.x >= -1f) && vel.x > m_MaulSpeed);
                    }
                    else
                    {
                        break;
                    }
                }
            }

            // Đập trúng nền / box không phải player
            if (pressable && character == null && !collision2D.collider.CompareTag("Player"))
            {
                Slam(position);
            }

            // Đập trúng nhân vật
            if (character != null && character.IsDead != null && !character.IsDead.Value)
            {
                if (pressable)
                {
                    Slam(position);
                    Vector3 scale = character.transform.localScale;
                    scale.y = m_MaulScale;
                    character.transform.localScale = scale;
                }
                Kill(character);
            }

            // Camera shake cũ:
            // Camera.main.GetComponent<CameraControl>().Shake(3f, 30, 300f);
        }

        public virtual void Slam(Vector3 position)
        {
            if (AudioManager.Singleton != null)
            {
                AudioManager.Singleton.PlayMaceSlamSound(transform.position);
            }

            if (m_ParticleSystem != null)
            {
                ParticleSystem particle = Instantiate<ParticleSystem>(
                    m_ParticleSystem,
                    position,
                    m_ParticleSystem.transform.rotation
                );
                Destroy(particle.gameObject, particle.main.duration);
            }
        }

        public override void Kill(Character target)
        {
            if (m_PathFollower != null)
            {
                m_PathFollower.Stopped = true;
            }

            if (target != null)
            {
                target.Die(true);
            }

            if (m_Animator != null)
            {
                m_Animator.SetTrigger("Smile");
            }

            if (AudioManager.Singleton != null)
            {
                AudioManager.Singleton.PlaySpikeSound(transform.position);
            }
        }

    }

}
