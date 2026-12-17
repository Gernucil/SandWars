using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class OreStats : MonoBehaviour, IDamagable
{
    [Header("Stats")]
    [SerializeField] private int _maxHp = 100;
    [SerializeField] private int _hp;
    [SerializeField] private int _resCount;
    [Header("Components")]
    [SerializeField] private GameObject Ore_FullRock;
    [SerializeField] private GameObject Rock_FullPlatform;
    [Space]
    [SerializeField] private List<GameObject> BrokenPit;
    [SerializeField] private List<Vector3> BrokenPitVector3;
    [Space]
    [SerializeField] private List<GameObject> OreNuggets;
    [SerializeField] private List<Rigidbody> OreNuggetsRB;
    [SerializeField] private List<Vector3> OreNuggetsVector3;
    [Space]
    [SerializeField] private SphereCollider _sphereCollider;

    public static event Action<int> OreDestroyed;

    private void Start()
    {
        _sphereCollider = GetComponent<SphereCollider>();
        _hp = _maxHp;
        _resCount = Random.Range(1, 5);
        for (int i = 0; i < OreNuggets.Count; i++)
        {
            
            // пока руда цела, куски лежат внутри камня и симулировать их незачем:
            // 21 тело на яму, 13 ям — это 273 тела в физике. Размораживаем только при разрушении
            if (OreNuggets[i].TryGetComponent<Rigidbody>(out var nuggetBody))
            {
                nuggetBody.isKinematic = true;
                nuggetBody.useGravity = false;
            }

            OreNuggetsRB.Add(nuggetBody);
            OreNuggetsVector3.Add(OreNuggets[i].transform.position);
        }
        for (int i = 0; i < BrokenPit.Count; i++)
        {
            BrokenPitVector3.Add(BrokenPit[i].transform.position); 
        }            
    }
    public void ApplyDamage(int damage)
    {
        _hp -= damage;

        if (_hp <= 0)
        {
            StartCoroutine(DestroyOre());
        }
    }

    private IEnumerator DestroyOre()
    {
        WaitForSeconds wait = new(5);
        Ore_FullRock.SetActive(false);
        Rock_FullPlatform.SetActive(false);
        
        BrokenPit.ForEach(x => x.SetActive(true));

        // куски оживают: снимаем kinematic и включаем гравитацию
        foreach (Rigidbody nuggetBody in OreNuggetsRB)
        {
            if (nuggetBody == null) continue;

            nuggetBody.isKinematic = false;
            nuggetBody.useGravity = true;
        }
        
        _sphereCollider.enabled = false;

        
        OreDestroyed?.Invoke(_resCount);

        yield return wait;

        BrokenPit.ForEach(x => x.SetActive(false));
        foreach (Rigidbody nuggetBody in OreNuggetsRB)
        {
            if (nuggetBody == null) continue;

            nuggetBody.useGravity = false;
            nuggetBody.isKinematic = true;
        }
        OreNuggets.ForEach(x => x.SetActive(false));

        yield return wait;
        RespawnOre();
        
        StopCoroutine(DestroyOre());        
    }
    public void RespawnOre()
    {
        Ore_FullRock.SetActive(true);
        Rock_FullPlatform.SetActive(true);
        OreNuggets.ForEach(x => x.SetActive(true));

        _sphereCollider.enabled = true;

        _resCount = Random.Range(1, 5);

        for (int i = 0; i < BrokenPit.Count; i++)
            BrokenPit[i].transform.position = BrokenPitVector3[i];
        for (int i = 0; i < OreNuggets.Count; i++)
            OreNuggets[i].transform.position = OreNuggetsVector3[i];

        // снова замораживаем куски, иначе после респавна они будут падать
        foreach (Rigidbody nuggetBody in OreNuggetsRB)
        {
            if (nuggetBody == null) continue;

            nuggetBody.useGravity = false;
            nuggetBody.isKinematic = true;
        }
    }
}
