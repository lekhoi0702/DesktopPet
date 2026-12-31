# Pepe và Hazen cùng chơi trên desktop

Bản đề xuất • SDD bước 01 • Chờ duyệt nội dung diễn xuất

## Mục tiêu và phạm vi

US-01 — Khi nhìn hai bé gặp nhau, người nuôi nhận ra ai khơi chuyện và ai đáp lại, kể cả khi không đọc thoại.
US-02 — Khi chơi với một bé giữa cảnh, người nuôi nhận được phản hồi ngay và thấy bé kia kết thúc tự nhiên.
US-03 — Khi gặp lại, người nuôi thấy hai bé nhớ nhau qua cách chơi thân mật hơn.

Chỉ áp dụng cho một Pepe và một Hazen đã nở. Hazen có biệt danh Trứng, phân biệt với giai đoạn Egg. Giữ nguyên hành vi của mọi cặp khác. Ngoài phạm vi có thay đổi menu, âm thanh, chỉ số quan hệ mới, phần thưởng mới và phát hành LAN.

Hiện trạng theo [FR-009 và BR-008](../001-desktop-pet/spec.md), [DesktopWorldEngine](../../../src/DesktopPet.Core/Services/DesktopWorldEngine.cs) và [Playtime](../../../src/DesktopPet.Core/Services/Playtime.cs) — khi gặp, hai bé thường cùng chào, cùng cười hoặc cùng ngủ. Mỗi bé nhớ bạn gặp gần nhất. Các cảnh bên dưới là đề xuất, kể cả phần tương tác trên cửa sổ.

## Luồng gặp và chọn cảnh

- FR-01 • Đầu vào gồm cặp pet, vị trí, mặt tựa, khoảng trống, hoạt động, tuổi, tính khí, thời điểm, người bạn gần nhất và lần gặp trước. Đầu ra gồm một cảnh chung, hai vai, biểu cảm, đạo cụ nếu có và một lượt gặp hợp lệ.
- BR-01 • Trên sàn, giữ ngưỡng khoảng cách tâm ≤72 px. Cả hai còn sống, khỏe, ở ngoài nhà, rảnh và cùng mặt sàn. Loại trừ đang kéo, rơi, tắm, chồng lên nhau, dùng đồ chơi, ngủ trên giường, đang đi đến cửa sổ hoặc có bóng hay laser của người dùng. Chỉ cảnh 10 được nối vào nhịp hồi phục sau vấp, chỉ cảnh 11 được mời khi đang leo.
- BR-02 • Giữ 30 giây mỗi cặp kể từ khi bắt đầu diễn. Ghi nhận một lần gặp và cộng 3 Vui mỗi bé, tối đa 100, ngay khi cả hai bắt đầu. Ngắt sau đó không cộng lại. Nếu chưa đủ chỗ để bắt đầu, không ghi nhận. Một bé chỉ tham gia một cặp tại một thời điểm.
- FR-02 • Hai bé giảm tốc, tìm mắt nhau, bước về vị trí diễn trong tối đa 0,6 giây. Nếu quá gần thì bé có khoảng trống bước lùi. Không dịch chuyển tức thời. Thời gian trong bảng tính từ lúc vào cảnh. Khi kết thúc, trả tự do tại vị trí đang đứng hoặc ngồi, không kéo về điểm xuất phát.
- FR-03 • Ưu tiên sự kiện đỡ vấp hoặc leo đúng lúc, rồi đến an ủi. Nếu không có sự kiện và một trong hai chưa nhớ bạn thì chọn 01. Với bạn quen, ưu tiên 12 khi buồn ngủ, còn lại luân phiên 02–08 theo điều kiện. Bé sơ sinh hoặc cao tuổi chỉ chọn 01, 03, 08, 09, 12. Nếu không đủ chỗ, chào ngắn tại chỗ. Bỏ qua cảnh vừa diễn nếu còn lựa chọn phù hợp.
- FR-04 • Tinh nghịch ưu tiên 04 hoặc 06, tò mò ưu tiên 07, thân thiện ưu tiên 02 hoặc 08, thích ngủ ưu tiên 12, nhút nhát ưu tiên 01 hoặc 03. Khi sở thích khác nhau, luân phiên bé được ưu tiên. Vai diễn trong bảng vẫn giữ nguyên.
- FR-05 • Lời thoại tùy chọn, mỗi lần chỉ một bong bóng ở phía còn trống trong 2 giây. Ví dụ ở 02 Pepe nói “Thấp nữa hả?”, ở 09 Hazen nói “Tớ ngồi đây nhé.” Giữ im lặng trong nhịp chạm và khi ngủ.

