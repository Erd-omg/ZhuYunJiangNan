using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using static DataTransfer;

// 输入控制器
public class TouchInput : MonoBehaviour
{
    /*
    //提示线（预制体）
    public GameObject touchLineX;
    public GameObject touchLineY;

    List<float> tap = new List<float>();//点击
    List<float> touch = new List<float>();//长按
    List<float> flick = new List<float>();//滑动
    List<float> lastTouch = new List<float>();

    List<GameObject> touchPositions = new List<GameObject>();

    public bool useYCoordinate = false;
    */

    
    /*
    void Update()
    {
        clearTouchData();
        GetTouchData();
        GetmouseData();
        ShowTouchPositions();
    }

    void clearTouchData()
    {
        lastTouch=new List<float>(touch);
        touch.Clear();
        tap.Clear();
        flick.Clear();
    }

    void GetTouchData()
    {
        foreach (Touch finger in Input.touches)
        {
            Ray ray = Camera.main.ScreenPointToRay(finger.position);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                float position = useYCoordinate ? hit.point.y : hit.point.x;
                //点击
                if (finger.phase == TouchPhase.Began)
                {
                    tap.Add(position);
                }
                //长按
                touch.Add(position);
                //滑动
                if (!lastTouch.Contains(position) && finger.phase == TouchPhase.Moved)
                {
                    flick.Add(position);
                }
            }
        }
    }

    void GetmouseData()
    {
        Ray ray1 = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D hit1 = Physics2D.Raycast(ray1.origin, ray1.direction);
        if (hit1.collider != null)
        {
            float position = useYCoordinate ? hit1.point.y : hit1.point.x;
            if (Input.GetMouseButton(0))
            {
                tap.Add(position);
                lastTouch.Clear();
                lastTouch.Add(position);
            }

            if (Input.GetMouseButton(0))
            {
                touch.Add(position);

                // 检测滑动
                if (lastTouch.Count > 0)
                {
                    float distance = Mathf.Abs(position - lastTouch[0]);
                    if (distance > 0.1f) // 滑动距离阈值
                    {
                        flick.Add(position);
                        Debug.Log("You flicked me");
                    }
                }
            }
        }

    }

    void ShowTouchPositions()
    {
        GameObject touchLine = useYCoordinate ? touchLineY : touchLineX;
        for (int i = 0; i < touch.Count; i++)
        {
            if (i == touchPositions.Count)
            {
                GameObject obj = Instantiate(touchLine, new Vector3(0, 0,-1f), Quaternion.identity);
                touchPositions.Add(obj);
            }

            //物体的坐标是只读的
            Vector3 pos = touchPositions[i].transform.position;
            pos.x = useYCoordinate ? 0 : touch[i]; 
            pos.y = useYCoordinate ? touch[i] : 0;
            touchPositions[i].transform.position = pos;
        }
        while (touchPositions.Count > touch.Count)
        {
            Destroy(touchPositions[touchPositions.Count - 1]);
            touchPositions.RemoveAt(touchPositions.Count - 1);
        }
    }

    void JudgeNote()
    {
        for (int i = 0; i < DataTransfer.tapJudgeList.Count; i++)
        {
            for (int j = 0; j < tap.Count; j++)
            {
                if (DataTransfer.tapJudgeList[i].JudgeNote(tap[j]))
                {
                    tap.Remove(tap[j]);
                }
            }
        }
        for (int i = 0; i < DataTransfer.dragJudgeList.Count; i++)
        {
            for (int j = 0; j < touch.Count; j++)
            {
                if (DataTransfer.dragJudgeList[i].JudgeNote(touch[j]))
                {
                    touch.Remove(touch[j]);
                }
            }
        }
        for (int i = 0; i < DataTransfer.flickJudgeList.Count; i++)
        {
            for (int j = 0; j < flick.Count; j++)
            {
                if (DataTransfer.flickJudgeList[i].JudgeNote(flick[j]))
                {
                    flick.Remove(flick[j]);
                }
            }
        }
        for (int i = 0; i < DataTransfer.headJudgeList.Count; i++)
        {
            for (int j = 0; j < tap.Count; j++)
            {
                if (DataTransfer.headJudgeList[i].HeadJudge(tap[j]))
                {
                    tap.Remove(tap[j]);
                }
            }
        }
        for (int i = 0; i < DataTransfer.holdingJudgeList.Count; i++)
        {
            for (int j = 0; j < touch.Count; j++)
            {
                if (DataTransfer.holdingJudgeList[i].HoldingJudge(touch[j]))
                {
                    touch.Remove(touch[j]);
                }
            }
        }
    }
    */

  
    // 提示线配置
    [Header("Touch Indicators")]
    [SerializeField] private GameObject horizontalIndicatorPrefab; // X轴方向提示线
    [SerializeField] private GameObject verticalIndicatorPrefab;   // Y轴方向提示线
    [SerializeField] private float indicatorZPosition = -1f;       // Z轴位置
    [SerializeField] private float flickThreshold = 0.1f;          // 滑动判定阈值
    public GameObject canvas;

