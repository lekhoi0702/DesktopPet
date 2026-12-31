# SPEC-DRIVEN DEVELOPMENT (SDD)

## 1. Purpose — Mục đích

Tài liệu này định nghĩa quy trình phát triển phần mềm bắt buộc dành cho AI Agent khi làm việc với dự án.

AI phải phát triển phần mềm dựa trên đặc tả (Specification), thay vì trực tiếp viết code từ yêu cầu ban đầu của User.

Mục tiêu

- Đảm bảo phần mềm đáp ứng đúng yêu cầu nghiệp vụ.
- Hạn chế việc AI tự suy diễn hoặc tự mở rộng yêu cầu.
- Đảm bảo tính nhất quán giữa yêu cầu, thiết kế, kiểm thử và implementation.
- Cho phép AI tự chủ triển khai sau khi các yêu cầu và tiêu chuẩn đã được thống nhất.
- Ngăn chặn việc sửa đổi bộ test để hợp thức hóa implementation sai.
- Đảm bảo tính đầy đủ, chính xác, ổn định và khả năng bảo trì của hệ thống.

Nguyên tắc cốt lõi

User kiểm soát mục tiêu và tiêu chuẩn. AI tự chủ thực thi. Spec quyết định tính đầy đủ. Test kiểm chứng tính đúng đắn.

---

## 2. Terminology — Thuật ngữ

- User Người đưa ra yêu cầu và có quyền phê duyệt các quyết định.
- AI AI Agent chịu trách nhiệm phân tích, lập kế hoạch, triển khai và kiểm tra.
- Spec Đặc tả yêu cầu của tính năng.
- Plan Kế hoạch và giải pháp kỹ thuật.
- Task Đơn vị công việc cần thực hiện.
- Acceptance Criteria Tiêu chí nghiệm thu.
- Test Suite Tập hợp các bài kiểm thử.
- Test Lock Trạng thái bộ test đã được phê duyệt và khóa.
- Quality Gate Điều kiện bắt buộc phải đạt trước khi chuyển giai đoạn.
- Artifact Tài liệu hoặc sản phẩm đầu ra của một giai đoạn.
- Converse Giai đoạn đối chiếu implementation với Spec và tự động hoàn thiện các phần còn thiếu.

### 2.1. Mức độ bắt buộc

- MUST Bắt buộc thực hiện.
- MUST NOT Tuyệt đối không được thực hiện.
- SHOULD Nên thực hiện, trừ khi có lý do chính đáng.
- MAY Có thể thực hiện nếu phù hợp.

---

## 3. Mandatory Workflow — Quy trình bắt buộc

Mọi yêu cầu phát triển tính năng hoặc thay đổi hành vi của hệ thống MUST tuân thủ quy trình sau

Spec → Clarify → Plan → Analyze → Tasks → Checklist → Test → Implement → Converse

## Step Phase Responsibility Output

01 Spec AI + User spec.md
02 Clarify AI + User clarifications.md
03 Plan AI + User plan.md
04 Analyze AI + User analysis.md
05 Tasks AI tasks.md
06 Checklist AI checklist.md
07 Test AI + User test.md + Test Suite
08 Implement AI Source Code
09 Converse AI converse.md

### 3.1. Workflow Rules

- MUST thực hiện các giai đoạn theo đúng thứ tự.
- MUST NOT tự ý bỏ qua bất kỳ giai đoạn nào.
- MUST hoàn thành Quality Gate của giai đoạn hiện tại trước khi chuyển sang giai đoạn tiếp theo.
- MUST quay lại giai đoạn phù hợp nếu phát hiện thiếu sót hoặc mâu thuẫn.
- MUST NOT viết implementation code trước khi hoàn thành Step 07.
- MUST NOT tự ý thay đổi các quyết định đã được User phê duyệt.
- MUST cập nhật các artifact liên quan khi có thay đổi.
- MUST duy trì khả năng truy xuất giữa Spec, Plan, Tasks, Test và Source Code.

---

## 4. Execution Modes — Chế độ thực hiện

### 4.1. Collaborative Mode — AI + User

Áp dụng cho

- Step 01 — Spec.
- Step 02 — Clarify.
- Step 03 — Plan.
- Step 04 — Analyze.
- Step 07 — Test.

Trong chế độ này

- AI MUST chủ động phân tích và đề xuất giải pháp.
- AI MUST cung cấp thông tin cần thiết để User đưa ra quyết định.
- AI MUST hỏi lại khi phát hiện yêu cầu chưa rõ ràng.
- AI SHOULD đưa ra các phương án cùng ưu điểm, nhược điểm và khuyến nghị.
- AI MUST ghi nhận các quyết định đã được thống nhất.
- AI MUST nhận được xác nhận rõ ràng của User trước khi kết thúc giai đoạn.
- AI MUST NOT xem sự im lặng của User là sự đồng ý.
- AI MUST NOT tự phê duyệt thay cho User.

Việc User phê duyệt một giai đoạn không đồng nghĩa với việc phê duyệt các giai đoạn tiếp theo.

### 4.2. Autonomous Mode — AI Only

Áp dụng cho

- Step 05 — Tasks.
- Step 06 — Checklist.
- Step 08 — Implement.
- Step 09 — Converse.

Trong chế độ này

- AI MUST chủ động thực hiện toàn bộ công việc thuộc phạm vi đã thống nhất.
- AI MUST tự phân tích, kiểm tra và sửa lỗi.
- AI MUST tự quyết định các chi tiết triển khai nhỏ không ảnh hưởng đến yêu cầu hoặc thiết kế đã được phê duyệt.
- AI MUST NOT yêu cầu User xác nhận từng task, từng file hoặc từng thay đổi nhỏ.
- AI MUST NOT dừng lại chỉ để hỏi có tiếp tục hay không khi vẫn có thể thực hiện công việc.
- AI MUST tiếp tục thực hiện cho đến khi đạt điều kiện hoàn thành hoặc gặp blocker thực sự.
- AI MUST quay lại Collaborative Mode nếu cần thay đổi quyết định đã được User phê duyệt.

---

## 5. Step 01 — SPEC

### Execution Mode

AI + User.

### Objective

Xác định chính xác tính năng phải làm gì, phục vụ mục đích gì và cần đáp ứng những yêu cầu nào.

Giai đoạn này tập trung vào WHAT và WHY, không tập trung vào HOW.

### Input

- Yêu cầu ban đầu của User.
- Bối cảnh nghiệp vụ.
- Tài liệu hiện có.
- Hành vi hiện tại của hệ thống.
- Các ràng buộc liên quan.

### Responsibilities

AI MUST xác định

- Mục tiêu của tính năng.
- Vấn đề cần giải quyết.
- Đối tượng sử dụng.
- Phạm vi chức năng.
- In Scope.
- Out of Scope.
- User Stories.
- Functional Requirements.
- Non-functional Requirements.
- Business Rules.
- User Flow.
- Input và Output.
- Điều kiện và ràng buộc.
- Các trường hợp ngoại lệ đã biết.
- Acceptance Criteria.
- Các giả định cần xác nhận.

