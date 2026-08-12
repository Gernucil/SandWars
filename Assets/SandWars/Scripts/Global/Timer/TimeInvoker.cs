using System;
using UnityEngine;

public class TimeInvoker : MonoBehaviour
{
    
    public event Action OnOneSecondTickedEvent;


    public static TimeInvoker Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("[TIME INVOKER]");
                _instance = go.AddComponent<TimeInvoker>();
                DontDestroyOnLoad(go);
            }

            return _instance;
        }
    }

    private static TimeInvoker _instance;

    private float _oneSecTimer;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        

        _oneSecTimer += Time.deltaTime;
        if (_oneSecTimer >= 1f)
        {
            _oneSecTimer -= 1;
            OnOneSecondTickedEvent?.Invoke();
        }

        
    }
    //public event Action<float> OnUpdateTimeTickedEvent;
    //public event Action<float> OnUpdateTimeUnscaledTickedEvent;
    //public event Action OnOneSecondUnscaledTickedEvent;
    //private float _oneSecUnscaledTimer;
    /*var unscaledDeltaTime = Time.unscaledDeltaTime;
        OnUpdateTimeUnscaledTickedEvent?.Invoke(unscaledDeltaTime);

        _oneSecUnscaledTimer += unscaledDeltaTime;
        if (_oneSecUnscaledTimer >= 1f)
        {
            _oneSecUnscaledTimer -= 1f;
            OnOneSecondUnscaledTickedEvent?.Invoke();
        }*/

    //OnUpdateTimeTickedEvent?.Invoke(Time.deltaTime);
}
