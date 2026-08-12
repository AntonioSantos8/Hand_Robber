using UnityEngine;

public class NpcLook : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Transform npc;
    [SerializeField] private bool isLooking = true;
    [SerializeField] private float rotationSpeed = 5f;
    private Quaternion initialRotation;

    private void Start()
    {
        StartLooking();
        initialRotation = npc.rotation;
    }

    private void Update()
    {
        if (target == null)
        {
            return;
        }
        if (isLooking)
        {
            LookAtTargetSmoothly();
        }
        else
        {
            ReturnToInitialRotation();
        }
    }

    private void LookAtTargetSmoothly()
    {
        Vector3 direction = target.position - transform.position;
        Quaternion lookRotation = Quaternion.LookRotation(direction);
        npc.rotation = Quaternion.Slerp(npc.rotation, lookRotation, Time.deltaTime * rotationSpeed);
    }

    private void ReturnToInitialRotation()
    {
        npc.rotation = Quaternion.Slerp(npc.rotation, initialRotation, Time.deltaTime * rotationSpeed);
    }
    public void StartLooking()
    {
        isLooking = true;
    }

    public void StopLooking()
    {
        isLooking = false;
    }
}