using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

namespace DialogueSystem
{
    [System.Serializable]
    public class ChannelContentParent
    {
        public string channelName;
        public GameObject channelPanel;     // 频道对应的整个Panel
        public Transform contentParent;     // Panel内的Content Parent（用于对话）
    }
    
    public class DialogueManager : MonoBehaviour
    {
        // 单例实例
        public static DialogueManager Instance { get; private set; }
        
        [Header("频道Content Parents")]
        [Tooltip("每个频道对应的Content Parent")]
        public List<ChannelContentParent> channelParents = new List<ChannelContentParent>();
        
        public GameObject dialogueLinePrefab;
        
        [Header("对话数据加载")]
        [Tooltip("自动从Resources文件夹加载对话数据")]
        public bool autoLoadFromResources = true;
        
        private const string dialogueResourcePath = "DialogueSO";
        
        [Header("手动添加（可选）")]
        [Tooltip("如果不使用自动加载，可以手动添加对话数据")]
        public List<DialogueData> manualDialogues = new List<DialogueData>();
        
        [Header("已加载的对话（只读）")]
        [Tooltip("显示所有已加载的对话数据，用于Debug")]
        [SerializeField] private List<DialogueData> loadedDialogues = new List<DialogueData>();
        
        [Header("插入设置")]
        public bool insertAtTop = false;
        
        private bool isPlaying = false;
        private Dictionary<string, DialogueData> dialogueDict = new Dictionary<string, DialogueData>();
        private Dictionary<string, Transform> channelParentDict = new Dictionary<string, Transform>();
        private Dictionary<string, GameObject> channelPanelDict = new Dictionary<string, GameObject>();
        private string currentActiveChannel = "";
        
        private void Awake()
        {
            // 设置单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogWarning("场景中存在多个DialogueManager，已销毁多余的实例");
                Destroy(gameObject);
                return;
            }
        }
        
        private void Start()
        {
            InitializeChannelParents();
            LoadDialogues();
            
            // 初始化时隐藏所有panel
            HideAllPanels();
        }
        
        private void InitializeChannelParents()
        {
            channelParentDict.Clear();
            channelPanelDict.Clear();
            
            foreach (var channel in channelParents)
            {
                if (!string.IsNullOrEmpty(channel.channelName))
                {
                    // 注册Content Parent
                    if (channel.contentParent != null && !channelParentDict.ContainsKey(channel.channelName))
                    {
                        channelParentDict.Add(channel.channelName, channel.contentParent);
                    }
                    
                    // 注册Panel
                    if (channel.channelPanel != null && !channelPanelDict.ContainsKey(channel.channelName))
                    {
                        channelPanelDict.Add(channel.channelName, channel.channelPanel);
                        Debug.Log($"注册频道: {channel.channelName}");
                    }
                    
                    if (channelParentDict.ContainsKey(channel.channelName) && 
                        channelPanelDict.ContainsKey(channel.channelName))
                    {
                        // 频道设置完整
                    }
                    else
                    {
                        Debug.LogWarning($"频道 {channel.channelName} 的设置不完整");
                    }
                }
            }
            
            Debug.Log($"频道系统初始化完成，共注册 {channelPanelDict.Count} 个频道");
        }
        
        
        
        private void LoadDialogues()
        {
            dialogueDict.Clear();
            loadedDialogues.Clear();
            
            // 自动从Resources加载
            if (autoLoadFromResources)
            {
                DialogueData[] resourceDialogues = Resources.LoadAll<DialogueData>(dialogueResourcePath);
                
                Debug.Log($"从 Resources/{dialogueResourcePath} 加载了 {resourceDialogues.Length} 个对话数据");
                
                foreach (DialogueData data in resourceDialogues)
                {
                    AddDialogueToDict(data);
                }
            }
            
            // 添加手动配置的对话
            foreach (DialogueData data in manualDialogues)
            {
                AddDialogueToDict(data);
            }
            
            Debug.Log($"对话系统初始化完成，共加载 {dialogueDict.Count} 个对话");
        }
        
        private void AddDialogueToDict(DialogueData data)
        {
            if (data != null && !string.IsNullOrEmpty(data.dialogueID))
            {
                if (!dialogueDict.ContainsKey(data.dialogueID))
                {
                    dialogueDict.Add(data.dialogueID, data);
                    loadedDialogues.Add(data); // 添加到显示列表
                }
                else
                {
                    Debug.LogWarning($"重复的对话ID: {data.dialogueID}，已跳过");
                }
            }
            else if (data != null)
            {
                Debug.LogWarning($"对话数据 {data.name} 没有设置ID，已跳过");
            }
        }
        
