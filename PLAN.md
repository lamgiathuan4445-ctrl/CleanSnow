# Kế hoạch phát triển dự án CleanSnow (Unity 6 URP — First-Person FPP)

Tài liệu thiết kế kiến trúc, cấu trúc thư mục, danh sách Script/Prefab và checklist triển khai theo 3 giai đoạn cho game 3D dọn tuyết Arcade Idle góc nhìn thứ nhất (**First-Person - FPP**) **CleanSnow**.

---

## 1. Kết quả kiểm tra dự án Unity 6 & Input System hiện tại

| Hạng mục | Trạng thái hiện tại trong dự án | Ghi chú kỹ thuật khi triển khai |
|---|---|---|
| **Unity Editor** | `6000.0.85f2` (Unity 6) | Color Space: `Linear` (`m_ActiveColorSpace: 1`) |
| **Render Pipeline** | Universal Render Pipeline (URP) `17.0.4` | Đã cấu hình sẵn `PC_RPAsset.asset`, `Mobile_RPAsset.asset` và `Global Volume` (`DefaultVolumeProfile.asset`). Mọi material placeholder sẽ dùng shader `Universal Render Pipeline/Lit` hoặc `Unlit` phù hợp. |
| **Active Input Handling** | **`activeInputHandler: 1` (Chỉ bật New Input System)** | **Quan trọng:** Không dùng `UnityEngine.Input` cũ (sẽ gây lỗi runtime `InvalidOperationException`). Toàn bộ di chuyển và xoay chuột góc nhìn thứ nhất sẽ đọc qua `UnityEngine.InputSystem` (`com.unity.inputsystem: 1.20.0`). |
| **Input Actions Asset** | `Assets/InputSystem_Actions.inputactions` (đã gán làm Project-wide Default Actions trong `EditorBuildSettings.asset`, `generateWrapperCode: 0`) | Đã có sẵn Action Map `Player` với **2 action trọng yếu cho FPP**: `Player/Move` (`Vector2`: WASD, phím mũi tên, Gamepad Left Stick) và `Player/Look` (`Vector2`: `<Pointer>/delta`, Gamepad Right Stick), cùng Action Map `UI`. Đọc trực tiếp qua `InputSystem.actions.FindAction(...)`. Lưu ý: `<Pointer>/delta` trả về độ lệch pixel theo từng frame nên không nhân `Time.deltaTime` cho chuột (chỉ nhân `Time.deltaTime` nếu dùng Gamepad). |
| **UI & EventSystem** | `com.unity.ugui: 2.0.0` (gồm uGUI + TextMeshPro), chưa import `Assets/TextMesh Pro/` | Dùng **uGUI (`Canvas`)** theo đúng yêu cầu. `EventSystem` **bắt buộc dùng `InputSystemUIInputModule`** (không dùng `StandaloneInputModule`). Vì font mặc định `LiberationSans SDF` của TMP thiếu dấu tiếng Việt (`ă, â, đ, ê, ô, ơ, ư...`), ở Giai đoạn 1 sẽ cấu hình **TMP Dynamic OS Font Asset** (dùng font hệ thống `Segoe UI` / `Arial` qua `AtlasPopulationMode.DynamicOS`) làm font/fallback để hiển thị tiếng Việt sắc nét không bị lỗi ô vuông `□`. |
| **AI Navigation** | `com.unity.ai.navigation: 2.0.15` (đã cài sẵn) | Rất thuận lợi cho Giai đoạn 3 (`NavMeshSurface` + `NavMeshAgent` cho Robot tự động xúc tuyết). |
| **Cấu trúc `Assets/` hiện có** | `Scenes/SampleScene.unity`, `Settings/`, `TutorialInfo/`, `InputSystem_Actions.inputactions`, `Readme.asset` | `EditorBuildSettings.asset` hiện chỉ có `SampleScene.unity`. Ở Giai đoạn 1 sẽ tạo mới `Assets/Scenes/MainGame.unity` và thêm vào Build Settings (ưu tiên index `0`). |
| **Tags & Layers** | Chưa có custom Tag/Layer trong `TagManager.asset` | Ở Giai đoạn 1 sẽ dùng Layer riêng (ví dụ `Ground` cho mặt sân) để Raycast tâm ngắm FPP chiếu xuống mặt tuyết/mặt sân chính xác và không bị vật cản khác làm lệch. |

---

## 2. Kiến trúc cốt lõi & Quy ước thiết kế (First-Person FPP)

### 2.1. Điều khiển Góc nhìn thứ nhất (FPP) & Cơ chế khóa chuột
- **Camera FPP gắn trực tiếp trên Player:** Bỏ hoàn toàn `CameraFollow.cs`. `Main Camera` là GameObject con của `Player` (đặt ở độ cao tầm mắt `y ≈ 1.6m`).
  - Xoay chuột trái/phải (Yaw — trục Y) xoay trực tiếp `Player` transform.
  - Xoay chuột lên/xuống (Pitch — trục X) xoay cục bộ `Main Camera` và kẹp góc `[-80°, +80°]` để tránh lật camera.
- **Di chuyển chuẩn FPP:** `PlayerController` đọc `Player/Move` (WASD / mũi tên) và di chuyển tiến/lùi/sang ngang (`transform.forward` & `transform.right` trên mặt phẳng XZ) bằng `CharacterController`, **không** tự xoay thân theo hướng chạy.
- **Khóa/Mở khóa chuột tự động (Cursor Management):**
  - Khi đang chơi (`Playing`, không mở panel UI): khóa chuột vào giữa màn hình (`CursorLockMode.Locked`, `Cursor.visible = false`).
  - Khi mở `UpgradePanelUI` (bước vào `UpgradePad` hoặc bấm phím mở nhanh `Tab` / `B`) hoặc khi hiện `VictoryPanelUI`: tự động mở khóa chuột (`CursorLockMode.None`, `Cursor.visible = true`), đồng thời tạm dừng xoay camera và xúc tuyết để người chơi bấm nút UI thoải mái.
  - Khi đóng `UpgradePanelUI` (bấm nút Đóng, bước ra khỏi `UpgradePad`, hoặc nhấn `ESC`) hoặc bấm `Chơi lại`: tự động khóa chuột trở lại (`CursorLockMode.Locked`).

### 2.2. Tối giản Model Player & Quy ước tách `Visuals` (Sẵn sàng thay Model Blender `.fbx`/`.glb`)
- **Tối giản hoàn toàn `Player`:** Không dựng thân, đầu, mũ, tay hay ba lô. `Player.prefab` chỉ gồm `CharacterController` (va chạm) + `Main Camera` + `ToolHolder` (góc dưới bên phải camera) + `CollectPoint` (phía dưới camera).
- **Dụng cụ lơ lửng trong `ToolHolder/Visuals`:**
  - Khi dùng `Tay không` (`BareHands`): hiển thị model găng tay len mùa đông [WinterMitten.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/WinterMitten.fbx) gọn gàng ở góc dưới bên phải màn hình.
  - Khi mua `Xẻng` (`SnowShovel`): hiển thị model Xẻng cán gỗ tay cầm chữ D & lưỡi cong [SnowShovel.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/SnowShovel.fbx) lơ lửng trong `ToolHolder/Visuals` và lắc/vung nhẹ theo nhịp khi đang xúc tuyết.
- **Quy ước tách `Visuals` cho mọi vật thể 3D:** Toàn bộ thực thể (`ToolHolder`, `MeltingStation`, `UpgradePad`, `ParkedCar`, `HiddenCarKey`, và GĐ3 `SnowRobot`, `SnowPlowTruck`) đều tách riêng node con `Visuals` (không gắn Collider lên các khối primitive/FBX con) để dễ dàng thay thế bằng model Low-Poly từ Blender (`.fbx`/`.glb`) mà không ảnh hưởng logic hay va chạm. Riêng bề mặt tuyết sử dụng hệ thống **Lưới Tuyết Biến Dạng Chia Mảnh (`SnowChunk`)** liền mạch thay cho các khối `SnowCell` rời.
- **Bảng màu URP & Ánh sáng mùa đông (sáng sủa, trong trẻo — không dùng `Default-Material`):**
  - **Mặt sân (Ground):** Xám xanh đá lát / nhựa đường mát nhẹ (`#4B5563`) kích thước **`64m × 64m`** + viền tường trắng ấm bao quanh.
  - **Tuyết (`SnowChunk` — Shader `CleanSnow/URP Snow VertexColor`):** Trắng tinh khiết (`#FFFFFF`) ở các đỉnh cồn tuyết, Smoothness thấp (`~0.20`), kết hợp **Vertex Color** pha xanh băng cực nhạt (`#DCEEFF`) ở phần đáy tuyết dày, lòng rãnh khoét và vùng lõm để tạo chiều sâu tự nhiên.
  - **Ánh sáng & Bầu trời mùa đông:** Directional Light trắng ấm nhẹ (`#FFF7EB`, intensity `1.35`) tạo bóng đổ xanh lam nhạt dịu mắt trên nền trời mùa đông trong trẻo (`Mat_WinterSky`).
  - **Dụng cụ (`ToolHolder/Visuals`):** Khối găng tối giản xanh đậm (`#2563EB`) hoặc ẩn khi Tay không; Xẻng cán gỗ ấm (`#92400E`) + lưỡi bạc sáng (`#CBD5E1`).
  - **Vòng tròn phạm vi xúc (`ClearingRangeIndicator`):** Xanh băng bán trong suốt (`#38BDF8`) nổi bật trên nền tuyết trắng.
  - **Trạm đổ tuyết (`MeltingStation`):** Bệ kim loại tối + lõi phát sáng cam ấm áp (`#FF7A1A`, Emission bật nhẹ).
  - **Khu vực Nâng cấp (`UpgradePad`):** Bệ phát sáng xanh ngọc (`#10B981`).
  - **Xe hơi đang đỗ (`ParkedCar`):** Đỏ san hô nổi bật (`#DC2626`) có kính xanh nhạt và bánh đen.
  - **Chìa khóa xe (`HiddenCarKey`):** Vàng kim loại phát sáng (`#FACC15`) tự xoay nhẹ khi lộ diện.

### 2.3. Kiến trúc Dọn tuyết dạng Module (`ISnowClearer`) & Xúc theo Tâm ngắm (Crosshair Raycast)
Thiết kế giao diện chung `ISnowClearer` ngay từ Giai đoạn 1 để vừa hỗ trợ **tâm ngắm Raycast FPP cho Player**, vừa hỗ trợ **dọn quanh thân/mũi xe cho Robot & Xe ủi ở Giai đoạn 3**:
- **`ISnowClearer`**: Interface chuẩn cho mọi chủ thể dọn tuyết (`ClearingOrigin`, `ClearingRadius`, `ClearingPower`, `CanClearSnow`, `CollectTarget`, `OnSnowCollected(float amount)`).
- **`SnowClearerAgent`**: Component tái sử dụng triển khai `ISnowClearer`, kết nối `SnowContainer` và gọi truy vấn lưới `O(k)` trên `SnowGridManager`. Hỗ trợ 2 chế độ xác định `ClearingOrigin`:
  - **Chế độ `CrosshairRaycast` (Player FPP — GĐ1 & GĐ2):** Bắn Raycast từ chính giữa `Main Camera` (tâm ngắm Crosshair) xuống mặt sân (`Ground` layer cố định ở `Y = 0` — **không** gắn `MeshCollider` lên `SnowChunk` để tránh lag) trong tầm với **`3.5m – 4.0m`** (mặc định `3.8m`, nâng lên `4.6m` khi dùng Máy thổi tuyết). Khi Raycast trúng trong tầm với:
    1. Đặt `ClearingOrigin = hitPoint` (cập nhật độ cao hiển thị vòng tròn `ClearingRangeIndicator` theo mặt tuyết `GetSnowHeightAtWorldPos` ngay tại tâm ngắm).
    2. Khoét hạ thấp tọa độ `Y` của các đỉnh `SnowChunk` trong bán kính `ClearingRadius` theo đường cong falloff mượt (`pow(1 - t^2, 1.35)`). Đỉnh nào có độ cao `<= 0.01m` sẽ được đẩy xuống **`Y = -0.08m`** (chìm dưới mặt sân) để lộ mặt đường sắc nét, triệt tiêu hoàn toàn Z-fighting; đồng thời chỉ rebuild đúng `1–2` mảnh `SnowChunk` (và viền lân cận) vừa chạm tới để giữ mượt 60 FPS.
    3. Tuyết bị xúc phát hạt particle nhẹ và bay vòng cung về **`CollectPoint` đặt phía dưới `Main Camera`** (hút về phía người chơi).
    4. Nếu nhìn lên trời hoặc ngoài tầm với, tự động ẩn vòng tròn `ClearingRangeIndicator` và ngừng xúc.
  - **Chế độ `TransformOffset` (GĐ3):** Dành cho `SnowRobotAI` và `SnowPlowTruck` dùng chung `SnowClearerAgent` + `SnowContainer` để dọn tuyết quanh thân/lưỡi ủi và tự động tương thích với `MeltingStation`.

### 2.4. Thông số cân bằng cho Map Arctic Outpost 96m × 96m
- **Điều khiển FPP:** Tầm với Raycast `3.8m` (Máy thổi tuyết `4.6m`), độ nhạy chuột `0.15`, góc ngẩng/cúi camera `[-80°, +80°]`.
- **Trạm trú ẩn Bắc Cực (`ArcticWarehouse` & `HeavyIronDoor`):**
  - Nhà kho `10m × 12m` (cao `4.5m`, mái dốc phủ tuyết `5.45m`) đặt tại `(0, 0, -6.0)` có sàn/tường/mái gắn `BoxCollider` riêng biệt chừa trống đúng ô cửa `4.5m × 3.2m`.
  - `HeavyIronDoorController`: Cửa sắt bắt đầu ở trạng thái **ĐÓNG**, nút bấm phát sáng cả mặt trong lẫn mặt ngoài, nhấn **`[E]`** trong phạm vi `3.5m` để trượt thẳng cánh cửa lên trên (`3.12m`) mở lối ra sân tuyết.
