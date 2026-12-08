param(
  [Parameter(Mandatory=$true)][string]$Token,
  [string]$Owner = 'PEIDACHUI',
  [string]$Repo = 'baixiaotun-cursor',
  [string]$Tag = 'v2.1.0',
  [string]$Root = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针'
)
$ErrorActionPreference = 'Stop'
$h = @{ Authorization = "token $Token"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'baixiaotun-cursor' }

$exe = Join-Path $Root 'dist\白小豚指针.exe'
$zip = 'C:\Users\钉哥\Desktop\白小豚指针2.1-Windows.zip'
$exeHash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLower()
$zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
$exeMB = [math]::Round((Get-Item -LiteralPath $exe).Length / 1MB, 2)
$zipMB = [math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 2)

$body = @"
蓝色冲锋衣形象整套重做：15 个状态各有独立动作、表情和道具，不再是同一个姿势反复浮沉。

![蓝色 15 状态](https://raw.githubusercontent.com/$Owner/$Repo/main/docs/poster-blue.png)

## 这一版做了什么
- **15 个状态 15 套原画**：举箭头、挠头冒问号、戴耳机敲笔记本、抱文件冒汗、胸前举准星、盘腿看书记笔记、握大铅笔写字、抱禁止牌、上下拉伸、左右扯箭头、斜躺滑箭头、翘腿斜靠、四肢张开、跳起举箭头、拎链条招手
- **64px 重新合成**：原画里细白的准星/箭杆在 64px 会糊掉，所以后台处理中、精确选择、文本选择、垂直调整、四向移动、备用选择这 6 个状态补画矢量符号，角色缩到 40~46px 靠边；其余 9 个状态直接用原画道具，角色放到 52~56px
- **描边收敛**：整帧压 1px 深棕 + 1px 白描边（上一版 2px 太脏），缩到 64px 仍能看清轮廓
- **热点按视觉落点重设**：普通选择落在箭头尖、精确选择在准星中心、手写在笔尖附近，点哪儿就是哪儿
- 12 帧一循环，导出 15 个 ``.ani``（每个约 199 KB）；安装器版本号 2.1.0

## 下载
- ``baixiaotun-cursor-2.1-windows-x64.exe``（$exeMB MB，自包含运行时，Win10/11 64 位双击即用）
  SHA256: ``$exeHash``
- ``baixiaotun-cursor-2.1-windows-x64.zip``（$zipMB MB，exe + 使用说明 + 预览图 + 源码）
  SHA256: ``$zipHash``

## 注意
- 本次只重做了**蓝色冲锋衣**那套；黑橙 TJB 仍是 2.0 的旧素材，两套风格目前不一致
- 想换回旧蓝色素材，覆盖 ``_recon/blue_v2_backup`` 里的 ``.ani`` 即可
"@

$rel = $null
try {
  $rel = Invoke-RestMethod -Method GET -Uri "https://api.github.com/repos/$Owner/$Repo/releases/tags/$Tag" -Headers $h -TimeoutSec 60
  "Release 已存在: $($rel.id)"
} catch {
  $payload = @{ tag_name = $Tag; target_commitish = 'main'; name = '白小豚指针 2.1 · 蓝色形象重做'; body = $body; draft = $false; prerelease = $false } | ConvertTo-Json -Depth 5
  $rel = Invoke-RestMethod -Method POST -Uri "https://api.github.com/repos/$Owner/$Repo/releases" -Headers $h -Body ([Text.Encoding]::UTF8.GetBytes($payload)) -ContentType 'application/json; charset=utf-8' -TimeoutSec 60
  "已创建 Release: $($rel.id)"
}

function UploadAsset([string]$file, [string]$name, [string]$type) {
  $tmp = Join-Path $env:PUBLIC "gh_$name"
  Copy-Item -LiteralPath $file -Destination $tmp -Force
  $url = "https://uploads.github.com/repos/$Owner/$Repo/releases/$($rel.id)/assets?name=$([uri]::EscapeDataString($name))"
  $out = & curl.exe -s -m 900 -w "`nHTTP=%{http_code}" -X POST `
    -H "Authorization: token $Token" -H "User-Agent: baixiaotun-cursor" `
    -H "Content-Type: $type" --data-binary "@$tmp" $url 2>&1
  Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue
  $code = ($out | Select-String 'HTTP=(\d+)').Matches.Groups[1].Value
  if ($code -eq '201') {
    $json = ($out -join "`n") -replace "`nHTTP=\d+\s*$", ''
    $asset = $json | ConvertFrom-Json
    "  OK $name  $([math]::Round($asset.size/1MB,2)) MB  state=$($asset.state)"
  } else {
    "  FAIL $name  HTTP=$code  $($out | Select-Object -Last 3)"
  }
}

UploadAsset $exe 'baixiaotun-cursor-2.1-windows-x64.exe' 'application/octet-stream'
UploadAsset $zip 'baixiaotun-cursor-2.1-windows-x64.zip' 'application/zip'

$check = Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repo/releases/tags/$Tag" -Headers $h -TimeoutSec 60
""
"Release: $($check.html_url)"
$check.assets | Select-Object name, @{n='MB';e={[math]::Round($_.size/1MB,2)}}, state | Format-Table -AutoSize