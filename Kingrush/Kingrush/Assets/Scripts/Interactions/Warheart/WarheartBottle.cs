using UnityEngine;

namespace WarheartKingdomDemo
{
    public class WarheartBottle : MonoBehaviour
    {
        [SerializeField] private Transform liquid;
        private float storedSeconds;
        private Vector3 fullSize, fullPosition;
        private float bottom;

        public float StoredSeconds => storedSeconds;
        public float Fill => storedSeconds / 5f;
        public bool Full => storedSeconds >= 5f;

        void Awake()
        {
            fullSize = liquid.localScale;
            fullPosition = liquid.localPosition;
            // Unity's cylinder has a height of two before scaling.
            bottom = fullPosition.y - fullSize.y;
            ShowLiquid();
        }

        public void AddEnergy(float seconds)
        {
            storedSeconds = Mathf.Clamp(storedSeconds + Mathf.Max(0, seconds), 0, 5);
            ShowLiquid();
        }

        void ShowLiquid()
        {
            liquid.gameObject.SetActive(storedSeconds > 0);
            liquid.localScale = new Vector3(fullSize.x, fullSize.y * Fill, fullSize.z);
            liquid.localPosition = new Vector3(fullPosition.x, bottom + fullSize.y * Fill, fullPosition.z);
        }
    }
}
