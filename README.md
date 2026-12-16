![蛋蛋鼠桌宠](docs/cover.png)

# 蛋蛋鼠桌宠

一只住在 Windows 桌面上的小仓鼠。拖一颗瓜子从它眼前跑过，它会转身、加速，够不到时还会伸爪子。玩累了，把它放进草莓窝里就能睡觉。

**[下载蛋蛋鼠桌宠（Windows 64 位）](https://github.com/BJJS012/dandan-desktop/releases/latest/download/Dandan.zip)** · [更新日志](https://github.com/BJJS012/dandan-desktop/releases)

## 第一次玩

1. 在 Windows 10 / 11 上将 Dandan.zip 完整解压到桌面或文档等可写位置。需要 .NET Framework 4.8。
2. 双击「蛋蛋鼠桌宠.exe」。右键打开菜单，找不到蛋蛋鼠时点任务栏右下角的托盘图标。
3. 想分享给朋友，直接发送上方下载链接或原始压缩包。运行目录里有你的个人存档。

**已有旧版**请先右键退出桌宠，把压缩包里的「蛋蛋鼠桌宠.exe」复制到原文件夹，替换同名程序一次。保留「鼠窝.ini」和「鼠窝.ini.bak」。以后直接在桌宠里更新。

## 自动更新

启动后及运行中每 4 小时会检查 GitHub 正式版，也可以右键点「检查更新」。只有发布签名正式版才会触发更新。通过签名、压缩包和程序校验后，桌宠会展示更新内容，空闲时倒计时 45 秒，保存进度并重启。也可以选「稍后提醒」。

无需账号、麦克风或 OBS。离线可玩，存档留在本机。更新检查和下载会连接 GitHub，不上传存档。只想手动检查时，在程序旁新建空文件「暂停自动更新.txt」后重启，移除文件即可恢复自动检查。

## 今天陪它玩什么

| 玩法 | 操作 |
| --- | --- |
| 摸摸头 | 在头顶轻轻划过，试试双击和点鼻子 |
| 追瓜子 | 从小窝的罐子里拖出瓜子，等它快追上再松手 |
| 跑轮 | 爱心经过顶部亮区时点击，10 秒里收集 3 颗星 |
| 衣柜 | 试穿睡衣、恐龙装、小黄鸭等 6 套造型 |
| 仓鼠跑酷 | 单击或按空格跳跃，连按可二段跳 |
| 养成 | 完成心愿、打工、上课、探险，收集旅途明信片 |

![小窝、换装和跑酷](docs/play.png)

[完整玩法](docs/guide.md) · [反馈问题](https://github.com/BJJS012/dandan-desktop/issues)

## 开发与测试

Pet.cs 负责桌面行为，Stride.cs 控制侧身步态，Yard.cs 和 Visits.cs 管理小窝。Care.cs、Bond.cs、Errand.cs 处理养成。Runner.cs 和 Play.cs 是两款小游戏。

在 Windows 上安装 .NET 8 SDK，进入源码目录并使用 PowerShell 7。

~~~powershell
./build.ps1
& './bin/蛋蛋鼠桌宠.exe'
./build.ps1 -Test -Out ./bin/qa
& ./bin/qa/proof.exe
& ./bin/qa/proof.exe --motion
& ./bin/qa/proof.exe --updates
~~~

测试会创建独立存档和预览图。建议在可交互的 Windows 桌面运行，测试期间会短暂显示窗口。

### 发布正式版

1. 将 Updates.cs 的 AssemblyFileVersion 从 1.0.0.N 递增到下一个构建号。重新编译程序和测试工具，运行回归测试。
2. 使用与 ReleaseKey.cs 匹配的签名密钥，在新的输出目录生成唯一一份压缩包和签名清单。下面的环境变量指向仓库外的本机密钥目录。

~~~powershell
./Publish.ps1 -Exe './bin/蛋蛋鼠桌宠.exe' -Out ./bin/release -KeyFolder $env:DANDAN_KEY_DIR -Notes '本次更新内容'
Copy-Item ./bin/release/* ./bin/qa/
& ./bin/qa/proof.exe --updates
~~~

3. 将通过测试的提交推到 main。在 GitHub Releases 创建指向该提交的草稿，标签为 v1.0.N，其中 N 与新构建号一致。上传 Dandan.zip 和 latest.txt，核对文件摘要后发布为最新正式版。不要替换已发布的同版本附件。
4. 执行 `& ./bin/qa/proof.exe --online`，验证线上清单、压缩包和程序。

自行维护分支时，请先在 Releases.cs 修改 Repository，再用 `./Publish.ps1 -Init` 创建自己的密钥并重新编译。生成的 PublicKey.cs 在本机优先于 ReleaseKey.cs。私钥受 Windows 当前用户保护，请离线妥善保管，勿提交私钥、存档或更新缓存。

## 许可与致谢

程序源代码按 [MIT](LICENSE) 许可开放。art/、pet.ico、演示图片、角色形象、队标及其他品牌标识不在 MIT 许可范围内，相关权利归各自权利人。再发布或商业使用这些素材前请另行取得授权，或换成自己的素材。

互动玩法参考了 [VPet](https://github.com/LorisYounger/VPet)、[DeskBuddy](https://github.com/coldhighsun/DeskBuddy) 和 [vscode-pets](https://github.com/tonybaloney/vscode-pets)。
