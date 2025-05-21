using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour, ICharacter
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private int VIT;
    [SerializeField] private int STR;
    [SerializeField] private int DEX;
    [SerializeField] private int MAG;
    [SerializeField] private int DFS;
    [SerializeField] private int SPD;
    [SerializeField] private int END;

    [SerializeField] private int currHP;
    [SerializeField] private int maxHP;
    [SerializeField] private int currSTM;
    [SerializeField] private int maxSTM;

    [SerializeField] private int actionCount;

    private float DMGnegation;

    public int Health
    {
        get { return currHP; }
        set
        {
            int prevHP = currHP;
            int newVal = Mathf.Clamp(0, value, maxHP);
            currHP = newVal;
            OnHealthChanged?.Invoke(currHP, prevHP, maxHP);
        }
    }
    public int MaxHealth { get { return maxHP; }}
    public int STM
    {
        get { return STM; }
        set
        {
            int newVal = Mathf.Clamp(0, value, maxSTM);
            currSTM = newVal;
        }
    }
    public int MaxSTM {get { return maxSTM; }}
    public int Position { get; set; }
    public Vector3 WorldPosition { get; set; }

    public bool Move(int movement)
    {
        return true;
    }

    public void StartTurn()
    {

    }
    public void EndTurn()
    {

    }
    public void ResetActionCount()
    {

    }
    public void TakeDamage(int damage)
    {
        float fdmg = damage;
        float postMit = fdmg * (1 - DMGnegation);
        Health -= (int) postMit;
    }
    public event System.Action<int, int, int> OnHealthChanged; // (current, max)
    public event System.Action OnTurnEnded;

    public IEnumerable<IAction> GetAvailableActions()
    {
        List<IAction> actions = new List<IAction>();
        return actions;
    }

    public void Declare(IAction action)
    {
        
    }

    public void Start()
    {
        maxHP = 100 + 5 * VIT;
        currHP = maxHP;
        maxSTM = 100 + 5 * END;
        currSTM = maxSTM;

        DMGnegation = DFS * 0.01f;
    }
}
