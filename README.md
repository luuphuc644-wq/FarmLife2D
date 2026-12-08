# FarmLife2D

Game nông trại 2D pixel art làm bằng Unity.

## Chạy trên máy khác (Windows)

Nếu máy nhận chỉ cần chơi game và không cài Unity:

1. Trên máy phát triển, mở project bằng Unity `6000.3.30f1`.
2. Mở scene `Assets/Scenes/FarmScene.unity`.
3. Vào **File > Build Profiles**, chọn **Windows** trong nhóm **Windows, Mac, Linux**. Nếu Unity yêu cầu, nhấn **Switch Platform**.
4. Trong **Scene List**, đảm bảo `FarmScene` có trong danh sách. Dùng **Add Open Scenes** nếu chưa có.
5. Nhấn **Build** và chọn một thư mục đầu ra mới.
6. Nén và gửi **toàn bộ thư mục build** sang máy kia. Trên máy Windows, giải nén rồi chạy file `.exe`; không gửi riêng file `.exe`.

Máy nhận không cần cài Unity. Tiến trình lưu nằm trên từng máy riêng, nên bản build không tự mang theo tệp lưu của máy phát triển.

## Chạy trên trình duyệt web

1. Trong Unity Hub, cài module **WebGL Build Support** cho Unity `6000.3.30f1` (nếu chưa có).
2. Mở `Assets/Scenes/FarmScene.unity`, vào **File > Build Profiles**, chọn **Web** rồi **Switch Platform**.
3. Trong **Scene List**, đảm bảo `FarmScene` có trong danh sách; dùng **Add Open Scenes** nếu chưa có.
4. Chọn **Build and Run** để thử trên máy phát triển, hoặc **Build** để tạo bản web.
5. Để đưa lên mạng, nén nội dung build và tải lên dịch vụ host web hỗ trợ game HTML5, ví dụ trang HTML5 của itch.io. Giữ nguyên `index.html` cùng các thư mục build đi kèm.

Không mở `index.html` bằng cách nhấp đúp (`file://`); WebGL cần được phục vụ qua địa chỉ `http://` hoặc `https://`. Nếu host không hỗ trợ header giải nén file Brotli/Gzip của Unity, đặt **Compression Format** thành **Disabled** trong Web Publishing Settings rồi build lại. Tệp lưu WebGL thuộc trình duyệt/máy đang chơi và không tự đồng bộ giữa người dùng.

## Mở project trên máy khác

Nếu cần sửa game trong Unity, clone/copy toàn bộ project, cài Unity `6000.3.30f1` bằng Unity Hub rồi mở thư mục project. Không cần chép các thư mục sinh tự động như `Library`, `Temp`, `Obj` hoặc `Logs`; Unity sẽ tạo lại chúng.