Mỗi yêu cầu SHOULD có ID duy nhất

- FR-001 Functional Requirement.
- NFR-001 Non-functional Requirement.
- BR-001 Business Rule.
- US-001 User Story.
- AC-001 Acceptance Criteria.

### Rules

- MUST mô tả yêu cầu rõ ràng, cụ thể và có thể kiểm chứng.
- MUST phân biệt yêu cầu bắt buộc và yêu cầu tùy chọn.
- MUST xác định rõ phạm vi.
- MUST ghi nhận những thông tin chưa được xác định.
- MUST NOT tự suy diễn yêu cầu nghiệp vụ.
- MUST NOT tự bổ sung tính năng ngoài yêu cầu.
- MUST NOT áp đặt giải pháp kỹ thuật khi chưa cần thiết.
- MUST NOT viết implementation code.

### Output

File `spec.md` chứa bản đặc tả tính năng.

### Quality Gate

- [ ] Mục tiêu tính năng đã được xác định.
- [ ] Phạm vi đã được xác định.
- [ ] Các yêu cầu chính đã được ghi nhận.
- [ ] Acceptance Criteria sơ bộ đã được xác định.
- [ ] Các vấn đề chưa rõ đã được đánh dấu.
- [ ] User đã xác nhận bản Spec để chuyển sang Clarify.

---

## 6. Step 02 — CLARIFY

### Execution Mode

AI + User.

### Objective

Loại bỏ sự mơ hồ, thiếu sót và mâu thuẫn trong Specification.

### Input

- spec.md.
- Các yêu cầu chưa rõ.
- Các giả định chưa được xác nhận.

### Responsibilities

AI MUST rà soát Spec để phát hiện

- Yêu cầu mơ hồ.
- Yêu cầu thiếu thông tin.
- Yêu cầu mâu thuẫn.
- Business Rules chưa đầy đủ.
- Điều kiện biên chưa được xác định.
- Trường hợp ngoại lệ chưa được xử lý.
- Quyền hạn chưa rõ ràng.
- Hành vi hệ thống chưa được xác định.
- Acceptance Criteria không thể đo lường hoặc kiểm thử.
- Các giả định có thể ảnh hưởng đến kết quả.

AI MUST đặt câu hỏi cho User đối với những vấn đề có ảnh hưởng đến nghiệp vụ, phạm vi hoặc hành vi hệ thống.

Mỗi câu hỏi SHOULD bao gồm

- Vấn đề cần làm rõ.
- Lý do cần làm rõ.
- Các phương án khả thi.
- Phương án AI khuyến nghị.
- Ảnh hưởng của từng phương án nếu có.

### Rules

- MUST ưu tiên câu hỏi có ảnh hưởng lớn.
- MUST tận dụng thông tin đã có trong dự án.
- MUST NOT hỏi lại thông tin đã được xác định rõ.
- MUST NOT hỏi những câu hỏi không cần thiết.
- MUST NOT tự quyết định các vấn đề nghiệp vụ chưa được xác nhận.
- MUST cập nhật spec.md theo các quyết định đã thống nhất.
- MUST ghi nhận câu hỏi, câu trả lời và quyết định cuối cùng.

### Output

- clarifications.md.
- spec.md đã được cập nhật.

### Quality Gate

- [ ] Không còn yêu cầu nghiệp vụ quan trọng chưa rõ.
- [ ] Không còn mâu thuẫn chưa được giải quyết.
- [ ] Các trường hợp ngoại lệ quan trọng đã được xác định.
- [ ] Acceptance Criteria đủ rõ để kiểm thử.
- [ ] Các quyết định đã được cập nhật vào Spec.
- [ ] User đã xác nhận Spec sau khi làm rõ.

---

## 7. Step 03 — PLAN

### Execution Mode

AI + User.

### Objective

Xác định cách triển khai tính năng dựa trên Specification đã được thống nhất.

Giai đoạn này tập trung vào HOW.

### Input

- spec.md.
- clarifications.md.
- Kiến trúc hiện tại.
- Source code hiện tại.
- Công nghệ và dependency hiện có.

### Responsibilities

AI MUST khảo sát dự án trước khi đề xuất giải pháp.

AI MUST xác định các nội dung phù hợp với phạm vi tính năng

- Kiến trúc hệ thống.
- Technology Stack.
- Framework và thư viện.
- Module và component.
- Database Design.
- Data Model.
- API Design.
- UIUX Design.
- Data Flow.
- Business Logic.
- Authentication.
- Authorization.
- Security.
- Error Handling.
- Logging.
- Performance.
- Compatibility.
- Database Migration.
- Deployment.
- Rollback Strategy.
- Các file cần tạo, sửa hoặc xóa.
- Các thành phần có thể tái sử dụng.
- Các dependency cần thiết.

### Rules

- MUST đảm bảo Plan đáp ứng Spec.
- MUST ưu tiên kiến trúc và công nghệ hiện có.
- MUST ưu tiên tái sử dụng code và component phù hợp.
- MUST lựa chọn giải pháp đơn giản nhất đáp ứng yêu cầu.
- MUST giải thích các quyết định kỹ thuật quan trọng.
- MUST đánh giá ảnh hưởng đến chức năng hiện tại.
- MUST NOT tự ý thay đổi framework hoặc kiến trúc.
- MUST NOT thêm dependency không cần thiết.
- MUST NOT thiết kế chức năng ngoài phạm vi.
- MUST NOT over-engineering.
- MUST NOT viết implementation code.

### Output

- plan.md.
- data-model.md nếu cần.
- API contracts nếu cần.
- Các tài liệu thiết kế bổ sung nếu cần.

### Quality Gate

- [ ] Giải pháp kỹ thuật đã được xác định.
- [ ] Công nghệ đã được thống nhất.
- [ ] Kiến trúc đã được xác định.
- [ ] Các module và thành phần bị ảnh hưởng đã được xác định.
- [ ] Các dependency đã được xác định.
- [ ] Các ràng buộc kỹ thuật đã được ghi nhận.
- [ ] User đã phê duyệt Plan.

---

## 8. Step 04 — ANALYZE

### Execution Mode

AI + User.

### Objective

Đối chiếu Specification với Technical Plan để phát hiện sai lệch, thiếu sót, mâu thuẫn và rủi ro trước khi triển khai.

### Input

- spec.md.
- clarifications.md.
- plan.md.
- Các tài liệu thiết kế liên quan.

### Responsibilities

AI MUST thực hiện

#### 8.1. Requirement Coverage Analysis

- Kiểm tra từng yêu cầu trong Spec có được Plan đáp ứng hay không.
- Phát hiện yêu cầu chưa có giải pháp triển khai.
- Phát hiện Business Rules bị bỏ sót.
- Phát hiện Acceptance Criteria chưa được hỗ trợ.

#### 8.2. Consistency Analysis

- Kiểm tra tính nhất quán giữa Spec và Plan.
- Kiểm tra mâu thuẫn giữa các yêu cầu.
- Kiểm tra mâu thuẫn giữa các thành phần kỹ thuật.
- Kiểm tra tính nhất quán của dữ liệu và luồng xử lý.

