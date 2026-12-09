# 白小豚指针 2.3 · Windows 动态鼠标指针（双形象）

白小豚（仓鼠 IP）的 Windows 鼠标指针安装器：15 种指针状态全部是 12 帧循环动画，内置 **2 套形象**，装之前可以在界面里切换试看，再一键装进系统。

![界面预览](docs/preview.png)

## 2.3 更新：两套形象都是 128px

2.2 只把蓝色做成 128px，黑橙 TJB 还是 64px，切换过去照样发虚。2.3 用 `CursorGen --s 2` 把 TJB 那套按同一倍率重出一遍：

- 角色贴图放大到 100px 高（`CharHeight 50×2`），先裁到 alpha 边界再逐级减半，避免大比例缩放糊掉
- 状态符号（箭头/问号/进度/沙漏/准星/I 型梁/铅笔/禁止/八向箭头/链条）在 64 设计空间里画，绘制时整体 ×2，线条和描边是原生 2 倍像素
- 白色光晕偏移量也跟着 ×S，扩边粗细和 64px 版一致
- 光标热点 ×S（普通选择 6,6 / 手写 10,54 等）
- 两套现在都是 15×12 帧、每帧 128×128，各 11.6 MB

## 2.2 更新：128px 高清素材（把指针调大后不再糊）

上一版每帧只有 64×64。Windows 的指针大小滑块越往右，系统要的位图就越大（这台机器「大小 3」对应 `CursorBaseSize=48`，高 DPI 下还会更高），64px 被系统二次缩放后就会发虚。

2.2 把蓝色这套按 **128×128** 重出：

- 所有坐标、动作参数仍写在 64 设计空间里，绘制时整体乘 2 —— 矢量符号、描边、旋转都是原生 2 倍像素，不是把 64 拉大
- 角色原画从 `posters/_states/cut` 直接缩到 `CharH×2`（104~112px），一像素一像素吃的是原画细节
- 白描边厚度同步变成 2px，视觉粗细和 64px 版一致；之前的深棕描边层去掉（原画自带深色线稿，多叠一层会在放大后显脏）
- 光标热点自动 ×2（普通选择 44,20 / 精确选择 26,30 / 手写 28,80 等），点哪儿还是哪儿
- 单个 `.ani` 从 199 KB 变成 792 KB，15 个共 11.9 MB，exe 67.4 MB

![64 与 128 放大对比](docs/preview-blue-128cmp.png)

## 2.1 更新：蓝色形象整套重做

上一版 15 个状态的动作太统一（都是「抱着一个符号浮沉」）。2.1 把蓝色这套改成**每个状态一幅独立原画**，动作、表情、道具全不一样，再按 64px 重新合成指针帧。

![蓝色 15 状态海报](docs/poster-blue.png)

| 状态 | 原画动作 | 状态 | 原画动作 |
| --- | --- | --- | --- |
| 普通选择 | 双手把鼠标箭头举过头顶 | 不可用 | 抱红色禁止牌摇头 |
| 帮助选择 | 挠头 + 问号气泡 | 垂直调整 | 上下撑开竖向双箭头、身体拉长 |
| 后台处理中 | 戴耳机敲笔记本 | 水平调整 | 左右扯住横向双箭头、身体压扁 |
| 忙碌 | 戴耳机抱一叠文件 + 冒汗 | 左上/右下 | 斜躺在斜向箭头上滑下来 |
| 精确选择 | 胸前举绿色准星 | 右上/左下 | 斜靠反向箭头翘腿 |
| 文本选择 | 盘腿看书 + 圆眼镜 + 文本光标 | 四向移动 | 四肢张开悬空 + 四向箭头 |
| 手写 | 握超大铅笔写字 | 备用选择 | 跳起双手举上箭头 |
| — | — | 链接选择 | 一手拎链条、一手招手 |

![蓝色状态动作预览](docs/preview-blue-states.png)

64px 下原画的细白道具（准星、箭杆、I 型梁）几乎会消失，所以 `CursorPreview` 对这 6 个状态（AppStarting / Crosshair / IBeam / SizeNS / SizeAll / UpArrow）额外补画矢量符号，角色缩到 40~46px 靠边站；其余 9 个状态直接用原画自带的道具，角色放到 52~56px。每个状态再压 1px 深棕描边 + 1px 白描边，缩到 64px 仍能看清轮廓。热点按视觉落点重设（普通选择落在箭头尖、精确选择在准星中心）。

## 功能

- **双形象切换**：右上角胶囊按钮在「黑橙 TJB」「蓝色冲锋衣」之间切换，15 个卡片实时换动作
- **实时预览**：15 个状态卡片各自循环播放，装之前就能看清每个指针长什么样
- **一键安装**：写入 `HKCU\Control Panel\Cursors`，调用 `SystemParametersInfo(SPI_SETCURSORS)` 立即生效，不用注销、不用重启
- **一键还原**：安装前自动备份原方案，随时退回；没有备份时也能回到 Windows 默认指针
- **卸载清理**：先还原指针，再删掉释放出来的素材文件
- **免安装**：单个 exe，不需要管理员权限，不写系统目录

## 15 种状态

| 中文名 | 系统角色 | 中文名 | 系统角色 |
| --- | --- | --- | --- |
| 普通选择 | Arrow | 垂直调整 | SizeNS |
| 帮助选择 | Help | 水平调整 | SizeWE |
| 后台处理中 | AppStarting | 左上/右下调整 | SizeNWSE |
| 忙碌 | Wait | 右上/左下调整 | SizeNESW |
| 精确选择 | Crosshair | 四向移动 | SizeAll |
| 文本选择 | IBeam | 备用选择 | UpArrow |
| 手写 | NWPen | 链接选择 | Hand |
| 不可用 | No | | |

