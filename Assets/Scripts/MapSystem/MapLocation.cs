using UnityEngine;

namespace MapSystem
{
    /// <summary>
    /// 地图上的一个地点
    /// </summary>
    public class MapLocation : MonoBehaviour
    {
        [Header("地点信息")]
        [SerializeField] private string locationName;
        [SerializeField] private RectTransform locationTransform;
        
        private void Awake()
        {
            if (locationTransform == null)
            {
                locationTransform = GetComponent<RectTransform>();
            }
        }
        
        // Getters
        public string LocationName => locationName;
        public RectTransform LocationTransform => locationTransform;
        public Vector2 GetPosition() => locationTransform.anchoredPosition;
    }
}

