using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class Bullet : BaseProjectile
    {
        private static readonly Plane[] m_frustumPlanes = new Plane[6];

        [SerializeField] private string m_targetTag;

        private Camera m_mainCamera;
        private float m_finalDamage;

        public override void Initialize(ProjectileDefinition definition, GameObject owner, float attackPower)
        {
            base.Initialize(definition, owner, attackPower);
            m_finalDamage = CalculateFinalDamage();
            AimAtPlayer();
        }

        private void AimAtPlayer()
        {
            if (m_targetTag != Const.PLAYER_TAG)
            {
                return;
            }
            Transform playerTransform = GetPlayerTransform();
            if (playerTransform == null)
            {
                return;
            }
            Vector3 direction = playerTransform.position - transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private Transform GetPlayerTransform()
        {
            Player player = SpawnController.Instance != null ? SpawnController.Instance.CurrentPlayer : null;
            if (player != null && player.gameObject.activeInHierarchy)
            {
                var health = player.GetComponent<IDamageable>();
                if (health == null || !health.IsDead)
                {
                    return player.transform;
                }
                return null;
            }
            GameObject playerObj = GameObject.FindGameObjectWithTag(Const.PLAYER_TAG);
            if (playerObj != null && playerObj.activeInHierarchy)
            {
                var health = playerObj.GetComponentInParent<IDamageable>();
                if (health == null || !health.IsDead)
                {
                    return playerObj.transform;
                }
            }
            return null;
        }

        // Sát thương cuối tạm thời tính bằng chỉ số attack của Player + chỉ số damage của Projectile
        private float CalculateFinalDamage()
        {
            return Mathf.Max(0f, attackPower + damage);
        }    

        protected override void ApplyDamage(GameObject target)
        {
            var damageable = target.GetComponentInParent<IDamageable>();
            if (damageable == null || damageable.IsDead)
            {
                return;
            }
            damageable.TakeDamage(m_finalDamage);
        }

        protected override void Move()
        {
            transform.position += transform.forward * (speed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDespawned)
            {
                return;
            }    
            // Collider có thể nằm ở visual (con) còn Rigidbody + BaseEnemy nằm ở object gốc
            GameObject target = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            if (!target.CompareTag(m_targetTag) && !other.CompareTag(m_targetTag))
            {
                return;
            }
            // Chỉ gây sát thương khi mục tiêu (enemy) đã nằm trong tầm nhìn của Main Camera
            if (m_targetTag != Const.PLAYER_TAG && !IsVisibleFromMainCamera(other))
            {
                return;
            }
            ApplyDamage(target);
            Despawn();
        }

        private bool IsVisibleFromMainCamera(Collider targetCollider)
        {
            if (m_mainCamera == null || !m_mainCamera.isActiveAndEnabled)
            {
                m_mainCamera = Camera.main;
            }
            if (m_mainCamera == null)
            {
                return true;
            }
            GeometryUtility.CalculateFrustumPlanes(m_mainCamera, m_frustumPlanes);
            return GeometryUtility.TestPlanesAABB(m_frustumPlanes, targetCollider.bounds);
        }
    }
}