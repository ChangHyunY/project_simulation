# 첫 마을 에셋 사용법 (v8)

> 저장소에 올린 버전은 아래 1~3단계가 이미 되어 있어요. FBX 설정(.meta: Bake Axis Conversion 켬, 카메라·조명 가져오기 끔), `Materials/`의 URP Lit 재질, 재질 자동 연결(M_Structure는 Art/Structure의 Structure.mat, M_Facilities는 Art/Facilities의 Facilities.mat)이 들어 있어요. `main` 씬에도 `Village_Layout`이 (0, 0, 0)에 놓여 있고, 바닥 Plane은 렌더러만 껐어요(콜라이더는 그대로).

## 들어 있는 것

| 위치 | 내용 |
|---|---|
| `Village.blend` (따로 제공) | 마을 전체 원본. 가게, 가구, 텍스처까지 파일 안에 들어 있음 |
| `Models/Layout/Village_Layout.fbx` | 마을 배치 통째(땅, 길, 밭, 집, 소품, 나무, 숲). 원점에 그대로 놓으면 됨 |
| `Models/Layout/Shop_Shell.fbx` | 가게 바닥 12×9칸과 벽, 문 (마을 배치와 같은 좌표) |
| `Models/Houses/` | 집 11채, 하나씩 (`House_종류.fbx`) |
| `Models/Buildings/` | 헛간, 창고 3개, 풍차 |
| `Models/Props/` | 우물, 천막 노점, 짐마차, 표지판, 가로등, 울타리 2종, 텃밭, 건초, 통, 상자 |
| `Models/Nature/` | 나무 6종, 큰 나무, 덤불 3종, 바위 3종, 풀 덤불 4종 |
| `Models/Furniture/` | 정제대(Refine), 포션 거치대(Display), 계산대(Counter) |
| `Textures/` | 텍스처 PNG (아래 재질 표 참고) |

조각 FBX는 모두 피벗이 바닥 중심(y=0)이고 앞면이 +Z예요. 콜라이더는 없어요.

## 1. 유니티로 가져오기

1. 압축을 풀고 `Models`, `Textures` 폴더를 `Assets/_Project/Art/Village/` 아래에 넣어요. (가구 3종은 `Assets/_Project/Art/Facilities/`로 옮겨도 돼요.)
2. FBX를 모두 선택하고 Inspector의 **Model** 탭에서 아래처럼 맞춘 뒤 Apply 해요.
   - Scale Factor 1, **Convert Units** 켬
   - **Bake Axis Conversion** 켬 (끄면 루트가 X축 -90°로 돌아가 보여요)
   - Import Cameras, Import Lights 끔
   - Generate Colliders 끔
3. `Textures`의 PNG는 기본 설정(Default, sRGB 켬)이면 돼요. `T_Terrain_Village.png`는 4096이라 Max Size를 4096으로 올려 주세요.

## 2. 재질 연결

FBX에는 텍스처가 들어 있지 않고 재질 이름만 있어요. 같은 이름의 URP Lit 재질을 만들어 연결해요.

1. `Assets/_Project/Art/Village/Materials/`에 아래 이름으로 **URP/Lit** 재질을 만들고 Base Map에 텍스처를 넣어요. Smoothness는 0.1 정도로 낮춰요.
2. FBX를 선택하고 **Materials** 탭에서 Location을 **Use External Materials (Legacy)**, Naming **Model's Material**, Search **Project-Wide**로 두고 Apply 해요. 이름이 같은 재질이 자동으로 연결돼요. (또는 Materials 탭의 Remapped Materials에서 하나씩 끌어다 놓아도 돼요.)

| 재질 이름 | Base Map | 비고 |
|---|---|---|
| M_Facilities | T_Facilities_Albedo | Emission 켜고 Emission Map에 T_Facilities_Emission (불, 포션 빛) |
| M_Structure | T_Structure_Albedo | 가게 바닥·벽·문, 집 벽 |
| M_Roof_Red / Brown / Orange / Pale / Thatch | T_Roof_Red / Brown / Orange / Pale / Thatch | 집 지붕 색 |
| M_Foliage | T_Foliage | 나무, 덤불, 풀. **Enable GPU Instancing** 켜기 |
| M_Terrain_Village | T_Terrain_Village | 마을 안쪽 땅 128×128m (길, 판석 포함) |
| M_Terrain_Outer | T_Terrain_Outer | 바깥 언덕 |
| M_Field0 ~ M_Field6 | T_Field0 ~ T_Field6 | 밭 7개 |

## 3. 씬에 놓기

1. `Village_Layout`과 `Shop_Shell`을 씬에 끌어다 놓고 둘 다 위치 (0, 0, 0), 회전 0으로 둬요.
2. 가게 바닥은 x 0~12, z 0~9 범위예요. `ShopFloor`의 격자 원점(왼쪽 아래 칸 모서리)이 (0, 0, 0)이면 건설 영역 `RectInt(1,1,8,6)`, 확장 `(9,3,2,3)`이 바닥 칸과 그대로 맞아요. 원점이 다르면 두 오브젝트를 그만큼 옮겨 주세요.
3. `Village_Layout`은 오브젝트가 약 4,800개예요(숲 나무 4,160개). 루트를 선택해 **Static**을 켜면 정적 배칭으로 묶여 가벼워져요.
4. 따로 쓰는 조각(집, 소품 등)은 `Models/` 아래 FBX로 프리팹을 만들어 쓰면 돼요.

## 알아 둘 것

- 카메라 피벗을 가게 중심 (6, 4.5)에서 약 14m 안으로 묶어야 최대 줌 아웃(30m)에서도 마을 바깥이 안 보여요. 지금 `CameraController`는 이동 범위 제한이 없어요(코드 작업 목록에 있음).
- 땅과 밭의 무늬는 Blender 절차 재질을 텍스처로 구운 것이라, 미리보기보다 갈라진 금의 입체감이 조금 약해요.
- 그림자, 조명, 안개는 미리보기용이라 FBX에 들어 있지 않아요. 미리보기와 비슷하게 하려면 따뜻한 색 Directional Light(기울기 약 50°)와 옅은 Fog를 켜 보세요.
- 유니티에서 직접 열어 보지는 못했어요. Blender로 다시 불러와 크기와 방향만 확인했어요. 가게 문이 거리 쪽(+Z)을 보지 않거나 크기가 어긋나면 알려 주세요.
