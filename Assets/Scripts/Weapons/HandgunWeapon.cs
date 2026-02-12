// using System;
// using System.Text;
// using System.Collections.Generic;
// using Unity.VisualScripting;
// using UnityEngine;
// using System.Linq;
// using UnityEngine.VFX;
// using System.Collections;

// public class HandgunWeapon : MonoBehaviour, IWeapon
// {
//     [SerializeField] private string _name;
//     public Hero Owner { get; private set; }
//     [SerializeField] private WeaponData weaponData;
//     public WeaponData WeaponInfo => weaponData;
//     public float ScalingFactor => weaponData.scalingFactor;
//     public Stat ScalingStat => weaponData.scalingStat;
//     [SerializeField] private VisualEffect hitVFX;
//     public VisualEffect HitVFX => hitVFX;
//     [SerializeField] private VisualEffect slashVFX;
//     public VisualEffect SlashVFX => slashVFX;
//     [SerializeField] private AnimationClip basicAttackAnim;
//     [SerializeField] private List<GameObject> skillObjects;
//     [SerializeField] private List<GameObject> reactionSkillObjects;
//     [SerializeField] private WeaponAttack basicAttack;
//     public WeaponAttack BasicAttack => basicAttack;
//     public AnimationClip BasicAttackAnimation => basicAttackAnim;
//     public float BlockNegation => weaponData.blockNeg + 0.01f * Owner.DMGnegation;
//     public float ParryNegation => weaponData.parryNeg; 
//     [SerializeField] private Transform objectTransform;
//     public Transform ObjectTransform => objectTransform;
//     void Start()
//     {
//         hitVFX.enabled = false;
//         slashVFX.enabled = false;
//     }
//     public void AssignPlayer(Hero p)
//     {
//         Owner = p;
//     }
//     public int BD => weaponData.BD;
//     public int AD
//     {
//         get
//         {
//             if (Owner == null) return BD;
//             else return (int) (BD + ScalingFactor * (float) Owner.GetStat(ScalingStat));
//         }
//     }

//     public int ATK
//     {
//         get
//         {
//             if (Owner == null) return BD;
//             else return (int) (BD + Owner.GetStat(ScalingStat));
//         }
//     }

//     public string WeaponName => _name;
//     public List<ISkillObj> GetSkillObjects()
//     {
//         List<ISkillObj> skillObjList = new List<ISkillObj>();
//         foreach (GameObject g in skillObjects)
//         {
//             skillObjList.Add(g.GetComponent<ISkillObj>());
//         }
//         return skillObjList;
//     }

//     public List<IReactionSkillObj> GetReactionSkillObjects()
//     {
//         List<IReactionSkillObj> reactionSkillObjList = new List<IReactionSkillObj>();
//         foreach (GameObject g in reactionSkillObjects)
//         {
//             reactionSkillObjList.Add(g.GetComponent<IReactionSkillObj>());
//         }
//         return reactionSkillObjList;
//     }

//     public IAction GetAction(int i)
//     {
//         if (i == 0)
//         {
//             return new HandgunBasicAttack(Owner, this, weaponData.basicAttackToken);
//         }
//         else
//         {
//             return GetSkillObjects().ElementAt(i - 1).GetSkillAction(this);
//         }
//     }

//     public IReaction GetReaction(int i)
//     {
//         if (i == 0)
//         {
//             return new BlockReaction(Owner, this);
//         }
//         else if (i == 1)
//         {
//             return new DodgeReaction(Owner);
//         }
//         else if (i == 2)
//         {
//             if (ContainsAttribute(Attribute.Counter))
//             {
//                 Debug.Log("Counter Parry Gotten");
//                 return new CounterParryReaction(Owner, this);
//             } 
//             else
//             {
//                 return new ParryReaction(Owner, this);
//             }
//         }
//         else
//         {
//             Debug.Log(i - 3);
//             return GetReactionSkillObjects().ElementAt(i - 3).GetSkillReaction(this);
//         }
//     }
    
//     public bool ContainsAttribute(Attribute attr)
//     {
//         return weaponData.WeaponAttributes.Contains(attr);
//     }

//     internal class HandgunBasicAttack : IAction, SingleTarget
//     {
//         public string Name => "Basic Attack";
//         public GameObject Token { get; set; }
//         public WeaponData weaponData { get; private set; }
//         public string Description
//         {
//             get
//             {
//                 // StringBuilder desc = new StringBuilder();
//                 // desc.AppendLine(actor.Name + " " + name + " | " + ActionCost + "A | " + AD + " DMG");
//                 return "";
//             }
//         }
//         public int ActionCost => weaponData.baActionCount;
//         public int STMCost => 0;
//         public bool IsAttack => true;
//         public ICharacter Actor { get; private set; }
//         public ITargetable Target { get; private set; }
//         private int AD;
//         private VisualEffect hitVFX;
//         private AnimationClip AttackAnimation;
//         private List<IActionBit> _bits;
//         private IWeapon weaponObj;
//         public List<IActionBit> Bits
//         {
//             get
//             {
//                 if (_bits == null)
//                 {
//                     CreateBits();
//                 }
//                 return _bits;
//             }
//         }
//         public HandgunBasicAttack(ICharacter a, IWeapon weapon, GameObject t)
//         {
//             Actor = a;
//             weaponObj = weapon;
//             weaponData = weapon.WeaponInfo;
//             AD = weapon.AD;
//             hitVFX = weapon.HitVFX;
//             //AttackAnimation = weapon.BasicAttackAnimation;
//             Token = t;
//         }
//         private void CreateBits()
//         {
//             _bits = new List<IActionBit>();
//             IHitBit hb = new SingleTargetHit()
//             {
//                 Actor = Actor,
//                 Damage = AD,
//                 Range = weaponData.range,
//             };
//             _bits.Add(hb);
//             if (Target != null)
//             {
//                 foreach (IActionBit a in _bits)
//                 {
//                     ((SingleTargetHit)a).Target = this.Target;
//                 }
//             }
//         }

//         public IEnumerator ResolveCoroutine
//         {
//             get
//             {
//                 yield return null;
//                 // //Debug.Log(Actor.CharAnimator);
//                 // Actor.CharAnimator.PlayAnim(AttackAnimation);
//                 // yield return new WaitForSeconds(0.8f);
//                 // weaponObj.SlashVFX.enabled = true;
//                 // // weaponObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
//                 // weaponObj.SlashVFX.Play();
//                 // yield return new WaitForSeconds(0.1f);
//                 // string info = "";
//                 // Bits.ElementAt(0).Resolve(out info);

//                 // if (info == "hit")
//                 // {
//                 //     hitVFX.enabled = true;
//                 //     hitVFX.transform.position = Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
//                 //     hitVFX.Play();
//                 // }
                
//                 // yield return new WaitForSeconds(1f);
//                 // hitVFX.Stop();
//                 // weaponObj.SlashVFX.Stop();
//             }
//         }

//         public void TargetCharacter(ITargetable t)
//         {
//             Target = t;
//         }

//         public IAction Copy()
//         {
//             return new HandgunBasicAttack(Actor, weaponObj, Token);
//         }

//         public bool isInputComplete => (Target != null);
//         public void HandleInput(PlayerController pc)
//         {
//             pc.HandleSingleTarget(this);
//         }
//     }
    
// }