    // 输入跟踪
    private readonly List<Vector2> activeTouches = new List<Vector2>();
    private readonly List<GameObject> touchIndicators = new List<GameObject>();

    void Update()
    {
        if (DataTransfer.isPaused) return;

        //activeTouches.Clear();// 清空触摸数据
        //ProcessInputSources();
        //foreach (Vector2 touchPos in activeTouches)
        //{
        //    ProcessNoteJudgment(touchPos);
        //}

        // 处理触摸输入
        foreach (Touch touch in Input.touches)
        {
            ProcessNoteJudgment(touch.position, touch.phase);
            UpdateActiveTouches(touch.position, touch.phase);
        }

        //处理鼠标输入
        //if (Input.GetMouseButtonDown(0))
        //{
        //    ProcessNoteJudgment(Input.mousePosition, TouchPhase.Began);
        //    UpdateActiveTouches(Input.mousePosition, TouchPhase.Began);
        //}
        //else if (Input.GetMouseButton(0))
        //{
        //    ProcessNoteJudgment(Input.mousePosition, TouchPhase.Moved);
        //    UpdateActiveTouches(Input.mousePosition, TouchPhase.Moved);
        //}
        //else if (Input.GetMouseButtonUp(0))
        //{
        //    ProcessNoteJudgment(Input.mousePosition, TouchPhase.Ended);
        //    UpdateActiveTouches(Input.mousePosition, TouchPhase.Ended);
        //}

        //UpdateTouchIndicators();
        ProcessJudgmentQueue();
    }

    // 更新活动触摸数据
    void UpdateActiveTouches(Vector2 position, TouchPhase phase)
    {
        switch (phase)
        {
            case TouchPhase.Began:
                activeTouches.Add(position);
                break;
            case TouchPhase.Moved:
                if (activeTouches.Count > 0)
                    activeTouches[activeTouches.Count - 1] = position;
                break;
            case TouchPhase.Ended:
                if (activeTouches.Count > 0)
                    activeTouches.RemoveAt(activeTouches.Count - 1);
                break;
        }
    }

    //====================================
    // 处理所有输入源（移动端触摸+PC端鼠标）
    //====================================

    //void ProcessInputSources()
    //{
    //    ProcessMobileTouches();
    //    ProcessMouseInput();
    //}

    //// 移动端触摸输入
    //void ProcessMobileTouches()
    //{
    //    foreach (Touch touch in Input.touches)
    //    {
    //        PointerEventData pointerData = new PointerEventData(EventSystem.current)
    //        {
    //            position = touch.position
    //        };

    //        List<RaycastResult> results = new List<RaycastResult>();
    //        EventSystem.current.RaycastAll(pointerData, results);

    //        foreach (RaycastResult result in results)
    //        {
    //            Debug.Log("Touched UI element: " + result.gameObject.name);
    //            HandleUIElementInteraction(touch.phase, touch.position, result.gameObject);
                
