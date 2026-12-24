using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Flies a spear or an arrow to where it stands. The object's authored place is where it ends up: its origin is the
/// point, its shaft runs up its own Y, and it comes in along that line with a painted streak behind it, then quivers.
/// View only; run the routine on any MonoBehaviour.
/// </summary>
public static class Missiles
{
    const float QuiverSeconds = 0.5f;
    const float QuiverDegrees = 5f;
    const float QuiverSpeed = 60f;
    const float StreakFrom = 16f; // world units of the flight's end that are painted

    /// <summary>delay seconds, then the flight from distance away; onHit as the point lands.</summary>
    public static IEnumerator Fly(Transform missile, float delay, float distance, float seconds, string streakSet, float streakSize, Action onHit)
    {
        Vector3 rest = missile.position;
        Quaternion restTurn = missile.rotation;
        Vector3 back = missile.up;
        for (float waited = 0f; waited < delay; waited += Time.deltaTime)
            yield return null;

        missile.gameObject.SetActive(true);
        if (!string.IsNullOrEmpty(streakSet))
            Streak(rest, back, Mathf.Min(distance, StreakFrom), Mathf.Max(0f, seconds - 0.05f), streakSet, streakSize);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, seconds))
        {
            missile.position = rest + back * (distance * (1f - t));
            yield return null;
        }
        missile.position = rest;
        onHit?.Invoke();

        for (float age = 0f; age < QuiverSeconds; age += Time.deltaTime)
        {
            float fade = 1f - age / QuiverSeconds;
            missile.rotation = restTurn * Quaternion.Euler(0f, 0f, Mathf.Sin(age * QuiverSpeed) * QuiverDegrees * fade * fade);
            yield return null;
        }
        missile.rotation = restTurn;
    }

    /// <summary>The paint a missile drags behind it, laid from its tail end toward the point.</summary>
    static void Streak(Vector3 point, Vector3 back, float length, float delay, string set, float size)
    {
        StrokeProjectileView painter = StrokeProjectileView.Create("Images/Particles/" + set, false);
        if (painter == null)
            return;
        float step = 1.5f * size * CueVfxUtil.Unit;
        int count = Mathf.Clamp(Mathf.CeilToInt(length / step), 2, 14);
        for (int i = 0; i < count; i++)
        {
            float away = length * (1f - i / (float)count);
            painter.PaintLater(delay * 0.4f + 0.05f * i / count, point + back * away, -back,
                size * Mathf.Lerp(0.5f, 1f, i / (float)count), 0.02f, 0.03f, 0.22f);
        }
    }

    /// <summary>
    /// A golden arrow out of the sky into a follower (Apollo's Far-Shooter, Arrows of Smintheus): it strikes, stands a
    /// moment, and sinks away. Prefab: Resources/Hubris/GodStage/GodArrow.
    /// </summary>
    public static void ShootArrow(ViewTarget target, float delay, Action onHit)
    {
        GameObject prefab = Resources.Load<GameObject>("Hubris/GodStage/GodArrow");
        if (prefab == null || target == null)
        {
            onHit?.Invoke();
            return;
        }
        GameObject arrow = UnityEngine.Object.Instantiate(prefab);
        arrow.AddComponent<ArrowShot>().Begin(target.transform, delay, onHit);
    }
}

/// <summary>One arrow of <see cref="Missiles.ShootArrow"/>, from the sky to gone. Added at runtime only.</summary>
public class ArrowShot : MonoBehaviour
{
    const float Distance = 48f;
    const float Seconds = 0.2f;
    const float Stands = 0.7f;
    const float Sinks = 0.25f;
    static readonly Vector3 FromSky = new Vector3(-0.42f, 0.78f, -0.46f);

    public void Begin(Transform target, float delay, Action onHit)
    {
        transform.position = target.position + new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-0.4f, 1.6f), -0.2f);
        Vector3 up = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-7f, 7f)) * FromSky.normalized;
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, up), up);
        // Unseen until it flies, without switching off the object its routine runs on
        transform.localScale = Vector3.zero;
        StartCoroutine(Run(target, delay, onHit));
    }

    IEnumerator Run(Transform target, float delay, Action onHit)
    {
        for (float waited = 0f; waited < delay; waited += Time.deltaTime)
            yield return null;
        transform.localScale = Vector3.one;
        yield return Missiles.Fly(transform, 0f, Distance, Seconds, "Gold", 0.16f, onHit);
        Vector3 offset = target != null ? transform.position - target.position : Vector3.zero;
        for (float t = 0f; t < Stands; t += Time.deltaTime)
        {
            if (target != null) transform.position = target.position + offset; // the row may close up under it
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / Sinks)
        {
            transform.localScale = Vector3.one * (1f - t * t);
            yield return null;
        }
        Destroy(gameObject);
    }
}