- **Bản đồ `96m × 96m` & Lưới tuyết chia mảnh (`12 × 12` `SnowChunk`):**
  - Mỗi mảnh rộng `8m × 8m`, độ phân giải `16 × 16` ô (`0.50m` giữa các đỉnh, toàn map `193 × 193` đỉnh), tạo hình gợn sóng cồn tuyết tự nhiên bằng `Mathf.PerlinNoise`.
  - **Vùng cấm tuyết trong nhà (`IndoorExclusionBounds`):** Chặn tuyệt đối tuyết sinh bên trong nhà kho `10m × 12m` và khoảng hiên `~2.4m` ngay trước cửa sắt.
  - **Bố cục & 3 vòng phân vùng chiều sâu:**
    - **Trong nhà kho ấm cúng:** `Player` spawn tại `(0, 0.05, -7.2)` nhìn thẳng ra cửa sắt; `MeltingStation` (`InteriorHeater.fbx`) bên phải; `UpgradePad` (`Workbench.fbx`) bên trái; `2` đèn trần vàng ấm + sương mù Bắc Cực & tuyết rơi ngoài trời (`ArcticSnowfallController` kèm `SnowCullBox` không rơi xuyên mái).
    - **Vòng giữa (`Z = +8.2m` .. `26m`):** `ParkedCar` đậu ngay trước cửa (`8.2m` từ cửa sắt) có tuyết dày `0.38m – 0.65m` vùi quanh bánh xe.
    - **Vòng ngoài (`26m – 48m`):** Tuyết dày cao (`0.85m – 1.25m`, thưởng lượng tuyết `×1.35`), `96` hàng rào gỗ + `193` cây thông tuyết + `14` cột đèn đường bao quanh.
- **Quy đổi tuyết → tiền:** `1` đơn vị tuyết = `2 Coins` (lò xả tốc độ `30` đơn vị/giây ở `MeltingStation`).
- **Công cụ khởi đầu (`BareHands` — Tay không):** Bán kính `1.4m`, tốc độ xúc `1.8`, sức chứa túi `22`, tốc độ chạy `6.5 m/s`.
- **Mở khóa Xẻng (`SnowShovel`):** Giá `40 Coins` → bán kính `2.3m`, tốc độ `4.2`, hiện model Xẻng lơ lửng trong `ToolHolder/Visuals`.
- **Nâng cấp chỉ số (tối đa 8 cấp cho cả 3 nhánh trong `UpgradeConfig.asset`):**
  - **Phạm vi xúc (`ClearingRadius`):** `maxLevel = 8`, `+0.35m` / cấp (giá từ `20 Coins`, `+18` / cấp).
  - **Sức chứa túi (`BagCapacity`):** `maxLevel = 8`, `+15` tuyết / cấp (giá từ `15 Coins`, `+16` / cấp).
  - **Tốc độ di chuyển (`MoveSpeed`):** `maxLevel = 8`, `+0.75 m/s` / cấp (giá từ `20 Coins`, `+16` / cấp).
- **Chìa khóa xe ẩn:** Đặt ngẫu nhiên ở vùng tuyết dày phía xa cách điểm spawn ít nhất `36.0m` (độ dày tuyết `>= 0.75m`). `HiddenCarKey` kiểm tra độ cao tuyết tại vị trí `(X, Z)`; khi `< 0.05m` sẽ tự trồi lên và cho nhặt.

---

## 3. Cấu trúc thư mục `Assets/` dự kiến

```text
Assets/
├── InputSystem_Actions.inputactions        # (Đã có sẵn - dùng Player/Move, Player/Look & UI)
├── Scenes/
│   ├── SampleScene.unity                   # (Gốc của template, giữ nguyên tham khảo)
│   ├── MainGame.unity                      # [GĐ1] Scene gameplay chính FPP của CleanSnow
│   └── MainGame_NavMesh.asset              # [GĐ3] Dữ liệu NavMesh đã bake cho Robot AI
├── Scripts/
│   ├── Core/                               # [GĐ1] Game loop, khóa chuột, các trạm/vật thể thế giới
│   │   ├── GameManager.cs
│   │   ├── MeltingStation.cs
│   │   ├── UpgradePad.cs
│   │   ├── ParkedCar.cs
│   │   ├── HiddenCarKey.cs
│   │   ├── HeavyIronDoorController.cs      # [Arctic Outpost] Đóng/mở cửa sắt công nghiệp trượt dọc [E]
│   │   ├── ArcticSnowfallController.cs     # [Arctic Outpost] Hạt tuyết rơi ngoài trời theo đầu Player
│   │   └── FeedbackManager.cs              # [GĐ2] Rung camera FPP, hiệu ứng cảm giác chơi
│   ├── Player/                             # [GĐ1] Điều khiển FPP, dụng cụ lơ lửng & vòng tròn tâm ngắm
│   │   ├── PlayerController.cs
│   │   ├── PlayerToolVisual.cs
│   │   └── ClearingRangeIndicator.cs
│   ├── Snow/                               # [GĐ1+] Hệ thống tuyết biến dạng chia mảnh & ISnowClearer
│   │   ├── ISnowClearer.cs
│   │   ├── SnowClearerAgent.cs
│   │   ├── SnowContainer.cs
│   │   ├── SnowGridManager.cs
│   │   ├── SnowChunk.cs
│   │   ├── SnowFlyEffect.cs
│   │   └── SnowFlyEffectPool.cs
│   ├── Upgrades/                           # [GĐ1] Dữ liệu công cụ & hệ thống nâng cấp
│   │   ├── ToolData.cs
│   │   ├── UpgradeDefinition.cs
│   │   ├── UpgradeConfig.cs
│   │   └── UpgradeManager.cs
│   ├── UI/                                 # [GĐ1] Giao diện Canvas tiếng Việt + Crosshair
│   │   ├── HUDController.cs
│   │   ├── UpgradePanelUI.cs
│   │   ├── VictoryPanelUI.cs
│   │   └── FloatingCoinText.cs             # [GĐ2] Chữ số "+Coins" bay lên khi xả tuyết
│   ├── Audio/                              # [GĐ2] Điểm gắn âm thanh & AudioManager
│   │   └── AudioManager.cs
│   ├── AI/                                 # [GĐ3] Robot tự động xúc tuyết (NavMesh)
│   │   ├── SnowRobotAI.cs
│   │   └── RobotSpawner.cs
│   ├── Vehicles/                           # [GĐ3] Xe tải ủi tuyết
│   │   └── SnowPlowTruck.cs
│   └── Editor/                             # [GĐ1] Script Editor hỗ trợ kiểm tra/dựng nhanh (nếu cần)
├── Prefabs/
│   ├── Player/
│   │   ├── Player.prefab                   # [GĐ1] FPP tối giản (CharacterController + Camera + ToolHolder + CollectPoint)
│   │   └── ClearingRangeIndicator.prefab   # [GĐ1] Vòng tròn phạm vi xúc đặt tại điểm Raycast tâm ngắm
│   ├── Snow/
│   │   ├── SnowFlyChunk.prefab             # [GĐ1]
│   │   └── SnowClearParticle.prefab        # [GĐ1]
│   ├── World/
│   │   ├── ArcticWarehouse.prefab          # [Arctic Outpost] Nhà kho trú lạnh 10x12m + Cửa sắt trượt + Bảng nút
│   │   ├── MeltingStation.prefab           # [GĐ1+] Gắn InteriorHeater.fbx trong nhà kho
│   │   ├── UpgradePad.prefab               # [GĐ1+] Gắn Workbench.fbx trong nhà kho
│   │   ├── ParkedCar.prefab                # [GĐ1+] Đặt ngoài trời trước cửa kho
│   │   ├── HiddenCarKey.prefab             # [GĐ1]
│   │   ├── PineTreeSnow.prefab             # [Wave 1 Blender] Cây thông tuyết viền map
│   │   ├── WoodenFence.prefab              # [Wave 1 Blender] Hàng rào gỗ bao quanh
│   │   └── StreetLamp.prefab               # [Wave 1 Blender] Cột đèn đường cổ điển phát sáng ấm
│   ├── UI/
│   │   ├── MainHUDCanvas.prefab            # [GĐ1]
│   │   └── FloatingCoinText.prefab         # [GĐ2] Chữ "+Xu" World-space tại MeltingStation
│   ├── AI/
│   │   └── SnowRobot.prefab                # [GĐ3]
│   └── Vehicles/
│       └── SnowPlowTruck.prefab            # [GĐ3]
├── ScriptableObjects/
│   ├── Tools/
│   │   ├── Tool_BareHands.asset            # [GĐ1]
│   │   ├── Tool_SnowShovel.asset           # [GĐ1]
│   │   └── Tool_SnowBlower.asset           # [GĐ2]
│   └── Upgrades/
│       └── UpgradeConfig.asset             # [GĐ1]
├── Models/                                 # Model 3D Stylized Low-Poly xuất từ Blender 5.3 (.fbx) + Ring Mesh
│   ├── WinterMitten.fbx                    # [Wave 1 Blender] Găng tay len mùa đông FPP
│   ├── SnowShovel.fbx
│   ├── SnowBlower.fbx                      # [GĐ2]
│   ├── SnowRobot.fbx                       # [GĐ3]
│   ├── SnowPlowTruck.fbx                   # [GĐ3]
│   ├── SnowMound.fbx
│   ├── ParkedCar.fbx
│   ├── CarKey.fbx
│   ├── MeltingStation.fbx
│   ├── PineTreeSnow.fbx                    # [Wave 1 Blender] Cây thông 3 tầng phủ tuyết
│   ├── WoodenFence.fbx                     # [Wave 1 Blender] Hàng rào gỗ mùa đông 4m
│   ├── StreetLamp.fbx                      # [Wave 1 Blender] Cột đèn đường cổ điển
│   ├── ArcticWarehouse.fbx                 # [Arctic Outpost] Nhà kho trú lạnh 10x12m
│   ├── HeavyIronDoor.fbx                   # [Arctic Outpost] Cửa sắt công nghiệp sọc cảnh báo
│   ├── InteriorHeater.fbx                  # [Arctic Outpost] Lò sưởi công nghiệp trong nhà
│   ├── Workbench.fbx                       # [Arctic Outpost] Bàn máy tính nâng cấp
│   └── RangeRingMesh.asset
├── Audio/                                  # [GĐ2] 8 SFX + 1 BGM tổng hợp sẵn sàng thay thế
│   ├── SFX_SnowScoop.wav
│   ├── SFX_SnowHeavyBreak.wav
│   ├── SFX_SnowBlower.wav
│   ├── SFX_CoinDeposit.wav
│   ├── SFX_UpgradeBuy.wav
│   ├── SFX_KeyReveal.wav
│   ├── SFX_KeyPickup.wav
│   ├── SFX_Victory.wav
│   └── BGM_WinterCozy.wav
├── Shaders/                                # URP Custom Shader cho lưới tuyết Vertex Color (`URP_SnowVertexColor.shader`)
├── Materials/                              # Các URP Lit/Custom Material theo bảng màu mùa đông
├── Fonts/                                  # [GĐ1] TMP Font Asset hỗ trợ đầy đủ tiếng Việt (`Vietnamese_SDF.asset`)
├── TextMesh Pro/                           # [GĐ1] TMP Essential Resources
├── Settings/                               # (Đã có sẵn - URP & Volume Profiles)
└── TutorialInfo/                           # (Đã có sẵn của template)
```

---

## 4. Danh sách Script dự kiến

### 4.1. Giai đoạn 1 — Cốt lõi & Endgame (FPP)

