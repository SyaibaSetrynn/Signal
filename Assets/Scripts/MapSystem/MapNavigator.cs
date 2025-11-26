using System;
using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

namespace MapSystem
{
    /// <summary>
    /// 地图导航控制器 - 控制地图移动到指定地点
    /// </summary>
    public class MapNavigator : MonoBehaviour
    {
        public static MapNavigator Instance { get; private set; }
        
        [Header("地图组件")]
        [SerializeField] private RectTransform mapBG;           // 地图背景（视口）
        [SerializeField] private RectTransform mapContent;      // 地图内容（可移动）
        
        [Header("移动设置")]
        [SerializeField] private float moveDuration = 0.5f;     // 移动动画时长
        [SerializeField] private Ease moveEase = Ease.OutQuad;  // 缓动类型
        
        [Header("地点列表")]
        [SerializeField] private List<MapLocation> locations = new List<MapLocation>();
        
        private MapLocation currentLocation;
        private Tweener currentTween;
        
        private void Awake()
        {
            // 设置单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogWarning("场景中存在多个MapNavigator，已销毁多余的实例");
                Destroy(gameObject);
                return;
            }
            
            // 自动查找组件
            if (mapContent == null)
            {
                Transform contentTransform = transform.Find("MapContent");
                if (contentTransform != null)
                {
                    mapContent = contentTransform.GetComponent<RectTransform>();
                }
            }
        }
        
        private void Start()
        {
            // 自动收集所有MapLocation
            if (locations.Count == 0 && mapContent != null)
            {
                MapLocation[] foundLocations = mapContent.GetComponentsInChildren<MapLocation>();
                locations.AddRange(foundLocations);
                Debug.Log($"MapNavigator: 自动找到 {locations.Count} 个地点");
            }
            
            FocusOnLocation("South");
        }

        private void Update()
        {
            // 测试：按数字键切换到不同地点
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                FocusOnLocation("Center");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                FocusOnLocation("Refuge");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                FocusOnLocation("East");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                FocusOnLocation("West");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha5))
            {
                FocusOnLocation("South");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha0))
            {
                ResetPosition();
            }
        }

        /// <summary>
        /// 聚焦到指定地点（让地点显示在MapBG中心）
        /// </summary>
        public void FocusOnLocation(MapLocation location)
        {
            if (location == null || mapContent == null || mapBG == null)
            {
                Debug.LogWarning("MapNavigator: 缺少必要组件");
                return;
            }
            
            // 记录当前地点
            currentLocation = location;
            
            // 计算目标位置
            Vector2 targetPosition = CalculateTargetPosition(location);
            
            // 停止当前动画
            if (currentTween != null && currentTween.IsActive())
            {
                currentTween.Kill();
            }
            
            // 使用DOTween移动到目标位置
            currentTween = mapContent.DOAnchorPos(targetPosition, moveDuration)
                .SetEase(moveEase)
                .OnComplete(() => {
                    Debug.Log($"MapNavigator: 已移动到 {location.LocationName}");
                });
            
            Debug.Log($"MapNavigator: 正在移动到 {location.LocationName}，目标位置={targetPosition}");
        }
        
        /// <summary>
        /// 通过地点名称聚焦
        /// </summary>
        public void FocusOnLocation(string locationName)
        {
            MapLocation location = locations.Find(loc => loc.LocationName == locationName);
            if (location != null)
            {
                FocusOnLocation(location);
            }
            else
            {
                Debug.LogWarning($"MapNavigator: 找不到地点 '{locationName}'");
            }
        }
        
        /// <summary>
        /// 计算将地点移动到MapBG中心所需的MapContent位置
        /// </summary>
        private Vector2 CalculateTargetPosition(MapLocation location)
        {
            // 获取地点在MapContent中的局部位置
            Vector2 locationLocalPos = location.GetPosition();
            
            // MapBG的中心点（相对于自己的锚点，通常是(0,0)）
            Vector2 bgCenter = Vector2.zero;
            
            // 计算需要移动的偏移量
            // 要让location显示在BG中心，MapContent需要向相反方向移动
            Vector2 offset = -locationLocalPos;
            
            // MapContent当前位置 + 偏移量 = 目标位置
            Vector2 targetPos = mapContent.anchoredPosition + offset + locationLocalPos;
            
            // 简化计算：直接让地点的负坐标作为MapContent的目标位置
            return -locationLocalPos;
        }
        
        /// <summary>
        /// 重置到初始位置
        /// </summary>
        public void ResetPosition()
        {
            if (currentTween != null && currentTween.IsActive())
            {
                currentTween.Kill();
            }
            
            currentLocation = null;
            currentTween = mapContent.DOAnchorPos(Vector2.zero, moveDuration).SetEase(moveEase);
        }
        
        /// <summary>
        /// 立即移动（无动画）
        /// </summary>
        public void FocusOnLocationImmediate(MapLocation location)
        {
            if (location == null || mapContent == null) return;
            
            if (currentTween != null && currentTween.IsActive())
            {
                currentTween.Kill();
            }
            
            currentLocation = location;
            
            Vector2 targetPosition = CalculateTargetPosition(location);
            mapContent.anchoredPosition = targetPosition;
        }
        
        // Getters
        public MapLocation CurrentLocation => currentLocation;
        public List<MapLocation> GetAllLocations() => new List<MapLocation>(locations);
    }
}

