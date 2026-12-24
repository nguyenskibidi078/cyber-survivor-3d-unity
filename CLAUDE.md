# CLAUDE.md

Hướng dẫn dành cho **Claude Code** (và mọi AI coding agent khác) khi cùng phát triển dự án **Cyber Survivor 3D**.

## Tổng quan dự án
- **Engine:** Unity 6 LTS (`6000.0.x`), target **WebGL** (deploy lên GitHub Pages tại `https://nguyenskibidi078.github.io/cyber-survivor-3d-unity/`).
- **Thể loại:** Top-Down 3D Action Shooter / Survivor (hỗ trợ cả **PC** lẫn **điện thoại cảm ứng**).
- **Kiến trúc:** Scene `Assets/Scenes/Main.unity` tối giản; toàn bộ đấu trường, nhân vật, kẻ địch, âm thanh, VFX và UI được khởi tạo bằng code thông qua `GameBootstrapper` -> `GameManager`.

## Lệnh kiểm tra nhanh (chạy được không cần cài Unity Editor)
```bash
dotnet build .github/ci-compile-check/CompileCheck.csproj -c Release
```
- Luôn chạy lệnh này sau khi sửa C# trong `Assets/Scripts/`.
- Nếu dùng thêm API `UnityEngine` / `UnityEngine.UI` / `UnityEngine.EventSystems` mới chưa có trong `.github/ci-compile-check/UnityStubs.cs`, hãy bổ sung chữ ký stub tương ứng để CI `verify-csharp` luôn pass xanh.

## Quy tắc bắt buộc cho Unity 6 WebGL
1. **KHÔNG dùng `Shader.Find("Standard")`:** Build WebGL headless sẽ strip shader mặc định gây lỗi toàn màn hình màu hồng `#FF00FF`. Luôn tạo material thông qua `MaterialLibrary.GetLit(...)`, `MaterialLibrary.GetEmissive(...)` hoặc `MaterialLibrary.CreateInstance(...)` (sử dụng shader tùy chỉnh `Assets/Resources/Shaders/CyberLit.shader`).
2. **Giữ font tiếng Việt đầy đủ dấu:** Luôn dùng `MaterialLibrary.GetBuiltinFont()` (nạp `Assets/Resources/Fonts/CyberFont.ttf`, copy từ `LiberationSans-Bold.ttf` — SIL OFL, đủ 100% ký tự tiếng Việt) thay vì `LegacyRuntime.ttf`.
3. **Hỗ trợ song song PC & Điện thoại:** Giữ nguyên cả điều khiển bàn phím/chuột (`WASD`/Arrows/`Space`/Mouse) lẫn điều khiển cảm ứng (`VirtualJoystick` + `PlayerController.RequestDash()`).
4. **KHÔNG thêm `com.unity.inputsystem` vào `Packages/manifest.json`:** Project sử dụng legacy `UnityEngine.Input`.
5. **WebGL GitHub Pages:** Giữ `WebGLCompressionFormat.Disabled` trong `Assets/Editor/WebGLPreBuildProcessor.cs` và đoạn CSS full-viewport trong `CloudBuilder.InjectResponsiveCss`.

## CI/CD tự động
- Workflow `.github/workflows/webgl-build-deploy.yml`: mỗi lần push hoặc merge PR vào `main`, GitHub Actions sẽ kiểm tra C# -> Buildalon tự cài/kích hoạt Unity 6 WebGL (không cần Unity Hub) -> xuất thẳng lên GitHub Pages.
- Khi làm việc qua PR hoặc nhánh mới, hãy mở Pull Request vào `main` và đợi check `Verify C# Scripts` xanh trước khi merge.