| Thư mục | Tên Script | Trách nhiệm chính |
|---|---|---|
| `Core` | `GameManager.cs` | Quản lý trạng thái game (`Playing`, `Victory`), trạng thái nhiệm vụ (`FindCarKey` → `ReturnToCar` → `Victory`), quản lý tập trung trạng thái **khóa/mở khóa chuột** (`CursorLockMode.Locked` ↔ `CursorLockMode.None`) khi bật/tắt `UpgradePanelUI` hoặc `VictoryPanelUI`, tạm dừng xoay camera/xúc tuyết khi UI đang mở, và xử lý `RestartGame()`. |
| `Core` | `MeltingStation.cs` | Vùng Trigger gần điểm spawn; khi chủ thể có `SnowContainer` bước vào sẽ trút tuyết liên tục ra khỏi túi theo tốc độ nhanh, tạo hiệu ứng tuyết bay từ `CollectPoint` vào lò sưởi và cộng `Coins` vào `UpgradeManager`. |
| `Core` | `UpgradePad.cs` | Vùng Trigger bước vào sẽ tự động mở `UpgradePanelUI` (kèm mở khóa chuột); rời khỏi sẽ tự đóng (kèm khóa chuột lại). |
| `Core` | `ParkedCar.cs` | Xe hơi của người chơi nằm gần spawn; hiển thị tín hiệu nổi bật khi người chơi đã có Chìa khóa xe, kích hoạt Chiến Thắng khi Player có chìa khóa tiến vào vùng Trigger. |
| `Core` | `HiddenCarKey.cs` | Chìa khóa xe đặt dưới vùng tuyết dày phía xa (`>= 25.5m`); ẩn & khóa Collider khi tuyết che phủ, kiểm tra độ cao tuyết tại `(X, Z)` `< 0.05m` để tự trồi lên/xoay sáng và cho phép nhặt. |
| `Player` | `PlayerController.cs` | Điều khiển FPP bằng New Input System: đọc `Player/Move` di chuyển tiến/lùi/sang ngang theo `transform.forward`/`transform.right` bằng `CharacterController` (không xoay thân theo hướng chạy, có trọng lực giữ chân sát đất); đọc `Player/Look` xoay Yaw cho `Player` và Pitch (kẹp `[-80°, +80°]`) cho `Main Camera`; tôn trọng trạng thái khóa điều khiển khi UI mở; nhận `MoveSpeed` từ `UpgradeManager`. |
| `Player` | `PlayerToolVisual.cs` | Gắn trên `ToolHolder` ở góc dưới bên phải `Main Camera`. Điều khiển node con `Visuals`: khi `Tay không` thì ẩn hoặc hiện khối găng tối giản; khi mua `Xẻng` thì hiện model Xẻng lơ lửng trong `ToolHolder/Visuals` và tạo chuyển động lắc/vung nhẹ theo nhịp khi `SnowClearerAgent` đang xúc tuyết (sẵn sàng gắn `SnowBlower` ở GĐ2). |
| `Player` | `ClearingRangeIndicator.cs` | Vòng tròn phẳng hiển thị phạm vi xúc tuyết; nhận vị trí điểm trúng Raycast từ `SnowClearerAgent` để đặt ngay trên mặt đất/tuyết tại tâm ngắm, tự co giãn đường kính theo `ClearingRadius` và tự ẩn khi tâm ngắm không chiếu trúng trong tầm với (`3.5m – 4.0m`). |
| `Snow` | `ISnowClearer.cs` | Interface module dùng chung cho mọi đối tượng dọn tuyết (Player FPP, Robot, Xe tải). |
| `Snow` | `SnowClearerAgent.cs` | Triển khai `ISnowClearer`; hỗ trợ chế độ `CrosshairRaycast` (bắn Raycast từ giữa `Main Camera` xuống mặt sân trong tầm `3.5m – 4.0m`, cập nhật `ClearingOrigin` & `ClearingRangeIndicator`, tự động xúc `SnowCell` trong bán kính khi túi chưa đầy, hút tuyết bay về `CollectPoint` dưới camera) và chế độ `TransformOffset` (cho Robot/Truck GĐ3). |
| `Snow` | `SnowContainer.cs` | Quản lý `CurrentSnow`, `MaxCapacity`, `FillRatio`, `IsFull`, `IsEmpty`, nạp/rút tuyết và bắn sự kiện `OnSnowChanged`. Dùng chung cho Player và Robot/Xe ở GĐ3. |
| `Snow` | `SnowGridManager.cs` | Quản lý Heightfield toàn map `64m × 64m` (`161 × 161` đỉnh) chia thành `8 × 8` `SnowChunk`, sinh cồn tuyết bằng `PerlinNoise` phân 3 vòng (Base/Giữa/Ngoài), khoét giảm độ cao theo falloff mượt, đẩy đỉnh sạch xuống `Y = -0.08f`, chọn vị trí giấu `HiddenCarKey`, tính `% Tuyết đã dọn` theo thể tích & cung cấp tìm điểm tuyết gần nhất cho Robot AI. |
| `Snow` | `SnowChunk.cs` | Quản lý 1 mảnh lưới tuyết `8m × 8m` (`20 × 20` quads, `0.40m`/đỉnh, không `MeshCollider`); tái sử dụng buffer `vertices`/`normals`/`colors` không sinh rác bộ nhớ và chỉ cập nhật khi mảnh bị chạm tới. |
| `Snow` | `SnowFlyEffect.cs` | Di chuyển cục tuyết bay theo đường cong Parabol từ ô tuyết vừa xúc về `CollectPoint` phía dưới `Main Camera` (hoặc từ người chơi vào `MeltingStation`), sau đó trả về pool. |
| `Snow` | `SnowFlyEffectPool.cs` | Object Pool gọn nhẹ cho `SnowFlyEffect` (và particle burst), tránh sinh rác bộ nhớ (`GC Alloc`) khi xúc tuyết liên tục. |
| `Upgrades` | `ToolData.cs` | `ScriptableObject` mô tả từng công cụ (`toolId`, `displayNameVi`, `baseRadius`, `baseClearSpeed`, `unlockCost`, `clearingShape`). |
| `Upgrades` | `UpgradeDefinition.cs` & `UpgradeConfig.cs` | Enum `StatUpgradeType`, struct `StatUpgradeSpec` và `ScriptableObject` `UpgradeConfig` mô tả công thức giá và mức tăng theo từng cấp cho `ClearingRadius`, `BagCapacity`, `MoveSpeed`. |
| `Upgrades` | `UpgradeManager.cs` | Quản lý `Coins`, công cụ đã mở khóa, cấp độ các chỉ số nâng cấp, tính tổng chỉ số hiện tại và đồng bộ tức thì vào `PlayerController`, `SnowClearerAgent`, `SnowContainer`, `PlayerToolVisual` và `ClearingRangeIndicator`. |
| `UI` | `HUDController.cs` | Điều khiển HUD tiếng Việt: **Crosshair** (dấu chấm tâm ngắm chính giữa màn hình, đổi sắc/phản hồi nhẹ khi ngắm trúng tuyết trong tầm với hoặc khi đầy túi), thanh trên cùng (`% Tuyết đã dọn`, `Tiền (Coins)`, thanh `Túi tuyết (X / Max)`, `Công cụ hiện tại`, `Trạng thái nhiệm vụ`), và gợi ý phím mở bảng Nâng cấp (`Tab` / `B` hoặc bước lên `UpgradePad`). |
| `UI` | `UpgradePanelUI.cs` | Bảng Nâng cấp (mua Xẻng, nâng Phạm vi xúc, Sức chứa túi, Tốc độ di chuyển) hiển thị cấp/giá/trạng thái đủ tiền; tự động yêu cầu mở khóa chuột (`CursorLockMode.None`) khi hiện và khóa chuột lại khi đóng. |
| `UI` | `VictoryPanelUI.cs` | Màn hình Chiến Thắng hiển thị chúc mừng, thống kê `% Tuyết đã dọn` & thời gian hoàn thành, nút `Chơi lại`; tự động mở khóa chuột (`CursorLockMode.None`) khi kích hoạt. |

### 4.2. Script mở rộng dự kiến ở Giai đoạn 2 & Giai đoạn 3

| Giai đoạn | Thư mục | Tên Script | Trách nhiệm chính |
|---|---|---|---|
| **GĐ2** | `Core` | `FeedbackManager.cs` | Rung nhẹ `Main Camera` FPP khi xúc tuyết dày/mua nâng cấp, punch scale cho UI & `ToolHolder`. |
| **GĐ2** | `UI` | `FloatingCoinText.cs` | Chữ số `+Coins` nổi lên (pooled) tại `MeltingStation` khi xả tuyết. |
| **GĐ2** | `Audio` | `AudioManager.cs` | Điểm gắn SFX (xúc tuyết, tiếng xu rơi, mua nâng cấp, nhặt chìa khóa, chiến thắng) và BGM mùa đông ấm áp. |
| **GĐ3** | `AI` | `SnowRobotAI.cs` | Dùng `NavMeshAgent` + `SnowClearerAgent` (chế độ `TransformOffset`) + `SnowContainer`: tự tìm cụm tuyết gần nhất → dọn tới khi đầy → tự quay về `MeltingStation` đổ lấy tiền → lặp lại. |
| **GĐ3** | `AI` | `RobotSpawner.cs` | Cho phép mua/nâng cấp số lượng & tốc độ Robot từ `UpgradePanelUI`. |
| **GĐ3** | `Vehicles` | `SnowPlowTruck.cs` | Xe ủi tuyết người chơi có thể mua và lái (ngồi góc nhìn cabin FPP hoặc tự vận hành), dùng chung `SnowClearerAgent` (chế độ `TransformOffset`) với lưỡi ủi rộng và thùng chứa lớn. |

---

## 5. Danh sách Prefab dự kiến (tối giản FPP & chuẩn tách `Visuals`)

| Prefab | Đường dẫn | Hierarchy & Thành phần chính |
|---|---|---|
| **Player** | `Assets/Prefabs/Player/Player.prefab` | `Player` (`CharacterController`, `PlayerController`, `SnowContainer`, `SnowClearerAgent`) → con: `Main Camera` (tầm mắt `y ≈ 1.6m`, `Camera`, `UniversalAdditionalCameraData`, `AudioListener`) → các con của `Main Camera`: `ToolHolder` (góc dưới phải camera, gắn `PlayerToolVisual` → `Visuals` chứa khối găng tối giản/ẩn cho Tay không & model Xẻng lơ lửng) và `CollectPoint` (Transform phía dưới camera làm đích hút tuyết bay về). **Không có thân, đầu, mũ hay ba lô.** |
| **ClearingRangeIndicator** | `Assets/Prefabs/Player/ClearingRangeIndicator.prefab` | `ClearingRangeIndicator` (`ClearingRangeIndicator`) → con: `Visuals` (vòng tròn/đĩa mảnh không Collider, đặt tại điểm Raycast từ tâm ngắm nâng theo độ cao tuyết tại đó và tự scale theo `ClearingRadius`). |
| **SnowFlyChunk** | `Assets/Prefabs/Snow/SnowFlyChunk.prefab` | `SnowFlyChunk` (`SnowFlyEffect`) → con: `Visuals` (Sphere nhỏ màu tuyết trắng, không Collider). |
| **SnowClearParticle** | `Assets/Prefabs/Snow/SnowClearParticle.prefab` | `ParticleSystem` tạo hiệu ứng bụi/hạt tuyết bắn nhẹ lên khi xúc, shader URP Particles Unlit. |
| **MeltingStation** | `Assets/Prefabs/World/MeltingStation.prefab` | `MeltingStation` (`BoxCollider [IsTrigger]`, `MeltingStation`) → con: `Visuals` (bệ lò sưởi + lõi phát sáng cam ấm + đèn Point Light nhẹ), `DepositPoint` (đích tuyết bay vào khi xả). |
| **UpgradePad** | `Assets/Prefabs/World/UpgradePad.prefab` | `UpgradePad` (`BoxCollider [IsTrigger]`, `UpgradePad`) → con: `Visuals` (bệ phát sáng xanh ngọc + cột bảng hiệu đơn giản). |
| **ParkedCar** | `Assets/Prefabs/World/ParkedCar.prefab` | `ParkedCar` (`BoxCollider` vật lý + vùng `Trigger` tương tác, `ParkedCar`) → con: `Visuals` (thân xe, cabin kính, 4 bánh xe, đèn pha — ghép từ primitives dễ thay bằng model xe Blender). |
| **HiddenCarKey** | `Assets/Prefabs/World/HiddenCarKey.prefab` | `HiddenCarKey` (`SphereCollider [IsTrigger]`, `HiddenCarKey`) → con: `Visuals` (chìa khóa vàng phát sáng ghép từ primitives, tự xoay & nhấp nhô khi lộ ra). |
| **MainHUDCanvas** | `Assets/Prefabs/UI/MainHUDCanvas.prefab` | `Canvas` (Screen Space Overlay, `CanvasScaler` Scale With Screen Size `1920x1080`, Match `0.5`, `GraphicRaycaster`) → `Crosshair` (dấu chấm tâm ngắm chính giữa màn hình), `TopHUDPanel`, `MissionBanner`, `ControlsHint`, `UpgradePanel`, `VictoryPanel`. |
| **SnowRobot** *(GĐ3)* | `Assets/Prefabs/AI/SnowRobot.prefab` | `SnowRobot` (`NavMeshAgent`, `SnowRobotAI`, `SnowContainer`, `SnowClearerAgent`) → con: `Visuals`. |
| **SnowPlowTruck** *(GĐ3)* | `Assets/Prefabs/Vehicles/SnowPlowTruck.prefab` | `SnowPlowTruck` (`CharacterController`/`Rigidbody`, `SnowPlowTruck`, `SnowContainer`, `SnowClearerAgent`) → con: `Visuals` (thân xe tải + lưỡi ủi phía trước). |

---

## 6. Checklist chi tiết triển khai theo từng giai đoạn

### Giai đoạn 1 — Bản chơi thử cốt lõi & Endgame (FPP) *(Đã hoàn tất xây dựng, đang chờ người dùng Play test)*

- [x] **1.1. Chuẩn bị cấu trúc thư mục, Layer, Model Blender, Material & Font tiếng Việt**
  - [x] Tạo đủ thư mục trong `Assets/` (`Models`, `Scripts/{Core,Player,Snow,Upgrades,UI}`, `Prefabs/{Player,Snow,World,UI}`, `ScriptableObjects/{Tools,Upgrades}`, `Materials`, `Fonts`).
  - [x] Xuất 5 model Low-Poly `.fbx` bằng Blender 5.3 CLI (`SnowShovel.fbx`, `SnowMound.fbx`, `ParkedCar.fbx`, `CarKey.fbx`, `MeltingStation.fbx`) vào `Assets/Models/` (Apply All Transforms, Origin ở đáy tâm, `1 unit = 1m`) và remap URP Materials.
  - [x] Thêm Layer `Ground` trong `ProjectSettings/TagManager.asset` để Raycast tâm ngắm FPP nhận diện mặt sân ổn định.
  - [x] Tạo bộ URP Materials phân màu sáng sủa, ấm cúng (`Ground`, `Wall`, `Snow`, `GloveMinimal`, `ShovelBlade/Wood/Grip`, `StationMetal/Accent/Glow`, `UpgradePadGlow`, `CarBody/Glass/Wheel/Lights`, `KeyGold/Accent`, `RangeRing`, `WinterSky`).
  - [x] Import TMP Essential Resources và tạo TMP Font Asset `Assets/Fonts/Vietnamese_SDF.asset` (Dynamic OS Font `Segoe UI`) hỗ trợ hiển thị trọn vẹn dấu tiếng Việt.

- [x] **1.2. Hệ thống Tuyết dạng lưới & Kiến trúc Module (`Scripts/Snow/`)**
  - [x] Viết interface `ISnowClearer` và component `SnowContainer` (quản lý sức chứa & sự kiện thay đổi).
  - [x] Viết `SnowCell` (lưu lượng tuyết, hiệu ứng thu nhỏ mượt khi bị xúc, sự kiện `OnCellCleared`).
  - [x] Viết `SnowGridManager` (sinh lưới 18×18 = 270 ô hoạt động, chừa vùng an toàn quanh Base/Car/Spawn, truy vấn dọn tuyết theo bán kính `O(k)`, tính `% Tuyết đã dọn`, chọn vị trí ngẫu nhiên ở vùng xa cho `HiddenCarKey`).
  - [x] Viết `SnowClearerAgent` hỗ trợ chế độ **Crosshair Raycast** (chiếu tia từ tâm ngắm `Main Camera` xuống `Ground` trong tầm với `3.8m`, đặt tâm xúc & vòng tròn `ClearingRangeIndicator` tại điểm trúng, tự động xúc khi túi còn trống, đẩy tuyết bay về `CollectPoint` dưới camera) và chế độ `TransformOffset` sẵn sàng cho GĐ3.
  - [x] Viết `SnowFlyEffect` & `SnowFlyEffectPool` (hiệu ứng cục tuyết bay vòng cung hút về phía dưới camera và bay vào lò sưởi khi xả).

