using Unity.VisualScripting;
using UnityEngine;

public class StunParticles : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject Star1;
    [SerializeField] private GameObject Star2;
    public float radius = 2f;
    public float speed = 2f;
    public float starSpinSpeed = 2f;
    float angle;
    public float nextStopTime;
    void Start()
    {
        this.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        // if (Time.time > nextStopTime)
        // {
        //     this.gameObject.SetActive(false);
        // }
        angle += speed * Time.deltaTime;

        Vector3 posA = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
        Vector3 posB = new Vector3(Mathf.Cos(angle + Mathf.PI), 0, Mathf.Sin(angle + Mathf.PI)) * radius;

        Star1.transform.position = this.transform.position + posA;
        Star2.transform.position = this.transform.position + posB;

        //Delete later
        Vector3 forward = GameObject.FindGameObjectWithTag("PlayerCamera").transform.forward;

        //Star1.transform.GetChild(0).forward = forward;
        Quaternion billboardRotation = Quaternion.LookRotation(forward);
        Quaternion spinRotation = Quaternion.AngleAxis(starSpinSpeed * Time.time, forward);

        Quaternion finalRotation = spinRotation * billboardRotation;

        Star1.transform.GetChild(0).rotation = finalRotation;
        Star2.transform.GetChild(0).rotation = finalRotation;
    }

    public void PlayFor(float f)
    {
        this.gameObject.SetActive(true);
        //nextStopTime = Time.time + f;
    }

}
