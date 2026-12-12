using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ConcentratedAttack : WeaponAction, EndsTurn, DisplayableText
{
    internal const int NetworkActionIndex = -2;
    private const int MaxStacks = 4;

    public override IChoiceCodec ChoiceCodec => ConcentrateCodec.Instance;
    public override ActionPayload? ToPayload() => BuildWeaponPayload(NetworkActionIndex);

    public override string ActionName => "Follow-Up Attack";
    public override GameObject Token { get; }
    public WeaponData weaponData { get; private set; }
    public override ResourceCost BaseCost => new ResourceCost(ac: 1 * Stacks, stm: 5 + 5 * Stacks);
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public override Actor ActionUser { get; }
    public int Stacks => _stacks;
    private int _stacks = 0;

    public string DisplayedText
    {
        get
        {
            if (Stacks == 0)
            {
                return "";
            }
            else
            {
                return _stacks.ToString();
            }
        }
    }
    public Color DisplayColor => new Color(1.7f, 1.7f, 1.7f, 1f);
    public override string Description
    {
        get {
            return "";
        }
    }
    private List<IActionBit> _bits;
    public override List<IActionBit> Bits
    {
        get
        {
            if (_bits == null)
            {
                CreateBits();
            }
            return _bits;
        }
    }
    public ConcentratedAttack(IWeapon w, GameObject t)
    {
        ActionUser = w.Owner;
        Owner = w.Owner;
        Weapon = w;
        Token = t;
    }

    public void SetStack(int i)
    {
        _stacks = Mathf.Clamp(i, 0, MaxStacks);
    }

    private void CreateBits()
    {
        _bits = new List<IActionBit>();
    }

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            Debug.Log("Final Stacks " + _stacks);
            Owner.ReceiveBuff(new ConcentrationBuff(Weapon, Stacks));
        }
    }
    
    public override SimpleAction Copy()
    {
        return new ConcentratedAttack(Weapon, Token);
    }

    public override bool isInputComplete => true;
    public override IInputHandler GetInputHandler()
    {
        return null;
    }    

    private sealed class ConcentrateCodec : IChoiceCodec
    {
        public static readonly ConcentrateCodec Instance = new ConcentrateCodec();

        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (action is not ConcentratedAttack concentrate)
                throw new InvalidDataException("Concentrate choice requires its action");

            writer.Write((byte)concentrate.Stacks);
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (action is not ConcentratedAttack concentrate)
                throw new InvalidDataException("Concentrate choice requires its action");

            byte stacks = reader.ReadByte();
            if (stacks > MaxStacks)
                throw new InvalidDataException("Invalid Concentrate stack count");

            concentrate.SetStack(stacks);
        }
    }

    public class ConcentrationBuff : Buff
    {
        private int stacks;
        private Actor actor;
        private IWeapon concenWeapon;
        private bool lostConcentrationThisTurn;

        public ConcentrationBuff(IWeapon weapon, int stacks)
        {
            Name = "Concentration";
            Duration = BattleDuration.Turns(2);
            actor = weapon.Owner;
            AfflictedCharacter = weapon.Owner;
            concenWeapon = weapon;
            this.stacks = stacks;
        }

        Action<HitInfo> getsHitHandler;
        Action<IHitBit> buffEffectHandler;
        Action<Actor> concentrationLossCooldownHandler;
        public override void OnApply(Actor c)
        {
            Debug.Log("On Apply called");
            AfflictedCharacter = c;

            buffEffectHandler = (hb) =>
            {
                if (hb.Weapon == concenWeapon) {
                    if (hb is SingleTargetHit st)
                    {
                        st.Damage += actor.DEX * 0.5f * stacks;
                        st.TrueStrike += 0.25f * stacks;
                    } 
                    else if (hb is AOEHit aoe)
                    {
                        aoe.Damage += actor.DEX * 0.25f * stacks;
                        aoe.TrueStrike += 0.25f * Mathf.Max(stacks - 1, 0);
                    }
                    AfflictedCharacter.RemoveBuff(this);
                    Debug.Log("Consumed Concentration " + stacks);
                }
                Debug.Log("Wrong weapon didn't consume");
            };
            

            //This resets the cooldown for losing concentration
            concentrationLossCooldownHandler = (a) => {
                lostConcentrationThisTurn = false;
            };
            
            getsHitHandler = (_) =>
            {
                if (!lostConcentrationThisTurn)
                {
                    stacks = Mathf.Max(stacks - 1, 0);
                    lostConcentrationThisTurn = true;
                    if (stacks == 0)
                    {
                        AfflictedCharacter.RemoveBuff(this);
                    }
                    Debug.Log("Lost Concentration, now " + stacks);
                }  
                Debug.Log("Already lost concentration this turn");
            };

            actor.OnBeforeHit += buffEffectHandler;
            actor.OnGetsHit += getsHitHandler;
            DuelManager.Instance.OnEndResolution += concentrationLossCooldownHandler;
        }

        public override void OnRemove()
        {
            Debug.Log("Remove called");
            actor.OnBeforeHit -= buffEffectHandler;
            actor.OnGetsHit -= getsHitHandler;
            DuelManager.Instance.OnEndResolution -= concentrationLossCooldownHandler;
        }
    } 
}

