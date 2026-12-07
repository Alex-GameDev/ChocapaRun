using Assets.Scripts;
using System;
using System.Collections.Generic;
using UnityEngine;


public class ItemPoolManager : MonoBehaviour
{
    private readonly Dictionary<string, ItemPool<RunElement>> pools = new Dictionary<string, ItemPool<RunElement>>();

    public RunElement GetItem(RunElement prefab)
    {
        var tag = prefab.tag;
        var pool = GetOrCreatePool(tag);
        var item = pool.PopItem() ?? InstantiateItem(prefab);
        item.gameObject.SetActive(true);
        return item;
    }

    public void ReleaseItem(RunElement runElement)
    {
        var tag = runElement.tag;
        var pool = GetOrCreatePool(tag);
        runElement.gameObject.SetActive(false);
        pool.PushItem(runElement);
    }

    private ItemPool<RunElement> GetOrCreatePool(string tag)
    {
        if (!pools.TryGetValue(tag, out var pool))
        {
            pool = new ItemPool<RunElement>();
            pools.Add(tag, pool);
        }
        return pool;
    }

    private RunElement InstantiateItem(RunElement prefab)
    {
        var item = Instantiate(prefab, transform, false);
        return item;
    }
}

public class ItemPool<T>
{
    public Queue<T> itemQueue = new Queue<T>();

    public T PopItem()
    {
        return itemQueue.Count > 0 ? itemQueue.Dequeue() : default;
    }

    public void PushItem(T item)
    {
        itemQueue.Enqueue(item);
    }
}


//public sealed class ObstaclePool : IDisposable
//{
//    private sealed class Instance
//    {
//        private readonly (Transform transform, Vector3 position, Quaternion rotation, Vector3 scale)[] restPose;
//        private readonly Rigidbody2D[] bodies;

//        public Transform Root { get; }

//        public Instance(Transform root)
//        {
//            Root = root;
//            Transform[] hierarchy = root.GetComponentsInChildren<Transform>(true);
//            restPose = new (Transform, Vector3, Quaternion, Vector3)[hierarchy.Length];
//            for (int i = 0; i < hierarchy.Length; i++)
//            {
//                Transform part = hierarchy[i];
//                restPose[i] = (part, part.localPosition, part.localRotation, part.localScale);
//            }

//            bodies = root.GetComponentsInChildren<Rigidbody2D>(true);
//        }

//        public void ResetPose()
//        {
//            foreach (var (part, position, rotation, scale) in restPose)
//            {
//                part.SetLocalPositionAndRotation(position, rotation);
//                part.localScale = scale;
//            }

//            foreach (Rigidbody2D body in bodies)
//            {
//                body.linearVelocity = Vector2.zero;
//                body.angularVelocity = 0f;
//            }
//        }
//    }

//    private readonly Transform owner;
//    private readonly Transform inactiveRoot;
//    private readonly Dictionary<Transform, Stack<Instance>> available = new();
//    private readonly List<(Transform prefab, Instance instance, Lane lane)> active = new();

//    public ObstaclePool(Transform owner)
//    {
//        this.owner = owner;
//        inactiveRoot = new GameObject("Inactive Obstacles").transform;
//        inactiveRoot.SetParent(owner, false);
//        inactiveRoot.gameObject.SetActive(false);
//    }

//    public void Spawn(Transform prefab, Lane lane)
//    {
//        if (!available.TryGetValue(prefab, out Stack<Instance> instances))
//        {
//            instances = new Stack<Instance>();
//            available.Add(prefab, instances);
//        }

//        Instance instance = null;
//        while (instances.Count > 0 && (instance == null || instance.Root == null))
//            instance = instances.Pop();

//        if (instance == null || instance.Root == null)
//            instance = new Instance(UnityEngine.Object.Instantiate(prefab, inactiveRoot));

//        Transform obstacle = instance.Root;
//        obstacle.gameObject.SetActive(false);
//        obstacle.SetParent(owner, false);
//        instance.ResetPose();
//        obstacle.position = lane.SpawnPosition;
//        lane.AddElement(obstacle);
//        active.Add((prefab, instance, lane));
//        obstacle.gameObject.SetActive(true);
//    }

//    public void RecyclePassed(float distanceBehindPlayer)
//    {
//        for (int i = active.Count - 1; i >= 0; i--)
//        {
//            var (_, instance, lane) = active[i];
//            Transform obstacle = instance.Root;
//            if (obstacle == null || lane == null || !obstacle.gameObject.activeSelf ||
//                obstacle.position.x <= lane.PlayerPosition.x - distanceBehindPlayer)
//            {
//                ReleaseAt(i);
//            }
//        }
//    }

//    public void ReleaseAll()
//    {
//        for (int i = active.Count - 1; i >= 0; i--)
//            ReleaseAt(i);
//    }

//    private void ReleaseAt(int index)
//    {
//        var (prefab, instance, lane) = active[index];
//        active.RemoveAt(index);

//        Transform obstacle = instance.Root;
//        if (lane != null)
//            lane.RemoveElement(obstacle);
//        if (obstacle == null)
//            return;

//        obstacle.gameObject.SetActive(false);
//        obstacle.SetParent(inactiveRoot, false);
//        available[prefab].Push(instance);
//    }

//    public void Dispose()
//    {
//        ReleaseAll();
//        if (inactiveRoot != null)
//            UnityEngine.Object.Destroy(inactiveRoot.gameObject);
//        available.Clear();
//    }
//}
