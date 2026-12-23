using Assets.Scripts;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleResolver : MonoBehaviour
{
    [SerializeField] private List<RunElement> sourceElements;

    internal void Generate(System.Random random)
    {
        if (sourceElements == null) return;

        RunElement selected = null;
        int eligible = 0;
        foreach (var element in sourceElements)
        {
            if (element != null && random.Next(++eligible) == 0)
                selected = element;
        }

        if (selected != null)
            Instantiate(selected, transform, false);
    }
}