- [x] **1.3. Điều khiển FPP, Camera, Khóa chuột & Dụng cụ lơ lửng (`Scripts/Player/`)**
  - [x] Viết `PlayerController` dùng **New Input System** (`InputSystem.actions.Enable()` khi khởi tạo), đọc `Player/Move` (WASD / mũi tên di chuyển tiến/lùi/sang ngang theo hướng camera, không xoay thân theo hướng chạy) và `Player/Look` (xoay chuột Yaw trên `Player`, Pitch kẹp `[-80°, +80°]` trên `Main Camera` con).
  - [x] Tích hợp cơ chế **khóa chuột giữa màn hình** (`CursorLockMode.Locked`) khi đang chơi và **tự động mở khóa chuột** (`CursorLockMode.None`) khi mở `UpgradePanelUI` hoặc `VictoryPanelUI` (đồng thời dừng xoay camera & xúc tuyết lúc mở UI).
  - [x] Viết `PlayerToolVisual` gắn trên `Main Camera/ToolHolder`: quản lý `ToolHolder/Visuals` (hiển thị khối găng tối giản khi `Tay không`, hiện `SnowShovel.fbx` lơ lửng và lắc nhẹ khi xúc tuyết).
  - [x] Viết `ClearingRangeIndicator` cập nhật vị trí tại điểm Raycast tâm ngắm trên mặt tuyết, scale theo `ClearingRadius` và ẩn khi nhìn ra ngoài tầm với `3.8m`.

- [x] **1.4. Hệ thống Nâng cấp & Công cụ (`Scripts/Upgrades/`)**
  - [x] Tạo `ToolData` (`ScriptableObject`) và 2 asset: `Tool_BareHands.asset` (`Tay không`), `Tool_SnowShovel.asset` (`Xẻng xúc tuyết`).
  - [x] Tạo `UpgradeDefinition` / `UpgradeConfig` và `UpgradeConfig.asset` cho 3 chỉ số (`Phạm vi xúc`, `Sức chứa túi`, `Tốc độ chạy`).
  - [x] Viết `UpgradeManager` (quản lý `Coins`, mua Xẻng, nâng cấp chỉ số, cộng dồn và đồng bộ tức thì vào `PlayerController`, `SnowClearerAgent`, `SnowContainer`, `PlayerToolVisual` và `ClearingRangeIndicator`).

- [x] **1.5. Trạm đổ tuyết, Khu nâng cấp & Vòng lặp Endgame (`Scripts/Core/`)**
  - [x] Viết `MeltingStation` (bước vào tự động xả tuyết trong túi theo luồng nhanh, tạo tuyết bay vào lò sưởi và cộng `Coins`).
  - [x] Viết `UpgradePad` (chỉ dùng `OnTriggerEnter` mở `UpgradePanelUI` + mở khóa chuột, `OnTriggerExit` đóng; nút Đóng và phím `ESC` đóng được bảng ngay cả khi đang đứng trên bệ).
  - [x] Viết `HiddenCarKey` (trigger bán kính `1.5m`, ẩn dưới ô tuyết được chọn ở vùng xa; lộ diện, xoay sáng và cho nhặt khi ô tuyết đó sạch).
  - [x] Viết `ParkedCar` (nhận diện Player có chìa khóa tiến gần để kích hoạt Chiến Thắng).
  - [x] Viết `GameManager` (quản lý trạng thái nhiệm vụ, điều phối khóa/mở khóa chuột tập trung, sự kiện thắng, `RestartGame()`).

- [x] **1.6. Giao diện UI Canvas tiếng Việt & Tâm ngắm (`Scripts/UI/`)**
  - [x] Thiết lập `EventSystem` dùng **`InputSystemUIInputModule`** (tương thích `activeInputHandler: 1`).
  - [x] Dựng `MainHUDCanvas` + `HUDController`: dấu chấm tâm ngắm **Crosshair** ở chính giữa màn hình (phản hồi nhẹ khi ngắm trúng vùng tuyết trong tầm với), thanh trên cùng gồm `% Tuyết đã dọn`, `Tiền (Coins)`, thanh `Túi tuyết (X / Max)`, `Công cụ hiện tại`, thanh `Nhiệm vụ` (`Hãy dọn tuyết để tìm Chìa khóa xe!` → `Đã có chìa khóa! Quay lại xe hơi!`), và phím mở nhanh bảng Nâng cấp (`Tab` / `B`).
  - [x] Dựng `UpgradePanelUI` (nút mua Xẻng + 3 nút nâng chỉ số + nút Đóng, tự động mở/khóa chuột khi bật/tắt).
  - [x] Dựng `VictoryPanelUI` (màn hình Chiến Thắng + nút `Chơi lại`, tự động mở khóa chuột).

- [x] **1.7. Lắp ráp Prefabs, Dựng Scene `Assets/Scenes/MainGame.unity` & Kiểm thử**
  - [x] Tạo đầy đủ 10 Prefabs (tối giản `Player.prefab` không thân/tay/ba lô, có `Main Camera` → `ToolHolder/Visuals` & `CollectPoint`; gắn 5 model `.fbx` vào đúng node `Visuals` của từng Prefab).
  - [x] Dựng Scene `Assets/Scenes/MainGame.unity`: ánh sáng mùa đông sáng sủa ấm áp + `Global Volume`, mặt sân (Layer `Ground`) + tường chắn ranh giới, `SnowGridManager`, `Player`, `ClearingRangeIndicator`, `MeltingStation`, `UpgradePad`, `ParkedCar`, `HiddenCarKey`, `MainHUDCanvas`, `EventSystem`.
  - [x] Thêm `Assets/Scenes/MainGame.unity` vào `ProjectSettings/EditorBuildSettings.asset` (index `0`).
  - [x] Kiểm tra biên dịch **0 compiler errors** và kiểm tra Play Mode (`Stage1Verify`: 270 ô tuyết, 329 Renderers 0 `Default-Material`, 0 lỗi Console runtime).
  - [x] Hoàn tất Giai đoạn 1 và được người dùng xác nhận chuyển sang Giai đoạn 2.

---

### Giai đoạn 2 — Mở rộng Gameplay & Cảm giác chơi "Đã tay" *(Đã hoàn tất xây dựng, đang chờ người dùng Play test)*

- [x] **2.1. Công cụ mới: Máy thổi tuyết (`SnowBlower`)**
  - [x] Tạo `Tool_SnowBlower.asset` (`baseRadius = 3.1m`, `baseClearSpeed = 7.8`, `unlockCost = 140`, `clearingShape = "Cone"`, tầm ngắm `4.6m`).
  - [x] Xuất `Assets/Models/SnowBlower.fbx` bằng Blender 5.3 CLI, remap URP Material, gắn `SnowBlowerVisual` + `BlowerJetParticle` vào `Main Camera/ToolHolder/Visuals` trong `Player.prefab`.
  - [x] Bổ sung nhánh mua `Máy thổi tuyết` (`BlowerRow`) trong `UpgradeManager` & `UpgradePanelUI`.
- [x] **2.2. Tuyết nhiều lớp dày hơn (Multi-layer Snow)**
  - [x] Mở rộng `SnowGridManager` & `SnowCell` hỗ trợ phân vùng 3 lớp tuyết (L1: 42 ô, L2: 110 ô, L3: 118 ô — chuyển sắc từ trắng xốp → xanh băng nhạt → lam băng sâu, chiều cao tăng dần).
  - [x] Khu vực xa (bao gồm ô giấu `HiddenCarKey`) có tuyết nhiều lớp dày hơn (`L3`) tạo cảm giác tiến trình rõ rệt.
- [x] **2.3. Game Feel ("Đã tay") & Điểm gắn Âm thanh**
  - [x] Tạo `FeedbackManager.cs`: rung nhẹ `Main Camera` FPP khi phá tầng tuyết dày/mở khóa công cụ/lộ chìa khóa/chiến thắng, hiệu ứng nảy (`PunchScale` unscaled time) cho nút nâng cấp, số Xu, banner nhiệm vụ và `ToolHolder`.
  - [x] Tạo `FloatingCoinText.cs` & `FloatingCoinText.prefab`: hiệu ứng chữ số `"+X Xu"` nổi lên (pooled) tại `MeltingStation` khi quy đổi tuyết, kết hợp mượt hóa thanh `Túi tuyết`.
  - [x] Tạo `AudioManager.cs` + 9 file `.wav` trong `Assets/Audio/` gắn sẵn vào Inspector (tiếng xúc tuyết, phá tuyết dày, máy thổi tuyết, xu rơi, mua nâng cấp, lộ/nhặt chìa khóa, chiến thắng và BGM mùa đông êm ái), kiểm tra Play Mode (`Stage2Verify`: `Issues=0`, 0 lỗi Console).
  - [x] Hoàn tất Giai đoạn 2 và được người dùng xác nhận chuyển sang Giai đoạn 3.

---

### Giai đoạn 3 — Tự động hóa & Phương tiện hạng nặng *(Đã hoàn tất toàn bộ)*

- [x] **3.1. Robot tự động xúc tuyết (`SnowRobotAI`)**
  - [x] Thêm `NavMeshSurface` lên `Environment` trong `MainGame.unity`, bake và lưu `Assets/Scenes/MainGame_NavMesh.asset`; bổ sung `NavMeshObstacle` (`carving = true` cho `ParkedCar`, `carving = false` cho `SnowPlowTruck`).
  - [x] Xuất `Assets/Models/SnowRobot.fbx` bằng Blender 5.3 CLI, tạo `SnowRobot.prefab` (node `Visuals` tách riêng) gắn `NavMeshAgent` + `Rigidbody (isKinematic)` + `CapsuleCollider` + `SnowContainer` + `SnowClearerAgent` (`TransformOffset`) + `SnowRobotAI`.
  - [x] Viết `SnowRobotAI.cs`: vòng lặp AI (Tìm cụm tuyết gần nhất → Di chuyển & dọn tuyết → Đầy khoang thì quay về `MeltingStation` đổ lấy `Coins` cho người chơi → Tiếp tục).
  - [x] Viết `RobotSpawner.cs` và thêm mục mua Robot (`0/4`) & nâng cấp Tốc độ Robot (`0/3`) trên `UpgradePanelUI`.
- [x] **3.2. Xe tải ủi tuyết (`SnowPlowTruck`)**
  - [x] Xuất `Assets/Models/SnowPlowTruck.fbx` bằng Blender 5.3 CLI, tạo `SnowPlowTruck.prefab` (node `Visuals` tách riêng) gắn `CharacterController` + `NavMeshObstacle` + `SnowContainer (120)` + `SnowClearerAgent` (`TransformOffset`, bán kính lưỡi ủi rộng `2.6m`, tốc độ `18`) + `SnowPlowTruck`.
  - [x] Viết `SnowPlowTruck.cs`: mua mở khóa từ bảng Nâng cấp (`260 Xu`), hiển thị gợi ý & nhấn `[E]` để lên/xuống xe lái từ góc nhìn cabin FPP (W/S tiến lùi, A/D bẻ lái, hỗ trợ nhặt Chìa khóa & kích hoạt Chiến Thắng), tự đổ tuyết khi đi ngang `MeltingStation`.
  - [x] Mở rộng `UpgradePanelUI` sang bố cục 2 cột × 4 hàng sắc nét, kiểm tra Play Mode & NavMesh Validation (`Stage3Verify`: `Cells=255, Robots=1, TruckUnlocked=True, NavMesh=OK, Renderers=318, Issues=0`, 0 lỗi Console).

---

### Nâng cấp Map `64m × 64m` & Lưới Tuyết Biến Dạng Chia Mảnh (`SnowChunk`) *(Đã xong kỹ thuật, đang chờ Play test)*

- [x] **1. Lưới tuyết biến dạng chia mảnh (`SnowChunk` + `SnowGridManager` + Shader URP)**
  - [x] Xóa `SnowCell.cs` / `SnowCell.prefab` (không còn spawn khối Sphere rời).
  - [x] Tạo custom shader [URP_SnowVertexColor.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_SnowVertexColor.shader) cho `Mat_Snow.mat` (trắng tinh khiết `#FFFFFF`, Smoothness `0.20`, nhận Vertex Color xanh băng nhạt `#DCEEFF` ở chân tuyết & rãnh khoét, có `ShadowCaster` và `DepthOnly`).
  - [x] Viết `SnowChunk.cs` (lưới `8 × 8` mảnh, mỗi mảnh `20 × 20` quads ~ `0.40m`/đỉnh, không `MeshCollider`, buffer tái sử dụng giữ 60 FPS).
  - [x] Nâng cấp `SnowGridManager.cs`: tạo cồn tuyết `Mathf.PerlinNoise` tự nhiên (`0.38m – 1.20m`), khoét mịn theo đường cong falloff, đẩy đỉnh sạch (`<= 0.01f`) xuống `Y = -0.08f` chống Z-fighting, cập nhật pháp tuyến liên mảnh mượt mà không hở mép, tính `% Tuyết đã dọn` theo thể tích.
  - [x] Cập nhật `HiddenCarKey.cs` & `GameManager.cs` kiểm tra trực tiếp `GetSnowHeightAtWorldPos` `< 0.05m` để lộ chìa khóa.
  - [x] Cập nhật `SnowClearerAgent.cs` nâng `ClearingRangeIndicator` theo độ cao mặt tuyết tại điểm Raycast `Ground`.
- [x] **2. Mở rộng Map `64m × 64m`, Ánh sáng mùa đông & Cân bằng thông số**
  - [x] Mở rộng `Ground` + 4 tường bao thành `64m × 64m` trong `MainGame.unity`, dời cụm Base (`Player`, `ParkedCar`, `MeltingStation`, `UpgradePad`, `SnowPlowTruck`) vào trung tâm sân sạch và re-bake `MainGame_NavMesh.asset`.
  - [x] Thiết lập 3 vùng tuyết (Base sạch `R ≤ 7.4m`, Vòng giữa `0.38m – 0.65m`, Vòng ngoài `0.82m – 1.20m`, giấu chìa khóa cách spawn `>= 25.5m`).
  - [x] Chỉnh ánh sáng mùa đông (`Directional Light` trắng ấm + bóng đổ xanh nhạt, Skybox & sương mù trong trẻo, `m_ShadowDistance = 85`).
  - [x] Cân bằng `UpgradeConfig.asset` & `PlayerController` / `MeltingStation` / `SnowPlowTruck`: tốc độ chạy cơ bản `6.5 m/s`, sức chứa túi cơ bản `22`, nâng cấp tối đa `8` cấp cho Phạm vi / Túi / Tốc độ.
- [x] **3. Play test bản nâng cấp Map `64m × 64m` & Lưới Tuyết `SnowChunk` trước khi bổ sung model Blender** *(Đã đạt 0 lỗi, 24,341 đỉnh tuyết, chống Z-fighting `-0.08f`)*

