using UnityEngine.U2D.Animation;

internal static class PlayerAppearance
{
    internal static void ApplySkin(SpriteLibrary library, SpriteLibraryAsset skin)
    {
        // The character libraries use Default for each body part. The run scene also has named variants.
        foreach (SpriteResolver resolver in library.GetComponentsInChildren<SpriteResolver>())
        {
            string category = resolver.GetCategory();
            if (!string.IsNullOrEmpty(category))
                resolver.SetCategoryAndLabel(category, "Default");
        }

        library.spriteLibraryAsset = skin;
    }
}