## Chỉ dẫn diễn xuất

Pepe dùng mí mắt, môi, khuỷu tay và gối để lấy đà. Hazen phản ứng bằng tai, lông mày, má, môi kem và bước chân ngắn. Giữ thân xanh rêu tròn bè, đầu liền thân, không kéo dài thân theo cánh tay. Dùng góc chính diện, chéo 3/4 hoặc quay lưng. Bảng ghi theo vai, đổi bên trái phải vẫn phải nhìn và chạm đúng bạn.

NFR-01 • So khớp lòng bàn tay, vai, gót và mặt gờ theo hình vẽ thực. Không căn theo mép ảnh trong suốt. Ở tư thế nắm, ngón phía trước che đúng phần bàn tay phía sau. Đạo cụ chỉ có một bản và chỉ đổi chủ khi hai tay đã cùng chạm. Hai bé không trượt chân khi đứng yên.

NFR-02 • Giữ nhịp ở 30, 60 và 120 FPS với sai lệch tối đa một khung hiển thị cho từng mốc. Đọc được phản ứng ở kích thước nhỏ nhất. Không che mắt bằng hiệu ứng hay bong bóng.

## Kịch bản theo giây

### C01 · Chào hụt hai lần

Lần đầu gặp trên sàn.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,4 | Dừng chân trước, liếc sang phải. | Đi thêm một bước ngắn rồi ngẩng lên. |
| 0,4–0,9 | Giơ tay ngang má, vẫy hai cái. | Đang nhìn chân Pepe, chưa nhận ra. |
| 0,9–1,4 | Hạ tay, cười ngượng, nhìn xuống. | Vừa kịp giơ tay chào lại. |
| 1,4–1,8 | Ngước mắt, giữ tay lưng chừng. | Khựng tay trên cao, tai vểnh. |
| 1,8–2,6 | Vẫy một cái đúng nhịp rồi nhường đường. | Vẫy cùng lúc, đỏ má, bước qua phía trống. |

**Hình cần chuẩn bị** — Bổ sung tay vẫy nửa chừng và mắt liếc ngược của cả hai.

### C02 · Đập tay thấp thôi

Gặp lại trên sàn, hai bàn tay với tới nhau.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,5 | Xòe tay ở ngang mắt mình. | Ngước theo tay, nhướn một bên mày. |
| 0,5–1,0 | Chờ, ngó xuống. | Kiễng chân, với hụt, phồng má. |
| 1,0–1,6 | Chùng gối, hạ tay ngang vai Hazen. | Đặt lại hai chân, lấy đà từ khuỷu tay. |
| 1,6–1,72 | Giữ lòng bàn tay tại điểm chung. | Vỗ vào tay Pepe, tai bật ra sau. |
| 1,72–2,2 | Rụt tay, giả vờ xoa cho đỡ tê. | Ngó bàn tay mình, tròn mắt. |
| 2,2–3,1 | Hết giả đau, làm tim bằng hai tay. | Cười nhẹ rồi đáp lại bằng tim nhỏ. |

**Hình cần chuẩn bị** — Cần bàn tay mở, tư thế hạ gối và tay rụt sau chạm. Nếu lệch tầm với, chuyển sang chào.

### C03 · Thi nhịn cười

Cả hai đang tỉnh, chỉ cần chỗ đứng.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,6 | Khoanh tay, hạ mí, nhìn thẳng bạn. | Bắt chước khoanh tay muộn 0,2 giây. |
| 0,6–1,4 | Nheo mắt, khóe môi vẫn ngang. | Phồng má, hai tai cụp dần. |
| 1,4–1,9 | Đảo mắt theo tai bạn. | Một tai bật lên, vẫn cố nín. |
| 1,9–2,5 | Mép giật hai lần, quay mặt giấu cười. | Nghiêng mắt nhìn trộm, giữ má căng. |
| 2,5–3,1 | Ôm bụng bật cười trước. | Xả hơi, chớp mắt vì bất ngờ. |
| 3,1–4,0 | Lau khóe mắt, lấy lại thăng bằng. | Cười chảy nước mắt rồi thở ra. |

**Hình cần chuẩn bị** — Cần mắt đảo và một bên mép run. Giữ hình nghiêm lâu hơn nhịp cười đầu.

### C04 · Ú òa ngược

