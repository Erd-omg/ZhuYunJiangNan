using System;
using UnityEngine;
using UnityEngine.UI;
using static DataTransfer;

public class NoteControl : MonoBehaviour
{
    // 事件定义
    public event Action<NoteControl, float> OnNoteHit; // 参数：音符实例，时间差
    public event Action<NoteControl> OnNoteMiss;
    
    /*
    #region 基础参数
    public string noteType;
    private float perfectThreshold = 0.05f;
    private float greatThreshold = 0.1f;
    private float normalThreshold = 0.2f;

    public float speed;          // 下落速度
    public bool isVertical = false;      // 是否为竖直方向
    public int beginIndex;       // 起始轨道编号
    public int endIndex;         // 结束轨道编号（仅Drag/Hold需要）
    #endregion
    */

    #region 核心参数
    [SerializeField] private string noteType; 

    public float Speed { get; set; } 
    public bool IsVertical { get; private set; } // 音符方向
    public int BeginIndex { get; private set; }
    public int EndIndex { get; private set; }
    public string Type => noteType;
    public float BeginTime { get; private set; } // 音符开始时间
    public float EndTime { get; private set; }   // 音符结束时间
    #endregion

    #region 运动控制
    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float journeyLength;
    private float startTime;
    public bool isActive = true;
    #endregion

    #region 组件引用
    //public SpriteRenderer spriteRenderer;
    public Image image;
    private CircleCollider2D noteCollider;
    #endregion

    #region 特效参数
    [SerializeField] private GameObject perfectEffect;
    [SerializeField] private GameObject greatEffect;
    [SerializeField] private GameObject normalEffect;
    public GameObject missEffect;
    public GameObject tapHitEffectPrefab;
    [SerializeField] public Sprite miss;
    [SerializeField] public Sprite original;
    #endregion

    #region 时间判定系统
    private float _spawnTime;            // 音符生成时间
    public float _expectedHitTime;      // 预期命中时间（到达判定线的时间）
    private const float MissThreshold = 0.2f;
    #endregion

    protected bool inJudgmentRange = false;
    public bool isMissed = false;

    /*
    #region 持续下落参数
    public float continueFallTime = 0.2f;
    private float fallTimer = 0.0f; // 用于计时
    private bool hasReachedTarget = false;
    #endregion

    // Hold类型专用
    private float holdDuration;
    private float holdStartTime;
    private bool isHolding = false;
    */

    void Awake()
    {
        //gameObject.tag = "Note";
        image =GetComponent<Image>();
        noteCollider = GetComponent<CircleCollider2D>();
        if(image != null) 
            original=image.sprite;

        // 自动调整碰撞体大小
        RectTransform rect = GetComponent<RectTransform>();
        CircleCollider2D collider = GetComponent<CircleCollider2D>();
        if (collider != null)
        {
            collider.radius = Mathf.Max(rect.sizeDelta.x, rect.sizeDelta.y) / 2;
        }
    }
    public void OnEnable() => DataTransfer.activeNotes.Add(this);
    private void OnDisable() => DataTransfer.activeNotes.Remove(this);

    // =======================
    // 音符移动
    // =======================

    // 初始化音符参数
    public virtual void InitializeNote(float speed, bool isVertical, int beginIndex, int endIndex, float beginTime, float endTime)
    {
        Speed = speed;
        IsVertical = isVertical;
        BeginIndex = beginIndex;
        EndIndex = endIndex;
        BeginTime = beginTime;
        EndTime = endTime;

        _spawnTime = Time.time;

        _expectedHitTime = _spawnTime + DataTransfer.controller.noteFallDuration;

        //Debug.Log($"音符初始化: Speed={Speed}, IsVertical={IsVertical}, 起始位置={startPosition}, 目标位置={targetPosition}");

        SetStartPosition(beginIndex);
        CalculateMovement();
        ResetNote();
        OnNoteHit += DataTransfer.controller.JudgeNoteAdapter;
    }

