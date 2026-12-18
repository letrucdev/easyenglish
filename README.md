<img src="docs/logo-horizontal.svg" alt="EasyEnglish" width="360">

# EasyEnglish

**Học tiếng Anh ngay trong lúc đọc.** EasyEnglish là ứng dụng Windows 11 cho người Việt học tiếng Anh. Đang đọc
báo, tài liệu, email hay chat ở bất kỳ ứng dụng nào, bạn chỉ cần bôi đen một từ hoặc một câu: popup dịch hiện ngay
cạnh con trỏ. Tích vào những gì muốn nhớ để lưu vào sổ tay, rồi EasyEnglish nhắc bạn ôn lại đúng lúc sắp quên.

<img src="docs/screenshots/home.png" alt="Trang chủ: số mục cần ôn hôm nay, số mục đã lưu, chi phí AI và thống kê tuần" width="720">

## Cách dùng

1. Bôi đen một từ, cụm từ, câu hoặc đoạn văn tiếng Anh ở bất kỳ ứng dụng nào.
2. Bấm nút dịch nhỏ hiện cạnh con trỏ, hoặc nhấn **Ctrl + Alt + E**. Trong Cài đặt có thể chọn tự hiện popup ngay
   sau khi bôi đen, hoặc chỉ mở bằng phím tắt.
3. Tích vào mục muốn nhớ để lưu vào sổ tay, rồi ôn lại ở trang **Ôn tập** khi đến hạn.

<img src="docs/screenshots/settings.png" alt="Cài đặt: cách mở popup dịch, tự động phát âm, trình độ, mục tiêu học và giọng mặc định" width="720">

EasyEnglish chạy ẩn ở khay hệ thống (góc dưới bên phải màn hình). Từ khay có thể mở ứng dụng, vào ôn tập, hoặc tạm
dừng bắt văn bản khi không cần.

## Tính năng

### Popup dịch theo ngữ cảnh

- **Từ và cụm từ**: tra ngay bằng từ điển offline trên máy (khoảng 110.000 mục), phát âm giọng Mỹ và Anh. Bấm nút AI
  để có nghĩa đúng với câu bạn đang đọc và một mẹo nhớ.
- **Câu**: bản dịch, nghĩa từng từ, cấu trúc câu, điểm ngữ pháp và thì.
- **Đoạn văn**: dịch cả đoạn, rồi phân tích từng câu khi bạn cần.
- Lời giải thích viết vừa với trình độ của bạn (A1 đến C1); mỗi popup có nút "Đơn giản hơn" và "Chi tiết hơn".

### Sổ tay

Mọi từ, cụm từ, câu đã lưu nằm ở một chỗ, kèm câu bạn đã gặp chúng. Tìm theo từ hoặc nghĩa, lọc theo loại hoặc
các mục hay quên, sửa nghĩa, nghe phát âm, xem lịch ôn của từng mục.

<img src="docs/screenshots/notebook.png" alt="Sổ tay: danh sách từ, cụm từ và câu đã lưu, bên phải là nghĩa, lịch ôn và mẹo nhớ" width="720">

### Ôn tập lặp lại ngắt quãng

- Lịch ôn tính bằng thuật toán **FSRS**: mục bạn nhớ tốt sẽ lâu mới gặp lại, mục hay quên sẽ quay lại sớm.
- Ba dạng câu hỏi: nhớ nghĩa, điền vào chỗ trống trong câu bạn đã gặp, gõ từ tiếng Anh từ nghĩa tiếng Việt.
- Giới hạn số mục mới mỗi ngày để không bị quá tải.
- Mục hay quên được gắn nhãn **Hay quên**; có thể nhờ AI viết mẹo nhớ mới cho chúng.
- Dùng được hoàn toàn bằng bàn phím: Space hoặc Enter để hiện đáp án, 1 đến 4 để chấm.

<img src="docs/screenshots/review.png" alt="Ôn tập: thẻ từ update đã hiện đáp án, bốn nút chấm Quên, Khó, Được, Dễ kèm thời gian ôn lại" width="720">

### Nhắc ôn tập

- Thông báo Windows vào giờ và ngày trong tuần bạn chọn.
- Trả lời tối đa 3 mục ngay trong thông báo, không cần mở ứng dụng.
- Không làm phiền khi bạn đang chơi game, xem toàn màn hình, trình chiếu hoặc bật Focus.
- Báo cáo tuần gửi vào tối Chủ nhật.
- Thông báo chỉ đến khi EasyEnglish đang chạy, nên hãy bật **Khởi động cùng Windows** trong Cài đặt.

### Dịch vụ AI tùy chọn

Dùng Claude (Anthropic), OpenAI hoặc dịch vụ tương thích OpenAI (OpenRouter, Groq, LM Studio...), Google Gemini,
hoặc Ollama chạy ngay trên máy. Trang chủ hiện chi phí AI trong tháng, và bạn có thể đặt hạn mức chi tiêu: vượt hạn
mức thì các dịch vụ tính phí tạm dừng, từ điển và Ollama vẫn dùng được.

