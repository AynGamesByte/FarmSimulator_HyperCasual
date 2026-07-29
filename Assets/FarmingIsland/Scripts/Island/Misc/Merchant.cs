using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class Merchant : MonoBehaviour
    {
        [SerializeField] private Vector3 displayOffset = new Vector3(0f, 4f, 0f);

        public Vector3 DisplayOffset => displayOffset;
        public List<ItemData> Items => stall.AcceptedItems;

        private Stall stall;

        void Awake()
        {
            stall = GetComponentInParent<Stall>();
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            var displayPos = transform.position + displayOffset;
            Gizmos.DrawWireCube(displayPos, new Vector3(4f, 1.5f, 0.1f));
        }
#endif
    }
}
