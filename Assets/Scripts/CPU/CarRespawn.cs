using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class CarRespawn
{
    private readonly Rigidbody _myRigidBody;
    public CarRespawn(Rigidbody myRigidBody) 
    {
        _myRigidBody = myRigidBody;
    }


    public void Respawn(NextWaypointSelector selector)
    {
        _myRigidBody.linearVelocity = Vector3.zero;
        _myRigidBody.angularVelocity = Vector3.zero;

        Transform respawnPoint = selector.CurrentWayPoint.transform;
        Transform nextWayPoint = selector.GetNextWayPoint().transform;


        Vector3 direction = nextWayPoint.position - respawnPoint.position;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        _myRigidBody.transform.SetPositionAndRotation(respawnPoint.position, targetRotation);
        Physics.SyncTransforms();

        _myRigidBody.AddForce(_myRigidBody.transform.forward * 10f, ForceMode.VelocityChange);
    }
}