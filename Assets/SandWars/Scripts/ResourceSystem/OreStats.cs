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
            OreNuggetsRB.Add(OreNuggets[i].GetComponent<Rigidbody>());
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
        OreNuggetsRB.ForEach(x => x.useGravity = true);
        
        _sphereCollider.enabled = false;

        
        OreDestroyed?.Invoke(_resCount);

        yield return wait;

        BrokenPit.ForEach(x => x.SetActive(false));
        OreNuggetsRB.ForEach(x => x.useGravity = false);
        OreNuggets.ForEach(x => x.SetActive(false));
        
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
    }
}
