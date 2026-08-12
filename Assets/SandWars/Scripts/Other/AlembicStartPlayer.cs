using UnityEngine;
using UnityEngine.Formats.Alembic.Importer;

public class AlembicStartPlayer : MonoBehaviour
{
    private AlembicStreamPlayer play;
    void Start()
    {
        play = GetComponent<AlembicStreamPlayer>();
        TimeTickSystem.OnTick += TimeUpdate;
    }

    
    void TimeUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        PlayTime();
    }
    private void PlayTime()
    {
        if (play != null) 
        {
            if (play.CurrentTime >= play.EndTime)
            {
                play.CurrentTime = 0;
            }    
            play.CurrentTime += Time.deltaTime;
        }
    }
}
