using System;
using UnityEngine;

[CreateAssetMenu(fileName = "EventsFuncSO", menuName = "Scriptable Objects/EventsFuncSO")]
public class EventsFuncSO : ScriptableObject
{
    
    public event Action OnExecute;

    public void Execute()
    {
        OnExecute?.Invoke();
    }
    
}