---

### Nâng cấp Đồ họa Đợt 1 bằng Blender 5.3 (Stylized Low-Poly Mùa Đông Ấm Cúng) *(Đã hoàn tất & sẵn sàng Play test)*

- [x] **1. Thiết kế & xuất 8 model Stylized Low-Poly bằng Blender 5.3 (`fbx_unity`, Origin đáy tâm, `1 unit = 1m`) + QA 4 góc**
  - [x] `WinterMitten.fbx`: Đôi găng tay len mùa đông bo tròn có cổ lông & viền xanh gắn vào `BareHandsVisual`.
  - [x] `SnowShovel.fbx`: Xẻng xúc tuyết cán gỗ tay cầm chữ D và lưỡi kim loại uốn cong gắn vào `SnowShovelVisual`.
  - [x] `ParkedCar.fbx`: Xe hơi Low-Poly mùa đông có bánh xe, đèn pha/hậu phát sáng, kính lái nghiêng & phủ nhẹ tuyết gắn vào `ParkedCar/Visuals`.
  - [x] `MeltingStation.fbx`: Lò sưởi gạch-kim loại có ống khói phủ tuyết và buồng lửa phát sáng cam ấm gắn vào `MeltingStation/Visuals`.
  - [x] `CarKey.fbx`: Chìa khóa vàng kim vòng móc liền mạch, móc xanh và răng chìa rõ nét gắn vào `HiddenCarKey/Visuals`.
  - [x] `PineTreeSnow.fbx`, `WoodenFence.fbx`, `StreetLamp.fbx`: Bộ trang trí cảnh quan mùa đông gắn vào 3 Prefab mới trong `Assets/Prefabs/World/`.
- [x] **2. Trang trí viền cảnh quan Map `64m × 64m` & Remap URP Materials**
  - [x] Tắt `MeshRenderer` trên 4 bức tường `Wall_North/South/East/West` (giữ nguyên `BoxCollider` tàng hình khóa biên map) và bổ sung `SnowMeadowSkirt` nền tuyết ngoài rào.
  - [x] Rải `64` đoạn `WoodenFence`, `141` cây thông `PineTreeSnow`, `10` cột đèn `StreetLamp` phát sáng vàng ấm quanh Base & chu vi sân, đồng bộ URP Lit Material (`0` `Default-Material`, `0` lỗi shader).
  - [x] Re-bake `MainGame_NavMesh.asset` và kiểm tra Play Mode (`0` lỗi Console).

---

### Nâng cấp Trạm trú ẩn Bắc Cực (`Arctic Outpost`) & Mở rộng Map `96m × 96m` *(Đã hoàn tất, sẵn sàng Play test mở cửa sắt)*

- [x] **1. Commit checkpoint GitHub & Model 3D Bắc Cực bằng Blender 5.3**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before Arctic Warehouse and Map Expansion"`.
  - [x] Tạo & kiểm tra ảnh 4 góc cho `ArcticWarehouse.fbx` (`10m × 12m`, cửa `4.5m × 3.2m`, mái tuyết), `HeavyIronDoor.fbx` (sọc cảnh báo đen-vàng), `InteriorHeater.fbx` và `Workbench.fbx`.
- [x] **2. Cơ chế Cửa sắt công nghiệp & Bầu không khí Bắc Cực**
  - [x] Tạo `HeavyIronDoorController.cs`: cửa bắt đầu **ĐÓNG**, bảng nút phát sáng trong/ngoài, nhấn `[E]` trong `3.5m` để trượt thẳng lên mượt mà (`openHeightOffset = 3.12m`), tự cập nhật `BoxCollider` & `NavMeshObstacle`.
  - [x] Tạo `ArcticSnowfallController.cs` + `ParticleSystem` tuyết rơi ngoài trời kèm `SnowCullBox` trigger không cho tuyết rơi xuyên mái nhà kho; bật sương mù Bắc Cực `ExponentialSquared`.
- [x] **3. Bố cục mới & Mở rộng Map `96m × 96m`**
  - [x] Mở rộng `Ground`, tường collider tàng hình, `96` hàng rào gỗ, `193` cây thông tuyết & `14` đèn đường bao quanh sân `96m × 96m`.
  - [x] Cập nhật `SnowGridManager.cs` sang lưới `12 × 12` `SnowChunk` (`144` mảnh, đỉnh `0.50m`) kèm `IndoorExclusionBounds` triệt tiêu tuyết trong nhà kho và hiên cửa `2.4m`.
  - [x] Đặt `Player`, `MeltingStation` (`InteriorHeater`) và `UpgradePad` (`Workbench`) bên trong nhà kho có đèn vàng ấm; `ParkedCar` kẹt giữa tuyết ngoài cửa `8.2m`; `HiddenCarKey` cách spawn `>= 36m`; re-bake `MainGame_NavMesh.asset`.
- [ ] **4. Người dùng Play test mở cửa sắt bước ra ngoài bãi tuyết `96m × 96m`**

---

### Hệ thống Thân nhiệt & Chống lạnh Bắc Cực (`TemperatureSystem`) *(Đã triển khai & kiểm thử)*

- [x] **1. Logic Thân nhiệt & Vùng sưởi ấm (`WarmZoneTrigger` + `PlayerTemperature`)**
  - [x] Tạo [WarmZoneTrigger.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/WarmZoneTrigger.cs) (`BoxCollider [IsTrigger]`) gắn vào `WarmZoneVolume` trong [ArcticWarehouse.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/World/ArcticWarehouse.prefab) (`+25%/giây`) và [MeltingStation.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/World/MeltingStation.prefab) (`+30%/giây`).
  - [x] Tạo [PlayerTemperature.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/PlayerTemperature.cs) gắn lên [Player.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/Player/Player.prefab): khởi đầu `100%` trong nhà, giảm `~2.75%/giây` ngoài trời (tăng tối đa `1.55x` khi đi xa nhà kho vào vùng tuyết dày, giảm `0.65x` khi lái `SnowPlowTruck`, tạm dừng khi mở bảng UI).
  - [x] Xử lý cứu hộ khi thân nhiệt về `0%` không gây ức chế: giữ nguyên toàn bộ `Coins` và nâng cấp, chớp màn hình `1.0s`, hiện thông báo *"Bạn đã bị cóng lạnh! Đã quay về nhà kho sưởi ấm..."*, dịch chuyển về trong nhà kho với `100%` thân nhiệt và chỉ rơi mất `30%` tuyết trong túi hiện tại.
