using UnityEngine;
using UnityEngine.UIElements;
public class BarrelRoll
{
    private Rigidbody _carRgidbody = default;
    private GroundInfo _groundInfo = default;
    private float thresholdDegPerSec = 45f;
    public BarrelRoll(Rigidbody carRgidbody,GroundInfo groundInfo)
    {
        _carRgidbody = carRgidbody;
        _groundInfo = groundInfo;
    }
    public void BarrelRollStart()
    {
        //if (_groundInfo.groundDistance == Mathf.Infinity)
        //{
        //    return;
        //}
        //float landingTime = GetLandingTime(_groundInfo.groundDistance);
        //bool shouldRoll = RollJudgement(landingTime);
        Vector3 localAngularVel = _carRgidbody.transform.InverseTransformDirection(_carRgidbody.angularVelocity);
        float zSpeedDeg = localAngularVel.z * Mathf.Rad2Deg;
        Debug.Log($"zSpeedDeg: {zSpeedDeg}");
        // 左右どちらの回転でも判定できるよう絶対値で比較
        if (Mathf.Abs(zSpeedDeg) >= thresholdDegPerSec)
        {
            Roll(200000f);
        }
    }
    public void FixedTick()
    {
        Roll(2000f);
    }
    private void BarrelRollEnd()
    {

    }
    private void Roll(float torque)
    {
        _carRgidbody.AddTorque(_carRgidbody.transform.forward * torque, ForceMode.Force);
    }
    private float GetLandingTime(float fallHeight)
    {
        float landingTime = Mathf.Sqrt((2 * fallHeight) / Physics.gravity.magnitude);
        return landingTime;
    }
    private bool RollJudgement(float landingTime)
    {
        float rollValue = _carRgidbody.angularVelocity.magnitude;

        if (rollValue < 0.001f)
        {
            return false;
        }

        float oneRotationTime = (2.0f * Mathf.PI) / rollValue;


        if(oneRotationTime < landingTime)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
}