    private void SetStartPosition(int index)
    {
        RectTransform rectTransform = GetComponent<RectTransform>();
        Vector2 spawnPos = DataTransfer.controller.CalculateSpawnPosition(index);


        // 调试日志
        //Debug.Log($"音符{index}初始位置: {spawnPos} (IsVertical={IsVertical})");
    }

    // 计算移动路径
    void CalculateMovement()
    {
        RectTransform rectTransform = GetComponent<RectTransform>();
        startPosition = rectTransform.anchoredPosition;
        targetPosition = CalculateTargetPosition();
        journeyLength = Vector3.Distance(startPosition, targetPosition);
        startTime = Time.time;

        //Debug.Log($"路径计算: start={startPosition}, target={targetPosition}, 总长={journeyLength}");
    }

    // 根据类型计算目标位置（滑动类音符需重写）
    protected virtual Vector3 CalculateTargetPosition()
    {
        gameController controller = DataTransfer.controller;
        RectTransform rectTransform = GetComponent<RectTransform>();

        if (IsVertical)
        {
            // 竖直轨道：Y从起始位置到终点，X保持轨道位置
            return new Vector3(
                rectTransform.anchoredPosition.x,
                controller.verticalEndY,
                0
            );
        }
        else
        {
            // 水平轨道：X从起始位置到终点，Y保持轨道位置
            return new Vector3(
                controller.horizontalEndX,
                rectTransform.anchoredPosition.y,
                0
            );
        }
    }

    public void Update()
    {
        if (DataTransfer.isPaused || !isActive) return;

        UpdateMovement();

        // 检测是否进入/离开判定区间
        RectTransform rectTransform = GetComponent<RectTransform>();
        float distanceToLine = IsVertical ?
            Mathf.Abs(rectTransform.anchoredPosition.y - DataTransfer.controller.verticalJudgeLineY) :
            Mathf.Abs(rectTransform.anchoredPosition.x - DataTransfer.controller.horizontalJudgeLineX);

        float judgmentRange;
        if (Type=="double") judgmentRange = DataTransfer.GameParams.doubleJudgmentRange;
        else judgmentRange = DataTransfer.GameParams.sigleJudgmentRange;

        //Debug.Log(inJudgmentRange);
        if (!inJudgmentRange && distanceToLine <= judgmentRange)
        {
            EnterJudgmentRange();
        }
        else if (inJudgmentRange && distanceToLine > judgmentRange)
        {
            ExitJudgmentRange();
        }

        CheckAutoMiss();

        if (isMissed && IsOutOfScreen())
        {
            ReturnToPool();
        }
    }

    // 进入判定区间
    protected virtual void EnterJudgmentRange()
    {
        inJudgmentRange = true;
        DataTransfer.activeNotes.Add(this);
        // 调试信息：显示当前音符位置与判定线的距离
        float distanceToLine = IsVertical ?
            Mathf.Abs(transform.position.y - DataTransfer.controller.verticalJudgeLineY) :
            Mathf.Abs(transform.position.x - DataTransfer.controller.horizontalJudgeLineX);
        Debug.Log($"音符进入判定区间: {Type} at {transform.position}, 距离判定线: {distanceToLine:F2}px");
    }

    // 离开判定区间
    protected virtual void ExitJudgmentRange()
    {
        inJudgmentRange = false;
        DataTransfer.activeNotes.Remove(this);
        if (!isMissed)
        {
            HandleMiss();
        }
    }

