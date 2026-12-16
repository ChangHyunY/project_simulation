namespace Yawha.Staff
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.AI;
    using Yawha.Core;
    using Yawha.Production;

    // 화면의 직원 한 명. 쉬고 있으면 JobBoard에서 일을 받아 단계(IEnumerator)를 한 프레임씩 진행한다.
    // 단계 안에서 IEnumerator를 yield하면 그 단계를 먼저 끝까지 돌린다 (MoveTo, Work).
    public sealed class Worker : MonoBehaviour
    {
        public const float BaseSpeed = 2.5f;    // 1x에서 초당 m
        public const int CarryLimit = 10;

        private NavMeshAgent agent;
        private Renderer[] renderers;
        private Collider body;
        private Transform visual;
        private readonly Stack<IEnumerator> steps = new();
        private NavMeshPath path;   // 생성자에서 만들면 안 됨 (Unity 예외) → 처음 쓸 때 만든다
        private float idleTimer;

        public StaffMember Member { get; private set; }
        public Job Current { get; private set; }
        public string Status { get; set; } = "쉬는 중";
        public bool MoveOk { get; private set; }
        public bool Hidden { get; private set; }
        public bool Hauling { get; set; }

        public ItemDef CarryItem { get; private set; }
        public int CarryCount { get; private set; }

        public event Action<Worker> JobChanged;

        public static Worker Spawn(StaffMember member, Vector3 at, Transform parent)
        {
            // 루트: 에이전트와 클릭용 콜라이더. 자식 Body: 보이는 캡슐(잘 때 눕힌다)
            var go = new GameObject($"Staff_{member.Name}");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.25f;
            col.height = 1.6f;
            col.center = new Vector3(0f, 0.8f, 0f);

            var bodyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyGo.name = "Body";
            Destroy(bodyGo.GetComponent<Collider>());
            bodyGo.transform.SetParent(go.transform, false);
            bodyGo.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f);
            bodyGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            bodyGo.GetComponent<Renderer>().material.color = member.Color;

            var hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hat.name = "Hat";
            Destroy(hat.GetComponent<Collider>());
            hat.transform.SetParent(bodyGo.transform, false);
            hat.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            hat.transform.localScale = new Vector3(1.1f, 0.12f, 1.1f);
            hat.GetComponent<Renderer>().material.color = UnityEngine.Color.Lerp(member.Color, UnityEngine.Color.black, 0.45f);

            var w = go.AddComponent<Worker>();
            w.Member = member;
            w.body = col;
            w.visual = bodyGo.transform;
            w.renderers = go.GetComponentsInChildren<Renderer>();
            w.agent = go.AddComponent<NavMeshAgent>();
            w.agent.radius = 0.25f;
            w.agent.height = 1.6f;
            w.agent.baseOffset = 0f;
            w.agent.speed = BaseSpeed;
            w.agent.angularSpeed = 720f;
            w.agent.acceleration = 16f;
            w.agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            w.Warp(at);
            return w;
        }

        private void OnDestroy()
        {
            CancelJob();
            foreach (var r in renderers) if (r != null) Destroy(r.material);
        }

        private void Update()
        {
            var tm = TimeManager.Instance;
            bool paused = tm == null || tm.Speed == 0;
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = paused;
                agent.speed = BaseSpeed * (tm != null ? tm.Speed : 1) * Member.MoveSpeed(Hauling);
            }
            if (paused) return;

            if (agent.enabled && !agent.isOnNavMesh) Warp(transform.position);

            Member.TickNeeds(Current != null ? Current.Mode : NeedMode.Idle, tm.DeltaMinutes);
            if (CheckLimits()) return;   // 스트레스로 퇴사

            if (Current == null)
            {
                idleTimer -= Time.deltaTime;
                if (idleTimer > 0f) return;
                idleTimer = 0.5f;
                var job = JobBoard.Choose(this, out var idleStatus);
                if (job == null)
                {
                    Status = idleStatus;
                    return;
                }
                Current = job;
                Status = job.Label;
                steps.Push(job.Run(this));
                JobChanged?.Invoke(this);
            }
            Step();
        }

        // 피곤·배고픔이 한계를 1시간 넘기면 하던 작업을 멈춘다. 스트레스가 최대면 불만, 하루 지나면 퇴사.
        private bool CheckLimits()
        {
            var m = Member;
            if (Current != null && Current.IsWork)
            {
                if (m.FatigueLimit || (m.HungerLimit && EatJob.FoodAvailable(ProductionManager.Instance)))
                    CancelJob();
            }
            if (m.Stress >= StaffMember.Max && !m.Complained)
            {
                m.Complained = true;
                StaffManager.Instance?.Notify($"{m.Name}이(가) 스트레스로 불만을 표시해요 · 하루 안에 풀어 주지 않으면 떠나요");
            }
            if (m.StressMaxed >= StaffMember.StressQuitMinutes && StaffManager.Instance != null)
            {
                StaffManager.Instance.Notify($"{m.Name}이(가) 스트레스를 견디지 못하고 떠났어요");
                StaffManager.Instance.Fire(this);
                return true;
            }
            return false;
        }

        // 자는 동안 캡슐을 눕힌다 (모델이 생기면 애니메이션으로 바꾼다)
        public void SetSleeping(bool on)
        {
            if (visual == null) return;
            visual.localRotation = on ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            visual.localPosition = on ? new Vector3(0f, 0.25f, 0f) : new Vector3(0f, 0.8f, 0f);
        }

        private void Step()
        {
            // 한 프레임에 한 단계만 진행. 하위 단계가 끝나면 같은 프레임에 상위 단계를 이어 간다.
            int guard = 0;
            while (steps.Count > 0 && guard++ < 16)
            {
                var top = steps.Peek();
                if (top.MoveNext())
                {
                    if (top.Current is IEnumerator sub)
                    {
                        steps.Push(sub);
                        continue;
                    }
                    return;
                }
                steps.Pop();
                (top as IDisposable)?.Dispose();
            }
            if (steps.Count == 0) EndJob();
        }

        private void EndJob()
        {
            Current = null;
            Hauling = false;
            DropCarry();
            Status = "쉬는 중";
            idleTimer = 0f;
            JobChanged?.Invoke(this);
        }

        // 하던 일을 멈춘다. 각 단계의 finally가 예약을 푼다.
        public void CancelJob()
        {
            while (steps.Count > 0) (steps.Pop() as IDisposable)?.Dispose();
            if (Current != null) EndJob();
            if (Hidden) Show(transform.position);
        }

        // ---- 들고 다니기 ----

        public void Take(ItemDef item, int count)
        {
            if (CarryItem != null && CarryItem != item) DropCarry();
            CarryItem = item;
            CarryCount += count;
        }

        public int Put(int count)
        {
            int n = Mathf.Min(count, CarryCount);
            CarryCount -= n;
            if (CarryCount <= 0) CarryItem = null;
            return n;
        }

        // 일이 끊기면 들고 있던 물건은 창고로 돌려보낸다 (프로토타입: 순간 이동).
        private void DropCarry()
        {
            if (CarryItem == null || CarryCount <= 0) { CarryItem = null; CarryCount = 0; return; }
            var pm = ProductionManager.Instance;
            int left = pm != null ? pm.StoreAnywhere(CarryItem, CarryCount) : CarryCount;
            if (left > 0) Debug.Log($"[Staff] {Member.Name}: 창고가 가득 차서 {CarryItem.DisplayName} {left}개를 버렸어요");
            CarryItem = null;
            CarryCount = 0;
        }

        // ---- 단계 ----

        public IEnumerator MoveTo(Vector3 target, float tolerance = 0.6f)
        {
            MoveOk = false;
            if (!agent.enabled) yield break;
            if (!NavMesh.SamplePosition(target, out var hit, 1.5f, NavMesh.AllAreas)) yield break;
            if (!agent.isOnNavMesh) Warp(transform.position);
            if (!agent.isOnNavMesh) yield break;
            path ??= new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) yield break;
            agent.SetPath(path);
            float stuck = 0f;
            var last = transform.position;
            while (true)
            {
                yield return null;
                if (!agent.isOnNavMesh) yield break;
                if (!agent.pathPending && agent.remainingDistance <= 0.1f) break;
                // NavMesh가 다시 구워져 길을 잃으면 다시 찾는다
                if (!agent.pathPending && !agent.hasPath)
                {
                    if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) yield break;
                    agent.SetPath(path);
                }
                stuck = (transform.position - last).sqrMagnitude < 1e-6f ? stuck + Time.deltaTime : 0f;
                last = transform.position;
                if (stuck > 3f) break;
            }
            var d = transform.position - hit.position;
            d.y = 0f;
            MoveOk = d.magnitude <= tolerance;
            if (agent.isOnNavMesh) agent.ResetPath();
        }

        // 게임 분 기준으로 일한다. speed는 직원 배율. onTick은 이번 프레임에 한 일(게임 분)을 받는다.
        public IEnumerator Work(float minutes, float speed, Action<float> onProgress = null)
        {
            float done = 0f;
            while (done < minutes)
            {
                var tm = TimeManager.Instance;
                done += (tm != null ? tm.DeltaMinutes : Time.deltaTime) * speed;
                onProgress?.Invoke(Mathf.Clamp01(done / minutes));
                yield return null;
            }
        }

        public IEnumerator Wait(float minutes)
        {
            return Work(minutes, 1f);
        }

        public void Hide()
        {
            Hidden = true;
            foreach (var r in renderers) r.enabled = false;
            body.enabled = false;
            agent.enabled = false;
        }

        public void Show(Vector3 at)
        {
            Hidden = false;
            foreach (var r in renderers) r.enabled = true;
            body.enabled = true;
            agent.enabled = true;
            Warp(at);
        }

        public void Warp(Vector3 at)
        {
            if (!agent.enabled) { transform.position = at; return; }
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) agent.Warp(hit.position);
            else transform.position = at;
        }
    }
}
