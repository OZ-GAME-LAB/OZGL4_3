using UnityEngine;

public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T instance;

    private static bool isQuit;

    [SerializeField] private bool ddol;
    public virtual bool DDOL => ddol;

    public static T Instance
    {
        get
        {
            if (isQuit)
                return null;

            return instance;
        }
    }

    protected virtual void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this as T;

        if (DDOL)
            DontDestroyOnLoad(gameObject);

        AwakeSingleton();
    }

    protected virtual void AwakeSingleton()
    {

    }

    protected virtual void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnApplicationQuit()
    {
        isQuit = true;
    }
}