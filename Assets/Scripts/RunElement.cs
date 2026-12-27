using UnityEngine;

namespace Assets.Scripts
{
    public enum RunElementKind
    {
        Obstacle,
        Coin,
        Heart,
        Mojito,
        SteeringWheel
    }

    public class RunElement: MonoBehaviour
    {
        [SerializeField] string item_tag;
        [SerializeField] private RunElementKind kind;
        [SerializeField, Min(0)] private int scorePenalty;

        public string ItemTag => item_tag;
        public RunElementKind Kind => kind;
        internal int ScorePenalty => scorePenalty;
    }
}
