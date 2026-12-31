# CHECKLIST — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Giai đoạn:** Step 06 — CHECKLIST (Autonomous Mode)
- **Phiên bản:** 1.0
- **Ngày tạo:** 29/12/2026
- **Mục đích:** Kiểm tra chất lượng của Specification, Plan, Analysis và Tasks trước khi viết bộ Test (Step 07).

---

## 1. Completeness (Tính đầy đủ)

| Item | Trạng thái | Bằng chứng / Liên kết |
| --- | --- | --- |
| Mục tiêu tính năng đã được xác định | PASS | `spec.md` §1 |
| Phạm vi (In Scope / Out of Scope) đã được xác định | PASS | `spec.md` §4.1, §4.2 |
| Functional Requirements đầy đủ | PASS | `spec.md` §6 (`FR-001` → `FR-014`) |
| Non-functional Requirements cần thiết đã được xác định | PASS | `spec.md` §7 (`NFR-001` → `NFR-006`) |
| Business Rules đầy đủ | PASS | `spec.md` §8 (`BR-001` → `BR-011`) |
| Input và Output rõ ràng | PASS | `spec.md` §10 |
| Các trường hợp ngoại lệ quan trọng đã được mô tả | PASS | `spec.md` §12 (`EX-001` → `EX-008`) |

## 2. Clarity (Tính rõ ràng)

| Item | Trạng thái | Bằng chứng / Liên kết |
| --- | --- | --- |
| Yêu cầu không sử dụng từ ngữ mơ hồ | PASS | Mọi tốc độ suy giảm, ngưỡng EXP, cooldown, khoảng cách (`72px`), giới hạn tên (`1–24`), cảnh báo (`> 5` pet) đều định lượng rõ trong `spec.md` §6–§8 |
| Mỗi yêu cầu có ý nghĩa rõ ràng | PASS | `FR-001` → `FR-014`, `BR-001` → `BR-011` |
| Thuật ngữ được sử dụng nhất quán | PASS | Thống nhất `Egg/Baby/Teen/Adult`, `Satiety/Happiness/Health/Exp`, `AlwaysOnTop/DesktopBottom`, `Memorial` xuyên suốt `spec.md`, `data-model.md`, `plan.md` |
| Các điều kiện và ràng buộc được xác định | PASS | `spec.md` §11, `plan.md` §1 |
| Hành vi mong đợi được mô tả cụ thể | PASS | `spec.md` §8, §9, §12 |

## 3. Consistency (Tính nhất quán)

| Item | Trạng thái | Bằng chứng / Liên kết |
| --- | --- | --- |
| Các yêu cầu không mâu thuẫn | PASS | `clarifications.md` đã giải quyết toàn bộ `OQ-001` → `OQ-010`, `analysis.md` xác nhận 0 mâu thuẫn |
| Spec và Plan nhất quán | PASS | `analysis.md` §1 Coverage Matrix bao phủ 100%, 6 điểm chi tiết (`AN-001` → `AN-006`) đã giải quyết |
| Plan và Tasks nhất quán | PASS | `PLAN-001` → `PLAN-009` ánh xạ đầy đủ vào `T-001` → `T-011` |
| Business Rules và Acceptance Criteria nhất quán | PASS | `AC-001` → `AC-012` tham chiếu trực tiếp và khớp số liệu với `BR-001` → `BR-011` |

## 4. Testability (Khả năng kiểm thử)

| Item | Trạng thái | Bằng chứng / Liên kết |
| --- | --- | --- |
| Mỗi yêu cầu bắt buộc có tiêu chí kiểm chứng | PASS | `spec.md` §13 (`AC-001` → `AC-012`), `tasks.md` Verification Method |
| Acceptance Criteria có thể kiểm thử | PASS | Tất cả logic lõi tách vào `DesktopPet.Core` dùng `IClock` (test tự động xUnit); phần Win32 UI có tiêu chí kiểm tra build & kiểm chứng thủ công rõ ràng |
| Kết quả mong đợi có thể xác định | PASS | Các công thức và ngưỡng trong `BR-001` → `BR-011` hoàn toàn tất định |
| Các điều kiện thành công và thất bại rõ ràng | PASS | `BR-006`, `EX-001` → `EX-008` |
| Các trường hợp biên đã được xác định | PASS | `0/100` clamp, `satiety=100`, `health=0`, tên 0/25 ký tự, pet thứ 5 vs 6, đồng hồ lùi, file JSON hỏng, màn hình đổi kích thước |

## 5. Coverage (Độ bao phủ)

| Item | Trạng thái | Bằng chứng / Liên kết |
| --- | --- | --- |
| Tất cả yêu cầu bắt buộc được Plan bao phủ | PASS | `analysis.md` §1 |
| Tất cả yêu cầu bắt buộc được Tasks bao phủ | PASS | `tasks.md` `T-001` → `T-011` |
| Các yêu cầu bảo mật cần thiết đã được xác định | PASS | `plan.md` §4.4 (offline 100%, không cần quyền Admin, chỉ ghi `HKCU`, validate tên) |
| Các yêu cầu phân quyền cần thiết đã được xác định | NOT_APPLICABLE | Ứng dụng desktop cá nhân offline cho 1 người dùng Windows, không có hệ thống tài khoản/vai trò |
| Các yêu cầu validation cần thiết đã được xác định | PASS | `EX-007`, `EX-008`, `BR-001`, `BR-006` |
| Các yêu cầu xử lý lỗi cần thiết đã được xác định | PASS | `EX-001` → `EX-008`, `NFR-005`, `plan.md` §4.4 |

---

## Quality Gate — Step 06 (CHECKLIST)

- [x] Tất cả checklist item bắt buộc đều `PASS` (1 mục phân quyền đánh dấu `NOT_APPLICABLE` có lý do rõ ràng).
- [x] Không còn yêu cầu quan trọng chưa rõ.
- [x] Spec đủ điều kiện để xây dựng bộ Test (Step 07).
- [x] Các tài liệu liên quan nhất quán.

**Kết luận:** `CHECKLIST_PASSED = TRUE` — Đủ điều kiện chuyển sang **Step 07 — TEST**.
- **Cập nhật `CR-001` (29/12/2026):** Đã kiểm tra lại tính nhất quán giữa `spec.md` (v1.1), `clarifications.md`, `plan.md` (v1.1), `analysis.md` (§5) và `tasks.md` (`T-012` → `T-014`) cho phong cách 2D Vector / Cartoon dễ thương — toàn bộ tiêu chí Completeness, Clarity, Consistency, Testability, Coverage vẫn đạt `PASS`.
