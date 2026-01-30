using UnityEngine;

public class EnemyAnimationRelay : MonoBehaviour
{
    public EnemyController controller;

    // called by Animation Event
    public void SpawnProjectile()
    {
        Debug.Log("[Relay] SpawnProjectile called on " + gameObject.name);

        if (controller != null)
        {
            controller.SpawnProjectile();
        }
        else
        {
            Debug.LogWarning("[Relay] No EnemyController assigned on " + gameObject.name);
        }
    }
}
