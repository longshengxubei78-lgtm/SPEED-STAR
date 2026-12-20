using UnityEngine;

public class DeadAreaController : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.TryGetComponent<IKillable>(out IKillable killable))
        {
            killable.Kill();
        }
    }
}
