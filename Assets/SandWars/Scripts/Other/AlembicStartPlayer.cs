using UnityEngine;
using UnityEngine.Formats.Alembic.Importer;

public class AlembicStartPlayer : MonoBehaviour
{
    private AlembicStreamPlayer play;
    private Renderer[] _renderers;

    void Start()
    {
        play = GetComponent<AlembicStreamPlayer>();

        // по рендерерам Alembic проверяем, виден ли объект: сэмплирование меша дорогое,
        // а лагерь почти всегда вне кадра
        _renderers = GetComponentsInChildren<Renderer>(true);

        TimeTickSystem.OnTick += TimeUpdate;
    }

    void OnDestroy()
    {
        TimeTickSystem.OnTick -= TimeUpdate;
    }

    void TimeUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        PlayTime();
    }

    // пока объект не видит ни одна камера, время анимации не двигаем
    private bool IsVisible()
    {
        if (_renderers == null || _renderers.Length == 0) return true;

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer renderer = _renderers[i];
            if (renderer != null && renderer.enabled && renderer.isVisible)
                return true;
        }

        return false;
    }

    private void PlayTime()
    {
        if (play == null || !IsVisible()) return;

        if (play.CurrentTime >= play.EndTime)
        {
            play.CurrentTime = 0;
        }

        play.CurrentTime += Time.deltaTime;
    }
}
