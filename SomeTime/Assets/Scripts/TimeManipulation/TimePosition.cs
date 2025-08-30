using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

public interface ITimeAffectable
{
    public void UpdateObject(float num);

    public float GetMaxTime();
}

[System.Serializable]
public struct PositionInTime
{
    public Vector3 position;
    public Quaternion rotation;
    public float pointInTime;
    public PositionProperty property;
}

public enum PositionProperty
{
    Scripted,
    PlayerAdded
}

public class TimePosition : MonoBehaviour, ITimeAffectable
{
    [SerializeField] private List<PositionInTime> keyframes;

    private float _currentTime = 0f;

    private void Start()
    {
        keyframes = keyframes.OrderBy(x => x.pointInTime).ToList();
    }

    public float GetMaxTime()
    {
        return keyframes.Count > 0 ? keyframes.Last().pointInTime : 0f;
    }

    public void UpdateObject(float currentTime)
    {
        _currentTime = currentTime;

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

    public int GetInsertionIndex(float currentTime)
    {
        return keyframes.FindIndex(x => x.pointInTime > currentTime);
    }

    public void RecordPosition(Vector2 position, Quaternion rotation)
    {
        int currentIndex = GetInsertionIndex(_currentTime);

        if (currentIndex == -1)
            currentIndex = keyframes.Count;

        if (currentIndex > 0 && keyframes[currentIndex - 1].property == PositionProperty.PlayerAdded)
            keyframes.RemoveAt(currentIndex - 1);

        float currentKeyframeTime = currentIndex > 0 ? keyframes[currentIndex - 1].pointInTime : 0f;
        float nextKeyframeTime = Mathf.Max(currentKeyframeTime + 0.1f, 1f);

        PositionInTime newPos = new PositionInTime { position = position, rotation = rotation, pointInTime = nextKeyframeTime, property = PositionProperty.PlayerAdded };

        _currentTime = nextKeyframeTime;
        keyframes.Insert(currentIndex, newPos);
    }
}