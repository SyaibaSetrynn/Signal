using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace DialogueSystem
{
    /// <summary>
    /// 管理对话收集系统
    /// </summary>
    public class CollectionManager : MonoBehaviour
    {
        public static CollectionManager Instance { get; private set; }
        
        [Header("收集设置")]
        [SerializeField] private Transform collectionContentParent;
        [SerializeField] private GameObject collectionTextPrefab;
        [SerializeField] private Button collectButton;
        
        [Header("已收集的对话（只读）")]
        [SerializeField] private List<string> collectedUniqueIDs = new List<string>();
        
        private DialogueUI currentSelectedDialogue;
        private Dictionary<string, CollectionUI> collectionDict = new Dictionary<string, CollectionUI>();
        
        private void Awake()
        {
            // 设置单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogWarning("场景中存在多个CollectionManager，已销毁多余的实例");
                Destroy(gameObject);
                return;
            }
            
            // 立即设置按钮初始状态为禁用
            if (collectButton != null)
            {
                collectButton.interactable = false;
            }
        }
        
        private void Start()
        {
            // 绑定收集按钮
            if (collectButton != null)
            {
                collectButton.onClick.AddListener(OnCollectButtonClicked);
            }
            
            // 再次确保按钮状态正确
            UpdateCollectButtonState();
        }
        
        /// <summary>
        /// 设置当前选中的对话
        /// </summary>
        public void SetSelectedDialogue(DialogueUI dialogue)
        {
            // 取消之前选中的对话
            if (currentSelectedDialogue != null && currentSelectedDialogue != dialogue)
            {
                currentSelectedDialogue.SetSelected(false);
            }
            
            currentSelectedDialogue = dialogue;
            UpdateCollectButtonState();
        }
        
        /// <summary>
        /// 收集按钮点击事件
        /// </summary>
        private void OnCollectButtonClicked()
        {
            Debug.Log("CollectionManager: Collect按钮被点击");
            
            if (currentSelectedDialogue == null)
            {
                Debug.LogWarning("CollectionManager: 没有选中任何对话！");
                return;
            }
            
            Debug.Log($"CollectionManager: 准备收集对话 [{currentSelectedDialogue.GetUniqueID()}]");
            CollectDialogue(currentSelectedDialogue);
        }
        
        /// <summary>
        /// 收集一条对话
        /// </summary>
        public void CollectDialogue(DialogueUI dialogueUI)
        {
            if (dialogueUI == null) return;
            
            string uniqueID = dialogueUI.GetUniqueID();
            
            // 检查是否已经收集过
            if (collectionDict.ContainsKey(uniqueID))
            {
                Debug.Log($"对话 {uniqueID} 已经被收集过了");
                return;
            }
            
            // 检查必要组件
            if (collectionContentParent == null)
            {
                Debug.LogError("未设置Collection Content Parent！");
                return;
            }
            
            if (collectionTextPrefab == null)
            {
                Debug.LogError("未设置Collection Text Prefab！");
                return;
            }
            
            // 创建收集的UI
            GameObject collectionObj = Instantiate(collectionTextPrefab, collectionContentParent);
            CollectionUI collectionUI = collectionObj.GetComponent<CollectionUI>();
            
            if (collectionUI != null)
            {
                string text = dialogueUI.GetText();
                string dialogueID = dialogueUI.GetDialogueID();
                int lineIndex = dialogueUI.GetLineIndex();
                
                Debug.Log($"CollectionManager: 获取的文本='{text}', ID={dialogueID}, Index={lineIndex}");
                
                // 设置收集的对话信息
                collectionUI.SetCollection(text, dialogueID, lineIndex);
                
                // 添加到字典
                collectionDict.Add(uniqueID, collectionUI);
                collectedUniqueIDs.Add(uniqueID);
                
                Debug.Log($"CollectionManager: ✓ 收集成功: {uniqueID} - {text}");
                
                // 自动通知InsertionManager添加到可插入列表
                if (DialogueInsertionManager.Instance != null)
                {
                    DialogueInsertionManager.Instance.AddCollectedDialogue(collectionUI);
                }
            }
            else
            {
                Debug.LogError("Collection Prefab 上没有 CollectionUI 组件！");
                Destroy(collectionObj);
            }
            
            // 取消选中
            dialogueUI.SetSelected(false);
            currentSelectedDialogue = null;
            UpdateCollectButtonState();
        }
        
        /// <summary>
        /// 更新收集按钮的可用状态
        /// </summary>
        private void UpdateCollectButtonState()
        {
            if (collectButton != null)
            {
                collectButton.interactable = (currentSelectedDialogue != null);
            }
        }
        
        /// <summary>
        /// 检查某条对话是否已被收集
        /// </summary>
        public bool IsCollected(string uniqueID)
        {
            return collectionDict.ContainsKey(uniqueID);
        }
        
        /// <summary>
        /// 获取收集的对话UI
        /// </summary>
        public CollectionUI GetCollectedDialogue(string uniqueID)
        {
            if (collectionDict.ContainsKey(uniqueID))
            {
                return collectionDict[uniqueID];
            }
            return null;
        }
        
        /// <summary>
        /// 获取所有已收集的对话ID
        /// </summary>
        public List<string> GetAllCollectedIDs()
        {
            return new List<string>(collectedUniqueIDs);
        }
        
        /// <summary>
        /// 清除所有收集
        /// </summary>
        public void ClearAllCollections()
        {
            foreach (var kvp in collectionDict)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value.gameObject);
                }
            }
            
            collectionDict.Clear();
            collectedUniqueIDs.Clear();
            Debug.Log("清除了所有收集");
        }
    }
}

