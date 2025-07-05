using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class Hero : MonoBehaviour, ICharacter
{
    /*
    STATS
    */
    [SerializeField] private string _name;
    [SerializeField] private PlayerStats stats;
    private int _ac;
    [SerializeField] public int actionCount
    {
        get => _ac;
        private set
        {
            int diff = value - _ac;
            _ac = value;
            OnActionCountChanged?.Invoke(diff);
        }
    }
    [SerializeField] private int currHP;
    private int maxHP;
    [SerializeField] private int currSTM;
    private int maxSTM;
    [SerializeField] private int currPoise;
    private int maxPoise;
    [SerializeField] private GameObject[] gameObjectInventory;

    [Header("UI References")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private PlayerCanvas pc;
    private IWeapon[] inventory;
    public int VIT => stats.Get(Stat.VIT);
    public int STR => stats.Get(Stat.STR);
    public int DEX => stats.Get(Stat.DEX);
    public int MAG => stats.Get(Stat.MAG);
    public int DFS => stats.Get(Stat.DFS);
    public int SPD => stats.Get(Stat.SPD);
    public int RES => stats.Get(Stat.RES);
    public int END => stats.Get(Stat.END);
    public int GetStat(Stat s)
    {
        return stats.Get(s);
    }
    public int? DuelID { get; private set; }
    public float DMGnegation;
    public string name
    {
        get { return _name; }
        set { _name = value; }
    }
    public int Health
    {
        get { return currHP; }
        private set
        {
            int prevHP = currHP;
            int newVal = Mathf.Clamp(0, value, maxHP);
            currHP = newVal;
            OnHealthChanged?.Invoke(currHP, prevHP, maxHP);
        }
    }
    public int MaxHealth => maxHP;
    public int STM
    {
        get { return STM; }
        private set
        {
            int newVal = Mathf.Clamp(0, value, maxSTM);
            OnSTMChanged?.Invoke(newVal - currSTM);
            currSTM = newVal;
        }
    }
    public int MaxSTM => maxSTM;
    public int Poise
    {
        get => currPoise;
        private set
        {
            int newVal = Mathf.Clamp(0, value, maxPoise);
            currPoise = newVal;
            OnPoiseChanged?.Invoke(newVal - currPoise);
        }
    }

    public int MaxPoise => maxPoise;
    public int Position { get; set; }
    public Vector3 WorldPosition { get; set; }
    public void Start()
    {
        maxHP = 100 + 5 * VIT;
        currHP = maxHP;
        maxSTM = 75 + 5 * END;
        currSTM = maxSTM;

        maxPoise = 35 + 3 * RES;
        currPoise = maxPoise;

        DMGnegation = DFS * 0.01f;
        OnRoundStart +=(a) => ResetActionCount();

        UpdateInventory();
    }

    /*EVENTS*/
    public event System.Action<int, int, int> OnHealthChanged; // (current, max)
    public event System.Action<int> OnActionCountChanged;
    public event System.Action<int> OnSTMChanged;
    public event System.Action<int> OnRoundStart;
    public event System.Action<int> OnRoundEnd;
    public event System.Action OnTurnEnd;
    public event System.Action OnTurnStart;
    public event System.Action<int> OnPoiseChanged;
    public event System.Action<List<IAction>> OnDeclareTurn;
    public event System.Action<List<IReaction>> OnDeclareReaction;

    public void StartTurn()
    {
        OnTurnStart?.Invoke();
    }
    public void EndTurn()
    {
        OnTurnEnd?.Invoke();
    }
    public void DeclareTurnHandler(List<IAction> l)
    {
        OnDeclareTurn?.Invoke(l);
    }

    public void DeclareReaction(List<IReaction> r)
    {
        OnDeclareReaction?.Invoke(r);
    }
    public void StartRound(int roundNum)
    {
        OnRoundStart?.Invoke(roundNum);
    }
    public void EndRound(int roundNum)
    {
        OnRoundEnd?.Invoke(roundNum);
    }

    /*ACTIONS*/
    public bool Move(int movement)
    {
        return true;
    }
    public void ResetActionCount()
    {
        _ac = Mathf.Clamp(0, _ac + 6, 9);
    }
    public void TakeDamage(int damage)
    {
        float fdmg = damage;
        float postMit = fdmg * (1 - DMGnegation);
        Health -= (int)postMit;
        Poise -= (int)postMit;
    }
    public IEnumerable<IAction> GetAvailableActions()
    {
        List<IAction> actions = new List<IAction>();
        return actions;
    }

    public IAction GetActionByID(int ID)
    {
        int skillID = ID % 10;
        int weapon = ID / 10;
        return inventory[weapon].GetRawAction(skillID);
    }

    public IAction DeclareAction(int ID, ICharacter c)
    {
        int skillID = ID % 10;
        int weapon = ID / 10;
        IAction ret = inventory[weapon].GetTargetedAction(skillID, c);
        print("Action Cost" + ret.ActionCost);
        actionCount -= ret.ActionCost;
        return ret;
    }

    public void DeclareReaction(HitBit h)
    {
        
    }
    public String GetCurrInput()
    {
        return inputField.text;
    }
    
    private void UpdateInventory()
    {
        int maxInventorySpace = 2 + END / 5;
        // if (gameObjectInventory.Length > maxInventorySpace)
        // {
        //     GameObject[] newWeaponGameObjects = new GameObject[maxInventorySpace];
        //     Array.Copy(gameObjectInventory, newWeaponGameObjects, maxInventorySpace);
        //     gameObjectInventory = newWeaponGameObjects;
        // }
        inventory = new IWeapon[maxInventorySpace]; 
        for (int i = 0; i < Mathf.Min(maxInventorySpace, gameObjectInventory.Length); i++)
        {
            IWeapon w = gameObjectInventory[i].GetComponent<IWeapon>();
            w.AssignPlayer(this);
            inventory[i] = w;
        }
        
    } 
    public void AssignDuelID(int id)
    {
        DuelID = id;
    }
}
