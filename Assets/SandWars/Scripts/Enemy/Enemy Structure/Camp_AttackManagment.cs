using UnityEngine;

/// <summary>Выбирает цель для юнитов лагеря: база во время штурма или точка сбора. Сам путь считает Camp_PathProvider.</summary>
public class Camp_AttackManagment : MonoBehaviour
{
    public static Camp_AttackManagment instance;

    [SerializeField] private Transform _playerBase;
    [SerializeField] private Transform _collectionPoint;
    [SerializeField] private Camp_PathProvider _pathProvider;

    private Vector3 _position;

    private void Awake()
    {
        if (instance == null)
            instance = this;

        if (_collectionPoint == null)
            _collectionPoint = transform.Find("EnemyCollectionPoint");

        if (_pathProvider == null)
            _pathProvider = GetComponent<Camp_PathProvider>();

        // раньше _position стартовала из (0,0,0), и юниты шли в мировое начало координат
        if (_collectionPoint != null)
            _position = _collectionPoint.position;
    }

    private void OnEnable() => SubscribeEvent();

    private void OnDisable() => UnsubscribeEvent();

    private void OnDestroy() => UnsubscribeEvent();

    private void AttackBase(bool check)
    {
        if (check && _playerBase != null)
            _position = _playerBase.position;
        else if (_collectionPoint != null)
            _position = _collectionPoint.position;
    }

    private void TimeTickUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        if (_pathProvider != null)
            _pathProvider.SetTarget(_position);
    }

    private void GetPlayerBasePosition(Transform playerBasePosition) => _playerBase = playerBasePosition;

    private void SubscribeEvent()
    {
        TimeTickSystem.OnTick += TimeTickUpdate;
        Data_WaveTimer.IsAttackTime += AttackBase;
        CoreStats.CoreTransform += GetPlayerBasePosition;
    }

    private void UnsubscribeEvent()
    {
        TimeTickSystem.OnTick -= TimeTickUpdate;
        Data_WaveTimer.IsAttackTime -= AttackBase;
        CoreStats.CoreTransform -= GetPlayerBasePosition;
    }
}
