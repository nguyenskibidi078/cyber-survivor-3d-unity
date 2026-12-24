# Cyber Survivor 3D (Unity 6 LTS — WebGL + GameCI Cloud Build)

**Cyber Survivor 3D** là game bắn súng hành động sinh tồn 3D góc nhìn từ trên xuống (Top-Down Action Shooter / Survivor) được xây dựng hoàn toàn bằng **Unity 6 LTS (`6000.0.85f1`)**, tối ưu để tự động build **WebGL** trên đám mây bằng **GitHub Actions (GameCI)** và phát hành trực tiếp qua **GitHub Pages**.

## Tính năng nổi bật

- **Đấu trường Cyber 3D (`60m x 60m`)**: Sàn lưới neon, tường năng lượng, 4 tháp đèn góc, 8 trụ chắn chiến thuật và ánh sáng 3 điểm kèm sương mù sci-fi.
- **Nhân vật Cyber-Marine 3D đa khối**: Di chuyển mượt mà với `CharacterController`, vòng phát sáng dưới chân, tháp pháo trên xoay độc lập, nòng plasma đôi có chớp lửa.
- **Cơ chế chiến đấu linh hoạt**:
  - Tự động ngắm bắn thông minh (nhấn `Q` hoặc nút HUD để chuyển đổi chế độ **Tự ngắm** / **Giữ Chuột Trái ngắm tay**).
  - Kỹ năng **Lướt (`Space` / `Shift`)** kèm bất tử ngắn và bóng mờ neon.
- **4 lớp quái & Boss định kỳ**:
  - `SwarmDrone`: Nhanh, áp sát theo bầy.
  - `BruiserMech`: Trâu bò, giáp tím chịu knockback cao.
  - `DasherStriker`: Nhấp nháy báo hiệu rồi lao vọt tới.
  - `BossOverlord`: Xuất hiện mỗi 60 giây với khiên xoay quanh thân, đạn cầu tỏa tròn (Nova) và thanh máu Boss riêng.
- **Hệ thống nâng cấp Roguelike (7 thẻ, cộng dồn cấp độ)**: Đa nòng Plasma, Quá tải xung nhịp, Lõi xuyên giáp, Kiếm quỹ đạo xoay quanh (tối đa 6 lưỡi), Sét cao thế giật chuỗi, Giáp Nano, Động cơ & Nam châm hút XP.
- **Âm thanh tổng hợp (Procedural Audio)** & **Hiệu ứng VFX**: Hoàn toàn sinh bằng code lúc chạy — không cần file asset nặng, không lo lỗi thiếu shader trên WebGL!

## Điều khiển

| Phím / Thao tác | Chức năng |
| :--- | :--- |
| `WASD` / Phím mũi tên | Di chuyển nhân vật |
| `Space` / `Left Shift` | Lướt nhanh (né đòn, bất tử ngắn) |
| `Q` | Bật / Tắt chế độ Tự động ngắm bắn |
| Giữ `Chuột trái` | Bắn theo hướng con trỏ chuột |
| `1` / `2` / `3` | Chọn nhanh nâng cấp khi lên cấp |
| `ESC` / `P` | Tạm dừng game |
| `R` / `Enter` | Chơi lại khi thua |

## Cấu trúc dự án Unity

```text
Assets/
  Editor/WebGLPreBuildProcessor.cs   # Tự cấu hình PlayerSettings & WebGL (tắt nén cho GitHub Pages)
  Scenes/Main.unity                  # Scene chính (tối giản, tự khởi tạo toàn bộ game qua GameBootstrapper)
  Scripts/
    Audio/ProceduralAudio.cs         # Bộ tổng hợp hiệu ứng âm thanh retro-cyber
    Combat/                          # PlayerController, WeaponSystem, Projectile, OrbitalBlade, ChainLightning
    Core/                            # GameBootstrapper, GameManager, CameraFollow
    Enemies/                         # EnemyController, WaveSpawner, XpGem
    Rendering/MaterialLibrary.cs     # Cache vật liệu & font an toàn cho WebGL
    Systems/                         # UpgradeManager, VfxManager
    UI/UIManager.cs                  # Giao diện HUD, màn hình Title, Lên cấp, Boss, Pause, Game Over
    World/ArenaBuilder.cs            # Tạo đấu trường Cyber 3D
Packages/manifest.json               # Unity 6 LTS + uGUI 2.0.0
ProjectSettings/                     # ProjectVersion.txt (6000.0.85f1), EditorBuildSettings.asset
.github/
  ci-compile-check/                  # Kiểm tra biên dịch C# nhanh bằng .NET 8
  workflows/webgl-build-deploy.yml   # GitHub Actions: kiểm tra C# -> GameCI build WebGL -> GitHub Pages
```

## Hướng dẫn kích hoạt tự động build WebGL trên đám mây (Miễn phí 100%)

Mỗi lần đẩy code lên nhánh `main`, GitHub Actions sẽ **luôn kiểm tra biên dịch C#**. Để kích hoạt thêm bước **build Unity WebGL & xuất link chơi trực tiếp**, bạn chỉ cần làm **1 lần duy nhất** (dùng tài khoản Unity Personal miễn phí):

1. Cài **Unity Hub** trên máy tính cá nhân và đăng nhập tài khoản Unity ID miễn phí.
2. Vào **Preferences → Licenses → Add → Get a free personal license** để hệ thống sinh file kích hoạt `Unity_lic.ulf`.
3. Tìm và mở file `Unity_lic.ulf` bằng Notepad / TextEdit rồi copy **toàn bộ nội dung**:
   - **Windows:** `C:\ProgramData\Unity\Unity_lic.ulf`
   - **macOS:** `/Library/Application Support/Unity/Unity_lic.ulf`
   - **Linux:** `~/.local/share/unity3d/Unity/Unity_lic.ulf`
   *(Mẹo: Sau khi copy xong, bạn có thể đăng xuất Unity Hub để không giữ slot máy cá nhân.)*
4. Trên GitHub repo này, vào **Settings → Secrets and variables → Actions → New repository secret** và thêm 3 secret:
   - `UNITY_LICENSE`: Toàn bộ nội dung XML của file `Unity_lic.ulf`
   - `UNITY_EMAIL`: Email tài khoản Unity ID của bạn
   - `UNITY_PASSWORD`: Mật khẩu tài khoản Unity ID của bạn *(khuyên dùng mật khẩu chỉ gồm chữ và số để tránh lỗi ký tự đặc biệt trong Docker)*
5. Vào tab **Actions** → chọn **Cyber Survivor 3D - Check, Build WebGL & Deploy** → bấm **Run workflow**.
6. Sau khi build xong, bạn có thể chơi trực tiếp tại:
   `https://nguyenskibidi078.github.io/cyber-survivor-3d-unity/`
   *(Hoặc tải bản artifact `CyberSurvivor3D-WebGL` trong tab Actions.)*

## Mở bằng Unity Editor trên máy cá nhân (tùy chọn)

Clone repo và mở thư mục gốc bằng **Unity Hub → Add → Add project from disk** với phiên bản **Unity 6 (`6000.0.85f1`)** (kèm module *WebGL Build Support*). Mở `Assets/Scenes/Main.unity` và nhấn **Play**!
