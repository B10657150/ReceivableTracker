# 部署指南（Render／Railway）

整套系統分成三個部分，雲端上也是三個服務：

| 服務 | 內容 | 資料夾 |
|---|---|---|
| 資料庫 | PostgreSQL（平台內建） | — |
| 後端 API | ASP.NET Core（Docker） | `src/ReceivableTracker.Api` |
| 前端網頁 | Blazor WebAssembly + nginx（Docker） | `src/ReceivableTracker.Web` |

> 免費方案的限制（休眠、資料庫保存期限、每月額度）兩個平台都常調整，部署前請先看官網最新的方案說明。

---

## 一、部署前在自己電腦上準備

### 1. 產生管理者密碼雜湊

```bash
cd src/ReceivableTracker.Api
dotnet run -- --hash-password 你要用的密碼
```

把印出來的一長串字（`AQAAAA...`）記下來，等一下設成 `Auth__PasswordHash`。
**不要把密碼本身寫進任何設定檔或 GitHub。**

### 2. 產生 JWT 金鑰（至少 32 個字元的亂數）

```bash
openssl rand -base64 48
```

### 3.（建議）先用 Docker 在本機跑一次

```bash
docker compose up --build
```

打開 `http://localhost:8081`，用 `admin` / `admin123` 登入。這一步成功，雲端部署大概就不會有問題。

### 4. 推到 GitHub

兩個平台都是從 GitHub 拉程式碼來建置。確認 `.gitignore` 有排除 `appsettings.Development.json`（裡面有本機資料庫密碼）。

---

## 二、Render

### 1. 建立資料庫

New → **PostgreSQL** → 建立後，複製 **Internal Database URL**（`postgres://...` 開頭）。

### 2. 建立後端 API

New → **Web Service** → 選你的 GitHub repo：

- Language／Runtime：**Docker**
- Root Directory：`src/ReceivableTracker.Api`
- Health Check Path：`/health`

環境變數（Environment）：

| 名稱 | 值 |
|---|---|
| `DATABASE_URL` | 剛剛複製的 Internal Database URL |
| `Auth__Username` | `admin`（或你想要的帳號） |
| `Auth__PasswordHash` | 第一步產生的雜湊 |
| `Auth__JwtKey` | 第二步產生的亂數 |
| `Database__MigrateOnStartup` | `true` |
| `Database__SeedDemoDataIfEmpty` | `true`（Demo 站才開；正式給客戶用設成 `false`） |
| `Cors__AllowedOrigins__0` | 前端網址，例如 `https://receivable-web.onrender.com`（第 3 步建好後再回來填） |

部署完成後，打開 `https://你的API網址/health`，看到 `{"status":"ok"}` 就成功了。

### 3. 建立前端

New → **Web Service** → 同一個 repo：

- Language／Runtime：**Docker**
- Root Directory：`src/ReceivableTracker.Web`

環境變數：

| 名稱 | 值 |
|---|---|
| `API_BASE_URL` | 後端網址，例如 `https://receivable-api.onrender.com/` |

建好後把前端網址填回後端的 `Cors__AllowedOrigins__0`，後端會自動重新部署。

---

## 三、Railway

### 1. 建立專案與資料庫

New Project → **Deploy PostgreSQL**。

### 2. 加入後端 API

同一個專案 → New → **GitHub Repo** → 選 repo → Settings：

- Root Directory：`src/ReceivableTracker.Api`
- Networking → **Generate Domain**

Variables：

| 名稱 | 值 |
|---|---|
| `DATABASE_URL` | `${{Postgres.DATABASE_URL}}`（Railway 的變數參照，會自動帶入） |
| `Auth__Username` | `admin` |
| `Auth__PasswordHash` | 第一步產生的雜湊 |
| `Auth__JwtKey` | 第二步產生的亂數 |
| `Database__MigrateOnStartup` | `true` |
| `Database__SeedDemoDataIfEmpty` | `true`（Demo 站才開） |
| `Cors__AllowedOrigins__0` | 前端網址（第 3 步建好後再填） |

### 3. 加入前端

再 New → **GitHub Repo** → 同一個 repo → Settings：

- Root Directory：`src/ReceivableTracker.Web`
- Networking → **Generate Domain**

Variables：

| 名稱 | 值 |
|---|---|
| `API_BASE_URL` | 後端網址，例如 `https://receivable-api.up.railway.app/` |

---

## 四、部署後檢查

1. `https://你的API網址/health` → `{"status":"ok"}`
2. 打開前端網址 → 出現登入頁 → 用自己設的帳密登入
3. 儀表板有數字（有開 `Database__SeedDemoDataIfEmpty` 的話會有示範資料）
4. 打開一張報價單 → 預覽 PDF，中文字正常顯示
5. Postman：把集合變數 `baseUrl` 改成雲端 API 網址、`password` 改成你的密碼，跑一次 Run collection

## 常見問題

| 狀況 | 原因與處理 |
|---|---|
| 後端啟動失敗，紀錄寫「尚未設定管理者密碼」 | 沒設 `Auth__PasswordHash`，正式環境不允許用預設密碼 |
| 前端顯示「無法連線到 API」 | `API_BASE_URL` 打錯，或後端還在休眠／啟動中（免費方案第一次開會比較慢） |
| 瀏覽器開發者工具出現 CORS 錯誤 | 後端的 `Cors__AllowedOrigins__0` 要和前端網址**完全一樣**（https、沒有結尾斜線） |
| 登入後一直被登出 | 後端重新部署時 `Auth__JwtKey` 換了，舊 Token 失效，重新登入即可 |
| PDF 中文變方框 | `Fonts` 資料夾沒有被推到 GitHub（確認 `.otf` 檔有 commit） |
| 逾期天數差一天 | 確認沒有另外設定 `App__TimeZone`；預設就是台北時間 |

## 安全性說明

- 密碼只存雜湊（PBKDF2），登入 API 每個 IP 每分鐘最多 5 次
- Token 存在瀏覽器的 localStorage，有效 12 小時（`Auth__TokenHours` 可調）
- PDF 是用新分頁開啟，沒辦法帶 Header，所以**只有 PDF 網址**接受 `?access_token=` 帶 Token；分享 PDF 給客戶請先下載成檔案，不要直接分享網址
