namespace Yawha.Staff
{
    using System.Collections;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;

    // 건설 예정 가구·벽·문 앞에 가서 다 지을 때까지 일한다.
    public sealed class BuildJob : Job
    {
        private readonly FacilityManager fm;
        private readonly PlacedFacility target;

        public BuildJob(FacilityManager fm, PlacedFacility target) : base(JobType.Build, $"{target.Def.DisplayName} 건설")
        {
            this.fm = fm;
            this.target = target;
        }

        // 가구는 앞면 칸, 벽·문은 영역 안쪽 칸에 선다.
        public static Vector3 StandPoint(FacilityManager fm, PlacedFacility f)
        {
            var grid = fm.Floor.Grid;
            if (f.IsEdge)
            {
                var (a, b) = grid.CellsOf(f.Edge);
                if (fm.Floor.IsBuildable(a)) return grid.CellToWorldCenter(a);
                if (fm.Floor.IsBuildable(b)) return grid.CellToWorldCenter(b);
                return grid.EdgeToWorldCenter(f.Edge);
            }
            if (f.FrontCells.Count > 0) return grid.CellToWorldCenter(f.FrontCells[0]);
            return f.View != null ? f.View.transform.position : grid.CellToWorldCenter(f.Anchor);
        }

        public override IEnumerator Run(Worker w)
        {
            JobBoard.BuildClaims.Add(target.Id);
            try
            {
                yield return w.MoveTo(StandPoint(fm, target), 0.9f);
                if (!w.MoveOk)
                {
                    JobBoard.MarkUnreachable(target.Id);
                    yield break;
                }
                float speed = w.Member.WorkSpeed(JobType.Build);
                while (fm.Exists(target) && !target.IsBuilt)
                {
                    var tm = TimeManager.Instance;
                    float dm = tm != null ? tm.DeltaMinutes : 0f;
                    if (fm.AddBuildProgress(target, dm * speed)) break;
                    yield return null;
                }
            }
            finally
            {
                JobBoard.BuildClaims.Remove(target.Id);
            }
        }
    }
}
