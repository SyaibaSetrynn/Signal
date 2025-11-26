using UnityEngine;
using UnityEngine.Events;
using TMPro;
using DialogueSystem;
using System.Collections.Generic;

namespace RadioSystem
{
    /// <summary>
    /// Controls the rotation of a radio dial and manages channel tuning
    /// </summary>
    public class RadioController : MonoBehaviour
    {
        public static RadioController Instance { get; private set; }
        
        [Header("Rotation Settings")]
        [SerializeField] private float minAngle = -180f;
        [SerializeField] private float maxAngle = 180f;
        [SerializeField] private float mouseSensitivity = 300f;
        [SerializeField] private float keyboardSpeed = 100f;
        [SerializeField] private Transform dialTransform;
        [SerializeField] private RectTransform interactableArea;  // 可交互区域，只有在这个区域内点击才能旋转
        
        [Header("Hold Button Settings")]
        [SerializeField] private float holdButtonSpeed = 50f;  // 长按按钮的旋转速度
        [SerializeField] private float holdButtonClickValue = 1f;  // 点击一下增加或减少的值（1为增加，-1为减少）
        
        [Header("Inertia Settings")]
        [SerializeField] private float inertiaDecay = 5f;      // 惯性衰减速度
        [SerializeField] private float maxVelocity = 500f;     // 最大旋转速度
        [SerializeField] private float velocityThreshold = 0.5f; // 速度阈值，低于此值停止
        
        [Header("Channels")]
        [SerializeField] private RadioChannel[] channels;
        
        [Header("UI")]
        [SerializeField] private TextMeshProUGUI channelNameText;
        
        [Header("Events")]
        public UnityEvent<RadioChannel> onChannelChanged;
        public UnityEvent<string> onChannelEntered;
        public UnityEvent onChannelExited;
        
        private float currentAngle;
        private RadioChannel currentChannel;
        private float currentVelocity;  // 当前旋转速度
        private bool isDragging;        // 是否正在拖拽
        private Vector3 dragStartPosition; // 鼠标按下的初始位置
        private bool hasInitializedUI;  // 是否已初始化UI
        private bool isPlayingRotationSound;  // 是否正在播放旋转音效
        
        // 记录已访问过的频道（首次播放控制）
        private HashSet<string> visitedChannels = new HashSet<string>();
        
        // Runtime info (visible in Inspector during play mode)
        [Header("Runtime Info (Read Only)")]
        [SerializeField] private float debugCurrentAngle;
        [SerializeField] private float debugCurrentVelocity;
        [SerializeField] private string debugCurrentChannel;
        
        private void Awake()
        {
            // 设置单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogWarning("场景中存在多个RadioController，已销毁多余的实例");
                Destroy(gameObject);
                return;
            }
            
            if (dialTransform == null)
                dialTransform = transform;
            
            // Initialize channels if not set in inspector
            if (channels == null || channels.Length == 0)
            {
                InitializeDefaultChannels();
            }
            
            // Start at the minimum angle (leftmost position, no channel)
            currentAngle = minAngle;
            UpdateDialRotation();
            
            // 初始化UI显示
            UpdateChannelUI("---");
            hasInitializedUI = true;
        }
        
        private void InitializeDefaultChannels()
        {
            float angleRange = maxAngle - minAngle;
            float step = angleRange / 6f; // Divide into 6 segments for 5 channels with spacing
            
            channels = new RadioChannel[]
            {
                new RadioChannel("Government", minAngle + step * 1, 8f),
                new RadioChannel("Citizen", minAngle + step * 2, 8f),
                new RadioChannel("Scholar", minAngle + step * 3, 8f),
                new RadioChannel("Smuggler", minAngle + step * 4, 8f),
                new RadioChannel("Special", minAngle + step * 5, 8f)
            };
        }
        
        private void Update()
        {
            HandleInput();
            ApplyInertia();
            CheckChannelChange();
            UpdateDebugInfo();
        }
        
