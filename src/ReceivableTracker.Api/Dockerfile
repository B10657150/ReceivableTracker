# ───────── 後端 API ─────────
# 在 src/ReceivableTracker.Api 資料夾裡建置：docker build -t receivable-api .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先只複製 csproj 還原套件，程式碼沒改時可以沿用快取
COPY ReceivableTracker.Api.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_ENVIRONMENT=Production
# 沒有 PORT 環境變數時聽 8080（.NET 容器預設值）
EXPOSE 8080

ENTRYPOINT ["dotnet", "ReceivableTracker.Api.dll"]