        // 通过DialogueData对象和频道名播放
        public void PlayDialogue(DialogueData dialogue, string channelName)
        {
            if (dialogue == null) return;
            
            if (!channelParentDict.ContainsKey(channelName))
            {
                Debug.LogError($"找不到频道: {channelName}");
                return;
            }
            
            StartCoroutine(PlayDialogueCoroutine(dialogue, channelName));
        }
        
        // 通过字符串ID和频道名播放
        public void PlayDialogue(string dialogueID, string channelName)
        {
            if (dialogueDict.ContainsKey(dialogueID))
            {
                PlayDialogue(dialogueDict[dialogueID], channelName);
            }
            else
            {
                Debug.LogError($"找不到ID为 '{dialogueID}' 的对话数据！请检查ID是否正确或对话文件是否在 Resources/{dialogueResourcePath} 文件夹中");
            }
        }
        
        // 旧版本兼容方法（使用第一个频道）
        [System.Obsolete("请使用带频道名参数的 PlayDialogue(dialogueID, channelName) 方法")]
        public void PlayDialogue(string dialogueID)
        {
            if (channelParentDict.Count > 0)
            {
                string firstChannel = "";
                foreach (var key in channelParentDict.Keys)
                {
                    firstChannel = key;
                    break;
                }
                PlayDialogue(dialogueID, firstChannel);
            }
            else
            {
                Debug.LogError("没有注册任何频道！");
            }
        }

        private void Update()
        {
            // 测试代码已移除：现在切换到频道时会自动播放初始对话
        }

        private IEnumerator PlayDialogueCoroutine(DialogueData dialogue, string channelName)
        {
            // 获取对应频道的content parent
            Transform targetParent = channelParentDict[channelName];
            
            for (int i = 0; i < dialogue.dialogueLines.Count; i++)
            {
                DialogueLine line = dialogue.dialogueLines[i];
                
                // 实例化prefab（先禁用）
                GameObject lineObj = Instantiate(dialogueLinePrefab, targetParent);
                lineObj.SetActive(false);
                
                // 设置插入位置
                if (insertAtTop)
                {
                    lineObj.transform.SetAsFirstSibling();
                }
                else
                {
                    lineObj.transform.SetAsLastSibling();
                }
                
                // 获取DialogueUI组件并设置文本和标识
                DialogueUI lineUI = lineObj.GetComponent<DialogueUI>();
                if (lineUI != null)
                {
                    // 设置文本和唯一标识（DialogueID_LineIndex）
                    lineUI.SetDialogue(line.text, dialogue.dialogueID, i);
                }
                
                // 激活对象
                lineObj.SetActive(true);
                
                // 等一帧，让Content Size Fitter计算完
                yield return null;
                
                // 强制刷新Layout
                LayoutRebuilder.ForceRebuildLayoutImmediate(targetParent as RectTransform);
                
                yield return new WaitForSeconds(line.displayDuration);
                
                if (i < dialogue.dialogueLines.Count - 1)
                {
                    yield return new WaitForSeconds(dialogue.lineInterval);
                }
            }
        }
        
        // 清除指定频道的对话
        public void ClearDialogue(string channelName)
        {
            if (channelParentDict.ContainsKey(channelName))
            {
                Transform targetParent = channelParentDict[channelName];
                if (targetParent != null)
                {
                    foreach (Transform child in targetParent)
                    {
                        Destroy(child.gameObject);
                    }
                }
            }
            else
            {
                Debug.LogWarning($"找不到频道: {channelName}");
            }
        }
        
        // 清除所有频道的对话
        public void ClearAllDialogues()
        {
            foreach (var kvp in channelParentDict)
            {
                if (kvp.Value != null)
                {
                    foreach (Transform child in kvp.Value)
                    {
                        Destroy(child.gameObject);
                    }
                }
            }
        }
        
        // 获取所有频道名字
        public List<string> GetAllChannelNames()
        {
            return new List<string>(channelParentDict.Keys);
        }
        
        // 检查频道是否存在
        public bool HasChannel(string channelName)
        {
            return channelParentDict.ContainsKey(channelName);
        }
        