    //        }
    //        //Ray ray = Camera.main.ScreenPointToRay(touch.position);
    //        //RaycastHit hit;
    //        //if (Physics.Raycast(ray, out hit))
    //        //{
    //        //    Vector2 touchPos = new Vector2(hit.point.x, hit.point.y);
    //        //    HandleTouchPhase(touch.phase, touchPos);
    //        //    CheckNoteInteraction(touchPos);
    //        //}
    //        ////Vector2 touchPos = Camera.main.ScreenToWorldPoint(touch.position);
    //        ////HandleTouchPhase(touch.phase, touchPos);

    //        ////CheckNoteInteraction(touchPos);
    //    }
    //}

    //// PC端鼠标输入（后期记得删）
    //void ProcessMouseInput()
    //{
    //    if (Input.GetMouseButton(0))
    //    {
    //        Vector2 mousePos = Input.mousePosition;
    //        ProcessNoteJudgment(mousePos);

    //        // 更新触摸指示器
    //        if (activeTouches.Count == 0) activeTouches.Add(mousePos);
    //        else activeTouches[0] = mousePos;
    //    }
    //    else if (activeTouches.Count > 0)
    //    {
    //        activeTouches.Clear();
    //    }
    //    //if (Input.GetMouseButtonDown(0) || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
    //    //{
    //    //    PointerEventData pointerData = new PointerEventData(EventSystem.current)
    //    //    {
    //    //        position = Input.mousePosition
    //    //    };

    //    //    List<RaycastResult> results = new List<RaycastResult>();
    //    //    EventSystem.current.RaycastAll(pointerData, results);

    //    //    foreach (RaycastResult result in results)
    //    //    {

    //    //        Debug.Log("Clicked UI element: " + result.gameObject.name);
    //    //        TouchPhase phase = Input.GetMouseButtonDown(0) ? TouchPhase.Began :
    //    //                               Input.GetMouseButtonUp(0) ? TouchPhase.Ended : TouchPhase.Moved;
    //    //        HandleUIElementInteraction(phase, Input.mousePosition, result.gameObject);

    //    //    }

    //    //}

    //}

    // 处理 UI 元素的交互
   
    //void HandleUIElementInteraction(TouchPhase phase, Vector2 position, GameObject uiElement)
    //{
    //    switch (phase)
    //    {
    //        case TouchPhase.Began:
    //            activeTouches.Add(position);
    //            //DetectFlickGesture(position);
    //            GameObject indicator = CreateNewIndicator();
    //            touchIndicators.Add(indicator);
    //            UpdateIndicatorPosition(indicator, position);
    //            //HandleUIElementClick(uiElement);

    //            //if (uiElement.CompareTag("Note"))
    //            //{
    //            //    NoteControl noteControl = uiElement.GetComponent<NoteControl>();
    //            //    if (noteControl != null)
    //            //    {
    //            //        float timeDiff = noteControl.CalculateTimingAccuracy();
    //            //        JudgmentType judgmentType = noteControl.GetJudgmentType(timeDiff);
    //            //        DataTransfer.controller.JudgeNote(noteControl, judgmentType, timeDiff);
    //            //    }
    //            //}

    //            break;

    //        case TouchPhase.Moved:
    //            UpdateExistingTouch(position);
    //            DetectFlickGesture(position);
    //            //HandleUIElementDrag(uiElement, position);
                
    //            if (touchIndicators.Count > 0)
    //            {
    //                UpdateIndicatorPosition(touchIndicators[touchIndicators.Count - 1], position);
    //            }

    //            //// 检测是否触摸到音符
    //            //if (uiElement.CompareTag("Note"))
    //            //{
    //            //    NoteControl noteControl = uiElement.GetComponent<NoteControl>();
    //            //    if (noteControl != null)
    //            //    {
    //            //        float timeDiff = noteControl.CalculateTimingAccuracy();
    //            //        JudgmentType judgmentType = noteControl.GetJudgmentType(timeDiff);
    //            //        DataTransfer.controller.JudgeNote(noteControl, judgmentType, timeDiff);
    //            //    }
    //            //}