        private void UpdateDebugInfo()
        {
            debugCurrentAngle = currentAngle;
            debugCurrentVelocity = currentVelocity;
            debugCurrentChannel = currentChannel != null ? currentChannel.channelName : "---";
        }
        
        /// <summary>
        /// 检查鼠标是否在可交互区域内
        /// </summary>
        private bool IsMouseOverInteractableArea()
        {
            // 如果没有设置可交互区域，则允许在任何地方交互（向后兼容）
            if (interactableArea == null)
                return true;
            
            // 使用RectTransformUtility检查鼠标位置是否在RectTransform内
            return RectTransformUtility.RectangleContainsScreenPoint(
                interactableArea, 
                Input.mousePosition, 
                null  // 使用null表示Screen Space - Overlay，如果是其他模式需要传入相应的Camera
            );
        }
        
        /// <summary>
        /// 播放旋转音效（循环）
        /// </summary>
        private void PlayRotationSound()
        {
            if (AudioManagerNew.instance != null)
            {
                AudioManagerNew.instance.PlaySFX("Channel", true);  // 循环播放
                isPlayingRotationSound = true;
            }
        }
        
        /// <summary>
        /// 停止旋转音效
        /// </summary>
        private void StopRotationSound()
        {
            if (isPlayingRotationSound && AudioManagerNew.instance != null)
            {
                AudioManagerNew.instance.StopSFX();
                isPlayingRotationSound = false;
            }
        }
        
        private void HandleInput()
        {
            // 鼠标按下时记录初始位置，并检查是否在可交互区域内
            if (Input.GetMouseButtonDown(0))
            {
                // 检查鼠标是否在指定的RectTransform区域内
                if (IsMouseOverInteractableArea())
                {
                    isDragging = true;
                    dragStartPosition = Input.mousePosition;
                    currentVelocity = 0f; // 重置速度
                }
            }
            
            // 鼠标拖拽时根据距离计算速度
            if (Input.GetMouseButton(0) && isDragging)
            {
                // 计算当前鼠标位置和初始位置的水平距离
                float distance = Input.mousePosition.x - dragStartPosition.x;
                
                // 距离越远，速度越快（向左滑是正向旋转，向右滑是反向旋转）
                float targetVelocity = -distance * (mouseSensitivity / 100f);
                
                // 平滑地改变速度
                currentVelocity = Mathf.Lerp(currentVelocity, targetVelocity, Time.deltaTime * 15f);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                isDragging = false;
                // 松开鼠标后保持当前速度（惯性）
            }
            
            // 键盘输入
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            {
                isDragging = true;
                currentVelocity = Mathf.Lerp(currentVelocity, -keyboardSpeed, Time.deltaTime * 5f);
            }
            else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            {
                isDragging = true;
                currentVelocity = Mathf.Lerp(currentVelocity, keyboardSpeed, Time.deltaTime * 5f);
            }
            else if (!Input.GetMouseButton(0))
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || 
                    Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                {
                    // 键盘输入中，保持拖拽状态
                }
                else
                {
                    isDragging = false;
                }
            }
            
