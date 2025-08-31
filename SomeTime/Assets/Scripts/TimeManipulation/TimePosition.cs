using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEditor.PlayerSettings;
using static UnityEngine.Rendering.DebugUI.Table;

public interface ITimeAffectable
{
    public void UpdateObject(float num, bool m);

    public float GetMaxTime();

    public bool IsBranching() => false;
}

[System.Serializable]
public class PositionInTime
{
    public Vector3 position;
    public Quaternion rotation;
    public float pointInTime;
    [NonSerialized] public float originalPointInTime;
    [NonSerialized] public PositionInTime branchParent = null;

    public PositionInTime() { }
    public PositionInTime(Vector3 pos, Quaternion rot, float timePoint, PositionInTime parent = null)
    {
        position = pos;
        rotation = rot;
        pointInTime = timePoint;
        branchParent = parent;
        originalPointInTime = timePoint;
    }
}

public class TimePosition : MonoBehaviour, ITimeAffectable
{
    [SerializeField] private List<PositionInTime> keyframes;

    private PositionInTime lastKeyframePosition;
    private float currentTimeStore;

    public float branchInterpolationCoefficient;
    private float timer = 0;

    void Start()
    {
        keyframes = keyframes.OrderBy(x => x.pointInTime).ToList();

        foreach (var keyframe in keyframes)
        {
            keyframe.originalPointInTime = keyframe.pointInTime;
        }
    }
    void Update()
    {
        currentTimeStore = FindAnyObjectByType<SliderScript>().currentValue;

        timer += Time.deltaTime;

        if (timer >= 0.1)
        {
            timer = 0;
            if (lastKeyframePosition.branchParent is not null && 
                (gameObject.transform.position != lastKeyframePosition.position || gameObject.transform.rotation != lastKeyframePosition.rotation) &&
                gameObject.GetComponent<Rigidbody2D>().gravityScale == 1)
            {
                NewPhysicsPosition();
            }
        }
    }

    public void UpdateObject(float currentTime, bool manipulating)
    {
        if (lastKeyframePosition is null)
        {
            lastKeyframePosition = keyframes[0];
        }

        if (currentTime > lastKeyframePosition.pointInTime && lastKeyframePosition.branchParent is not null)
        {
            if (manipulating)
            {
                gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Dynamic;
                gameObject.GetComponent<Rigidbody2D>().gravityScale = 1;
                gameObject.GetComponent<Rigidbody2D>().freezeRotation = false;
            }
            else if (gameObject.GetComponent<Rigidbody2D>().bodyType != RigidbodyType2D.Kinematic)
            {
                gameObject.GetComponent<Rigidbody2D>().gravityScale = 0;
                gameObject.GetComponent<Rigidbody2D>().freezeRotation = true;
                gameObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            }
            return;
        }
        else if (gameObject.GetComponent<Rigidbody2D>().bodyType != RigidbodyType2D.Kinematic)
        {
            gameObject.GetComponent<Rigidbody2D>().gravityScale = 0;
            gameObject.GetComponent<Rigidbody2D>().freezeRotation = true;
            gameObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        PositionInTime firstPosition;
        PositionInTime secondPosition;

        if (lastKeyframePosition.branchParent is not null)
        {
            if (currentTime <= lastKeyframePosition.branchParent.pointInTime)
            {
                lastKeyframePosition.branchParent.pointInTime = lastKeyframePosition.branchParent.originalPointInTime;
                lastKeyframePosition = lastKeyframePosition.branchParent;
            }

            if (lastKeyframePosition.branchParent is not null)
            {
                secondPosition = lastKeyframePosition;
                firstPosition = lastKeyframePosition.branchParent;
            }
            else
            {
                firstPosition = keyframes.Where(x => x.pointInTime <= currentTime).Last();
                secondPosition = keyframes.Where(x => x.pointInTime >= currentTime).First();
            }
        }
        else
        {
            firstPosition = keyframes.Where(x => x.pointInTime <= currentTime).Last();

            if (currentTime > 1)
            {
                secondPosition = new PositionInTime(firstPosition.position, firstPosition.rotation, Int32.MaxValue);
            }
            else
            {
                secondPosition = keyframes.Where(x => x.pointInTime >= currentTime).First();
            }
        }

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

        if (lastKeyframePosition.branchParent is not null)
        {
            if (lastKeyframePosition.branchParent.branchParent is not null)
            {
                lastKeyframePosition = new PositionInTime(
                    gameObject.transform.position,
                    gameObject.transform.rotation,
                    currentTime,
                    lastKeyframePosition.branchParent);
            }
        }
    }
    public void RecordPosition(Vector2 pos, Quaternion rot)
    {
        FindAnyObjectByType<SliderScript>().zeroWarning |= currentTimeStore == 0;

        if (currentTimeStore == 0) return;

        if (lastKeyframePosition.pointInTime == currentTimeStore)
        {
            lastKeyframePosition.position = pos;
            lastKeyframePosition.rotation = rot;

            lastKeyframePosition.branchParent.pointInTime = ((currentTimeStore - lastKeyframePosition.pointInTime) * (Vector3.Distance(lastKeyframePosition.branchParent.position, pos) / Vector3.Distance(lastKeyframePosition.branchParent.branchParent.position, lastKeyframePosition.branchParent.position))) + lastKeyframePosition.branchParent.pointInTime;
        }
        else if (lastKeyframePosition.branchParent is not null && lastKeyframePosition.branchParent.branchParent is null)
        {
            lastKeyframePosition = new PositionInTime(pos, rot, ((currentTimeStore - lastKeyframePosition.branchParent.pointInTime) / 2) + lastKeyframePosition.branchParent.pointInTime, lastKeyframePosition.branchParent);

            lastKeyframePosition = new PositionInTime(pos, rot, currentTimeStore, lastKeyframePosition);
        }
        else
        {
            lastKeyframePosition = new PositionInTime(pos, rot, ((currentTimeStore - lastKeyframePosition.pointInTime) / 2) + lastKeyframePosition.pointInTime, lastKeyframePosition);
            lastKeyframePosition = new PositionInTime(pos, rot, currentTimeStore, lastKeyframePosition);
        }
    }
    private void NewPhysicsPosition()
    {
        if (gameObject.transform.position != lastKeyframePosition.position || gameObject.transform.rotation != lastKeyframePosition.rotation)

        lastKeyframePosition = new PositionInTime(gameObject.transform.position, gameObject.transform.rotation, currentTimeStore, lastKeyframePosition);
    }
    public float GetMaxTime()
    {
        if (gameObject.GetComponent<Rigidbody2D>().gravityScale == 1)
        {
            return currentTimeStore + 0.1f;
        }

        return Mathf.Max(keyframes.Last().pointInTime, lastKeyframePosition.pointInTime);
    }

    bool ITimeAffectable.IsBranching() => lastKeyframePosition.branchParent is not null;
}