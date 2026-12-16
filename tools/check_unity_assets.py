#!/usr/bin/env python3
"""Unity 에셋 무결성 검사: (1) .meta 짝 맞음 (2) 씬/프리팹/머티리얼의 guid 참조가 실제로 존재.
사용: python tools/check_unity_assets.py   (문제가 있으면 exit 1)
"""
import re, subprocess, sys, pathlib

root = pathlib.Path(subprocess.check_output(["git", "rev-parse", "--show-toplevel"], text=True).strip())
tracked = subprocess.check_output(["git", "ls-files", "-z", "Assets", "Packages"], cwd=root).decode("utf-8").split("\0")
tracked = {t for t in tracked if t}
errors = []

# (1) .meta 짝. 폴더는 .meta 만 있고 안에 추적 파일이 없을 수 있어(빈 폴더) 파일 기준으로만 검사.
for f in sorted(tracked):
    if f.endswith(".meta"):
        base = f[:-5]
        if base not in tracked and not (root / base).is_dir() and "folderAsset: yes" not in (root / f).read_text(encoding="utf-8", errors="ignore"):  # 빈 폴더는 클론에 없다
            errors.append(f"에셋 없는 .meta: {f}")
    elif f.startswith("Assets/") and f + ".meta" not in tracked:
        errors.append(f".meta 없는 에셋: {f}")

# (2) guid 참조. 패키지(URP, TMP 등) guid는 Library/PackageCache 에서도 모은다.
guid_re = re.compile(r"^guid: ([0-9a-f]{32})", re.M)
known = set()
metas = [root / f for f in tracked if f.endswith(".meta")]
metas += (root / "Library" / "PackageCache").rglob("*.meta") if (root / "Library" / "PackageCache").exists() else []
for m in metas:
    if not m.exists():  # 작업 폴더에서 삭제된 추적 파일
        continue
    mm = guid_re.search(m.read_text(encoding="utf-8", errors="ignore"))
    if mm:
        known.add(mm.group(1))

cache = root / "Library" / "PackageCache"
def pkg_refs(g):
    if not cache.exists():
        return ()
    r = subprocess.run(["grep", "-rlm1", g, str(cache)], capture_output=True)
    return (g,) if r.stdout else ()

ref_re = re.compile(r"guid: ([0-9a-f]{32})")
for f in sorted(tracked):
    if f.endswith((".unity", ".prefab", ".mat", ".asset", ".controller", ".anim")):
        p = root / f
        if not p.exists() or f.startswith("Assets/_Project/Settings/"):  # URP 설정은 내장 셰이더 guid를 참조해 오탐
            continue
        text = p.read_text(encoding="utf-8", errors="ignore")
        for g in sorted(set(ref_re.findall(text)) - known):
            if g.startswith("0000000000000000"):  # 유니티 내장 리소스
                continue
            if g in pkg_refs(g):  # 에디터 내장 타입 guid 등: 패키지 안에서 같은 guid가 쓰이면 정상
                continue
            errors.append(f"끊긴 참조 {g}: {f}")

print("\n".join(errors) if errors else "OK")
sys.exit(1 if errors else 0)
