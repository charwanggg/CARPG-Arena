using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class DeceptiveBoomerangSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public Canvas CustomUICanvas;
    public string SkillName => "Deceptive Boomerang";
    private int mode;
    void Awake()
    {
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
        CustomUICanvas.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new DeceptiveBoomerang(weaponObj, this);
    }

    public void OpenUI(Camera cam)
    {
        CustomUICanvas.worldCamera = cam;
        CustomUICanvas.enabled = true;
        CustomUICanvas.planeDistance = 1f;
    }

    public void CloseUI(Camera cam)
    {
        CustomUICanvas.enabled = false;
    }

    public void SetMode(int m)
    {
        Debug.Log("MODE SET TO " + m);
        mode = m;
    }

    private class DeceptiveBoomerang : IAction, SingleTarget, ICustomUI
    {
        private DeceptiveBoomerangSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 25;
        public int TargetRange => 7;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private float highDamage => weaponObj.AD * 1.25f;
        private float trueDamage => weaponObj.AD * 0.5f; 
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        private int mode;
        public List<IActionBit> Bits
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
        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            IHitBit hbTrueDamage = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = trueDamage,
                TrueStrike = 1f,
                Range = new Vector2Int(10000, 10000),
                Target = Target
            };

            IHitBit hbHighDamage = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = highDamage,
                Range = new Vector2Int(10000, 10000),
                Target = Target
            };
            if (mode == 0)
            {
                _bits.Add(hbHighDamage);
                _bits.Add(hbTrueDamage);
            }
            else
            {
                _bits.Add(hbTrueDamage);
                _bits.Add(hbHighDamage);
            }        
        }
        internal DeceptiveBoomerang(IWeapon wObj, DeceptiveBoomerangSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.8f);
                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                Vector3 targetPos = Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                Vector3 startPos = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                float overshootDistance = 3.5f;
                Vector3 dir = (targetPos - startPos).normalized;
                Vector3 overshootPos = targetPos + dir * overshootDistance;
                float goDuration = 1f;
                float returnDuration = 1f;

                bool passedTarget = false;
                bool passedTarget2 = false;
                float t = 0f;
                Vector3 prevPos = startPos;

                // Move forward
                while (t < 1f)
                {
                    t += Time.deltaTime / goDuration;
                    Vector3 currentPos = Vector3.Lerp(startPos, overshootPos, t);
                    skillObj.SlashVFX.transform.position = currentPos;

                    if (!passedTarget)
                    {
                        // Project positions onto movement direction
                        float prevDot = Vector3.Dot(prevPos - targetPos, dir);
                        float currDot = Vector3.Dot(currentPos - targetPos, dir);

                        // Sign change => crossed target
                        if (prevDot < 0f && currDot >= 0f)
                        {
                            passedTarget = true;
                            string info = "";
                            IActionBit bit = Bits.ElementAt(0);
                            // ((HitBit)bit).Damage = damage;
                            bit.Resolve(out info);
                            if (info == "hit")
                            {
                                skillObj.HitVFX.enabled = true;
                                skillObj.HitVFX.Play();
                                skillObj.HitVFX.transform.position = ((SingleTargetHit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                            }
                        }
                    }

                    prevPos = currentPos;
                    yield return null;
                }

                // Move back
                t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / returnDuration;
                    Vector3 currentPos = Vector3.Lerp(overshootPos, startPos, t);
                    skillObj.SlashVFX.transform.position = currentPos;

                    if (!passedTarget2)
                    {
                        float prevDot = Vector3.Dot(prevPos - targetPos, dir);
                        float currDot = Vector3.Dot(currentPos - targetPos, dir);

                        if (prevDot > 0f && currDot <= 0f)
                        {
                            passedTarget2 = true;
                            string info = "";
                            IActionBit bit = Bits.ElementAt(1);
                            // ((HitBit)bit).Damage = damage;
                            bit.Resolve(out info);
                            if (info == "hit")
                            {
                                skillObj.HitVFX.enabled = true;
                                skillObj.HitVFX.Play();
                                skillObj.HitVFX.transform.position = ((SingleTargetHit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                            }
                        }
                    }

                    prevPos = currentPos;
                    yield return null;
                }

                skillObj.SlashVFX.transform.position = startPos;
                skillObj.SlashVFX.Stop();                
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public IAction Copy()
        {
            DeceptiveBoomerang ret = new DeceptiveBoomerang(weaponObj, skillObj);
            ret.TargetCharacter(Target);
            return ret;
        }

        public bool isInputComplete => (Target != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
            if (mode != skillObj.mode)
            {
                mode = skillObj.mode;
                CreateBits();
            }   
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public void OnCloseUI(Camera cam)
        {
            skillObj.CloseUI(cam);
        }

        public void OnOpenUI(Camera cam)
        {
            skillObj.OpenUI(cam);
            Debug.Log("OPEN UI CALLED");
        }
    }
}
