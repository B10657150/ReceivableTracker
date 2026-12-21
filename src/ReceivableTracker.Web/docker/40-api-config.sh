#!/bin/sh
# 容器啟動時，依環境變數 API_BASE_URL 改寫前端的 appsettings.json。
# 這樣同一個映像檔換個環境變數就能接不同的 API，不用重新建置。
#
# 注意：.NET 10 的 Blazor 在「建置時」就決定要下載哪些設定檔，
# 啟動後才新增的 appsettings.Production.json 不會被讀取，所以直接覆寫 appsettings.json。
set -e

case "$API_BASE_URL" in
  */) ;;
  *) API_BASE_URL="$API_BASE_URL/" ;;
esac

printf '{ "ApiBaseUrl": "%s" }\n' "$API_BASE_URL" > /usr/share/nginx/html/appsettings.json
chmod a+r /usr/share/nginx/html/appsettings.json
echo "前端設定：ApiBaseUrl = $API_BASE_URL"
