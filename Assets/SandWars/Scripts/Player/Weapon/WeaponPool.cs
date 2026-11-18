using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WeaponPool : MonoBehaviour
{
    //вот так делается ссылка на класс
    public static WeaponPool instance;
    [SerializeField] private GameObject[] _prefabWeapon;
    private List<GameObject> _pool = new();
    //инкапсулированное поле, get на чтение, set на установление значений
    public Transform Socket { get; set; }

    private void Awake()
    {
        //я хуй знает зачем это, но похоже на создание ссылки на этот класс
        if (instance == null)
        {
            instance = this;
        }
    }


    private void Start()
    {
        //эта залупа создаёт объекты на сцене из массива и делает их инактивными, чтобы не создавать кучу объектов по десять тысяч раз
        for (int i = 0; i < _prefabWeapon.Count(); i++)
        {
            GameObject obj = Instantiate(_prefabWeapon[i], Socket);
            obj.SetActive(false);
            _pool.Add(obj);
        }
    }
    //эта херня по запросу выдаёт инактивные объекты из списка для работы в других классах
    public GameObject GetPooledObject(int _indexWeap)
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            _pool[i].SetActive(false);
        }
        return _pool[_indexWeap];
    }
}
