using UnityEngine;

/// <summary>
/// ジャンプごとに一度だけロールを補助する。調整値は共有し、経過時間・角度・進行状態は車ごとに持つ。
/// <para>③ 離陸判定 → ② 初速 → ① 緩急と⑤ 着地予測 → ④ ロール軸だけの姿勢復帰。</para>
/// <para>車体の前方が Z 軸。角速度は rad/s、半周は π rad、一周は 2π rad。</para>
/// </summary>
public class BarrelRoll
{
    private enum Phase
    {
        Idle,
        Waiting,
        Rolling,
        Recovering
    }

    private readonly Rigidbody _carRigidbody;
    private readonly BarrelRollParameters _parameters;

    private Phase _phase;
    private float _graceRemaining;
    private float _rollDirection;
    private float _rolledAngle;

    public BarrelRoll(Rigidbody carRigidbody, BarrelRollParameters parameters)
    {
        _carRigidbody = carRigidbody;
        _parameters = parameters;
        if (_parameters == null)
        {
            Debug.LogError("Barrel Roll Parameters が未設定のため、ロール補助を無効にします。", carRigidbody);
        }
    }

    /// <summary>
    /// ③ 空中状態に入ったときだけ呼ぶ。前のジャンプで復帰途中だった場合もここからやり直す。
    /// <para>離陸した回にも両コントローラーから FixedTick が呼ばれるため、発動判定はそこで一度だけ行う。</para>
    /// </summary>
    public void BarrelRollStart()
    {
        ResetForNextJump();
        if (_parameters == null)
        {
            return;
        }

        _graceRemaining = _parameters.GraceSeconds;
        _phase = Phase.Waiting;
    }

    /// <summary>
    /// 空中の物理更新。Waiting を抜けたら次の離陸まで発動判定には戻らない。
    /// <para>猶予が 0.15 秒、更新間隔が 0.02 秒なら、離陸時から 0.14 秒後までの計 8 回を調べる。</para>
    /// </summary>
    public void FixedTick()
    {
        if (_phase == Phase.Waiting)
        {
            // 猶予が 0 秒でも、離陸した瞬間の判定は残す。
            if (!TryStartRoll())
            {
                _graceRemaining -= Time.fixedDeltaTime;
                if (_graceRemaining <= 0f)
                {
                    _phase = Phase.Idle;
                }
            }

            // 初速を与えた直後はまだ物理計算前。次の更新で実際に進んだ角度を数える。
            return;
        }

        if (_phase == Phase.Rolling)
        {
            RollControl();
        }

        // 一周した更新からブレーキをかけるため、上の if とは独立して判定する。
        if (_phase == Phase.Recovering)
        {
            RecoverRotation();
        }
    }

    /// <summary>
    /// ②・③ 車体から見た角速度を毎回読み直し、条件を満たした瞬間だけ回転を後押しする。
    /// <para>左右の判定には符号を残し、発動のしきい値には絶対値を使う。−60°/秒も大きさは 60°/秒。</para>
    /// <para>発動時の速さが 5、初速の目標が 6 なら、追加できるのは最大 1 rad/s。</para>
    /// </summary>
    private bool TryStartRoll()
    {
        Vector3 forward = _carRigidbody.rotation * Vector3.forward;
        float rollRate = Vector3.Dot(_carRigidbody.angularVelocity, forward);
        float startSpeed = Mathf.Abs(rollRate);
        if (startSpeed <= 0f || startSpeed * Mathf.Rad2Deg < _parameters.ThresholdDegPerSec)
        {
            return false;
        }

        _rollDirection = Mathf.Sign(rollRate);
        _phase = Phase.Rolling;

        float startLimit = Mathf.Min(_parameters.TargetRollSpeed, _carRigidbody.maxAngularVelocity);
        float kick = Mathf.Clamp(startLimit - startSpeed, 0f, _parameters.KickDeltaSpeed);
        if (kick > 0f)
        {
            // VelocityChange は角速度の変化量。車体基準の Z 軸だけに、時間を掛けず一度だけ加える。
            Vector3 localKick = Vector3.forward * (_rollDirection * kick);
            _carRigidbody.AddRelativeTorque(localKick, ForceMode.VelocityChange);
        }

        return true;
    }

    /// <summary>
    /// ①・⑤ 角速度から進んだ角度を積み上げ、一周するか復帰の時間が来たら加速をやめる。
    /// <para>毎秒 6 rad で 0.02 秒なら 0.12 rad 進む。逆向きに押し戻された分は合計から引く。</para>
    /// <para>補正は「目標の角速度 − 実際の角速度」に倍率を掛ける。目標を超えるとブレーキになる。</para>
    /// </summary>
    private void RollControl()
    {
        Vector3 localAngularVel = Quaternion.Inverse(_carRigidbody.rotation) * _carRigidbody.angularVelocity;
        float forwardRollSpeed = localAngularVel.z * _rollDirection;
        _rolledAngle += forwardRollSpeed * Time.fixedDeltaTime;

        float fullTurn = Mathf.PI * 2f;
        float remainingAngle = fullTurn - _rolledAngle;
        if (remainingAngle <= 0f)
        {
            _phase = Phase.Recovering;
            return;
        }

        float progress = Mathf.Clamp01(_rolledAngle / fullTurn);
        float plannedSpeed = GetPlannedSpeed(progress);
        if (_parameters.PredictLanding && TryGetLandingTime(out float landingTime))
        {
            float availableTime = landingTime - _parameters.RecoveryTime;
            if (availableTime <= Time.fixedDeltaTime)
            {
                // 残り時間が物理更新一回分以下なら、割り算を避けて姿勢復帰を優先する。
                _phase = Phase.Recovering;
                return;
            }

            // 残り半周を 0.4 秒で回すなら、平均で π ÷ 0.4 ≒ 7.85 rad/s が必要。
            float requiredSpeed = remainingAngle / availableTime;
            plannedSpeed = Mathf.Max(plannedSpeed, requiredSpeed);
        }

        float speedLimit = Mathf.Min(_parameters.PeakRollSpeed, _carRigidbody.maxAngularVelocity);
        float targetSpeed = Mathf.Min(plannedSpeed, speedLimit) * _rollDirection;
        float speedError = targetSpeed - localAngularVel.z;
        float rollAcceleration = speedError * _parameters.RollSpeedGain;
        float xCorrection = -localAngularVel.x * _parameters.AxisStabilityGain;
        float yCorrection = -localAngularVel.y * _parameters.AxisStabilityGain;
        Vector3 localCorrection = new Vector3(xCorrection, yCorrection, rollAcceleration);
        _carRigidbody.AddRelativeTorque(localCorrection, ForceMode.Acceleration);
    }

