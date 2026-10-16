using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class DashParticles : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject dashTrail;
    [SerializeField] private float radius;
    [SerializeField] private Vector3 offset;
    [SerializeField] private float timeInterval = 0.05f;
    [SerializeField] private List<GameObject> constantTrails;
    private bool isPlaying;
    private Transform following;
    private Vector3 prevPosition;
    private Vector3 deltaPos;
    private float nextRandomTime;
    void Start()
    {
        foreach (GameObject g in constantTrails)
        {
            g.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (isPlaying && dashTrail != null)
        {
            deltaPos = following.position - prevPosition;
            prevPosition = following.position;
            this.transform.position = following.position + offset;
            if (Time.time > nextRandomTime)
            {
                float r = Random.Range(0f, 1f);
                if (r < 0.25f)
                {
                    Vector3 point = Random.onUnitSphere * radius  + following.position + offset;
                    GameObject trail = Instantiate(dashTrail, point, Quaternion.identity);
                    StartCoroutine(FollowAndDestroy(trail));
                    nextRandomTime += timeInterval;
                }
            }
        }
    }

    private IEnumerator FollowAndDestroy(GameObject g)
    {
        float t = 0f;
        while (t < 0.5f)
        {
            g.transform.position += deltaPos;
            t += Time.deltaTime;
            yield return null;
        }
        
        yield return new WaitForSeconds(0.5f);
        Destroy(g);
    }

    //Behavior we want: Randomly spawn particle, delete after following for a short time.
    public void StartPlaying(Transform f)
    {

        isPlaying = true;
        following = f;
        prevPosition = f.position + offset; 
        nextRandomTime = Time.time;
        this.transform.position = f.position + offset;
        foreach (GameObject g in constantTrails)
        {
            g.SetActive(true);
        }
    }

    public void StopPlaying()
    {
        isPlaying = false;
        deltaPos = Vector3.zero;
        foreach (GameObject g in constantTrails)
        {
            g.SetActive(false);
        }
    }
}