    //            break;

    //        case TouchPhase.Ended:
    //            //activeTouches.Remove(position);
    //            //HandleUIElementRelease(uiElement, position);
    //            if (activeTouches.Count > 0)
    //            {
    //                activeTouches.RemoveAt(activeTouches.Count - 1);
    //            }
    //            if (touchIndicators.Count > 0)
    //            {
    //                Destroy(touchIndicators[touchIndicators.Count - 1]);
    //                touchIndicators.RemoveAt(touchIndicators.Count - 1);
    //            }
    //            break;
    //    }
    //}


    // 更新持续触摸的位置
    //void UpdateExistingTouch(Vector2 newPosition)
    //{
    //    if (activeTouches.Count > 0)
    //    {
    //        activeTouches[activeTouches.Count - 1] = newPosition;
    //    }
    //}

    //====================================
    // 音符交互检测
    //====================================
   
    void ProcessNoteJudgment(Vector2 inputPos, TouchPhase phase)
    {
        //Debug.Log($"处理输入: {inputPos}, 阶段: {phase}");
        // 使用UI事件系统检测
        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = inputPos;

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        // 存储命中的音符
        List<NoteControl> hitNotes = new List<NoteControl>();
        foreach (var result in results)
        {
            Debug.Log(result.gameObject.name);
            NoteControl note = result.gameObject.GetComponent<NoteControl>();
            if (note != null)
            {
                hitNotes.Add(note);
                Debug.Log("已添加");
            }
            else
            {
                Debug.Log("没有NoteControl");
            }
            
        }

        // 如果没有命中音符，直接返回
        if (hitNotes.Count == 0)
        {
            Debug.Log("没有命中任何音符");
            return;
        }

        // 按照音符类型优先级排序：Tap > DoubleTap > Flick > Drag > Hold
        hitNotes.Sort((a, b) =>
        {
            int GetPriority(NoteControl n)
            {
                if (n is TapControl && n.Type != "double") return 0;
                if (n.Type == "double") return 1;
                if (n is FlickControl) return 2;
                if (n is DragControl) return 3;
                if (n is HoldControl) return 4;
                return 5;
            }
            return GetPriority(a) - GetPriority(b);
        });

        // 处理每个音符的判定
        foreach (NoteControl note in hitNotes)
        {
            bool hitResult = note.CheckHit(inputPos, phase);

            // 如果命中成功，处理判定并跳出循环
            if (hitResult)
            {
                EnqueueJudgment(note);
                Debug.Log($"命中音符: {note.Type}");
                return; // 一次触摸只判定一个音符
            }
        }    

        //Debug.Log($"检测到{results.Count}个UI元素");
        //foreach (var r in results)
        //{
        //    Debug.Log(r.gameObject.name);
        //}
    }

    //void ProcessNoteJudgment(Vector2 inputPos)
    //{
    //    // 创建临时列表防止修改原始集合
    //    var notesToCheck = new List<NoteControl>(DataTransfer.activeNotes);

    //    // 按距离排序（最近的优先）
    //    notesToCheck.Sort((a, b) =>
    //        Vector2.Distance(a.transform.position, inputPos)
    //        .CompareTo(Vector2.Distance(b.transform.position, inputPos))
    //    );

    //    foreach (NoteControl note in notesToCheck)
    //    {
    //        // 检测碰撞或坐标范围
    //        if (note.CheckHit(inputPos))
    //        {
    //            // 成功判定后移除触摸点
    //            activeTouches.Remove(inputPos);
    //            ProcessJudgmentQueue();

    //            // 单个触控点只匹配一个音符
    //            return;
    //        }
    //    }
    //}