Pepe rủ chơi khi Hazen đang nhìn mình.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,5 | Đưa hai tay lên che mắt. | Nhích tới nửa bước. |
| 0,5–1,1 | Hé ngón tay bên gần Hazen. | Phát hiện bạn nhìn lén, cười mím. |
| 1,1–1,6 | Nhắm lại thật chặt. | Rón rén tới, dừng trước mặt bạn. |
| 1,6–1,9 | Mở tay định hù. | Giơ tay làm mặt dữ sớm hơn 0,1 giây. |
| 1,9–2,4 | Giật mình lùi một bước, miệng chữ O. | Đứng im, tai dựng, chờ phản ứng. |
| 2,4–3,4 | Thở phào, cười chịu thua. | Hạ tay rồi ôm bụng cười. |

**Hình cần chuẩn bị** — Cần Pepe che kín rồi hé một mắt, Hazen giơ hai tay cạnh má.

### C05 · Nhảy lệch nhịp

Có khoảng trống phía trên và chỗ đáp tại chỗ.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,6 | Giơ hai ngón đếm rồi khuỵu gối. | Gật theo, vẫn đứng thẳng. |
| 0,6–1,2 | Bật lên, nhìn xuống rồi đáp. | Lúc Pepe lên cao mới co chân. |
| 1,2–1,8 | Đứng ngơ ngác nhìn lên. | Bật thấp đúng lúc Pepe vừa đáp, tai nảy sau chân. |
| 1,8–2,5 | Cười, gõ chân một nhịp rõ. | Cười đáp, nhìn bàn chân Pepe. |
| 2,5–3,2 | Chùng gối 0,2 giây, bật thấp rồi đáp. | Cùng rời sàn, tiếp đất sớm hơn 0,08 giây. |
| 3,2–4,0 | Giữ thăng bằng, giơ ngón cái. | Đợi tai ngừng nảy mới cúi chào. |

**Hình cần chuẩn bị** — Dùng các pha co chân, bay, đáp của jump. Cần thêm ánh mắt nhìn xuống của Pepe khi đang ở đỉnh.

### C06 · Chạm rồi chạy

Có đường trống về phía sau Hazen dài ít nhất ba lần chiều rộng bé lớn.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,5 | Đang nhìn xa, tay thả lỏng. | Liếc bạn, chạm nhẹ tay áo rồi rút ngay. |
| 0,5–1,0 | Nhìn chỗ bị chạm rồi quay sang. | Quay lưng, chạy trước hai bước ngắn. |
| 1,0–2,2 | Đuổi theo, giữ khoảng cách một bước. | Ngoái lại cười, đi chậm dần cho bạn bắt kịp. |
| 2,2–2,6 | Phanh trước khi chạm thân, gõ nhẹ vai bạn. | Dừng chân, tai đổ về trước. |
| 2,6–3,1 | Bước lùi về đường vừa đi. | Quay lại, phồng má giả giận. |
| 3,1–4,6 | Chạy về hai bước, quay lại thở. | Đuổi hai bước rồi cùng dừng, cười xòa. |

**Hình cần chuẩn bị** — Cần đầu ngón tay chạm tay áo và dáng phanh quay đầu. Nếu đường bị chắn, dừng tại chỗ.

### C07 · Bóng lăn qua chân

Sàn phẳng, có chỗ lùi, không có trò bóng của người dùng.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,6 | Đặt bóng dưới mũi chân, nhìn bạn. | Dang hai tay, mở rộng chân đón. |
| 0,6–1,3 | Đẩy nhẹ bóng sát sàn. | Dõi mắt từ chân Pepe về phía mình. |
| 1,3–1,8 | Ngạc nhiên khi bóng lọt qua. | Khép chân trễ, cúi nhìn giữa hai chân. |
| 1,8–2,6 | Chỉ về phía bóng vừa dừng. | Quay lại, bước tới chặn bóng bằng gót. |
| 2,6–3,5 | Lùi chân đón, chặn đúng lúc bóng đến. | Gạt bóng trở lại, giữ chân trên không một nhịp. |
| 3,5–4,3 | Nhấc bóng cất sau lưng, cười. | Vỗ tay hai lần, thả tay xuống. |

**Hình cần chuẩn bị** — Một quả bóng nhỏ riêng. Cần dáng chân chặn và mắt nhìn xuống. Không dùng khung có bóng in sẵn cùng lúc với bóng rời.

### C08 · Chia miếng cuối

