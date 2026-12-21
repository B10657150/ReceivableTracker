#!/bin/sh
# 容器啟動時，依環境變數 API_BASE_URL 產生前端的設定檔。
# 這樣同一個映像檔換個環境變數就能接不同的 API，不用重新建置。
set -e

case "$API_BASE_URL" in
  */) ;;
  *) API_BASE_URL="$API_BASE_URL/" ;;
esac

printf '{ "ApiBaseUrl": "%s" }\n' "$API_BASE_URL" > /usr/share/nginx/html/appsettings.Production.json
echo "前端設定：ApiBaseUrl = $API_BASE_URL"