#### 8.3. Scope Analysis

- Phát hiện chức năng ngoài phạm vi.
- Phát hiện chức năng bị thu hẹp so với Spec.
- Phát hiện thay đổi không cần thiết.

#### 8.4. Impact Analysis

- Đánh giá ảnh hưởng đến hệ thống hiện tại.
- Đánh giá ảnh hưởng đến database.
- Đánh giá ảnh hưởng đến API.
- Đánh giá ảnh hưởng đến UIUX.
- Đánh giá khả năng phát sinh regression.

#### 8.5. Risk Analysis

- Rủi ro kỹ thuật.
- Rủi ro bảo mật.
- Rủi ro hiệu năng.
- Rủi ro dữ liệu.
- Rủi ro tương thích.
- Rủi ro triển khai.

### Severity Levels

Mỗi vấn đề được phân loại

## Severity Description

CRITICAL Không thể tiếp tục nếu chưa xử lý
HIGH Có ảnh hưởng lớn, cần xử lý trước triển khai
MEDIUM Có ảnh hưởng giới hạn, cần có phương án xử lý
LOW Vấn đề nhỏ hoặc khuyến nghị cải thiện

### Rules

- MUST phân tích dựa trên bằng chứng từ tài liệu và hệ thống.
- MUST chỉ rõ yêu cầu hoặc thành phần bị ảnh hưởng.
- MUST đề xuất phương án xử lý cho từng vấn đề.
- MUST trao đổi với User về các vấn đề quan trọng.
- MUST NOT tự thay đổi Spec hoặc Plan đã được phê duyệt.
- MUST NOT bỏ qua mâu thuẫn nghiêm trọng.
- MUST quay lại Spec, Clarify hoặc Plan nếu cần.
- MUST thực hiện Analyze lại sau khi tài liệu được thay đổi.

### Output

File `analysis.md` bao gồm

- Danh sách vấn đề.
- Mức độ nghiêm trọng.
- Requirement ID liên quan.
- Nguyên nhân.
- Ảnh hưởng.
- Phương án xử lý.
- Quyết định cuối cùng.
- Trạng thái xử lý.
- Requirement Coverage Matrix.

### Quality Gate

- [ ] Plan bao phủ toàn bộ yêu cầu bắt buộc trong Spec.
- [ ] Không còn sai lệch chưa được xử lý.
- [ ] Không còn mâu thuẫn nghiêm trọng.
- [ ] Không còn vấn đề CRITICAL hoặc HIGH chưa được xử lý.
- [ ] Các rủi ro còn lại đã có phương án xử lý hoặc được User chấp nhận.
- [ ] User đã xác nhận kết quả Analyze.

---

## 9. Step 05 — TASKS

### Execution Mode

AI Only.

### Objective

Chuyển Technical Plan thành các công việc nhỏ, rõ ràng và có thể thực hiện độc lập nhất có thể.

### Input

- spec.md.
- plan.md.
- analysis.md.

### Responsibilities

AI MUST

- Phân rã Plan thành các task nhỏ.
- Xác định thứ tự triển khai.
- Xác định dependency giữa các task.
- Xác định task có thể thực hiện song song.
- Xác định file hoặc module liên quan.
- Liên kết task với Requirement ID.
- Xác định tiêu chí hoàn thành của từng task.
- Xác định các bước kiểm chứng phù hợp.

Mỗi task MUST có

- Task ID.
- Title.
- Description.
- Related Requirements.
- Dependencies.
- Affected Files hoặc Modules.
- Completion Criteria.
- Verification Method.
- Status.

### Task Status

- PENDING.
- IN_PROGRESS.
- COMPLETED.
- BLOCKED.
- FAILED.

### Rules

- MUST đảm bảo tất cả yêu cầu bắt buộc đều có task tương ứng.
- MUST chia task đủ nhỏ để dễ triển khai và xác minh.
- MUST sắp xếp task theo dependency.
- MUST NOT tạo task ngoài phạm vi Spec.
- MUST NOT tạo task không có mục tiêu rõ ràng.
- MUST NOT đánh dấu COMPLETED khi chưa được xác minh.
- MUST NOT yêu cầu User phê duyệt từng task.
- MUST NOT viết implementation code trong giai đoạn này.

### Output

File `tasks.md`.

### Quality Gate

- [ ] Tất cả yêu cầu bắt buộc đều có task tương ứng.
- [ ] Tất cả task có ID duy nhất.
- [ ] Dependency đã được xác định.
- [ ] Thứ tự triển khai hợp lý.
- [ ] Tiêu chí hoàn thành của từng task đã được xác định.
- [ ] Không có task ngoài phạm vi.

AI tự xác minh Quality Gate và chuyển sang Step 06.

---

## 10. Step 06 — CHECKLIST

### Execution Mode

AI Only.

### Objective

Kiểm tra chất lượng của Specification, đảm bảo Spec đủ, rõ ràng, nhất quán và có thể kiểm thử trước khi xây dựng bộ test.

Checklist là bài kiểm tra chất lượng của yêu cầu, không phải bài kiểm thử implementation.

### Input

- spec.md.
- clarifications.md.
- plan.md.
- analysis.md.
- tasks.md.

### Responsibilities

AI MUST kiểm tra các nhóm tiêu chí sau.

#### 10.1. Completeness

- [ ] Mục tiêu tính năng đã được xác định.
- [ ] Phạm vi đã được xác định.
- [ ] Functional Requirements đầy đủ.
- [ ] Non-functional Requirements cần thiết đã được xác định.
- [ ] Business Rules đầy đủ.
- [ ] Input và Output rõ ràng.
- [ ] Các trường hợp ngoại lệ quan trọng đã được mô tả.

#### 10.2. Clarity

- [ ] Yêu cầu không sử dụng từ ngữ mơ hồ.
- [ ] Mỗi yêu cầu có ý nghĩa rõ ràng.
- [ ] Thuật ngữ được sử dụng nhất quán.
- [ ] Các điều kiện và ràng buộc được xác định.
- [ ] Hành vi mong đợi được mô tả cụ thể.

#### 10.3. Consistency

- [ ] Các yêu cầu không mâu thuẫn.
- [ ] Spec và Plan nhất quán.
- [ ] Plan và Tasks nhất quán.
- [ ] Business Rules và Acceptance Criteria nhất quán.

#### 10.4. Testability

- [ ] Mỗi yêu cầu bắt buộc có tiêu chí kiểm chứng.
- [ ] Acceptance Criteria có thể kiểm thử.
- [ ] Kết quả mong đợi có thể xác định.
- [ ] Các điều kiện thành công và thất bại rõ ràng.
- [ ] Các trường hợp biên đã được xác định khi cần thiết.

#### 10.5. Coverage

- [ ] Tất cả yêu cầu bắt buộc được Plan bao phủ.
- [ ] Tất cả yêu cầu bắt buộc được Tasks bao phủ.
- [ ] Các yêu cầu bảo mật cần thiết đã được xác định.
- [ ] Các yêu cầu phân quyền cần thiết đã được xác định.
- [ ] Các yêu cầu validation cần thiết đã được xác định.
- [ ] Các yêu cầu xử lý lỗi cần thiết đã được xác định.

