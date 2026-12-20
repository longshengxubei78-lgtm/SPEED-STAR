using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SpeedMeter : MonoBehaviour
{
    private const float KilometersPerHour = 3.6f;
    private const int SegmentCount = 10;
    [SerializeField] private TextMeshProUGUI _speedMeter = default;
    [SerializeField]private Image _segments;
    private int _displayedSpeed = -1;
    public void SetMeterValue(float metersPerSecond, float maxSpeed)
    {
        int speed = Mathf.RoundToInt(metersPerSecond * KilometersPerHour);
        if (speed != _displayedSpeed)
        {
            _speedMeter.SetText("{0} <size=48%>km/h</size>", speed);
            _displayedSpeed = speed;
        }

        if (_segments != null)
        {
            float ratio = Mathf.InverseLerp(0f, maxSpeed, metersPerSecond);
            int lit = speed == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(ratio * SegmentCount));
            _segments.fillAmount = lit / (float)SegmentCount;
        }
    }
}
