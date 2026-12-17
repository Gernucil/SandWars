using System.Collections;
using UnityEngine;

public class Grenade : MonoBehaviour
{
    [Header("Grenade stats")]
    [SerializeField] private float _sphereRadius;
    [SerializeField] private int _damage;
    [SerializeField] private float _explosionForce;
    [SerializeField] private float _upwardsModifier;
    [SerializeField] private float _grenadeLifeTime;
    [SerializeField] private ForceMode _forceMode;
    [Header("What layer grenade is working")]
    [SerializeField] private LayerMask _searchLayerMask;
    [SerializeField] private LayerMask _obstacleLayerMask;
    [SerializeField] private bool _considerObstacles;
    [Header("Grenade components")]
    //[SerializeField] private AudioSource _blastSound;
    [SerializeField] private Collider[] _overlapResults = new Collider[64];
    private int _overlapResultsCount;

    // true, если граната живёт в пуле: после взрыва не уничтожаем, а прячем до следующего броска
    private bool _pooled;

    private Coroutine _explodeRoutine;

    private void OnEnable()
    {
        // при возврате из пула Start не вызывается, поэтому взрыв запускаем из OnEnable
        if (_explodeRoutine != null)
            StopCoroutine(_explodeRoutine);

        _explodeRoutine = StartCoroutine(ExplodeAfterDelay(new WaitForSeconds(_grenadeLifeTime)));
    }

    private void OnDisable()
    {
        if (_explodeRoutine == null) return;

        StopCoroutine(_explodeRoutine);
        _explodeRoutine = null;
    }

    /// <summary>Помечает гранату как живущую в пуле.</summary>
    public void MarkPooled() => _pooled = true;

    private IEnumerator ExplodeAfterDelay(WaitForSeconds wait)
    {
        yield return wait;

        TryDealDamage();
    }

    private void FixedUpdate()
    {
        GetCollidesCount();
    }

    private bool GetCollidesCount()
    {
        var position = transform.position;

        _overlapResultsCount = OverlapSphere(position);

        return _overlapResultsCount > 0;
    }

    private void TryDealDamage()
    {
        for (int i = 0; i < _overlapResultsCount; i++)
        {
            if (_considerObstacles)
            {
                var startPointPosition = transform.position;
                var colliderPosition = _overlapResults[i].transform.position;
                var hasObstacle = Physics.Linecast(startPointPosition, end: colliderPosition, _obstacleLayerMask.value);

                if (hasObstacle)
                    continue;
            }
            if (_overlapResults[i].TryGetComponent(out IDamagable damage) == false)
                continue;

            if (_overlapResults[i].TryGetComponent(out Rigidbody rb) == false)
                continue;

            rb.AddExplosionForce(_explosionForce, transform.position, _sphereRadius, _upwardsModifier, _forceMode);
            damage.ApplyDamage(_damage);
        }

        // в пуле гранату не уничтожаем, а прячем — объект пойдёт в следующий бросок
        if (_pooled)
            gameObject.SetActive(false);
        else
            Destroy(gameObject);
    }

    private int OverlapSphere(Vector3 position)
    {
        return Physics.OverlapSphereNonAlloc(position, radius: _sphereRadius, _overlapResults, _searchLayerMask.value, QueryTriggerInteraction.Ignore);
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, _sphereRadius);
    }
}
