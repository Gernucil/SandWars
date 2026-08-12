using UnityEngine;

public static class Rotator 
{
    /// <summary>
    /// Плавно поворачиваем что угодно из нашей позиции в позицию Vector3
    /// </summary>
    /// <param name="position"></param>
    /// <param name="transform"></param>
    /// <param name="rotationSpeed"></param>
    public static void LookAtEnemy(Vector3 position, Transform transform, float rotationSpeed)
    {
        Vector3 direction = position - transform.position;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * rotationSpeed);
    }
}
