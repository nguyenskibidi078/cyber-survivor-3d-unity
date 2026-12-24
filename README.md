# Cyber Survivor 3D (Unity 6 LTS — WebGL + Cloud Build Không Cần PC)

**Cyber Survivor 3D** là game bắn súng hành động sinh tồn 3D góc nhìn từ trên xuống (Top-Down Action Shooter / Survivor) được xây dựng hoàn toàn bằng **Unity 6 LTS (`6000.0.x`)**, hỗ trợ chơi mượt trên cả **điện thoại cảm ứng** lẫn **PC**, và tự động build **WebGL** 100% trên đám mây bằng **GitHub Actions (Buildalon)** → phát hành trực tiếp qua **GitHub Pages**.

## Tính năng nổi bật

- **Đấu trường Cyber 3D (`60m x 60m`)**: Sàn lưới neon, tường năng lượng, 4 tháp đèn góc, 8 trụ chắn chiến thuật và ánh sáng 3 điểm kèm sương mù sci-fi.
- **Chơi được ngay trên Điện thoại & PC**:
  - **Điện thoại:** Joystick ảo góc dưới bên trái + nút cảm ứng **LƯỚT** góc dưới bên phải + tự động ngắm bắn thông minh.
  - **PC:** `WASD` / Mũi tên di chuyển, `Space` / `Shift` lướt né đòn, `Q` bật/tắt tự ngắm hoặc giữ `Chuột trái` ngắm tay.
- **Nhân vật Cyber-Marine 3D đa khối**: Di chuyển mượt với `CharacterController`, vòng phát sáng dưới chân, tháp pháo xoay độc lập, nòng plasma đôi có chớp lửa.
- **4 lớp quái & Boss định kỳ**:
  - `SwarmDrone`: Nhanh, áp sát theo bầy.
  - `BruiserMech`: Trâu bò, giáp tím chịu knockback cao.
  - `DasherStriker`: Nhấp nháy báo hiệu rồi lao vọt tới.
  - `BossOverlord`: Xuất hiện mỗi 60 giây với khiên xoay quanh thân, đạn cầu tỏa tròn (Nova) và thanh máu Boss riêng.
- **Hệ thống nâng cấp Roguelike (7 thẻ, cộng dồn cấp độ)**: Đa nòng Plasma, Quá tải xung nhịp, Lõi xuyên giáp, Kiếm quỹ đạo xoay quanh (tối đa 6 lưỡi), Sét cao thế giật chuỗi, Giáp Nano, Động cơ & Nam châm hút XP.
- **Âm thanh tổng hợp (Procedural Audio)** & **Hiệu ứng VFX**: Hoàn toàn sinh bằng code lúc chạy — không cần file asset nặng, không lo lỗi thiếu shader trên WebGL!

## Điều khiển

| Nền tảng | Thao tác | Chức năng |
| :--- | :--- | :--- |
| **Điện thoại** | Joystick ảo (góc trái) | Di chuyển nhân vật |
| **Điện thoại** | Nút **LƯỚT** (góc phải) | Lướt nhanh (né đòn, bất tử ngắn) |
| **PC** | `WASD` / Phím mũi tên | Di chuyển nhân vật |
| **PC** | `Space` / `Left Shift` | Lướt nhanh |
| **PC** | `Q` / Giữ `Chuột trái` | Bật/tắt Tự ngắm hoặc bắn theo chuột |
| **Chung** | `1` / `2` / `3` hoặc chạm thẻ | Chọn nâng cấp khi lên cấp |
| **Chung** | `ESC` / `P` / nút Tạm dừng | Tạm dừng game |

## Cấu trúc dự án Unity

