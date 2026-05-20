using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class JumpAction : IAction
{
    public string Name => "Jump";
    public string Description { get; private set; }
    public int ActionCost => 1;
    public int STMCost => 0;
    public int TargetRange => 0;
    public bool IsAttack => false;
    public ICharacter Actor { get; private set; }
    public GameObject Token => TokenManager.Instance.MoveToken;

    public JumpAction(ICharacter a)
    {
        Actor = a;
    }

    public List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            return ret;
        }
    }

    public IAction Copy()
    {
        return new JumpAction(Actor);
    }

    public bool isInputComplete => true;

    public IInputHandler GetInputHandler()
    {
        return new ConfirmInput();
    }

    public void HandleInput(PlayerController pc)
    {

    }
    public void InitializeInput(PlayerController pc)
    {
        
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.25f);
            float elapsed = 0f;
            float arcHeight = 1f;
            float time = 1f;
            Vector3 start = BattleField.Instance.BoardToWorldSpace(Actor.BoardPosition);
            while (elapsed < time)
            {
                float t = elapsed / time;
                Vector3 linearPos = start;
                float yOffset = arcHeight * 4f * (t - t * t);
                Actor.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                elapsed += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
        }
    }


}
