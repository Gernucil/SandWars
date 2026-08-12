using UnityEngine;
using UnityEngine.UIElements;

public class Camp_AttackManagment : MonoBehaviour
{
    public static Camp_AttackManagment instance;
    [SerializeField] private Transform _playerBase;
    [SerializeField] private Transform _collectionPoint;
    private Vector3 position;
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        _collectionPoint = transform.Find("EnemyCollectionPoint");
    }
    private void OnEnable()
    {
        SubscribeEvent();
    }
    
    private void AttackBase(bool check)
    {
        if (check) position = _playerBase.position;
        if (!check) position = _collectionPoint.position;
        
    }
    private void TimeTickUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        EventBus.SetPointToGo(this, position);
    }
    private void GetPlayerBasePosition(Transform playerBasePosition)
    {
        _playerBase = playerBasePosition;
    }
    private void OnDisable()
    {
        UnsubscribeEvent();
    }
    private void OnDestroy()
    {
        UnsubscribeEvent();
    }
    private void SubscribeEvent()
    {
        TimeTickSystem.OnTick += TimeTickUpdate;
        UI_SkeletonTimer.IsAttackTime += AttackBase;
        CoreStats.CoreTransform += GetPlayerBasePosition;
    }
    private void UnsubscribeEvent()
    {
        TimeTickSystem.OnTick -= TimeTickUpdate;
        UI_SkeletonTimer.IsAttackTime -= AttackBase;
        CoreStats.CoreTransform -= GetPlayerBasePosition;
    }
}
