using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour
{
    public EnemyController controller;

    void Awake()
    {
        if (controller == null)
            controller = GetComponentInParent<EnemyController>();
    }

    // Name MUST match what you pick in the Animation Event
    public void SpawnProjectile()
    {
        if (controller != null)
            controller.SpawnProjectile();
    }
}