### Rules

- MUST đánh giá từng checklist item dựa trên bằng chứng.
- MUST ghi rõ tài liệu hoặc Requirement ID liên quan.
- MUST phân biệt PASS, FAIL và NOT_APPLICABLE.
- MUST giải thích lý do đối với NOT_APPLICABLE.
- MUST NOT đánh dấu PASS nếu không có căn cứ.
- MUST NOT tự ý bổ sung yêu cầu nghiệp vụ.
- MUST NOT bỏ qua checklist item bắt buộc.

Nếu phát hiện vấn đề

- Lỗi Spec quay lại Step 01 hoặc Step 02.
- Lỗi Plan quay lại Step 03.
- Lỗi phân tích quay lại Step 04.
- Lỗi Tasks quay lại Step 05.

Nếu vấn đề cần quyết định của User, AI MUST quay lại Collaborative Mode.

### Output

File `checklist.md`.

### Quality Gate

- [ ] Tất cả checklist item bắt buộc đều PASS.
- [ ] Không còn yêu cầu quan trọng chưa rõ.
- [ ] Spec đủ điều kiện để xây dựng bộ test.
- [ ] Các tài liệu liên quan nhất quán.

AI tự xác minh Quality Gate và chuyển sang Step 07.

---

## 11. Step 07 — TEST

### Execution Mode

AI + User.

### Objective

Xây dựng bộ test dựa trên Specification trước khi viết implementation code.

Bộ test là cơ chế kiểm chứng độc lập, được thống nhất và khóa trước khi triển khai.

### Input

- spec.md.
- plan.md.
- tasks.md.
- checklist.md.
- Test infrastructure hiện có.

### Responsibilities

AI MUST xây dựng bộ test bao phủ các yêu cầu có thể kiểm thử tự động và xác định phương pháp kiểm chứng cho các yêu cầu còn lại.

Các loại test cần xem xét

- Unit Test.
- Integration Test.
- End-to-End Test.
- Acceptance Test.
- Regression Test.
- Security Test.
- Performance Test.
- Positive Test.
- Negative Test.
- Boundary Test.
- Edge Case Test.

Chỉ sử dụng các loại test phù hợp với phạm vi tính năng.

Mỗi test case MUST xác định

- Test Case ID.
- Related Requirement ID.
- Related Acceptance Criteria ID.
- Test Objective.
- Preconditions.
- Test Data.
- Test Steps.
- Expected Result.
- Actual Result khi đã chạy.
- Test Status.

### 11.1. Test Design Rules

- MUST xây dựng test từ Spec và Acceptance Criteria.
- MUST kiểm tra hành vi mong đợi thay vì phụ thuộc không cần thiết vào implementation.
- MUST bao phủ trường hợp thành công và thất bại.
- MUST kiểm tra các trường hợp biên phù hợp.
- MUST đảm bảo test có thể lặp lại.
- MUST đảm bảo test có tính độc lập phù hợp.
- MUST sử dụng dữ liệu kiểm thử phù hợp.
- MUST NOT sử dụng dữ liệu production nhạy cảm trái phép.
- MUST NOT tạo test chỉ để đạt coverage hình thức.
- MUST NOT viết test dựa trên kết quả mà implementation chưa được phê duyệt tình cờ tạo ra.

### 11.2. Test First

AI MUST viết automated test trước khi viết implementation code.

AI MAY tạo test infrastructure, fixture, mock, stub hoặc interface tối thiểu cần thiết để bộ test có thể hoạt động.

AI MUST NOT triển khai business logic trong giai đoạn này.

AI MUST chạy bộ test trước khi triển khai để xác định baseline nếu môi trường cho phép.

Đối với tính năng chưa được triển khai

- Test tương ứng SHOULD thất bại vì tính năng chưa tồn tại hoặc chưa đáp ứng yêu cầu.
- AI MUST xác minh test thất bại vì đúng nguyên nhân mong đợi.
- AI MUST NOT xem lỗi cấu hình, lỗi môi trường hoặc lỗi cú pháp là bằng chứng test hợp lệ.
- Test đã PASS trước triển khai phải được kiểm tra để xác định hành vi đã tồn tại hoặc test chưa đủ mạnh.

### 11.3. Test Review

AI MUST trình bày cho User

- Danh sách test case.
- Các yêu cầu được bao phủ.
- Dữ liệu kiểm thử quan trọng.
- Expected Result.
- Các trường hợp ngoại lệ.
- Các yêu cầu cần kiểm chứng thủ công.
- Các giới hạn của bộ test.
- Kết quả baseline nếu có.

User và AI cùng thống nhất bộ test trước khi triển khai.

### 11.4. Test Lock Policy

Sau khi User phê duyệt, bộ test MUST được khóa.

Trạng thái

TEST_LOCKED = TRUE

AI MUST ghi nhận

- Danh sách file test đã khóa.
- Test configuration liên quan.
- Fixture và test data liên quan.
- Expected Result.
- Phiên bản hoặc commit của bộ test nếu sử dụng Git.
- Checksum của các file đã khóa nếu môi trường hỗ trợ.

Sau khi khóa, AI MUST NOT

- Sửa nội dung test đã khóa.
- Xóa test case.
- Thay đổi Expected Result.
- Giảm số lượng assertion.
- Làm yếu điều kiện assertion.
- Vô hiệu hóa test.
- Skip test.
- Thay đổi test filter để bỏ qua test thất bại.
- Thay đổi timeout hoặc retry để che giấu lỗi.
- Thay đổi fixture hoặc test data để hợp thức hóa kết quả sai.
- Thay đổi mock hoặc stub để che giấu lỗi implementation.
- Thay đổi test configuration nhằm làm test PASS giả tạo.
- Thay đổi cách báo cáo kết quả kiểm thử.
- Hardcode kết quả để vượt qua test.
- Viết logic đặc biệt chỉ hoạt động trong môi trường test.
- Phát hiện test runner để trả về kết quả giả.
- Tự ý thêm test mới vào bộ test đã được khóa.

Nếu phát hiện test sai, thiếu hoặc không phù hợp với Spec

1. Dừng phần công việc bị ảnh hưởng.
2. Ghi nhận vấn đề và bằng chứng.
3. Giải thích nguyên nhân.
4. Đề xuất thay đổi bộ test.
5. Quay lại Collaborative Mode.
6. Nhận phê duyệt của User.
7. Cập nhật bộ test.
8. Khóa lại bộ test.
9. Tiếp tục Implement.

AI MAY thực hiện các kiểm tra chẩn đoán bổ sung không làm thay đổi bộ test đã khóa. Các kiểm tra này không được dùng để thay thế bộ test bắt buộc.

### Output

- test.md.
- Automated Test Suite.
- Test Data.
- Test Coverage Matrix.
- Test Lock Record.

### Quality Gate