    // 根据移动类型更新位置
    public void UpdateMovement()
    {
        //Debug.Log($"UpdateMovement调用: isActive={isActive}, journeyLength={journeyLength}, Speed={Speed}");
        if (DataTransfer.isPaused) return;

        if (journeyLength > 0)
        {
            float distCovered = (DataTransfer.isPaused ? 0 : (Time.time - startTime)) * Speed;
            float fraction = distCovered / journeyLength;
            //transform.position = Vector3.Lerp(startPosition, targetPosition, fraction);

            RectTransform rectTransform = GetComponent<RectTransform>();
            rectTransform.anchoredPosition =
                Vector3.Lerp(startPosition, targetPosition, fraction);

            // 调试输出
            //Debug.Log($"Moving: {transform.position}, Fraction: {fraction}");
            if (fraction >= 1f)
            {
                Debug.Log("移动完成，自动Miss");
                HandleMiss();
            }
        }
        else
        {
            if (Speed > 0)
            {
                transform.Translate(
                    IsVertical ? Vector3.left * Speed * Time.deltaTime :
                    Vector3.down * Speed * Time.deltaTime
                );
            }
            else
            {
                Debug.Log("speed<=0");
            }
        }
    }

    // 检测是否超出屏幕范围（自动Miss）
    public void CheckAutoMiss()
    {
        gameController controller = DataTransfer.controller;
        if (IsVertical)
        {
            // 竖直轨道：Y坐标低于判定线时Miss
            if (transform.position.y < controller.verticalJudgeLineY)
            {
                //Debug.Log($"竖直越界: Y={transform.position.y} < 判定线Y={controller.verticalJudgeLineY}");
                HandleMiss();
            }
        }
        else
        {
            // 水平轨道：X坐标超过判定线时Miss
            if (transform.position.x > controller.horizontalJudgeLineX)
            {
                //Debug.Log($"水平越界: X={transform.position.x} > 判定线X={controller.horizontalJudgeLineX}");
                HandleMiss();
            }
        }
    }

    // =======================
    // 音符回收
    // =======================
    protected void ReturnToPool()
    {
        //if (IsOutOfScreen())
        //{
        noteCollider.enabled = true;
        image.sprite = original;
        isActive = true;
        isMissed = false;
  
        gameObject.SetActive(false);
        //}
    }

    public void ResetNote()
    {
        if(image==null)
            image = GetComponent<Image>();
        image.sprite = original; 
        
        transform.localScale =new Vector3(3f,3f,3f);

        if (noteCollider == null)
            noteCollider = GetComponent<CircleCollider2D>();
        noteCollider.enabled = true;
        isActive = true;
        isMissed = false;

        SetStartPosition(BeginIndex);
        transform.position = startPosition;
    }

    // =======================
    // 判定逻辑（需子类实现）
    // =======================

    // 检测输入是否命中
    public virtual bool CheckHit(Vector2 inputPos, TouchPhase phase)
    {
        Debug.Log(name+"CheckHit");
        if (isMissed) return false;
        Debug.Log(name + "CheckHit1");

        //if (!inJudgmentRange) return false; 
        //Debug.Log(name + "CheckHit2");

        RectTransform rectTransform = GetComponent<RectTransform>();
        //Vector2 notePos = rectTransform.anchoredPosition;

        Vector2 notePos = transform.position;

        // 计算点击位置与音符的距离
        float distance = Vector2.Distance(inputPos, notePos);
        float hitRadius = Mathf.Max(rectTransform.sizeDelta.x, rectTransform.sizeDelta.y) / 2;

        if (Type == "double")
        {
            hitRadius = 60;
        }

        Debug.Log($"音符位置: {notePos}, 点击位置: {inputPos}, 距离: {distance}, 半径: {hitRadius}");

        // 基础距离判定
        return distance <= hitRadius;
    }

