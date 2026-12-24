using UnityEngine;

/// <summary>
/// Lab_DS3 互锁门（076-interlocked-door-pair，进门 x≈-2.10 / 出门 x≈-3.32，中间为消毒缓冲间）：
/// 1) 从外侧靠近任一扇门（1.8m 内）→ 该门沿 z 轴滑开；
/// 2) 玩家走进中间消毒室 → 身后的门自动关闭（互锁）；
/// 3) 等待 2 秒 → 对面的门自动滑开；
/// 4) 玩家离开到门外 2m 以外 → 该门关闭，复位等待下一次靠近。
/// </summary>
public class InterlockDoorController : MonoBehaviour
{
    const float SlideTime = 0.45f;
    const float WaitTime = 2.0f;
    const float SlideDist = 0.95f;
    const float ApproachDist = 1.8f;
    const float FarDist = 2.0f;

    enum Phase { Idle, Opening, Open, Closing, Waiting }
    Phase phase = Phase.Idle;
    int cur = -1;
    int next = -1;
    int autoAfterClose;
    float timer;
    bool wasInChamber;

    Transform player;
    readonly Transform[] groups = new Transform[2];   // 0=door-lock-in(进) 1=door-lock-out(出)
    readonly Vector3[] groupBase = new Vector3[2];
    readonly float[] doorX = new float[2];
    readonly float[] slideZ = new float[2];
    readonly float[] open = new float[2];

    void Awake()
    {
        Locate();
    }

    void Locate()
    {
        Transform pair = null;
        foreach (var t in FindObjectsOfType<Transform>(true))
        {
            if (t.name != "076-interlocked-door-pair") continue;
            var a = t.Find("door-lock-in");
            var b = t.Find("door-lock-out");
            if (a != null && b != null) { pair = t; break; }
        }
        if (pair == null)
        {
            Debug.LogWarning("[InterlockDoor] 076-interlocked-door-pair not found");
            return;
        }
        groups[0] = pair.Find("door-lock-in");
        groups[1] = pair.Find("door-lock-out");
        for (int d = 0; d < 2; d++)
        {
            groupBase[d] = groups[d].position;
            Transform leaf = null;
            foreach (Transform ch in groups[d])
            {
                if (ch.name.StartsWith("grey")) { leaf = ch; break; }
            }
            if (leaf == null && groups[d].childCount > 0) leaf = groups[d].GetChild(0);
            doorX[d] = leaf != null ? leaf.position.x : groups[d].position.x;
            slideZ[d] = d == 0 ? -SlideDist : SlideDist;   // 两扇门朝相反方向滑入两侧
        }
        Debug.Log("[InterlockDoor] ready: inX=" + doorX[0].ToString("F2") + " outX=" + doorX[1].ToString("F2"));
    }

    bool InChamber(float px, float pz)
    {
        if (groups[0] == null || groups[1] == null) return false;
        float lo = Mathf.Min(doorX[0], doorX[1]);
        float hi = Mathf.Max(doorX[0], doorX[1]);
        return px > lo + 0.10f && px < hi - 0.10f && Mathf.Abs(pz) < 0.62f;
    }

    void Update()
    {
        if (groups[0] == null || groups[1] == null) return;
        if (player == null)
        {
            var go = GameObject.Find("FPSController");
            if (go != null) player = go.transform;
        }
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (player != null) Tick(dt);
        ApplyVisual();
    }

    void Tick(float dt)
    {
        float px = player.position.x;
        float pz = player.position.z;
        bool inChamber = InChamber(px, pz);
        bool nearLane = Mathf.Abs(pz) < 0.85f;

        switch (phase)
        {
            case Phase.Idle:
                // 进门外侧：门的 +x 方向（出生点/主实验室一侧）
                if (nearLane && doorX[0] > doorX[1] && px > doorX[0] + 0.12f && px < doorX[0] + ApproachDist)
                { cur = 0; phase = Phase.Opening; break; }
                // 出门外侧：门的 -x 方向（房间另一侧）
                if (nearLane && px < doorX[1] - 0.12f && px > doorX[1] - ApproachDist)
                { cur = 1; phase = Phase.Opening; break; }
                break;

            case Phase.Opening:
                open[cur] = Mathf.MoveTowards(open[cur], 1f, dt / SlideTime);
                if (open[cur] >= 1f) phase = Phase.Open;
                break;

            case Phase.Open:
                if (inChamber && !wasInChamber)
                { phase = Phase.Closing; autoAfterClose = 1; }   // 刚走进消毒室 → 关门
                else if (Mathf.Abs(pz) > 1.6f
                         || (cur == 0 && px > doorX[0] + FarDist)
                         || (cur == 1 && px < doorX[1] - FarDist))
                { phase = Phase.Closing; autoAfterClose = 0; }   // 走远了 → 关门复位
                break;

            case Phase.Closing:
                open[cur] = Mathf.MoveTowards(open[cur], 0f, dt / SlideTime);
                if (open[cur] <= 0f)
                {
                    if (autoAfterClose == 1 && InChamber(px, pz))
                    { next = 1 - cur; timer = 0f; phase = Phase.Waiting; }  // 关门完成 → 等对面开
                    else phase = Phase.Idle;
                }
                break;

            case Phase.Waiting:
                timer += dt;
                if (timer >= WaitTime) { cur = next; phase = Phase.Opening; }
                break;
        }
        wasInChamber = inChamber;
    }

    void ApplyVisual()
    {
        for (int d = 0; d < 2; d++)
        {
            if (groups[d] == null) continue;
            float e = open[d];
            e = e * e * (3f - 2f * e);   // smoothstep
            groups[d].position = groupBase[d] + Vector3.forward * (slideZ[d] * e);
        }
    }
}
