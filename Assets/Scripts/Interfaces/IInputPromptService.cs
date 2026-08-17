using System.Collections.Generic;

public interface IInputPromptService
{
    void Show(string message);
    void UpdateText(string message);
    void Hide();
}

public interface IBagService
{
    void SetLocked(bool b);
    List<IWeapon> GetHands();
    List<IWeapon> GetBag();
}