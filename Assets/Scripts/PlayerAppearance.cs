using UnityEngine.U2D.Animation;

internal static class PlayerAppearance
{
    internal const string DefaultSkinLabel = "Default";

    internal static void ApplySkin(SpriteLibrary library, string skinLabel)
    {
        foreach (SpriteResolver resolver in library.GetComponentsInChildren<SpriteResolver>(true))
        {
            string category = resolver.GetCategory();
            if (string.IsNullOrEmpty(category)) continue;

            string label = library.GetSprite(category, skinLabel) != null ? skinLabel : DefaultSkinLabel;
            resolver.SetCategoryAndLabel(category, label);
        }
    }
}
