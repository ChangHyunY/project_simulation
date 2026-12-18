namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Core;

    // 격자 이동기 (NavMeshAgent 대신). 점 목록을 따라 곧게 걷는다. 다른 사람과 부딪히지 않고 겹쳐 지나간다.
    // 걷는 중에 가구·벽이 바뀌면(GridNav.Version) 남은 길을 다시 찾는다.
    public sealed class GridMover : MonoBehaviour
    {
        [Tooltip("1x에서 초당 m. 게임 배속이 곱해진다.")]
        public float speed = 2.5f;
        [Tooltip("발이 땅에 닿게 하는 높이 (캡슐 중심이 피벗이면 0.8)")]
        public float height;
        public float turnSpeed = 720f;

        private readonly List<Vector3> points = new();
        private readonly List<Vector3> after = new();     // 격자 길 뒤에 이어서 걸을 점 (마을 길)
        private int index;
        private Vector3 goal;
        private int version;

        public bool Moving => index < points.Count;
        public float SpeedScale { get; set; } = 1f;
        public IReadOnlyList<Vector3> Path => points;
        public int PathIndex => index;

        public void Stop()
        {
            points.Clear();
            after.Clear();
            index = 0;
        }

        public void Warp(Vector3 at)
        {
            Stop();
            at.y = height;
            transform.position = at;
        }

        // 격자 길찾기로 target까지. 길이 없으면 false.
        public bool SetDestination(Vector3 target) => SetRoute(null, target, null);

        // before의 점들을 곧게 지난 뒤 격자 길로 target까지, 그 뒤 afterPts를 곧게 지난다.
        public bool SetRoute(IReadOnlyList<Vector3> before, Vector3 target, IReadOnlyList<Vector3> afterPts)
        {
            points.Clear();
            after.Clear();
            index = 0;
            var start = transform.position;
            if (before != null)
                foreach (var p in before) { points.Add(p); start = p; }
            var tmp = new List<Vector3>();
            if (!GridNav.FindPath(start, target, tmp)) { points.Clear(); return false; }
            points.AddRange(tmp);
            if (afterPts != null) after.AddRange(afterPts);
            points.AddRange(after);
            goal = target;
            version = GridNav.Version;
            return true;
        }

        private void Update()
        {
            if (!Moving) return;
            var tm = TimeManager.Instance;
            int gs = tm != null ? tm.Speed : 1;
            if (gs == 0) return;

            // 격자 구간을 걷는 중에 가구·벽이 바뀌면 남은 길을 다시 찾는다
            if (version != GridNav.Version)
            {
                version = GridNav.Version;
                int afterStart = points.Count - after.Count;
                if (index < afterStart)
                {
                    var tmp = new List<Vector3>();
                    if (GridNav.FindPath(transform.position, goal, tmp))
                    {
                        var rest = new List<Vector3>(after);
                        points.Clear();
                        points.AddRange(tmp);
                        points.AddRange(rest);
                        index = 0;
                    }
                    else
                    {
                        // 새 벽·가구로 길이 막혔다: 옛길로 벽을 뚫고 가지 않게 그 자리에 선다.
                        Stop();
                        return;
                    }
                }
            }

            float step = speed * SpeedScale * gs * Time.deltaTime;
            var pos = transform.position;
            while (step > 0f && index < points.Count)
            {
                var target = points[index];
                target.y = height;
                var d = target - pos;
                d.y = 0f;
                float len = d.magnitude;
                if (len <= step)
                {
                    pos = target;
                    step -= len;
                    index++;
                }
                else
                {
                    pos += d / len * step;
                    var look = Quaternion.LookRotation(d / len, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * gs * Time.deltaTime);
                    step = 0f;
                }
            }
            pos.y = height;
            transform.position = pos;
        }

        public float DistanceTo(Vector3 p)
        {
            var d = transform.position - p;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
