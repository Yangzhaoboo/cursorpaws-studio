# 来源与授权说明

## Cat Cursor（上游主体）

本目录的 `Cat Cursor.exe` 和 `source\` 基于开源项目 **brocketdesign/cat-cursor** 的 Windows v1.4 源码修改编译。

- 项目主页：https://github.com/brocketdesign/cat-cursor
- v1.4 标签：`v1.4`，提交 `f4417f814f2511228cc77b93a814bf921853fded`
- 源码归档：`https://api.github.com/repos/brocketdesign/cat-cursor/zipball/f4417f814f2511228cc77b93a814bf921853fded`
- 上游单文件角色、渲染、声音、玩具、动画、语言与原有 `Studio` 界面均来自该项目。
- 原始仓库目前没有 `LICENSE` 文件；未被授予公开再分发或商用许可。请把它视作本机个人整合版本，公开传播整合包或用于商业用途前先联系原作者确认。

### 本整合版对上游源码的修改

1. 新增 `source\windows\Schemes.cs`：读取 `styles\*.json` 并切换 Windows 静态光标、设置 16–96 px 精确大小、读取/保存 `config.json`、维护 `CursorStudioAutoApply` 登录项。
2. `source\windows\Program.cs`：新增 `--apply-saved`、`--apply-scheme <id> --size <n>` 命令行，并在启动时把旧的 PowerShell 登录项迁移/更新为当前 EXE 的 `--apply-saved`。
3. `source\windows\Studio.cs`：窗口和标题改为「Cat Cursor · 光标小栈」；新增第 7 个「小栈」页签，内含三套静态光标选择、大小滑杆、登录恢复开关，以及「显示小猫 / 不显示小猫」按钮；「光标」页签更新了隐藏系统指针的说明文字。原有的角色、毛色、五官、体型、配饰、贴纸页签以及底部角色栏保持不变，仍用于直接编辑小猫。
4. `source\windows\Native.cs`：把系统指针替换范围从原来的普通箭头和忙碌箭头，扩展到链接手形、文本工字、十字拉框、缩放、移动、帮助、禁止等常见系统指针；Windows 的忙碌转圈（OCR_WAIT 32514）保留，用于加载状态判断。
5. `source\windows\Play.cs`：为新增页签添加「小栈」图标。
6. `source\Languages\*.json`：为新增页签、显示/隐藏小猫按钮和隐藏系统指针说明补充英语、简体中文、法语、日语、西班牙语的界面文字。
7. `source\windows\CatCursor.csproj`、`windows\cat.ico`：更新产品显示名并嵌入由小猫生成的应用图标。

本整合版新增的窗口页面及控制逻辑不是 Cat Cursor 原作者的作品；如上游合并或公开发布，请先确认许可。

## 静态光标素材

- `styles\catfish\`：原「光标小栈」的《普通的鼠标指针 V1.5》素材及替换件，保留 `styles\catfish\SOURCE.txt`；仅供学习交流，请勿用于商业传播。
- `styles\tablet-ink\`：原「光标小栈」工程生成的矢量风格 `.cur` 文件。
- `styles\windows-aero\`：只引用 Windows 自带的 Aero 光标，不从本目录复制系统文件。

## 文件校验

- 本目录 `Cat Cursor.exe`（合并版，v1.4.0.0）：`8EC8D56FD73810D0867DFFBF2C3E4179896E113CDAB98368C1B0611E5A6A8D09`
- 上游 v1.4 原始 `Cat-Cursor-Windows.zip`：`65ce3fe78d28ac12f3b616cf98a1d5a1832522f6da76174fbc690e71a7e24362`
- 上游原始 `Cat Cursor.exe`：`7b870cee26a433bf1e055633b6c237249a395502abb71e8f673ddaa9de70cd50`