    // 将判定结果加入队列（包含精度和位置）
    void EnqueueJudgment(NoteControl note)
    {
        // 从音符对象获取时间差和判定类型
        float timeDiff = note.CalculateTimingAccuracy();
        JudgmentType judgmentType = note.GetJudgmentType(timeDiff);
        Debug.Log($"时间差: {timeDiff}, 判定类型: {judgmentType}");

        // 构建判定数据
        DataTransfer.JudgmentData data = new DataTransfer.JudgmentData
        {
            note = note,
            judgmentType = judgmentType,
            timeDiff = timeDiff,
            position = note.transform.position
        };

        // 入队
        DataTransfer.judgmentQueue.Enqueue(data);
    }

    //====================================
    // 判定队列处理
    //====================================
    void ProcessJudgmentQueue()
    {
        while (DataTransfer.judgmentQueue.Count > 0)
        {
            DataTransfer.JudgmentData data = DataTransfer.judgmentQueue.Dequeue();
            DataTransfer.controller.JudgeNote(
                note: data.note,
                judgmentType: data.judgmentType,
                timeDiff: data.timeDiff
            );
        }
    }

    //====================================
    // 得分和特效管理
    //====================================

    // 根据精度计算得分
    int CalculateScore(float accuracy)
    {
        if (accuracy <= DataTransfer.GameParams.PerfectThreshold)
            return DataTransfer.GameParams.PerfectScore;
        if (accuracy <= DataTransfer.GameParams.GreatThreshold)
            return DataTransfer.GameParams.GreatScore;
        return DataTransfer.GameParams.NormalScore;
    }

    // 显示判定特效
    void ShowJudgmentEffect(float accuracy, Vector3 position)
    {
        GameObject effectPrefab = GetEffectPrefab(accuracy);
        if (effectPrefab != null)
        {
            Instantiate(effectPrefab, position, Quaternion.identity);
        }
    }

    // 获取对应特效预制体
    GameObject GetEffectPrefab(float accuracy)
    {
        if (accuracy <= DataTransfer.GameParams.PerfectThreshold)
            return DataTransfer.controller.perfectEffect;
        if (accuracy <= DataTransfer.GameParams.GreatThreshold)
            return DataTransfer.controller.greatEffect;
        return DataTransfer.controller.normalEffect;
    }


    //====================================
    // 触摸位置指示器（后期记得删）
    //====================================
    //void UpdateTouchIndicators()
    //{

    //    // 动态调整提示线数量
    //    while (touchIndicators.Count < activeTouches.Count)
    //    {
    //        GameObject indicator = CreateNewIndicator();
    //        touchIndicators.Add(indicator);
    //    }

    //    // 移除多余提示线
    //    while (touchIndicators.Count > activeTouches.Count)
    //    {
    //        Destroy(touchIndicators[^1]);
    //        touchIndicators.RemoveAt(touchIndicators.Count - 1);
    //    }

    //    // 更新提示线位置
    //    for (int i = 0; i < activeTouches.Count; i++)
    //    {
    //        UpdateIndicatorPosition(touchIndicators[i], activeTouches[i]);
    //    }
    //}

    //// 创建新指示器
    //GameObject CreateNewIndicator()
    //{
    //    GameObject prefab = DataTransfer.controller.IsVerticalInstrument() ?
    //        verticalIndicatorPrefab :
    //        horizontalIndicatorPrefab;

    //    return Instantiate(
    //        prefab,
    //        Vector3.zero,
    //        Quaternion.identity,
    //        canvas.transform
    //    );
    //}

    //// 更新指示器位置
    //void UpdateIndicatorPosition(GameObject indicator, Vector2 touchPos)
    //{
    //    //Vector3 newPos = indicator.transform.position;

    //    //if (DataTransfer.controller.IsVerticalInstrument())
    //    //    newPos.Set(0, touchPos.y, indicatorZPosition);
    //    //else
    //    //    newPos.Set(touchPos.x, 0, indicatorZPosition);
    //    //indicator.transform.position = newPos;

    //    // 将屏幕坐标转换为 Canvas 坐标
    //    RectTransform canvasRect = canvas.GetComponent<RectTransform>();
    //    Vector2 localPos;
    //    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, touchPos, null, out localPos);

    //    indicator.transform.localPosition = new Vector3(localPos.x, localPos.y, indicatorZPosition);
    //}
}
