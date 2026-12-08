using UnityEngine;

// The "Hold" card in the HUD: tap it to put the falling shape aside (same as swiping up).
public class HoldButton : MonoBehaviour
{
    public void OnClickHold()
    {
        if (Managers.Input.CanControl())
            Managers.Spawner.Hold();
    }
}