    // 处理命中逻辑
    public virtual void HandleHit() {
        //// 显示点击特效
        //if (tapHitEffectPrefab != null)
        //{
        //    // 确保 Canvas 存在
        //    if (DataTransfer.controller.canvas != null)
        //    {
        //        RectTransform rectTransform = GetComponent<RectTransform>();
        //        Vector3 screenPosition = rectTransform.position;
        //        Debug.Log("screenPosition" + screenPosition);
                
        //        Vector3 effectPosition = new Vector3(screenPosition.x-40f, screenPosition.y+180f, screenPosition.z-1);
        //        Debug.Log("effectPosition " + effectPosition);
        //        GameObject effectInstance = Instantiate(tapHitEffectPrefab, effectPosition, Quaternion.identity, DataTransfer.controller.canvas.transform);
        //        effectInstance.SetActive(true);

        //        // 1 秒后销毁效果
        //        Destroy(effectInstance, 0.4f);
        //    }
        //}

        Debug.Log("命中了"+this.gameObject.name);
        // 触发命中事件
        float timeDiff = CalculateTimingAccuracy();
        OnNoteHit?.Invoke(this, timeDiff);

        JudgmentType judgment = GetJudgmentType(timeDiff);
        DataTransfer.controller.JudgeNote(this, judgment, timeDiff);

        

        // 仅禁用而非立即回收
        gameObject.SetActive(false);
        DataTransfer.activeNotes.Remove(this);
    }

    // 处理Miss逻辑
    public virtual void HandleMiss()
    {
        if (isMissed) return;
        isMissed = true;

        Debug.Log($"音符Miss: 类型={Type}, 当前位置={transform.position}, 时间={Time.time}");

        //if (noteCollider == null)
        //    noteCollider = GetComponent<CircleCollider2D>();
        //if (image == null)
        //    image = GetComponent<Image>();

        noteCollider.enabled = false;
        if(image!=null)
            image.sprite = miss;

        if (image.sprite == miss)
        {
            // 保存原始缩放比例
            Vector3 originalScale = transform.localScale;

            if (Type == "tap"|| Type == "flick")
            {
                
                // 设置新的缩放比例
                transform.localScale = new Vector3(
                    originalScale.x * 2f,
                    originalScale.y * 2f,
                    originalScale.z
                );
            }
            else if(Type == "double")
            {
                // 设置新的缩放比例
                transform.localScale = new Vector3(
                    originalScale.x * 1.7f,
                    originalScale.y * 1.7f,
                    originalScale.z
                );
            }
        }

        OnNoteMiss?.Invoke(this);
        DataTransfer.controller.HandleNoteMiss(this);
    }

    // 检测是否超出屏幕
    public bool IsOutOfScreen()
    {
        if (DataTransfer.controller == null)
            return false;

        Rect canvasBounds = DataTransfer.controller.GetCanvasBounds();
        Vector2 notePos = transform.localPosition;
        float buffer = 50f;

        if (IsVertical)
        {
            return notePos.y < canvasBounds.yMin - buffer;
        }
        else
        {
            return notePos.x > canvasBounds.xMax + buffer;
        }
    }


    // =======================
    // 特效管理
    // =======================
    protected void EnqueueJudgment()
    {
        float timeDiff = CalculateTimingAccuracy();
        JudgmentType judgmentType = GetJudgmentType(timeDiff);
        DataTransfer.JudgmentData data = new DataTransfer.JudgmentData
        {
            note = this,
            judgmentType = judgmentType,
            timeDiff = timeDiff,
            position = transform.position
        };
        DataTransfer.judgmentQueue.Enqueue(data);
    }

    // 获取判定等级
    public JudgmentType GetJudgmentType(float timeDiff)
    {
        float absDiff = Mathf.Abs(timeDiff);

        if (absDiff <= DataTransfer.GameParams.PerfectThreshold)
            return JudgmentType.Perfect;
        if (absDiff <= DataTransfer.GameParams.GreatThreshold)
            return JudgmentType.Great;
        if (absDiff <= DataTransfer.GameParams.NormalThreshold)
            return JudgmentType.Normal;
        return JudgmentType.Miss;
    }

    // 显示判定特效
    public void ShowJudgmentEffect(float accuracy)
    {
        GameObject effectPrefab = GetEffectPrefab(accuracy);
        if (effectPrefab != null)
        {
            Instantiate(effectPrefab, transform.position, Quaternion.identity);
        }
    }

    // 获取对应特效预制体
    GameObject GetEffectPrefab(float accuracy)
    {
        if (accuracy <= DataTransfer.GameParams.PerfectThreshold)
            return perfectEffect;
        if (accuracy <= DataTransfer.GameParams.GreatThreshold)
            return greatEffect;
        return normalEffect;
    }

