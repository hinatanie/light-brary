# Hướng dẫn xem Redis cache

## Phần 1: Chạy Redis Insight và xem dữ liệu

### Bước 1: Chạy dự án

Mở terminal tại thư mục gốc của dự án và chạy PostgreSQL, Redis:

```bash
docker compose up -d postgres redis
```

Chạy backend bằng lệnh sau để vừa chạy dự án vừa bật log SQL cho phần kiểm tra bên dưới:

```bash
dotnet run --project back_end/light_brary -- --Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command=Information
```

Giữ terminal backend mở. Nếu backend đã chạy, dừng bằng `Ctrl+C` rồi chạy lại bằng lệnh trên. Lệnh bật log chỉ có tác dụng trong lần chạy đó, không sửa cấu hình dự án.

### Bước 2: Kiểm tra Redis

Mở **terminal khác** tại thư mục gốc dự án và chạy:

```bash
docker compose exec redis redis-cli ping
```

Nếu thấy `PONG` là Redis đang hoạt động. Kết quả này chưa chứng minh API đã sử dụng cache; ta sẽ kiểm tra tiếp ở phần 2.

### Bước 3: Tải Redis Insight nếu chưa có

Chạy lệnh sau để tải Redis Insight về Docker:

```bash
docker pull redis/redisinsight:latest
```

Chỉ cần tải lần đầu. Nếu đã có image, bạn có thể bỏ qua bước này. Sau đó chạy Redis Insight và cấu hình kết nối ở bước 4.

### Bước 4: Chạy Redis Insight và cấu hình sẵn kết nối

**Nếu chưa từng tạo container `redisinsight-lightbrary`**, chạy một lần:

```bash
docker run -d --name redisinsight-lightbrary --network light-brary_default -p 127.0.0.1:5541:5540 -e RI_REDIS_HOST=redis -e RI_REDIS_PORT=6379 -e RI_REDIS_ALIAS=LightBrary redis/redisinsight:latest
```

Lệnh này chạy Redis Insight và tạo sẵn kết nối **LightBrary** đến Redis của dự án. Mạng `light-brary_default` là tên mặc định khi chạy Compose với tên dự án này.

**Nếu đã tạo container rồi**, không chạy lại lệnh trên; chỉ cần khởi động bằng:

```bash
docker start redisinsight-lightbrary
```

Container đã cấu hình sẵn kết nối từ lần tạo trước. Nếu nó đang chạy, bạn có thể mở giao diện luôn.

### Bước 5: Xem giao diện Redis Insight

1. Mở **http://localhost:5541** trên trình duyệt.
2. Chọn kết nối **LightBrary**, sau đó chọn tab **Browser**.
3. Trong giao diện:
   - **Danh sách bên trái:** các key đang được lưu trong Redis. Nếu chưa có key nào, danh sách sẽ trống.
   - **Ô tìm kiếm phía trên:** tìm key theo tên hoặc nhập `LightBrary:books:*` để lọc cache sách.
   - **Refresh** cạnh dòng **Last refresh:** tải lại danh sách key sau khi gọi API.
   - **Khung bên phải:** hiện chi tiết khi bạn bấm vào một key.
4. Với key sách `LightBrary:books:<id>`, bấm vào key để xem:
   - **`data`:** nội dung thông tin sách được lưu tạm.
   - **TTL:** số giây cache còn tồn tại; ban đầu khoảng 600 giây.

Nếu chưa thấy key sách, tiếp tục làm phần 2 để gọi API và tạo cache. Không cần bấm **Load sample data**.

## Phần 2: Gọi API và xem log ở terminal backend

Trong dự án này, API **GET /api/books/{id}** dùng Redis để cache chi tiết sách. API **GET /api/books** chỉ dùng để lấy danh sách sách; API danh sách không dùng cache Redis.

### Lấy ID sách

1. Mở Swagger tại **http://localhost:5218/swagger**.
2. Tìm **GET /api/books** → bấm **Try it out** → **Execute**.
3. Trong **Response body**, sao chép `id` của một cuốn sách.
4. Kiểm tra trong Redis Insight: chọn cuốn sách chưa có key chứa ID đó. Nếu key đã có, chọn cuốn khác hoặc đợi key hết hạn.

### Gọi lần 1: Chưa có cache

1. Trong Swagger, mở **GET /api/books/{id}**.
2. Bấm **Try it out**, dán ID sách vào ô `id`, rồi bấm **Execute**.
3. Kiểm tra API trả mã **200** và thông tin sách.
4. Nhìn terminal đang chạy backend: sẽ thấy log `Microsoft.EntityFrameworkCore.Database.Command` và câu `SELECT` lấy sách từ PostgreSQL.
5. Quay lại Redis Insight, bấm **Refresh**. Key `LightBrary:books:<id>` xuất hiện; bấm vào để xem `data` và TTL.

**Giải thích:** Lần đầu Redis chưa có dữ liệu, backend đọc PostgreSQL rồi lưu kết quả vào Redis.

### Gọi lần 2: Đã có cache

1. Trong Swagger, giữ nguyên ID sách và bấm **Execute** lần nữa khi key vẫn còn TTL.
2. Nhìn terminal backend: request này không tạo thêm câu `SELECT` lấy chi tiết sách đó.
3. Trong Redis Insight, key vẫn còn và TTL tiếp tục giảm.

**Giải thích:** Backend lấy dữ liệu sách đã lưu trong Redis và trả về, không cần truy vấn PostgreSQL cho chi tiết sách đó. Lần hai **thường có thể nhanh hơn** lần đầu vì bỏ qua truy vấn database, nhưng thời gian thực tế còn phụ thuộc máy, mạng và các xử lý khác; không phải lúc nào lần hai cũng nhanh hơn.

Backend hiện không in riêng chữ `cache hit` hoặc `cache miss`. Để dễ đối chiếu, hãy tránh gọi API khác trong lúc thử. Nếu lần đầu không thấy SQL, kiểm tra đã bật log ở bước 1 và key của sách thực sự chưa tồn tại trước khi gọi.
