using UnityEngine;

/// <summary>Эффект попадания из пула: после Show висит заданное время и сам прячется.</summary>
[DisallowMultipleComponent]
public sealed class PooledHitEffect : MonoBehaviour
{
    private float _timeLeft;

    /// <summary>Показывает эффект и прячет его через lifetime секунд.</summary>
    /// <param name="lifetime">Сколько секунд держать эффект.</param>
    public void Show(float lifetime)
    {
        _timeLeft = lifetime;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_timeLeft <= 0f) return;

        _timeLeft -= Time.deltaTime;
        if (_timeLeft > 0f) return;

        gameObject.SetActive(false);
    }
}
