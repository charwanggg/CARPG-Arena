using UnityEngine;

public class DamagePopUpManager : MonoBehaviour
{
    private static DamagePopUpManager instance;

    public static DamagePopUpManager Instance => instance;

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
    [SerializeField] private GameObject damagePopUp;

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyUp(KeyCode.Space))
        {
            GameObject g = Instantiate(damagePopUp, this.transform);
            g.GetComponent<DamagePopUp>().InitializeDamagePopUp("-55", 1f, DuelManager.Instance.PlayerArray()[0].transform.position + new Vector3(0, 4, 0));
        }
    }

    public void DisplayPopUp(string display, float dur, Vector3 position) {
        GameObject g = Instantiate(damagePopUp, this.transform);
        g.GetComponent<DamagePopUp>().InitializeDamagePopUp(display, dur, position);
    }
}
