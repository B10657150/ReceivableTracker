# ───────── 前端 Blazor WebAssembly ─────────
# 編譯成靜態檔案後，用 nginx 提供網頁。
# 在 src/ReceivableTracker.Web 資料夾裡建置：docker build -t receivable-web .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ReceivableTracker.Web.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM nginx:alpine

# nginx 會把 templates 裡的 ${PORT} 換成環境變數（Render／Railway 會給 PORT）
ENV PORT=80
# 後端 API 的網址，部署時用環境變數改成真正的網址
ENV API_BASE_URL=http://localhost:8080/

COPY docker/default.conf.template /etc/nginx/templates/default.conf.template
COPY docker/40-api-config.sh /docker-entrypoint.d/40-api-config.sh
RUN chmod +x /docker-entrypoint.d/40-api-config.sh

COPY --from=build /app/wwwroot /usr/share/nginx/html

EXPOSE 80
