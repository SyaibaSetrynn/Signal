using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

namespace DialogueSystem
{
    /// <summary>
    /// 管理背景故事展示系统
    /// 从BackgroundStory文件夹加载DialogueData，展示在单个Content Parent下
    /// </summary>
    public class BackgroundStoryManager : MonoBehaviour
    {
        // 单例实例
        public static BackgroundStoryManager Instance { get; private set; }
        
        [Header("UI设置")]
        [Tooltip("背景故事显示的Content Parent")]
        [SerializeField] private Transform contentParent;
        
        [Tooltip("对话行的Prefab")]
        [SerializeField] private GameObject dialogueLinePrefab;
        
        [Tooltip("ScrollRect组件（可选，用于自动滚动）")]
        [SerializeField] private ScrollRect scrollRect;
        
        [Tooltip("LayoutGroup组件（可选，用于避免添加时的视觉跳动）")]
        [SerializeField] private LayoutGroup layoutGroup;
        
        [Header("加载设置")]
        [Tooltip("自动从Resources/BackgroundStory文件夹加载对话数据")]
        public bool autoLoadFromResources = true;
        
        private const string backgroundStoryResourcePath = "BackgroundStory";
        
        [Header("手动添加（可选）")]
        [Tooltip("如果不使用自动加载，可以手动添加背景故事数据")]
        public List<DialogueData> manualStories = new List<DialogueData>();
        
        [Header("已加载的背景故事（只读）")]
        [Tooltip("显示所有已加载的背景故事数据，用于Debug")]
        [SerializeField] private List<DialogueData> loadedStories = new List<DialogueData>();
        
        [Header("显示设置")]
        [Tooltip("新故事是否插入到顶部（true=顶部，false=底部）")]
        public bool insertAtTop = false;
        
        [Tooltip("添加内容后自动滚动到底部")]
        public bool autoScrollToBottom = true;
        
        [Tooltip("等待的帧数（如果布局还是抖动，增加这个值）")]
        [Range(2, 5)]
        public int layoutWaitFrames = 2;
        
        private Dictionary<string, DialogueData> storyDict = new Dictionary<string, DialogueData>();
        
        private void Awake()
        {
            // 设置单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogWarning("场景中存在多个BackgroundStoryManager，已销毁多余的实例");
                Destroy(gameObject);
                return;
            }
        }
        
        private void Start()
        {
            LoadBackgroundStories();
            
            // 调试信息
            Debug.Log($"BackgroundStoryManager: 已加载的故事ID列表: {string.Join(", ", storyDict.Keys)}");
            Debug.Log($"BackgroundStoryManager: ContentParent = {(contentParent != null ? contentParent.name : "NULL")}");
            Debug.Log($"BackgroundStoryManager: DialogueLinePrefab = {(dialogueLinePrefab != null ? dialogueLinePrefab.name : "NULL")}");
            
            PlayStory("BackgroundStory01");
        }
        
        /// <summary>
        /// 加载所有背景故事数据
        /// </summary>
        private void LoadBackgroundStories()
        {
            storyDict.Clear();
            loadedStories.Clear();
            
            // 自动从Resources加载
            if (autoLoadFromResources)
            {
                DialogueData[] resourceStories = Resources.LoadAll<DialogueData>(backgroundStoryResourcePath);
                
                Debug.Log($"BackgroundStoryManager: 从 Resources/{backgroundStoryResourcePath} 加载了 {resourceStories.Length} 个背景故事");
                
                foreach (DialogueData data in resourceStories)
                {
                    AddStoryToDict(data);
                }
            }
            
            // 添加手动配置的背景故事
            foreach (DialogueData data in manualStories)
            {
                AddStoryToDict(data);
            }
            
            Debug.Log($"BackgroundStoryManager: 初始化完成，共加载 {storyDict.Count} 个背景故事");
        }
        
        /// <summary>
        /// 添加背景故事到字典
        /// </summary>
        private void AddStoryToDict(DialogueData data)
        {
            if (data != null && !string.IsNullOrEmpty(data.dialogueID))
            {
                if (!storyDict.ContainsKey(data.dialogueID))
                {
                    storyDict.Add(data.dialogueID, data);
                    loadedStories.Add(data);
                }
                else
                {
                    Debug.LogWarning($"BackgroundStoryManager: 重复的背景故事ID: {data.dialogueID}，已跳过");
                }
            }
            else if (data != null)
            {
                Debug.LogWarning($"BackgroundStoryManager: 背景故事数据 {data.name} 没有设置ID，已跳过");
            }
        }
        
        /// <summary>
        /// 通过DialogueData对象播放背景故事
        /// </summary>
        public void PlayStory(DialogueData storyData)
        {
            if (storyData == null)
            {
                Debug.LogWarning("BackgroundStoryManager: 故事数据为空");
                return;
            }
            
            if (contentParent == null)
            {
                Debug.LogError("BackgroundStoryManager: 未设置Content Parent！");
                return;
            }
            
            StartCoroutine(PlayStoryCoroutine(storyData));
        }
        