Bạn quen ngồi trên sàn.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,7 | Đưa bánh lên gần miệng rồi dừng. | Mắt đi theo miếng bánh, nuốt khan. |
| 0,7–1,4 | Nhìn bạn, bẻ bánh ở giữa. | Xua tay khách sáo nhưng mắt vẫn nhìn bánh. |
| 1,4–2,0 | Chìa nửa lớn hơn, giữ nguyên tay. | Đỡ bằng hai tay, nhận xong mới kéo về. |
| 2,0–2,7 | Giơ nửa còn lại lên như cụng ly. | Chạm cạnh bánh một lần rồi rụt tay. |
| 2,7–3,7 | Cắn một miếng, má nhô một bên. | Cắn chậm hơn, má tròn, mắt híp. |
| 3,7–4,6 | Phủi vụn, mỉm cười. | Nuốt hết rồi làm tim cảm ơn. |

**Hình cần chuẩn bị** — Cần bánh nguyên, hai nửa bánh và tay nhận. Chỉ là đạo cụ, không đổi chỉ số ăn.

### C09 · Ngồi suy có đôi

Pepe vừa buồn, Hazen đang rảnh bên cạnh.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,8 | Ngồi co gối, nhìn xuống chân. | Dừng cười, hạ tai, nhìn bạn. |
| 0,8–1,6 | Liếc sang, vẫn ôm gối. | Ngồi cách một bàn tay, cùng nhìn về trước. |
| 1,6–2,5 | Nhìn chiếc khăn, từ từ thả một tay. | Đưa khăn từ bên cạnh, không che mặt Pepe. |
| 2,5–3,5 | Nhận khăn, chấm một bên mắt. | Buông khăn, dịch sát vai khi Pepe gật. |
| 3,5–4,5 | Thở ra, vai hạ, khóe miệng nhích lên. | Giữ yên, tai thả lỏng. |
| 4,5–5,5 | Gấp khăn cất đi, gật cảm ơn. | Mỉm cười nhỏ, đứng dậy sau bạn. |

**Hình cần chuẩn bị** — Cần Hazen ngồi chìa khăn, Pepe cầm khăn và cả hai ngồi sát vai. Không tự tạo cơn buồn để kích hoạt.

### C10 · Đỡ bạn sau cú vấp

Hazen vừa nằm sấp trên sàn sau cú vấp nhẹ, Pepe ở tầm tay.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,5 | Giật mình, bước tới phía đầu bạn. | Chớp mắt, nằm yên hết nhịp va đất. |
| 0,5–1,1 | Quỳ một gối, xòe tay thấp. | Chống tay gần sàn, ngẩng nhìn. |
| 1,1–1,5 | Giữ tay chờ, bàn chân trụ chắc. | Nắm tay bạn bằng tay còn lại. |
| 1,5–2,3 | Lùi trọng tâm, nâng tay theo bạn. | Thu chân dưới bụng, tự đạp sàn để đứng. |
| 2,3–2,9 | Đợi cả hai chân Hazen chạm đất mới buông. | Lắc tai, phủi bụng, nhìn lại đầu gối. |
| 2,9–3,8 | Thở phào, gật đầu. | Đỏ má, cười ngượng, vẫy cảm ơn. |

**Hình cần chuẩn bị** — Cần Pepe quỳ chìa tay và Hazen chống tay tự đứng. Nếu Hazen đã tự đứng, chỉ hỏi thăm bằng ánh mắt.

### C11 · Kéo nhau qua mép

Pepe đã đứng trên cùng cửa sổ mà Hazen đang leo, còn đủ mặt tựa.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,5 | Nhìn xuống, hạ người sát mép. | Giữ hai tay trên gờ, ngước lên. |
| 0,5–1,1 | Chống khuỷu trong, chìa tay ngoài xuống. | Giữ một tay trên gờ, đưa tay kia lên. |
| 1,1–1,4 | Khép tay nắm, ghì chân sau. | Siết tay, co một gối vào thành. |
| 1,4–2,3 | Lùi dần, kéo theo hướng chéo lên. | Đạp thành, đưa bụng qua gờ, tai cụp vì gắng sức. |
| 2,3–3,1 | Thả khi bụng bạn đã tựa chắc, lùi nhường chỗ. | Tì khuỷu, đưa chân lên, ngồi vững. |
| 3,1–4,4 | Ngồi thòng chân, xoa cánh tay mỏi. | Nhìn tay bạn rồi bóp vai nhẹ một cái. |

**Hình cần chuẩn bị** — Cần Pepe nằm chống khuỷu, tay nắm và Hazen bám một tay. Chỉ bắt đầu khi Hazen đã tới góc trên.

### C12 · Ngáp lây

Bạn quen về đêm hoặc một bé đang buồn ngủ, cả hai trên sàn.

