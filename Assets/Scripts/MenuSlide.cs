using System;
using System.Collections;
using UnityEngine;

internal static class MenuSlide
{
    internal static IEnumerator Animate(float duration, Action<float> apply)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            apply(Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }

        apply(1f);
    }

    internal static void SetInput(CanvasGroup group, bool enabled)
    {
        group.interactable = enabled;
        group.blocksRaycasts = enabled;
    }
}
