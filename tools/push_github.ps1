param(
  [Parameter(Mandatory=$true)][string]$Token,
  [string]$Owner = 'PEIDACHUI',
  [string]$Repo = 'baixiaotun-cursor',
  [string]$Root = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针'
)

$ErrorActionPreference = 'Stop'
$h = @{ Authorization = "token $Token"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'baixiaotun-cursor' }

function Api($method, $url, $body) {
  if ($null -eq $body) { return Invoke-RestMethod -Method $method -Uri $url -Headers $h -TimeoutSec 120 }
  $json = $body | ConvertTo-Json -Depth 10 -Compress
  return Invoke-RestMethod -Method $method -Uri $url -Headers $h -Body ([Text.Encoding]::UTF8.GetBytes($json)) -ContentType 'application/json; charset=utf-8' -TimeoutSec 180
}

# 1) 建仓库
$exists = $false
try { $null = Api 'GET' "https://api.github.com/repos/$Owner/$Repo" $null; $exists = $true } catch { }
if ($exists) {
  "仓库已存在: $Owner/$Repo"
} else {
  $r = Api 'POST' 'https://api.github.com/user/repos' @{
    name = $Repo
    description = '白小豚 Windows 鼠标动态指针 · 15 状态双形象版（自研安装器 + 素材生成器）'
    private = $false
    has_issues = $true
    has_wiki = $false
    auto_init = $false
  }
  "已创建: $($r.full_name)  public=$(-not $r.private)"
}

# 2) 空仓库需要先有一次提交，blobs 接口才能用
$headSha = $null
try {
  $ref = Api 'GET' "https://api.github.com/repos/$Owner/$Repo/git/ref/heads/main" $null
  $headSha = $ref.object.sha
  "已有 main: $headSha"
} catch {
  $seed = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("# 白小豚指针`n`n初始化中…"))
  $init = Api 'PUT' "https://api.github.com/repos/$Owner/$Repo/contents/README.md" @{
    message = 'chore: 初始化仓库'
    content = $seed
    branch = 'main'
  }
  $headSha = $init.commit.sha
  "已初始化 main: $headSha"
}

# 3) 收集文件
$files = New-Object System.Collections.Generic.List[string]
$files.Add('README.md')
$files.Add('使用说明.txt')
Get-ChildItem (Join-Path $Root 'src\BaixiaotunCursor') -File -Filter *.cs | ForEach-Object { $files.Add("src/BaixiaotunCursor/$($_.Name)") }
$files.Add('src/BaixiaotunCursor/BaixiaotunCursor.csproj')
$files.Add('src/BaixiaotunCursor/assets/app.ico')
foreach ($skin in 'tjb','blue') {
  Get-ChildItem (Join-Path $Root "src\BaixiaotunCursor\assets\cursors\$skin") -File -Filter *.ani |
    ForEach-Object { $files.Add("src/BaixiaotunCursor/assets/cursors/$skin/$($_.Name)") }
}
Get-ChildItem (Join-Path $Root 'tools\CursorGen') -File -Include *.cs,*.csproj | ForEach-Object { $files.Add("tools/CursorGen/$($_.Name)") }
Get-ChildItem (Join-Path $Root 'tools') -File -Filter *.ps1 | ForEach-Object { $files.Add("tools/$($_.Name)") }
Get-ChildItem (Join-Path $Root 'docs') -File -Filter *.png | ForEach-Object { $files.Add("docs/$($_.Name)") }

# .gitignore 现生成
$gitignore = @'
bin/
obj/
dist/
_recon/
*.user
'@
[IO.File]::WriteAllText((Join-Path $Root '.gitignore'), $gitignore)
$files.Add('.gitignore')

# 3) 逐个上传 blob
$tree = @()
$i = 0
foreach ($rel in $files) {
  $full = Join-Path $Root ($rel -replace '/', '\')
  if (-not (Test-Path -LiteralPath $full)) { "跳过（不存在）: $rel"; continue }
  $bytes = [IO.File]::ReadAllBytes($full)
  $b64 = [Convert]::ToBase64String($bytes)
  $blob = Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/blobs" @{ content = $b64; encoding = 'base64' }
  $tree += @{ path = $rel; mode = '100644'; type = 'blob'; sha = $blob.sha }
  $i++
  if ($i % 10 -eq 0) { "  已上传 $i / $($files.Count)" }
}
"blob 完成: $($tree.Count) 个文件"

# 4) 建 tree + commit + ref
$newTree = Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/trees" @{ tree = $tree }
$commit = Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/commits" @{
  message = 'feat: 白小豚指针 2.0 —— 双形象（黑橙 TJB / 蓝色冲锋衣）、逐状态动作编排、自研安装器'
  tree = $newTree.sha
  parents = @($headSha)
}
try {
  Api 'PATCH' "https://api.github.com/repos/$Owner/$Repo/git/refs/heads/main" @{ sha = $commit.sha; force = $true } | Out-Null
  "已更新 main 分支"
} catch {
  Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/refs" @{ ref = 'refs/heads/main'; sha = $commit.sha } | Out-Null
  "已建 main 分支"
}
"commit: $($commit.sha)"
"仓库地址: https://github.com/$Owner/$Repo"