        // ========== Panel 管理方法 ==========
        
        /// <summary>
        /// 切换到指定频道（显示该频道的panel，隐藏其他）
        /// </summary>
        public void SwitchToChannel(string channelName)
        {
            if (string.IsNullOrEmpty(channelName))
            {
                HideAllPanels();
                currentActiveChannel = "";
                return;
            }
            
            if (!channelPanelDict.ContainsKey(channelName))
            {
                Debug.LogWarning($"找不到频道: {channelName}");
                HideAllPanels();
                currentActiveChannel = "";
                return;
            }
            
            // 隐藏所有panel
            foreach (var kvp in channelPanelDict)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetActive(false);
                }
            }
            
            // 显示目标频道的panel
            channelPanelDict[channelName].SetActive(true);
            currentActiveChannel = channelName;
            Debug.Log($"切换到频道: {channelName}");
        }
        
        /// <summary>
        /// 隐藏所有频道panel
        /// </summary>
        public void HideAllPanels()
        {
            foreach (var kvp in channelPanelDict)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetActive(false);
                }
            }
            currentActiveChannel = "";
            Debug.Log("隐藏所有频道panel");
        }
        
        /// <summary>
        /// 获取当前激活的频道名
        /// </summary>
        public string GetCurrentActiveChannel()
        {
            return currentActiveChannel;
        }
        
        /// <summary>
        /// 检查指定频道的panel是否激活
        /// </summary>
        public bool IsChannelPanelActive(string channelName)
        {
            if (channelPanelDict.ContainsKey(channelName) && channelPanelDict[channelName] != null)
            {
                return channelPanelDict[channelName].activeSelf;
            }
            return false;
        }
        
        // ========== 插入单句Dialogue方法 ==========
        
        /// <summary>
        /// 添加单独一句dialogue到指定频道（用于插入系统）
        /// </summary>
        /// <param name="channelName">目标频道名</param>
        /// <param name="dialogueID">Dialogue数据的ID</param>
        /// <param name="lineIndex">要添加的句子索引</param>
        public void AddSingleDialogueLine(string channelName, string dialogueID, int lineIndex)
        {
            // 检查频道是否存在
            if (!channelParentDict.ContainsKey(channelName))
            {
                Debug.LogError($"AddSingleDialogueLine: 找不到频道 '{channelName}'");
                return;
            }
            
            // 检查DialogueData是否存在
            if (!dialogueDict.ContainsKey(dialogueID))
            {
                Debug.LogError($"AddSingleDialogueLine: 找不到DialogueData '{dialogueID}'");
                return;
            }
            
            DialogueData dialogueData = dialogueDict[dialogueID];
            
            // 检查lineIndex是否有效
            if (lineIndex < 0 || lineIndex >= dialogueData.dialogueLines.Count)
            {
                Debug.LogError($"AddSingleDialogueLine: 无效的lineIndex {lineIndex}，DialogueData '{dialogueID}' 只有 {dialogueData.dialogueLines.Count} 句");
                return;
            }
            
            // 获取对应频道的content parent
            Transform targetParent = channelParentDict[channelName];
            DialogueLine line = dialogueData.dialogueLines[lineIndex];
            
            // 实例化prefab
            GameObject lineObj = Instantiate(dialogueLinePrefab, targetParent);
            
            // 设置插入位置
            if (insertAtTop)
            {
                lineObj.transform.SetAsFirstSibling();
            }
            else
            {
                lineObj.transform.SetAsLastSibling();
            }
            
            // 获取DialogueUI组件并设置文本和标识
            DialogueUI lineUI = lineObj.GetComponent<DialogueUI>();
            if (lineUI != null)
            {
                lineUI.SetDialogue(line.text, dialogueID, lineIndex);
            }
            
            // 强制刷新Layout
            StartCoroutine(RefreshLayoutNextFrame(targetParent as RectTransform));
            
            Debug.Log($"DialogueManager: ✓ 添加dialogue到频道 [{channelName}]: {dialogueID}_{lineIndex} - {line.text}");
        }
        
        /// <summary>
        /// 下一帧刷新Layout（确保UI正确显示）
        /// </summary>
        private IEnumerator RefreshLayoutNextFrame(RectTransform targetParent)
        {
            yield return null;
            if (targetParent != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(targetParent);
            }
        }
        
    }
}