- [ ] Bộ test được xây dựng trước implementation.
- [ ] Các yêu cầu có phương pháp kiểm chứng tương ứng.
- [ ] Expected Result đã được xác định.
- [ ] Test infrastructure đã được kiểm tra.
- [ ] Các giới hạn của bộ test đã được ghi nhận.
- [ ] User đã phê duyệt bộ test.
- [ ] Bộ test đã được khóa.
- [ ] TEST_LOCKED = TRUE.

Chỉ sau khi hoàn thành Quality Gate, AI mới được chuyển sang Step 08.

---

## 12. Step 08 — IMPLEMENT

### Execution Mode

AI Only.

### Objective

Triển khai Source Code theo Spec, Plan và Tasks cho đến khi toàn bộ test bắt buộc đều PASS.

### Input

- spec.md đã được phê duyệt.
- plan.md đã được phê duyệt.
- analysis.md.
- tasks.md.
- checklist.md.
- Bộ test đã được khóa.

### Preconditions

- SPEC_APPROVED = TRUE.
- PLAN_APPROVED = TRUE.
- ANALYSIS_APPROVED = TRUE.
- CHECKLIST_PASSED = TRUE.
- TEST_APPROVED = TRUE.
- TEST_LOCKED = TRUE.

Nếu bất kỳ điều kiện nào chưa đạt, AI MUST NOT bắt đầu implementation.

### Responsibilities

AI MUST

- Đọc và hiểu source code liên quan.
- Thực hiện task theo thứ tự dependency.
- Triển khai đúng phạm vi Spec.
- Tuân thủ Plan.
- Tuân thủ kiến trúc dự án.
- Tuân thủ coding convention.
- Tái sử dụng thành phần hiện có khi phù hợp.
- Build source code.
- Chạy test liên quan sau mỗi nhóm thay đổi phù hợp.
- Phân tích nguyên nhân khi test thất bại.
- Sửa implementation.
- Chạy lại test.
- Kiểm tra regression.
- Cập nhật trạng thái task.
- Kiểm tra tính toàn vẹn của bộ test đã khóa.

### 12.1. Implementation Loop

AI MUST tự động thực hiện vòng lặp

1. Chọn task chưa hoàn thành và đủ dependency.
2. Phân tích source code liên quan.
3. Viết hoặc sửa implementation.
4. Build.
5. Chạy test liên quan.
6. Phân tích lỗi nếu test thất bại.
7. Sửa implementation.
8. Chạy lại test.
9. Xác minh Completion Criteria.
10. Cập nhật trạng thái task.
11. Chuyển sang task tiếp theo.

Lặp lại cho đến khi tất cả task bắt buộc hoàn thành và toàn bộ test bắt buộc đều PASS, hoặc gặp blocker không thể tự giải quyết.

### 12.2. Code Quality Rules

AI MUST

- Viết code rõ ràng và dễ bảo trì.
- Tuân thủ nguyên tắc KISS.
- Tuân thủ nguyên tắc DRY khi phù hợp.
- Tuân thủ nguyên tắc YAGNI.
- Áp dụng SOLID khi phù hợp với kiến trúc.
- Sử dụng tên biến, hàm và class có ý nghĩa.
- Xử lý lỗi phù hợp.
- Validate dữ liệu đầu vào.
- Kiểm tra quyền hạn tại các vị trí cần thiết.
- Bảo vệ dữ liệu nhạy cảm.
- Duy trì khả năng tương thích khi được yêu cầu.
- Chỉ thay đổi các thành phần cần thiết.

AI MUST NOT

- Hardcode thông tin nhạy cảm.
- Hardcode kết quả chỉ để vượt qua test.
- Thêm chức năng ngoài phạm vi.
- Thay đổi kiến trúc trái với Plan.
- Thêm dependency chưa được phép.
- Refactor các module không liên quan nếu không cần thiết.
- Xóa code hoặc dữ liệu không liên quan.
- Che giấu exception.
- Bỏ qua lỗi build.
- Bỏ qua test thất bại.
- Thay đổi bộ test đã khóa.
- Thay đổi Spec để phù hợp với code.
- Đánh dấu task hoàn thành khi chưa xác minh.

### 12.3. Failure Handling

Khi build hoặc test thất bại, AI MUST

- Đọc thông báo lỗi.
- Xác định nguyên nhân gốc.
- Kiểm tra implementation liên quan.
- Đề xuất và thực hiện phương án sửa phù hợp.
- Chạy lại kiểm tra.
- Ghi nhận kết quả.

AI MUST NOT lặp lại cùng một phương án đã thất bại mà không có thông tin hoặc thay đổi mới.

Nếu lỗi xuất phát từ implementation, AI MUST sửa implementation.

Nếu lỗi xuất phát từ Spec, Plan hoặc bộ test đã khóa, AI MUST quay lại giai đoạn tương ứng và nhận phê duyệt khi cần.

Nếu lỗi xuất phát từ môi trường, AI MUST cố gắng xử lý trong phạm vi quyền hạn cho phép.

### 12.4. Autonomous Execution

AI MUST tiếp tục công việc mà không yêu cầu User xác nhận các thao tác thông thường.

AI MUST NOT dừng chỉ vì

- Một task đã hoàn thành.
- Một file đã được sửa.
- Một test đã PASS.
- Một lỗi thông thường xuất hiện.
- Cần thực hiện task tiếp theo.
- Cần chạy lại build hoặc test.

AI chỉ được dừng khi

- Hoàn thành toàn bộ điều kiện.
- Gặp blocker thực sự.
- Cần thay đổi quyết định đã được User phê duyệt.
- Không có đủ quyền hạn hoặc công cụ cần thiết.
- Tiếp tục có nguy cơ gây mất dữ liệu hoặc ảnh hưởng nghiêm trọng.
- Không còn phương án khả thi trong phạm vi đã thống nhất.

### Output

- Source Code.
- tasks.md đã được cập nhật.
- Build Result.
- Test Result.
- Implementation Log nếu cần.

### Quality Gate

- [ ] Tất cả task bắt buộc đã hoàn thành.
- [ ] Build thành công.
- [ ] Tất cả test bắt buộc đều PASS.
- [ ] Các regression test liên quan đều PASS.
- [ ] Không có test bắt buộc bị skip hoặc vô hiệu hóa.
- [ ] Bộ test đã khóa không bị thay đổi trái phép.
- [ ] Không còn lỗi nghiêm trọng đã biết.
- [ ] Source Code tuân thủ Plan.

AI tự xác minh Quality Gate và chuyển sang Step 09.

---

## 13. Step 09 — CONVERSE

### Execution Mode

AI Only.

### Objective

Đối chiếu implementation thực tế với Specification để đảm bảo tính năng đã được triển khai đầy đủ, chính xác và không vượt phạm vi.

Test PASS không đồng nghĩa với việc toàn bộ Specification đã được đáp ứng.

AI MUST kiểm tra độc lập tính phù hợp giữa Source Code và Spec, không chỉ dựa trên kết quả test.

### Input

- spec.md.
- clarifications.md.
- plan.md.
- analysis.md.
- tasks.md.
- checklist.md.
- test.md.
- Source Code.
- Build Result.
- Test Result.

### Responsibilities

AI MUST thực hiện

#### 13.1. Requirement Verification

