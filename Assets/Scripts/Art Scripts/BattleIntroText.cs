using System;
using System.Collections;
using UnityEngine;

public class BattleIntroText : MonoBehaviour
{
    [SerializeField] private SlidingCanvas text;
    [SerializeField] private SlidingCanvas underline;
    [SerializeField] private float delay;
    [SerializeField] private float holdTime;

    public void Start()
    {
        text.SnapClosed();
        underline.SnapClosed();
    }
    public void Play()
    {
        StartCoroutine(PlayCor());   
    }

    private IEnumerator PlayCor()
    {
        text.Open();
        yield return new WaitForSeconds(delay);
        underline.Open();
        yield return new WaitForSeconds(holdTime);
        text.Close();
        underline.Close();
    }
}
