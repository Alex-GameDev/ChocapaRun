using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

internal static class PlayerSpriteSwap
{
    internal const string ModelPath = "Assets/Models/Player_1.psb";
    internal const string BaseLibraryPath = "Assets/Models/Player_Base.spriteLib";
    internal const string ControllerPath = "Assets/Animation/Player.controller";
    internal const string DefaultLabel = "Default";

    private const string VariantMenu = "Assets/Player/Create Sprite Library Variant";
    private const string ConfigureMenu = "GameObject/Player/Configure Sprite Swap";

    [MenuItem(VariantMenu, true)]
    private static bool CanCreateVariant()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        return path != ModelPath && string.Equals(Path.GetExtension(path), ".psb", StringComparison.OrdinalIgnoreCase);
    }

    [MenuItem(VariantMenu)]
    private static void CreateVariantForSelection()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        try
        {
            string variantPath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path, ".spriteLib"));
            var variant = CreateVariant(path, variantPath);
            Selection.activeObject = variant;
            EditorGUIUtility.PingObject(variant);
        }
        catch (InvalidOperationException error)
        {
            EditorUtility.DisplayDialog("Sprite Library de Player", error.Message, "Cerrar");
        }
    }

    [MenuItem(ConfigureMenu, true)]
    private static bool CanConfigureSelectedModel()
    {
        return Selection.activeGameObject != null && !EditorUtility.IsPersistent(Selection.activeGameObject)
            && !EditorApplication.isPlayingOrWillChangePlaymode && FindPlayerAnimator(Selection.activeGameObject) != null;
    }

    [MenuItem(ConfigureMenu)]
    private static void ConfigureSelectedModel()
    {
        Animator animator = FindPlayerAnimator(Selection.activeGameObject);
        try
        {
            Configure(animator);
        }
        catch (InvalidOperationException error)
        {
            EditorUtility.DisplayDialog("Sprite Library de Player", error.Message, "Cerrar");
        }
    }

    private static Animator FindPlayerAnimator(GameObject root)
    {
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (controller == null)
            return null;

        return root.GetComponentsInChildren<Animator>(true)
            .FirstOrDefault(animator => animator.runtimeAnimatorController == controller);
    }

    private static GameObject LoadModel(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new InvalidOperationException("El PSB debe importarse como Sprite (2D and UI), Multiple, Individual Sprites (Mosaic), con Character Rig > Use as Rig.");
    }

    private static SpriteRenderer[] ReadParts(GameObject model)
    {
        return model.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(renderer => renderer.sprite != null)
            .ToArray();
    }

    internal static SpriteLibraryAsset CreateLibrary(string outputPath, IEnumerable<SpriteRenderer> parts, string mainLibrary = null)
    {
        var categories = parts.Select(renderer => new SpriteLibraryCategory(renderer.sprite.name,
            new[] { new SpriteLibraryLabel(DefaultLabel, renderer.sprite) }));
        string path = SpriteLibrarySourceAssetFactory.Create(outputPath, categories, mainLibrary);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(path)
            ?? throw new InvalidOperationException("Unity no pudo importar la Sprite Library.");
    }

    internal static SpriteLibraryAsset CreateVariant(string psbPath, string outputPath)
    {
        if (AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(BaseLibraryPath) == null)
            throw new InvalidOperationException("Falta Player_Base.spriteLib.");

        var source = LoadModel(ModelPath);
        var candidate = LoadModel(psbPath);
        if (candidate.GetComponentsInChildren<SpriteSkin>(true).Length == 0)
        {
            CopyRigToMatchingLayers(psbPath);
            candidate = LoadModel(psbPath);
        }

        var candidateParts = ReadParts(candidate).ToLookup(renderer => renderer.sprite.name, StringComparer.Ordinal);
        var compatibleParts = new List<SpriteRenderer>();
        var errors = new List<string>();
        foreach (var reference in ReadParts(source))
        {
            string partName = reference.sprite.name;
            var matches = candidateParts[partName].ToArray();
            if (matches.Length != 1)
            {
                errors.Add(partName + (matches.Length == 0 ? " — falta la capa." : " — hay más de una capa con ese nombre."));
                continue;
            }

            var replacement = matches[0];
            if (!IsCompatiblePart(replacement, candidate.transform, source.transform, reference.sprite.pixelsPerUnit))
            {
                errors.Add(partName + " — revisa el esqueleto, la malla, los pesos y los píxeles por unidad.");
                continue;
            }

            compatibleParts.Add(replacement);
        }

        if (errors.Count != 0)
            throw new InvalidOperationException("El PSB debe compartir el rig y la escala de Player. Corrige estas piezas en el Sprite Editor y vuelve a intentarlo:\n\n" + string.Join("\n", errors));

        return CreateLibrary(outputPath, compatibleParts, BaseLibraryPath);
    }

    private static void CopyRigToMatchingLayers(string psbPath)
    {
        var source = (ISpriteEditorDataProvider)AssetImporter.GetAtPath(ModelPath);
        var target = AssetImporter.GetAtPath(psbPath) as ISpriteEditorDataProvider;
        source.InitSpriteEditorDataProvider();
        target?.InitSpriteEditorDataProvider();
        var sourceProvider = source.GetDataProvider<ICharacterDataProvider>();
        var targetProvider = target?.GetDataProvider<ICharacterDataProvider>();
        if (targetProvider == null || !Mathf.Approximately(target.pixelsPerUnit, source.pixelsPerUnit))
            throw new InvalidOperationException("Activa Character Rig > Use as Rig y usa los mismos Pixels Per Unit de Player.");

        var reference = sourceProvider.GetCharacterData();
        var destination = targetProvider.GetCharacterData();
        var sourceRects = source.GetSpriteRects();
        var targetRects = target.GetSpriteRects().ToLookup(rect => rect.name, StringComparer.Ordinal);
        var sourceParts = reference.parts.ToDictionary(part => part.spriteId);
        var targetParts = destination.parts.ToDictionary(part => part.spriteId);
        var sourceBones = source.GetDataProvider<ISpriteBoneDataProvider>();
        var targetBones = target.GetDataProvider<ISpriteBoneDataProvider>();
        var sourceMeshes = source.GetDataProvider<ISpriteMeshDataProvider>();
        var targetMeshes = target.GetDataProvider<ISpriteMeshDataProvider>();
        if (destination.bones?.Length > 0 || target.GetDataProvider<IMainSkeletonDataProvider>() != null ||
            destination.parts.Any(part => part.bones?.Length > 0) ||
            target.GetSpriteRects().Any(rect => targetBones.GetBones(rect.spriteID).Count > 0 || targetMeshes.GetVertices(rect.spriteID).Length > 0))
            throw new InvalidOperationException("Este PSB ya contiene datos de rig o malla. Termina de asignar los huesos y pesos en el Skinning Editor.");

        var mapping = new List<(GUID sourceId, GUID targetId)>();
        foreach (var rect in sourceRects)
        {
            var matches = targetRects[rect.name].ToArray();
            if (matches.Length != 1 ||
                !sourceParts.TryGetValue(rect.spriteID.ToString(), out var originalPart) ||
                !targetParts.TryGetValue(matches[0].spriteID.ToString(), out var targetPart) ||
                originalPart.spritePosition != targetPart.spritePosition ||
                rect.pivot != matches[0].pivot || rect.alignment != matches[0].alignment ||
                destination.dimension != reference.dimension)
                throw new InvalidOperationException("La copia automática requiere el lienzo y las capas de la plantilla. Revisa '" +
                    rect.name + "' o prepara el PSB con Player_Skeleton en el Skinning Editor.");

            targetPart.bones = originalPart.bones.ToArray();
            targetParts[targetPart.spriteId] = targetPart;
            mapping.Add((rect.spriteID, matches[0].spriteID));
        }

        foreach (var pair in mapping)
        {
            targetBones.SetBones(pair.targetId, sourceBones.GetBones(pair.sourceId));
            targetMeshes.SetVertices(pair.targetId, sourceMeshes.GetVertices(pair.sourceId));
            targetMeshes.SetIndices(pair.targetId, sourceMeshes.GetIndices(pair.sourceId).ToArray());
            targetMeshes.SetEdges(pair.targetId, sourceMeshes.GetEdges(pair.sourceId).ToArray());
        }
        destination.bones = reference.bones.ToArray();
        destination.pivot = reference.pivot;
        destination.parts = destination.parts.Select(part => targetParts[part.spriteId]).ToArray();
        targetProvider.SetCharacterData(destination);
        target.Apply();
        AssetDatabase.ImportAsset(psbPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    }

    private static bool IsCompatiblePart(SpriteRenderer replacement, Transform candidateRoot, Transform sourceRoot, float pixelsPerUnit)
    {
        var sprite = replacement.sprite;
        var skin = replacement.GetComponent<SpriteSkin>();
        if (!Mathf.Approximately(sprite.pixelsPerUnit, pixelsPerUnit) || skin == null ||
            sprite.GetBindPoses().Length == 0 || skin.boneTransforms.Length != sprite.GetBones().Length ||
            !sprite.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight))
            return false;

        foreach (var bone in skin.boneTransforms)
        {
            if (bone == null)
                return false;

            string path = AnimationUtility.CalculateTransformPath(bone, candidateRoot);
            var reference = sourceRoot.Find(path);
            if (reference == null || Vector3.Distance(bone.localPosition, reference.localPosition) > .01f ||
                Quaternion.Angle(bone.localRotation, reference.localRotation) > .5f)
                return false;
        }
        return true;
    }

    internal static void Configure(Animator animator)
    {
        var referenceModel = LoadModel(ModelPath);
        var library = animator.GetComponent<SpriteLibrary>();
        var asset = library != null ? library.spriteLibraryAsset : null;
        if (asset == null)
            asset = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(BaseLibraryPath);
        if (asset == null)
            throw new InvalidOperationException("Falta Player_Base.spriteLib.");

        var parts = new List<(SpriteRenderer renderer, SpriteSkin skin, string category)>();
        foreach (var reference in ReadParts(referenceModel))
        {
            string path = AnimationUtility.CalculateTransformPath(reference.transform, referenceModel.transform);
            var part = animator.transform.Find(path);
            var renderer = part != null ? part.GetComponent<SpriteRenderer>() : null;
            var skin = part != null ? part.GetComponent<SpriteSkin>() : null;
            string category = reference.sprite.name;
            if (renderer == null || skin == null || asset.GetSprite(category, DefaultLabel) == null)
                throw new InvalidOperationException("El modelo o la biblioteca activa no contiene la pieza " + category + ".");

            parts.Add((renderer, skin, category));
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configure Player Sprite Swap");
        if (library == null)
            library = Undo.AddComponent<SpriteLibrary>(animator.gameObject);
        Undo.RecordObject(library, "Set Player Sprite Library");
        library.spriteLibraryAsset = asset;
        PrefabUtility.RecordPrefabInstancePropertyModifications(library);

        foreach (var part in parts)
        {
            Undo.RecordObjects(new UnityEngine.Object[] { part.skin, part.renderer }, "Configure Player Sprite Part");
            part.skin.autoRebind = true;
            var resolver = part.renderer.GetComponent<SpriteResolver>();
            if (resolver == null)
                resolver = Undo.AddComponent<SpriteResolver>(part.renderer.gameObject);
            Undo.RecordObject(resolver, "Set Player Sprite Category");
            resolver.SetCategoryAndLabel(part.category, DefaultLabel);
            PrefabUtility.RecordPrefabInstancePropertyModifications(resolver);
            PrefabUtility.RecordPrefabInstancePropertyModifications(part.skin);
            PrefabUtility.RecordPrefabInstancePropertyModifications(part.renderer);
        }
        Undo.CollapseUndoOperations(group);
    }
}