    /// <summary>
    /// ① 進捗率は進んだ角度 ÷ 一周の角度。InverseLerp は各区間の進み具合を 0〜1 に直す。
    /// <para>初期設定では 0〜90° で加速、90〜270° で最高速、270〜360° で減速。</para>
    /// <para>Lerp は開始値 ＋ 差 × 割合。45° なら 6 ＋ (12 − 6) × 0.5 ＝ 9 rad/s。</para>
    /// </summary>
    private float GetPlannedSpeed(float progress)
    {
        float accelT = Mathf.InverseLerp(0f, _parameters.AccelerationEnd, progress);
        float riseSpeed = Mathf.Lerp(_parameters.TargetRollSpeed, _parameters.PeakRollSpeed, accelT);
        float brakeT = Mathf.InverseLerp(_parameters.BrakingStart, 1f, progress);
        return Mathf.Lerp(riseSpeed, _parameters.FinishRollSpeed, brakeT);
    }

    /// <summary>
    /// ⑤ 真下の道路と着地点が同じ高さと仮定し、空中状態が終わるまでの秒数を予測する。
    /// <para>h は接地判定までの高さ、v は上向きが正の速度、g は重力の大きさ。t 秒後の高さは h ＋ vt − gt²/2。</para>
    /// <para>高さが 0 になる未来の時刻は (v ＋ √(v² ＋ 2gh)) ÷ g。頂点で h が 4.905 m なら約 1 秒。</para>
    /// <para>段差や斜面では誤差が出る。路面が見つからない場合は通常の速度曲線だけを使う。</para>
    /// </summary>
    private bool TryGetLandingTime(out float landingTime)
    {
        landingTime = 0f;
        float g = -Physics.gravity.y;
        if (!_carRigidbody.useGravity || g <= 0f)
        {
            return false;
        }

        // 車が逆さでも世界の下を測る。車体や壁、トリガーは接地先に含めない。
        if (!Physics.Raycast(_carRigidbody.position, Vector3.down, out RaycastHit hit,
                Mathf.Infinity, _parameters.RoadMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float h = hit.distance - _parameters.LandingHeight;
        float v = _carRigidbody.linearVelocity.y;
        if (h <= 0f)
        {
            // 離陸直後にまだ路面に近い間は予測を保留。下降中なら即座に復帰する。
            return v < 0f;
        }

        landingTime = (v + Mathf.Sqrt(v * v + 2f * g * h)) / g;
        return true;
    }

    /// <summary>
    /// ④ 車体の前方を固定したまま、屋根を上へ向ける。補正も終了判定もロール成分だけを使う。
    /// <para>射影は車の真後ろから見た画面に世界の上向きの矢印を映す操作。真上や真下を向くと矢印が点になる。</para>
    /// <para>内積は角速度のうち前方軸に沿う量を取り出す。前方が (0,0,1)、角速度が (2,3,−4) なら −4 rad/s。</para>
    /// <para>姿勢のずれを戻す加速度と、回転の勢いを弱めるブレーキを合わせる。旋回や上下の傾きには力を加えない。</para>
    /// </summary>
    private void RecoverRotation()
    {
        Quaternion rotation = _carRigidbody.rotation;
        Vector3 forward = rotation * Vector3.forward;
        Vector3 projectedUp = Vector3.ProjectOnPlane(Vector3.up, forward);
        float minLength = _parameters.MinProjectedUpLength;
        bool hasTarget = projectedUp.sqrMagnitude > minLength * minLength;
        float rollErrorDeg = 0f;
        if (hasTarget)
        {
            Vector3 currentUp = rotation * Vector3.up;
            rollErrorDeg = Vector3.SignedAngle(currentUp, projectedUp.normalized, forward);
        }

        float rollRate = Vector3.Dot(_carRigidbody.angularVelocity, forward);
        bool isAligned = hasTarget && Mathf.Abs(rollErrorDeg) <= _parameters.AlignmentToleranceDeg;
        bool isSlow = Mathf.Abs(rollRate) <= _parameters.RollRateTolerance;
        if (isAligned && isSlow)
        {
            _phase = Phase.Idle;
            return;
        }

        float restoreAccel = rollErrorDeg * Mathf.Deg2Rad * _parameters.RecoveryGain;
        float brakeAccel = -rollRate * _parameters.RecoveryDamping;
        _carRigidbody.AddTorque(forward * (restoreAccel + brakeAccel), ForceMode.Acceleration);
    }

    /// <summary>車体そのものの角速度を残し、ジャンプごとの記録だけを消す。</summary>
    public void ResetForNextJump()
    {
        _phase = Phase.Idle;
        _graceRemaining = 0f;
        _rollDirection = 0f;
        _rolledAngle = 0f;
    }
}
