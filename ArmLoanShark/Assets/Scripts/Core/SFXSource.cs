using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SFXSource : MonoBehaviour
{
    [Tooltip("Se true, toca sozinho quando o Player entra no Collider (precisa estar marcado como Is Trigger).")]
    [SerializeField] private bool triggerOnPlayerContact = false;
    [SerializeField] private bool disableAfterTrigger = false;
    [SerializeField] private bool hasDelay = false;
    [SerializeField] private float delay;
    private AudioSource _source;
    private bool _alreadyTriggered = false;


    private void Awake()
    {
        _source = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!triggerOnPlayerContact || !other.CompareTag("Player")) return;

        if (disableAfterTrigger)
        {
            if (_alreadyTriggered) return;
            _alreadyTriggered = true;
        }

        PlaySFX();
    }

    public void PlaySFX()
    {
        if (hasDelay)
        {
            StartCoroutine(Delay());
        }
        else
        {
            SFXManager.Instance?.PlaySFX(_source);
        }
    }
    private IEnumerator Delay()
    {
        yield return new WaitForSeconds(delay);
        SFXManager.Instance?.PlaySFX(_source);
    }
}