            // 限制最大速度
            currentVelocity = Mathf.Clamp(currentVelocity, -maxVelocity, maxVelocity);
        }
        
        private void ApplyInertia()
        {
            // 如果有速度，就应用旋转
            if (Mathf.Abs(currentVelocity) > velocityThreshold)
            {
                // 开始播放旋转音效（如果还没有播放）
                if (!isPlayingRotationSound)
                {
                    PlayRotationSound();
                }
                
                float rotation = currentVelocity * Time.deltaTime;
                float newAngle = currentAngle + rotation;
                
                // 限制角度范围
                newAngle = Mathf.Clamp(newAngle, minAngle, maxAngle);
                
                // 如果碰到边界，速度归零
                if ((newAngle >= maxAngle && currentVelocity > 0) || 
                    (newAngle <= minAngle && currentVelocity < 0))
                {
                    currentVelocity = 0f;
                }
                
                currentAngle = newAngle;
                UpdateDialRotation();
                
                // 如果不在拖拽状态，应用惯性衰减
                if (!isDragging)
                {
                    currentVelocity = Mathf.Lerp(currentVelocity, 0f, Time.deltaTime * inertiaDecay);
                }
            }
            else if (!isDragging)
            {
                // 速度太小，直接停止
                currentVelocity = 0f;
                
                // 停止旋转音效
                StopRotationSound();
            }
        }
        
        /// <summary>
        /// Rotate the radio dial by a given input value
        /// </summary>
        public void RotateDial(float input)
        {
            // 直接添加到速度
            currentVelocity += input * mouseSensitivity * Time.deltaTime;
            currentVelocity = Mathf.Clamp(currentVelocity, -maxVelocity, maxVelocity);
        }
        
        /// <summary>
        /// Hold button click - 点击一下按钮调整角度
        /// 使用 holdButtonClickValue 来决定增加还是减少
        /// </summary>
        public void OnHoldButtonClick()
        {
            float angleChange = holdButtonClickValue * (holdButtonSpeed * 0.1f); // 点击一下的角度变化
            currentAngle = Mathf.Clamp(currentAngle + angleChange, minAngle, maxAngle);
            UpdateDialRotation();
            CheckChannelChange();
        }
        
        /// <summary>
        /// Hold button press start - 开始长按按钮
        /// 使用 holdButtonSpeed 和 holdButtonClickValue 来决定旋转方向和速度
        /// </summary>
        public void OnHoldButtonPressStart()
        {
            isDragging = true;
            // 根据 holdButtonClickValue 的符号决定旋转方向
            currentVelocity = holdButtonSpeed * Mathf.Sign(holdButtonClickValue);
        }
        
        /// <summary>
        /// Hold button press end - 松开长按按钮
        /// </summary>
        public void OnHoldButtonPressEnd()
        {
            isDragging = false;
            // 保持惯性或停止，根据您的需要可以设置为0
            // currentVelocity = 0f; // 如果不想要惯性，可以取消注释这一行
        }
        
        /// <summary>
        /// Set the dial to a specific angle
        /// </summary>
        public void SetAngle(float angle)
        {
            currentAngle = Mathf.Clamp(angle, minAngle, maxAngle);
            currentVelocity = 0f; // 停止惯性
            UpdateDialRotation();
            CheckChannelChange();
        }
        
        /// <summary>
        /// Tune to a specific channel by name
        /// </summary>
        public void TuneToChannel(string channelName)
        {
            foreach (var channel in channels)
            {
                if (channel.channelName == channelName)
                {
                    SetAngle(channel.targetAngle);
                    break;
                }
            }
        }
        
        private void UpdateDialRotation()
        {
            // Apply rotation around Z axis (for 2D) or Y axis (for 3D)
            // Change this based on your setup
            dialTransform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
        }
        
        private void CheckChannelChange()
        {
            RadioChannel newChannel = GetCurrentChannel();
            
            if (newChannel != currentChannel)
            {
                // Exiting old channel
                if (currentChannel != null)
                {
                    onChannelExited?.Invoke();
                }
                
                currentChannel = newChannel;
                
                // Entering new channel
                if (currentChannel != null)
                {
                    onChannelChanged?.Invoke(currentChannel);
                    onChannelEntered?.Invoke(currentChannel.channelName);
                    Debug.Log($"Tuned to channel: {currentChannel.channelName}");
                    
                    // Update UI
                    UpdateChannelUI(currentChannel.channelName);
                    
                    // 切换到对应频道的Panel
                    if (DialogueManager.Instance != null)
                    {
                        DialogueManager.Instance.SwitchToChannel(currentChannel.channelName);
                    }
                    
                    // 首次访问频道时，自动播放初始对话
                    if (!visitedChannels.Contains(currentChannel.channelName))
                    {
                        PlayInitialDialogueForChannel(currentChannel.channelName);
                        visitedChannels.Add(currentChannel.channelName);
                    }
                }
                else
                {
                    Debug.Log("No channel - static noise");
                    UpdateChannelUI("---");
                    
                    // 隐藏所有Panel
                    if (DialogueManager.Instance != null)
                    {
                        DialogueManager.Instance.HideAllPanels();
                    }
                }
            }
        }
        
        /// <summary>
        /// Update the channel name text UI
        /// </summary>
        private void UpdateChannelUI(string channelName)
        {
            if (channelNameText != null)
            {
                channelNameText.text = channelName;
            }
        }
        
        /// <summary>
        /// 播放频道的初始对话（频道名 + "01"）
        /// </summary>
        private void PlayInitialDialogueForChannel(string channelName)
        {
            if (DialogueManager.Instance == null)
            {
                Debug.LogWarning("RadioController: DialogueManager 不存在，无法播放初始对话");
                return;
            }
            
            // 构造初始对话ID：频道名 + "01"
            string initialDialogueID = channelName + "01";
            
            Debug.Log($"RadioController: 首次访问频道 [{channelName}]，播放初始对话: {initialDialogueID}");
            
            // 调用 DialogueManager 播放对话
            DialogueManager.Instance.PlayDialogue(initialDialogueID, channelName);
        }
        
        /// <summary>
        /// Get the channel that the current angle is tuned to (if any)
        /// </summary>
        private RadioChannel GetCurrentChannel()
        {
            foreach (var channel in channels)
            {
                if (channel.IsInRange(currentAngle))
                {
                    return channel;
                }
            }
            return null;
        }
        
        // Public getters
        public float CurrentAngle => currentAngle;
        public RadioChannel CurrentChannel => currentChannel;
        public float CurrentVelocity => currentVelocity;
        public float MinAngle => minAngle;
        public float MaxAngle => maxAngle;
        public RadioChannel[] Channels => channels;
        
        /// <summary>
        /// 检查频道是否已被访问过
        /// </summary>
        public bool HasVisitedChannel(string channelName)
        {
            return visitedChannels.Contains(channelName);
        }
        
        /// <summary>
        /// 重置所有频道的访问记录（用于测试或重新开始游戏）
        /// </summary>
        public void ResetAllVisitedChannels()
        {
            visitedChannels.Clear();
            Debug.Log("RadioController: 已重置所有频道的访问记录");
        }
        
        /// <summary>
        /// 重置指定频道的访问记录
        /// </summary>
        public void ResetChannelVisitedStatus(string channelName)
        {
            if (visitedChannels.Contains(channelName))
            {
                visitedChannels.Remove(channelName);
                Debug.Log($"RadioController: 已重置频道 [{channelName}] 的访问记录");
            }
        }
        
        /// <summary>
        /// 手动标记频道为已访问（用于特殊情况）
        /// </summary>
        public void MarkChannelAsVisited(string channelName)
        {
            if (!visitedChannels.Contains(channelName))
            {
                visitedChannels.Add(channelName);
                Debug.Log($"RadioController: 已标记频道 [{channelName}] 为已访问");
            }
        }
        
        // Debug visualization
        private void OnDrawGizmos()
        {
            if (channels == null || channels.Length == 0)
                return;
            
            Vector3 center = transform.position;
            float radius = 2f;
            
            // Draw min/max angle lines
            Gizmos.color = Color.red;
            DrawAngleLine(center, minAngle, radius);
            DrawAngleLine(center, maxAngle, radius);
            
            // Draw channel ranges
            foreach (var channel in channels)
            {
                Gizmos.color = Color.green;
                DrawAngleLine(center, channel.targetAngle, radius * 0.8f);
                
                Gizmos.color = Color.yellow;
                DrawAngleLine(center, channel.targetAngle - channel.angleRange, radius * 0.6f);
                DrawAngleLine(center, channel.targetAngle + channel.angleRange, radius * 0.6f);
            }
            
            // Draw current angle
            if (Application.isPlaying)
            {
                Gizmos.color = Color.cyan;
                DrawAngleLine(center, currentAngle, radius * 1.2f);
            }
        }
        
        private void DrawAngleLine(Vector3 center, float angle, float length)
        {
            float rad = angle * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
            Gizmos.DrawLine(center, center + direction * length);
        }
    }
}

