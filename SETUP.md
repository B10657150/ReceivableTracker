# 第 1 步：建立與執行

## 1. 建立方案檔並加入專案

在 `ReceivableTracker` 資料夾裡執行：

```bash
dotnet new sln -n ReceivableTracker
dotnet sln add src/ReceivableTracker.Api/ReceivableTracker.Api.csproj
dotnet sln add tests/ReceivableTracker.Tests/ReceivableTracker.Tests.csproj
```

## 1.5 執行單元測試（不需要資料庫）

```bash
dotnet test
```

應該看到全部測試通過。測試用假的 Repository 和固定日期，不連資料庫，幾秒內就跑完。

## 2. 設定資料庫連線

建立 `src/ReceivableTracker.Api/appsettings.Development.json`（已加入 .gitignore，密碼不會上傳到 GitHub）：

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=receivable_tracker;Username=postgres;Password=你的密碼"
  }
}
```

## 3. 建立資料表

```bash
# 沒裝過 ef 工具的話先裝
dotnet tool install --global dotnet-ef

cd src/ReceivableTracker.Api
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## 4. 啟動

```bash
dotnet run
```

打開終端機顯示的網址，後面加上 `/swagger` 就能測試 API。

## 5. 測試流程（照順序在 Swagger 裡操作）

1. `POST /api/customers` 建立客戶

```json
{
  "name": "大安水電行",
  "contactName": "王先生",
  "phone": "02-2700-1234",
  "taxId": "12345678",
  "paymentTermsDays": 30
}
```

2. `POST /api/invoices` 建立請款單草稿

```json
{
  "customerId": 1,
  "issueDate": "2026-12-21",
  "includeTax": true,
  "note": "信義路住宅浴室翻修",
  "items": [
    { "description": "浴室管線更新", "quantity": 1, "unitPrice": 18000 },
    { "description": "面盆龍頭（含安裝）", "quantity": 2, "unitPrice": 3500 }
  ]
}
```

應該得到：小計 25000、稅額 1250、總額 26250、到期日 2027-01-20、單號 INV-202612-0001。

3. `POST /api/invoices/1/issue` 開立
4. 再試一次 `PUT /api/invoices/1` → 應該得到 400「只有草稿可以修改」
5. `POST /api/invoices/1/void` 作廢
6. `DELETE /api/customers/1` → 應該得到 400「此客戶已有請款單，無法刪除」