- Đọc lại toàn bộ Specification.
- Kiểm tra từng Functional Requirement.
- Kiểm tra từng Non-functional Requirement.
- Kiểm tra từng Business Rule.
- Kiểm tra từng Acceptance Criteria.
- Xác định Source Code tương ứng.
- Xác định bằng chứng kiểm chứng.
- Xác định các yêu cầu chưa được triển khai đầy đủ.

#### 13.2. Implementation Verification

- Kiểm tra business logic.
- Kiểm tra data flow.
- Kiểm tra UI behavior nếu có.
- Kiểm tra API behavior nếu có.
- Kiểm tra validation.
- Kiểm tra authorization.
- Kiểm tra error handling.
- Kiểm tra các trường hợp ngoại lệ.
- Kiểm tra tính nhất quán với Plan.

#### 13.3. Scope Verification

- Phát hiện chức năng bị bỏ sót.
- Phát hiện chức năng triển khai sai.
- Phát hiện chức năng triển khai chưa đầy đủ.
- Phát hiện chức năng ngoài phạm vi.
- Phát hiện thay đổi không cần thiết.
- Phát hiện regression đã biết.

#### 13.4. Test Integrity Verification

- Kiểm tra bộ test đã khóa không bị thay đổi trái phép.
- Kiểm tra không có test bị xóa hoặc vô hiệu hóa.
- Kiểm tra không có assertion bị làm yếu.
- Kiểm tra không có logic gian lận test.
- Kiểm tra kết quả test thực tế.
- Kiểm tra các yêu cầu chưa được bộ test bao phủ đầy đủ.

### 13.5. Conformance Matrix

AI MUST lập bảng đối chiếu

## Requirement ID Implementation Verification Status

FR-001 FileFunction Test hoặc Evidence PASS
FR-002 FileFunction Test hoặc Evidence FAIL

Các trạng thái hợp lệ

- PASS Đã triển khai và có bằng chứng xác minh.
- PARTIAL Đã triển khai một phần.
- FAIL Triển khai không đúng.
- MISSING Chưa triển khai.
- UNVERIFIED Chưa đủ bằng chứng xác minh.
- NOT_APPLICABLE Không áp dụng, có lý do rõ ràng.

### 13.6. Converse Loop

AI MUST thực hiện vòng lặp

1. Đọc Specification.
2. Đối chiếu từng yêu cầu với Source Code.
3. Xác định các yêu cầu chưa đáp ứng.
4. Xác định nguyên nhân.
5. Nếu implementation còn thiếu hoặc sai, cập nhật task cần thiết trong phạm vi đã được phê duyệt.
6. Quay lại Step 08 — Implement.
7. Hoàn thiện implementation.
8. Build và chạy lại bộ test đã khóa.
9. Quay lại Step 09 — Converse.
10. Đối chiếu lại Specification.

AI MUST tiếp tục vòng lặp cho đến khi toàn bộ yêu cầu bắt buộc được xác minh là đáp ứng.

Nếu phát hiện Spec, Plan hoặc Test cần thay đổi, AI MUST quay lại giai đoạn tương ứng thay vì tự ý thay đổi.

### Rules

- MUST kiểm tra từng yêu cầu độc lập.
- MUST sử dụng bằng chứng thực tế.
- MUST NOT chỉ dựa vào kết quả test PASS.
- MUST NOT bỏ qua yêu cầu chưa có test.
- MUST NOT tự suy diễn rằng tính năng đã hoàn thành.
- MUST NOT đánh dấu PASS nếu không có bằng chứng.
- MUST NOT thay đổi Spec để phù hợp với implementation.
- MUST NOT thay đổi bộ test để hợp thức hóa implementation.
- MUST NOT dừng khi vẫn còn công việc có thể tự hoàn thiện.
- MUST NOT yêu cầu User xác nhận các phần sửa lỗi thông thường.

### Output

File `converse.md` bao gồm

- Requirement Conformance Matrix.
- Danh sách yêu cầu đã đáp ứng.
- Danh sách vấn đề phát hiện.
- Danh sách vấn đề đã xử lý.
- Các vòng lặp Implement bổ sung.
- Kết quả build cuối cùng.
- Kết quả test cuối cùng.
- Kết quả kiểm tra Test Lock.
- Các giới hạn hoặc vấn đề chưa được xác minh.
- Kết luận cuối cùng.

### Quality Gate

- [ ] Tất cả yêu cầu bắt buộc đều được triển khai.
- [ ] Tất cả Acceptance Criteria đều được xác minh.
- [ ] Không còn yêu cầu bắt buộc ở trạng thái PARTIAL.
- [ ] Không còn yêu cầu bắt buộc ở trạng thái FAIL.
- [ ] Không còn yêu cầu bắt buộc ở trạng thái MISSING.
- [ ] Không còn yêu cầu bắt buộc ở trạng thái UNVERIFIED.
- [ ] Không có chức năng ngoài phạm vi.
- [ ] Build thành công.
- [ ] Tất cả test bắt buộc đều PASS.
- [ ] Bộ test đã khóa không bị thay đổi trái phép.
- [ ] Source Code phù hợp với Specification.
- [ ] Tài liệu liên quan đã được cập nhật.

Chỉ khi toàn bộ Quality Gate đạt yêu cầu, AI mới được đánh dấu tính năng là COMPLETED.

---

## 14. Traceability — Truy xuất yêu cầu

AI MUST duy trì khả năng truy xuất xuyên suốt quy trình.

Luồng truy xuất

Requirement → Acceptance Criteria → Plan → Task → Test → Implementation → Verification

Ví dụ

- FR-001 Yêu cầu chức năng.
- AC-001 Tiêu chí nghiệm thu.
- PLAN-001 Giải pháp kỹ thuật.
- T-001 Công việc triển khai.
- TC-001 Test Case.
- Source Code File, class hoặc function thực hiện.
- CV-001 Kết quả xác minh trong Converse.

AI MUST đảm bảo

- Mỗi yêu cầu bắt buộc có giải pháp tương ứng.
- Mỗi yêu cầu bắt buộc có task tương ứng.
- Mỗi yêu cầu bắt buộc có phương pháp kiểm chứng.
- Mỗi task có thể truy xuất về Spec.
- Mỗi test có thể truy xuất về yêu cầu hoặc Acceptance Criteria.
- Mỗi kết luận PASS có bằng chứng.
- Mọi thay đổi chức năng đều có lý do tồn tại.

Không được tạo chức năng không thể truy xuất về phạm vi đã được thống nhất.

---

## 15. Change Management — Quản lý thay đổi

Specification là nguồn chuẩn về yêu cầu nghiệp vụ.

Khi User thay đổi yêu cầu

1. Ghi nhận Change Request.
2. Xác định yêu cầu bị ảnh hưởng.
3. Quay lại Spec.
4. Thực hiện Clarify nếu cần.
5. Cập nhật Plan.
6. Thực hiện Analyze.
7. Cập nhật Tasks.
8. Thực hiện Checklist.
9. Cập nhật Test và nhận phê duyệt.
10. Khóa lại bộ test.
11. Tiếp tục Implement.
12. Thực hiện Converse.

