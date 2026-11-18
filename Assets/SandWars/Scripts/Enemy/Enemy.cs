using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{
    public static Enemy Instance;
    [SerializeField] protected NavMeshAgent _agent;
    [SerializeField] protected Rigidbody _rb;

    [SerializeField] private List<Vector3> _pathCorners = new();

    private NavMeshPath _path;
    [SerializeField] private int _currentCornerIndex;

    [SerializeField, Tooltip("Радиус поиска ближашей валидной точки вокруг точки назначения")] private float _maxDistance;
    [SerializeField] private float _cornerReachDistance;

    [SerializeField] private Transform grandParent;

    public event Action<float> AgentVelocity;

    private void Awake()
    {
        _path = new NavMeshPath();
        _agent = GetComponent<NavMeshAgent>();
        _rb = GetComponent<Rigidbody>();
        grandParent = transform.root;
    }
    private void TimeUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        if (_agent.enabled)
        {
            AgentVelocity?.Invoke(_agent.velocity.magnitude);
            if (_pathCorners.Count > 0)
                if (_agent.remainingDistance < _cornerReachDistance)
                {
                    if (_currentCornerIndex < _pathCorners.Count - 1)
                        _currentCornerIndex++;

                    _agent.SetDestination(_pathCorners[_currentCornerIndex]);
                }
        }
    }
    private void GetDestination(Camp_AttackManagment camp, Vector3 position)
    {
        if (camp.transform == grandParent)
        {
            if (_agent.enabled)
            {
                CalculatePath(position);
            }
            else { return; }
        }
    }
    private void CalculatePath(Vector3 target)
    {
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, _maxDistance, NavMesh.AllAreas))
        {
            if (_agent.CalculatePath(hit.position, _path))
            {
                _pathCorners.Clear();
                _pathCorners.AddRange(_path.corners);
                _currentCornerIndex = 0;
            }
        }
        else
        {
            Debug.LogError("Path have not been calculate");
        }
    }
    private IEnumerator Enable()
    {
        yield return null;
        _agent.enabled = true;
        _rb.useGravity = true;
    }       
        
    private void OnEnable()
    {
        StartCoroutine(Enable());
        Subscribe();        
    }

    private void OnDisable()
    {
        _agent.enabled = false;
        _rb.useGravity = false;
        Unsubscribe();
    }
    private void OnDestroy()
    {
        Unsubscribe();
    }
    private void Subscribe()
    {
        EventBus.GoToPoint += GetDestination;
        TimeTickSystem.OnTick += TimeUpdate;
    }
    private void Unsubscribe()
    {
        EventBus.GoToPoint -= GetDestination;
        TimeTickSystem.OnTick -= TimeUpdate;
    }
}
