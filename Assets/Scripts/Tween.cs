using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 極簡 tween（唔想引入 DOTween）。全部用 unscaledDeltaTime，
/// 彈窗開住時間都唔會停。
/// </summary>
public static class Tween
{
    public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    public static float OutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = t - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }

    public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;

    public static IEnumerator Scale(Transform tr, Vector3 from, Vector3 to, float dur,
                                    Func<float, float> ease = null)
    {
        if (tr == null) yield break;
        ease = ease ?? OutCubic;
        tr.localScale = from;

        float t = 0f;
        while (t < dur)
        {
            if (tr == null) yield break;          // 物件中途被 Destroy 就停
            t += Time.unscaledDeltaTime;
            tr.localScale = Vector3.LerpUnclamped(from, to, ease(Mathf.Clamp01(t / dur)));
            yield return null;
        }
        if (tr != null) tr.localScale = to;
    }

    /// <summary>底部對齊嘅直線移動（用 anchoredPosition）。</summary>
    public static IEnumerator Move(RectTransform rt, Vector2 from, Vector2 to, float dur,
                                   Func<float, float> ease = null)
    {
        if (rt == null) yield break;
        ease = ease ?? OutCubic;
        float t = 0f;
        while (t < dur)
        {
            if (rt == null) yield break;
            t += Time.unscaledDeltaTime;
            rt.anchoredPosition = Vector2.LerpUnclamped(from, to, ease(Mathf.Clamp01(t / dur)));
            yield return null;
        }
        if (rt != null) rt.anchoredPosition = to;
    }

    /// <summary>由細變大，帶一點回彈。</summary>
    public static IEnumerator Pop(Transform tr, float overshoot = 1.15f, float dur = 0.26f)
    {
        yield return Pop(tr, overshoot, dur, null);
    }

    /// <summary>同上，完成後回呼（解鎖動畫要喺彈完之後才收埋）。</summary>
    public static IEnumerator Pop(Transform tr, float overshoot, float dur, System.Action onDone)
    {
        if (tr == null) yield break;
        var start = Vector3.one * 0.65f;
        tr.localScale = start;
        yield return Scale(tr, start, Vector3.one * overshoot, dur * 0.6f, OutBack);
        if (tr == null) yield break;
        yield return Scale(tr, Vector3.one * overshoot, Vector3.one, dur * 0.4f, OutCubic);
        onDone?.Invoke();
    }

    /// <summary>快速脹一下再復原（落子、按鈕回饋）。</summary>
    public static IEnumerator Punch(Transform tr, float amount = 1.06f, float dur = 0.18f)
    {
        if (tr == null) yield break;
        yield return Scale(tr, Vector3.one, Vector3.one * amount, dur * 0.45f, OutCubic);
        yield return Scale(tr, Vector3.one * amount, Vector3.one, dur * 0.55f, OutCubic);
    }

    /// <summary>左右震（唔合法操作）。</summary>
    public static IEnumerator Shake(RectTransform rt, float strength = 14f, float dur = 0.28f)
    {
        if (rt == null) yield break;
        var basePos = rt.anchoredPosition;
        float t = 0f;
        while (t < dur)
        {
            if (rt == null) yield break;
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / dur);
            float x = Mathf.Sin(t * 70f) * strength * k;
            rt.anchoredPosition = basePos + new Vector2(x, 0f);
            yield return null;
        }
        if (rt != null) rt.anchoredPosition = basePos;
    }
}
