using UnityEngine;

namespace Assets.Scripts
{
    public class RunElement: MonoBehaviour
    {
        [SerializeField] string item_tag;
        public string ItemTag => item_tag;
    }
}