Có thể thêm nhiều dịch vụ: dịch vụ mặc định được thử trước, nếu lỗi thì tự chuyển sang dịch vụ tiếp theo. Với mỗi
dịch vụ bạn chọn model (model đầu danh sách là loại nhanh, rẻ và đủ để dịch) và nhập khóa API. Khóa được mã hóa và
chỉ lưu trên máy này.

<img src="docs/screenshots/ai-providers.png" alt="Cài đặt mục Nhà cung cấp AI: dịch vụ Claude mặc định với model claude-haiku-5-5 và khóa API đã lưu, hạn mức chi tiêu 7 USD mỗi tháng, đã dùng 0,02 USD" width="720">

## Dữ liệu và quyền riêng tư

- Mọi dữ liệu nằm trên máy của bạn, trong thư mục của ứng dụng (`%LOCALAPPDATA%\Packages\<package>\LocalState`):
  `easyenglish.db` (sổ tay, bộ nhớ đệm AI, chi phí), `settings.json`, `reminder-state.json` (lần nhắc và báo cáo
  tuần gần nhất), `keys\` (khóa API, mã hóa bằng DPAPI cho tài khoản Windows hiện tại) và `logs\app.log`.
- Từ được tra trong từ điển offline. Văn bản chỉ được gửi tới dịch vụ AI khi bạn bấm nút AI trong popup.
- Trình quản lý mật khẩu và ô mật khẩu không bao giờ bị đọc.
- Ứng dụng bạn đánh dấu riêng tư, và ứng dụng không đọc được tên, chỉ được phân tích bằng Ollama trên máy này, không
  bao giờ bằng model Ollama trên cloud. Dịch vụ ở máy khác phải dùng `https`.
- Cài đặt > Dữ liệu cho phép xuất sổ tay, lịch ôn và lịch sử ôn ra file JSON, và nhập lại từ file đó. Khi nhập,
  mục đã có giữ nguyên lịch ôn và chỉ được thêm các câu còn thiếu.

## Yêu cầu

- Windows 11 (phiên bản 21H2, build 22000) trở lên.
- Một khóa API của Claude, OpenAI hoặc Gemini, hoặc Ollama cài trên máy, nếu muốn dùng các nút AI. Không có AI vẫn
  tra từ điển, lưu sổ tay và ôn tập được.

Hiện chưa có bộ cài sẵn: ứng dụng được build và chạy từ mã nguồn theo hướng dẫn bên dưới.

---

## For developers

Product decisions are recorded in [docs/decisions.md](docs/decisions.md), code conventions in
[docs/conventions.md](docs/conventions.md) and page layout rules in [docs/ui-layout.md](docs/ui-layout.md). The
current phase plan is [docs/assessment-phase-3.md](docs/assessment-phase-3.md) (earlier:
[phase 1](docs/assessment-phase-1.md), [phase 2](docs/assessment-phase-2.md)); the latest assessment, fixes after
the second review, is [docs/assessment-review-round-2.md](docs/assessment-review-round-2.md).

### Requirements

- Windows 11 (version 21H2, build 22000) or later, with **Developer Mode** on (Settings > System > Advanced > For
  developers).
- .NET SDK 10.0.404 or a later 10.0 patch (pinned in `global.json`).
- [WinApp CLI](https://github.com/microsoft/WinAppCli) 0.7 or later: `winget install Microsoft.WinAppCli`.

### Build, run and test

```powershell
.\tools\build-dictionary.ps1                       # once, and again when the dictionary format changes (16 MB)
dotnet build EasyEnglish.slnx -p:Platform=x64      # never AnyCPU for the app
winapp run src\EasyEnglish.App\EasyEnglish.App.csproj --detach   # packaged run with MSIX identity
dotnet test tests\EasyEnglish.Core.Tests
dotnet format EasyEnglish.slnx --verify-no-changes
.\tools\check-layout.ps1                           # page layout rules (docs/ui-layout.md)
```

EF Core migrations live in `src/EasyEnglish.Core/Data/Migrations` and are created with the local tool:

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src\EasyEnglish.Core --startup-project src\EasyEnglish.Core --output-dir Data/Migrations
```

### Layout

| Path | Contents |
|---|---|
| `src/EasyEnglish.App` | WinUI 3 app: selection capture (mouse hook, hotkey, UI Automation, clipboard fallback), popups, notebook and review pages, tray icon, settings, onboarding. User-facing texts are in `Strings/vi-VN/Resources.resw`. |
| `src/EasyEnglish.Core` | Notebook storage (EF Core + SQLite), FSRS review scheduling (`Review/`), export and import, AI analysis for all providers, selection classification. |
| `tests/EasyEnglish.Core.Tests` | MSTest unit tests for Core. |
| `tools/EasyEnglish.DictionaryBuilder` | Converts the Wiktionary extract and ECDICT lemma list into the offline dictionary file (see THIRD-PARTY-NOTICES.md). |
| `docs/` | Decision log, phase assessments, layout rules and README screenshots. |
