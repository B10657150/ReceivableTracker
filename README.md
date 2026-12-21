# 報價、請款與收款追蹤系統（ReceivableTracker）

> 從報價、請款到收款一條龍：報價單一鍵轉請款單，隨時知道「還有多少錢沒收、誰逾期了、這個月收了多少」。

![儀表板](docs/screenshots/01-dashboard.png)

👉 Demo 影片：【影片連結】

---

## 這個系統解決什麼問題

很多小公司（水電行、裝修工程、設計工作室）的流程是這樣的：先用 Word 改上一份報價單，客戶同意後再用 Excel 重打一次請款單，客戶分期付款或拖款，老闆用腦袋記「誰付了多少」。時間一久就會出現：

- **同樣的資料打兩次**：報價單和請款單分開做，品項、金額容易打錯
- **忘記催款**：不知道哪些單已經過了付款期限
- **對不起來**：客戶分三次付款，到底還差多少？
- **月底對帳很痛苦**：客戶要對帳單，要一筆一筆翻出來整理

這個系統把整個流程放在一起：

| 功能 | 說明 |
|---|---|
| **報價單** | 品項、數量、單位、單價自動計算；有效期限到了自動標示過期；送出 → 客戶接受／拒絕 |
| **報價一鍵轉請款** | 客戶接受後，品項與金額直接帶成請款單，不用重打 |
| **PDF 報價單／請款單** | 統一的正式版型（公司資料、客戶資料、品項、稅金、合作備註、簽章欄），可直接寄給客戶 |
| **應收儀表板** | 一打開就看到未收總額、逾期金額、7 天內到期、本月已收款 |
| **請款單管理** | 品項、數量、單價自動算小計與 5% 營業稅；草稿 → 開立 → 作廢的流程控管 |
| **分次收款** | 一張請款單可以分多次收款，自動判斷「未收款／部分收款／已收清」 |
| **逾期提醒** | 超過到期日自動標紅，顯示逾期幾天 |
| **帳齡分析** | 未收款依逾期天數分成 5 個區間，依客戶列出，一眼看出錢卡在誰那裡 |
| **客戶月結對帳表** | 選客戶和月份，列出期初、每筆請款與收款、累計餘額、期末，可直接列印 |

## 畫面

| 請款單列表（只看逾期） | 新增請款單 |
|---|---|
| ![請款單列表](docs/screenshots/02-invoices-overdue.png) | ![新增請款單](docs/screenshots/03-invoice-create.png) |

| 請款單明細與收款 | 帳齡分析 |
|---|---|
| ![請款單明細](docs/screenshots/04-invoice-detail.png) | ![帳齡分析](docs/screenshots/05-aging.png) |

| 客戶月結對帳表 | 報價單明細 |
|---|---|
| ![客戶對帳表](docs/screenshots/06-statement.png) | ![報價單明細](docs/screenshots/07-quote-detail.png) |

| PDF 報價單 | PDF 請款單 |
|---|---|
| ![PDF 報價單](docs/screenshots/08-quote-pdf.png) | ![PDF 請款單](docs/screenshots/09-invoice-pdf.png) |

> 畫面上的資料是內建產生器建立的示範資料（一間水電行過去 6 個月的請款與收款），不是真實客戶資料。

---

## 技術說明（給開發者）

### 使用技術

| 層 | 技術 |
|---|---|
| 前端 | Blazor WebAssembly（.NET 10）、Bootstrap 5 |
| 後端 | ASP.NET Core Web API（.NET 10） |
| 資料庫 | PostgreSQL、Entity Framework Core（Code First / Migrations） |
| PDF | QuestPDF（Noto Sans TC 中文字型） |
| 測試 | xUnit（單元測試）、Postman Collection（API 整合測試） |

### 架構

```
Blazor WebAssembly（瀏覽器）
        │  HTTP / JSON（CORS）
        ▼
ASP.NET Core Web API
  Controller   接收請求、回傳結果
     │
  Service      商業規則：狀態流程、收款檢查、報價轉請款、報表參數驗證
     │   ├── Calculator（純函式）：金額、稅額、收款狀態、逾期、帳齡、對帳表
     │   └── Documents：DocumentModelFactory（組版面資料）→ BusinessDocument（QuestPDF 排版）
     │
  Repository   資料存取（EF Core）
     │
  PostgreSQL
```

### 幾個設計決定

- **收款狀態不存資料庫，即時計算**
  資料庫只存請款單的「草稿／已開立／作廢」。「未收款、部分收款、已收清、逾期」都由收款紀錄和到期日即時算出來，新增或刪除收款時不會有「忘記更新狀態」的資料不一致問題。

- **計算邏輯寫成純函式**
  `InvoiceCalculator`、`InvoicePaymentCalculator`、`ReceivableReportCalculator` 不碰資料庫，只吃資料、回傳結果，所以金額四捨五入、逾期邊界（到期日當天不算逾期）、帳齡分組都能用單元測試完整驗證。

- **報價單和請款單共用同一套規則與版型**
  兩者的金額都由同一個 `InvoiceCalculator` 計算，轉換時保證金額一致；PDF 也共用同一份 `BusinessDocument` 版型，差別（標題、欄位名稱、備註、簽章欄）全部由 `DocumentModelFactory` 產生的資料決定。公司資料與備註寫在 `appsettings.json`，換客戶使用只要改設定檔。

- **報價轉請款走既有的請款單流程**
  轉換時呼叫 `InvoiceService` 建立請款單草稿，單號、到期日、金額規則都和手動建立一模一樣，不會有兩套邏輯；同一張報價單不能重複轉換。