```text
Assets/
  Editor/WebGLPreBuildProcessor.cs   # PlayerSettings WebGL + CloudBuilder.BuildWebGL cho CLI
  Scenes/Main.unity                  # Scene chính (tối giản, tự khởi tạo qua GameBootstrapper)
  Scripts/
    Audio/ProceduralAudio.cs         # Tổng hợp hiệu ứng âm thanh retro-cyber
    Combat/                          # PlayerController, WeaponSystem, Projectile, OrbitalBlade, ChainLightning
    Core/                            # GameBootstrapper, GameManager, CameraFollow
    Enemies/                         # EnemyController, WaveSpawner, XpGem
    Rendering/MaterialLibrary.cs     # Cache vật liệu & font an toàn cho WebGL
    Systems/                         # UpgradeManager, VfxManager
    UI/UIManager.cs                  # HUD, Title, Lên cấp, Boss, Pause, Game Over + nút cảm ứng
    UI/VirtualJoystick.cs            # Joystick ảo đa điểm cho điện thoại
    World/ArenaBuilder.cs            # Tạo đấu trường Cyber 3D
Packages/manifest.json               # Unity 6 LTS + uGUI 2.0.0
ProjectSettings/                     # ProjectVersion.txt (6000.0.85f1), EditorBuildSettings.asset
.github/
  ci-compile-check/                  # Kiểm tra biên dịch C# nhanh bằng .NET 8
  workflows/webgl-build-deploy.yml   # GitHub Actions: kiểm tra C# -> Buildalon build WebGL -> GitHub Pages
```

## Kích hoạt build WebGL tự động trên đám mây (100% bằng điện thoại — KHÔNG cần Unity Hub hay `.ulf`)

Trên `id.unity.com`, dòng **"Unity Personal — Not activated"** là **hoàn toàn bình thường** vì trang web không có nút kích hoạt — máy chủ GitHub (**Buildalon**) sẽ tự động kích hoạt bản quyền Personal miễn phí khi đăng nhập!

1. Trên https://id.unity.com, đảm bảo tài khoản của bạn đã có **mật khẩu riêng** (nếu trước đó dùng *Sign in with Google*, bấm **Forgot your password?** để tạo mật khẩu chỉ gồm chữ và số, và tạm tắt xác minh 2 bước/2FA nếu có).
2. Vào **Settings → Secrets and variables → Actions → New repository secret** trên repo GitHub này và thêm đúng **2 mục**:
   - `UNITY_EMAIL`: Email tài khoản Unity ID của bạn
   - `UNITY_PASSWORD`: Mật khẩu tài khoản Unity ID của bạn
3. Vào tab **Actions** → chọn **Cyber Survivor 3D - Check, Build WebGL & Deploy** → bấm **Run workflow** (nhánh `main`).
4. Khi workflow chạy xong dấu tích xanh, mở link để chơi ngay trên cả điện thoại lẫn máy tính:
   `https://nguyenskibidi078.github.io/cyber-survivor-3d-unity/`

## Phối hợp cùng Claude Code

Repo đã được cấu hình sẵn file hướng dẫn [CLAUDE.md](CLAUDE.md) và workflow [.github/workflows/claude.yml](.github/workflows/claude.yml) để **Claude Code** hiểu rõ kiến trúc Unity 6 WebGL (shader `CyberLit`, font tiếng Việt `CyberFont`, điều khiển cảm ứng và lệnh kiểm tra `dotnet build`).

1. **Qua trình duyệt / điện thoại (`claude.ai/code`)**: Mở [https://claude.ai/code?repositories=nguyenskibidi078/cyber-survivor-3d-unity](https://claude.ai/code?repositories=nguyenskibidi078/cyber-survivor-3d-unity), kết nối GitHub rồi giao việc trực tiếp — Claude sẽ sửa code và mở PR vào `main`.
2. **Gọi `@claude` ngay trong GitHub Issues / PR**: Cài **Claude GitHub App** cho repo này, thêm `ANTHROPIC_API_KEY` (hoặc `CLAUDE_CODE_OAUTH_TOKEN`) vào GitHub Secrets, sau đó tag `@claude` trong bình luận bất kỳ Issue/PR nào.
3. **Qua CLI trên máy tính**: Clone repo, chạy `claude` tại thư mục gốc — Claude Code tự động đọc `CLAUDE.md`.
