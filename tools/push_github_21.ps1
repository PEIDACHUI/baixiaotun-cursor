param(
  [Parameter(Mandatory=$true)][string]$Token,
  [string]$Owner = 'PEIDACHUI',
  [string]$Repo = 'baixiaotun-cursor',
  [string]$Root = 'C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针',
  [string]$Message = 'feat: 2.1 —— 蓝色形象 15 状态原画重做指针素材'
)
$ErrorActionPreference = 'Stop'
$h = @{ Authorization = "token $Token"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'baixiaotun-cursor' }

function Api($method, $url, $body) {
  if ($null -eq $body) { return Invoke-RestMethod -Method $method -Uri $url -Headers $h -TimeoutSec 180 }
  $json = $body | ConvertTo-Json -Depth 10 -Compress
  return Invoke-RestMethod -Method $method -Uri $url -Headers $h -Body ([Text.Encoding]::UTF8.GetBytes($json)) -ContentType 'application/json; charset=utf-8' -TimeoutSec 300
}

$ref = Api 'GET' "https://api.github.com/repos/$Owner/$Repo/git/ref/heads/main" $null
$headSha = $ref.object.sha
$headCommit = Api 'GET' "https://api.github.com/repos/$Owner/$Repo/git/commits/$headSha" $null
$baseTree = $headCommit.tree.sha
"HEAD $headSha / tree $baseTree"

$files = New-Object System.Collections.Generic.List[string]
$files.Add('README.md')
$files.Add('src/BaixiaotunCursor/BaixiaotunCursor.csproj')
Get-ChildItem (Join-Path $Root 'src\BaixiaotunCursor\assets\cursors\blue') -File -Filter *.ani |
  ForEach-Object { $files.Add("src/BaixiaotunCursor/assets/cursors/blue/$($_.Name)") }
foreach ($tool in 'CursorGen','CursorPreview','PosterGen') {
  Get-ChildItem (Join-Path $Root "tools\$tool") -Recurse -File | Where-Object { $_.Extension -in '.cs','.csproj' -and $_.FullName -notmatch '\\(bin|obj)\\' } |
    ForEach-Object { $files.Add("tools/$tool/$($_.Name)") }
}
foreach ($p in 'make_posters.ps1','push_github_21.ps1','release_github_21.ps1') {
  if (Test-Path (Join-Path $Root "tools\$p")) { $files.Add("tools/$p") }
}
Get-ChildItem (Join-Path $Root 'docs') -File -Filter *.png | ForEach-Object { $files.Add("docs/$($_.Name)") }

$tree = @()
$i = 0
foreach ($rel in $files) {
  $full = Join-Path $Root ($rel -replace '/', '\')
  if (-not (Test-Path -LiteralPath $full)) { "跳过（不存在）: $rel"; continue }
  $b64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($full))
  $blob = Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/blobs" @{ content = $b64; encoding = 'base64' }
  $tree += @{ path = $rel; mode = '100644'; type = 'blob'; sha = $blob.sha }
  $i++
}
"blob 完成: $($tree.Count) 个文件"

$newTree = Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/trees" @{ base_tree = $baseTree; tree = $tree }
$commit = Api 'POST' "https://api.github.com/repos/$Owner/$Repo/git/commits" @{ message = $Message; tree = $newTree.sha; parents = @($headSha) }
Api 'PATCH' "https://api.github.com/repos/$Owner/$Repo/git/refs/heads/main" @{ sha = $commit.sha; force = $false } | Out-Null
"已提交: $($commit.sha)"
"https://github.com/$Owner/$Repo/commit/$($commit.sha)"