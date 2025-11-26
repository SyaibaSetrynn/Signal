using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using RadioSystem;

namespace DialogueSystem
{
    /// <summary>
    /// 管理dialogue插入系统
    /// </summary>
    public class DialogueInsertionManager : MonoBehaviour
    {
        public static DialogueInsertionManager Instance { get; private set; }
        
        [Header("UI References")]
        [SerializeField] private Transform insertableContentParent; // 可插入dialogue列表的父对象
        [SerializeField] private GameObject insertableDialoguePrefab; // 可插入dialogue的Prefab
        
        [Header("Data")]
        [SerializeField] private string triggerResourcePath = "DialogueTriggers"; // 触发条件文件夹路径
        
        [Header("已加载的触发条件（只读）")]
        [SerializeField] private List<ConditionalDialogueTrigger> loadedTriggers = new List<ConditionalDialogueTrigger>();
        
        [Header("Runtime Info")]
        [SerializeField] private List<string> availableDialogueIDs = new List<string>(); // 可用的dialogue ID列表
        
        // 运行时数据
        private Dictionary<string, InsertableDialogueUI> insertableDialogueDict = new Dictionary<string, InsertableDialogueUI>();
        private Dictionary<string, ChannelInsertionData> channelInsertionData = new Dictionary<string, ChannelInsertionData>(); // 每个电台的插入数据
        private List<TriggerCondition> allTriggerConditions = new List<TriggerCondition>(); // 所有触发条件的合集
        
        private void Awake()
        {
            // 单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogWarning("场景中存在多个DialogueInsertionManager，已销毁多余的实例");
                Destroy(gameObject);
                return;
            }
            
            // 加载所有触发条件配置
            LoadTriggerConditions();
        }
        
        /// <summary>
        /// 从Resources文件夹加载所有触发条件配置
        /// </summary>
        private void LoadTriggerConditions()
        {
            allTriggerConditions.Clear();
            loadedTriggers.Clear();
            
            ConditionalDialogueTrigger[] triggers = Resources.LoadAll<ConditionalDialogueTrigger>(triggerResourcePath);
            
            Debug.Log($"从 Resources/{triggerResourcePath} 加载了 {triggers.Length} 个触发条件配置");
            
            foreach (var trigger in triggers)
            {
                if (trigger != null)
                {
                    loadedTriggers.Add(trigger);
                    allTriggerConditions.AddRange(trigger.triggerConditions);
                }
            }
            
            Debug.Log($"DialogueInsertionManager: 共加载 {allTriggerConditions.Count} 个触发条件");
        }
        
        /// <summary>
        /// 添加已收集的dialogue到可插入列表（由CollectionManager调用）
        /// </summary>
        public void AddCollectedDialogue(CollectionUI collectionUI)
        {
            if (collectionUI == null) return;
            
            string uniqueID = collectionUI.GetUniqueID();
            
            // 检查是否已存在
            if (insertableDialogueDict.ContainsKey(uniqueID))
            {
                Debug.Log($"DialogueInsertionManager: Dialogue {uniqueID} 已存在于可插入列表");
                return;
            }
            
            // 添加到可用列表
            availableDialogueIDs.Add(uniqueID);
            
            // 创建UI
            CreateInsertableDialogueUI(collectionUI);
            
            Debug.Log($"DialogueInsertionManager: ✓ 添加可插入dialogue: {uniqueID}");
        }
        