- **用 `TimeProvider` 取得「今天」**
  逾期和帳齡都跟日期有關。透過注入 `TimeProvider`，測試時可以把日期固定住，結果不會因為哪天執行而改變。

- **帳齡可以回看過去任一天**
  `?asOf=2026-11-30` 會排除那天之後才開立的請款單、之後才收到的款項，算出「當時」真正的帳齡，而不是用今天的資料硬套。

- **單一管理者登入（JWT）**
  所有 API 預設都要登入，密碼只存 PBKDF2 雜湊，登入 API 有限流防止暴力破解。正式環境沒設定密碼或金鑰會直接拒絕啟動，避免用預設密碼上線。

- **部署到哪都算台北時間**
  雲端主機通常是 UTC，台灣早上 8 點前會被當成前一天。注入固定台北時區的 `ZonedTimeProvider`，逾期天數、本月收款不會因為主機位置而差一天。

- **統一錯誤處理**
  Service 丟出 `NotFoundException`（404）或 `BusinessRuleException`（400），由 Middleware 統一轉成 `ProblemDetails`。前端直接顯示後端的中文錯誤訊息，例如「收款金額 20,000 元超過未收金額 16,250 元」。

### 測試

- **單元測試 161 個**：金額計算、狀態流程、收款規則、逾期判斷、帳齡分組、對帳表期初期末、報價單過期與轉換、PDF 版面資料、登入與密碼驗證、台北時區、雲端連線設定等，使用假 Repository 與固定日期，不需要資料庫
- **Postman 整合測試 45 個請求**：透過真實 API 與 PostgreSQL 跑完「登入 → 建立客戶 → 報價 → 轉請款 → 分次收款 → 報表 → PDF」的完整流程，每個請求都有自動檢查

```bash
dotnet test
```

Postman Collection 在 `postman/ReceivableTracker.postman_collection.json`。

### 主要 API

| 方法 | 路徑 | 說明 |
|---|---|---|
| GET / POST / PUT / DELETE | `/api/customers` | 客戶 |
| GET / POST / PUT / DELETE | `/api/quotes` | 報價單 |
| POST | `/api/quotes/{id}/send`、`/accept`、`/reject` | 送出、客戶接受、客戶拒絕 |
| POST | `/api/quotes/{id}/convert` | 轉成請款單 |
| GET | `/api/quotes/{id}/pdf`、`/api/invoices/{id}/pdf` | PDF 報價單／請款單 |
| GET | `/api/invoices?status=&paymentStatus=&overdue=&customerId=` | 查詢請款單 |
| POST | `/api/invoices` | 建立請款單（草稿） |
| POST | `/api/invoices/{id}/issue`、`/void` | 開立、作廢 |
| POST | `/api/invoices/{id}/payments` | 新增收款 |
| DELETE | `/api/payments/{id}` | 刪除收款紀錄 |
| GET | `/api/receivables/summary` | 應收總覽 |
| GET | `/api/receivables/upcoming?days=7` | 即將到期 |
| GET | `/api/receivables/aging?asOf=` | 帳齡分析 |
| GET | `/api/customers/{id}/statement?year=&month=` | 客戶月結對帳表 |

開發模式下可在 `http://localhost:5080/swagger` 查看完整 API 文件。

### 本機執行

需要：.NET 10 SDK、PostgreSQL

```bash
# 1. 設定資料庫連線：建立 src/ReceivableTracker.Api/appsettings.Development.json
#    { "ConnectionStrings": { "Default": "Host=localhost;Port=5432;Database=receivable_tracker;Username=postgres;Password=你的密碼" } }

# 2. 建立資料表
cd src/ReceivableTracker.Api
dotnet ef database update

# 3. 產生示範資料（會清空現有資料）
dotnet run -- --seed --reset

# 4. 啟動 API（http://localhost:5080）
dotnet run

# 5. 另開一個終端機，啟動前端（http://localhost:5090）
cd ../ReceivableTracker.Web
dotnet run
```

開發模式的預設帳號是 `admin`、密碼 `admin123`。

也可以用 Docker 一次跑起資料庫、API、前端：`docker compose up --build`，打開 `http://localhost:8081`。

部署到 Render 或 Railway 的步驟請看 [docs/DEPLOY.md](docs/DEPLOY.md)。

### 專案結構

```
ReceivableTracker/
├── src/
│   ├── ReceivableTracker.Api/       後端 API
│   │   ├── Controllers/
│   │   ├── Services/                商業規則與計算
│   │   ├── Repositories/
│   │   ├── Entities/
│   │   ├── DTOs/
│   │   ├── Documents/               PDF 版型（QuestPDF）
│   │   ├── Fonts/                   Noto Sans TC 字型
│   │   ├── Data/                    DbContext、示範資料產生器
│   │   └── Middleware/              統一錯誤處理
│   └── ReceivableTracker.Web/       Blazor WebAssembly 前端
│       ├── Pages/
│       ├── Components/
│       └── Services/ApiClient.cs    所有 API 呼叫集中在這裡
├── tests/ReceivableTracker.Tests/   xUnit 單元測試
└── postman/                         Postman 整合測試
```

### 未來規劃

- PDF 加上公司 Logo 圖片
- 直接從系統寄送報價單／請款單 Email
- 到期前自動寄送 Email／LINE 提醒
- 多使用者帳號與權限（老闆／會計）

---

## 聯絡我

如果你的公司也有類似的請款、對帳或 Excel 手工作業想自動化，歡迎聯絡：【Email／接案平台連結】