| Giây | Pepe | Hazen |
|---|---|---|
| 0–0,8 | Mắt còn mở, liếc bạn. | Che miệng ngáp, tai rũ. |
| 0,8–1,6 | Cố nín rồi ngáp theo. | Nheo mắt cười, ngồi xuống. |
| 1,6–2,5 | Ngồi cạnh, đầu gật một lần. | Gật theo chậm hơn, dịch sát vai. |
| 2,5–3,2 | Tựa nhẹ vai, nhắm mắt. | Cuộn người, hai tai nằm xuôi. |
| 3,2–8,2 | Ngủ yên, thở chậm. | Ngủ cạnh bạn, nhịp thở lệch nửa nhịp. |
| 8,2–9,4 | Mở một mắt, vươn vai sau khi bạn rời vai. | Nhấc đầu, dụi mắt, đứng dậy trước. |

**Hình cần chuẩn bị** — Dùng rest cho nhịp ngáp và ngủ. Cần dáng tựa vai, giữ nguyên đường bao đầu và tai.

## Ngắt cảnh và ngoại lệ

- FR-06 • Kéo, vuốt, cho ăn, mở trò chơi hoặc đổi trạng thái ưu tiên hơn cảnh đôi. Dừng ràng buộc hai bé ngay, thu đạo cụ và thoại của cảnh. Bé còn lại buông tay, nhìn theo tối đa 0,4 giây nếu có chỗ tựa rồi trở về sinh hoạt. Nếu cả hai đang trên không, từng bé tiếp đất theo chuyển động hiện có. Không nối lại từ giữa cảnh.
- FR-07 • Ở C11, chỉ mời nếu hai bàn tay với tới nhau trên cùng góc cửa sổ và có đủ chỗ cho cả hai trên đỉnh. Dùng tầm tay thay ngưỡng tâm riêng cho cảnh này. Nếu hụt trước khi nắm, Hazen tiếp tục leo bình thường. Nếu mất tay sau khi nắm, Hazen bám lại khi còn trong tầm, nếu không thì rơi. Nếu cửa sổ di chuyển, hai bé theo cùng mép. Nếu thu nhỏ, đóng hoặc mất mặt tựa, bé nào mất điểm đỡ thì rơi. Không để tay treo trên không.
- FR-08 • C10 chỉ bắt đầu khi cú vấp đã chạm sàn, không cắt ngang va chạm. C07 dừng nếu bóng của người dùng xuất hiện. C12 chỉ tự thức theo bảng khi đây là giấc ngắn của cảnh đôi. Ưu tiên yêu cầu ngủ thực sự của từng bé.

## Nghiệm thu đề xuất

| Mã | Điều quan sát được |
|---|---|
| AC-01 | FR-01–03, BR-01–02 • Ở 72 px cặp đủ điều kiện gặp nhau. Ở 73 px trên sàn không bắt đầu. Sau 29,9 giây chưa thưởng lại. Sau 30 giây có thể gặp lại. 99 Vui tăng đến 100. |
| AC-02 | FR-02–05 • Xem đủ C01–12 ở cả hai hướng, tắt thoại vẫn phân biệt người mời, nhịp đáp và kết thúc. C01 vẫy hụt trước khi khớp, C03 Pepe cười trước, C05 lần hai bật cùng lúc. |
| AC-03 | NFR-01–02 • Ở C02 hai tay chạm trong 0,12 giây, sai lệch điểm chạm tối đa 2 px ở cỡ 124 px. C06 không chạy xuyên bạn. C07 không nhân đôi bóng. C08 không mất bánh khi chuyển tay. |
| AC-04 | FR-06–08 • Ngắt trước, trong và sau khi nắm tay ở C10 và C11, đóng cửa sổ giữa C11, kéo một bé khi ngủ ở C12. Không treo, không kẹt vai diễn, không còn đạo cụ, không thưởng lần hai. |
| AC-05 | FR-03–04 • Thử cặp lệch tuổi, hai bên mép màn hình, ba bé đứng gần, hai Pepe cùng gặp một Hazen. Từng bé chỉ có một bạn diễn. Cặp khác giữ hành vi cũ. |

## Các điểm chờ xác nhận

Đề xuất dùng cả 12 cảnh tự phát, bao gồm ngoại lệ leo cửa sổ và đỡ vấp. Các mốc giây, cách ưu tiên theo tính khí và thoại là thông số để duyệt thiết kế. Hình minh họa chỉ tham chiếu biểu cảm đã có. Chưa có bộ hình tiếp xúc mới.
