using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class PcController : MonoBehaviour
{
    [SerializeField] private GameObject _screen;
    [SerializeField] private TMP_Text message;
    private void Start()
    {
        _screen.SetActive(false);
        message.text = "";
    }
    public void Turn(bool turn)
    {
        StartCoroutine(TogglePcRoutine(turn));
    }
    private IEnumerator TogglePcRoutine(bool turn)
    {
        if (turn)
        {
            message.text = "Turning on...";
            yield return new WaitForSeconds(1f);
            message.text = "";
            _screen.SetActive(true);
            turn = false;
        }
        else
        {
            message.text = "Turning off...";
            yield return new WaitForSeconds(1f);
            message.text = "";
            _screen.SetActive(false);
            turn = true;
        }
    }
}