## 构建

需要 .NET 8 SDK（Windows）。

```powershell
dotnet publish src/BaixiaotunCursor -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

产物：`dist/白小豚指针.exe`（约 64.7 MB，自包含运行时，任何 Win10/11 64 位机器双击即用）。

## 目录结构

```
src/BaixiaotunCursor/
  CursorPack.cs      形象清单 + 15 种指针定义 + ANI(RIFF/ACON) 解析 + 帧位图提取
  Installer.cs       素材释放（双形象）、注册表写入、备份/还原、SPI_SETCURSORS
  Ui.cs              主题配色、圆角按钮、形象胶囊、指针预览卡片
  MainForm.cs        主界面、形象切换与交互
  Program.cs         入口，支持 --install [tjb|blue] / --restore / --uninstall / --skins
  assets/cursors/tjb/   15 个 .ani（黑橙 TJB）
  assets/cursors/blue/  15 个 .ani（蓝色冲锋衣）
  assets/app.ico     由新形象头像生成的多尺寸图标（16~256，7 档）

tools/
  CursorGen/         旧素材生成器（net8.0-windows），矢量+姿态混合合成整套 .ani
  CursorPreview/     2.1 新生成器：原画抠图缩放 → 描边 → 每状态动作 → 导出 .ani
  PosterGen/         海报绘制 + `--cut` 抠图（四边泛洪去白 + alpha 羽化 + 裁边）
  ani_sheet.ps1      把整套 .ani 展开成帧核对图
  make_icon.ps1      从角色图生成多尺寸 .ico
  shot.ps1           界面截图（SetWindowPos 挪回主屏后 CopyFromScreen）
  click_shot.ps1     模拟点击 + 截图，用于验证切换与安装
```

## 实现要点

**动作对着原版语义编排**：原版是「符号固定在热点、仓鼠做动作」，我们照这个结构来——15 个状态符号完全静止，动作全部由形象完成，每个状态有自己的姿态序列 + 浮沉/缩放/旋转/位移参数（见 `CursorGen/Program.cs` 的 `MotionFor` 与 `PoseFor`）：

| 状态 | 形象动作 | 状态 | 形象动作 |
| --- | --- | --- | --- |
| 普通选择 | 轻柔浮沉 + 眨眼 | 不可用 | 左右摇头 |
| 帮助选择 | 歪头（±6.5°） | 垂直调整 | 纵向拉伸 9% |
| 后台处理中 | 快速小幅抖动 | 水平调整 | 横向拉伸 9% |
| 忙碌 | 快速上下蹿 + 挤压回弹 | 左上/右下 | 沿对角线斜靠 -6.5° |
| 精确选择 | 缓慢放大凑近 | 右上/左下 | 沿对角线斜靠 +6.5° |
| 文本选择 | 低头敲键盘 + 左右点头 | 四向移动 | 绕小圈张望 |
| 手写 | 握笔来回划 + 点头 | 备用选择 | 向上蹦 |
| — | — | 链接选择 | 挥手（±9°） |

节奏：12 帧一循环，默认每帧 5 jiffies（≈83ms）；忙碌 3、后台处理中 4，比其他状态更快。

**两套形象的动作差异**：`SkinDef` 上有一个 `Motion` 倍率——黑橙 TJB 是 1.0，蓝色冲锋衣是 1.45。倍率会同时放大浮沉/缩放/旋转/位移，并且额外叠一层二倍频的小抖动（`offY/rot/offX` 各加一条反相位正弦），姿态序列里也把待机的帧换成眨眼/笑，所以同一套编排下蓝色这套明显更活泼。旋转统一限幅 ±4.2° 并把角色右边留 5px 内边距，保证 64×64 画布内不被裁切。

**ANI 生成**：`anih` 块必须是 36 字节 9 个 DWORD（`cbSize` 打头），漏掉 `cbSize` 会让后面的 `LIST/fram` 错位、`LoadImage` 直接失败——这是本轮踩过的坑。像素尺寸、帧率、热点在 `CursorGen/Program.cs` 顶部常量里。

**ANI 解析**：`.ani` 是 RIFF 容器，`LIST/fram` 下若干个 `icon` 块，每个块都是一份完整的 `.cur` 文件。用 `LoadImage(..., IMAGE_CURSOR|LR_LOADFROMFILE)` 从 `.cur` 取光标句柄，转 `Bitmap` 后按 90ms 一帧播放，得到界面里的循环动画（`Icon(stream)` 和 `CreateIconFromResourceEx` 都读不出 64×64 帧，只有 `LoadImage` 可以）。

**安装原理**：把两套 `.ani` 都释放到 `%LOCALAPPDATA%\BaixiaotunCursor\cursors\{tjb,blue}`，安装时把选中那套的路径逐个写入 `HKCU\Control Panel\Cursors` 的对应值（REG_EXPAND_SZ），默认值设为「白小豚指针」，最后 `SystemParametersInfo(SPI_SETCURSORS, 0, NULL, 0)` 让系统重新加载。换形象就是再写一遍路径，不用先卸载。

**还原**：首次安装时把原有 15 个值 + 默认方案名序列化进 `backup.json`，只写一次；还原时逐项写回，缺失的项删除。没有备份则使用 `%SystemRoot%\Cursors\aero_*` 这套 Windows 默认值。

## 素材说明

`assets/cursors/tjb|blue/*.ani` 为白小豚 IP 的自制指针素材（角色取自 IP 姿态图，指针图形为自绘），随本仓库一同维护，转载或商用请联系作者。