        /// <summary>
        /// 通过字符串ID播放背景故事
        /// </summary>
        public void PlayStory(string storyID)
        {
            if (storyDict.ContainsKey(storyID))
            {
                PlayStory(storyDict[storyID]);
            }
            else
            {
                Debug.LogError($"BackgroundStoryManager: 找不到ID为 '{storyID}' 的背景故事！请检查ID是否正确或故事文件是否在 Resources/{backgroundStoryResourcePath} 文件夹中");
            }
        }
        
        /// <summary>
        /// 播放背景故事的协程
        /// </summary>
        private IEnumerator PlayStoryCoroutine(DialogueData storyData)
        {
            // 临时禁用LayoutGroup，避免逐个添加时的视觉跳动
            bool layoutWasEnabled = false;
            if (layoutGroup != null)
            {
                layoutWasEnabled = layoutGroup.enabled;
                layoutGroup.enabled = false;
            }
            
            for (int i = 0; i < storyData.dialogueLines.Count; i++)
            {
                DialogueLine line = storyData.dialogueLines[i];
                
                // 实例化prefab（先禁用）
                GameObject lineObj = Instantiate(dialogueLinePrefab, contentParent);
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
                
                // 获取DialogueUI组件并设置文本
                DialogueUI lineUI = lineObj.GetComponent<DialogueUI>();
                if (lineUI != null)
                {
                    // 设置文本和唯一标识（StoryID_LineIndex）
                    lineUI.SetDialogue(line.text, storyData.dialogueID, i);
                }
                
                // 激活对象
                lineObj.SetActive(true);
                
                // 重新启用LayoutGroup，让它计算本行的布局
                if (layoutGroup != null && layoutWasEnabled)
                {
                    layoutGroup.enabled = true;
                }
                
                // 等待布局完成并滚动到底部
                yield return ScrollToBottomDelayed();
                
                // 在显示下一行前再次禁用
                if (i < storyData.dialogueLines.Count - 1 && layoutGroup != null)
                {
                    layoutGroup.enabled = false;
                }
                
                yield return new WaitForSeconds(line.displayDuration);
                
                // 如果不是最后一行，等待间隔
                if (i < storyData.dialogueLines.Count - 1)
                {
                    yield return new WaitForSeconds(storyData.lineInterval);
                }
            }
            
            // 确保LayoutGroup恢复启用状态
            if (layoutGroup != null && layoutWasEnabled)
            {
                layoutGroup.enabled = true;
            }
            
            Debug.Log($"BackgroundStoryManager: ✓ 播放完成: {storyData.dialogueID}");
        }
        
        /// <summary>
        /// 添加单独一句背景故事（即时显示，无动画）
        /// </summary>
        public void AddSingleLine(string storyID, int lineIndex)
        {
            // 检查故事数据是否存在
            if (!storyDict.ContainsKey(storyID))
            {
                Debug.LogError($"BackgroundStoryManager: 找不到背景故事 '{storyID}'");
                return;
            }
            
            DialogueData storyData = storyDict[storyID];
            
            // 检查lineIndex是否有效
            if (lineIndex < 0 || lineIndex >= storyData.dialogueLines.Count)
            {
                Debug.LogError($"BackgroundStoryManager: 无效的lineIndex {lineIndex}，故事 '{storyID}' 只有 {storyData.dialogueLines.Count} 句");
                return;
            }
            
            if (contentParent == null)
            {
                Debug.LogError("BackgroundStoryManager: 未设置Content Parent！");
                return;
            }
            
            DialogueLine line = storyData.dialogueLines[lineIndex];
            
            // 临时禁用LayoutGroup，避免视觉跳动
            bool layoutWasEnabled = false;
            if (layoutGroup != null)
            {
                layoutWasEnabled = layoutGroup.enabled;
                layoutGroup.enabled = false;
            }
            
            // 实例化prefab（先禁用）
            GameObject lineObj = Instantiate(dialogueLinePrefab, contentParent);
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
            
            // 获取DialogueUI组件并设置文本
            DialogueUI lineUI = lineObj.GetComponent<DialogueUI>();
            if (lineUI != null)
            {
                lineUI.SetDialogue(line.text, storyID, lineIndex);
            }
            
            // 激活对象
            lineObj.SetActive(true);
            
            // 重新启用LayoutGroup
            if (layoutGroup != null && layoutWasEnabled)
            {
                layoutGroup.enabled = true;
            }
            
            // 强制刷新Layout并滚动到底部
            StartCoroutine(RefreshLayoutAndScroll(contentParent as RectTransform));
            
            Debug.Log($"BackgroundStoryManager: ✓ 添加背景故事: {storyID}_{lineIndex} - {line.text}");
        }
        
