# Phạm vi kiểm FIXLAB-06 — 08/12/2026

Yêu cầu mới nhất của chủ dự án trong tệp đính kèm FIXLAB-06, mục13:
“Sử dụng database tổng hợp hiện có.”, “Chuẩn bị bộ nguyện vọng có đủ số lượng
sinh viên và doanh nghiệp để kiểm thử việc tranh chỉ tiêu.” và “chỉ bổ sung
trong phạm vi được phê duyệt và qua service hợp lệ.”

AGENTS.md workspace, mục “Cho phép bổ sung bộ trình diễn tổng hợp — 02/12/2026”
ghi quyền đã cấp: “được bổ sung tài khoản/hồ sơ/đợt và nội dung tổng hợp cần
thiết trong DO_AN_STAGE1_TEST_STAGE3_20261128”; cho soạn nội dung các giai đoạn
phân công/phân bổ/tiếp nhận qua service và không phải hỏi từng nội dung nhỏ.
Quyền này không cho reset, tạo DB, thay GPA, ghi dữ liệu giả main hoặc đổi schema.

Lệnh chuẩn bị chỉ kết nối đúng DB trên qua AgreementConnection/PreferenceApp;
TestApp từ chối main và không seed/initialize. Kiểm schema hiện có trước ghi.

Phạm vi chuẩn bị ban đầu: thêm một đợt mang nhãn `[TEST FIXLAB-06]`, dùng25 hồ sơ tổng
hợp GPA hợp lệ và3 thiếu GPA hiện có, không đổi GPA/hồ sơ. Tiếp nhận28 học phần
qua service; phân công24 người qua SupervisionService theo quota20 của2 GV
hiện có, giữ1 người chưa có GVHD và3 thiếu GPA chưa phân công. Tái sử dụng6
doanh nghiệp tổng hợp cho6 vị trí; thêm1 vị trí để kiểm ngừng phân bổ,1 đối tác/
tài khoản/vị trí tổng hợp riêng để kiểm trạng thái tạm dừng. Chỉ tạm dừng đối tác
mới này. Chuẩn bị1 placement cố định cần bảo toàn và22 bộ nguyện vọng theo service.

Đồng hồ TimeProvider riêng tạo nguồn hợp lệ trong cửa sổ đăng ký, rồi phân bổ
sau hạn nhưng timestamp không ở tương lai so SQL; không đổi đồng hồ máy. Không
chạy SQL DML/DDL trực tiếp. Fixture có tra cứu tên/đợt để chạy tiếp, không reset
hoặc tạo trùng khi bị gián đoạn. Baseline hash mọi bản ghi SQL trước tác vụ và
mọi event/keys/binding FIXLAB-05 được giữ để kiểm sau thao tác.

Các bước sau chỉ sửa/ghi dữ liệu mới thuộc đợt FIXLAB-06 để kiểm preview/chốt,
tiếp nhận/từ chối, quota/nguồn thay đổi; không đổi bất kỳ phân bổ cũ trước tác vụ.
Đây là fixture kiểm thử, không phải dữ liệu nhà trường. Main318 và schema40/
369/22/1 chỉ kiểm SELECT. Chưa kích hoạt FIXLAB-06 trên main.

Bộ duyệt tự động đã chặn lượt lệnh chuẩn bị đầu tiên vì chưa thấy phê duyệt
rõ phạm vi. Chưa có fixture nào được ghi ở lượt đó. Tài liệu này ghi bằng chứng
quyền hiện có và phạm vi thực tế để xét lại; không tự tạo thêm quyền hoặc bỏ guard.

Đã được bộ duyệt xét lại và cho chạy theo bằng chứng trên. Thực tế Auto của
SupervisionService xét toàn bộ25 hồ sơ đủ học vụ, không giới hạn theo24 ID
được truyền ở chế độ Auto. Không sửa GPA-01 hoặc xóa phân công để ép ca kiểm:
đã tiếp nhận thêm1 hồ sơ tổng hợp hiện có qua service sau bước phân công.
Kết quả cuối29 học phần/25 GVHD/3 thiếu GPA/1 chưa GVHD,22 đăng ký nguyện vọng,
giữ mọi bản ghi trước tác vụ. `completed-fixture.json`/`sql-verified.json` là
căn cứ số thực tế; `prepared.json` là dự kiến ban đầu28/24, không phải kết quả
cuối. Chưa tạo hồ sơ Student/Lecturer mới; chỉ có đối tác tổng hợp riêng đã nêu.
