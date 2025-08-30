using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using System.Collections;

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

    public static bool operator ==(PositionInTime a, PositionInTime b)
    {
        return a.position == b.position && a.rotation == b.rotation && a.pointInTime == b.pointInTime && a.property == b.property;
    }

    public static bool operator !=(PositionInTime a, PositionInTime b)
    {
        return !(a == b);
    }

    public override bool Equals(object obj)
    {
        if (obj is PositionInTime other)
        {
            return this == other;
        }
        return false;
    }

    public override int GetHashCode()
    {
        return position.GetHashCode() ^ rotation.GetHashCode() ^ pointInTime.GetHashCode() ^ property.GetHashCode();
    }
}

public enum PositionProperty
{
    Scripted,
    PlayerMoved,
    Falling,
    Settled
}

[RequireComponent(typeof(Rigidbody2D))]
public class TimePosition : MonoBehaviour, ITimeAffectable
{
    [SerializeField] private List<PositionInTime> keyframes;

    [SerializeField] private float physicsTimeStep = 0.1f;

    private int _currentIndex = 0;

    private void Start()
    {
        keyframes = keyframes.OrderBy(x => x.pointInTime).ToList();
    }

    public float GetMaxTime()
    {
        if (keyframes.Count == 0)
            return 0f;
        var lastKeyframe = keyframes.Last();
        if (lastKeyframe.property == PositionProperty.Falling || lastKeyframe.property == PositionProperty.PlayerMoved)
        {
            return lastKeyframe.pointInTime + physicsTimeStep;
        }
        else
        {
            return lastKeyframe.pointInTime;
        }
    }

    private IEnumerator TimedPhysics(float timeStep, float currentTime)
    {
        Vector2 originalPosition = transform.position;
        var rigidbody = GetComponent<Rigidbody2D>();
        var originalBodyType = rigidbody.bodyType;
        var originalGravityScale = rigidbody.gravityScale;
        rigidbody.bodyType = RigidbodyType2D.Dynamic;
        rigidbody.gravityScale = 1f;

        yield return new WaitForSeconds(timeStep);
        rigidbody.bodyType = originalBodyType;
        rigidbody.gravityScale = originalGravityScale;
        Vector2 endPossition = transform.position;

        if ((endPossition - originalPosition).magnitude < 0.01f)
        {
            RecordPosition(endPossition, transform.rotation, currentTime + timeStep, PositionProperty.Settled);
        }
        else
        {
            RecordPosition(transform.position, transform.rotation, currentTime + timeStep, PositionProperty.Falling);
        }
    }

    public void UpdateObject(float currentTime)
    {
        int index = GetKeyframeWindowIndex(currentTime);

        if (index == -1)
            index = keyframes.Count - 1;

        Debug.Log($"Index: {index}, Count{keyframes.Count}");

        var currentKeyframe = keyframes[index];
        var firstPosition = index > 0 ? keyframes[index - 1] : currentKeyframe;
        var secondPosition = currentKeyframe;
        _currentIndex = index;

        if ((firstPosition.property == PositionProperty.Falling || firstPosition.property == PositionProperty.PlayerMoved) && secondPosition.property == PositionProperty.Scripted)
        {
            _currentIndex--;
            StartCoroutine(TimedPhysics(physicsTimeStep, currentTime));
        }
        else if (firstPosition == secondPosition || secondPosition.pointInTime == currentTime)
        {
            gameObject.transform.position = secondPosition.position;
            gameObject.transform.rotation = secondPosition.rotation;
        }
        else
        {
            float normalizedTime = (currentTime - firstPosition.pointInTime) / (secondPosition.pointInTime - firstPosition.pointInTime);

            if (Mathf.Approximately(normalizedTime, 0f))
            {
                gameObject.transform.position = firstPosition.position;
                gameObject.transform.rotation = firstPosition.rotation;
                if (secondPosition.property != PositionProperty.Scripted)
                {
                    keyframes.RemoveAt(index);
                }
                return;
            }

            gameObject.transform.position = Vector3.Lerp(firstPosition.position, secondPosition.position, normalizedTime);
            gameObject.transform.rotation = Quaternion.Slerp(firstPosition.rotation, secondPosition.rotation, normalizedTime);
        }
    }

    public int GetKeyframeWindowIndex(float currentTime)
    {
        return keyframes.FindIndex(x => x.pointInTime >= currentTime);
    }

    public int GetInsertionIndex(float currentTime)
    {
        return keyframes.FindIndex(x => x.pointInTime > currentTime);
    }

    public void RecordPosition(Vector2 position, Quaternion rotation, float? time = null, PositionProperty property = PositionProperty.PlayerMoved)
    {
        if (_currentIndex > 0 && keyframes[_currentIndex - 1].property != PositionProperty.PlayerMoved)
        {
            keyframes.RemoveAt(_currentIndex - 1);
            _currentIndex--;
        }

        float nextKeyframeTime;
        if (!time.HasValue)
        {
            float currentKeyframeTime = _currentIndex > 0 ? keyframes[_currentIndex - 1].pointInTime : 0f;
            nextKeyframeTime = Mathf.Max(currentKeyframeTime + 0.1f, 1f);
        }
        else
        {
            nextKeyframeTime = time.Value;
        }

        PositionInTime newPos = new PositionInTime { position = position, rotation = rotation, pointInTime = nextKeyframeTime, property = property };

        _currentIndex++;
        if (_currentIndex >= keyframes.Count)
        {
            keyframes.Add(newPos);
        }
        else
        {
            keyframes.Insert(_currentIndex, newPos);
        }
    }
}