        /// <summary>
        /// 刷新可用dialogue列表（重新加载所有已收集的dialogue）
        /// </summary>
        public void RefreshAvailableDialogues()
        {
            if (CollectionManager.Instance == null)
            {
                Debug.LogWarning("CollectionManager不存在，无法刷新可用dialogue");
                return;
            }
            
            // 清空现有列表
            foreach (var kvp in insertableDialogueDict)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value.gameObject);
                }
            }
            insertableDialogueDict.Clear();
            availableDialogueIDs.Clear();
            
            // 获取所有已收集的dialogue
            List<string> collectedIDs = CollectionManager.Instance.GetAllCollectedIDs();
            
            foreach (string uniqueID in collectedIDs)
            {
                // 添加到可用列表
                availableDialogueIDs.Add(uniqueID);
                
                // 创建UI
                CollectionUI collectionUI = CollectionManager.Instance.GetCollectedDialogue(uniqueID);
                if (collectionUI != null)
                {
                    CreateInsertableDialogueUI(collectionUI);
                }
            }
            
            Debug.Log($"DialogueInsertionManager: 刷新了 {availableDialogueIDs.Count} 个可用dialogue");
        }
        
        /// <summary>
        /// 创建可插入dialogue的UI
        /// </summary>
        private void CreateInsertableDialogueUI(CollectionUI collectionUI)
        {
            if (insertableDialoguePrefab == null || insertableContentParent == null)
            {
                Debug.LogError("未设置Insertable Dialogue Prefab或Content Parent");
                return;
            }
            
            GameObject obj = Instantiate(insertableDialoguePrefab, insertableContentParent);
            InsertableDialogueUI insertableUI = obj.GetComponent<InsertableDialogueUI>();
            
            if (insertableUI != null)
            {
                string text = collectionUI.GetText();
                string dialogueID = collectionUI.GetDialogueID();
                int lineIndex = collectionUI.GetLineIndex();
                
                insertableUI.SetDialogue(text, dialogueID, lineIndex);
                insertableUI.onInsertClicked.AddListener(OnDialogueInsertClicked);
                
                insertableDialogueDict.Add(insertableUI.GetUniqueID(), insertableUI);
                
                // 检查是否已被插入到当前电台
                string currentChannel = GetCurrentChannelName();
                if (!string.IsNullOrEmpty(currentChannel) && IsDialogueInsertedToChannel(currentChannel, insertableUI.GetUniqueID()))
                {
                    insertableUI.SetInserted(true);
                }
            }
        }
        
        /// <summary>
        /// 当dialogue的插入按钮被点击时
        /// </summary>
        private void OnDialogueInsertClicked(InsertableDialogueUI dialogueUI)
        {
            string currentChannel = GetCurrentChannelName();
            if (string.IsNullOrEmpty(currentChannel))
            {
                Debug.LogWarning("当前没有调到任何电台，无法插入dialogue");
                return;
            }
            
            // 插入dialogue到当前电台
            InsertDialogueToChannel(currentChannel, dialogueUI.GetUniqueID());
            
            // 标记为已插入
            dialogueUI.SetInserted(true);
        }
        
        /// <summary>
        /// 插入dialogue到指定电台（允许重复插入）
        /// </summary>
        public void InsertDialogueToChannel(string channelName, string dialogueID)
        {
            // 初始化电台的插入数据
            if (!channelInsertionData.ContainsKey(channelName))
            {
                channelInsertionData[channelName] = new ChannelInsertionData(channelName);
            }
            
            ChannelInsertionData data = channelInsertionData[channelName];
            
            // 记录首次插入（用于触发条件检测）
            bool isFirstInsertion = !data.HasDialogue(dialogueID);
            
            // 插入dialogue（允许重复）
            data.AddInsertedDialogue(dialogueID);
            Debug.Log($"✓ 成功插入dialogue {dialogueID} 到电台 {channelName} (总计: {data.GetInsertedCount()})");
            
            // 在DialogueManager中显示这句dialogue
            AddDialogueToChannel(channelName, dialogueID);
            
            // 只在首次插入时检查触发条件
            if (isFirstInsertion)
            {
                CheckAndTriggerDialogues(channelName, dialogueID);
            }
        }
        
        /// <summary>
        /// 检查并触发符合条件的Dialogue
        /// </summary>
        private void CheckAndTriggerDialogues(string channelName, string dialogueUniqueID)
        {
            List<string> triggeredDialogueIDs = new List<string>();
            
            // 遍历所有触发条件
            foreach (var condition in allTriggerConditions)
            {
                // 检查条件是否匹配
                if (condition.channelName == channelName && 
                    condition.triggerDialogueUniqueID == dialogueUniqueID)
                {
                    if (!string.IsNullOrEmpty(condition.triggeredDialogueID))
                    {
                        triggeredDialogueIDs.Add(condition.triggeredDialogueID);
                    }
                }
            }
            
            // 触发所有匹配的Dialogue
            if (triggeredDialogueIDs.Count > 0)
            {
                Debug.Log($"✓ 在电台 [{channelName}] 触发了 {triggeredDialogueIDs.Count} 个Dialogue:");
                foreach (string triggeredID in triggeredDialogueIDs)
                {
                    Debug.Log($"  - 触发播放 Dialogue: {triggeredID}");
                    TriggerDialogue(channelName, triggeredID);
                }
            }
        }
        
        /// <summary>
        /// 触发播放一个完整的Dialogue
        /// </summary>
        private void TriggerDialogue(string channelName, string dialogueID)
        {
            if (DialogueManager.Instance == null)
            {
                Debug.LogError("DialogueManager.Instance 不存在，无法触发Dialogue");
                return;
            }
            
            // 播放整个Dialogue
            DialogueManager.Instance.PlayDialogue(dialogueID, channelName);
            Debug.Log($"[Trigger] 在电台 [{channelName}] 播放Dialogue: {dialogueID}");
        }
        
        /// <summary>
        /// 在DialogueManager中添加dialogue到指定频道
        /// </summary>
        private void AddDialogueToChannel(string channelName, string dialogueUniqueID)
        {
            if (DialogueManager.Instance == null)
            {
                Debug.LogError("DialogueManager.Instance 不存在，无法添加dialogue");
                return;
            }
            
            // 解析uniqueID获取dialogueID和lineIndex
            string[] parts = dialogueUniqueID.Split('_');
            if (parts.Length == 2)
            {
                string dialogueID = parts[0];
                if (int.TryParse(parts[1], out int lineIndex))
                {
                    // 调用DialogueManager添加这条dialogue
                    DialogueManager.Instance.AddSingleDialogueLine(channelName, dialogueID, lineIndex);
                }
                else
                {
                    Debug.LogError($"AddDialogueToChannel: 无法解析lineIndex '{parts[1]}'");
                }
            }
            else
            {
                Debug.LogError($"AddDialogueToChannel: 错误的dialogue uniqueID格式: {dialogueUniqueID}，应该是 dialogueID_lineIndex");
            }
        }
        
        /// <summary>
        /// 获取当前电台名称
        /// </summary>
        private string GetCurrentChannelName()
        {
            if (RadioController.Instance != null && RadioController.Instance.CurrentChannel != null)
            {
                return RadioController.Instance.CurrentChannel.channelName;
            }
            return null;
        }
        
        /// <summary>
        /// 检查dialogue是否已插入到指定电台
        /// </summary>
        public bool IsDialogueInsertedToChannel(string channelName, string dialogueID)
        {
            if (channelInsertionData.ContainsKey(channelName))
            {
                return channelInsertionData[channelName].HasDialogue(dialogueID);
            }
            return false;
        }
        
        /// <summary>
        /// 获取电台已插入的所有dialogue
        /// </summary>
        public List<string> GetChannelInsertedDialogues(string channelName)
        {
            if (channelInsertionData.ContainsKey(channelName))
            {
                return new List<string>(channelInsertionData[channelName].insertedDialogueIDs);
            }
            return new List<string>();
        }
        
        /// <summary>
        /// 获取电台的插入数据
        /// </summary>
        public ChannelInsertionData GetChannelInsertionData(string channelName)
        {
            if (channelInsertionData.ContainsKey(channelName))
            {
                return channelInsertionData[channelName];
            }
            return null;
        }
        
        /// <summary>
        /// 清空指定电台的所有插入dialogue
        /// </summary>
        public void ClearChannelInsertions(string channelName)
        {
            if (channelInsertionData.ContainsKey(channelName))
            {
                channelInsertionData[channelName].ClearInsertedDialogues();
                Debug.Log($"清空了电台 {channelName} 的所有插入dialogue");
            }
        }
        
        /// <summary>
        /// 清空所有电台的插入dialogue
        /// </summary>
        public void ClearAllInsertions()
        {
            channelInsertionData.Clear();
            Debug.Log("清空了所有电台的插入dialogue");
        }
    }
}