    public void ShowMissEffect()
    {
        if(image==null)
            image = GetComponent<Image>();
        image.sprite = miss;
    }

    // 计算水平轨道坐标（古筝/琵琶用）
    protected float GetHorizontalPosition(int index)
    {
        int maxLanes = DataTransfer.controller.GetMaxLanes();
        return Mathf.Lerp(-8f, 8f, (float)index / maxLanes);
    }

    // 计算垂直轨道坐标（二胡/箫用）
    protected float GetVerticalPosition(int index)
    {
        int maxLanes = DataTransfer.controller.GetMaxLanes();
        return Mathf.Lerp(10f, -10f, (float)index / maxLanes);
    }

    // 计算时间差（单位：秒）
    public float CalculateTimingAccuracy()
    {
        float hitTime = Time.time;       // 实际命中时间
        //return Mathf.Abs(hitTime - BeginTime);

        return Mathf.Abs(hitTime - _expectedHitTime);
       
    }

    /*
     void Start()
    {
        startTime = Time.time;
        InitializeMovement();
    }

    // 初始化运动参数
    void InitializeMovement()
    {
        if (isVertical)// 竖直方向乐器（二胡/箫）
        {
            startPos = transform.position;
            endPos = new Vector3(targetX, startPos.y, startPos.z);
        }
        else // 水平方向乐器（古筝/琵琶）
        {
            startPos = transform.position;
            endPos = new Vector3(startPos.x, targetY, startPos.z);
        }

        // Drag类型：计算轨道间滑动路径
        if (endIndex != beginIndex)
        {
            float startLane = beginIndex;
            float endLane = endIndex;
            if (isVertical)// 竖直方向滑动：Y轴坐标变化
            {
                startPos.y = Mathf.Lerp(10, -10, startLane / GetMaxLanes());
                endPos.y = Mathf.Lerp(10, -10, endLane / GetMaxLanes());
            }
            else// 水平方向滑动：X轴坐标变化
            {
                startPos.x = Mathf.Lerp(-8, 8, startLane / GetMaxLanes());
                endPos.x = Mathf.Lerp(-8, 8, endLane / GetMaxLanes());
            }
        }
        journeyLength = Vector3.Distance(startPos, endPos);
    }

    // 根据乐器类型获取最大轨道数
    int GetMaxLanes()
    {
        switch (DataTransfer.controller.selectedInstrument)
        {
            case gameController.Instrument.Guzheng: return 13;
            case gameController.Instrument.Pipa: return 4;
            case gameController.Instrument.Erhu: return 6;
            case gameController.Instrument.Xiao: return 5;
            default: return 1;
        }
    }
    void Update()
    {
        
        // 计算音符的当前位置
        float newY = transform.position.y - speed * DataTransfer.deltaTime;

        //停止下落
        if (newY <= targetY)
        {
            newY = targetY;
            Destroy(gameObject); 
        }

        // 更新音符的位置
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
   

        // 如果还没有到达目标位置
        if (!hasReachedTarget)
        {
            float newY = transform.position.y - speed * DataTransfer.deltaTime;

            // 检查是否到达目标位置
            if (newY <= targetY)
            {
                newY = targetY; // 确保音符不会下落过头
                hasReachedTarget = true; // 标记已到达目标位置
            }

            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }
        else
        {
            // 如果已经到达目标位置，继续下落0.2秒
            fallTimer += DataTransfer.deltaTime;

            // 在继续下落的0.2秒内，音符继续以原速度下落
            if (fallTimer < continueFallTime)
            {
                float newY = transform.position.y - speed * DataTransfer.deltaTime;
                transform.position = new Vector3(transform.position.x, newY, transform.position.z);
            }
            else
            {
                // 0.2秒后销毁音符
                Destroy(gameObject);
            }

        }
         
    }
    */

}