- [x] **2. Phản hồi hình ảnh & HUD tiếng Việt (`HUDController` + `MainHUDCanvas`)**
  - [x] Tạo texture sương giá [Tex_FrostVignette.png](file:///c:/UnityFile/CleanSnow/Assets/Materials/Tex_FrostVignette.png) (`Sprite`) và gắn `FrostVignetteOverlay` phủ viền màn hình khi thân nhiệt `< 35%`.
  - [x] Cập nhật [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) & [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab): thêm `TemperaturePanel` (`Thân nhiệt: X%` đổi màu Cam ấm → Xanh lạnh → Xanh đậm), `ColdWarningBanner` nhấp nháy (`"Quá lạnh! Mau quay về nhà kho!"` kèm rung camera nhẹ `< 15%`), `FreezeFlashOverlay` và `FreezeToastBanner`.
- [x] **3. Nâng cấp Áo giữ nhiệt (`ThermalSuit`) trong `UpgradeManager`**
  - [x] Cập nhật [UpgradeDefinition.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeDefinition.cs), [UpgradeConfig.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeConfig.cs) & `UpgradeConfig.asset`: thêm `StatUpgradeType.ThermalSuit` (`"Áo giữ nhiệt"`, tối đa `8` cấp, giảm `13%/cấp` tốc độ mất thân nhiệt ngoài trời).
  - [x] Cập nhật [UpgradeManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeManager.cs) & [UpgradePanelUI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/UpgradePanelUI.cs): bố cục `5 × 2` có dòng `ThermalSuitRow` đồng bộ hệ số chống lạnh sang `PlayerTemperature`.

---

### Mở rộng Map `128m × 128m`, 4 Khu vực mở khóa & Điều kiện thắng `100%` Tuyết *(Đã hoàn tất, sẵn sàng Play test)*

- [x] **1. Commit checkpoint GitHub & Mở rộng Map `128m × 128m` chia 4 Khu vực (`ZoneManager` + `ZoneUnlockGate`)**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before 128x128 Unlockable Zones and 100% Clear Win"`.
  - [x] Tạo [ZoneManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/ZoneManager.cs) chia map `128m × 128m` (`X ∈ [-64, 64]`, `Z ∈ [-24, 104]`) thành 4 Khu vực liên thông khớp ranh giới `SnowChunk` (`16 × 16` mảnh × `14` quads, đỉnh `~0.57m`):
    1. **Khu 1 — Sân Nhà Kho** (Mở sẵn, tuyết `0.4m`, hệ số tiền `x1.0`, thưởng hoàn thành `+100 Xu`).
    2. **Khu 2 — Bãi Tập Kết** (`150 Coins`, tuyết `0.7m`, hệ số tiền `x1.5`, thưởng `+250 Xu`).
    3. **Khu 3 — Trạm Năng Lượng** (`450 Coins`, tuyết `1.0m`, hệ số tiền `x2.2`, thưởng `+500 Xu`).
    4. **Khu 4 — Bãi Trực Thăng Bắc Cực** (`1000 Coins`, tuyết `1.3m`, hệ số tiền `x3.0`, thưởng `+1000 Xu`).
  - [x] Tạo [ZoneUnlockGate.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/ZoneUnlockGate.cs) gắn lên 3 cổng (`Z = 16, 48, 72`) có hàng rào `BoxCollider` + `NavMeshObstacle (carving = true)`, bệ mở khóa phát sáng đổi màu theo số `Coins`, biển 3D tiếng Việt (`Mở khóa Khu X - Giá Coins [E]`) và hạt nổ băng tuyết khi nhấn `[E]`.
  - [x] Cập nhật [SnowGridManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowGridManager.cs), [SnowContainer.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowContainer.cs), [SnowClearerAgent.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowClearerAgent.cs) và [MeltingStation.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/MeltingStation.cs): chặn xúc tuyết & chặn `SnowRobotAI` vào khu chưa mở, nhân hệ số tiền tuyết theo từng khu khi quy đổi.
  - [x] Mở rộng `Ground`, tường collider, rào gỗ/thông/đèn viền `128m × 128m`, bổ sung cụm công trình Khu 2–4 (kèm Bãi Trực Thăng chữ **H** chìm dưới tuyết Khu 4) và re-bake `MainGame_NavMesh.asset`.
- [x] **2. Điều kiện thắng Dọn sạch `100%` Tuyết & Tự hoàn thành `98.5% -> 100%`**
  - [x] Kích hoạt quy tắc `98.5% -> 100%` cho từng khu trong `ZoneManager` & `SnowGridManager.ForceClearZone(zoneIndex)`: tự tan sạch `1.5%` vụn tuyết còn lại, thưởng `Coins` hoàn thành khu và hiện banner chúc mừng.
  - [x] Bỏ giấu chìa khóa ngẫu nhiên: cập nhật [HiddenCarKey.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/HiddenCarKey.cs), [HiddenCarKey.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/World/HiddenCarKey.prefab) và [GameManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/GameManager.cs) để tự động bật Chìa khóa xe rực sáng kèm cột sáng vàng (`LightBeaconPillar`) ngay trước `ParkedCar` khi cả 4 khu đạt `100%`.
- [x] **3. Cập nhật HUD & Cân bằng Nâng cấp `Cấp 10`**
  - [x] Cập nhật [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) & [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab): hiển thị **`Tổng tuyết đã dọn: XX.X%`**, panel **`Khu hiện tại (Khu X/4): XX%`** và `EventToastBanner`.
  - [x] Nâng giới hạn nâng cấp lên `Cấp 10` trong [UpgradeConfig.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeConfig.cs) & `UpgradeConfig.asset` cho cả 4 chỉ số (`Phạm vi xúc`, `Sức chứa túi`, `Tốc độ chạy`, `Áo giữ nhiệt`), cập nhật [SnowPlowTruck.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Vehicles/SnowPlowTruck.cs) & [PlayerTemperature.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/PlayerTemperature.cs) khớp map `128m × 128m`.
- [ ] **4. Người dùng Play test mở cổng 4 khu vực và chinh phục `100%` tuyết** *(Đã thay thế sang Map Mở Núi Tuyết theo yêu cầu mới)*

---

### Tối ưu Đồ họa Sắc nét URP, Thiết kế lại UI Dark Frosted Glass & Map Mở `128m × 128m` Núi Tuyết Khổng Lồ *(Đã hoàn tất, sẵn sàng Play test)*

- [x] **1. Commit checkpoint GitHub & Sửa triệt để lỗi mờ (URP Crispness)**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before Crisp UI/Graphics and Open Map with Snow Mountains"`.
  - [x] Cấu hình [PC_RPAsset.asset](file:///c:/UnityFile/CleanSnow/Assets/Settings/PC_RPAsset.asset) (`m_RenderScale = 1.0`, `m_MSAA = 4`, `4096px` shadowmap, `4 Cascades`, `ShadowDistance = 145m`) và tắt FXAA trên `Main Camera` để giữ cạnh 3D sắc nét.
  - [x] Cấu hình [MainGameVolumeProfile.asset](file:///c:/UnityFile/CleanSnow/Assets/Settings/MainGameVolumeProfile.asset), `DefaultVolumeProfile.asset` & `SampleSceneProfile.asset`: tắt hoàn toàn `Depth of Field`, `Motion Blur` và `Vignette`; đặt `Bloom` (`Intensity = 0.05`, `Threshold = 1.4`) kèm `Tonemapping Neutral` + `ColorAdjustments` tăng tương phản.
  - [x] Đẩy `RenderSettings.fog` sang `FogMode.Linear` (`55m → 160m`), cân chỉnh `Directional Light` góc `34° / -38°` và [URP_SnowVertexColor.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_SnowVertexColor.shader) (`Smoothness = 0.12`, `SparkleStrength = 0.04`, ice-blue `#BFDFFF` ở sườn rãnh) để núi tuyết nổi khối rõ nét, không bị bệt trắng.
- [x] **2. Làm lại hoàn toàn UI/UX Dark Frosted Glass & Font 2048×2048 SDFAA**
  - [x] Nâng cấp [Vietnamese_SDF.asset](file:///c:/UnityFile/CleanSnow/Assets/Fonts/Vietnamese_SDF.asset) lên `72pt`, `2048 × 2048`, `SDFAA` (`AtlasPopulationMode.Dynamic` kèm đầy đủ ký tự tiếng Việt); đặt `CanvasScaler` chuẩn `Scale With Screen Size (1920 × 1080, Match = 0.5)`.
  - [x] Tạo bộ UI Sprite bo góc sắc nét (`Tex_GlassCard.png` nền `#0F172A` alpha `0.84` viền `#38BDF8`, `Tex_GlassButton.png`, `Tex_BarTrack.png`, `Tex_CrosshairDot.png` & `Tex_CrosshairRing.png` viền đen chống chìm trên tuyết trắng).
  - [x] Thiết kế lại [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab) & [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs):
    - Chính giữa phía trên: **`TIẾN ĐỘ DỌN TUYẾT: XX.X% / 100%`** với thanh progress bar lớn chuyển xanh lá khi đạt `100%`.
    - Góc trên trái: `Tiền` + `Công cụ hiện tại`; Góc trên phải: nút `Nâng cấp [Tab]`.
    - Góc dưới trái: Thanh `Túi tuyết (X / Max)` + Thanh `Thân nhiệt`; Góc dưới phải: `ControlsHintPanel`; làm mới đồng bộ `UpgradePanelUI` và `VictoryPanelUI` theo phong cách Dark Frosted Glass.
- [x] **3. Map Mở `128m × 128m` duy nhất & 6 Ngọn Núi Tuyết Khổng Lồ có thể đào xuyên**
  - [x] Xóa hoàn toàn hệ thống chia 4 khu & cổng khóa (`ZoneManager`, `ZoneUnlockGate`, `ZoneGates`, `ZoneLandmarks`), re-bake `MainGame_NavMesh.asset` cho toàn map mở `128m × 128m`.
  - [x] Cập nhật [SnowGridManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowGridManager.cs) & [SnowChunk.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowChunk.cs): mở rộng bounds (`Y = 9.0m`), giữ sân nhà kho/xe `0.4m – 0.68m` và dựng 6 ngọn núi tuyết Gaussian + Perlin (`3.6m – 6.5m`).
  - [x] Bổ sung `RaycastSnowSurface(Ray, reach, out Vector3)` trong `SnowGridManager` và ưu tiên trong [SnowClearerAgent.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowClearerAgent.cs) (`reach = 4.2m – 5.2m`) để tâm ngắm chĩa thẳng vào sườn núi tuyết cao vẫn khoét/đào xuyên từ từ xuống mặt đất, kèm hệ số thưởng Xu tăng theo chiều cao tuyết (lên tới `3.5×`).
  - [x] Giữ quy tắc `98.5% -> 100%` toàn map (`OnMapCleared100Percent`): tự tan nốt `1.5%` tuyết vụn còn sót lên tròn `100.0%` và bật ngay Chìa khóa xe kèm cột sáng trước `ParkedCar` để người chơi nhặt & chạm xe chiến thắng.
- [x] **4. Người dùng Play test độ nét đồ họa, UI Dark Frosted Glass và cảm giác đào Núi Tuyết** *(Đã mở rộng lên Hành tinh Tuyết 160m × 160m và kiểm thử)*

---

### Tái Cấu Trúc Hành Tinh Tuyết `160m × 160m` & Rà Soát Sửa Lỗi Toàn Diện *(Đã hoàn tất, sẵn sàng Play test)*

- [x] **Bước 0 — Checkpoint GitHub trước khi tái cấu trúc**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before Snow Planet Rebuild and Bugfix Audit"` (`8c91307`).
- [x] **1. Dọn sạch tàn dư cũ & Tái thiết kế Hành tinh Tuyết `160m × 160m`**
  - [x] Xóa toàn bộ cây thông (`Pine*`), đèn đường (`StreetLamp*`), hàng rào gỗ (`Fence_*`), `ScenicBorder`, `SnowMeadowSkirt` và hệ thống 4 khu cũ khỏi [MainGame.unity](file:///c:/UnityFile/CleanSnow/Assets/Scenes/MainGame.unity).
  - [x] Dựng vòng núi băng chân trời 360° bằng Blender 5.3 tại [PlanetaryVistaRing.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/PlanetaryVistaRing.fbx) (`1,920` tris, 3 material tuyết/băng/vách đá, không Collider) kết hợp thảm tuyết chân trời `SnowHorizonApron` và cực quang [URP_AuroraRibbon.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_AuroraRibbon.shader).
  - [x] Chỉnh mặt nền đá băng tối màu [Mat_Ground.mat](file:///c:/UnityFile/CleanSnow/Assets/Materials/Mat_Ground.mat) (`#2D3748`), mở rộng `Ground` và 4 tường vô hình lên `160m × 160m`, re-bake [MainGame_NavMesh.asset](file:///c:/UnityFile/CleanSnow/Assets/Scenes/MainGame_NavMesh.asset).
  - [x] Giữ nguyên trạm trung tâm cô độc: `ArcticWarehouse`, `HeavyIronDoor`, `MeltingStation`, `UpgradePad` và `ParkedCar` cách cửa `~8m`; mở rộng `indoorExclusionBoxes` (`WarehouseAndPorch`: size `11.8 × 6.0 × 15.5`, feather `1.8`) để không có tuyết lọt vào nhà hoặc cửa sắt.
- [x] **2. Hệ thống lưới tuyết & 7 Ngọn Núi Tuyết `4.2m – 7.4m` (`20 × 20` chunks, 60 FPS)**
  - [x] Cập nhật [SnowGridManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowGridManager.cs) & [SnowChunk.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowChunk.cs): `400` mảnh (`20 × 20 × 14` quads, bước đỉnh `~0.571m`), 0 `MeshCollider`, batch `FlushDirtyChunks` mỗi frame trong `LateUpdate()`, 3 tầng FBM Perlin Noise + 7 đỉnh núi tuyết (`4.2m – 7.4m`), hạ đỉnh sạch xuống `Y = -0.12f` chống Z-fighting.
  - [x] Tinh chỉnh `RaycastSnowSurface(Ray, reach, out Vector3)` bước dò `0.15m` với tầm với `4.5m` (máy thổi `5.5m`) trong [SnowClearerAgent.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowClearerAgent.cs), gắn xoay [ClearingRangeIndicator.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/ClearingRangeIndicator.cs) ôm sát pháp tuyến sườn dốc, đồng thời giữ tính năng đứng trên mặt đồi tuyết chắc như cát nén.
- [x] **3. Khử mờ URP & Giao diện Dark Frosted Glass + Crosshair viền đen**
  - [x] Đặt `MSAA = 4x`, `Render Scale = 1.0`, tắt `Depth of Field`, `Motion Blur`, `FXAA`, giảm `Bloom` (`intensity = 0.04`, `threshold = 1.45`), đẩy sương mù tuyến tính `FogMode.Linear` (`85m → 240m`), [URP_SnowVertexColor.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_SnowVertexColor.shader) (`Smoothness = 0.18`).
  - [x] Tạo lại sprite `Tex_CrosshairDot.png` & `Tex_CrosshairRing.png` viền đen nền trong suốt sắc nét, cập nhật [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) & [GameManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/GameManager.cs): khi đạt `>= 98.5%` tự tan sạch lên `100.0%`, bật ngay Chìa khóa xe kèm banner **"ĐÃ DỌN SẠCH 100% HÀNH TINH TUYẾT! Hãy quay lại xe hơi để về nhà!"** và chạm `ParkedCar` để mở `VictoryPanelUI`.
- [x] **4. Rà soát & Vá dứt điểm lỗi cũ**
  - [x] New Input System (`activeInputHandler = 1`, `InputSystemUIInputModule` trên `EventSystem`, pointer look trong [PlayerController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/PlayerController.cs) & [SnowPlowTruck.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Vehicles/SnowPlowTruck.cs) không nhân `Time.deltaTime`).
  - [x] [UpgradePad.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/UpgradePad.cs) dùng `OnTriggerEnter`/`OnTriggerExit` kèm đếm collider; [GameManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/GameManager.cs) bỏ chọn EventSystem khi đóng UI để tránh kẹt chuột/phím và đồng bộ `CursorLockMode` liên tục.
  - [x] [HeavyIronDoorController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/HeavyIronDoorController.cs) thêm debounce chống kẹt khi bấm `E` liên tục, tự đảo chiều mở nếu người chơi đứng kẹt dưới khe cửa, và gọi `Physics.SyncTransforms()`.
  - [x] Cân bằng [PlayerTemperature.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/PlayerTemperature.cs), [UpgradeConfig.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeConfig.cs), [UpgradeManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeManager.cs) & [RobotSpawner.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/AI/RobotSpawner.cs) cho hành tinh `160m × 160m` (chạy khởi đầu `7.0 m/s`, túi `28`, nâng cấp tối đa `12` cấp).
- [x] **5. Người dùng bấm Play test bản Hành tinh Tuyết `160m × 160m`** *(Đã nâng cấp tiếp sang đợt Cân bằng Tay Không, Shop 3 Tab, Model Blender & Robot/Cột Sưởi bên dưới)*

---

### Cân Bằng Đào Tay Không, Shop Phân Mục 3 Tab & Bộ Model Dụng Cụ Blender *(Đã hoàn tất & kiểm thử Play Mode)*

- [x] **Bước 0 — Checkpoint GitHub trước khi chỉnh sửa**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before Hand Digging Rebalance, Tabbed Shop UI and New Blender Tools"` (`84ae3fd`).
- [x] **1. Cân bằng Tay Không & Lộ trình 5 Dụng cụ (`1–5`) + Chống hụt đỉnh lưới**
  - [x] Cập nhật [ToolData.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/ToolData.cs), [ISnowClearer.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/ISnowClearer.cs), [SnowClearerAgent.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowClearerAgent.cs) và [PlayerToolVisual.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/PlayerToolVisual.cs):
    - `[1]` Tay không (`bare_hands`): bán kính `0.75m`, tốc độ `0.65`, tầm với `2.8m`, `falloffExponent = 2.4`, hạt bay thưa, động tác cào tay chậm.
    - `[2]` Xẻng xúc tuyết (`snow_shovel`, `45 Xu`): `1.45m` / `2.0` / `3.5m`.
    - `[3]` Bàn cào bản rộng (`wide_pusher`, `180 Xu`): `2.35m` / `3.8` / `4.0m`.
    - `[4]` Máy thổi tuyết (`snow_blower`, `550 Xu`): `3.40m` / `7.0` / `4.8m` (thổi nón).
    - `[5]` Súng khò nhiệt (`thermal_melter`, `1500 Xu`): `4.80m` / `13.0` / `6.0m` (thổi nón + ánh sáng/hơi nhiệt cam, vòng [ClearingRangeIndicator.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/ClearingRangeIndicator.cs) đổi màu cam).
  - [x] Bổ sung `TryCarveSingleVertex` và cơ chế fallback đỉnh tuyết gần nhất trong [SnowGridManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowGridManager.cs) để bán kính `0.75m` không bị lọt giữa các đỉnh lưới.
  - [x] Đổi nâng cấp `Phạm vi phụ trợ` trong [UpgradeConfig.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeConfig.cs) sang hệ số `+8%` mỗi cấp (tối đa `10` cấp) nhân trực tiếp vào dụng cụ đang cầm.
- [x] **2. Tạo 7 Model Stylized Low-Poly bằng Blender 5.3**
  - [x] Dựng, render kiểm tra 4 góc và xuất chuẩn `1 unit = 1m` (`Assets/Models/`): [WinterGlove.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/WinterGlove.fbx), [SnowShovel.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/SnowShovel.fbx), [WideSnowPusher.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/WideSnowPusher.fbx), [SnowBlower.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/SnowBlower.fbx), [ThermalMelter.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/ThermalMelter.fbx), [SnowBot.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/SnowBot.fbx) và [HeatBeacon.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/HeatBeacon.fbx).
- [x] **3. Giao diện Shop 3 Tab Dark Frosted Glass (`UpgradePanelUI.cs`) & HUD**
  - [x] Tái cấu trúc [UpgradePanelUI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/UpgradePanelUI.cs) trên [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab) thành 3 tab tách biệt: `DỤNG CỤ ĐÀO`, `NHÂN VẬT`, `TỰ ĐỘNG HÓA`, giữ nguyên [UpgradePad.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/UpgradePad.cs) đóng/mở sạch sẽ không khóa kẹt chuột.
  - [x] Cập nhật [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) hiển thị số `Cột sưởi [F]: còn sẵn / đã mua` tách dòng rõ ràng ở góc trên trái.
- [x] **4. AI SnowBot nhẹ không phụ thuộc NavMesh & Cột Sưởi Di Động `[F]`**
  - [x] Viết lại [SnowRobotAI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/AI/SnowRobotAI.cs) tự bám mặt tuyết `SnowGridManager` và tránh vùng `IndoorExclusionBounds` (không dùng `NavMeshAgent`); cập nhật [RobotSpawner.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/AI/RobotSpawner.cs) hỗ trợ tối đa `5` SnowBot và `5` cấp nâng cấp.
  - [x] Tạo mới [HeatBeacon.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/HeatBeacon.cs) + [HeatBeacon.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/World/HeatBeacon.prefab), tổng quát hóa [WarmZoneTrigger.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/WarmZoneTrigger.cs) và thêm logic mua/đặt phím `[F]` trong [UpgradeManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeManager.cs) (`+26%/s` hồi thân nhiệt trong bán kính `5m` ngoài trời).
- [x] **5. Kiểm thử Play Mode & Kiểm tra hình ảnh thực tế (`0` lỗi Console)**
  - [x] Đã kiểm chứng thành công Play Mode (tay không `0.75m` + chống hụt đỉnh lưới, chuyển đủ `5` dụng cụ + cộng dồn `+8%`, `3` tab Shop + đóng panel trên bệ vẫn khóa chuột, `2` SnowBot di chuyển an toàn ngoài nhà kho, `HeatBeacon` hồi thân nhiệt từ `40%` lên `100%`) và kiểm tra 6 ảnh chụp Game View trực tiếp.
- [x] **6. Người dùng bấm Play test trực tiếp trong Unity Editor** *(Đã push GitHub `c519f85` và tiếp tục nâng cấp giao diện Shop Thẻ Lưới Tactile bên dưới)*

---

### Nâng Cấp UI/UX Shop Phong Cách Thẻ Lưới Sắc Nét (Tactile Card Shop) *(Đã hoàn tất & kiểm thử Play Mode)*

- [x] **Bước 0 — Checkpoint GitHub trước khi chỉnh sửa**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before Tactile Card Shop UI Redesign"` (`b41b5b6`).
- [x] **1. Bố cục Tactile Card Shop lệch nửa phải & Khử chồng chéo HUD**
  - [x] Loại bỏ nền mờ tối toàn màn hình trên `UpgradePanel` để nửa trái giữ nguyên góc nhìn ấm cúng bên trong Nhà kho Bắc Cực; neo `ShopFrame` (`936 × 1032`) ở nửa phải với bảng màu kem ấm (`#FAF6EE`), xanh navy đậm (`#1B3B6F`), xanh băng nhạt (`#E6F0F8`), vàng cam (`#F5B82E`) và đổ bóng đáy 3D cứng.
  - [x] Cập nhật [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) (`SetShopOpenMode`) tự ẩn các thanh HUD trùng vùng phải/giữa (`TotalProgressPanel`, `MissionPanel`, `OpenUpgradeButton`, `ControlsHintPanel`) khi Shop đang mở và tự hiện lại khi đóng.
- [x] **2. Cấu trúc 5 phần & Lưới thẻ 3 cột (`UpgradePanelUI.cs` + `ShopItemCard.cs`)**
  - [x] Header Bar `TRẠM NÂNG CẤP`, Coin Pill `$X,XXX` có icon xu, nút đóng vuông `X`.
  - [x] Quick-Sell Strip ngay dưới Header hiển thị `TÚI TUYẾT: X / Max` và nút `BÁN TẤT CẢ` kết nối `UpgradeManager.SellAllPlayerSnow()` để đổi tuyết lấy Xu ngay tại trạm.
  - [x] 3 Tab ngang (`DỤNG CỤ ĐÀO`, `NÂNG CẤP`, `TỰ ĐỘNG HÓA`), lưới 3 cột cố định (`GridLayoutGroup` trong `ScrollRect`) dùng các thẻ [ShopItemCard.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/ShopItemCard.cs) gồm badge (`ĐỀ XUẤT` / `ĐANG DÙNG` / `ĐÃ MỞ`), icon `112×112`, tên tiếng Việt, hàng ô vuông cấp độ (tối đa `8` ô), và nút giá màu xanh lá (`#15803D`) / đỏ cam (`#D93829`) / `ĐÃ KHÓA` kèm icon ổ khóa.
  - [x] Footer Description Bar cập nhật chi tiết 2 dòng tiếng Việt ngay khi rê chuột hoặc bấm chọn thẻ.
- [x] **3. Sinh tự động Sprite 9-Slice, Icon 3D tách nền từ Blender & Icon 2D (`ShopAssetGenerator.cs`)**
  - [x] Tạo [ShopAssetGenerator.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Editor/ShopAssetGenerator.cs) sinh bộ sprite 9-slice sắc nét trong `Assets/UI/Sprites/` (`UI_ShopFrame`, `UI_CardNormal`, `UI_CardHover`, `UI_CardLocked`, `UI_Button*`, `UI_Pip*`, `UI_SpeechBubble`, `UI_CoinPill`, `UI_Icon*`).
  - [x] Chụp studio tách nền trong suốt (`256×256`, black/white matting không lỗi sương mù URP) từ các model Blender `.fbx` vào `Assets/UI/Icons/` và vẽ icon 2D nét đậm (`Icon_DigPower`, `Icon_ClearingRadius`, `Icon_BagCapacity`, `Icon_MoveSpeed`, `Icon_ThermalSuit`, `Icon_RobotUpgrade`, `Icon_ComingSoon`), gắn tự động vào `Tool_*.asset` và `UpgradePanelUI`.
- [x] **4. Mở rộng nâng cấp & Micro-Interactions (`UpgradeManager.cs`, `UpgradeConfig.cs`)**
  - [x] Thêm chỉ số nhân vật `Lực & Tốc độ đào` (`DigPower`, +15%/cấp, tối đa `8` cấp), đồng bộ toàn bộ 5 chỉ số tab `NÂNG CẤP` về `8` ô pip vuông và bổ sung kiểm tra điều kiện tuần tự (`IsToolPrereqMet`, cần có ít nhất 1 `SnowBot` trước khi nâng cấp Robot).
  - [x] Bổ sung hiệu ứng phóng to `1.03x` + đổi viền vàng `#F5B82E` khi hover, nảy nút khi mua thành công, rung ngang thẻ khi bấm món khóa/thiếu tiền và bật bong bóng thoại tiếng Việt ở mép trái Shop (tự ẩn sau `2s`).
- [x] **5. Kiểm thử Play Mode & Console Unity (`0` lỗi, `0` cảnh báo)**
  - [x] Đã kiểm chứng đầy đủ trong Play Mode (Quick-Sell, 3 tab lưới, hover Footer, bong bóng thoại khóa cấp, nâng cấp `DigPower` + `SnowBot`, đóng Shop khóa chuột mượt) và kiểm tra trực quan 4 ảnh Game View (`compilationFailed: false`, `consoleErrors: 0`, `consoleWarnings: 0`).
- [x] **6. Người dùng vào Unity Editor bấm Play để trải nghiệm trực tiếp giao diện Tactile Card Shop** *(Đã tiếp tục hoàn thiện đợt Nặn Tay FPP, 5 Dụng Cụ, Bàn Chế Tạo Blender & Tút Lại UI/UX Indie bên dưới)*

---

### Nặn Lại Dụng Cụ, Tay FPP, Bàn Chế Tạo Blender MCP & Tút Lại UI/UX Chuẩn Indie *(Đã hoàn tất & kiểm thử Play Mode)*

- [x] **Bước 0 — Checkpoint GitHub trước khi chỉnh sửa**
  - [x] Commit và push lên `origin main` với message `"Checkpoint before Blender Artisanal Tools, Workbench and Crafted UI Overhaul"` (`13fa03a`).
- [x] **1. Nặn lại Tay FPP & 5 Dụng Cụ thực tế bằng Blender 5.3 MCP**
  - [x] Xuất vào `Assets/Models/Tools/` (bevel cạnh, smooth normal có chủ đích, origin tại khớp tay cầm): [FPP_WinterArms.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Tools/FPP_WinterArms.fbx) (tách riêng `LeftArm` & `RightArm` áo phao cam, cổ tay len, găng tay có ngón cái & đệm da), [Tool_SnowShovel.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Tools/Tool_SnowShovel.fbx), [Tool_WidePusher.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Tools/Tool_WidePusher.fbx), [Tool_SnowBlower.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Tools/Tool_SnowBlower.fbx) (nòng rỗng + lưới hút + cánh quạt tuabin), [Tool_ThermalMelter.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Tools/Tool_ThermalMelter.fbx) (nòng khò rỗng + lõi gốm phát sáng cam + bình khí & dây ống).
- [x] **2. Nâng cấp cảm giác cầm nắm & Hoạt ảnh FPP (`FPPViewmodelController.cs`)**
  - [x] Tạo [FPPViewmodelController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/FPPViewmodelController.cs) gắn trên `Player.prefab` (`FPPViewmodelRig`), điều khiển độc lập 2 cánh tay `LeftArm`/`RightArm` theo từng dụng cụ, hỗ trợ Mouse Sway, Walk Bob hình số 8, Tool Swap nảy mượt, đào 3 pha kèm `hitstop 0.04s` cho Xẻng và độ giật recoil + hạt cho Máy thổi / Súng khò; hỗ trợ đổi công cụ bằng phím `1–5` và **cuộn chuột** trong [UpgradeManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeManager.cs).
- [x] **3. Dựng Bàn Chế Tạo Bắc Cực (`ArcticWorkbench.fbx`) & Camera Focus UX**
  - [x] Dựng [ArcticWorkbench.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Props/ArcticWorkbench.fbx) (mặt bàn ván gỗ + thảm cao su, khung thép chữ H, bảng treo pegboard có cờ lê/dây cáp/bình dầu/găng dự phòng, đèn bàn khớp gập chiếu sáng ấm, máy tính Bắc Cực màn hình xanh băng, thùng tiếp tế dưới gầm).
  - [x] Tạo [ArcticWorkbench.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/ArcticWorkbench.cs) thay thế `UpgradePad`: chỉ hiện gợi ý `[E] Mở Trạm Chế Tạo` khi đứng gần & nhìn vào bàn (`2.8m`), bấm `E` camera lướt mượt (`SmoothDamp`) sang góc ngắm bàn bên trái trong khi mở Shop bên phải, đóng bằng `E` / `ESC` / `X` trả camera & khóa chuột tức thì.
- [x] **4. Render Icon 3D Studio Blender & Tút lại UI/UX Indie (`TactileButton.cs`, `HUDController.cs`)**
  - [x] Render `512×512` RGBA nền trong suốt với ánh sáng 3 điểm Key + Fill + Rim trực tiếp từ Blender 5.3 vào `Assets/UI/Icons/` cho bộ công cụ, `SnowBot` và `HeatBeacon`.
  - [x] Tạo [TactileButton.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/TactileButton.cs) (lún mặt nút `3.5px` xuống bóng đáy navy khi bấm), tinh chỉnh padding thẻ Shop (`12–14px`), thêm viền xanh lá cho thẻ `ĐANG DÙNG` (`UI_CardEquipped.png`), bỏ badge thừa.
  - [x] Đồng bộ toàn bộ HUD sang tông kem ấm / xanh navy / vàng cam: Coin Pill góc trên trái nhảy số mượt, thanh tiến độ mảnh có vạch `25%–50%–75%`, thẻ túi tuyết & thân nhiệt có icon góc dưới trái, và thanh Hotbar 5 ô công cụ góc dưới phải.
- [x] **5. Kiểm thử Play Mode, Console (`0` lỗi, `0` cảnh báo) & Chụp 2 ảnh Game View**
  - [x] Đã kiểm chứng Play Mode toàn bộ hệ thống (`FPPViewmodelController`, 5 công cụ, `ArcticWorkbench` lướt camera, Shop & khóa chuột), kiểm tra trực quan 2 ảnh Game View (`verify_overhaul_outdoor.png`, `verify_overhaul_workbench.png`) và xác nhận Console sạch (`compilationFailed: false`, `consoleErrors: 0`, `consoleWarnings: 0`).
- [x] **6. Người dùng vào Unity Editor bấm Play để trải nghiệm trực tiếp** *(Đã tiếp tục nâng cấp lên Hành Tinh Băng 320m, đào tay không 1:1, giá $0.1/cục & hệ thống Thành tựu 6 triệu cục tuyết bên dưới)*

---

### Mở Rộng Hành Tinh Băng 320m, Đào Tay Không 1:1, Kinh Tế `$0.1`, Thành Tựu 6 Triệu Cục Tuyết & Sửa 3 Lỗi HUD/FPP *(Đã hoàn tất & kiểm thử Play Mode)*

- [x] **1. Mở rộng bản đồ thành Hành Tinh Băng `320m × 320m` & Bỏ cơ chế lái xe**
  - [x] Mở rộng [SnowGridManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowGridManager.cs) (`32×32` chunks = `1,024` chunk, `12×12` quads/chunk, `snowUnitsPerCubicMeter = 26f`, `TotalInitialSnow ≈ 6,176,948` cục tuyết), bố trí `14` đỉnh băng tuyết (`4.8m–11.5m`) và mở rộng mặt băng `Ground` (`340m × 340m`, `#1E2E42`), `Wall_North/South/East/West`, `PlanetaryVistaRing`, `SnowHorizonApron` cùng tầm sương mù `120m–380m` trong [MainGame.unity](file:///c:/UnityFile/CleanSnow/Assets/Scenes/MainGame.unity).
  - [x] Cập nhật [SnowChunk.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowChunk.cs) (nới bounds Y cho đỉnh băng cao) và [PlayerTemperature.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/PlayerTemperature.cs) (`distanceDrainMaxMeters = 240f`).
  - [x] Vô hiệu hóa hoàn toàn vòng lặp lái xe (`ParkedCar`, `HiddenCarKey`, `SnowPlowTruck` bị tắt trong `MainGame.unity` và `GameManager.Start()`, gỡ thẻ `Xe Ủi Tuyết` khỏi Shop); hoàn thành 100% map hoặc đạt mốc **6,000,000 cục tuyết** sẽ kích hoạt chiến thắng trực tiếp.
- [x] **2. Sửa thao tác đào tay không `BareHands` chuẩn 1:1**
  - [x] Cập nhật [SnowClearerAgent.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Snow/SnowClearerAgent.cs): khi dùng `BareHands`, mỗi nhịp cào (`0.42s`) thu nhận chính xác **1 cục tuyết nguyên** (`wholeBalls = 1`), khớp 1 hạt tuyết bay và tăng trực tiếp `Túi tuyết` (`0/20 -> 1/20 -> 2/20`); các công cụ cao hơn và `SnowBot` cũng quy đổi số nguyên nguyên vẹn đồng bộ sang `AchievementManager`.
- [x] **3. Sửa giá tuyết đầu game `$0.1/cục` & Cân bằng lại chi phí nâng cấp**
  - [x] Chuyển hệ thống tiền tệ trong [UpgradeManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeManager.cs) sang `double Money` (`BasePricePerSnowball = 0.10`, định dạng `InvariantCulture` `$0.1`, `$2.1`, `$9,018.1` không bị lẫn dấu chấm/phẩy locale) và đồng bộ bước trả `$0.1` trong [MeltingStation.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/MeltingStation.cs) & [SnowRobotAI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/AI/SnowRobotAI.cs).
  - [x] Cân bằng lại giá công cụ (`$0 / $15 / $120 / $850 / $4,500`), nâng cấp 8 cấp trong [UpgradeConfig.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Upgrades/UpgradeConfig.cs) (túi khởi điểm `20` -> `7,000`, giá `$2..$3,600`), [RobotSpawner.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/AI/RobotSpawner.cs) (`$180..$8,500` và nâng cấp `$220..$11,000`), và Cột sưởi (`$40 / $160 / $550`).
- [x] **4. Hệ thống Thành Tựu 7 Cột Mốc (Đỉnh điểm `6,000,000` cục tuyết)**
  - [x] Tạo [AchievementManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/AchievementManager.cs) theo dõi tích lũy `10 -> 100 -> 1K -> 10K -> 100K -> 1M -> 6,000,000` cục tuyết kèm thưởng tiền trực tiếp.
  - [x] Mở rộng [UpgradePanelUI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/UpgradePanelUI.cs) thành **4 Tab** (`DỤNG CỤ`, `NÂNG CẤP`, `TỰ ĐỘNG`, `THÀNH TỰU`) với `7` thẻ lưới (`ShopItemCard_0..6`) và icon ngôi sao vàng [Icon_Achievement.png](file:///c:/UnityFile/CleanSnow/Assets/UI/Icons/Icon_Achievement.png); cập nhật [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) thêm `AchievementTrackerText` và popup `AchievementToast`.
- [x] **5. Sửa 3 Lỗi Hiển Thị HUD & Viewmodel từ ảnh phản hồi**
  - [x] **Lỗi đè chữ HUD góc dưới trái:** Tách `HeatBeaconPill` (`[F] Cột sưởi: 0/3`) và `BagFullHint` (`Túi đầy! Về nhà kho bán`) thành 2 pill riêng nằm ngay phía trên `BottomLeftMetersPanel` trong [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab), sửa luôn `TotalProgressPanel`, `MissionBanner` và neo `AchievementToast` về góc trên trái để không chạm `ShopFrame`.
  - [x] **Lỗi xuyên ống tay áo `SnowBlower`:** Đẩy tư thế cầm trong [FPPViewmodelController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/FPPViewmodelController.cs) ra xa camera (`z = 0.44–0.54f`, hạ thấp `LeftArm`) và đặt `Main Camera.nearClipPlane = 0.03f` trong [Player.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/Player/Player.prefab).
  - [x] **Lỗi trùng 2 găng tay `BareHands`:** Xóa vĩnh viễn object `ToolHolder` cũ trong `Player.prefab`.
- [x] **6. Kiểm thử Play Mode toàn diện & Kiểm tra trực quan Game View**
  - [x] Xác nhận qua Play Mode tự động đạt toàn bộ `24/24` kiểm tra (`6,176,948` tuyết, đào 1:1 `0 -> 1 -> 2` cục, `$0.1/cục`, `0/15/120/850/4500`, `6M` kích hoạt `Victory`, `0` console error/warning) và kiểm tra trực quan 4 ảnh Game View sạch tuyệt đối.
- [x] **7. Người dùng vào Unity Editor bấm Play để trải nghiệm trực tiếp** *(Đã tiếp tục thay bàn gỗ bằng Trạm In 3D Tự Động `ArcticFabricatorTerminal` & đồng bộ toàn bộ HUD/Shop sang Polar Industrial OS bên dưới)*

---

### Thay Bàn Gỗ Bằng Trạm In 3D Tự Động `ArcticFabricatorTerminal` & Đồng Bộ UI/UX Polar Industrial OS *(Đã hoàn tất & kiểm thử Play Mode)*

- [x] **1. Dựng `ArcticFabricatorTerminal.fbx` bằng Blender 5.3 & Lắp đặt trong Nhà Kho**
  - [x] Lưu file script & nguồn tại [build_arctic_fabricator.py](file:///c:/UnityFile/CleanSnow/tools/build_arctic_fabricator.py) và [arctic_fabricator.blend](file:///c:/UnityFile/CleanSnow/tools/arctic_fabricator.blend), xuất FBX sạch vào [ArcticFabricatorTerminal.fbx](file:///c:/UnityFile/CleanSnow/Assets/Models/Props/ArcticFabricatorTerminal.fbx) (`FabricatorChassis`, `FabricatorGlass` trong suốt, `PreviewAnchor`, `LaserEmitterTip`, vát cạnh công nghiệp, bệ sọc cảnh báo vàng-đen, màn hình nghiêng `26°`, bàn phím nghiêng `20°` & cáp Bezier phía sau).
  - [x] Gỡ bỏ hoàn toàn `ArcticWorkbench` cũ (bao gồm cả block `Missing Prefab` mồ côi trong YAML của [MainGame.unity](file:///c:/UnityFile/CleanSnow/Assets/Scenes/MainGame.unity)), tạo 6 material URP tại `Assets/Materials/Fabricator/` (kể cả `Mat_Fab_Glass.mat` Transparent) và đặt `ArcticFabricatorTerminal` sát tường kho tại `(-4.05, 0, -1.85)` tránh chói cửa sổ.
- [x] **2. Tương tác Terminal `FabricatorTerminal.cs` & Xem trước In 3D trực tiếp**
  - [x] Tạo [FabricatorTerminal.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/FabricatorTerminal.cs): hiện nhắc nhở `[E] Truy cập Trạm Chế Tạo Tự Động` trong phạm vi `<= 3.0m`, lướt camera `0.35s` căn buồng in 3D sang nửa trái màn hình, hiển thị & xoay model 3D/holo của vật phẩm đang chọn trong `PreviewAnchor`, và phát tia laser cyan + tia lửa hàn `0.50s` khi chế tạo/nâng cấp thành công.
  - [x] Cập nhật [GameManager.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/GameManager.cs) (`Tab`/`B` trong nhà kho mở qua `BeginTerminalView()`) và [HeavyIronDoorController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/HeavyIronDoorController.cs) (nhường quyền prompt `[E]` khi `FabricatorTerminal.IsPromptActive`).
- [x] **3. Đại tu toàn bộ HUD & Shop sang chuẩn Polar Industrial OS (`#121A24` / `#F59E0B` / `#38BDF8`)**
  - [x] Sinh bộ 22 sprite UI tại `Assets/UI/Sprites/` và dựng lại [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab) cùng [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs): thanh tiến độ gọn `TIẾN ĐỘ DỌN TUYẾT — 0.0%` có vạch `25/50/75%` (gỡ bỏ banner thừa), cụm góc dưới trái gộp `Túi tuyết`, `Thân nhiệt` (hổ phách ấm ở `100%`, chuyển xanh băng `<50%` và nhấp nháy đỏ `<25%`) và chip `Cột sưởi [F]: 0/3`, cụm Hotbar 5 ô góc dưới phải hiển thị đủ 5 icon 3D, cùng chip `[Tab] Trạm In 3D` một dòng góc trên phải.
  - [x] Chuyển [UpgradePanelUI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/UpgradePanelUI.cs) và [ShopItemCard.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/ShopItemCard.cs) thành giao diện Terminal **3 Tab** (`IN DỤNG CỤ` | `NÂNG CẤP GIÁP` | `ROBOT & TRẠM`), thẻ tối `#1B2636`, trạng thái nút `CHẾ TẠO — $X` / `NÂNG CẤP — $X` / `TRANG BỊ` / `ĐANG DÙNG` / `ĐÃ KHÓA`, và `System Terminal Status Toast` (`[HỆ THỐNG]` / `[HOÀN TẤT]`).
- [x] **4. Kiểm thử Play Mode, Console (`0` lỗi, `0` cảnh báo) & Nghiệm thu 3 ảnh 1280×720**
  - [x] Chạy kiểm thử Play Mode đạt `13/13 PASS`, Console sạch (`consoleErrors: 0`, `consoleWarnings: 0`), và nghiệm thu trực quan 3 ảnh Game View (`verify_polar_warehouse_hud.png`, `verify_polar_fabricator_closeup.png`, `verify_polar_terminal_open.png`).
- [x] **5. Người dùng nghiệm thu trong Unity Editor & push lên GitHub** *(Đã hoàn tất nâng cấp tiếp Đồ họa Dụng cụ FPP & UI Hai Lớp Retro-Industrial Arctic Stylized bên dưới)*

---

### Nâng Cấp Đồ Họa Dụng Cụ 3D FPP & UI Hai Lớp Retro-Industrial Arctic Stylized *(Dustronauts-Inspired — Đã hoàn tất & kiểm thử Play Mode 2 vòng)*

- [x] **1. Dựng lại 5 Dụng cụ FPP & Găng tay Bắc Cực trong Blender 5.3 + Bake Crevice AO + Render Icon 512×512**
  - [x] Lưu script & nguồn tại [build_retro_arctic_tools.py](file:///c:/UnityFile/CleanSnow/tools/build_retro_arctic_tools.py) và [retro_arctic_tools.blend](file:///c:/UnityFile/CleanSnow/tools/retro_arctic_tools.blend), xuất 5 FBX chunky bo góc tương phản cao (`#EAB308` Vàng Công Nghiệp, `#EA580C` Cam Cứu Hộ, `#1E293B` Xám Than Chì, `#F2EDE0` Trắng Kem mũi hút, `#06B6D4` Cyan LED) kèm lưới con **`DiegeticLED`** và vertex color crevice AO vào [Tools](file:///c:/UnityFile/CleanSnow/Assets/Models/Tools/).
  - [x] Soi trực quan 5 bộ ảnh 4 góc (`preview_retro_*.png`) và 5 icon RGBA 512×512 (`Icon_WinterGlove.png`, `Icon_SnowShovel.png`, `Icon_WideSnowPusher.png`, `Icon_SnowBlower.png`, `Icon_ThermalMelter.png`), sửa các lỗi tỉ lệ/clipping pod LED & mũi hút rồi đồng bộ vào `Tool_*.asset`.
- [x] **2. Shader Stylized PBR, Muzzle Frost Động & Diegetic UI trên Thân Dụng Cụ**
  - [x] Tạo [URP_StylizedIndustrialTool.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_StylizedIndustrialTool.shader) (Roughness sơn mờ `0.58–0.78`, Vertex Color AO, Rim Light nổi bật trên nền tuyết, và bám sương muối `_FrostAmount` động theo trục mũi `+Z`) cùng [URP_DiegeticBar.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_DiegeticBar.shader) (dải LED 6 đốt phát sáng điều khiển bằng `MaterialPropertyBlock`).
  - [x] Tạo [ToolDiegeticDisplay.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/ToolDiegeticDisplay.cs) gắn trên `FPPViewmodelRig` trong [Player.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/Player/Player.prefab) và cập nhật [FPPViewmodelController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Player/FPPViewmodelController.cs) cho góc cầm `20–25%` góc dưới phải, recoil rung mượt và đồng bộ đầu phát hạt ở nòng mới.
- [x] **3. Kiến Trúc UI Hai Lớp: Helmet Visor HUD (Lớp 1) & Tactile Field-Manual Menu (Lớp 2)**
  - [x] Nâng cấp Lớp 1 trong [HUDController.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/HUDController.cs) & [MainHUDCanvas.prefab](file:///c:/UnityFile/CleanSnow/Assets/Prefabs/UI/MainHUDCanvas.prefab): 4 góc khung kính mũ bảo hộ mờ, la bàn ngang xoay theo yaw kèm mốc Trạm In 3D, viên thuốc nhiệm vụ cam + 10 chấm tròn tiến độ, cụm cung tròn kép góc dưới trái (túi tuyết + thân nhiệt), khay Hotbar 5 ô nền trắng bo góc dùng icon nét vector đen + dòng phím gợi ý, tiền tệ `cr` góc dưới phải và chỉ đường 3D tam giác cam khi ra ngoài trời.
  - [x] Tạo [FieldManualRow.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/FieldManualRow.cs) & nâng cấp Lớp 2 trong [UpgradePanelUI.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/UI/UpgradePanelUI.cs): sổ tay giấy kem ấm `#F5F0E1` viền mực đen `3px` + bóng cứng lệch góc, **4 tab bìa hồ sơ pastel** (`Dụng cụ`, `Nâng cấp`, `Robot & Trạm`, `Thành tựu`), danh sách ngăn cách nét đứt, cột chi tiết bên phải nghiêng `-1.5°` dán băng dính cam mờ & vết vòng cà phê, nút CTA Vàng Công Nghiệp `#EAB308`, hỗ trợ đầy đủ chuột + bàn phím (`W/S`, `A/D`, `Enter`) và đồng bộ 3D preview với [FabricatorTerminal.cs](file:///c:/UnityFile/CleanSnow/Assets/Scripts/Core/FabricatorTerminal.cs).
- [x] **4. Kiểm thử Play Mode (`18/18 PASS`) & 2 Vòng Soi Trực Quan Game View**
  - [x] Sửa lỗi pivot mép phải UI và bật `runInBackground` trong vòng lặp xác minh Play Mode (`VerifyRetroArcticOverhaul`), đạt `18/18 PASS` (`SUMMARY: ALL PASSED`), kiểm tra trực quan 4 ảnh Game View sạch nét (`verify_retro_outdoor_blower.png`, `verify_retro_outdoor_pusher.png`, `verify_retro_manual_open.png`, `verify_retro_manual_tab2.png`) và xác nhận `0` lỗi compile (`compilationFailed: false`).
- [x] **5. Sửa lớp đất dưới tuyết (`Mat_Ground`) tương phản nâu Bắc Cực & mở rộng đúng chuẩn `324m × 324m`**
  - [x] Tạo shader procedural [URP_ArcticPermafrostGround.shader](file:///c:/UnityFile/CleanSnow/Assets/Shaders/URP_ArcticPermafrostGround.shader) (`#593F2E` / `#78563E` / `#33231A` / đá cuội `#261E1A` theo tọa độ `positionWS.xz`, bề mặt lì `Smoothness = 0.08`, trung hòa ánh xanh bầu trời để vùng đã đào luôn lộ màu đất nâu tách biệt với tuyết trắng & thành tuyết xanh băng) và gán vào [Mat_Ground.mat](file:///c:/UnityFile/CleanSnow/Assets/Materials/Mat_Ground.mat).
  - [x] Sửa lỗi mesh `Ground` (Cube chỉ có scale `34×1×34` ở `y=0` nên thiếu mặt đất dưới lớp tuyết 320m) thành `324 × 1 × 324` đặt tại `(0, -0.502, 96)` (`y_top = -0.002m`) và dời 4 `Apron_North/South/East/West` ra sát viền ngoài bản đồ `320m × 320m` trong [MainGame.unity](file:///c:/UnityFile/CleanSnow/Assets/Scenes/MainGame.unity).
  - [x] Xác minh bằng Play Mode đào tuyết & chụp ảnh Game View (`verify_ground_contrast.png`), Console sạch `0` lỗi mới.
- [x] **6. Người dùng nghiệm thu trong Unity Editor & push lên GitHub**
