using UnityEngine;

public class GameManager : MonoBehaviour
{
    private static GameManager instance;
    public static GameManager Instance { get { return instance; } }

    [SerializeField] private PlayerController playerController;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public PlayerController GetPlayerController()
    {
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
        return playerController;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
