using UnityEngine;

public class CollPoint : MonoBehaviour
{
    public static Transform CollectionPoint { get; private set; }

    void Awake()
    {
        CollectionPoint = GetComponent<Transform>();
    }


}
