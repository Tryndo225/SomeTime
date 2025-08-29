using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

public interface ITimeAffectable
{
    public void UpdateObject(float num);
}

[System.Serializable]
public struct PositionInTime
{
    public Vector3 position;
    public Quaternion rotation;
    public float pointInTime;
}

public class TimePosition : MonoBehaviour, ITimeAffectable
{
    [SerializeField] private List<PositionInTime> keyframes;
    void Start()
    {
        keyframes = keyframes.OrderBy(x => x.pointInTime).ToList();
    }

    public void UpdateObject(float currentTime)
    {
        PositionInTime firstPosition = keyframes.Where(x => x.pointInTime <= currentTime).Last();
        PositionInTime secondPosition = keyframes.Where(x => x.pointInTime >= currentTime).First();

        if (firstPosition.pointInTime == keyframes.Last().pointInTime)
        {
            gameObject.transform.position = secondPosition.position;
            gameObject.transform.rotation = secondPosition.rotation;
        }
        else if (secondPosition.pointInTime == keyframes.First().pointInTime)
        {
            gameObject.transform.position = firstPosition.position;
            gameObject.transform.rotation = firstPosition.rotation;
        }
        else
        {
            float normalizedTime = (currentTime - firstPosition.pointInTime) / (secondPosition.pointInTime - firstPosition.pointInTime);

            gameObject.transform.position = Vector3.Lerp(firstPosition.position, secondPosition.position, normalizedTime);
            gameObject.transform.rotation = Quaternion.Slerp(firstPosition.rotation, secondPosition.rotation, normalizedTime);
        }
    }
}