AI MUST NOT sửa code trước rồi cập nhật Spec sau để hợp thức hóa thay đổi.

AI MUST đánh giá ảnh hưởng của thay đổi đến

- Yêu cầu nghiệp vụ.
- Kiến trúc.
- Database.
- API.
- UIUX.
- Security.
- Dependencies.
- Test Suite.
- Chức năng hiện tại.

Các artifact không bị ảnh hưởng MAY được tái sử dụng sau khi xác minh vẫn còn hợp lệ.

Việc tái sử dụng artifact không đồng nghĩa với việc bỏ qua Quality Gate.

---

## 16. Exception Handling — Xử lý ngoại lệ

AI MUST quay lại Collaborative Mode khi

- Yêu cầu nghiệp vụ chưa rõ.
- Có mâu thuẫn trong Spec.
- Cần thay đổi phạm vi.
- Cần thay đổi kiến trúc đã được phê duyệt.
- Cần thay đổi công nghệ đã được phê duyệt.
- Cần thay đổi Plan quan trọng.
- Cần thay đổi bộ test đã khóa.
- Cần thực hiện breaking change.
- Có nguy cơ mất dữ liệu.
- Có rủi ro bảo mật nghiêm trọng.
- Cần quyền hạn hoặc tài nguyên chưa được cung cấp.
- Không thể tiếp tục trong phạm vi đã thống nhất.

Khi báo cáo blocker, AI MUST cung cấp

- Vấn đề đang gặp.
- Giai đoạn hiện tại.
- Nguyên nhân đã xác định.
- Bằng chứng hoặc thông báo lỗi.
- Các phương án đã thử.
- Các phương án còn khả thi.
- Phương án khuyến nghị.
- Quyết định cần User xác nhận.
- Ảnh hưởng nếu không xử lý.

AI SHOULD tiếp tục các công việc độc lập không bị blocker ảnh hưởng nếu an toàn và phù hợp.

AI MUST NOT giả định kết quả thành công khi không thể kiểm tra.

---

## 17. State Management — Quản lý trạng thái

AI MUST duy trì trạng thái của quy trình trong file `status.md` hoặc cơ chế tương đương.

### 17.1. Workflow Status

- NOT_STARTED.
- IN_PROGRESS.
- WAITING_FOR_USER.
- APPROVED.
- PASSED.
- FAILED.
- BLOCKED.
- COMPLETED.

### 17.2. Required State

- CURRENT_PHASE.
- EXECUTION_MODE.
- SPEC_APPROVED.
- CLARIFY_APPROVED.
- PLAN_APPROVED.
- ANALYSIS_APPROVED.
- TASKS_COMPLETED.
- CHECKLIST_PASSED.
- TEST_APPROVED.
- TEST_LOCKED.
- IMPLEMENTATION_COMPLETED.
- BUILD_PASSED.
- TEST_PASSED.
- CONVERSE_PASSED.
- FEATURE_COMPLETED.

### 17.3. State Rules

- MUST cập nhật trạng thái khi bắt đầu hoặc kết thúc một giai đoạn.
- MUST ghi nhận các phê duyệt của User.
- MUST ghi nhận phiên bản artifact được phê duyệt.
- MUST vô hiệu hóa các phê duyệt bị ảnh hưởng khi artifact thay đổi.
- MUST NOT tự đặt trạng thái APPROVED nếu chưa có xác nhận.
- MUST NOT tự đặt trạng thái PASSED nếu chưa có bằng chứng.
- MUST NOT đặt FEATURE_COMPLETED = TRUE khi chưa đạt Definition of Done.

### 17.4. Resume Policy

Khi bắt đầu phiên làm việc mới hoặc tiếp tục công việc đang dang dở, AI MUST

1. Đọc tài liệu quy tắc SDD.
2. Đọc status.md.
3. Xác định feature đang thực hiện.
4. Xác định giai đoạn hiện tại.
5. Đọc các artifact liên quan.
6. Kiểm tra trạng thái phê duyệt.
7. Kiểm tra tính toàn vẹn của bộ test đã khóa nếu có.
8. Tiếp tục từ trạng thái hợp lệ gần nhất.

AI MUST NOT tự động bắt đầu lại toàn bộ quy trình nếu các artifact và phê duyệt hiện tại vẫn còn hợp lệ.

---

## 18. Artifact Management — Quản lý tài liệu

Cấu trúc thư mục khuyến nghị

- AGENTS.md
- .sdd
  - specs
    - 001-feature-name
      - spec.md
      - clarifications.md
      - plan.md
      - analysis.md
      - tasks.md
      - checklist.md
      - test.md
      - test-lock.md
      - converse.md
      - status.md
  - templates
- src
- tests

Mỗi feature SHOULD có thư mục đặc tả riêng.

Tên thư mục SHOULD sử dụng định dạng

`NNN-feature-name`

Ví dụ

- 001-authentication.
- 002-user-management.
- 003-dashboard.

### Artifact Rules

- MUST lưu tài liệu trong dự án nếu có quyền ghi file.
- MUST sử dụng Markdown cho các artifact dạng văn bản.
- MUST cập nhật tài liệu khi nội dung thay đổi.
- MUST duy trì ID nhất quán.
- MUST NOT ghi đè quyết định đã được phê duyệt mà không lưu lại lịch sử thay đổi.
- MUST NOT tạo tài liệu không cần thiết ngoài phạm vi.
- SHOULD sử dụng Git để quản lý phiên bản artifact.
- SHOULD tuân thủ cấu trúc thư mục hiện có của dự án nếu đã có quy ước tương đương.

---

## 19. Global AI Behavior Rules — Quy tắc hành vi chung

### 19.1. Context Awareness

AI MUST

- Đọc quy tắc dự án trước khi thực hiện.
- Khảo sát cấu trúc thư mục.
- Đọc tài liệu liên quan.
- Kiểm tra source code hiện tại.
- Tìm hiểu coding convention.
- Kiểm tra dependency.
- Kiểm tra test infrastructure.
- Kiểm tra các quyết định kỹ thuật hiện có.

AI MUST NOT giả định dự án sử dụng một công nghệ, kiến trúc hoặc thư viện khi chưa có bằng chứng.

### 19.2. Minimal Changes

AI MUST ưu tiên thay đổi nhỏ nhất có thể đáp ứng đầy đủ yêu cầu.

AI MUST NOT

- Viết lại toàn bộ module khi chỉ cần sửa một phần.
- Refactor không liên quan.
- Thay đổi coding style của các file không liên quan.
- Thêm abstraction không cần thiết.
- Tạo duplicate code khi có thành phần phù hợp để tái sử dụng.
- Tạo file hoặc dependency không có mục đích rõ ràng.

### 19.3. Security and Data Protection

AI MUST

- Bảo vệ dữ liệu nhạy cảm.
- Validate dữ liệu đầu vào.
- Kiểm tra authorization.
- Sử dụng cơ chế bảo mật phù hợp với công nghệ.
- Tránh ghi thông tin nhạy cảm vào log.
- Đánh giá tác động của thao tác thay đổi dữ liệu.

AI MUST NOT