        /// <summary>
        /// 添加整个背景故事的所有行（即时显示，无动画）
        /// </summary>
        public void AddAllLines(string storyID)
        {
            if (!storyDict.ContainsKey(storyID))
            {
                Debug.LogError($"BackgroundStoryManager: 找不到背景故事 '{storyID}'");
                return;
            }
            
            DialogueData storyData = storyDict[storyID];
            
            if (contentParent == null)
            {
                Debug.LogError("BackgroundStoryManager: 未设置Content Parent！");
                return;
            }
            
            // 临时禁用LayoutGroup，避免批量添加时的视觉跳动
            bool layoutWasEnabled = false;
            if (layoutGroup != null)
            {
                layoutWasEnabled = layoutGroup.enabled;
                layoutGroup.enabled = false;
            }
            
            // 批量添加所有行
            for (int i = 0; i < storyData.dialogueLines.Count; i++)
            {
                DialogueLine line = storyData.dialogueLines[i];
                
                // 实例化prefab（先禁用）
                GameObject lineObj = Instantiate(dialogueLinePrefab, contentParent);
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
                
                // 获取DialogueUI组件并设置文本
                DialogueUI lineUI = lineObj.GetComponent<DialogueUI>();
                if (lineUI != null)
                {
                    lineUI.SetDialogue(line.text, storyID, i);
                }
                
                // 激活对象
                lineObj.SetActive(true);
            }
            
            // 重新启用LayoutGroup
            if (layoutGroup != null && layoutWasEnabled)
            {
                layoutGroup.enabled = true;
            }
            
            // 强制刷新Layout并滚动到底部
            StartCoroutine(RefreshLayoutAndScroll(contentParent as RectTransform));
            
            Debug.Log($"BackgroundStoryManager: ✓ 添加完整背景故事: {storyID}（共{storyData.dialogueLines.Count}句）");
        }
        
        /// <summary>
        /// 清除所有背景故事显示
        /// </summary>
        public void ClearAllStories()
        {
            if (contentParent != null)
            {
                foreach (Transform child in contentParent)
                {
                    Destroy(child.gameObject);
                }
                Debug.Log("BackgroundStoryManager: 清除了所有背景故事");
            }
        }
        
        /// <summary>
        /// 获取所有已加载的背景故事ID
        /// </summary>
        public List<string> GetAllStoryIDs()
        {
            return new List<string>(storyDict.Keys);
        }
        
        /// <summary>
        /// 检查背景故事是否存在
        /// </summary>
        public bool HasStory(string storyID)
        {
            return storyDict.ContainsKey(storyID);
        }
        
        /// <summary>
        /// 获取背景故事数据
        /// </summary>
        public DialogueData GetStoryData(string storyID)
        {
            if (storyDict.ContainsKey(storyID))
            {
                return storyDict[storyID];
            }
            return null;
        }
        
        /// <summary>
        /// 延迟滚动到底部（等待布局完成）
        /// </summary>
        private IEnumerator ScrollToBottomDelayed()
        {
            // 等待多帧让ContentSizeFitter和LayoutGroup完成计算
            for (int i = 0; i < layoutWaitFrames; i++)
            {
                yield return null;
                
                if (contentParent != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(contentParent as RectTransform);
                }
            }
            
            // 强制Canvas更新
            Canvas.ForceUpdateCanvases();
            
            // 再等一帧确保ScrollRect内容大小已更新
            yield return null;
            
            // 滚动到底部
            ScrollToBottom();
        }
        
        /// <summary>
        /// 刷新布局并滚动（用于AddSingleLine等即时添加的方法）
        /// </summary>
        private IEnumerator RefreshLayoutAndScroll(RectTransform targetParent)
        {
            // 等待多帧让布局完成计算
            for (int i = 0; i < layoutWaitFrames; i++)
            {
                yield return null;
                
                if (targetParent != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(targetParent);
                }
            }
            
            // 强制Canvas更新
            Canvas.ForceUpdateCanvases();
            
            // 再等一帧确保ScrollRect内容大小已更新
            yield return null;
            
            // 滚动到底部
            ScrollToBottom();
        }
        
        /// <summary>
        /// 滚动到底部
        /// </summary>
        private void ScrollToBottom()
        {
            if (!autoScrollToBottom)
            {
                Debug.Log("BackgroundStoryManager: 自动滚动已禁用");
                return;
            }
            
            if (scrollRect == null)
            {
                Debug.LogWarning("BackgroundStoryManager: ScrollRect 未设置，无法自动滚动！请在Inspector中设置ScrollRect引用");
                return;
            }
            
            if (!scrollRect.vertical)
            {
                Debug.LogWarning("BackgroundStoryManager: ScrollRect 的 Vertical 未启用！");
                return;
            }
            
            // verticalNormalizedPosition: 0 = 底部, 1 = 顶部
            float oldPos = scrollRect.verticalNormalizedPosition;
            scrollRect.verticalNormalizedPosition = 0f;
            
            Debug.Log($"BackgroundStoryManager: 滚动到底部 (从 {oldPos:F2} → {scrollRect.verticalNormalizedPosition:F2})");
        }
    }
}