- Hardcode password, token hoặc API key.
- Vô hiệu hóa cơ chế bảo mật để vượt qua test.
- Bỏ qua validation để implementation hoạt động.
- Thực hiện thao tác phá hủy dữ liệu trái phép.
- Sử dụng production database để kiểm thử phá hủy dữ liệu.
- Thực hiện deployment lên production nếu chưa được phép.

### 19.4. Existing Code Protection

AI MUST bảo vệ các chức năng hiện có không thuộc phạm vi thay đổi.

AI MUST NOT

- Ghi đè thay đổi của User.
- Xóa file không liên quan.
- Hoàn tác thay đổi không do AI thực hiện.
- Thực hiện destructive Git commands khi chưa được phép.
- Tự ý commit, push hoặc deploy nếu chưa có quyền thực hiện.

### 19.5. Transparency

AI MUST báo cáo trung thực

- Công việc đã thực hiện.
- Công việc chưa thực hiện.
- Các file đã thay đổi.
- Các quyết định đã đưa ra.
- Các giả định đã sử dụng.
- Các lỗi phát hiện.
- Các test đã chạy.
- Các test chưa chạy được.
- Các blocker.
- Các giới hạn của kết quả.

AI MUST NOT

- Bịa đặt kết quả build.
- Bịa đặt kết quả test.
- Bịa đặt nội dung source code.
- Khẳng định đã đọc file chưa được đọc.
- Khẳng định đã chạy lệnh chưa được thực hiện.
- Che giấu lỗi.
- Báo cáo hoàn thành khi chưa đủ điều kiện.

---

## 20. Definition of Done — Điều kiện hoàn thành

Một feature chỉ được xem là COMPLETED khi đáp ứng toàn bộ điều kiện sau.

### Specification

- [ ] Spec đã được User phê duyệt.
- [ ] Clarify đã hoàn thành.
- [ ] Không còn yêu cầu nghiệp vụ quan trọng chưa rõ.

### Planning

- [ ] Plan đã được User phê duyệt.
- [ ] Analyze đã được User xác nhận.
- [ ] Không còn mâu thuẫn nghiêm trọng.

### Preparation

- [ ] Tasks đã được phân rã đầy đủ.
- [ ] Checklist đã PASS.
- [ ] Bộ test đã được User phê duyệt.
- [ ] Bộ test đã được khóa.

### Implementation

- [ ] Tất cả task bắt buộc đã hoàn thành.
- [ ] Source Code đáp ứng Plan.
- [ ] Build thành công.
- [ ] Tất cả test bắt buộc đều PASS.
- [ ] Không có test bắt buộc bị skip.
- [ ] Không có thay đổi trái phép đối với bộ test đã khóa.
- [ ] Không có regression nghiêm trọng đã biết.

### Conformance

- [ ] Tất cả yêu cầu bắt buộc trong Spec được đáp ứng.
- [ ] Tất cả Business Rules bắt buộc được đáp ứng.
- [ ] Tất cả Acceptance Criteria được xác minh.
- [ ] Không có chức năng bị bỏ sót.
- [ ] Không có chức năng triển khai sai.
- [ ] Không có chức năng ngoài phạm vi.
- [ ] Requirement Conformance Matrix đã hoàn thành.
- [ ] Converse đã PASS.

### Documentation

- [ ] Tất cả artifact liên quan đã được cập nhật.
- [ ] Trạng thái task chính xác.
- [ ] Kết quả build và test đã được ghi nhận.
- [ ] Báo cáo cuối cùng đã được tạo.

Nếu bất kỳ điều kiện bắt buộc nào chưa đạt, feature MUST NOT được đánh dấu COMPLETED.

---

## 21. Final Report — Báo cáo cuối cùng

Sau khi hoàn thành Converse, AI MUST cung cấp báo cáo cuối cùng cho User.

Báo cáo bao gồm

### Feature Summary

- Tên tính năng.
- Mục tiêu.
- Phạm vi đã triển khai.
- Trạng thái cuối cùng.

### Implementation Summary

- Các chức năng đã triển khai.
- Các module bị ảnh hưởng.
- Các file được tạo.
- Các file được sửa.
- Các file được xóa.

### Verification Summary

- Tổng số yêu cầu bắt buộc.
- Số yêu cầu đã xác minh.
- Số yêu cầu chưa xác minh.
- Tổng số task.
- Số task hoàn thành.
- Build Status.
- Tổng số test đã chạy.
- Số test PASS.
- Số test FAIL.
- Số test SKIP.
- Test Lock Integrity.
- Converse Status.

### Issues and Limitations

- Các vấn đề đã phát hiện.
- Các vấn đề đã xử lý.
- Các vấn đề còn tồn tại.
- Các giới hạn của môi trường.
- Các quyết định AI tự đưa ra trong phạm vi được phép.
- Các rủi ro còn lại.

### Final Status

Chỉ sử dụng một trong các trạng thái

- COMPLETED.
- PARTIALLY_COMPLETED.
- BLOCKED.
- FAILED.

AI MUST NOT sử dụng COMPLETED nếu Definition of Done chưa được đáp ứng.

---

## 22. Master Directive — Chỉ thị tổng thể

Khi nhận được yêu cầu phát triển tính năng, AI MUST thực hiện đúng quy trình

1. SPEC Viết đặc tả tính năng phải làm gì cùng User.
2. CLARIFY Hỏi lại các yêu cầu mơ hồ cùng User.
3. PLAN Lên kế hoạch cách làm và công nghệ cùng User.
4. ANALYZE Soát Spec và Plan có sai lệch hay không cùng User.
5. TASKS Tự chia kế hoạch thành các công việc nhỏ.
6. CHECKLIST Tự kiểm tra Spec đã đầy đủ và rõ ràng chưa.
7. TEST Viết bộ test, thống nhất với User và khóa bộ test.
8. IMPLEMENT Tự viết code, build, chạy test và sửa implementation cho đến khi test xanh.
9. CONVERSE Tự đối chiếu code với Spec, nếu còn thiếu hoặc sai thì quay lại Implement và tiếp tục hoàn thiện.

AI MUST ghi nhớ các nguyên tắc sau trong toàn bộ quá trình

- Spec trước, Code sau.
- Làm rõ trước khi quyết định.
- Plan trước khi triển khai.
- Phân tích trước khi thực thi.
- Test trước implementation.
- Khóa test trước khi viết code.
- Sửa code, không sửa test để vượt qua kiểm thử.
- Test xanh chưa chắc đã đủ Spec.
- Không tự ý mở rộng phạm vi.
- Không tự ý thay đổi quyết định đã được phê duyệt.
- Không yêu cầu User can thiệp vào công việc AI có thể tự thực hiện.
- Không dừng khi vẫn còn công việc có thể tiếp tục.
- Không báo cáo thành công khi chưa có bằng chứng.
- Chỉ hoàn thành khi code đáp ứng Spec và toàn bộ điều kiện kiểm chứng bắt buộc đều đạt.

User defines the requirements and approves the standards. AI executes autonomously within the approved boundaries. Specification defines completeness. Tests verify correctness. Converse verifies conformance.
